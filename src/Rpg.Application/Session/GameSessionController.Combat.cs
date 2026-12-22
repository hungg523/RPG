using Rpg.Content;
using Rpg.Core.AI;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Items;
using Rpg.Core.Progression;
using Rpg.Core.Save;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.Status;
using Rpg.Core.World;

namespace Rpg.Application.Session;

public sealed partial class GameSessionController
{
    public SkillExecutionResult CastSlotSkillAtTarget(int slotIndex, System.Numerics.Vector2? targetWorldMeters = null)
    {
        if (!SkillBar.TryGetValue(slotIndex, out var entry) || !Catalog.Skills.TryGetValue(entry.SkillId, out var skill))
            return new SkillExecutionResult { Success = false, FailureReason = "Empty skill slot." };

        var sups = entry.SupportIds.Where(Catalog.Supports.ContainsKey).Select(id => Catalog.Supports[id]).ToList();
        var equippedGems = GetEquippedGemComponents();
        var aliveMonsters = ActiveMonsters.Where(m => m.Combatant.IsAlive).ToList();
        var nearest = aliveMonsters
            .OrderBy(m => System.Numerics.Vector2.DistanceSquared(m.Combatant.Position, targetWorldMeters ?? Player.Position))
            .FirstOrDefault();

        var aimPos = targetWorldMeters ?? nearest?.Combatant.Position ?? (Player.Position + new System.Numerics.Vector2(3f, 0f));
        var candidates = aliveMonsters.Select(m => m.Combatant).ToList();

        var composed = SkillComposer.Compose(skill, sups, Player, Equipment.GetEquippedWeaponAverageDamage(), FishboneTree, equippedGems);
        if (UseCastWindup && composed.EffectiveCastTime > 0f)
        {
            if (!SkillExecutor.BeginCast(Player, skill, sups, aimPos, Clock, out string failureReason, FishboneTree, equippedGems))
            {
                LastStatusToast = $"{Loc.Key(skill.Name)}: {failureReason}";
                return new SkillExecutionResult { Success = false, FailureReason = failureReason };
            }

            LastStatusToast = $"Channeling {Loc.Key(skill.Name)} ({composed.EffectiveCastTime:F2}s)...";
            return new SkillExecutionResult { Success = true };
        }

        var res = SkillExecutor.Execute(
            Player,
            skill,
            sups,
            candidates,
            aimPos,
            Clock,
            Rng,
            DoTs,
            Events,
            Catalog.StatusEffects,
            Equipment.GetEquippedWeaponAverageDamage(),
            skipCastWindup: true,
            FishboneTree,
            equippedGems);

        if (!res.Success)
        {
            LastStatusToast = $"{Loc.Key(skill.Name)}: {res.FailureReason}";
            return res;
        }

        ApplySkillExecutionFeedback(skill, composed, aimPos, res);
        return res;
    }

    private void ApplySkillExecutionFeedback(SkillData skill, ComposedSkill composed, System.Numerics.Vector2 aimPos, SkillExecutionResult res)
    {
        var hitPositions = res.AffectedTargetIds
            .Select(id => ActiveMonsters.FirstOrDefault(m => m.Combatant.Id == id)?.Combatant.Position ?? aimPos)
            .ToList();
        bool snapsToTarget = skill.Targeting is SkillTargeting.Projectile or SkillTargeting.SingleTarget;
        var impactPos = snapsToTarget && hitPositions.Count > 0 ? hitPositions[0] : aimPos;
        float impactDelay = SkillPresentationTiming.ImpactDelaySeconds(skill, System.Numerics.Vector2.Distance(Player.Position, impactPos));
        float pingSeconds = MathF.Max(0.75f, impactDelay + 0.4f);

        VisualPings.Add(new SkillVisualPing(
            impactPos,
            MathF.Max(1.6f, composed.EffectiveAreaOfEffect),
            composed.EffectiveDamageType,
            IsBeneficial: true,
            RemainingSeconds: pingSeconds,
            TotalSeconds: pingSeconds,
            SkillId: skill.Id,
            OriginMeters: Player.Position,
            ImpactDelaySeconds: impactDelay,
            HitTargetIds: res.AffectedTargetIds.ToList(),
            HitPositions: hitPositions,
            AnyCritical: res.Hits.Any(h => h.IsCritical),
            Sequence: ++_visualSequence));

        for (int i = 0; i < res.AffectedTargetIds.Count; i++)
        {
            Guid tid = res.AffectedTargetIds[i];
            var targetMonster = ActiveMonsters.FirstOrDefault(m => m.Combatant.Id == tid);
            if (targetMonster == null) continue;

            targetMonster.RegisterThreat(Player.Id, 25f, Clock.ElapsedSeconds);
            if (targetMonster.Template.Kind == CombatantKind.Boss)
            {
                WorldMap.CurrentBossController?.OnBossAggro(targetMonster, Events);
            }

            if (i < res.Hits.Count)
            {
                var h = res.Hits[i];
                AddFloatingNumber(
                    h.Immune ? "IMMUNE" : h.IsCritical ? $"CRIT {h.FinalDamage:F0}!" : $"{h.FinalDamage:F0}",
                    targetMonster.Combatant.Position + new System.Numerics.Vector2(Rng.NextRange(-0.4f, 0.4f), -0.8f),
                    h.IsCritical,
                    isDot: false,
                    isImmune: h.Immune,
                    delaySeconds: impactDelay);
            }
        }

        HandleDefeatedMonsters();
        LastStatusToast = $"Cast {Loc.Key(skill.Name)}";
    }

    public int TickRealTime(float deltaSeconds)
    {
        if (!IsRealTimeMode || !Player.IsAlive || deltaSeconds <= 0f) return 0;

        _realTimeAccumulator += deltaSeconds;
        int ticks = 0;
        double fixedDt = RuntimeConfig.FixedTickDelta;
        while (_realTimeAccumulator + 1e-6 >= fixedDt && ticks < 5)
        {
            _realTimeAccumulator = Math.Max(0.0, _realTimeAccumulator - fixedDt);
            ticks++;
        }

        if (ticks > 0)
        {
            StepSimulationTicks(ticks);
        }
        return ticks;
    }

    public void StepSimulationTicks(int tickCount = 30)
    {
        float dt = (float)RuntimeConfig.FixedTickDelta;
        var combatantMap = new Dictionary<Guid, Combatant> { [Player.Id] = Player };
        foreach (var m in ActiveMonsters) combatantMap[m.Combatant.Id] = m.Combatant;

        for (int t = 0; t < tickCount; t++)
        {
            Clock.Advance(dt);

            if (RespawnGraceUntilSeconds > 0 && Clock.ElapsedSeconds >= RespawnGraceUntilSeconds) ClearRespawnGrace();

            if (MoveTargetWorld.HasValue && Player.IsAlive && !Player.IsStunned && !Player.IsFrozen)
            {
                var prevPos = Player.Position;
                var toDest = MoveTargetWorld.Value - prevPos;
                float step = Player.BaseMoveSpeed * dt;
                var candidate = toDest.Length() <= step
                    ? MoveTargetWorld.Value
                    : prevPos + System.Numerics.Vector2.Normalize(toDest) * step;

                var resolved = ResolveMapMovement(prevPos, candidate);
                Player.Position = resolved;
                if (System.Numerics.Vector2.DistanceSquared(resolved, prevPos) > 0.00001f &&
                    Player.IsImmuneToDamage &&
                    RespawnGraceUntilSeconds > 0)
                {
                    ClearRespawnGrace();
                }
                WorldMap.CurrentMapInstance?.RevealAround(Player.Position);

                bool blockedCompletely = System.Numerics.Vector2.DistanceSquared(resolved, prevPos) < 0.00001f;
                if (toDest.Length() <= step || blockedCompletely)
                {
                    MoveTargetWorld = null;
                }
            }

            var activeCast = SkillExecutor.GetActiveCast(Player.Id);
            if (activeCast != null)
            {
                var aliveTargets = ActiveMonsters.Where(m => m.Combatant.IsAlive).Select(m => m.Combatant).ToList();
                var castRes = SkillExecutor.TickCastAndExecuteIfReady(
                    Player,
                    aliveTargets,
                    Clock,
                    Rng,
                    DoTs,
                    Events,
                    Catalog.StatusEffects,
                    Equipment.GetEquippedWeaponAverageDamage());
                if (castRes.Success)
                {
                    var castComposed = SkillComposer.Compose(activeCast.Skill, activeCast.Supports, Player, Equipment.GetEquippedWeaponAverageDamage(), activeCast.FishboneTree, activeCast.SocketedGems);
                    ApplySkillExecutionFeedback(activeCast.Skill, castComposed, activeCast.TargetPosition, castRes);
                }
                else if (castRes.Interrupted)
                {
                    LastStatusToast = $"{Loc.Key(activeCast.Skill.Name)}: {castRes.FailureReason}";
                }
            }

            Player.TickRegeneration(Clock.ElapsedSeconds, dt);
            foreach (var m in ActiveMonsters)
            {
                if (m.Combatant.IsAlive) m.Combatant.TickRegeneration(Clock.ElapsedSeconds, dt);
            }

            DoTs.Tick(dt, combatantMap, Events);
            HazardSystem.Tick(dt, Clock, Player, Catalog.StatusEffects, DoTs, Rng);
            HandleDefeatedMonsters();

            var intents = EnemyAi.Tick(dt, Clock, Player, ActiveMonsters, Rng, Events, bossController: WorldMap.CurrentBossController);
            foreach (var intent in intents)
            {
                if (intent.Kind != AiIntentKind.CastIntent || intent.Skill == null) continue;
                var attacker = ActiveMonsters.FirstOrDefault(m => m.Combatant.Id == intent.MonsterId);
                if (attacker == null || !attacker.Combatant.IsAlive) continue;
                if (Player.IsImmuneToDamage) continue;

                float hitDmg = attacker.Template.BaseDamage * intent.Skill.DamageScale;
                var enemyHit = DamagePipeline.CalculateHit(
                    attacker.Combatant,
                    Player,
                    new HitRequest { BaseDamage = hitDmg, DamageType = intent.Skill.DamageType, IsAttack = true },
                    Rng);

                if (enemyHit.HitConfirmed && enemyHit.FinalDamage > 0f)
                {
                    Player.MarkDamageTaken(Clock.ElapsedSeconds);
                    Player.ApplyDamage(enemyHit.FinalDamage);
                    WorldMap.TookDamageInCurrentArea = true;
                    AddFloatingNumber(
                        $"-{enemyHit.FinalDamage:F0}",
                        Player.Position + new System.Numerics.Vector2(0f, -0.7f),
                        enemyHit.IsCritical,
                        isDot: false,
                        isImmune: false);
                }
            }

            if ((t % 30) == 15)
            {
                foreach (var m in ActiveMonsters)
                {
                    if (!m.Combatant.IsAlive) continue;
                    float dps = DoTs.GetTotalDoTDps(m.Combatant.Id);
                    if (dps > 0.5f)
                    {
                        AddFloatingNumber(
                            m.Combatant.IsImmuneToDamage ? "IMMUNE" : $"{dps * 0.5f:F0} DoT",
                            m.Combatant.Position + new System.Numerics.Vector2(0.3f, -1.1f),
                            isCritical: false,
                            isDot: true,
                            isImmune: m.Combatant.IsImmuneToDamage);
                    }
                }
            }

            HandleDefeatedMonsters();

            var respawned = SpawnSystem.TickRespawns(Clock, Player, WorldMap.EffectiveMonsterLevel, WorldMap.BuildSummedMonsterModifiers());
            if (respawned.Count > 0)
            {
                ActiveMonsters.AddRange(respawned);
                foreach (var r in respawned) combatantMap[r.Combatant.Id] = r.Combatant;
            }

            AdvanceTransientVisuals(dt);
        }
    }

    private void AdvanceTransientVisuals(float dt)
    {
        for (int i = FloatingNumbers.Count - 1; i >= 0; i--)
        {
            var fn = FloatingNumbers[i];
            if (fn.DelaySeconds > 0f)
            {
                fn.DelaySeconds -= dt;
                continue;
            }
            fn.RemainingSeconds -= dt;
            fn.WorldPosition += new System.Numerics.Vector2(0f, -0.9f * dt);
            if (fn.RemainingSeconds <= 0f) FloatingNumbers.RemoveAt(i);
        }

        for (int i = VisualPings.Count - 1; i >= 0; i--)
        {
            var vp = VisualPings[i];
            float rem = vp.RemainingSeconds - dt;
            if (rem <= 0f) VisualPings.RemoveAt(i);
            else VisualPings[i] = vp with { RemainingSeconds = rem };
        }
    }

    private void AddFloatingNumber(string text, System.Numerics.Vector2 worldPos, bool isCritical, bool isDot, bool isImmune, float delaySeconds = 0f)
    {
        while (FloatingNumbers.Count >= 30)
        {
            FloatingNumbers.RemoveAt(0);
        }
        int idx = _floatingStagger++;
        var stagger = new System.Numerics.Vector2(((idx % 5) - 2) * 0.55f, -(idx % 4) * 0.52f);
        FloatingNumbers.Add(new FloatingDamageTextEntry
        {
            Text = text,
            WorldPosition = worldPos + stagger,
            IsCritical = isCritical,
            IsDot = isDot,
            IsImmune = isImmune,
            RemainingSeconds = 1.6f,
            TotalSeconds = 1.6f,
            DelaySeconds = delaySeconds
        });
    }


    private void HandleDefeatedMonsters()
    {
        foreach (var m in ActiveMonsters)
        {
            if (m.Combatant.IsAlive || m.State == MonsterAiState.Dead) continue;
            m.State = MonsterAiState.Dead;
            m.DeadAtSeconds = Clock.ElapsedSeconds;
            Progression.GrantExperience(m.Template.ExperienceReward, Player, Events);

            if (m.Template.Kind == CombatantKind.Boss)
            {
                WorldMap.CurrentBossController?.Tick(m, 0f, Events);
                WorldMap.OnBossKilled(m.Template.Id, Player);
                if (m.Template.Id == "B01")
                {
                    WorldMap.CompletedActIds.Add("ACT03");
                    WorldMap.UnlockEndgameTiers(4);
                    UnlockedWaypointIds.UnionWith(["AR01", "AR02", "AR03", "AR04", "AR05", "AR06", "AR07", "AR08", "AR09", "AR10", "AR11", "AR12", "AR13", "AR14"]);
                }
                var bundle = AffixAndLootGenerator.GenerateBossDrops(
                    m.Template.Id,
                    WorldMap.EffectiveMonsterLevel,
                    Catalog.BaseItems.Values.ToList(),
                    Catalog.Affixes.Values.ToList(),
                    Catalog.UniqueItems.Values.ToList(),
                    Progression.UnlockedSkillIds,
                    Rng);
                foreach (var it in bundle.Items)
                {
                    GroundLoot.Add(new GroundLootEntry(it, m.Combatant.Position + new System.Numerics.Vector2(Rng.NextRange(-1f, 1f), Rng.NextRange(-0.5f, 0.5f))));
                }
                var bossMi = TryRollMonsterInfrequentDrop(m.Template.Id, WorldMap.EffectiveMonsterLevel, guaranteedForBoss: true);
                if (bossMi != null)
                {
                    GroundLoot.Add(new GroundLootEntry(bossMi, m.Combatant.Position + new System.Numerics.Vector2(0.4f, -0.7f)));
                }
                GrantRandomOrbAndComponent(orbCount: 2, componentCount: 1);
            }
            else
            {
                SpawnSystem.OnMonsterKilled(m, Clock);
                var mobMi = TryRollMonsterInfrequentDrop(m.Template.Id, WorldMap.EffectiveMonsterLevel, guaranteedForBoss: false);
                if (mobMi != null)
                {
                    GroundLoot.Add(new GroundLootEntry(mobMi, m.Combatant.Position + new System.Numerics.Vector2(0.3f, 0.2f)));
                }
                else if (Rng.NextFloat() < 0.35f)
                {
                    var bases = Catalog.BaseItems.Values.ToList();
                    var rolled = AffixAndLootGenerator.GenerateItem(
                        bases[Rng.NextInt(0, bases.Count)],
                        Rng.NextFloat() < 0.25f ? ItemRarity.Rare : ItemRarity.Magic,
                        WorldMap.MinimumLootItemLevel,
                        Catalog.Affixes.Values.ToList(),
                        Rng);
                    GroundLoot.Add(new GroundLootEntry(rolled, m.Combatant.Position));
                }
                if (Rng.NextFloat() < 0.22f)
                {
                    GrantRandomOrbAndComponent(orbCount: 1, componentCount: Rng.NextFloat() < 0.35f ? 1 : 0);
                }
            }
        }
    }

    private System.Numerics.Vector2 ResolveMapMovement(System.Numerics.Vector2 from, System.Numerics.Vector2 to)
    {
        if (WorldMap.CurrentMapInstance != null)
        {
            return WorldMap.CurrentMapInstance.ResolveMovement(from, to, WorldMap.IsBossDoorLocked);
        }
        return ClampArenaPosition(to);
    }

    private static System.Numerics.Vector2 ClampArenaPosition(System.Numerics.Vector2 pos)
        => new(Math.Clamp(pos.X, -3.5f, 64f), Math.Clamp(pos.Y, -8.2f, 8.2f));
}

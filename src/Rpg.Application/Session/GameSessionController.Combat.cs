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
    public SkillExecutionResult CastSlotSkillAtTarget(int slotIndex, System.Numerics.Vector2? targetWorldMeters = null, bool standStill = false)
    {
        if (!SkillBar.TryGetValue(slotIndex, out var entry) || !Catalog.Skills.TryGetValue(entry.SkillId, out var skill))
            return new SkillExecutionResult { Success = false, FailureReason = "Empty skill slot." };

        var sups = entry.SupportIds.Where(Catalog.Supports.ContainsKey).Select(id => Catalog.Supports[id]).ToList();
        var equippedGems = GetEquippedGemComponents();
        var aliveMonsters = ActiveMonsters.Where(m => m.Combatant.IsAlive).ToList();
        var nearest = aliveMonsters
            .OrderBy(m => System.Numerics.Vector2.DistanceSquared(m.Combatant.Position, targetWorldMeters ?? Player.Position))
            .FirstOrDefault();

        float maxRange = SkillExecutor.ResolveCastRangeMeters(skill);
        bool isMelee = skill.Tags.Any(t => t.Equals("Melee", StringComparison.OrdinalIgnoreCase));
        var aimPos = targetWorldMeters ?? nearest?.Combatant.Position ?? (Player.Position + new System.Numerics.Vector2(MathF.Min(3f, maxRange), 0f));

        if (targetWorldMeters.HasValue)
        {
            float dist = System.Numerics.Vector2.Distance(Player.Position, targetWorldMeters.Value);
            if (isMelee && !standStill && dist > maxRange)
            {
                bool clickedNearMonster = aliveMonsters.Any(m =>
                    System.Numerics.Vector2.DistanceSquared(m.Combatant.Position, targetWorldMeters.Value) <= 2.4f * 2.4f);
                if (clickedNearMonster)
                {
                    MoveTargetWorld = targetWorldMeters.Value;
                    LastStatusToast = "Moving into range...";
                    return new SkillExecutionResult { Success = false, FailureReason = "Moving into melee range." };
                }
            }
            aimPos = SkillExecutor.ClampTargetToRange(Player.Position, targetWorldMeters.Value, maxRange);
        }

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
        VisualPings.Add(new SkillVisualPing(
            aimPos,
            MathF.Max(1.6f, composed.EffectiveAreaOfEffect),
            composed.EffectiveDamageType,
            IsBeneficial: true,
            RemainingSeconds: 0.75f,
            TotalSeconds: 0.75f));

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
                    isImmune: h.Immune);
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

    private void AddFloatingNumber(string text, System.Numerics.Vector2 worldPos, bool isCritical, bool isDot, bool isImmune)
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
            TotalSeconds = 1.6f
        });
    }


    private void HandleDefeatedMonsters()
    {
        var bases = Catalog.BaseItems.Values.ToList();
        var affixes = Catalog.Affixes.Values.ToList();
        var uniques = Catalog.UniqueItems.Values.ToList();
        float lootMult = MathF.Max(1f, WorldMap.RareAndUniqueWeightMultiplier);
        int areaLevel = Math.Max(1, WorldMap.EffectiveMonsterLevel);
        int minIlvl = Math.Max(1, WorldMap.MinimumLootItemLevel);

        foreach (var m in ActiveMonsters)
        {
            if (m.Combatant.IsAlive || m.State == MonsterAiState.Dead) continue;
            m.State = MonsterAiState.Dead;
            m.DeadAtSeconds = Clock.ElapsedSeconds;
            GrantXpWithEventBonus(m.Template.ExperienceReward);

            if (m.Template.Kind == CombatantKind.Boss)
            {
                bool firstKill = !WorldMap.KilledBossIds.Contains(m.Template.Id);
                WorldMap.CurrentBossController?.Tick(m, 0f, Events);
                WorldMap.OnBossKilled(m.Template.Id, Player);
                if (m.Template.Id == "B01")
                {
                    WorldMap.CompletedActIds.Add("ACT03");
                    WorldMap.UnlockEndgameTiers(4);
                    UnlockedWaypointIds.UnionWith(["AR01", "AR02", "AR03", "AR04", "AR05", "AR06", "AR07", "AR08", "AR09", "AR10", "AR11", "AR12", "AR13", "AR14"]);
                }
                var gemPool = Catalog.Skills.Keys.Concat(Catalog.Supports.Keys).ToList();
                var bundle = AffixAndLootGenerator.GenerateBossDrops(
                    m.Template.Id,
                    areaLevel,
                    bases,
                    affixes,
                    uniques,
                    gemPool,
                    Rng);
                foreach (var it in bundle.Items)
                {
                    GroundLoot.Add(new GroundLootEntry(it, m.Combatant.Position + new System.Numerics.Vector2(Rng.NextRange(-1f, 1f), Rng.NextRange(-0.5f, 0.5f))));
                }
                foreach (var gemId in bundle.DroppedGemIds)
                {
                    if (Catalog.Skills.ContainsKey(gemId) && !Progression.UnlockedSkillIds.Contains(gemId))
                    {
                        Progression.UnlockedSkillIds.Add(gemId);
                        LastStatusToast = $"Unlocked Skill Gem: {Loc.Key(Catalog.Skills[gemId].Name)}";
                    }
                    else if (Catalog.Supports.ContainsKey(gemId) && !Progression.UnlockedSupportIds.Contains(gemId))
                    {
                        Progression.UnlockedSupportIds.Add(gemId);
                        LastStatusToast = $"Unlocked Support Gem: {Loc.Key(Catalog.Supports[gemId].Name)}";
                    }
                }
                bool dropBossMi = firstKill || Rng.NextFloat() < 0.45f;
                if (dropBossMi)
                {
                    var bossMi = TryRollMonsterInfrequentDrop(m.Template.Id, areaLevel, guaranteedForBoss: true);
                    if (bossMi != null)
                    {
                        GroundLoot.Add(new GroundLootEntry(bossMi, m.Combatant.Position + new System.Numerics.Vector2(0.4f, -0.7f)));
                    }
                }
                GrantRandomOrbAndComponent(orbCount: 2, componentCount: 1, allowMythic: true);
                continue;
            }

            SpawnSystem.OnMonsterKilled(m, Clock);
            bool isMiniBoss = m.Template.Id.StartsWith("SB", StringComparison.OrdinalIgnoreCase);

            if (isMiniBoss)
            {
                var rareBase = AffixAndLootGenerator.SelectLevelAppropriateBase(bases, areaLevel, Rng);
                GroundLoot.Add(new GroundLootEntry(
                    AffixAndLootGenerator.GenerateItem(rareBase, ItemRarity.Rare, minIlvl + 1, affixes, Rng),
                    m.Combatant.Position + new System.Numerics.Vector2(-0.3f, 0.2f)));

                if (Rng.NextFloat() < 0.12f * lootMult && uniques.Count > 0)
                {
                    var uDef = uniques[Rng.NextInt(0, uniques.Count)];
                    if (Catalog.BaseItems.TryGetValue(uDef.BaseItemId, out var uBase))
                    {
                        GroundLoot.Add(new GroundLootEntry(
                            AffixAndLootGenerator.GenerateItem(uBase, ItemRarity.Unique, Math.Max(areaLevel, uDef.RequiredItemLevel), affixes, Rng, uDef),
                            m.Combatant.Position + new System.Numerics.Vector2(0.3f, -0.3f)));
                    }
                }
                if (Rng.NextFloat() < 0.30f)
                {
                    var mbMi = TryRollMonsterInfrequentDrop(m.Template.Id, areaLevel, guaranteedForBoss: true);
                    if (mbMi != null)
                        GroundLoot.Add(new GroundLootEntry(mbMi, m.Combatant.Position + new System.Numerics.Vector2(0.4f, 0.2f)));
                }
                GrantRandomOrbAndComponent(orbCount: Rng.NextInt(1, 3), componentCount: Rng.NextFloat() < 0.35f ? 1 : 0, allowMythic: areaLevel >= 12);
                continue;
            }

            bool isElite = m.Template.Kind == CombatantKind.EliteMonster;
            if (isElite)
            {
                if (Rng.NextFloat() < 0.14f)
                {
                    var eliteMi = TryRollMonsterInfrequentDrop(m.Template.Id, areaLevel, guaranteedForBoss: true);
                    if (eliteMi != null)
                        GroundLoot.Add(new GroundLootEntry(eliteMi, m.Combatant.Position + new System.Numerics.Vector2(0.3f, 0.2f)));
                }
                if (Rng.NextFloat() < 0.45f)
                {
                    var rarity = AffixAndLootGenerator.RollRarity(Rng, 150, 450, (int)MathF.Round(370f * lootMult), (int)MathF.Round(30f * lootMult));
                    DropRolledItem(rarity, m.Combatant.Position, bases, affixes, uniques, areaLevel, minIlvl);
                }
                if (Rng.NextFloat() < 0.25f)
                    GrantRandomOrbAndComponent(orbCount: 1, componentCount: Rng.NextFloat() < 0.40f ? 1 : 0, allowMythic: areaLevel >= 12);
            }
            else
            {
                var mobMi = TryRollMonsterInfrequentDrop(m.Template.Id, areaLevel, guaranteedForBoss: false);
                if (mobMi != null)
                {
                    GroundLoot.Add(new GroundLootEntry(mobMi, m.Combatant.Position + new System.Numerics.Vector2(0.3f, 0.2f)));
                }
                else if (Rng.NextFloat() < 0.16f)
                {
                    var rarity = AffixAndLootGenerator.RollRarity(Rng, 450, 420, (int)MathF.Round(125f * lootMult), (int)MathF.Round(5f * lootMult));
                    DropRolledItem(rarity, m.Combatant.Position, bases, affixes, uniques, areaLevel, minIlvl);
                }
                if (Rng.NextFloat() < 0.08f)
                    GrantRandomOrbAndComponent(orbCount: 1, componentCount: Rng.NextFloat() < 0.25f ? 1 : 0, allowMythic: false);
            }
        }
    }

    private void DropRolledItem(
        ItemRarity rarity,
        System.Numerics.Vector2 pos,
        IReadOnlyList<BaseItemData> bases,
        IReadOnlyList<AffixData> affixes,
        IReadOnlyList<UniqueItemData> uniques,
        int areaLevel,
        int minIlvl)
    {
        if (rarity == ItemRarity.Unique && uniques.Count > 0)
        {
            var eligibleUniques = uniques.Where(u => u.RequiredItemLevel <= areaLevel + 5).ToList();
            var uDef = (eligibleUniques.Count > 0 ? eligibleUniques : uniques)[Rng.NextInt(0, eligibleUniques.Count > 0 ? eligibleUniques.Count : uniques.Count)];
            if (Catalog.BaseItems.TryGetValue(uDef.BaseItemId, out var uBase))
            {
                GroundLoot.Add(new GroundLootEntry(
                    AffixAndLootGenerator.GenerateItem(uBase, ItemRarity.Unique, Math.Max(areaLevel, uDef.RequiredItemLevel), affixes, Rng, uDef),
                    pos));
                AddFloatingNumber("UNIQUE DROP!", pos, isCritical: true, isDot: false, isImmune: false);
                return;
            }
            rarity = ItemRarity.Rare;
        }
        var selectedBase = AffixAndLootGenerator.SelectLevelAppropriateBase(bases, areaLevel, Rng);
        var rolled = AffixAndLootGenerator.GenerateItem(selectedBase, rarity, minIlvl, affixes, Rng);
        GroundLoot.Add(new GroundLootEntry(rolled, pos));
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

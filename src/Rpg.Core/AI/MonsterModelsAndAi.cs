using System.Numerics;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Modifiers;
using Rpg.Core.Skills;
using Rpg.Core.Stats;

namespace Rpg.Core.AI;

public enum MonsterAiState
{
    Idle,
    Chase,
    Windup,
    Casting,
    Recovery,
    Retreat,
    Stunned,
    Dead
}

public enum MonsterAiBehavior
{
    Aggressive,
    Defensive,
    Ranged,
    Boss
}

public enum MonsterModScope
{
    Defensive,
    Offensive,
    OnDeath,
    Aura,
    OnHit,
    ControlImmune,
    Damage
}

public sealed record MonsterSkillEntry
{
    public string SkillId { get; init; } = string.Empty;
    public float Weight { get; init; } = 1f;
    public float MinRangeMeters { get; init; }
    public float MaxRangeMeters { get; init; } = 3f;
    public float IdealRangeMeters { get; init; } = 1.8f;
    public int WindupMs { get; init; } = 450;
    public int RecoveryMs { get; init; } = 300;
    public float CooldownSeconds { get; init; } = 2.0f;
    public float DamageScale { get; init; } = 1.0f;
    public DamageType DamageType { get; init; } = DamageType.Physical;
    public float ExecuteTargetHpBelow { get; init; } = 1.0f;
    public int UnlockPhase { get; init; } = 1;
}

public sealed record MonsterModData
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public MonsterModScope Scope { get; init; } = MonsterModScope.Offensive;
    public int Weight { get; init; } = 100;
    public IReadOnlyList<Modifier> Modifiers { get; init; } = [];
    public IReadOnlyList<SkillEffectDef> Effects { get; init; } = [];
    public IReadOnlyList<string> AllowedTags { get; init; } = [];
}

public sealed record MonsterData
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public CombatantKind Kind { get; init; } = CombatantKind.NormalMonster;
    public float MaxHealth { get; init; } = 150f;
    public float BaseDamage { get; init; } = 14f;
    public float AttackSpeed { get; init; } = 1.0f;
    public IReadOnlyDictionary<DamageType, float> BaseResistances { get; init; } = new Dictionary<DamageType, float>();
    public float MoveSpeedMeters { get; init; } = 3.2f;
    public float AggroRadiusMeters { get; init; } = 12f;
    public float LeashRadiusMeters { get; init; } = 30f;
    public long ExperienceReward { get; init; } = 30;
    public int SpawnCost { get; init; } = 1;
    public float RetreatThreshold { get; init; }
    public bool CanFlee { get; init; }
    public bool HasBasicAttack { get; init; } = true;
    public int CastGapMs { get; init; } = 200;
    public bool IsImmuneToStun { get; init; }
    public bool IsImmuneToFreeze { get; init; }
    public MonsterAiBehavior AiBehavior { get; init; } = MonsterAiBehavior.Aggressive;
    public IReadOnlyList<string> SkillIds { get; init; } = [];
    public IReadOnlyList<MonsterSkillEntry> SkillEntries { get; init; } = [];
    public IReadOnlyList<float> PhaseThresholds { get; init; } = [];
}

public enum AiIntentKind
{
    MoveIntent,
    CastIntent,
    BasicAttackIntent,
    LeashResetIntent,
    StateTransitionIntent
}

public sealed record AiIntent(
    Guid MonsterId,
    AiIntentKind Kind,
    Vector2 TargetPosition,
    Guid? TargetEntityId = null,
    MonsterSkillEntry? Skill = null,
    MonsterAiState? FromState = null,
    MonsterAiState? ToState = null);

/// <summary>
/// Per-monster entity combining Combatant stats, AI blackboard, threat table, and state machine (`15` §2–§4).
/// </summary>
public sealed class MonsterEntity
{
    private readonly Dictionary<string, double> _skillCooldownReadyAt = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, float> _threatTable = new();

    public required Combatant Combatant { get; init; }
    public required MonsterData Template { get; init; }
    public Vector2 SpawnPosition { get; set; }
    public MonsterAiState State { get; set; } = MonsterAiState.Idle;
    public Guid? CurrentTargetId { get; set; }
    public double StateRemainingSeconds { get; set; }
    public bool IsReturningToSpawn { get; set; }
    public int EntityIndex { get; init; }
    public MonsterSkillEntry? PendingSkill { get; set; }
    public List<string> AppliedModIds { get; } = [];
    public double DeadAtSeconds { get; set; } = -1.0;

    public IReadOnlyDictionary<Guid, float> ThreatTable => _threatTable;

    public static MonsterEntity CreateScaled(
        MonsterData template,
        int level,
        Vector2 spawnPos,
        int entityIndex,
        IReadOnlyList<Modifier>? mapModifiers = null,
        IReadOnlyList<MonsterModData>? eliteMods = null)
    {
        float hpScale = ComputeLevelHpScale(level, template.Kind);
        float dmgScale = ComputeLevelDmgScale(level);

        var combatant = new Combatant(template.Name, template.Kind, level)
        {
            BaseHealthOverride = template.MaxHealth * hpScale,
            BaseManaOverride = 100f,
            BaseMoveSpeed = template.MoveSpeedMeters,
            Position = spawnPos
        };

        if (template.BaseResistances.Count > 0)
        {
            combatant.SetBaseResistances(template.BaseResistances);
        }

        var innate = new List<Modifier>
        {
            new()
            {
                Id = $"{template.Id}_DMG_SCALE",
                Type = ModifierType.DamageMultiplier,
                Mode = ModifierMode.More,
                AppliesTo = "All",
                Value = dmgScale - 1f
            }
        };

        if (mapModifiers != null)
        {
            innate.AddRange(mapModifiers);
        }

        var appliedIds = new List<string>();
        if (eliteMods != null)
        {
            foreach (var mm in eliteMods)
            {
                appliedIds.Add(mm.Id);
                innate.AddRange(mm.Modifiers);
                if (mm.Scope == MonsterModScope.ControlImmune)
                {
                    combatant.SetStatusModifiers(mm.Modifiers);
                }
            }
        }

        combatant.SetInnateModifiers(innate);
        combatant.RestoreFullResources();

        var entity = new MonsterEntity
        {
            Combatant = combatant,
            Template = template,
            SpawnPosition = spawnPos,
            EntityIndex = entityIndex
        };
        entity.AppliedModIds.AddRange(appliedIds);
        return entity;
    }

    /// <summary>`19` §3.3 HP scaling keeping TTK balanced at lv 1/10/40/80.</summary>
    public static float ComputeLevelHpScale(int level, CombatantKind kind)
    {
        float baseScale = 1f + Math.Max(0, level - 1) * 0.14f + MathF.Pow(Math.Max(0, level - 1), 1.35f) * 0.04f;
        return kind switch
        {
            CombatantKind.EliteMonster => baseScale * 1.35f,
            CombatantKind.Boss => Math.Max(1f, 1f + (level - 1) * 0.06f),
            _ => baseScale
        };
    }

    public static float ComputeLevelDmgScale(int level)
        => 1f + Math.Max(0, level - 1) * 0.06f;

    public void RegisterThreat(Guid attackerId, float amount, double nowSeconds)
    {
        if (State == MonsterAiState.Dead || Combatant.IsImmuneToDamage) return;
        _threatTable.TryGetValue(attackerId, out float existing);
        _threatTable[attackerId] = existing + MathF.Max(1f, amount);
        CurrentTargetId ??= attackerId;

        if (State == MonsterAiState.Idle)
        {
            State = MonsterAiState.Chase;
            Combatant.MarkCombatAction(nowSeconds);
        }
    }

    public void DecayThreat(float dt)
    {
        if (_threatTable.Count == 0) return;
        float factor = MathF.Pow(0.9f, dt);
        var keys = _threatTable.Keys.ToList();
        foreach (var k in keys)
        {
            float v = _threatTable[k] * factor;
            if (v < 0.05f) _threatTable.Remove(k);
            else _threatTable[k] = v;
        }
    }

    public bool IsSkillReady(string skillId, double nowSeconds)
        => !_skillCooldownReadyAt.TryGetValue(skillId, out double readyAt) || nowSeconds >= readyAt;

    public float GetSkillCooldownRemaining(string skillId, double nowSeconds)
        => _skillCooldownReadyAt.TryGetValue(skillId, out double readyAt) ? MathF.Max(0f, (float)(readyAt - nowSeconds)) : 0f;

    public void PutSkillOnCooldown(string skillId, float cooldownSeconds, double nowSeconds)
        => _skillCooldownReadyAt[skillId] = nowSeconds + cooldownSeconds;

    public void ResetCooldownsAndThreat()
    {
        _skillCooldownReadyAt.Clear();
        _threatTable.Clear();
        CurrentTargetId = null;
        PendingSkill = null;
        IsReturningToSpawn = false;
    }
}

/// <summary>
/// Rolls distinct MonsterMod entries for Elite monsters without duplicates (`15` §6.2, Test A15).
/// </summary>
public static class MonsterModRoller
{
    public static List<MonsterModData> RollForElite(IReadOnlyList<MonsterModData> pool, SeededRng rng, int count = 2)
    {
        if (pool.Count == 0 || count <= 0) return [];
        var available = pool.ToList();
        var picked = new List<MonsterModData>(count);

        for (int i = 0; i < count && available.Count > 0; i++)
        {
            int totalWeight = available.Sum(m => Math.Max(1, m.Weight));
            int roll = rng.NextInt(0, totalWeight);
            int acc = 0;
            int idx = available.Count - 1;
            for (int j = 0; j < available.Count; j++)
            {
                acc += Math.Max(1, available[j].Weight);
                if (roll < acc)
                {
                    idx = j;
                    break;
                }
            }
            picked.Add(available[idx]);
            available.RemoveAt(idx);
        }

        return picked;
    }
}

/// <summary>
/// Fixed-cell uniform spatial hash grid for fast proximity queries (`15` §8, Test A12).
/// </summary>
public sealed class SpatialHashGrid
{
    private readonly float _cellSize;
    private readonly Dictionary<(int X, int Y), List<MonsterEntity>> _cells = new();

    public SpatialHashGrid(float cellSizeMeters = 6.0f)
    {
        _cellSize = MathF.Max(1.0f, cellSizeMeters);
    }

    public void Clear() => _cells.Clear();

    public void Insert(MonsterEntity entity)
    {
        var key = ToCell(entity.Combatant.Position);
        if (!_cells.TryGetValue(key, out var list))
        {
            list = [];
            _cells[key] = list;
        }
        list.Add(entity);
    }

    public void Rebuild(IEnumerable<MonsterEntity> entities)
    {
        Clear();
        foreach (var e in entities)
        {
            if (e.State != MonsterAiState.Dead && e.Combatant.IsAlive)
            {
                Insert(e);
            }
        }
    }

    public List<MonsterEntity> QueryRadius(Vector2 center, float radiusMeters)
    {
        var results = new List<MonsterEntity>();
        float rSq = radiusMeters * radiusMeters;
        int cellRadius = (int)MathF.Ceiling(radiusMeters / _cellSize);
        var c = ToCell(center);

        for (int dy = -cellRadius; dy <= cellRadius; dy++)
        {
            for (int dx = -cellRadius; dx <= cellRadius; dx++)
            {
                if (!_cells.TryGetValue((c.X + dx, c.Y + dy), out var bucket)) continue;
                foreach (var entity in bucket)
                {
                    if (Vector2.DistanceSquared(center, entity.Combatant.Position) <= rSq)
                    {
                        results.Add(entity);
                    }
                }
            }
        }

        return results;
    }

    private (int X, int Y) ToCell(Vector2 pos)
        => ((int)MathF.Floor(pos.X / _cellSize), (int)MathF.Floor(pos.Y / _cellSize));
}

/// <summary>
/// Manages boss phases (100-67 / 66-33 / 33-0), Phase 3 10s immune / 5s vulnerable channel cycle,
/// arena door lock contract (`23` §3.4), and deterministic reset on wipe (`15` §7, Tests A9-A11, T-ACT6).
/// </summary>
public sealed class BossController
{
    public const float Phase3ImmuneSeconds = 10.0f;
    public const float Phase3VulnerableSeconds = 5.0f;

    public int CurrentPhase { get; private set; } = 1;
    public bool IsAggroLocked { get; private set; }
    public bool AreArenaDoorsLocked { get; private set; }
    public bool IsBossDefeated { get; private set; }
    public bool Phase2AddsSpawned { get; private set; }
    public bool IsInPhase3ImmuneWindow { get; private set; }
    public double Phase3CycleElapsed { get; private set; }
    public int PhaseTransitionCount { get; private set; }

    public int MaxPhases { get; }
    public IReadOnlyList<float> PhaseThresholds { get; }

    public BossController(IReadOnlyList<float>? phaseThresholds = null)
    {
        PhaseThresholds = phaseThresholds is { Count: > 0 } ? phaseThresholds : [0.66f, 0.33f];
        MaxPhases = PhaseThresholds.Count + 1;
    }

    public void OnBossAggro(MonsterEntity boss, EventBus events)
    {
        if (IsAggroLocked || IsBossDefeated) return;
        IsAggroLocked = true;
        AreArenaDoorsLocked = true;
        events.Publish(new CombatEvent(CombatEventKind.BossAggro, boss.Combatant.Id, boss.Combatant.Id, RefId: boss.Template.Id), boss.Combatant, boss.Combatant);
    }

    public void Tick(MonsterEntity boss, float dt, EventBus events)
    {
        if (!boss.Combatant.IsAlive || boss.State == MonsterAiState.Dead)
        {
            if (!IsBossDefeated)
            {
                IsBossDefeated = true;
                AreArenaDoorsLocked = false;
                boss.Combatant.IsImmuneToDamage = false;
            }
            return;
        }

        float hpRatio = boss.Combatant.MaxHealth > 0f ? boss.Combatant.Health / boss.Combatant.MaxHealth : 0f;

        // Monotonic forward phase advancement only (`15` §7.2, Test A10: healing back above 66% does not revert or re-trigger!)
        int desiredPhase = 1;
        for (int i = 0; i < PhaseThresholds.Count; i++)
        {
            if (hpRatio <= PhaseThresholds[i])
            {
                desiredPhase = i + 2;
            }
        }

        while (CurrentPhase < desiredPhase && CurrentPhase < MaxPhases)
        {
            CurrentPhase++;
            PhaseTransitionCount++;
            events.Publish(
                new CombatEvent(CombatEventKind.BossPhaseChanged, boss.Combatant.Id, boss.Combatant.Id, Phase: CurrentPhase, RefId: boss.Template.Id),
                boss.Combatant, boss.Combatant);

            if (CurrentPhase == 2 && !Phase2AddsSpawned)
            {
                Phase2AddsSpawned = true;
                boss.Combatant.AddTemporaryModifier(new Modifier
                {
                    Id = $"{boss.Template.Id}_PHASE2_HASTE",
                    Type = ModifierType.AttackSpeed,
                    Mode = ModifierMode.Increased,
                    AppliesTo = "Attack",
                    Value = 0.15f
                });
            }
            else if (CurrentPhase == 3)
            {
                Phase3CycleElapsed = 0.0;
                IsInPhase3ImmuneWindow = true;
                boss.Combatant.IsImmuneToDamage = true;
            }
        }

        // Phase 3 immunity cycle: 10s Immune -> 5s Vulnerable repeat (`15` §7.4, Test A11)
        if (CurrentPhase >= 3 && MaxPhases >= 3)
        {
            Phase3CycleElapsed += dt;
            double cycleLen = Phase3ImmuneSeconds + Phase3VulnerableSeconds;
            double posInCycle = Phase3CycleElapsed % cycleLen;
            bool shouldBeImmune = posInCycle < Phase3ImmuneSeconds;
            IsInPhase3ImmuneWindow = shouldBeImmune;
            boss.Combatant.IsImmuneToDamage = shouldBeImmune;
        }
        else
        {
            IsInPhase3ImmuneWindow = false;
            boss.Combatant.IsImmuneToDamage = false;
        }
    }

    public void ResetOnPlayerWipe(MonsterEntity boss, Vector2 spawnPos)
    {
        CurrentPhase = 1;
        IsAggroLocked = false;
        AreArenaDoorsLocked = false;
        Phase2AddsSpawned = false;
        IsInPhase3ImmuneWindow = false;
        Phase3CycleElapsed = 0.0;

        boss.ResetCooldownsAndThreat();
        boss.Combatant.IsImmuneToDamage = false;
        boss.Combatant.ClearTemporaryModifiers();
        boss.Combatant.Position = spawnPos;
        boss.Combatant.RestoreFullResources();
        boss.State = MonsterAiState.Idle;
    }
}

/// <summary>
/// Pure-C# 60 Hz Enemy AI finite state machine (`15` §2–§8, Tests A1–A15).
/// </summary>
public sealed class EnemyAiSystem
{
    public const float ClosePerceptionRadiusMeters = 30.0f;

    public List<AiIntent> Tick(
        float dt,
        GameClock clock,
        Combatant player,
        IReadOnlyList<MonsterEntity> monsters,
        SeededRng rng,
        EventBus events,
        Func<Vector2, Vector2, bool>? hasLineOfSight = null,
        BossController? bossController = null)
    {
        var intents = new List<AiIntent>();
        long tick = clock.TickCount;

        foreach (var monster in monsters)
        {
            if (monster.State == MonsterAiState.Dead || !monster.Combatant.IsAlive)
            {
                if (monster.State != MonsterAiState.Dead)
                {
                    var prev = monster.State;
                    monster.State = MonsterAiState.Dead;
                    monster.DeadAtSeconds = clock.ElapsedSeconds;
                    intents.Add(new AiIntent(monster.Combatant.Id, AiIntentKind.StateTransitionIntent, monster.Combatant.Position, FromState: prev, ToState: MonsterAiState.Dead));
                }
                continue;
            }

            // Crowd-control interruption (`15` §3.1: AI cannot self-cancel Windup, only Stun/Freeze interrupts)
            if (monster.Combatant.IsStunned || monster.Combatant.IsFrozen)
            {
                if (monster.State != MonsterAiState.Stunned)
                {
                    var prev = monster.State;
                    monster.State = MonsterAiState.Stunned;
                    monster.PendingSkill = null;
                    monster.StateRemainingSeconds = 0.5;
                    intents.Add(new AiIntent(monster.Combatant.Id, AiIntentKind.StateTransitionIntent, monster.Combatant.Position, FromState: prev, ToState: MonsterAiState.Stunned));
                }
                continue;
            }

            if (monster.State == MonsterAiState.Stunned)
            {
                TransitionState(monster, MonsterAiState.Chase, intents);
            }

            monster.DecayThreat(dt);

            float distToSpawn = Vector2.Distance(monster.Combatant.Position, monster.SpawnPosition);
            float distToPlayer = Vector2.Distance(monster.Combatant.Position, player.Position);

            // Leash check (> 30m returns to spawn and heals to full) (`15` §4.1, Test A2)
            if (monster.State != MonsterAiState.Idle &&
                !monster.IsReturningToSpawn &&
                distToSpawn > monster.Template.LeashRadiusMeters)
            {
                monster.IsReturningToSpawn = true;
                monster.PendingSkill = null;
                TransitionState(monster, MonsterAiState.Chase, intents);
            }

            if (monster.IsReturningToSpawn)
            {
                var dir = monster.SpawnPosition - monster.Combatant.Position;
                float len = dir.Length();
                float step = monster.Combatant.Derived.MaxHealth > 0 ? monster.Template.MoveSpeedMeters * 1.4f * dt : 0f;
                if (len <= MathF.Max(0.5f, step))
                {
                    monster.Combatant.Position = monster.SpawnPosition;
                    monster.Combatant.RestoreFullResources();
                    monster.ResetCooldownsAndThreat();
                    TransitionState(monster, MonsterAiState.Idle, intents);
                    intents.Add(new AiIntent(monster.Combatant.Id, AiIntentKind.LeashResetIntent, monster.SpawnPosition));
                }
                else
                {
                    monster.Combatant.Position += Vector2.Normalize(dir) * step;
                    intents.Add(new AiIntent(monster.Combatant.Id, AiIntentKind.MoveIntent, monster.SpawnPosition));
                }
                continue;
            }

            if (monster.Template.Kind == CombatantKind.Boss && bossController != null && monster.State != MonsterAiState.Idle)
            {
                bossController.Tick(monster, dt, events);
            }

            switch (monster.State)
            {
                case MonsterAiState.Idle:
                    // Staggered perception (`15` §2.2, Test A13): within 30m every tick, beyond 30m every 10 ticks
                    bool shouldCheckPerception = distToPlayer <= ClosePerceptionRadiusMeters || (tick + monster.EntityIndex) % 10 == 0;
                    if (shouldCheckPerception &&
                        player.IsAlive &&
                        distToPlayer <= monster.Template.AggroRadiusMeters &&
                        (hasLineOfSight == null || hasLineOfSight(monster.Combatant.Position, player.Position)))
                    {
                        monster.RegisterThreat(player.Id, 10f, clock.ElapsedSeconds);
                        if (monster.Template.Kind == CombatantKind.Boss)
                        {
                            bossController?.OnBossAggro(monster, events);
                        }
                        intents.Add(new AiIntent(monster.Combatant.Id, AiIntentKind.StateTransitionIntent, monster.Combatant.Position, player.Id, FromState: MonsterAiState.Idle, ToState: MonsterAiState.Chase));
                    }
                    break;

                case MonsterAiState.Chase:
                    if (!player.IsAlive)
                    {
                        monster.ResetCooldownsAndThreat();
                        TransitionState(monster, MonsterAiState.Idle, intents);
                        break;
                    }

                    // Retreat check before re-engaging (`15` §3)
                    float hpRatio = monster.Combatant.MaxHealth > 0f ? monster.Combatant.Health / monster.Combatant.MaxHealth : 1f;
                    if (monster.Template.CanFlee && hpRatio < monster.Template.RetreatThreshold)
                    {
                        monster.StateRemainingSeconds = 1.5;
                        TransitionState(monster, MonsterAiState.Retreat, intents);
                        break;
                    }

                    var selectedSkill = SelectSkill(monster, player, distToPlayer, clock.ElapsedSeconds, rng, bossController?.CurrentPhase ?? 1);
                    if (selectedSkill != null)
                    {
                        monster.PendingSkill = selectedSkill;
                        monster.StateRemainingSeconds = Math.Max(0.01f, selectedSkill.WindupMs / 1000f);
                        TransitionState(monster, MonsterAiState.Windup, intents);
                    }
                    else if (distToPlayer <= 1.8f && monster.Template.HasBasicAttack)
                    {
                        var basicSkill = new MonsterSkillEntry
                        {
                            SkillId = "BASIC_MELEE",
                            MaxRangeMeters = 2.0f,
                            WindupMs = 250,
                            RecoveryMs = Math.Max(200, monster.Template.CastGapMs),
                            CooldownSeconds = 1f / MathF.Max(0.2f, monster.Template.AttackSpeed),
                            DamageScale = 1.0f,
                            DamageType = DamageType.Physical
                        };
                        monster.PendingSkill = basicSkill;
                        monster.StateRemainingSeconds = basicSkill.WindupMs / 1000f;
                        TransitionState(monster, MonsterAiState.Windup, intents);
                    }
                    else
                    {
                        var toPlayer = player.Position - monster.Combatant.Position;
                        if (toPlayer.LengthSquared() > 0.001f)
                        {
                            float moveStep = monster.Template.MoveSpeedMeters * dt;
                            monster.Combatant.Position += Vector2.Normalize(toPlayer) * MathF.Min(moveStep, toPlayer.Length());
                            intents.Add(new AiIntent(monster.Combatant.Id, AiIntentKind.MoveIntent, player.Position, player.Id));
                        }
                    }
                    break;

                case MonsterAiState.Windup:
                    monster.StateRemainingSeconds -= dt;
                    if (monster.StateRemainingSeconds <= 0.0)
                    {
                        TransitionState(monster, MonsterAiState.Casting, intents);
                        // Casting fires exactly once on transition (`15` §3.1)
                        var castSkill = monster.PendingSkill;
                        if (castSkill != null && player.IsAlive)
                        {
                            monster.PutSkillOnCooldown(castSkill.SkillId, castSkill.CooldownSeconds, clock.ElapsedSeconds);
                            intents.Add(new AiIntent(monster.Combatant.Id, AiIntentKind.CastIntent, player.Position, player.Id, castSkill));
                        }
                        monster.StateRemainingSeconds = Math.Max(0.2, (castSkill?.RecoveryMs ?? monster.Template.CastGapMs) / 1000.0);
                        monster.PendingSkill = null;
                        TransitionState(monster, MonsterAiState.Recovery, intents);
                    }
                    break;

                case MonsterAiState.Recovery:
                    monster.StateRemainingSeconds -= dt;
                    if (monster.StateRemainingSeconds <= 0.0)
                    {
                        float postRatio = monster.Combatant.MaxHealth > 0f ? monster.Combatant.Health / monster.Combatant.MaxHealth : 1f;
                        var nextState = (monster.Template.CanFlee && postRatio < monster.Template.RetreatThreshold)
                            ? MonsterAiState.Retreat
                            : MonsterAiState.Chase;
                        if (nextState == MonsterAiState.Retreat) monster.StateRemainingSeconds = 1.2;
                        TransitionState(monster, nextState, intents);
                    }
                    break;

                case MonsterAiState.Retreat:
                    monster.StateRemainingSeconds -= dt;
                    var awayDir = monster.Combatant.Position - player.Position;
                    if (awayDir.LengthSquared() > 0.001f)
                    {
                        monster.Combatant.Position += Vector2.Normalize(awayDir) * monster.Template.MoveSpeedMeters * dt;
                        intents.Add(new AiIntent(monster.Combatant.Id, AiIntentKind.MoveIntent, monster.Combatant.Position, player.Id));
                    }
                    if (monster.StateRemainingSeconds <= 0.0)
                    {
                        TransitionState(monster, MonsterAiState.Chase, intents);
                    }
                    break;
            }
        }

        return intents;
    }

    private static MonsterSkillEntry? SelectSkill(
        MonsterEntity monster,
        Combatant target,
        float distance,
        double nowSeconds,
        SeededRng rng,
        int bossPhase)
    {
        if (monster.Template.SkillEntries.Count == 0) return null;

        float targetHpRatio = target.MaxHealth > 0f ? target.Health / target.MaxHealth : 1f;
        MonsterSkillEntry? best = null;
        float bestScore = -1f;

        foreach (var entry in monster.Template.SkillEntries)
        {
            if (entry.UnlockPhase > bossPhase) continue;
            if (!monster.IsSkillReady(entry.SkillId, nowSeconds)) continue;
            if (distance < entry.MinRangeMeters || distance > entry.MaxRangeMeters) continue;
            if (targetHpRatio > entry.ExecuteTargetHpBelow) continue;

            float span = MathF.Max(0.5f, (entry.MaxRangeMeters - entry.MinRangeMeters) * 0.5f);
            float rangeFit = Math.Clamp(1.0f - MathF.Abs(distance - entry.IdealRangeMeters) / span, 0.1f, 1.0f);
            float hpFit = entry.ExecuteTargetHpBelow < 0.99f ? 1.5f : 1.0f;
            float score = entry.Weight * rangeFit * hpFit * (1.0f + rng.NextFloat() * 0.01f);

            if (score > bestScore)
            {
                bestScore = score;
                best = entry;
            }
        }

        return best;
    }

    private static void TransitionState(MonsterEntity m, MonsterAiState to, List<AiIntent> intents)
    {
        var from = m.State;
        if (from == to) return;
        m.State = to;
        intents.Add(new AiIntent(m.Combatant.Id, AiIntentKind.StateTransitionIntent, m.Combatant.Position, m.CurrentTargetId, FromState: from, ToState: to));
    }
}

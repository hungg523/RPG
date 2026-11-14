using System.Numerics;
using Rpg.Core.AI;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Items;
using Rpg.Core.Modifiers;
using Rpg.Core.Stats;
using Rpg.Core.Status;

namespace Rpg.Core.World;

public enum MapKind
{
    Campaign,
    Dungeon,
    EndgameMap
}

public enum MapLayoutKey
{
    Linear,
    Rooms,
    Hub,
    ArenaSingle,
    Crossroads
}

public enum MapSizePreset
{
    Small,
    Medium,
    Large
}

public enum RespawnPolicy
{
    OnEnter,
    Never
}

public enum ExitGateType
{
    None,
    BossAlive,
    ActCompleted,
    QuestFlag
}

public sealed record MapExitDef(string ToAreaId, ExitGateType Gate = ExitGateType.None);

public sealed record MapData
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public MapKind Kind { get; init; } = MapKind.Campaign;
    public int RecommendedLevel { get; init; } = 1;
    public string Tileset { get; init; } = "fields";
    public MapLayoutKey Layout { get; init; } = MapLayoutKey.Linear;
    public MapSizePreset SizePreset { get; init; } = MapSizePreset.Medium;
    public int SpawnBudget { get; init; } = 20;
    public string SpawnTableId { get; init; } = string.Empty;
    public string LootTableId { get; init; } = string.Empty;
    public bool MapModifiersAllowed { get; init; }
    public int MaxMapModifiers { get; init; } = 5;
    public bool MapModifiersApplyToBoss { get; init; } = true;
    public RespawnPolicy RespawnPolicy { get; init; } = RespawnPolicy.OnEnter;
    public IReadOnlyList<MapExitDef> Exits { get; init; } = [];
    public string? BossId { get; init; }
    public IReadOnlyList<string> AchievementIds { get; init; } = [];
    public int EndgameTierBase { get; init; } = 20;
    public IReadOnlyList<Vector2> SpawnPoints { get; init; } = [];
    public IReadOnlyList<Vector2> Checkpoints { get; init; } = [];
    public string VignetteKey { get; init; } = string.Empty;
    public string MotifKey { get; init; } = string.Empty;
}

public enum ActGateType
{
    None,
    ActCompleted,
    ExitReached
}

public enum ActCompletionType
{
    ExitReached,
    BossKilled,
    AreaCleared
}

public sealed record ActUnlockDef(string Kind, string RefId);

public sealed record ActData
{
    public string Id { get; init; } = string.Empty;
    public string TitleKey { get; init; } = string.Empty;
    public int Order { get; init; }
    public IReadOnlyList<string> AreaIds { get; init; } = [];
    public ActGateType GateInType { get; init; } = ActGateType.None;
    public string GateInRefId { get; init; } = string.Empty;
    public ActCompletionType CompletionType { get; init; } = ActCompletionType.ExitReached;
    public string CompletionRefId { get; init; } = string.Empty;
    public IReadOnlyList<ActUnlockDef> Unlocks { get; init; } = [];
    public string FlavorKey { get; init; } = string.Empty;
}

public sealed record LootTableEntry(string RefId, int Weight, int MinCount = 1, int MaxCount = 1, int MinItemLevel = 1);

public sealed record BossGuarantees(int Unique = 1, int Rare = 3, int SkillGem = 1);

public sealed record LootTableData
{
    public string Id { get; init; } = string.Empty;
    public string Kind { get; init; } = "Loot"; // "Loot" or "Spawn"
    public float BaseDropChance { get; init; } = 0.35f;
    public int CommonWeight { get; init; } = 600;
    public int MagicWeight { get; init; } = 300;
    public int RareWeight { get; init; } = 95;
    public int UniqueWeight { get; init; } = 5;
    public IReadOnlyList<LootTableEntry> Entries { get; init; } = [];
    public BossGuarantees? BossGuarantees { get; init; }
}

public enum MapModifierScope
{
    Monster,
    Player,
    Loot
}

public sealed record MapModifierData
{
    public string Id { get; init; } = string.Empty;
    public string NameKey { get; init; } = string.Empty;
    public MapModifierScope Scope { get; init; } = MapModifierScope.Monster;
    public required Modifier Modifier { get; init; }
    public int Weight { get; init; } = 100;
    public string RequiresMapFlag { get; init; } = "mapModifiersAllowed";
}

public sealed record HazardData
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public IReadOnlyList<string> AreaIds { get; init; } = [];
    public float WindupSeconds { get; init; } = 0.7f;
    public float ActiveSeconds { get; init; } = 2.0f;
    public float CooldownSeconds { get; init; } = 5.0f;
    public float RadiusMeters { get; init; } = 3.0f;
    public float LineWidthMeters { get; init; }
    public DamageType DamageType { get; init; } = DamageType.Fire;
    public float BaseDamage { get; init; } = 30f;
    public float TickDpsMaxEhpFraction { get; init; }
    public string StatusId { get; init; } = string.Empty;
    public float StatusDurationSeconds { get; init; } = 4.0f;
}

public enum AchievementCategory
{
    Combat,
    Progression,
    Loot,
    Endgame,
    Secrets
}

public sealed record AchievementRequirement(
    string Event,
    int Count = 1,
    string RefId = "",
    int Modifiers = 0);

public sealed record AchievementData
{
    public string Id { get; init; } = string.Empty;
    public string NameKey { get; init; } = string.Empty;
    public string DescriptionKey { get; init; } = string.Empty;
    public AchievementCategory Category { get; init; } = AchievementCategory.Combat;
    public bool Hidden { get; init; }
    public IReadOnlyList<AchievementRequirement> Requirements { get; init; } = [];
    public string RewardTextKey { get; init; } = string.Empty;
}

public enum LoreKind
{
    Area,
    Monster,
    Boss,
    Item,
    Faction,
    LoreFragment,
    Tip
}

public sealed record LoreEntryData
{
    public string Id { get; init; } = string.Empty;
    public LoreKind Kind { get; init; }
    public string Name { get; init; } = string.Empty;
    public string BodyKey { get; init; } = string.Empty;
    public string IntroKey { get; init; } = string.Empty;
    public string UnlockEvent { get; init; } = "AreaEntered";
    public string UnlockRefId { get; init; } = string.Empty;
    public bool Hidden { get; init; }
    public int MaxWords { get; init; } = 80;
}

/// <summary>
/// Deterministic budget-controlled wave spawner & 10s OOC game-clock respawn manager (`16` §3, Tests W1–W3, W12).
/// </summary>
public sealed class SpawnSystem
{
    public const float MinSpawnDistanceFromPlayerMeters = 8.0f;
    public const int MaxActiveMonsters = 20;
    public const double RespawnDelaySeconds = 10.0;

    private readonly List<MonsterEntity> _activeMonsters = [];
    private readonly List<(MonsterData Template, Vector2 SpawnPos, double DeadAt)> _respawnQueue = [];
    private int _spentBudget;
    private int _nextEntityIdx = 1;

    public IReadOnlyList<MonsterEntity> ActiveMonsters => _activeMonsters;
    public int SpentBudget => _spentBudget;

    public List<MonsterEntity> SpawnInitialAreaWaves(
        MapData map,
        LootTableData spawnTable,
        IReadOnlyDictionary<string, MonsterData> monsters,
        Vector2 playerPosition,
        int monsterLevel,
        SeededRng areaRng,
        IReadOnlyList<Modifier> monsterMapMods,
        IReadOnlyList<MonsterModData> eliteModPool)
    {
        _activeMonsters.Clear();
        _respawnQueue.Clear();
        _spentBudget = 0;

        var points = map.SpawnPoints.Count > 0
            ? map.SpawnPoints
            : [new Vector2(18f, 0f), new Vector2(26f, 6f), new Vector2(34f, -4f), new Vector2(44f, 0f)];

        int pointCursor = 0;
        int guard = 0;

        while (_spentBudget < map.SpawnBudget &&
               _activeMonsters.Count < MaxActiveMonsters &&
               guard < 200 &&
               spawnTable.Entries.Count > 0)
        {
            guard++;
            var entry = PickWeightedEntry(spawnTable.Entries, areaRng);
            if (!monsters.TryGetValue(entry.RefId, out var tmpl)) continue;
            if (tmpl.Kind == CombatantKind.Boss) continue;
            if (_spentBudget + tmpl.SpawnCost > map.SpawnBudget) break;

            int packCount = Math.Clamp(areaRng.NextInt(entry.MinCount, entry.MaxCount + 1), 1, MaxActiveMonsters - _activeMonsters.Count);
            var anchor = points[pointCursor % points.Count];
            pointCursor++;

            // Enforce minimum 8m distance from player (`16` §3.2, Test W1)
            if (Vector2.Distance(anchor, playerPosition) < MinSpawnDistanceFromPlayerMeters)
            {
                var pushDir = anchor == playerPosition ? new Vector2(1f, 0f) : Vector2.Normalize(anchor - playerPosition);
                anchor = playerPosition + pushDir * (MinSpawnDistanceFromPlayerMeters + 2.0f);
            }

            for (int i = 0; i < packCount; i++)
            {
                if (_spentBudget + tmpl.SpawnCost > map.SpawnBudget || _activeMonsters.Count >= MaxActiveMonsters) break;

                Vector2 offset = new(areaRng.NextRange(-1.5f, 1.5f), areaRng.NextRange(-1.5f, 1.5f));
                Vector2 spawnPos = anchor + offset;
                if (Vector2.Distance(spawnPos, playerPosition) < MinSpawnDistanceFromPlayerMeters)
                {
                    spawnPos = playerPosition + Vector2.Normalize(spawnPos - playerPosition == Vector2.Zero ? Vector2.UnitX : spawnPos - playerPosition) * MinSpawnDistanceFromPlayerMeters;
                }

                IReadOnlyList<MonsterModData>? eliteMods = tmpl.Kind == CombatantKind.EliteMonster
                    ? MonsterModRoller.RollForElite(eliteModPool, areaRng, 2)
                    : null;

                var entity = MonsterEntity.CreateScaled(tmpl, monsterLevel, spawnPos, _nextEntityIdx++, monsterMapMods, eliteMods);
                _activeMonsters.Add(entity);
                _spentBudget += tmpl.SpawnCost;
            }
        }

        // Boss funded separately (`16` §3.1)
        if (!string.IsNullOrEmpty(map.BossId) && monsters.TryGetValue(map.BossId, out var bossData))
        {
            var bossPos = points[^1];
            if (Vector2.Distance(bossPos, playerPosition) < MinSpawnDistanceFromPlayerMeters)
            {
                bossPos = playerPosition + new Vector2(16f, 0f);
            }
            var modsForBoss = map.MapModifiersApplyToBoss ? monsterMapMods : [];
            var bossEntity = MonsterEntity.CreateScaled(bossData, monsterLevel, bossPos, _nextEntityIdx++, modsForBoss);
            _activeMonsters.Add(bossEntity);
        }

        return _activeMonsters.ToList();
    }

    public void OnMonsterKilled(MonsterEntity entity, GameClock clock)
    {
        if (entity.Template.Kind == CombatantKind.Boss) return;
        _spentBudget = Math.Max(0, _spentBudget - entity.Template.SpawnCost);
        _respawnQueue.Add((entity.Template, entity.SpawnPosition, clock.ElapsedSeconds));
    }

    public List<MonsterEntity> TickRespawns(
        GameClock clock,
        Combatant player,
        int monsterLevel,
        IReadOnlyList<Modifier> monsterMapMods)
    {
        var spawned = new List<MonsterEntity>();
        if (clock.IsPaused || player.InCombat(clock.ElapsedSeconds)) return spawned;

        for (int i = _respawnQueue.Count - 1; i >= 0; i--)
        {
            var item = _respawnQueue[i];
            if ((clock.ElapsedSeconds - item.DeadAt) >= RespawnDelaySeconds &&
                _activeMonsters.Count(m => m.Combatant.IsAlive) < MaxActiveMonsters)
            {
                _respawnQueue.RemoveAt(i);
                var respawned = MonsterEntity.CreateScaled(item.Template, monsterLevel, item.SpawnPos, _nextEntityIdx++, monsterMapMods);
                _activeMonsters.Add(respawned);
                _spentBudget += item.Template.SpawnCost;
                spawned.Add(respawned);
            }
        }

        return spawned;
    }

    private static LootTableEntry PickWeightedEntry(IReadOnlyList<LootTableEntry> entries, SeededRng rng)
    {
        int totalWeight = entries.Sum(e => Math.Max(1, e.Weight));
        int roll = rng.NextInt(0, totalWeight);
        int acc = 0;
        foreach (var e in entries)
        {
            acc += Math.Max(1, e.Weight);
            if (roll < acc) return e;
        }
        return entries[^1];
    }
}

/// <summary>
/// Evaluates environmental hazards `HZ_01`–`HZ_06` deterministically at 60 Hz (`22` §6.4).
/// </summary>
public sealed class HazardSystem
{
    public sealed class ActiveHazardZone
    {
        public required HazardData Data { get; init; }
        public Vector2 Center { get; init; }
        public double CycleElapsed { get; set; }
        public bool IsTelegraphing => CycleElapsed < Data.WindupSeconds;
        public bool IsActive => CycleElapsed >= Data.WindupSeconds && CycleElapsed < Data.WindupSeconds + Data.ActiveSeconds;
    }

    private readonly List<ActiveHazardZone> _zones = [];
    public IReadOnlyList<ActiveHazardZone> Zones => _zones;

    public void InitializeAreaHazards(string areaId, IReadOnlyList<HazardData> allHazards, SeededRng rng)
    {
        _zones.Clear();
        int idx = 0;
        foreach (var hz in allHazards)
        {
            if (hz.AreaIds.Contains(areaId, StringComparer.OrdinalIgnoreCase))
            {
                _zones.Add(new ActiveHazardZone
                {
                    Data = hz,
                    Center = new Vector2(12f + idx * 8f, idx % 2 == 0 ? 2f : -2f),
                    CycleElapsed = rng.NextRange(0f, 1.0f)
                });
                idx++;
            }
        }
    }

    public void Tick(
        float dt,
        GameClock clock,
        Combatant player,
        IReadOnlyDictionary<string, StatusEffectDefinition> statusCatalog,
        DoTManager dots,
        SeededRng rng)
    {
        if (clock.IsPaused || !player.IsAlive) return;

        foreach (var zone in _zones)
        {
            zone.CycleElapsed += dt;
            double cycleLen = zone.Data.WindupSeconds + zone.Data.ActiveSeconds + zone.Data.CooldownSeconds;
            if (zone.CycleElapsed >= cycleLen) zone.CycleElapsed -= cycleLen;

            if (!zone.IsActive) continue;

            float dist = Vector2.Distance(player.Position, zone.Center);
            if (dist > zone.Data.RadiusMeters) continue;

            if (zone.Data.TickDpsMaxEhpFraction > 0f)
            {
                float tickDmg = player.Derived.EffectiveHealthPool * zone.Data.TickDpsMaxEhpFraction * dt;
                player.ApplyDamage(tickDmg);
            }
            else if (zone.Data.BaseDamage > 0f)
            {
                var fakeSource = new Combatant(zone.Data.Name, CombatantKind.NormalMonster, player.Level);
                var res = DamagePipeline.CalculateHit(fakeSource, player, new HitRequest { BaseDamage = zone.Data.BaseDamage * dt, DamageType = zone.Data.DamageType, IsAttack = false }, rng);
                player.ApplyDamage(res.FinalDamage);
            }

            if (!string.IsNullOrEmpty(zone.Data.StatusId) &&
                statusCatalog.TryGetValue(zone.Data.StatusId, out var statusDef))
            {
                var src = new Combatant(zone.Data.Name, CombatantKind.NormalMonster, player.Level);
                dots.ApplyStatus(statusDef, src, player, statusDef.BaseDps, clock.ElapsedSeconds, zone.Data.StatusDurationSeconds);
            }
        }
    }
}

/// <summary>
/// Manages area transitions, Endgame Tier scaling (T1-T4), map modifier additive stacking & cleanup,
/// and Act progression gates (`16` §4–§6, `23` §4, Tests W4–W7, W13, T-3).
/// </summary>
public sealed class WorldMapManager
{
    public MapData? CurrentArea { get; private set; }
    public int CurrentEndgameTier { get; private set; } = 1;
    public int HighestTierUnlocked { get; private set; } = 4; // `16` §5.1: slice unlocks T1-T4 for testing
    public Vector2 ActiveCheckpoint { get; private set; }
    public bool TookDamageInCurrentArea { get; set; }

    public HashSet<string> ClearedAreaIds { get; } = new(StringComparer.Ordinal);
    public HashSet<string> CompletedActIds { get; } = new(StringComparer.Ordinal);
    public HashSet<string> KilledBossIds { get; } = new(StringComparer.Ordinal);
    public List<MapModifierData> ActiveMapModifiers { get; } = [];
    public BossController? CurrentBossController { get; private set; }

    public int EffectiveMonsterLevel
        => CurrentArea == null
            ? 1
            : CurrentArea.Kind == MapKind.EndgameMap
                ? CurrentArea.EndgameTierBase + (CurrentEndgameTier - 1) * 5
                : CurrentArea.RecommendedLevel;

    public int MinimumLootItemLevel
        => CurrentArea?.Kind == MapKind.EndgameMap ? CurrentEndgameTier * 8 : Math.Max(1, EffectiveMonsterLevel);

    public float EndgameXpMultiplier
        => CurrentArea?.Kind == MapKind.EndgameMap ? 1f + 0.25f * (CurrentEndgameTier - 1) : 1f;

    public float RareAndUniqueWeightMultiplier { get; private set; } = 1f;

    public List<MonsterEntity> EnterArea(
        MapData map,
        Combatant player,
        IReadOnlyDictionary<string, LootTableData> lootTables,
        IReadOnlyDictionary<string, MonsterData> monsters,
        IReadOnlyList<MapModifierData> mapModPool,
        IReadOnlyList<MonsterModData> eliteModPool,
        SpawnSystem spawnSystem,
        SeededRng masterRng,
        EventBus events,
        int endgameTier = 1,
        IReadOnlyList<MapModifierData>? explicitModifiers = null)
    {
        // Clear any player-side map modifiers from the previous area (`16` §4.3, Test W6)
        LeaveCurrentArea(player);

        CurrentArea = map;
        CurrentEndgameTier = Math.Clamp(endgameTier, 1, Math.Max(1, HighestTierUnlocked));
        TookDamageInCurrentArea = false;
        ActiveCheckpoint = map.Checkpoints.Count > 0 ? map.Checkpoints[0] : Vector2.Zero;
        player.Position = ActiveCheckpoint;

        // Fresh area seed drawn from persistent RNG stream (`16` §6, Test W13)
        ulong areaSeed = (uint)masterRng.NextInt(1, int.MaxValue) | ((ulong)(uint)masterRng.NextInt(1, int.MaxValue) << 32);
        var areaRng = new SeededRng(areaSeed);

        RollOrApplyMapModifiers(map, player, mapModPool, areaRng, explicitModifiers);

        var monsterModList = BuildSummedMonsterModifiers();
        var spawnTable = lootTables[map.SpawnTableId];
        var entities = spawnSystem.SpawnInitialAreaWaves(
            map, spawnTable, monsters, player.Position, EffectiveMonsterLevel, areaRng, monsterModList, eliteModPool);

        CurrentBossController = !string.IsNullOrEmpty(map.BossId)
            ? new BossController(monsters[map.BossId].PhaseThresholds)
            : null;

        events.Publish(new CombatEvent(CombatEventKind.AreaEntered, player.Id, player.Id, RefId: map.Id), player, player);
        return entities;
    }

    public void LeaveCurrentArea(Combatant player)
    {
        ActiveMapModifiers.Clear();
        RareAndUniqueWeightMultiplier = 1f;
        player.ClearTemporaryModifiers();
        CurrentBossController = null;
    }

    public bool CanUseExit(MapExitDef exit, IReadOnlyDictionary<string, ActData> acts)
    {
        return exit.Gate switch
        {
            ExitGateType.None => true,
            ExitGateType.BossAlive => CurrentBossController == null || CurrentBossController.IsBossDefeated,
            ExitGateType.ActCompleted => acts.Values.Any(a => a.AreaIds.Contains(CurrentArea?.Id ?? "") && CompletedActIds.Contains(a.Id)),
            _ => true
        };
    }

    public void OnBossKilled(string bossId, Combatant player)
    {
        KilledBossIds.Add(bossId);
        if (CurrentArea?.Id == "AR03" && CurrentEndgameTier >= HighestTierUnlocked && HighestTierUnlocked < 4)
        {
            HighestTierUnlocked++;
        }
    }

    private void RollOrApplyMapModifiers(
        MapData map,
        Combatant player,
        IReadOnlyList<MapModifierData> pool,
        SeededRng rng,
        IReadOnlyList<MapModifierData>? explicitModifiers)
    {
        ActiveMapModifiers.Clear();
        if (!map.MapModifiersAllowed) return;

        int cap = Math.Clamp(map.MaxMapModifiers, 0, RuntimeConfig.MaxMapModifiers);
        if (explicitModifiers != null)
        {
            ActiveMapModifiers.AddRange(explicitModifiers.Take(cap));
        }
        else if (pool.Count > 0)
        {
            // Slice rule `16` §4.1: fixed roll 2 on AR02, 3 on AR03
            int rollCount = map.Id == "AR02" ? 2 : map.Id == "AR03" ? 3 : 1;
            rollCount = Math.Min(cap, Math.Min(rollCount, pool.Count));
            var candidates = pool.ToList();
            for (int i = 0; i < rollCount && candidates.Count > 0; i++)
            {
                int idx = rng.NextInt(0, candidates.Count);
                ActiveMapModifiers.Add(candidates[idx]);
                candidates.RemoveAt(idx);
            }
        }

        // Player-side modifiers sum into additive groups (`16` §4.1, Test W6)
        foreach (var playerModGroup in ActiveMapModifiers.Where(m => m.Scope == MapModifierScope.Player)
                                                         .GroupBy(m => (m.Modifier.Type, m.Modifier.Mode, m.Modifier.AppliesTo)))
        {
            float summed = playerModGroup.Sum(g => g.Modifier.Value);
            player.AddTemporaryModifier(new Modifier
            {
                Id = $"MAP_PLAYER_{playerModGroup.Key.Type}_{playerModGroup.Key.AppliesTo}",
                Type = playerModGroup.Key.Type,
                Mode = playerModGroup.Key.Mode,
                AppliesTo = playerModGroup.Key.AppliesTo,
                Value = summed
            });
        }

        float lootBonus = 1f;
        foreach (var lootMod in ActiveMapModifiers.Where(m => m.Scope == MapModifierScope.Loot))
        {
            lootBonus *= MathF.Max(1f, lootMod.Modifier.Value);
        }
        RareAndUniqueWeightMultiplier = lootBonus;
    }

    /// <summary>Sums all monster-side map modifiers of the same target type into one additive group (`16` §4.1, Test W5).</summary>
    public List<Modifier> BuildSummedMonsterModifiers()
    {
        var result = new List<Modifier>();
        foreach (var grp in ActiveMapModifiers.Where(m => m.Scope == MapModifierScope.Monster)
                                              .GroupBy(m => (m.Modifier.Type, m.Modifier.Mode, m.Modifier.AppliesTo)))
        {
            result.Add(new Modifier
            {
                Id = $"MAP_MON_{grp.Key.Type}_{grp.Key.AppliesTo}",
                Type = grp.Key.Type,
                Mode = grp.Key.Mode,
                AppliesTo = grp.Key.AppliesTo,
                Value = grp.Sum(x => x.Modifier.Value)
            });
        }
        return result;
    }
}

/// <summary>
/// Event-driven achievement evaluator (`16` §7, Tests W8–W11).
/// </summary>
public sealed class AchievementTracker
{
    private readonly Dictionary<string, AchievementData> _catalog = new(StringComparer.Ordinal);
    private readonly HashSet<string> _unlocked = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _counters = new(StringComparer.Ordinal);
    private readonly List<string> _newlyUnlocked = [];

    public IReadOnlyCollection<string> UnlockedIds => _unlocked;
    public IReadOnlyDictionary<string, int> ProgressCounters => _counters;
    public IReadOnlyList<string> RecentUnlocks => _newlyUnlocked;

    public AchievementTracker(IEnumerable<AchievementData> definitions)
    {
        foreach (var def in definitions) _catalog[def.Id] = def;
    }

    public void RegisterHandlers(EventBus events, WorldMapManager world, Combatant player)
    {
        events.RegisterHandler(new TriggerHandlerEntry("ACH_KILL", CombatEventKind.OnKill, 900, (ev, _, _) =>
        {
            IncrementAndEvaluate("MonsterKilled", ev.RefId, 1, world, ev.SourceId);
            if (!string.IsNullOrEmpty(ev.RefId) && (ev.RefId.StartsWith("B", StringComparison.Ordinal) || ev.RefId.StartsWith("SB", StringComparison.Ordinal)))
            {
                IncrementAndEvaluate("BossKilled", ev.RefId, 1, world, ev.SourceId);
            }
        }));

        events.RegisterHandler(new TriggerHandlerEntry("ACH_LVL", CombatEventKind.LevelUp, 900, (ev, _, _) =>
        {
            SetMaxAndEvaluate("LevelReached", "", (int)ev.Value, world, player.Id, events, player);
        }));

        events.RegisterHandler(new TriggerHandlerEntry("ACH_ITEM", CombatEventKind.ItemEquipped, 900, (ev, _, _) =>
        {
            // Equips and finds handled explicitly too
        }));
    }

    public List<string> RecordEvent(
        string eventName,
        string refId = "",
        int valueOrIncrement = 1,
        bool isAbsoluteMax = false,
        int activeMapModifiers = 0,
        int tier = 1,
        bool flawlessArea = false)
    {
        var unlockedNow = new List<string>();
        foreach (var ach in _catalog.Values)
        {
            if (_unlocked.Contains(ach.Id)) continue;

            bool allMet = true;
            foreach (var req in ach.Requirements)
            {
                if (!string.Equals(req.Event, eventName, StringComparison.Ordinal))
                {
                    if (!IsRequirementAlreadySatisfied(ach.Id, req))
                    {
                        allMet = false;
                        break;
                    }
                    continue;
                }

                if (!string.IsNullOrEmpty(req.RefId) && !string.Equals(req.RefId, refId, StringComparison.Ordinal))
                {
                    allMet = false;
                    break;
                }

                if (req.Modifiers > 0 && activeMapModifiers < req.Modifiers)
                {
                    allMet = false;
                    break;
                }

                // Special checks for Tier-4 kill (`ACH010`) and no-damage AR01 clear (`ACH003`)
                if (ach.Id == "ACH010" && tier < 4)
                {
                    allMet = false;
                    break;
                }
                if (ach.Id == "ACH003" && !flawlessArea)
                {
                    allMet = false;
                    break;
                }

                string key = $"{ach.Id}:{req.Event}:{req.RefId}";
                _counters.TryGetValue(key, out int curr);
                int updated = isAbsoluteMax ? Math.Max(curr, valueOrIncrement) : curr + valueOrIncrement;
                _counters[key] = updated;

                if (updated < req.Count)
                {
                    allMet = false;
                }
            }

            if (allMet)
            {
                _unlocked.Add(ach.Id);
                _newlyUnlocked.Add(ach.Id);
                unlockedNow.Add(ach.Id);
            }
        }
        return unlockedNow;
    }

    public void RestoreState(IEnumerable<string> unlockedIds, IReadOnlyDictionary<string, int>? counters = null)
    {
        _unlocked.Clear();
        _counters.Clear();
        // Tolerance rule (`13` §4.3 / `16` W11): unknown achievement IDs are ignored safely without crash
        foreach (var id in unlockedIds)
        {
            if (_catalog.ContainsKey(id))
            {
                _unlocked.Add(id);
            }
        }
        if (counters != null)
        {
            foreach (var kv in counters)
            {
                string achId = kv.Key.Split(':')[0];
                if (_catalog.ContainsKey(achId)) _counters[kv.Key] = kv.Value;
            }
        }
    }

    private bool IsRequirementAlreadySatisfied(string achId, AchievementRequirement req)
    {
        string key = $"{achId}:{req.Event}:{req.RefId}";
        return _counters.TryGetValue(key, out int val) && val >= req.Count;
    }

    private void IncrementAndEvaluate(string eventName, string refId, int delta, WorldMapManager world, Guid playerId)
        => RecordEvent(eventName, refId, delta, false, world.ActiveMapModifiers.Count, world.CurrentEndgameTier, !world.TookDamageInCurrentArea);

    private void SetMaxAndEvaluate(string eventName, string refId, int absValue, WorldMapManager world, Guid playerId, EventBus events, Combatant player)
        => RecordEvent(eventName, refId, absValue, true, world.ActiveMapModifiers.Count, world.CurrentEndgameTier, !world.TookDamageInCurrentArea);
}

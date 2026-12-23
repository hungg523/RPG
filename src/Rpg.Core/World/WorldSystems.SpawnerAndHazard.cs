using System.Numerics;
using Rpg.Core.AI;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Modifiers;
using Rpg.Core.Stats;
using Rpg.Core.Status;

namespace Rpg.Core.World;

/// <summary>
/// Deterministic budget-controlled wave spawner & 10s OOC game-clock respawn manager (`16` §3, Tests W1–W3, W12).
/// </summary>
public sealed partial class SpawnSystem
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
                    ? MonsterModRoller.RollForElite(eliteModPool, areaRng, 2, tmpl.Tags, monsterLevel)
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
public sealed partial class HazardSystem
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
    private readonly Combatant _scratchSource = new("Hazard", CombatantKind.NormalMonster, 1);
    public IReadOnlyList<ActiveHazardZone> Zones => _zones;

    public void AddDynamicHazard(HazardData hazard, Vector2 center)
    {
        if (_zones.Count >= 16) return;
        _zones.Add(new ActiveHazardZone
        {
            Data = hazard,
            Center = center,
            CycleElapsed = 0.0
        });
    }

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

            if (player.IsImmuneToDamage) continue;

            float dist = Vector2.Distance(player.Position, zone.Center);
            if (dist > zone.Data.RadiusMeters) continue;

            if (zone.Data.TickDpsMaxEhpFraction > 0f)
            {
                float tickDmg = player.Derived.EffectiveHealthPool * zone.Data.TickDpsMaxEhpFraction * dt;
                player.ApplyDamage(tickDmg);
            }
            else if (zone.Data.BaseDamage > 0f)
            {
                _scratchSource.Name = zone.Data.Name;
                _scratchSource.Level = player.Level;
                var res = DamagePipeline.CalculateHit(_scratchSource, player, new HitRequest { BaseDamage = zone.Data.BaseDamage * dt, DamageType = zone.Data.DamageType, IsAttack = false }, rng);
                player.ApplyDamage(res.FinalDamage);
            }

            if (!string.IsNullOrEmpty(zone.Data.StatusId) &&
                statusCatalog.TryGetValue(zone.Data.StatusId, out var statusDef))
            {
                _scratchSource.Name = zone.Data.Name;
                _scratchSource.Level = player.Level;
                dots.ApplyStatus(statusDef, _scratchSource, player, statusDef.BaseDps, clock.ElapsedSeconds, zone.Data.StatusDurationSeconds);
            }
        }
    }
}

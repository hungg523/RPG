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

namespace Rpg.Godot.Adapters;

public sealed class FloatingDamageTextEntry
{
    public string Text { get; init; } = string.Empty;
    public System.Numerics.Vector2 WorldPosition { get; set; }
    public bool IsCritical { get; init; }
    public bool IsDot { get; init; }
    public bool IsImmune { get; init; }
    public float RemainingSeconds { get; set; } = 1.2f;
    public float TotalSeconds { get; init; } = 1.2f;
}

public sealed record GroundLootEntry(ItemInstance Item, System.Numerics.Vector2 WorldPosition);

public sealed record SkillVisualPing(
    System.Numerics.Vector2 CenterMeters,
    float RadiusMeters,
    DamageType DamageType,
    bool IsBeneficial,
    float RemainingSeconds,
    float TotalSeconds);

/// <summary>
/// Presentation-layer facade bridging Godot UI/gameplay scenes cleanly to `Rpg.Core` and `Rpg.Content` (`03` §3, `24` K-8).
/// Zero combat math or persistence parsing lives inside Godot Control scripts.
/// </summary>
public sealed class GameSessionController
{
    public ContentRegistry Catalog { get; }
    public GameClock Clock { get; } = new();
    public SeededRng Rng { get; private set; }
    public EventBus Events { get; }
    public DoTManager DoTs { get; } = new();
    public Combatant Player { get; }
    public CharacterProgression Progression { get; } = new();
    public PassiveTree PassiveTree { get; }
    public EquipmentManager Equipment { get; } = new();
    public InventoryGrid Inventory { get; } = new();
    public SkillExecutor SkillExecutor { get; } = new();
    public EnemyAiSystem EnemyAi { get; } = new();
    public SpawnSystem SpawnSystem { get; } = new();
    public WorldMapManager WorldMap { get; } = new();
    public HazardSystem HazardSystem { get; } = new();
    public AchievementTracker Achievements { get; }
    public SaveManager SaveManager { get; } = new();

    public List<MonsterEntity> ActiveMonsters { get; } = [];
    public List<FloatingDamageTextEntry> FloatingNumbers { get; } = [];
    public List<GroundLootEntry> GroundLoot { get; } = [];
    public List<SkillVisualPing> VisualPings { get; } = [];
    public HashSet<string> UnlockedLoreIds { get; } = new(StringComparer.Ordinal);
    public Dictionary<int, (string SkillId, List<string> SupportIds)> SkillBar { get; } = new();
    public System.Numerics.Vector2? MoveTargetWorld { get; set; }
    public string ActiveBuildArchetype { get; private set; } = "ASSASSIN";

    public string LastStatusToast { get; private set; } = "Ready";
    public float UiScalePercent { get; set; } = 100f;
    public bool IsRealTimeMode { get; set; } = false;
    public List<string> RecentAudioVfxEvents { get; } = [];
    private int _floatingStagger;
    private double _realTimeAccumulator;

    public GameSessionController(ulong seed = 20261114UL)
    {
        Catalog = SliceCatalogFactory.CreateSliceCatalog();
        Rng = new SeededRng(seed);
        Events = new EventBus(Clock);
        Player = new Combatant("Ashwalker", CombatantKind.Player, 1);
        PassiveTree = new PassiveTree(Catalog.PassiveNodes.Values);
        Achievements = new AchievementTracker(Catalog.Achievements.Values);
        Achievements.RegisterHandlers(Events, WorldMap, Player);
        RegisterAudioVfxObservers();

        InitializeStarterLoadout();
    }

    private void RegisterAudioVfxObservers()
    {
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_CRIT", CombatEventKind.OnCritical, 900, (_, _, _) => RecordAudioVfx("SFX_HIT_CRIT")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_HIT", CombatEventKind.OnHit, 900, (_, _, _) => RecordAudioVfx("SFX_HIT_PHYS")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_CAST", CombatEventKind.OnStart, 900, (_, _, _) => RecordAudioVfx("SFX_SKILL_CAST")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_KILL", CombatEventKind.OnKill, 900, (_, _, _) => RecordAudioVfx("SFX_LOOT_DROP")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_BOSS", CombatEventKind.BossPhaseChanged, 900, (_, _, _) => RecordAudioVfx("SFX_BOSS_PHASE")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_EQUIP", CombatEventKind.ItemEquipped, 900, (_, _, _) => RecordAudioVfx("SFX_EQUIP")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_LVL", CombatEventKind.LevelUp, 900, (_, _, _) => RecordAudioVfx("SFX_LEVEL_UP")));
    }

    private void RecordAudioVfx(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        RecentAudioVfxEvents.Add(key);
        if (RecentAudioVfxEvents.Count > 32)
        {
            RecentAudioVfxEvents.RemoveAt(0);
        }
    }

    /// <summary>Equips canonical classless starter gear (`12` §1.3: `BASE001` Wand + `SKL001` Fireball, `SKL006` Arcane Lash).</summary>
    public void InitializeStarterLoadout()
    {
        Progression.UnlockedSkillIds.Clear();
        Progression.UnlockedSkillIds.AddRange(["SKL001", "SKL002", "SKL003", "SKL004", "SKL005", "SKL006", "SKL008", "SKL009"]);
        Progression.UnlockedSupportIds.Clear();
        Progression.UnlockedSupportIds.AddRange(["SUP001", "SUP002", "SUP004", "SUP006", "SUP007", "SUP008", "SUP011", "SUP012"]);

        var wand = AffixAndLootGenerator.GenerateItem(
            Catalog.BaseItems["BASE001"], ItemRarity.Magic, 1, Catalog.Affixes.Values.ToList(), Rng);
        Equipment.TryEquip(wand, Player, Events);

        // Seed starter bag items so Inventory screen preview is rich & testable out of the box
        Inventory.TryAddItem(AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE004"], ItemRarity.Rare, 15, Catalog.Affixes.Values.ToList(), Rng));
        Inventory.TryAddItem(AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE006"], ItemRarity.Unique, 20, Catalog.Affixes.Values.ToList(), Rng, Catalog.UniqueItems["UNI001"]));
        Inventory.TryAddItem(AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE010"], ItemRarity.Common, 1, Catalog.Affixes.Values.ToList(), Rng));

        SkillBar[1] = ("SKL001", ["SUP001", "SUP002"]);
        SkillBar[2] = ("SKL006", ["SUP004", "SUP012"]);
        SkillBar[3] = ("SKL004", ["SUP006", "SUP011"]);
        SkillBar[4] = ("SKL002", ["SUP011"]);

        EnterArea("AR01", 1);
    }

    public void ApplyBuildArchetype(string archetypeId)
    {
        ActiveBuildArchetype = archetypeId.Equals("ARCANIST", StringComparison.OrdinalIgnoreCase) ? "ARCANIST" : "ASSASSIN";
        if (ActiveBuildArchetype == "ASSASSIN")
        {
            SkillBar[1] = ("SKL004", ["SUP006", "SUP011"]);
            SkillBar[2] = ("SKL006", ["SUP008", "SUP012"]);
            SkillBar[3] = ("SKL008", ["SUP001", "SUP006"]);
            SkillBar[4] = ("SKL009", ["SUP006", "SUP007"]);
        }
        else
        {
            SkillBar[1] = ("SKL001", ["SUP001", "SUP002"]);
            SkillBar[2] = ("SKL002", ["SUP011", "SUP012"]);
            SkillBar[3] = ("SKL005", ["SUP002", "SUP011"]);
            SkillBar[4] = ("SKL003", ["SUP004", "SUP008"]);
        }
        LastStatusToast = $"Applied {ActiveBuildArchetype} build preset";
    }

    public void PrepareRichPreviewState(string areaId = "AR03", string archetype = "ASSASSIN", int bossPhaseTarget = 2)
    {
        if (Progression.Level < 24)
        {
            long deltaXp = CharacterProgression.CumulativeXpForLevel(24) - Progression.ExperienceTotal;
            if (deltaXp > 0) Progression.GrantExperience(deltaXp, Player, Events);

            Progression.TryAllocateAttribute("dex", 20, Player);
            Progression.TryAllocateAttribute("int", 20, Player);
            Progression.TryAllocateAttribute("str", 10, Player);

            var rareArmor = AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE007"], ItemRarity.Rare, 20, Catalog.Affixes.Values.ToList(), Rng);
            Equipment.TryEquip(rareArmor, Player, Events);
            var dagger = AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE004"], ItemRarity.Rare, 22, Catalog.Affixes.Values.ToList(), Rng);
            Equipment.TryEquip(dagger, Player, Events);

            string[] nodes = archetype.Equals("ARCANIST", StringComparison.OrdinalIgnoreCase)
                ? ["PNS011", "PNS012", "PNS013", "PNS014", "PNS001", "PNS002", "PNS031", "PNS032"]
                : ["PNS021", "PNS022", "PNS023", "PNS024", "PNS025", "PNS011", "PNS012", "PNS031"];
            foreach (string nid in nodes)
            {
                PassiveTree.Allocate(nid, Progression, Player);
            }
        }

        ApplyBuildArchetype(archetype);
        EnterArea(areaId, tier: 2);

        if (ActiveMonsters.Count > 0)
        {
            var focus = ActiveMonsters.FirstOrDefault(m => m.Template.Kind == CombatantKind.Boss) ?? ActiveMonsters[0];
            Player.Position = focus.Combatant.Position + new System.Numerics.Vector2(-4.5f, 1.5f);
            if (focus.Template.Kind == CombatantKind.Boss && bossPhaseTarget >= 3)
            {
                float targetHp = focus.Combatant.MaxHealth * 0.28f;
                if (focus.Combatant.Health > targetHp)
                {
                    focus.Combatant.ApplyDamage(focus.Combatant.Health - targetHp);
                }
            }
            else if (focus.Template.Kind == CombatantKind.Boss && bossPhaseTarget == 2)
            {
                float targetHp = focus.Combatant.MaxHealth * 0.58f;
                if (focus.Combatant.Health > targetHp)
                {
                    focus.Combatant.ApplyDamage(focus.Combatant.Health - targetHp);
                }
            }
        }

        if (areaId == "AR04")
        {
            DoTs.ClearTarget(Player.Id);
            Player.SetStatusModifiers([]);
            Player.RestoreFullResources();
            return;
        }

        CastSlotSkillAtTarget(1);
        CastSlotSkillAtTarget(3);
        StepSimulationTicks(20);
        CastSlotSkillAtTarget(2);
        StepSimulationTicks(15);
    }

    public void EnterArea(string areaId, int tier = 1)
    {
        MapData? map;
        if (areaId == "AR04")
        {
            map = new MapData
            {
                Id = "AR04",
                Name = "loc.map.ar04.name",
                Kind = MapKind.Campaign,
                RecommendedLevel = 1,
                Tileset = "hub",
                Layout = MapLayoutKey.Hub,
                SizePreset = MapSizePreset.Small,
                SpawnBudget = 0,
                SpawnTableId = Catalog.LootTables.Keys.First(),
                MapModifiersAllowed = false,
                MaxMapModifiers = 0,
                Exits = [new MapExitDef("AR01"), new MapExitDef("AR03")],
                Checkpoints = [new System.Numerics.Vector2(0, 0)],
                VignetteKey = "vig.ar04",
                MotifKey = "motif.lamps"
            };
            Loc.Register("loc.map.ar04.name", "Hearthfall (Hub)");
        }
        else if (!Catalog.Maps.TryGetValue(areaId, out map))
        {
            return;
        }

        var spawned = WorldMap.EnterArea(
            map,
            Player,
            Catalog.LootTables,
            Catalog.Monsters,
            Catalog.MapModifiers.Values.ToList(),
            Catalog.MonsterMods.Values.ToList(),
            SpawnSystem,
            Rng,
            Events,
            tier);

        ActiveMonsters.Clear();
        ActiveMonsters.AddRange(spawned);
        FloatingNumbers.Clear();
        GroundLoot.Clear();
        VisualPings.Clear();
        MoveTargetWorld = null;
        HazardSystem.InitializeAreaHazards(areaId, Catalog.Hazards.Values.ToList(), Rng);

        foreach (var lore in Catalog.LoreEntries.Values)
        {
            if (lore.UnlockEvent == "AreaEntered" && lore.UnlockRefId == areaId)
                UnlockedLoreIds.Add(lore.Id);
        }

        LastStatusToast = $"Entered {Loc.Key(map.Name)} (Lv.{WorldMap.EffectiveMonsterLevel})";
    }

    public SkillExecutionResult CastSlotSkillAtTarget(int slotIndex, System.Numerics.Vector2? targetWorldMeters = null)
    {
        if (!SkillBar.TryGetValue(slotIndex, out var entry) || !Catalog.Skills.TryGetValue(entry.SkillId, out var skill))
            return new SkillExecutionResult { Success = false, FailureReason = "Empty skill slot." };

        var sups = entry.SupportIds.Where(Catalog.Supports.ContainsKey).Select(id => Catalog.Supports[id]).ToList();
        var aliveMonsters = ActiveMonsters.Where(m => m.Combatant.IsAlive).ToList();
        var nearest = aliveMonsters
            .OrderBy(m => System.Numerics.Vector2.DistanceSquared(m.Combatant.Position, targetWorldMeters ?? Player.Position))
            .FirstOrDefault();

        var aimPos = targetWorldMeters ?? nearest?.Combatant.Position ?? (Player.Position + new System.Numerics.Vector2(3f, 0f));
        var candidates = aliveMonsters.Select(m => m.Combatant).ToList();

        var composed = SkillComposer.Compose(skill, sups, Player, Equipment.GetEquippedWeaponAverageDamage());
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
            skipCastWindup: true);

        if (!res.Success)
        {
            LastStatusToast = $"{Loc.Key(skill.Name)}: {res.FailureReason}";
            return res;
        }

        VisualPings.Add(new SkillVisualPing(
            aimPos,
            MathF.Max(1.6f, composed.EffectiveAreaOfEffect),
            skill.DamageType,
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
        return res;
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

    public bool TryPickupGroundLootAt(System.Numerics.Vector2 worldPos, float radiusMeters = 2.2f)
    {
        if (GroundLoot.Count == 0) return false;
        float rSq = radiusMeters * radiusMeters;
        int bestIdx = -1;
        float bestDistSq = float.MaxValue;
        for (int i = 0; i < GroundLoot.Count; i++)
        {
            float dSq = System.Numerics.Vector2.DistanceSquared(GroundLoot[i].WorldPosition, worldPos);
            if (dSq <= rSq && dSq < bestDistSq)
            {
                bestDistSq = dSq;
                bestIdx = i;
            }
        }

        if (bestIdx < 0) return false;
        var entry = GroundLoot[bestIdx];
        GroundLoot.RemoveAt(bestIdx);
        bool stowed = Inventory.TryAddItem(entry.Item);
        RecordAudioVfx("SFX_LOOT_PICKUP");
        LastStatusToast = stowed
            ? $"Picked up {entry.Item.DisplayName}"
            : $"Picked up {entry.Item.DisplayName} -> Overflow Tray";
        return true;
    }

    public bool TryUseExitPortalAt(System.Numerics.Vector2 worldPos, float radiusMeters = 2.4f)
    {
        var map = WorldMap.CurrentArea;
        if (map == null || map.Exits.Count == 0) return false;
        var exitWorld = map.SpawnPoints.Count > 0
            ? map.SpawnPoints[^1] + new System.Numerics.Vector2(5f, 0f)
            : new System.Numerics.Vector2(10f, 0f);
        if (System.Numerics.Vector2.DistanceSquared(worldPos, exitWorld) > radiusMeters * radiusMeters)
            return false;

        string targetArea = map.Exits[0].ToAreaId;
        EnterArea(targetArea, WorldMap.CurrentEndgameTier);
        return true;
    }

    public EquipValidationResult EquipFromInventory(Guid itemInstanceId)
    {
        var item = Inventory.Items.FirstOrDefault(p => p.Item.InstanceId == itemInstanceId)?.Item
            ?? Inventory.OverflowItems.FirstOrDefault(i => i.InstanceId == itemInstanceId);
        if (item == null)
        {
            LastStatusToast = "Item not found in satchel.";
            return new EquipValidationResult(false, "Item not found in satchel.");
        }

        var res = Equipment.TryEquip(item, Player, Events);
        if (!res.Success)
        {
            LastStatusToast = res.Reason;
            return res;
        }

        Inventory.RemoveItem(itemInstanceId);
        if (res.DisplacedItem != null)
        {
            Inventory.TryAddItem(res.DisplacedItem);
        }

        LastStatusToast = $"Equipped {item.DisplayName}";
        return res;
    }

    public bool UnequipToInventory(ItemSlot slot)
    {
        var removed = Equipment.Unequip(slot, Player);
        if (removed == null) return false;
        Inventory.TryAddItem(removed);
        LastStatusToast = $"Unequipped {removed.DisplayName}";
        return true;
    }

    public void StepSimulationTicks(int tickCount = 30)
    {
        float dt = (float)RuntimeConfig.FixedTickDelta;
        var combatantMap = new Dictionary<Guid, Combatant> { [Player.Id] = Player };
        foreach (var m in ActiveMonsters) combatantMap[m.Combatant.Id] = m.Combatant;

        for (int t = 0; t < tickCount; t++)
        {
            Clock.Advance(dt);

            if (MoveTargetWorld.HasValue && Player.IsAlive && !Player.IsStunned && !Player.IsFrozen)
            {
                var toDest = MoveTargetWorld.Value - Player.Position;
                float step = Player.BaseMoveSpeed * dt;
                if (toDest.Length() <= step)
                {
                    Player.Position = MoveTargetWorld.Value;
                    MoveTargetWorld = null;
                }
                else
                {
                    Player.Position += System.Numerics.Vector2.Normalize(toDest) * step;
                }
            }

            Player.TickRegeneration(Clock.ElapsedSeconds, dt);
            foreach (var m in ActiveMonsters)
            {
                if (m.Combatant.IsAlive) m.Combatant.TickRegeneration(Clock.ElapsedSeconds, dt);
            }

            DoTs.Tick(dt, combatantMap, Events);
            HazardSystem.Tick(dt, Clock, Player, Catalog.StatusEffects, DoTs, Rng);

            var intents = EnemyAi.Tick(dt, Clock, Player, ActiveMonsters, Rng, Events, bossController: WorldMap.CurrentBossController);
            foreach (var intent in intents)
            {
                if (intent.Kind != AiIntentKind.CastIntent || intent.Skill == null) continue;
                var attacker = ActiveMonsters.FirstOrDefault(m => m.Combatant.Id == intent.MonsterId);
                if (attacker == null || !attacker.Combatant.IsAlive) continue;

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
        foreach (var m in ActiveMonsters)
        {
            if (m.Combatant.IsAlive || m.State == MonsterAiState.Dead) continue;
            m.State = MonsterAiState.Dead;
            m.DeadAtSeconds = Clock.ElapsedSeconds;
            Progression.GrantExperience(m.Template.ExperienceReward, Player, Events);

            if (m.Template.Kind == CombatantKind.Boss)
            {
                WorldMap.OnBossKilled(m.Template.Id, Player);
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
            }
            else
            {
                SpawnSystem.OnMonsterKilled(m, Clock);
                if (Rng.NextFloat() < 0.35f)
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
            }
        }
    }

    public ComposedSkill? GetComposedSlotSkill(int slotIndex)
    {
        if (!SkillBar.TryGetValue(slotIndex, out var entry) || !Catalog.Skills.TryGetValue(entry.SkillId, out var skill))
            return null;

        var sups = entry.SupportIds
            .Where(Catalog.Supports.ContainsKey)
            .Select(id => Catalog.Supports[id])
            .ToList();

        return SkillComposer.Compose(skill, sups, Player, Equipment.GetEquippedWeaponAverageDamage());
    }

    public ItemTooltipModel BuildTooltip(ItemInstance item)
    {
        Equipment.EquippedItems.TryGetValue(item.BaseItem.Slot, out var equipped);
        return TooltipBuilder.BuildItemTooltip(item, equipped, Player);
    }

    public PassiveAllocationResult AllocatePassive(string nodeId)
    {
        var res = PassiveTree.Allocate(nodeId, Progression, Player);
        if (res.Success)
        {
            Achievements.RecordEvent("PassiveAllocated", nodeId, PassiveTree.AllocatedNodeIds.Count, isAbsoluteMax: true);
            LastStatusToast = res.Message;
        }
        else
        {
            LastStatusToast = res.Message;
        }
        return res;
    }

    public void RespawnAtCheckpoint()
    {
        if (WorldMap.CurrentBossController != null)
        {
            var boss = ActiveMonsters.FirstOrDefault(m => m.Template.Kind == CombatantKind.Boss);
            if (boss != null)
            {
                WorldMap.CurrentBossController.ResetOnPlayerWipe(boss, boss.SpawnPosition);
            }
        }
        Player.Position = WorldMap.ActiveCheckpoint;
        Player.RestoreFullResources();
        LastStatusToast = "Respawned at last checkpoint.";
    }

    public SaveLoadResult SaveSlot(string path)
    {
        var slots = SkillBar.Select(kv => new SavedSkillSlotDto(kv.Key, kv.Value.SkillId, kv.Value.SupportIds)).ToList();
        var model = SaveManager.CaptureState(
            Player, Progression, PassiveTree, Equipment, Inventory,
            slots, WorldMap, Achievements, UnlockedLoreIds, Rng, Clock, UiScalePercent);
        bool inCombat = Player.InCombat(Clock.ElapsedSeconds);
        return SaveManager.SaveToFile(path, model, inCombat);
    }

    public SaveLoadResult LoadSlot(string path)
    {
        var load = SaveManager.LoadFromFile(path);
        if (!load.Success || load.Model == null) return load;

        SaveManager.ApplyToRuntime(
            load.Model, Player, Progression, PassiveTree, Equipment, Inventory, WorldMap, Achievements, Clock,
            Catalog.BaseItems, Catalog.Affixes, Catalog.UniqueItems, Catalog.Skills,
            out var restoredSlots, out var restoredRng);

        SkillBar.Clear();
        foreach (var s in restoredSlots) SkillBar[s.SlotIndex] = (s.SkillId, s.SupportIds);
        UnlockedLoreIds.Clear();
        foreach (var l in load.Model.UnlockedLoreIds) UnlockedLoreIds.Add(l);
        UiScalePercent = load.Model.UiScalePercent;
        Rng = restoredRng;
        return load;
    }
}

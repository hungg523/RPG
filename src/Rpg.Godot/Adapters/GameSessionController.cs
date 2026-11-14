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
public sealed partial class GameSessionController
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
    public HashSet<string> UnlockedWaypointIds { get; } = new(StringComparer.Ordinal);
    public bool IsCampaignCompleted => WorldMap.CompletedActIds.Contains("ACT03");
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

    /// <summary>Equips canonical classless starter gear (`12` §1.3) and starts PoE-style Intro in `AR01`.</summary>
    public void InitializeStarterLoadout()
    {
        Progression.UnlockedSkillIds.Clear();
        Progression.UnlockedSkillIds.AddRange(["SKL001", "SKL002", "SKL003", "SKL004", "SKL005", "SKL006", "SKL008", "SKL009"]);
        Progression.UnlockedSupportIds.Clear();
        Progression.UnlockedSupportIds.AddRange(["SUP001", "SUP002", "SUP004", "SUP006", "SUP007", "SUP008", "SUP011", "SUP012"]);

        WorldMap.ResetCampaignProgress(initialTierUnlocked: 1);
        UnlockedWaypointIds.Clear();
        UnlockedWaypointIds.Add("AR01");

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

        UnlockedWaypointIds.UnionWith(["AR01", "AR02", "AR03", "AR04"]);
        WorldMap.UnlockEndgameTiers(4);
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
            string nextHubTarget = !WorldMap.ClearedAreaIds.Contains("AR01") ? "AR01"
                : !WorldMap.ClearedAreaIds.Contains("AR02") ? "AR02"
                : !WorldMap.ClearedAreaIds.Contains("AR03") ? "AR03"
                : "AR01";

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
                Exits = [new MapExitDef(nextHubTarget), new MapExitDef("AR01"), new MapExitDef("AR03")],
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

        UnlockedWaypointIds.Add(areaId);
        if (areaId == "AR04") UnlockedWaypointIds.Add("AR02");

        foreach (var lore in Catalog.LoreEntries.Values)
        {
            if (lore.UnlockEvent == "AreaEntered" && lore.UnlockRefId == areaId)
                UnlockedLoreIds.Add(lore.Id);
        }

        LastStatusToast = $"Entered {Loc.Key(map.Name)} (Lv.{WorldMap.EffectiveMonsterLevel})";
    }

    public bool TravelToWaypoint(string areaId, int tier = 1)
    {
        if (!UnlockedWaypointIds.Contains(areaId))
        {
            LastStatusToast = $"Waypoint {areaId} locked — advance campaign to unlock.";
            return false;
        }
        EnterArea(areaId, tier);
        return true;
    }

    public System.Numerics.Vector2? GetExitPortalWorldPosition()
    {
        var map = WorldMap.CurrentArea;
        if (map == null || map.Exits.Count == 0) return null;
        return map.SpawnPoints.Count > 0
            ? map.SpawnPoints[^1] + new System.Numerics.Vector2(5f, 0f)
            : new System.Numerics.Vector2(10f, 0f);
    }

    public string? GetNextExitAreaId()
    {
        var map = WorldMap.CurrentArea;
        if (map == null || map.Exits.Count == 0) return null;

        return map.Id switch
        {
            "AR01" => (!WorldMap.ClearedAreaIds.Contains("AR01") || !WorldMap.CompletedActIds.Contains("ACT01"))
                ? "AR04"
                : map.Exits[0].ToAreaId,
            "AR04" => !WorldMap.ClearedAreaIds.Contains("AR02")
                ? "AR02"
                : !WorldMap.ClearedAreaIds.Contains("AR03")
                    ? "AR03"
                    : "AR01",
            "AR02" => map.Exits[0].ToAreaId,
            "AR03" => "AR04",
            _ => map.Exits[0].ToAreaId
        };
    }

    public bool TryUseExitPortalAt(System.Numerics.Vector2 worldPos, float radiusMeters = 2.4f)
    {
        HandleDefeatedMonsters();

        var map = WorldMap.CurrentArea;
        var exitWorld = GetExitPortalWorldPosition();
        if (map == null || exitWorld == null || map.Exits.Count == 0) return false;
        if (System.Numerics.Vector2.DistanceSquared(worldPos, exitWorld.Value) > radiusMeters * radiusMeters)
            return false;

        var primaryExit = map.Exits[0];
        if (!WorldMap.CanUseExit(primaryExit, Catalog.Acts))
        {
            LastStatusToast = "Exit locked — defeat The Warlord (B01) first!";
            return false;
        }

        string targetArea = GetNextExitAreaId() ?? primaryExit.ToAreaId;

        if (map.Id == "AR01")
        {
            WorldMap.ClearedAreaIds.Add("AR01");
            WorldMap.CompletedActIds.Add("ACT01");
            UnlockedWaypointIds.Add("AR04");
            UnlockedWaypointIds.Add("AR02");
        }
        else if (map.Id == "AR02")
        {
            WorldMap.ClearedAreaIds.Add("AR02");
            WorldMap.CompletedActIds.Add("ACT02");
            UnlockedWaypointIds.Add("AR03");
        }
        else if (map.Id == "AR03")
        {
            WorldMap.ClearedAreaIds.Add("AR03");
            WorldMap.CompletedActIds.Add("ACT03");
            WorldMap.UnlockEndgameTiers(4);
            UnlockedWaypointIds.UnionWith(["AR01", "AR02", "AR03", "AR04"]);
        }
        else
        {
            WorldMap.ClearedAreaIds.Add(map.Id);
        }

        EnterArea(targetArea, WorldMap.CurrentEndgameTier);
        return true;
    }
}

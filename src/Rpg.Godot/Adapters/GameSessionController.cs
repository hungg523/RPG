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
    public SpawnSystem SpawnSystem { get; } = new();
    public WorldMapManager WorldMap { get; } = new();
    public HazardSystem HazardSystem { get; } = new();
    public AchievementTracker Achievements { get; }
    public SaveManager SaveManager { get; } = new();

    public List<MonsterEntity> ActiveMonsters { get; } = [];
    public HashSet<string> UnlockedLoreIds { get; } = new(StringComparer.Ordinal);
    public Dictionary<int, (string SkillId, List<string> SupportIds)> SkillBar { get; } = new();

    public string LastStatusToast { get; private set; } = "Ready";
    public float UiScalePercent { get; set; } = 100f;

    public GameSessionController(ulong seed = 20261114UL)
    {
        Catalog = SliceCatalogFactory.CreateSliceCatalog();
        Rng = new SeededRng(seed);
        Events = new EventBus(Clock);
        Player = new Combatant("Ashwalker", CombatantKind.Player, 1);
        PassiveTree = new PassiveTree(Catalog.PassiveNodes.Values);
        Achievements = new AchievementTracker(Catalog.Achievements.Values);
        Achievements.RegisterHandlers(Events, WorldMap, Player);

        InitializeStarterLoadout();
    }

    /// <summary>Equips canonical classless starter gear (`12` §1.3: `BASE001` Wand + `SKL001` Fireball, `SKL006` Arcane Lash).</summary>
    public void InitializeStarterLoadout()
    {
        Progression.UnlockedSkillIds.Clear();
        Progression.UnlockedSkillIds.AddRange(["SKL001", "SKL004", "SKL006", "SKL002"]);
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

    public void EnterArea(string areaId, int tier = 1)
    {
        if (!Catalog.Maps.TryGetValue(areaId, out var map)) return;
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
        HazardSystem.InitializeAreaHazards(areaId, Catalog.Hazards.Values.ToList(), Rng);

        foreach (var lore in Catalog.LoreEntries.Values)
        {
            if (lore.UnlockEvent == "AreaEntered" && lore.UnlockRefId == areaId)
                UnlockedLoreIds.Add(lore.Id);
        }

        LastStatusToast = $"Entered {Loc.Key(map.Name)} (Lv.{WorldMap.EffectiveMonsterLevel})";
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

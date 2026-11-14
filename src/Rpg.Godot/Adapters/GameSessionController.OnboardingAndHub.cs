using System.Numerics;
using Rpg.Core.Common;
using Rpg.Core.Items;

namespace Rpg.Godot.Adapters;

public sealed partial class GameSessionController
{
    public bool IsTrueStarterMode { get; private set; }
    public bool IntroSupplyCacheOpened { get; private set; }

    /// <summary>
    /// Starts a fresh expedition either as a true Level 1 starter in Prologue `AR01`
    /// or as a Level 24 sandbox preview build.
    /// </summary>
    public void StartNewCampaignCharacter(string characterName, string archetype, bool trueLevel1Starter = true)
    {
        string normalizedArchetype = archetype.Trim().ToUpperInvariant() switch
        {
            "ARCANIST" => "ARCANIST",
            "VANGUARD" => "VANGUARD",
            _ => "ASSASSIN"
        };

        Player.Name = string.IsNullOrWhiteSpace(characterName) ? "Ashwalker" : characterName.Trim();
        IsTrueStarterMode = trueLevel1Starter;
        IntroSupplyCacheOpened = false;

        foreach (var slot in Equipment.EquippedItems.Keys.ToList())
        {
            Equipment.Unequip(slot, Player);
        }
        foreach (var id in Inventory.Items.Select(p => p.Item.InstanceId).ToList())
        {
            Inventory.RemoveItem(id);
        }
        foreach (var id in Inventory.OverflowItems.Select(o => o.InstanceId).ToList())
        {
            Inventory.RemoveItem(id);
        }

        PassiveTree.RestoreAllocated([], Player);
        Progression.RestoreState(1, 0, 0, 10, 10, 10, Player);
        DoTs.ClearTarget(Player.Id);
        Player.SetStatusModifiers([]);
        FlaskCooldownUntil.Clear();
        UnlockedLoreIds.Clear();
        UnlockedWaypointIds.Clear();
        WorldMap.ResetCampaignProgress(initialTierUnlocked: 1);

        if (!trueLevel1Starter)
        {
            PrepareRichPreviewState("AR01", normalizedArchetype, bossPhaseTarget: 1);
            IsTrueStarterMode = false;
            return;
        }

        ActiveBuildArchetype = normalizedArchetype;
        Progression.UnlockedSkillIds.Clear();
        Progression.UnlockedSupportIds.Clear();
        SkillBar.Clear();

        var affixes = Catalog.Affixes.Values.ToList();
        if (normalizedArchetype == "ARCANIST")
        {
            Progression.UnlockedSkillIds.AddRange(["SKL001", "SKL002"]);
            Progression.UnlockedSupportIds.Add("SUP001");
            Equipment.TryEquip(AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE001"], ItemRarity.Magic, 1, affixes, Rng), Player, Events);
            Equipment.TryEquip(AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE007"], ItemRarity.Common, 1, affixes, Rng), Player, Events);
            SkillBar[1] = ("SKL001", ["SUP001"]);
            SkillBar[2] = ("SKL002", []);
        }
        else if (normalizedArchetype == "VANGUARD")
        {
            Progression.UnlockedSkillIds.AddRange(["SKL005", "SKL003"]);
            Progression.UnlockedSupportIds.Add("SUP001");
            Equipment.TryEquip(AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE003"], ItemRarity.Magic, 1, affixes, Rng), Player, Events);
            Equipment.TryEquip(AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE006"], ItemRarity.Common, 1, affixes, Rng), Player, Events);
            SkillBar[1] = ("SKL005", ["SUP001"]);
            SkillBar[2] = ("SKL003", []);
        }
        else
        {
            Progression.UnlockedSkillIds.AddRange(["SKL004", "SKL006"]);
            Progression.UnlockedSupportIds.Add("SUP006");
            Equipment.TryEquip(AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE004"], ItemRarity.Magic, 1, affixes, Rng), Player, Events);
            Equipment.TryEquip(AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE013"], ItemRarity.Common, 1, affixes, Rng), Player, Events);
            SkillBar[1] = ("SKL004", ["SUP006"]);
            SkillBar[2] = ("SKL006", []);
        }

        UnlockedWaypointIds.Add("AR01");
        EnterArea("AR01", tier: 1);
        Player.RestoreFullResources();
        LastStatusToast = $"Started Lv.1 {ActiveBuildArchetype} expedition in Ashen Fields (AR01).";
    }

    /// <summary>Handles clicking signature interactive stations in Prologue `AR01` and Safe Hub `AR04`.</summary>
    public bool TryInteractWorldObjectAt(Vector2 worldPos, out string? navigateScreen, float radiusMeters = 2.6f)
    {
        navigateScreen = null;
        string? areaId = WorldMap.CurrentArea?.Id;
        float rSq = radiusMeters * radiusMeters;

        if (areaId == "AR01" && !IntroSupplyCacheOpened)
        {
            var cachePos = new Vector2(6f, 2f);
            if (Vector2.DistanceSquared(worldPos, cachePos) <= rSq)
            {
                IntroSupplyCacheOpened = true;
                var affixes = Catalog.Affixes.Values.ToList();
                var armor = AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE010"], ItemRarity.Rare, 2, affixes, Rng);
                var charm = AffixAndLootGenerator.GenerateItem(Catalog.BaseItems["BASE019"], ItemRarity.Magic, 2, affixes, Rng);
                GroundLoot.Add(new GroundLootEntry(armor, cachePos + new Vector2(0.8f, 0.3f)));
                GroundLoot.Add(new GroundLootEntry(charm, cachePos + new Vector2(-0.8f, 0.5f)));
                Progression.GrantExperience(60, Player, Events);
                RecordAudioVfx("SFX_LOOT_DROP");
                LastStatusToast = "Opened Wayfarer Supply Cache! Starter gear dropped.";
                return true;
            }
        }
        else if (areaId == "AR04")
        {
            if (Vector2.DistanceSquared(worldPos, new Vector2(-4f, 2.5f)) <= rSq)
            {
                DoTs.ClearTarget(Player.Id);
                Player.SetStatusModifiers([]);
                Player.RestoreFullResources();
                FlaskCooldownUntil.Clear();
                RecordAudioVfx("SFX_LEVEL_UP");
                LastStatusToast = "Sanctuary Wellspring: Vitals restored & Flasks recharged.";
                return true;
            }

            if (Vector2.DistanceSquared(worldPos, new Vector2(0f, -3.5f)) <= rSq)
            {
                navigateScreen = "Inventory";
                LastStatusToast = "Opened Caravan Stash & Equipment.";
                return true;
            }

            if (Vector2.DistanceSquared(worldPos, new Vector2(4.5f, 2.5f)) <= rSq)
            {
                UnlockedWaypointIds.UnionWith(["AR04", "AR05", "AR02"]);
                navigateScreen = "Map";
                LastStatusToast = "Activated Hearthfall Riftgate Obelisk.";
                return true;
            }
        }

        return false;
    }

    public string GetActiveQuestObjectiveText()
    {
        string areaId = WorldMap.CurrentArea?.Id ?? "AR01";
        return areaId switch
        {
            "AR01" => $"PROLOGUE: ASHEN FIELDS\n• {(IntroSupplyCacheOpened ? "[Done]" : "[Optional]")} Open Supply Cache (6, 2)\n• Clear Thralls & use Exit -> AR04 Hub",
            "AR04" => "HUB: HEARTHFALL SANCTUARY\n• Wellspring (-4,2.5) | Stash (0,-3.5) | Obelisk (4.5,2.5)\n• Advance Act I: AR05 Glass March -> AR06 Bastion",
            "AR05" => "ACT I (MAP 1/2): THE GLASS MARCH\n• Cross fallglass trenches & avoid Ember Vents\n• Reach Eastern Gate -> AR06 Cinderwatch Bastion",
            "AR06" => $"ACT I BOSS (MAP 2/2): CINDERWATCH BASTION\n• {(WorldMap.KilledBossIds.Contains("B02") ? "[Done]" : "[Active]")} Slay B02 The High Cantor\n• Take Bastion Portal -> AR04 / Act II",
            "AR02" or "AR07" => "ACT II: BENEATH THE WATERLINE\n• Clear Sunken Crypt (AR02) & Ossuary Boss B03 (AR07)",
            "AR08" or "AR03" => "ACT III: THE BOUND GATE\n• Cross Pass of Spears (AR08) & slay B01 Warlord (AR03)",
            _ => $"ENDGAME RESONANCE: {areaId} (T{WorldMap.CurrentEndgameTier})\n• Slay Guardian ({WorldMap.CurrentArea?.BossId ?? "Boss"})"
        };
    }
}

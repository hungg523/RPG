using Rpg.Core.AI;
using Rpg.Core.Items;
using Rpg.Core.Progression;
using Rpg.Core.Skills;
using Rpg.Core.Status;
using Rpg.Core.World;

namespace Rpg.Content;

public enum TriggerEventType
{
    OnHit,
    OnCritical,
    OnKill,
    OnDamageTaken,
    OnStart,
    OnEnd
}

public sealed record TriggerData
{
    public string Id { get; init; } = string.Empty;
    public TriggerEventType Event { get; init; } = TriggerEventType.OnHit;
    public float Chance { get; init; } = 1.0f;
    public int Priority { get; init; }
    public float MinIntervalSeconds { get; init; } = 0.1f;
    public IReadOnlyList<SkillEffectDef> Effects { get; init; } = [];
}

/// <summary>
/// Central content registry holding every authored game definition (`18` §2.2, `26` §19).
/// Call `Freeze()` after bootstrap validation before sharing across concurrent sessions.
/// </summary>
public sealed class ContentRegistry
{
    private ItemRulesPack _itemRules = ItemRulesCatalog.CreateDefault();
    private EconomyRulesPack _economyRules = EconomyRulesPack.CreateDefault();

    public string SchemaVersion { get; init; } = "1.0.0";
    public string ContentVersion { get; init; } = "1.11.0";
    public bool IsFrozen { get; private set; }

    public Dictionary<string, StatusEffectDefinition> StatusEffects { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, TriggerData> Triggers { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, SkillData> Skills { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, SupportData> Supports { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, PassiveNodeData> PassiveNodes { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, BaseItemData> BaseItems { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, AffixData> Affixes { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, UniqueItemData> UniqueItems { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, MonsterData> Monsters { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, MonsterModData> MonsterMods { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, LootTableData> LootTables { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, MapData> Maps { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, ActData> Acts { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, MapModifierData> MapModifiers { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, HazardData> Hazards { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, AchievementData> Achievements { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, LoreEntryData> LoreEntries { get; } = new(StringComparer.Ordinal);

    /// <summary>Socketable item components authored in the original catalog.</summary>
    public Dictionary<string, ItemComponentData> Components { get; } = new(StringComparer.Ordinal);

    /// <summary>Currency crafting orb metadata loaded from data/CraftingOrbs.</summary>
    public Dictionary<string, CurrencyOrbData> CraftingOrbs { get; } = new(StringComparer.Ordinal);

    /// <summary>Ashmarked Relics target-farmable from specific elites &amp; bosses.</summary>
    public Dictionary<string, MonsterInfrequentData> MonsterInfrequents { get; } = new(StringComparer.Ordinal);

    /// <summary>Deep Fishbone Skill Tree nodes for Core Class Skills (SKL001, SKL004, SKL006).</summary>
    public Dictionary<string, FishboneNodeData> FishboneNodes { get; } = new(StringComparer.Ordinal);

    /// <summary>Unified nested drop tables driving monster, elite, mini-boss, and boss rewards.</summary>
    public Dictionary<string, DropTableV2> DropTables { get; } = new(StringComparer.Ordinal);

    /// <summary>Canonical Flame Crystal economy currency definitions (CUR_*).</summary>
    public Dictionary<string, CanonicalCurrencyDef> Currencies { get; } = new(StringComparer.Ordinal);

    /// <summary>Data-driven rarity affix rules and currency crafting rules loaded from data/Rules/item_rules.json.</summary>
    public ItemRulesPack ItemRules
    {
        get => _itemRules;
        set
        {
            AssertNotFrozen();
            _itemRules = value;
        }
    }

    /// <summary>Data-driven Flame Crystal economy rules loaded from data/Rules/economy.json.</summary>
    public EconomyRulesPack EconomyRules
    {
        get => _economyRules;
        set
        {
            AssertNotFrozen();
            _economyRules = value;
        }
    }

    /// <summary>Boss encounter phase scripts and on-kill progression effects (ENC_*).</summary>
    public Dictionary<string, BossEncounterData> BossEncounters { get; } = new(StringComparer.Ordinal);

    /// <summary>Canonical data-driven quests (QST_*).</summary>
    public Dictionary<string, QuestDefinition> Quests { get; } = new(StringComparer.Ordinal);

    /// <summary>Canonical data-driven NPCs (NPC_*).</summary>
    public Dictionary<string, NpcDefinition> Npcs { get; } = new(StringComparer.Ordinal);

    public void Freeze() => IsFrozen = true;

    private void AssertNotFrozen()
    {
        if (IsFrozen) throw new InvalidOperationException("ContentRegistry is frozen and cannot be mutated at runtime.");
    }

    public Dictionary<string, MonsterData> GetCombinedMonsters()
        => new(Monsters, StringComparer.Ordinal);

    public IEnumerable<string> EnumerateAllIds()
    {
        foreach (var id in StatusEffects.Keys) yield return id;
        foreach (var id in Triggers.Keys) yield return id;
        foreach (var id in Skills.Keys) yield return id;
        foreach (var id in Supports.Keys) yield return id;
        foreach (var id in PassiveNodes.Keys) yield return id;
        foreach (var id in BaseItems.Keys) yield return id;
        foreach (var id in Affixes.Keys) yield return id;
        foreach (var id in UniqueItems.Keys) yield return id;
        foreach (var id in Monsters.Keys) yield return id;
        foreach (var id in MonsterMods.Keys) yield return id;
        foreach (var id in LootTables.Keys) yield return id;
        foreach (var id in Maps.Keys) yield return id;
        foreach (var id in Acts.Keys) yield return id;
        foreach (var id in MapModifiers.Keys) yield return id;
        foreach (var id in Hazards.Keys) yield return id;
        foreach (var id in Achievements.Keys) yield return id;
        foreach (var id in LoreEntries.Keys) yield return id;
        foreach (var id in Components.Keys) yield return id;
        foreach (var id in CraftingOrbs.Keys) yield return id;
        foreach (var id in MonsterInfrequents.Keys) yield return id;
        foreach (var id in FishboneNodes.Keys) yield return id;
        foreach (var id in DropTables.Keys) yield return id;
        foreach (var id in Currencies.Keys) yield return id;
        foreach (var id in BossEncounters.Keys) yield return id;
        foreach (var id in Quests.Keys) yield return id;
        foreach (var id in Npcs.Keys) yield return id;
    }
}

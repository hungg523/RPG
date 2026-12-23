using Rpg.Core.Modifiers;
using Rpg.Core.Stats;

namespace Rpg.Core.Items;

public enum ItemSlot
{
    MainHand,
    OffHand,
    Helm,
    Chest,
    Gloves,
    Boots,
    Amulet,
    RingLeft,
    RingRight,
    Quiver
}

public enum ItemClass
{
    Wand,
    Staff,
    Sword,
    Dagger,
    Bow,
    Shield,
    Helm,
    Chest,
    Gloves,
    Boots,
    Amulet,
    Ring,
    Quiver
}

public enum WeaponHands
{
    OneHand,
    TwoHand
}

public enum ItemRarity
{
    Common,
    Magic,
    Rare,
    Unique
}

public enum AffixSlotKind
{
    Prefix,
    Suffix
}

public enum AffixScope
{
    Global,
    Local
}

public sealed record BaseItemData
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public ItemSlot Slot { get; init; }
    public ItemClass ItemClass { get; init; }
    public WeaponHands Hands { get; init; } = WeaponHands.OneHand;
    public float MinDamage { get; init; }
    public float MaxDamage { get; init; }
    public float AttackSpeed { get; init; } = 1.0f;
    public float CritChance { get; init; } = 5.0f;
    public float RangeMeters { get; init; } = 2.5f;
    public int Armour { get; init; }
    public int Evasion { get; init; }
    public int EnergyShield { get; init; }
    public int RequiredLevel { get; init; } = 1;
    public int RequiredStrength { get; init; }
    public int RequiredDexterity { get; init; }
    public int RequiredIntelligence { get; init; }
    public int Width { get; init; } = 1;
    public int Height { get; init; } = 1;
    public IReadOnlyList<Modifier> ImplicitModifiers { get; init; } = [];
    public IReadOnlyList<string> AffixTags { get; init; } = [];
}

public sealed record AffixTierData(int ItemLevel, float Min, float Max, int TierNumber);

public sealed record AffixData
{
    public string Id { get; init; } = string.Empty;
    public AffixSlotKind Slot { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public AffixScope Scope { get; init; } = AffixScope.Global;
    public Modifier ModifierTemplate { get; init; } = new();
    public IReadOnlyList<AffixTierData> Tiers { get; init; } = [];
    public int Weight { get; init; } = 100;
    public IReadOnlyList<string> Tags { get; init; } = [];
    public string StatGroup { get; init; } = string.Empty;
}

public sealed record UniqueItemData
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string BaseItemId { get; init; } = string.Empty;
    public int RequiredItemLevel { get; init; } = 1;
    public string DropRestrictionKind { get; init; } = "WorldDrop";
    public string DropRestrictionRefId { get; init; } = string.Empty;
    public IReadOnlyList<Modifier> UniqueEffects { get; init; } = [];
    public string FlavorText { get; init; } = string.Empty;
}

public sealed record RolledAffixInstance(
    string AffixId,
    string DisplayName,
    AffixSlotKind Slot,
    AffixScope Scope,
    int TierNumber,
    Modifier Modifier);

public sealed class ItemInstance
{
    public Guid InstanceId { get; init; } = Guid.NewGuid();
    public required BaseItemData BaseItem { get; init; }
    public ItemRarity Rarity { get; set; } = ItemRarity.Common;
    public int ItemLevel { get; init; } = 1;
    public string DisplayName { get; set; } = string.Empty;
    public string? UniqueId { get; init; }
    public string FlavorText { get; init; } = string.Empty;
    public List<RolledAffixInstance> Prefixes { get; } = [];
    public List<RolledAffixInstance> Suffixes { get; } = [];
    public List<Modifier> UniqueModifiers { get; } = [];

    // Attached Socket Components & Monster Infrequents (MI)
    public string? AttachedComponentId { get; set; }
    public string? AttachedComponentName { get; set; }
    public List<Modifier> ComponentModifiers { get; } = [];
    public bool IsMonsterInfrequent { get; set; }
    public string? MonsterInfrequentId { get; set; }
    public List<Modifier> MonsterInfrequentModifiers { get; } = [];

    /// <summary>Applies Local weapon/defense affixes before resolving effective item stats (`14` §1.4).</summary>
    public (float MinDmg, float MaxDmg, float Aps, int Armour, int Evasion, int EnergyShield) GetResolvedLocalStats()
    {
        var allAffixes = Prefixes.Concat(Suffixes).Where(a => a.Scope == AffixScope.Local).ToList();

        float flatPhys = allAffixes.Where(a => a.Modifier.Type == ModifierType.DamageAdded && a.Modifier.Mode == ModifierMode.Added)
                                   .Sum(a => a.Modifier.Value);
        float pctPhys = allAffixes.Where(a => a.Modifier.Type == ModifierType.DamageMultiplier && a.Modifier.Mode == ModifierMode.Increased)
                                  .Sum(a => a.Modifier.Value);
        float pctAps = allAffixes.Where(a => a.Modifier.Type == ModifierType.AttackSpeed && a.Modifier.Mode == ModifierMode.Increased)
                                 .Sum(a => a.Modifier.Value);

        float minDmg = (BaseItem.MinDamage + flatPhys) * (1f + pctPhys);
        float maxDmg = (BaseItem.MaxDamage + flatPhys) * (1f + pctPhys);
        float aps = BaseItem.AttackSpeed * (1f + pctAps);

        int esBonus = (int)allAffixes.Where(a => a.Modifier.Type == ModifierType.EnergyShield && a.Modifier.Mode == ModifierMode.Added).Sum(a => a.Modifier.Value);
        int evaBonus = (int)allAffixes.Where(a => a.Modifier.Type == ModifierType.Evasion && a.Modifier.Mode == ModifierMode.Added).Sum(a => a.Modifier.Value);

        return (minDmg, maxDmg, aps, BaseItem.Armour, BaseItem.Evasion + evaBonus, BaseItem.EnergyShield + esBonus);
    }

    public List<Modifier> GetCharacterModifiers()
    {
        var mods = new List<Modifier>();
        mods.AddRange(BaseItem.ImplicitModifiers);
        mods.AddRange(MonsterInfrequentModifiers);
        mods.AddRange(ComponentModifiers);

        var local = GetResolvedLocalStats();
        if (local.Evasion > 0)
            mods.Add(new Modifier { Id = $"{InstanceId}_EVA", Type = ModifierType.Evasion, Mode = ModifierMode.Added, AppliesTo = "Evasion", Value = local.Evasion });
        if (local.EnergyShield > 0)
            mods.Add(new Modifier { Id = $"{InstanceId}_ES", Type = ModifierType.EnergyShield, Mode = ModifierMode.Added, AppliesTo = "EnergyShield", Value = local.EnergyShield });

        foreach (var afx in Prefixes.Concat(Suffixes))
        {
            if (afx.Scope == AffixScope.Global)
                mods.Add(afx.Modifier);
        }

        mods.AddRange(UniqueModifiers);
        return mods;
    }
}

public enum CurrencyOrbType
{
    Transmutation,
    Alteration,
    Regal,
    Alchemy,
    Chaos,
    Exalted
}

public sealed record CurrencyOrbData(
    string Id,
    CurrencyOrbType OrbType,
    string Name,
    string Description);

public sealed record ItemComponentData(
    string Id,
    string Name,
    IReadOnlyList<ItemSlot> ApplicableSlots,
    IReadOnlyList<Modifier> Modifiers,
    string Description,
    IReadOnlyList<string>? TargetCoreSkillIds = null,
    int AddedProjectiles = 0,
    int AddedPierceCount = 0,
    float AreaRadiusBonus = 0f,
    float CooldownReductionPercent = 0f,
    DamageType? ConvertedDamageType = null,
    int Tier = 1,
    int DropWeight = 20,
    int MinAreaLevel = 1,
    long ForgeCostDust = 5);

public sealed record MonsterInfrequentData(
    string Id,
    string Name,
    string BaseItemId,
    IReadOnlyList<string> DropSourceMonsterIds,
    float DropChance,
    IReadOnlyList<Modifier> ImplicitModifiers,
    string FlavorText);

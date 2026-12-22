using Rpg.Core.Common;
using Rpg.Core.Modifiers;

namespace Rpg.Core.Items;

public sealed record CraftingActionResult(bool Success, string Message);

/// <summary>
/// Crafting &amp; socket system:
/// - 6 Crafting Currency Orbs (Transmutation, Alteration, Regal, Alchemy, Chaos, Exalted) preserving Ashmarked Relic implicits &amp; attached components.
/// - Component socketing onto matching item slots.
/// - Monster Infrequent (MI) drop assembly combining iconic MI implicits with Rare affixes.
/// </summary>
public static class HybridCraftingAndComponentSystem
{
    public const int MaxRarePrefixes = 3;
    public const int MaxRareSuffixes = 3;

    public static (bool CanApply, string Reason) CanApplyOrb(
        ItemInstance item,
        CurrencyOrbType orb,
        IReadOnlyList<CraftingOrbRuleDef>? rules = null)
    {
        if (item.Rarity == ItemRarity.Unique)
            return (false, "Cannot craft Unique items with crafting currencies.");

        var rule = ResolveRule(orb, rules);
        if (rule == null)
            return (false, "Unsupported crafting currency.");

        if (item.Rarity != rule.RequiredRarity)
            return (false, $"{rule.DisplayName} requires a {rule.RequiredRarity} item.");

        if (rule.AddSingleAffixCount > 0 && !rule.ClearExistingAffixes && rule.ResultRarity == ItemRarity.Rare)
        {
            if (item.Prefixes.Count >= rule.MaxRareAffixesPerSide && item.Suffixes.Count >= rule.MaxRareAffixesPerSide)
                return (false, $"Item already has maximum Rare affixes ({rule.MaxRareAffixesPerSide} Prefixes + {rule.MaxRareAffixesPerSide} Suffixes).");
        }
        return (true, string.Empty);
    }

    public static CraftingActionResult ApplyCurrencyOrb(
        ItemInstance item,
        CurrencyOrbType orb,
        IReadOnlyList<AffixData> affixPool,
        SeededRng rng,
        IReadOnlyList<CraftingOrbRuleDef>? rules = null)
    {
        var (canApply, reason) = CanApplyOrb(item, orb, rules);
        if (!canApply)
            return new CraftingActionResult(false, reason);

        var rule = ResolveRule(orb, rules)!;
        var usedStatGroups = BuildUsedStatGroups(item, affixPool);

        var prevPrefixes = item.Prefixes.ToList();
        var prevSuffixes = item.Suffixes.ToList();
        var prevRarity = item.Rarity;

        if (rule.ClearExistingAffixes)
        {
            item.Prefixes.Clear();
            item.Suffixes.Clear();
            usedStatGroups.Clear();
            item.Rarity = rule.ResultRarity;
            RollMultipleAffixes(item, affixPool, AffixSlotKind.Prefix, rule.TargetPrefixes, rule.MinTier, rule.MaxTier, usedStatGroups, rng);
            RollMultipleAffixes(item, affixPool, AffixSlotKind.Suffix, rule.TargetSuffixes, rule.MinTier, rule.MaxTier, usedStatGroups, rng);
            if (item.Prefixes.Count == 0 && item.Suffixes.Count == 0 && (rule.TargetPrefixes > 0 || rule.TargetSuffixes > 0))
            {
                item.Prefixes.Clear();
                item.Prefixes.AddRange(prevPrefixes);
                item.Suffixes.Clear();
                item.Suffixes.AddRange(prevSuffixes);
                item.Rarity = prevRarity;
                return new CraftingActionResult(false, $"No eligible affixes available for {rule.DisplayName}.");
            }
        }
        else
        {
            item.Rarity = rule.ResultRarity;
            for (int i = 0; i < rule.AddSingleAffixCount; i++)
            {
                if (!TryRollIntoOpenRareSlot(item, affixPool, rule.MinTier, rule.MaxTier, usedStatGroups, rng))
                {
                    item.Prefixes.Clear();
                    item.Prefixes.AddRange(prevPrefixes);
                    item.Suffixes.Clear();
                    item.Suffixes.AddRange(prevSuffixes);
                    item.Rarity = prevRarity;
                    return new CraftingActionResult(false, $"No eligible open affix available for {rule.DisplayName}.");
                }
            }
        }

        if (!rule.PreserveAshmarkedRelic)
        {
            item.IsMonsterInfrequent = false;
            item.MonsterInfrequentId = null;
            item.MonsterInfrequentModifiers.Clear();
        }
        if (!rule.PreserveComponent)
        {
            item.AttachedComponentId = null;
            item.AttachedComponentName = null;
            item.ComponentModifiers.Clear();
        }

        item.DisplayName = BuildDisplayName(item);
        return new CraftingActionResult(true, $"Applied {rule.DisplayName} -> {item.DisplayName} [{item.Rarity}].");
    }

    private static CraftingOrbRuleDef? ResolveRule(CurrencyOrbType orb, IReadOnlyList<CraftingOrbRuleDef>? rules)
        => (rules ?? ItemRulesCatalog.CreateDefault().CraftingRules).FirstOrDefault(r => r.OrbType == orb);

    public static bool CanAttachComponent(ItemInstance item, ItemComponentData component)
    {
        return component.ApplicableSlots.Count == 0 || component.ApplicableSlots.Contains(item.BaseItem.Slot);
    }

    public static CraftingActionResult AttachComponent(ItemInstance item, ItemComponentData component)
    {
        if (!CanAttachComponent(item, component))
            return new CraftingActionResult(false, $"{component.Name} cannot be attached to {item.BaseItem.Slot} items.");

        item.AttachedComponentId = component.Id;
        item.AttachedComponentName = component.Name;
        item.ComponentModifiers.Clear();

        for (int i = 0; i < component.Modifiers.Count; i++)
        {
            item.ComponentModifiers.Add(component.Modifiers[i] with
            {
                Id = $"CMP_{component.Id}_{i}"
            });
        }

        return new CraftingActionResult(true, $"Socketed {component.Name} into {item.DisplayName}.");
    }

    public static ItemInstance CreateMonsterInfrequentItem(
        MonsterInfrequentData mi,
        BaseItemData baseItem,
        int itemLevel,
        IReadOnlyList<AffixData> affixPool,
        SeededRng rng)
    {
        var item = new ItemInstance
        {
            BaseItem = baseItem,
            Rarity = ItemRarity.Rare,
            ItemLevel = Math.Max(1, itemLevel),
            IsMonsterInfrequent = true,
            MonsterInfrequentId = mi.Id,
            FlavorText = mi.FlavorText
        };

        for (int i = 0; i < mi.ImplicitModifiers.Count; i++)
        {
            item.MonsterInfrequentModifiers.Add(mi.ImplicitModifiers[i] with
            {
                Id = $"MI_{mi.Id}_{i}"
            });
        }

        var usedStatGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        RollMultipleAffixes(item, affixPool, AffixSlotKind.Prefix, 2, 1, 2, usedStatGroups, rng);
        RollMultipleAffixes(item, affixPool, AffixSlotKind.Suffix, 2, 1, 2, usedStatGroups, rng);

        item.DisplayName = BuildDisplayName(item, mi.Name);
        return item;
    }

    public static string BuildDisplayName(ItemInstance item, string? miBaseName = null)
    {
        string generated = AffixAndLootGenerator.BuildGeneratedName(item);
        if (!item.IsMonsterInfrequent)
            return generated;

        if (!string.IsNullOrWhiteSpace(miBaseName))
            return $"[MI] {miBaseName} ({generated})";

        return generated.StartsWith("[MI] ", StringComparison.Ordinal) ? generated : $"[MI] {generated}";
    }

    private static HashSet<string> BuildUsedStatGroups(ItemInstance item, IReadOnlyList<AffixData> affixPool)
    {
        var groups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rolled in item.Prefixes.Concat(item.Suffixes))
        {
            var def = affixPool.FirstOrDefault(a => a.Id == rolled.AffixId);
            groups.Add(def != null && !string.IsNullOrWhiteSpace(def.StatGroup) ? def.StatGroup : rolled.AffixId);
        }
        return groups;
    }

    private static bool TryRollIntoOpenRareSlot(
        ItemInstance item,
        IReadOnlyList<AffixData> affixPool,
        int minTierNum,
        int maxTierNum,
        HashSet<string> usedStatGroups,
        SeededRng rng)
    {
        bool canPrefix = item.Prefixes.Count < MaxRarePrefixes;
        bool canSuffix = item.Suffixes.Count < MaxRareSuffixes;
        if (!canPrefix && !canSuffix)
            return false;

        AffixSlotKind primarySlot = (!canSuffix || (canPrefix && rng.NextInt(0, 2) == 0))
            ? AffixSlotKind.Prefix
            : AffixSlotKind.Suffix;

        if (TryRollOneAffix(item, affixPool, primarySlot, minTierNum, maxTierNum, usedStatGroups, rng))
            return true;

        AffixSlotKind secondarySlot = primarySlot == AffixSlotKind.Prefix ? AffixSlotKind.Suffix : AffixSlotKind.Prefix;
        bool canSecondary = secondarySlot == AffixSlotKind.Prefix ? canPrefix : canSuffix;
        return canSecondary && TryRollOneAffix(item, affixPool, secondarySlot, minTierNum, maxTierNum, usedStatGroups, rng);
    }

    private static void RollMultipleAffixes(
        ItemInstance item,
        IReadOnlyList<AffixData> affixPool,
        AffixSlotKind slot,
        int count,
        int minTierNum,
        int maxTierNum,
        HashSet<string> usedStatGroups,
        SeededRng rng)
    {
        for (int i = 0; i < count; i++)
        {
            if (!TryRollOneAffix(item, affixPool, slot, minTierNum, maxTierNum, usedStatGroups, rng))
                break;
        }
    }

    private static bool TryRollOneAffix(
        ItemInstance item,
        IReadOnlyList<AffixData> pool,
        AffixSlotKind slot,
        int minTierNum,
        int maxTierNum,
        HashSet<string> usedStatGroups,
        SeededRng rng)
    {
        var candidates = pool.Where(a =>
            a.Slot == slot &&
            !usedStatGroups.Contains(a.StatGroup) &&
            (a.Tags.Count == 0 || a.Tags.Any(t => item.BaseItem.AffixTags.Contains(t, StringComparer.OrdinalIgnoreCase))))
            .ToList();

        if (candidates.Count == 0)
            candidates = pool.Where(a => a.Slot == slot && !usedStatGroups.Contains(a.StatGroup)).ToList();

        if (candidates.Count == 0)
            return false;

        int totalWeight = candidates.Sum(c => Math.Max(1, c.Weight));
        int roll = rng.NextInt(0, totalWeight);
        AffixData chosen = candidates[0];
        foreach (var c in candidates)
        {
            int w = Math.Max(1, c.Weight);
            if (roll < w) { chosen = c; break; }
            roll -= w;
        }

        var eligibleTier = chosen.Tiers
            .Where(t => t.ItemLevel <= item.ItemLevel && t.TierNumber >= minTierNum && t.TierNumber <= maxTierNum)
            .OrderBy(t => t.TierNumber)
            .FirstOrDefault()
            ?? chosen.Tiers.Where(t => t.TierNumber >= minTierNum && t.TierNumber <= maxTierNum).OrderByDescending(t => t.TierNumber).FirstOrDefault()
            ?? chosen.Tiers.OrderByDescending(t => t.TierNumber).First();

        float rolledVal = MathF.Round(rng.NextRange(eligibleTier.Min, eligibleTier.Max), 3);
        if (eligibleTier.Max >= 2f) rolledVal = MathF.Round(rolledVal);

        var targetList = slot == AffixSlotKind.Prefix ? item.Prefixes : item.Suffixes;
        string groupKey = string.IsNullOrWhiteSpace(chosen.StatGroup) ? chosen.Id : chosen.StatGroup;
        usedStatGroups.Add(groupKey);
        targetList.Add(new RolledAffixInstance(
            chosen.Id,
            chosen.DisplayName,
            chosen.Slot,
            chosen.Scope,
            eligibleTier.TierNumber,
            chosen.ModifierTemplate with
            {
                Id = $"MOD_{chosen.Id}_{targetList.Count}",
                Value = rolledVal
            }));

        return true;
    }
}

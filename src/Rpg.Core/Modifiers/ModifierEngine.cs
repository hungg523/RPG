using Rpg.Core.Stats;

namespace Rpg.Core.Modifiers;

/// <summary>
/// Evaluates stacked modifiers strictly following `11` §1.3:
/// (Base + Added) * (1 + ΣIncreased - ΣReduced) * Π(1 + More_i) * Π(1 - Less_j).
/// </summary>
public static class ModifierEngine
{
    public static bool MatchesCategory(string? modifierAppliesTo, ReadOnlySpan<string> targetCategories)
    {
        if (string.IsNullOrWhiteSpace(modifierAppliesTo) ||
            string.Equals(modifierAppliesTo, "All", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var category in targetCategories)
        {
            if (string.Equals(modifierAppliesTo, category, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static float Aggregate(
        float baseValue,
        IEnumerable<Modifier> modifiers,
        ModifierType targetType,
        params string[] targetCategories)
    {
        float added = 0f;
        float increased = 0f;
        float reduced = 0f;
        float moreProduct = 1f;
        float lessProduct = 1f;

        foreach (var mod in modifiers)
        {
            if (!IsMatchingType(mod.Type, targetType))
            {
                continue;
            }

            if (targetCategories.Length > 0 && !MatchesCategory(mod.AppliesTo, targetCategories))
            {
                continue;
            }

            switch (mod.Mode)
            {
                case ModifierMode.Added:
                    added += mod.Value;
                    break;
                case ModifierMode.Increased:
                    increased += mod.Value;
                    break;
                case ModifierMode.Reduced:
                    reduced += mod.Value;
                    break;
                case ModifierMode.More:
                    moreProduct *= 1f + mod.Value;
                    break;
                case ModifierMode.Less:
                    lessProduct *= MathF.Max(0f, 1f - mod.Value);
                    break;
            }
        }

        float incFactor = MathF.Max(0f, 1f + increased - reduced);
        return (baseValue + added) * incFactor * moreProduct * lessProduct;
    }

    public static float SumValues(
        IEnumerable<Modifier> modifiers,
        ModifierType targetType,
        params string[] targetCategories)
    {
        float total = 0f;
        foreach (var mod in modifiers)
        {
            if (!IsMatchingType(mod.Type, targetType))
            {
                continue;
            }

            if (targetCategories.Length > 0 && !MatchesCategory(mod.AppliesTo, targetCategories))
            {
                continue;
            }

            float signed = mod.Mode is ModifierMode.Reduced or ModifierMode.Less ? -mod.Value : mod.Value;
            total += signed;
        }

        return total;
    }

    private static bool IsMatchingType(ModifierType modifierType, ModifierType targetType)
    {
        if (modifierType == targetType)
        {
            return true;
        }

        // `11` §1.2: AllElementalResistance expands equally across Physical through Chaos at aggregation time.
        return modifierType == ModifierType.AllElementalResistance && targetType is
            ModifierType.PhysicalResistance or
            ModifierType.FireResistance or
            ModifierType.ColdResistance or
            ModifierType.LightningResistance or
            ModifierType.AcidResistance or
            ModifierType.ChaosResistance;
    }

    public static ModifierType ToResistanceModifierType(DamageType type) => type switch
    {
        DamageType.Physical => ModifierType.PhysicalResistance,
        DamageType.Fire => ModifierType.FireResistance,
        DamageType.Cold => ModifierType.ColdResistance,
        DamageType.Lightning => ModifierType.LightningResistance,
        DamageType.Acid => ModifierType.AcidResistance,
        DamageType.Chaos => ModifierType.ChaosResistance,
        _ => ModifierType.PhysicalResistance
    };
}

using System.Globalization;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Modifiers;
using Rpg.Core.Stats;

namespace Rpg.Core.Items;

public sealed record TooltipLine(
    string Text,
    string ColorHex,
    string ModeLabel = "",
    string Section = "Explicit",
    string? AffixSlot = null,
    string? AffixName = null,
    int? Tier = null,
    string? Scope = null,
    string? RollRange = null,
    bool IsAugmented = false);

public sealed record ItemTooltipModel
{
    public string Title { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;
    public string RarityTag { get; init; } = string.Empty;
    public IReadOnlyList<TooltipLine> Lines { get; init; } = [];
    public IReadOnlyList<TooltipLine> CompareDiffLines { get; init; } = [];
    public string FlavorText { get; init; } = string.Empty;
}

/// <summary>
/// Single authoritative tooltip formatter inside Core (`17` §7, Test U1).
/// Emits clean natural modifier strings plus structured metadata for advanced detail toggles.
/// </summary>
public static class TooltipBuilder
{
    public static ItemTooltipModel BuildItemTooltip(
        ItemInstance item,
        ItemInstance? currentlyEquippedInSlot = null,
        Combatant? character = null,
        IReadOnlyDictionary<string, AffixData>? affixCatalog = null)
    {
        var local = item.GetResolvedLocalStats();
        var lines = new List<TooltipLine>();

        if (item.BaseItem.MaxDamage > 0)
        {
            bool weaponAugmented =
                MathF.Abs(local.MinDmg - item.BaseItem.MinDamage) > 0.05f ||
                MathF.Abs(local.MaxDmg - item.BaseItem.MaxDamage) > 0.05f ||
                MathF.Abs(local.Aps - item.BaseItem.AttackSpeed) > 0.005f;
            lines.Add(new TooltipLine(
                $"Damage: {local.MinDmg:F0}–{local.MaxDmg:F0}  ·  APS: {local.Aps:F2}  ·  Crit: {item.BaseItem.CritChance:F1}%",
                weaponAugmented ? "#60a5fa" : "#e2e8f0",
                Section: "Base",
                IsAugmented: weaponAugmented));
        }

        if (local.Armour > 0 || local.Evasion > 0 || local.EnergyShield > 0)
        {
            var defenseParts = new List<string>(3);
            if (local.Armour > 0) defenseParts.Add($"Armour: {local.Armour}");
            if (local.Evasion > 0) defenseParts.Add($"Evasion: {local.Evasion}");
            if (local.EnergyShield > 0) defenseParts.Add($"Energy Shield: {local.EnergyShield}");
            bool defAugmented =
                local.Armour > item.BaseItem.Armour ||
                local.Evasion > item.BaseItem.Evasion ||
                local.EnergyShield > item.BaseItem.EnergyShield;
            lines.Add(new TooltipLine(
                string.Join("  ·  ", defenseParts),
                defAugmented ? "#60a5fa" : "#cbd5e1",
                Section: "Base",
                IsAugmented: defAugmented));
        }

        foreach (var imp in item.BaseItem.ImplicitModifiers)
        {
            lines.Add(FormatModifierLine(imp, "Implicit", affixSlot: "Implicit"));
        }

        foreach (var miMod in item.MonsterInfrequentModifiers)
        {
            lines.Add(FormatModifierLine(miMod, "MI", affixSlot: "Relic"));
        }

        foreach (var afx in item.Prefixes.Concat(item.Suffixes))
        {
            string? rollRange = ResolveRollRange(afx, affixCatalog);
            lines.Add(FormatModifierLine(
                afx.Modifier,
                "Explicit",
                affixSlot: afx.Slot.ToString(),
                affixName: afx.DisplayName,
                tier: afx.TierNumber,
                scope: afx.Scope.ToString(),
                rollRange: rollRange));
        }

        foreach (var uniMod in item.UniqueModifiers)
        {
            lines.Add(FormatModifierLine(uniMod, "Unique", affixSlot: "Unique"));
        }

        if (!string.IsNullOrWhiteSpace(item.AttachedComponentId))
        {
            lines.Add(new TooltipLine(
                $"Component: {item.AttachedComponentName ?? item.AttachedComponentId}",
                "#34d399",
                Section: "Component",
                AffixSlot: "Component"));
            lines.Add(new TooltipLine(
                "[Gem Socket: Mutates Core Skills (SKL001/004/006)]",
                "#38bdf8",
                Section: "Component",
                AffixSlot: "Component"));
            foreach (var cmpMod in item.ComponentModifiers)
            {
                lines.Add(FormatModifierLine(cmpMod, "Component", affixSlot: "Component"));
            }
        }

        var reqParts = new List<string>(4) { $"Lv. {item.BaseItem.RequiredLevel}" };
        if (item.BaseItem.RequiredStrength > 0) reqParts.Add($"{item.BaseItem.RequiredStrength} STR");
        if (item.BaseItem.RequiredDexterity > 0) reqParts.Add($"{item.BaseItem.RequiredDexterity} DEX");
        if (item.BaseItem.RequiredIntelligence > 0) reqParts.Add($"{item.BaseItem.RequiredIntelligence} INT");
        lines.Add(new TooltipLine(
            $"Requires {string.Join(", ", reqParts)}",
            "#94a3b8",
            Section: "Requirement"));

        string flavorText = (item.Rarity == ItemRarity.Unique || item.IsMonsterInfrequent) ? item.FlavorText : string.Empty;
        if (!string.IsNullOrWhiteSpace(flavorText))
        {
            lines.Add(new TooltipLine(flavorText, "#b2a89a", Section: "Flavor"));
        }

        var diffLines = new List<TooltipLine>();
        if (currentlyEquippedInSlot != null && character != null)
        {
            var currentLocal = currentlyEquippedInSlot.GetResolvedLocalStats();
            float newFlatHp = item.GetCharacterModifiers().Where(m => m.Type == ModifierType.Health && m.Mode == ModifierMode.Added).Sum(m => m.Value);
            float oldFlatHp = currentlyEquippedInSlot.GetCharacterModifiers().Where(m => m.Type == ModifierType.Health && m.Mode == ModifierMode.Added).Sum(m => m.Value);
            float hpDelta = newFlatHp - oldFlatHp;
            if (MathF.Abs(hpDelta) > 0.1f)
            {
                diffLines.Add(new TooltipLine($"Health: {(hpDelta >= 0 ? "+" : "")}{hpDelta:F0}", hpDelta >= 0 ? "#22c55e" : "#ef4444", Section: "Compare"));
            }

            if (item.BaseItem.MaxDamage > 0 && currentlyEquippedInSlot.BaseItem.MaxDamage > 0)
            {
                float dmgDelta = ((local.MinDmg + local.MaxDmg) * 0.5f * local.Aps) - ((currentLocal.MinDmg + currentLocal.MaxDmg) * 0.5f * currentLocal.Aps);
                diffLines.Add(new TooltipLine($"Weapon DPS: {(dmgDelta >= 0 ? "+" : "")}{dmgDelta:F1}", dmgDelta >= 0 ? "#22c55e" : "#ef4444", Section: "Compare"));
            }
        }

        string rarityTag = $"[{item.Rarity}]";
        if (item.IsMonsterInfrequent)
            rarityTag += " [MI]";
        if (!string.IsNullOrWhiteSpace(item.AttachedComponentId))
            rarityTag += " [+Component]";

        return new ItemTooltipModel
        {
            Title = item.DisplayName,
            Subtitle = $"{Loc.Key(item.BaseItem.Name)}  ·  ilvl {item.ItemLevel}",
            RarityTag = rarityTag,
            Lines = lines,
            CompareDiffLines = diffLines,
            FlavorText = flavorText
        };
    }

    private static string? ResolveRollRange(RolledAffixInstance afx, IReadOnlyDictionary<string, AffixData>? affixCatalog)
    {
        if (affixCatalog == null || string.IsNullOrWhiteSpace(afx.AffixId)) return null;
        if (!affixCatalog.TryGetValue(afx.AffixId, out var data)) return null;
        var tier = data.Tiers.FirstOrDefault(t => t.TierNumber == afx.TierNumber);
        if (tier == null) return null;

        bool isRatioPercent = IsRatioScaled(afx.Modifier.Type, afx.Modifier.Mode, tier.Max);
        bool isFlatPercent = !isRatioPercent && IsPercentPointStat(afx.Modifier.Type);
        float minVal = isRatioPercent ? tier.Min * 100f : tier.Min;
        float maxVal = isRatioPercent ? tier.Max * 100f : tier.Max;
        string suffix = (isRatioPercent || isFlatPercent) ? "%" : string.Empty;
        return $"{FormatNumber(minVal)}–{FormatNumber(maxVal)}{suffix}";
    }

    private static TooltipLine FormatModifierLine(
        Modifier mod,
        string section,
        string? affixSlot = null,
        string? affixName = null,
        int? tier = null,
        string? scope = null,
        string? rollRange = null)
    {
        if (string.IsNullOrWhiteSpace(mod.AppliesTo) && mod.Value == 0f)
        {
            return new TooltipLine("invalid modifier", "#6b7280", "Invalid", Section: section, AffixSlot: affixSlot);
        }

        string color = mod.Mode switch
        {
            ModifierMode.Added => "#ede7db",
            ModifierMode.Increased => "#f97316",
            ModifierMode.More => "#22d3ee",
            ModifierMode.Reduced => "#f59e0b",
            ModifierMode.Less => "#c084fc",
            _ => "#e2e8f0"
        };

        string text = FormatNaturalModifierText(mod);
        return new TooltipLine(
            text,
            color,
            mod.Mode.ToString(),
            Section: section,
            AffixSlot: affixSlot,
            AffixName: affixName,
            Tier: tier,
            Scope: scope,
            RollRange: rollRange,
            IsAugmented: string.Equals(scope, "Local", StringComparison.OrdinalIgnoreCase));
    }

    private static string FormatNaturalModifierText(Modifier mod)
    {
        string target = NormalizeTargetLabel(mod.AppliesTo);
        bool ratioPct = IsRatioScaled(mod.Type, mod.Mode, mod.Value);
        string num = FormatNumber(ratioPct ? mod.Value * 100f : mod.Value);
        string signed = mod.Value >= 0f ? $"+{num}" : num;

        if (mod.Mode is ModifierMode.Increased or ModifierMode.Reduced or ModifierMode.More or ModifierMode.Less)
        {
            string absNum = FormatNumber(MathF.Abs(mod.Value) * 100f);
            string verb = mod.Mode.ToString();
            return mod.Type switch
            {
                ModifierType.DamageMultiplier => string.IsNullOrEmpty(target)
                    ? $"{absNum}% {verb} Damage"
                    : $"{absNum}% {verb} {target} Damage",
                ModifierType.AttackSpeed => $"{absNum}% {verb} Attack Speed",
                ModifierType.SpellSpeed => $"{absNum}% {verb} Cast Speed",
                ModifierType.Health => $"{absNum}% {verb} Maximum Health",
                ModifierType.Mana => $"{absNum}% {verb} Maximum Mana",
                ModifierType.EnergyShield => $"{absNum}% {verb} Energy Shield",
                ModifierType.Evasion => $"{absNum}% {verb} Evasion",
                ModifierType.CriticalChance => $"{absNum}% {verb} Critical Strike Chance",
                ModifierType.CriticalMultiplier => $"{absNum}% {verb} Critical Strike Multiplier",
                ModifierType.DamageOverTime => $"{absNum}% {verb} Damage over Time",
                ModifierType.DamageOverTimeMultiplier => $"{absNum}% {verb} Damage over Time Multiplier",
                ModifierType.ResourceCost => $"{absNum}% {verb} Resource Cost",
                ModifierType.CooldownReduction => $"{absNum}% {verb} Cooldown Recovery",
                _ => $"{absNum}% {verb} {HumanizePascal(mod.Type.ToString())}"
            };
        }

        if (ratioPct)
        {
            return mod.Type switch
            {
                ModifierType.CriticalMultiplier => $"{signed}% to Critical Strike Multiplier",
                ModifierType.DamageConversion => string.IsNullOrEmpty(target)
                    ? $"{num}% Damage Converted"
                    : $"{num}% Damage Converted to {target}",
                ModifierType.CooldownReduction => $"{num}% Cooldown Reduction",
                ModifierType.ResourceCost => $"{signed}% to Resource Cost",
                _ => $"{signed}% {HumanizePascal(mod.Type.ToString())}"
            };
        }

        return mod.Type switch
        {
            ModifierType.Health => $"{signed} to Maximum Health",
            ModifierType.Mana => $"{signed} to Maximum Mana",
            ModifierType.EnergyShield => $"{signed} to Energy Shield",
            ModifierType.Evasion => $"{signed} to Evasion",
            ModifierType.Accuracy => $"{signed} to Accuracy",
            ModifierType.Strength => $"{signed} to Strength",
            ModifierType.Dexterity => $"{signed} to Dexterity",
            ModifierType.Intelligence => $"{signed} to Intelligence",
            ModifierType.BlockChance => $"{signed}% Chance to Block",
            ModifierType.BlockEffectiveness => $"{signed}% Block Effectiveness",
            ModifierType.CriticalChance => $"{signed}% to Critical Strike Chance",
            ModifierType.PhysicalResistance => $"{signed}% to Physical Resistance",
            ModifierType.FireResistance => $"{signed}% to Fire Resistance",
            ModifierType.ColdResistance => $"{signed}% to Cold Resistance",
            ModifierType.LightningResistance => $"{signed}% to Lightning Resistance",
            ModifierType.AcidResistance => $"{signed}% to Acid Resistance",
            ModifierType.ChaosResistance => $"{signed}% to Chaos Resistance",
            ModifierType.AllElementalResistance => $"{signed}% to All Elemental Resistances",
            ModifierType.ResistancePenetration => string.IsNullOrEmpty(target)
                ? $"{signed}% Resistance Penetration"
                : $"{signed}% {target} Resistance Penetration",
            ModifierType.DamageAdded => string.IsNullOrEmpty(target)
                ? $"{signed} to Damage"
                : $"{signed} to {target} Damage",
            ModifierType.AttackSpeed => $"{signed}% Attack Speed",
            ModifierType.SpellSpeed => $"{signed}% Cast Speed",
            ModifierType.CooldownReduction => $"{num}% Cooldown Reduction",
            _ => $"{signed} {HumanizePascal(mod.Type.ToString())}"
        };
    }

    private static bool IsRatioScaled(ModifierType type, ModifierMode mode, float value)
    {
        if (mode is ModifierMode.Increased or ModifierMode.Reduced or ModifierMode.More or ModifierMode.Less)
            return true;
        return type is ModifierType.CriticalMultiplier or ModifierType.DamageConversion or ModifierType.CooldownReduction or ModifierType.ResourceCost
            && MathF.Abs(value) <= 2.5f;
    }

    private static bool IsPercentPointStat(ModifierType type) => type is
        ModifierType.BlockChance or
        ModifierType.BlockEffectiveness or
        ModifierType.CriticalChance or
        ModifierType.PhysicalResistance or
        ModifierType.FireResistance or
        ModifierType.ColdResistance or
        ModifierType.LightningResistance or
        ModifierType.AcidResistance or
        ModifierType.ChaosResistance or
        ModifierType.AllElementalResistance or
        ModifierType.ResistancePenetration;

    private static string NormalizeTargetLabel(string? appliesTo)
    {
        if (string.IsNullOrWhiteSpace(appliesTo)) return string.Empty;
        string trimmed = appliesTo.Trim();
        if (trimmed.Equals("All", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("Attack", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("Spell", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("Shield", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("Global", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("Local", StringComparison.OrdinalIgnoreCase))
            return string.Empty;
        return HumanizePascal(trimmed);
    }

    private static string HumanizePascal(string value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        var chars = new List<char>(value.Length + 4) { value[0] };
        for (int i = 1; i < value.Length; i++)
        {
            char c = value[i];
            if (char.IsUpper(c) && !char.IsUpper(value[i - 1]) && value[i - 1] != ' ')
                chars.Add(' ');
            chars.Add(c);
        }
        return new string(chars.ToArray());
    }

    private static string FormatNumber(float value)
    {
        float rounded = MathF.Round(value);
        if (MathF.Abs(value - rounded) < 0.05f)
            return rounded.ToString("0", CultureInfo.InvariantCulture);
        return value.ToString("0.#", CultureInfo.InvariantCulture);
    }
}

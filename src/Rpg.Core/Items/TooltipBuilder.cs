using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Modifiers;
using Rpg.Core.Stats;

namespace Rpg.Core.Items;

public sealed record TooltipLine(string Text, string ColorHex, string ModeLabel = "");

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
/// UI never invents stat strings or recalculates numbers.
/// </summary>
public static class TooltipBuilder
{
    public static ItemTooltipModel BuildItemTooltip(ItemInstance item, ItemInstance? currentlyEquippedInSlot = null, Combatant? character = null)
    {
        var local = item.GetResolvedLocalStats();
        var lines = new List<TooltipLine>();

        if (item.BaseItem.MaxDamage > 0)
        {
            lines.Add(new TooltipLine($"Damage: {local.MinDmg:F0}–{local.MaxDmg:F0}  |  APS: {local.Aps:F2}  |  Crit: {item.BaseItem.CritChance:F1}%", "#e2e8f0"));
        }
        if (local.Armour > 0 || local.Evasion > 0 || local.EnergyShield > 0)
        {
            lines.Add(new TooltipLine($"Defenses: Arm {local.Armour} / Eva {local.Evasion} / ES {local.EnergyShield}", "#cbd5e1"));
        }

        foreach (var imp in item.BaseItem.ImplicitModifiers)
        {
            lines.Add(FormatModifierLine(imp, "[Implicit]"));
        }

        foreach (var miMod in item.MonsterInfrequentModifiers)
        {
            lines.Add(FormatModifierLine(miMod, "[MI]"));
        }

        foreach (var afx in item.Prefixes.Concat(item.Suffixes))
        {
            lines.Add(FormatModifierLine(afx.Modifier, $"[T{afx.TierNumber} {afx.Scope}]"));
        }

        foreach (var uniMod in item.UniqueModifiers)
        {
            lines.Add(FormatModifierLine(uniMod, "[Unique]"));
        }

        if (!string.IsNullOrWhiteSpace(item.AttachedComponentId))
        {
            lines.Add(new TooltipLine($"[Component: {item.AttachedComponentName ?? item.AttachedComponentId}]", "#34d399"));
            lines.Add(new TooltipLine("[Gem Socket: Mutates Core Skills (SKL001/004/006)]", "#38bdf8"));
            foreach (var cmpMod in item.ComponentModifiers)
            {
                lines.Add(FormatModifierLine(cmpMod, "[Component]"));
            }
        }

        lines.Add(new TooltipLine(
            $"Requires Level {item.BaseItem.RequiredLevel}, STR {item.BaseItem.RequiredStrength}, DEX {item.BaseItem.RequiredDexterity}, INT {item.BaseItem.RequiredIntelligence}",
            "#94a3b8"));

        var diffLines = new List<TooltipLine>();
        if (currentlyEquippedInSlot != null && character != null)
        {
            var currentLocal = currentlyEquippedInSlot.GetResolvedLocalStats();
            float curMaxHp = character.MaxHealth;
            float newFlatHp = item.GetCharacterModifiers().Where(m => m.Type == Stats.ModifierType.Health && m.Mode == ModifierMode.Added).Sum(m => m.Value);
            float oldFlatHp = currentlyEquippedInSlot.GetCharacterModifiers().Where(m => m.Type == Stats.ModifierType.Health && m.Mode == ModifierMode.Added).Sum(m => m.Value);
            float hpDelta = newFlatHp - oldFlatHp;
            if (MathF.Abs(hpDelta) > 0.1f)
            {
                diffLines.Add(new TooltipLine($"Health: {(hpDelta >= 0 ? "+" : "")}{hpDelta:F0}", hpDelta >= 0 ? "#22c55e" : "#ef4444"));
            }

            if (item.BaseItem.MaxDamage > 0 && currentlyEquippedInSlot.BaseItem.MaxDamage > 0)
            {
                float dmgDelta = ((local.MinDmg + local.MaxDmg) * 0.5f * local.Aps) - ((currentLocal.MinDmg + currentLocal.MaxDmg) * 0.5f * currentLocal.Aps);
                diffLines.Add(new TooltipLine($"Weapon DPS: {(dmgDelta >= 0 ? "+" : "")}{dmgDelta:F1}", dmgDelta >= 0 ? "#22c55e" : "#ef4444"));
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
            FlavorText = (item.Rarity == ItemRarity.Unique || item.IsMonsterInfrequent) ? item.FlavorText : string.Empty
        };
    }

    private static TooltipLine FormatModifierLine(Modifier mod, string prefixTag)
    {
        if (string.IsNullOrWhiteSpace(mod.AppliesTo) && mod.Value == 0f)
        {
            return new TooltipLine("invalid modifier", "#6b7280", "Invalid"); // `17` §7 rule 4
        }

        string color = mod.Mode switch
        {
            ModifierMode.Added => "#ffffff",     // Added = white
            ModifierMode.Increased => "#f97316", // Increased = orange
            ModifierMode.More => "#06b6d4",      // More = cyan
            ModifierMode.Reduced => "#f59e0b",
            ModifierMode.Less => "#a855f7",
            _ => "#e2e8f0"
        };

        string valueStr = mod.Mode is ModifierMode.Increased or ModifierMode.Reduced or ModifierMode.More or ModifierMode.Less
            ? $"{mod.Value * 100f:F0}%"
            : $"{mod.Value:F1}";

        return new TooltipLine($"{prefixTag} [{mod.Mode}] {valueStr} {mod.Type} ({mod.AppliesTo})", color, mod.Mode.ToString());
    }
}

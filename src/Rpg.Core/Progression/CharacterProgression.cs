using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Stats;

namespace Rpg.Core.Progression;

/// <summary>
/// Manages character level, cumulative XP (`100 * L^1.8`), attribute allocation (+3/level),
/// passive point budget (`ceil(L/2)` = 40 at L80), and specialization points (`12` §1–§5, D-P01–P07).
/// </summary>
public sealed class CharacterProgression
{
    public int Level { get; private set; } = 1;
    public long ExperienceTotal { get; private set; }
    public int UnspentAttributePoints { get; private set; }
    public int AllocatedStrength { get; private set; } = 10;
    public int AllocatedDexterity { get; private set; } = 10;
    public int AllocatedIntelligence { get; private set; } = 10;
    public List<string> UnlockedSkillIds { get; } = [];
    public List<string> UnlockedSupportIds { get; } = [];
    public List<string> ActiveSpecializations { get; } = [];

    /// <summary>Bonus passive / devotion points earned from Devotion Shrines (`AR01..AR14`).</summary>
    public int BonusPassivePoints { get; private set; }

    public int TotalPassivePointsEarned => GetPassivePointsForLevel(Level) + BonusPassivePoints;
    public int SpecializationPointsEarned => Math.Max(0, Level - 10);

    public void GrantBonusPassivePoints(int count = 1)
    {
        if (count > 0)
            BonusPassivePoints = Math.Min(RuntimeConfig.MaxBonusPassivePoints, BonusPassivePoints + count);
    }

    /// <summary>Formula: round(100 * L^1.8) per `12` §1.2 [D-P07].</summary>
    public static long XpForNextLevel(int level)
        => level >= RuntimeConfig.MaxLevel ? 0 : (long)Math.Round(100.0 * Math.Pow(level, 1.8));

    public static long CumulativeXpForLevel(int targetLevel)
    {
        if (targetLevel <= 1) return 0;
        long total = 0;
        for (int l = 1; l < Math.Min(targetLevel, RuntimeConfig.MaxLevel); l++)
        {
            total += XpForNextLevel(l);
        }
        return total;
    }

    /// <summary>Canonical D-P02 / X43 formula: ceil(Level / 2.0) = 1 at L1, 40 at L80.</summary>
    public static int GetPassivePointsForLevel(int level)
        => Math.Clamp((int)Math.Ceiling(level / 2.0), 1, 40);

    public float GetNormalizedLevelProgress()
    {
        if (Level >= RuntimeConfig.MaxLevel) return 0f;
        long currentFloor = CumulativeXpForLevel(Level);
        long needed = XpForNextLevel(Level);
        if (needed <= 0) return 0f;
        return Math.Clamp((float)((double)(ExperienceTotal - currentFloor) / needed), 0f, 0.9999f);
    }

    public int GrantExperience(long amount, Combatant character, EventBus? events = null)
    {
        if (amount <= 0 || Level >= RuntimeConfig.MaxLevel) return 0;

        ExperienceTotal += amount;
        int levelsGained = 0;

        while (Level < RuntimeConfig.MaxLevel && ExperienceTotal >= CumulativeXpForLevel(Level + 1))
        {
            Level++;
            levelsGained++;
            UnspentAttributePoints += RuntimeConfig.AttributesPerLevel;

            // `12` §2: +4 Health & +2 Mana automatic per level-up, recomputed into Combatant
            character.Level = Level;
            character.Attributes = new AttributeSet(AllocatedStrength, AllocatedDexterity, AllocatedIntelligence);
            character.RecomputeStats(preserveRatios: false);
            character.RestoreFullResources();

            events?.Publish(new CombatEvent(CombatEventKind.LevelUp, character.Id, character.Id, Level), character, character);
        }

        return levelsGained;
    }

    public bool TryAllocateAttribute(string attributeName, int count, Combatant character)
    {
        if (count <= 0 || UnspentAttributePoints < count) return false;

        switch (attributeName.Trim().ToLowerInvariant())
        {
            case "str":
            case "strength":
                AllocatedStrength += count;
                break;
            case "dex":
            case "dexterity":
                AllocatedDexterity += count;
                break;
            case "int":
            case "intelligence":
                AllocatedIntelligence += count;
                break;
            default:
                return false;
        }

        UnspentAttributePoints -= count;
        character.Attributes = new AttributeSet(AllocatedStrength, AllocatedDexterity, AllocatedIntelligence);
        character.RecomputeStats(preserveRatios: true);
        return true;
    }

    public void RestoreState(int level, long experienceTotal, int unspentAttr, int str, int dex, int intl, Combatant character, int bonusPassivePoints = 0)
    {
        Level = Math.Clamp(level, 1, RuntimeConfig.MaxLevel);
        ExperienceTotal = Math.Max(0, experienceTotal);
        UnspentAttributePoints = Math.Max(0, unspentAttr);
        AllocatedStrength = str;
        AllocatedDexterity = dex;
        AllocatedIntelligence = intl;
        BonusPassivePoints = Math.Clamp(bonusPassivePoints, 0, RuntimeConfig.MaxBonusPassivePoints);
        character.Level = Level;
        character.Attributes = new AttributeSet(str, dex, intl);
        character.RecomputeStats();
    }
}

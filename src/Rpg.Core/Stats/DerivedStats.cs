using Rpg.Core.Common;
using Rpg.Core.Modifiers;

namespace Rpg.Core.Stats;

public sealed record AttributeSet(int Strength = 10, int Dexterity = 10, int Intelligence = 10);

/// <summary>
/// Snapshot of recomputed derived combat stats (`11` §7, `12` §3.2, `24` §6 rule 5).
/// Derived stats are always recomputed from base + attributes + active modifiers, never persisted directly.
/// </summary>
public sealed class DerivedStats
{
    public float MaxHealth { get; init; }
    public float MaxMana { get; init; }
    public float MaxEnergy { get; init; } = 100f;
    public float MaxEnergyShield { get; init; }
    public int Strength { get; init; }
    public int Dexterity { get; init; }
    public int Intelligence { get; init; }
    public int BaseStrength { get; init; }
    public int BaseDexterity { get; init; }
    public int BaseIntelligence { get; init; }
    public int Armour { get; init; }
    public float Accuracy { get; init; }
    public float Evasion { get; init; }
    public float CritChance { get; init; }
    public float CritMultiplier { get; init; }
    public float CritAvoidance { get; init; }
    public float BlockChance { get; init; }
    public float BlockEffectiveness { get; init; }
    public float AttackSpeedMultiplier { get; init; }
    public float SpellSpeedMultiplier { get; init; }
    public float CooldownReductionFraction { get; init; }
    public float ResourceCostMultiplier { get; init; }
    public IReadOnlyDictionary<DamageType, float> Resistances { get; init; } = new Dictionary<DamageType, float>();
    public IReadOnlyDictionary<DamageType, float> RawResistances { get; init; } = new Dictionary<DamageType, float>();
    public IReadOnlyDictionary<DamageType, float> Penetrations { get; init; } = new Dictionary<DamageType, float>();

    /// <summary>Untyped EHP per `11` §7.1 / `[D-T06]`.</summary>
    public float EffectiveHealthPool => MaxHealth + MaxEnergyShield;

    /// <summary>
    /// Armour physical hit damage reduction fraction in [0, MaxArmourPhysicalReduction].
    /// </summary>
    public static float CalculateArmourPhysicalReduction(float armour, int attackerLevel)
        => armour <= 0f
            ? 0f
            : Math.Clamp(
                armour / (armour + RuntimeConfig.ArmourBaseConstant + RuntimeConfig.ArmourPerLevelConstant * Math.Max(1, attackerLevel)),
                0f,
                RuntimeConfig.MaxArmourPhysicalReduction);

    /// <summary>
    /// Canonical attack hit chance percentage in [5, 100].
    /// </summary>
    public static float CalculateHitChance(float attackerAccuracy, float defenderEvasion)
    {
        float denom = MathF.Max(1f, attackerAccuracy + MathF.Max(0f, defenderEvasion));
        return Math.Clamp(attackerAccuracy / denom * 100f, 5f, 100f);
    }

    /// <summary>
    /// Canonical attack evade chance percentage in [0, 95].
    /// </summary>
    public static float CalculateEvadeChance(float defenderEvasion, float attackerAccuracy)
        => defenderEvasion <= 0f
            ? 0f
            : Math.Clamp(100f - CalculateHitChance(attackerAccuracy, defenderEvasion), 0f, 95f);

    /// <summary>Per-element EHP per `11` §7.1 / `T17`: (Health + ES) * (100 + EffRes) / 100, factoring Armour for Physical.</summary>
    public float GetEffectiveHealthAgainst(DamageType damageType, CombatantKind kind = CombatantKind.Player, int attackerLevel = 1)
    {
        float rawRes = Resistances.TryGetValue(damageType, out var r) ? r : 0f;
        float clamped = ClampResistance(rawRes, kind == CombatantKind.Player);
        float ehp = (MaxHealth + MaxEnergyShield) * (100f + clamped) / 100f;
        if (damageType == DamageType.Physical && Armour > 0)
        {
            float armourDr = CalculateArmourPhysicalReduction(Armour, attackerLevel);
            ehp /= MathF.Max(0.25f, 1f - armourDr);
        }
        return ehp;
    }

    public static float ClampResistance(float value, bool isPlayer)
        => Math.Clamp(value, isPlayer ? RuntimeConfig.PlayerResistanceMin : RuntimeConfig.EnemyResistanceMin,
                             isPlayer ? RuntimeConfig.PlayerResistanceMax : RuntimeConfig.EnemyResistanceMax);
}

public static class StatCalculator
{
    public static DerivedStats Compute(
        int level,
        CombatantKind kind,
        AttributeSet baseAttributes,
        IReadOnlyCollection<Modifier> modifiers,
        float baseHealth = RuntimeConfig.BaseHealth,
        float baseMana = RuntimeConfig.BaseMana,
        float baseCritChance = 5f,
        float baseCritAvoidance = 0f,
        IReadOnlyDictionary<DamageType, float>? baseResistances = null,
        int baseArmour = 0)
    {
        bool isPlayer = kind == CombatantKind.Player;
        int str = Math.Max(0, (int)MathF.Round(ModifierEngine.Aggregate(baseAttributes.Strength, modifiers, ModifierType.Strength, "Strength", "All")));
        int dex = Math.Max(0, (int)MathF.Round(ModifierEngine.Aggregate(baseAttributes.Dexterity, modifiers, ModifierType.Dexterity, "Dexterity", "All")));
        int intl = Math.Max(0, (int)MathF.Round(ModifierEngine.Aggregate(baseAttributes.Intelligence, modifiers, ModifierType.Intelligence, "Intelligence", "All")));

        // `12` §2 + §3.2 attribute & level scaling
        float levelHp = isPlayer ? Math.Max(0, level - 1) * RuntimeConfig.HealthPerLevel : 0f;
        float levelMana = isPlayer ? Math.Max(0, level - 1) * RuntimeConfig.ManaPerLevel : 0f;
        float strHp = isPlayer ? str * 2f : 0f;
        float intMana = isPlayer ? intl * 2f : 0f;
        float intEs = isPlayer ? intl / 2f : 0f;
        float dexAcc = isPlayer ? dex : 0f;
        float dexEva = isPlayer ? dex : 0f;
        float dexCritBonus = isPlayer ? MathF.Min(RuntimeConfig.DexCritChanceBonusCap, (dex / 10) * 0.2f) : 0f;

        float maxHp = MathF.Max(1f, ModifierEngine.Aggregate(baseHealth + levelHp + strHp, modifiers, ModifierType.Health, "Health", "All"));
        float maxMana = MathF.Max(0f, ModifierEngine.Aggregate(baseMana + levelMana + intMana, modifiers, ModifierType.Mana, "Mana", "All"));
        float maxEs = MathF.Max(0f, ModifierEngine.Aggregate(intEs, modifiers, ModifierType.EnergyShield, "EnergyShield", "All"));

        float baseAcc = isPlayer ? RuntimeConfig.BaseAccuracy + Math.Max(0, level - 1) * RuntimeConfig.AccuracyPerLevel + dexAcc : RuntimeConfig.BaseAccuracy;
        float accuracy = MathF.Max(1f, ModifierEngine.Aggregate(baseAcc, modifiers, ModifierType.Accuracy, "Accuracy", "All"));
        float evasion = MathF.Max(0f, ModifierEngine.Aggregate(dexEva, modifiers, ModifierType.Evasion, "Evasion", "All"));

        // `11` §4.2: CritChance = (Base + Additional) * (1 + ΣInc) * Π(1 + More), clamped [0, 100]%
        float critAdded = 0f;
        float critInc = 0f;
        float critMore = 1f;
        foreach (var mod in modifiers)
        {
            if (mod.Type != ModifierType.CriticalChance) continue;
            float vPercent = mod.Value <= 1f && mod.Mode == ModifierMode.Added ? mod.Value * 100f : mod.Value;
            switch (mod.Mode)
            {
                case ModifierMode.Added: critAdded += vPercent; break;
                case ModifierMode.Increased: critInc += mod.Value; break;
                case ModifierMode.Reduced: critInc -= mod.Value; break;
                case ModifierMode.More: critMore *= 1f + mod.Value; break;
                case ModifierMode.Less: critMore *= MathF.Max(0f, 1f - mod.Value); break;
            }
        }
        float critChance = Math.Clamp((baseCritChance + dexCritBonus + critAdded) * MathF.Max(0f, 1f + critInc) * critMore, 0f, 100f);

        float critMultBonus = ModifierEngine.SumValues(modifiers, ModifierType.CriticalMultiplier, "All");
        float critMult = MathF.Max(1f, RuntimeConfig.BaseCritMultiplier + critMultBonus);

        float blockChance = Math.Clamp(ModifierEngine.Aggregate(0f, modifiers, ModifierType.BlockChance, "Shield", "All"), 0f, RuntimeConfig.MaxBlockChance);
        float blockEff = Math.Clamp(ModifierEngine.Aggregate(0f, modifiers, ModifierType.BlockEffectiveness, "Shield", "All"), 0f, RuntimeConfig.MaxBlockEffectiveness);

        float atkSpeedMult = MathF.Max(0.1f, ModifierEngine.Aggregate(1f, modifiers, ModifierType.AttackSpeed, "Attack", "All"));
        float spellSpeedMult = MathF.Max(0.1f, ModifierEngine.Aggregate(1f, modifiers, ModifierType.SpellSpeed, "Spell", "All"));

        float cdrTotal = 0f;
        foreach (var mod in modifiers)
        {
            if (mod.Type != ModifierType.CooldownReduction) continue;
            if (!ModifierEngine.MatchesCategory(mod.AppliesTo, ["Cooldown", "All"])) continue;
            // Both positive Added/Increased CDR and Reduced cooldown represent cooldown reduction fraction.
            cdrTotal += mod.Mode == ModifierMode.More ? mod.Value : MathF.Abs(mod.Value) * (mod.Mode == ModifierMode.Less ? -1f : 1f);
        }
        float cdrFraction = Math.Clamp(cdrTotal, 0f, 0.75f);

        float costMult = MathF.Max(0.1f, ModifierEngine.Aggregate(1f, modifiers, ModifierType.ResourceCost, "Mana", "ResourceCost", "All"));

        var resDict = new Dictionary<DamageType, float>();
        var rawResDict = new Dictionary<DamageType, float>();
        var penDict = new Dictionary<DamageType, float>();
        foreach (DamageType dt in Enum.GetValues<DamageType>())
        {
            float baseRes = baseResistances != null && baseResistances.TryGetValue(dt, out var br) ? br : 0f;
            float rawRes = ModifierEngine.Aggregate(baseRes, modifiers, ModifierEngine.ToResistanceModifierType(dt), "Resistance", dt.ToString(), "All");
            rawResDict[dt] = rawRes;
            resDict[dt] = DerivedStats.ClampResistance(rawRes, isPlayer);

            float maxPen = dt == DamageType.Physical ? RuntimeConfig.PhysicalPenetrationMax : RuntimeConfig.ElementalPenetrationMax;
            float rawPen = ModifierEngine.Aggregate(0f, modifiers, ModifierType.ResistancePenetration, dt.ToString(), "All");
            penDict[dt] = Math.Clamp(rawPen, 0f, maxPen);
        }

        return new DerivedStats
        {
            MaxHealth = maxHp,
            MaxMana = maxMana,
            MaxEnergyShield = maxEs,
            Strength = str,
            Dexterity = dex,
            Intelligence = intl,
            BaseStrength = baseAttributes.Strength,
            BaseDexterity = baseAttributes.Dexterity,
            BaseIntelligence = baseAttributes.Intelligence,
            Armour = Math.Max(0, baseArmour),
            Accuracy = accuracy,
            Evasion = evasion,
            CritChance = critChance,
            CritMultiplier = critMult,
            CritAvoidance = Math.Clamp(baseCritAvoidance, 0f, 1f),
            BlockChance = blockChance,
            BlockEffectiveness = blockEff,
            AttackSpeedMultiplier = atkSpeedMult,
            SpellSpeedMultiplier = spellSpeedMult,
            CooldownReductionFraction = cdrFraction,
            ResourceCostMultiplier = costMult,
            Resistances = resDict,
            RawResistances = rawResDict,
            Penetrations = penDict
        };
    }
}

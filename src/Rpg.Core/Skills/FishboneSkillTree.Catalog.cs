using Rpg.Core.Modifiers;
using Rpg.Core.Stats;

namespace Rpg.Core.Skills;

public sealed partial class FishboneSkillTree
{
    public static IReadOnlyList<FishboneNodeData> CreateCanonicalCatalog()
    {
        var nodes = new List<FishboneNodeData>(30);

        // 1. SKL001 (Fireball) — 10-node Fishbone Tree
        AddFishboneCluster(nodes, "SKL001", baseGridY: 200,
            m1: ("Volatile Core", "+12% Fire & All Damage per rank.", 5,
                [M("DMG", ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.12f)], 0, 0, 0f, 0f),
            m2: ("Split Salvo", "+1 Projectile & 8% Reduced Mana Cost per rank.", 3,
                [M("COST", ModifierType.ResourceCost, ModifierMode.Reduced, "Mana", 0.08f)], 1, 0, 0f, 0f),
            m3: ("Rapid Incantation", "+10% Spell Speed & +6% Cooldown Reduction per rank.", 3,
                [M("SPD", ModifierType.SpellSpeed, ModifierMode.Increased, "Spell", 0.10f)], 0, 0, 0f, 0.06f),
            m4: ("Meteor Barrage", "Apex Trunk: +2 Projectiles, +1 Pierce, +1.2m Blast Radius, +35% More Damage.", 1,
                [M("APEX", ModifierType.DamageMultiplier, ModifierMode.More, "All", 0.35f)], 2, 1, 1.2f, 0f),
            u1: ("Piercing Lance", "+1 Pierce & +8% Critical Chance per rank.", 3,
                [M("CRIT", ModifierType.CriticalChance, ModifierMode.Added, "All", 8f)], 0, 1, 0f, 0f),
            u2: ("Shatter Geometry", "+15% Crit Multiplier & +0.4m AoE Radius per rank.", 3,
                [M("CMULT", ModifierType.CriticalMultiplier, ModifierMode.Added, "All", 0.15f)], 0, 0, 0.4f, 0f),
            u3: ("Rimefire Transmuter", "Transmuter: Converts Fireball to Cold, +1 Pierce, +25% Cold Damage (excl. Abyssal Brimstone).", 1,
                [M("COLD", ModifierType.DamageMultiplier, ModifierMode.Increased, "Cold", 0.25f)], 0, 1, 0f, 0f, DamageType.Cold),
            l1: ("Scorching Wake", "+18% DoT Damage & +0.5m AoE Radius per rank.", 3,
                [M("DOT", ModifierType.DamageOverTime, ModifierMode.Increased, "All", 0.18f)], 0, 0, 0.5f, 0f),
            l2: ("Cinder Penetration", "+6% Resistance Penetration per rank.", 3,
                [M("PEN", ModifierType.ResistancePenetration, ModifierMode.Added, "All", 6f)], 0, 0, 0f, 0f),
            l3: ("Abyssal Brimstone", "Transmuter: Converts Fireball to Chaos, +40% DoT Multiplier, +1 Projectile (excl. Rimefire).", 1,
                [M("DOTM", ModifierType.DamageOverTimeMultiplier, ModifierMode.Increased, "Chaos", 0.40f)], 1, 0, 0f, 0f, DamageType.Chaos));

        // 2. SKL004 (Poison Cloud) — 10-node Fishbone Tree
        AddFishboneCluster(nodes, "SKL004", baseGridY: 460,
            m1: ("Dense Miasma", "+14% Chaos & DoT Damage per rank.", 5,
                [M("DMG", ModifierType.DamageMultiplier, ModifierMode.Increased, "Chaos", 0.14f)], 0, 0, 0f, 0f),
            m2: ("Creeping Fog", "+0.7m Cloud Radius per rank.", 3,
                [M("AOE", ModifierType.DamageMultiplier, ModifierMode.Increased, "Area", 0.10f)], 0, 0, 0.7f, 0f),
            m3: ("Plague Haste", "+10% Cooldown Reduction & +8% Spell Speed per rank.", 3,
                [M("SPD", ModifierType.SpellSpeed, ModifierMode.Increased, "Spell", 0.08f)], 0, 0, 0f, 0.10f),
            m4: ("Pandemic Apex", "Apex Trunk: +1.5m Radius, +45% More DoT, +15% Resistance Penetration.", 1,
                [M("APEX", ModifierType.DamageOverTime, ModifierMode.More, "All", 0.45f), M("PEN", ModifierType.ResistancePenetration, ModifierMode.Added, "All", 15f)], 0, 0, 1.5f, 0f),
            u1: ("Caustic Fumes", "+8% Resistance Penetration per rank.", 3,
                [M("PEN", ModifierType.ResistancePenetration, ModifierMode.Added, "All", 8f)], 0, 0, 0f, 0f),
            u2: ("Blight Burst", "+15% Damage & +5% Critical Chance per rank.", 3,
                [M("DMG", ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.15f), M("CRIT", ModifierType.CriticalChance, ModifierMode.Added, "All", 5f)], 0, 0, 0f, 0f),
            u3: ("Vitriol Alchemy", "Transmuter: Converts Poison Cloud to Acid, +0.8m Radius, +30% Acid Damage (excl. Bitter Frost).", 1,
                [M("ACID", ModifierType.DamageMultiplier, ModifierMode.Increased, "Acid", 0.30f)], 0, 0, 0.8f, 0f, DamageType.Acid),
            l1: ("Numbing Haze", "+12% Reduced Mana Cost & +12% DoT per rank.", 3,
                [M("COST", ModifierType.ResourceCost, ModifierMode.Reduced, "Mana", 0.12f), M("DOT", ModifierType.DamageOverTime, ModifierMode.Increased, "All", 0.12f)], 0, 0, 0f, 0f),
            l2: ("Rime Spore", "+1 Spore Projectile & +15% Critical Multiplier per rank.", 3,
                [M("CMULT", ModifierType.CriticalMultiplier, ModifierMode.Added, "All", 0.15f)], 1, 0, 0f, 0f),
            l3: ("Bitter Frost Mist", "Transmuter: Converts Poison Cloud to Cold, +12% CDR, +35% Cold Damage (excl. Vitriol).", 1,
                [M("COLD", ModifierType.DamageMultiplier, ModifierMode.Increased, "Cold", 0.35f)], 0, 0, 0f, 0.12f, DamageType.Cold));

        // 3. SKL006 (Arcane Lash) — 10-node Fishbone Tree
        AddFishboneCluster(nodes, "SKL006", baseGridY: 720,
            m1: ("Charged Edge", "+12% Damage & +8% Attack Speed per rank.", 5,
                [M("DMG", ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.12f), M("AS", ModifierType.AttackSpeed, ModifierMode.Increased, "Attack", 0.08f)], 0, 0, 0f, 0f),
            m2: ("Arcing Reach", "+0.6m Sweep Reach & +1 Pierce per rank.", 3,
                [M("AOE", ModifierType.DamageMultiplier, ModifierMode.Increased, "Area", 0.08f)], 0, 1, 0.6f, 0f),
            m3: ("Tempest Surge", "+8% Critical Chance & +8% Cooldown Reduction per rank.", 3,
                [M("CRIT", ModifierType.CriticalChance, ModifierMode.Added, "All", 8f)], 0, 0, 0f, 0.08f),
            m4: ("Stormcleaver", "Apex Trunk: +2 Storm Wave Projectiles, +2 Pierce, +35% More Damage.", 1,
                [M("APEX", ModifierType.DamageMultiplier, ModifierMode.More, "All", 0.35f)], 2, 2, 0f, 0f),
            u1: ("Keen Edge", "+18% Critical Multiplier per rank.", 3,
                [M("CMULT", ModifierType.CriticalMultiplier, ModifierMode.Added, "All", 0.18f)], 0, 0, 0f, 0f),
            u2: ("Sundering Sweep", "+8% Resistance Penetration per rank.", 3,
                [M("PEN", ModifierType.ResistancePenetration, ModifierMode.Added, "All", 8f)], 0, 0, 0f, 0f),
            u3: ("Iron Tempest", "Transmuter: Converts Arcane Lash to Physical, +1 Pierce, +35% Physical Damage (excl. Solar Flame).", 1,
                [M("PHYS", ModifierType.DamageMultiplier, ModifierMode.Increased, "Physical", 0.35f)], 0, 1, 0f, 0f, DamageType.Physical),
            l1: ("Spark Discharge", "+1 Lightning Wave Projectile per rank.", 3,
                [M("WAVE", ModifierType.DamageAdded, ModifierMode.Added, "Lightning", 10f)], 1, 0, 0f, 0f),
            l2: ("Searing Arc", "+20% DoT Damage per rank.", 3,
                [M("DOT", ModifierType.DamageOverTime, ModifierMode.Increased, "All", 0.20f)], 0, 0, 0f, 0f),
            l3: ("Solar Flame Lash", "Transmuter: Converts Arcane Lash to Fire, +1.0m Reach, +35% Fire Damage (excl. Iron Tempest).", 1,
                [M("FIRE", ModifierType.DamageMultiplier, ModifierMode.Increased, "Fire", 0.35f)], 0, 0, 1.0f, 0f, DamageType.Fire));

        return nodes;
    }

    private static void AddFishboneCluster(
        List<FishboneNodeData> list,
        string skillId,
        int baseGridY,
        (string Name, string Desc, int MaxRank, Modifier[] Mods, int Proj, int Pierce, float Aoe, float Cdr) m1,
        (string Name, string Desc, int MaxRank, Modifier[] Mods, int Proj, int Pierce, float Aoe, float Cdr) m2,
        (string Name, string Desc, int MaxRank, Modifier[] Mods, int Proj, int Pierce, float Aoe, float Cdr) m3,
        (string Name, string Desc, int MaxRank, Modifier[] Mods, int Proj, int Pierce, float Aoe, float Cdr) m4,
        (string Name, string Desc, int MaxRank, Modifier[] Mods, int Proj, int Pierce, float Aoe, float Cdr) u1,
        (string Name, string Desc, int MaxRank, Modifier[] Mods, int Proj, int Pierce, float Aoe, float Cdr) u2,
        (string Name, string Desc, int MaxRank, Modifier[] Mods, int Proj, int Pierce, float Aoe, float Cdr, DamageType Conv) u3,
        (string Name, string Desc, int MaxRank, Modifier[] Mods, int Proj, int Pierce, float Aoe, float Cdr) l1,
        (string Name, string Desc, int MaxRank, Modifier[] Mods, int Proj, int Pierce, float Aoe, float Cdr) l2,
        (string Name, string Desc, int MaxRank, Modifier[] Mods, int Proj, int Pierce, float Aoe, float Cdr, DamageType Conv) l3)
    {
        string prefix = $"FB_{skillId}";
        string u3Id = $"{prefix}_U3";
        string l3Id = $"{prefix}_L3";

        list.Add(MakeNode($"{prefix}_M1", skillId, m1.Name, m1.Desc, FishboneLane.CenterTrunk, 1, 160, baseGridY, "", "", m1.MaxRank, m1.Proj, m1.Pierce, m1.Aoe, m1.Cdr, null, m1.Mods, false));
        list.Add(MakeNode($"{prefix}_M2", skillId, m2.Name, m2.Desc, FishboneLane.CenterTrunk, 2, 290, baseGridY, $"{prefix}_M1", "", m2.MaxRank, m2.Proj, m2.Pierce, m2.Aoe, m2.Cdr, null, m2.Mods, false));
        list.Add(MakeNode($"{prefix}_M3", skillId, m3.Name, m3.Desc, FishboneLane.CenterTrunk, 3, 420, baseGridY, $"{prefix}_M2", "", m3.MaxRank, m3.Proj, m3.Pierce, m3.Aoe, m3.Cdr, null, m3.Mods, false));
        list.Add(MakeNode($"{prefix}_M4", skillId, m4.Name, m4.Desc, FishboneLane.CenterTrunk, 4, 550, baseGridY, $"{prefix}_M3", "", m4.MaxRank, m4.Proj, m4.Pierce, m4.Aoe, m4.Cdr, null, m4.Mods, true));

        list.Add(MakeNode($"{prefix}_U1", skillId, u1.Name, u1.Desc, FishboneLane.UpperBranch, 2, 220, baseGridY - 76, $"{prefix}_M1", "", u1.MaxRank, u1.Proj, u1.Pierce, u1.Aoe, u1.Cdr, null, u1.Mods, false));
        list.Add(MakeNode($"{prefix}_U2", skillId, u2.Name, u2.Desc, FishboneLane.UpperBranch, 3, 350, baseGridY - 76, $"{prefix}_U1", "", u2.MaxRank, u2.Proj, u2.Pierce, u2.Aoe, u2.Cdr, null, u2.Mods, false));
        list.Add(MakeNode(u3Id, skillId, u3.Name, u3.Desc, FishboneLane.UpperBranch, 4, 480, baseGridY - 76, $"{prefix}_U2", l3Id, u3.MaxRank, u3.Proj, u3.Pierce, u3.Aoe, u3.Cdr, u3.Conv, u3.Mods, true));

        list.Add(MakeNode($"{prefix}_L1", skillId, l1.Name, l1.Desc, FishboneLane.LowerBranch, 2, 220, baseGridY + 76, $"{prefix}_M1", "", l1.MaxRank, l1.Proj, l1.Pierce, l1.Aoe, l1.Cdr, null, l1.Mods, false));
        list.Add(MakeNode($"{prefix}_L2", skillId, l2.Name, l2.Desc, FishboneLane.LowerBranch, 3, 350, baseGridY + 76, $"{prefix}_L1", "", l2.MaxRank, l2.Proj, l2.Pierce, l2.Aoe, l2.Cdr, null, l2.Mods, false));
        list.Add(MakeNode(l3Id, skillId, l3.Name, l3.Desc, FishboneLane.LowerBranch, 4, 480, baseGridY + 76, $"{prefix}_L2", u3Id, l3.MaxRank, l3.Proj, l3.Pierce, l3.Aoe, l3.Cdr, l3.Conv, l3.Mods, true));
    }

    private static FishboneNodeData MakeNode(
        string id,
        string skillId,
        string name,
        string desc,
        FishboneLane lane,
        int col,
        int x,
        int y,
        string parentId,
        string exclusiveId,
        int maxRank,
        int proj,
        int pierce,
        float aoe,
        float cdr,
        DamageType? converted,
        Modifier[] mods,
        bool isTransmuter)
    {
        _ = isTransmuter;
        return new FishboneNodeData
        {
            Id = id,
            CoreSkillId = skillId,
            Name = name,
            Description = desc,
            Lane = lane,
            ColumnIndex = col,
            UiGridX = x,
            UiGridY = y,
            ParentNodeId = parentId,
            ExclusiveWithNodeId = exclusiveId,
            MaxRank = maxRank,
            AddedProjectilesPerRank = proj,
            AddedPiercePerRank = pierce,
            AreaRadiusBonusPerRank = aoe,
            CooldownReductionPerRank = cdr,
            ConvertedDamageType = converted,
            ModifiersPerRank = mods
        };
    }

    private static Modifier M(string id, ModifierType type, ModifierMode mode, string appliesTo, float value)
        => new() { Id = id, Type = type, Mode = mode, AppliesTo = appliesTo, Value = value };
}

using Rpg.Core.Common;
using Rpg.Core.Modifiers;
using Rpg.Core.Progression;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.Status;

namespace Rpg.Content;

internal static class SliceCatalogSkillsAndPassives
{
    public static void PopulateStatusesAndTriggers(ContentRegistry reg)
    {
        AddStatus(reg, new StatusEffectDefinition
        {
            Id = "STE001", Name = "loc.ste.ste001.name", Category = StatusCategory.DamageOverTime,
            DamageType = DamageType.Fire, BaseDps = 0f, AilmentShare = 0.30f, DurationSeconds = 5.0f,
            Stacking = StatusStackingRule.HighestOnly, MaxStacks = 1
        }, "Ignite");

        AddStatus(reg, new StatusEffectDefinition
        {
            Id = "STE002", Name = "loc.ste.ste002.name", Category = StatusCategory.DamageOverTime,
            DamageType = DamageType.Chaos, BaseDps = 0f, AilmentShare = 0.25f, DurationSeconds = 5.0f,
            Stacking = StatusStackingRule.Independent, MaxStacks = 20
        }, "Poison");

        AddStatus(reg, new StatusEffectDefinition
        {
            Id = "STE003", Name = "loc.ste.ste003.name", Category = StatusCategory.DamageOverTime,
            DamageType = DamageType.Fire, BaseDps = 15.0f, AilmentShare = 0.20f, DurationSeconds = 6.0f,
            Stacking = StatusStackingRule.Independent, MaxStacks = 20
        }, "Burn");

        AddStatus(reg, new StatusEffectDefinition
        {
            Id = "STE004", Name = "loc.ste.ste004.name", Category = StatusCategory.DamageOverTime,
            DamageType = DamageType.Physical, BaseDps = 0f, AilmentShare = 0.40f, DurationSeconds = 8.0f,
            Stacking = StatusStackingRule.Independent, MaxStacks = 20
        }, "Bleed");

        AddStatus(reg, new StatusEffectDefinition
        {
            Id = "STE005", Name = "loc.ste.ste005.name", Category = StatusCategory.CrowdControl,
            DamageType = DamageType.Cold, BaseDps = 0f, AilmentShare = 0f, DurationSeconds = 3.0f,
            Stacking = StatusStackingRule.SingleRefresh, MaxStacks = 1
        }, "Freeze");

        AddStatus(reg, new StatusEffectDefinition
        {
            Id = "STE006", Name = "loc.ste.ste006.name", Category = StatusCategory.Debuff,
            DamageType = DamageType.Lightning, BaseDps = 0f, AilmentShare = 0f, DurationSeconds = 4.0f,
            Stacking = StatusStackingRule.SingleRefresh, MaxStacks = 1,
            Modifiers =
            [
                new Modifier { Id = "MOD_STE006_SHOCK", Type = ModifierType.AllElementalResistance, Mode = ModifierMode.Added, AppliesTo = "All", Value = -15f }
            ]
        }, "Shock");

        AddStatus(reg, new StatusEffectDefinition
        {
            Id = "STE007", Name = "loc.ste.ste007.name", Category = StatusCategory.CrowdControl,
            DamageType = DamageType.Physical, BaseDps = 0f, AilmentShare = 0f, DurationSeconds = 2.0f,
            Stacking = StatusStackingRule.SingleRefresh, MaxStacks = 1
        }, "Stun");

        AddStatus(reg, new StatusEffectDefinition
        {
            Id = "STE008", Name = "loc.ste.ste008.name", Category = StatusCategory.Debuff,
            DamageType = DamageType.Cold, BaseDps = 0f, AilmentShare = 0f, DurationSeconds = 5.0f,
            Stacking = StatusStackingRule.SingleRefresh, MaxStacks = 1,
            Modifiers =
            [
                new Modifier { Id = "MOD_STE008_AS", Type = ModifierType.AttackSpeed, Mode = ModifierMode.Reduced, AppliesTo = "Attack", Value = 0.20f },
                new Modifier { Id = "MOD_STE008_SS", Type = ModifierType.SpellSpeed, Mode = ModifierMode.Reduced, AppliesTo = "Spell", Value = 0.20f }
            ]
        }, "Slow");

        AddStatus(reg, new StatusEffectDefinition
        {
            Id = "STE009", Name = "loc.ste.ste009.name", Category = StatusCategory.Buff,
            DamageType = DamageType.Physical, BaseDps = 0f, AilmentShare = 0f, DurationSeconds = 8.0f,
            Stacking = StatusStackingRule.SingleRefresh, MaxStacks = 1,
            Modifiers =
            [
                new Modifier { Id = "MOD_STE009_DMG", Type = ModifierType.DamageMultiplier, Mode = ModifierMode.Increased, AppliesTo = "All", Value = 0.25f },
                new Modifier { Id = "MOD_STE009_SPD", Type = ModifierType.AttackSpeed, Mode = ModifierMode.Increased, AppliesTo = "Attack", Value = 0.15f }
            ]
        }, "Warlord's Might");

        AddStatus(reg, new StatusEffectDefinition
        {
            Id = "STE010", Name = "loc.ste.ste010.name", Category = StatusCategory.Buff,
            DamageType = DamageType.Physical, BaseDps = 0f, AilmentShare = 0f, DurationSeconds = 6.0f,
            Stacking = StatusStackingRule.SingleRefresh, MaxStacks = 1,
            Modifiers =
            [
                new Modifier { Id = "MOD_STE010_RES", Type = ModifierType.AllElementalResistance, Mode = ModifierMode.Added, AppliesTo = "All", Value = 15f },
                new Modifier { Id = "MOD_STE010_BLK", Type = ModifierType.BlockChance, Mode = ModifierMode.Added, AppliesTo = "Shield", Value = 15f }
            ]
        }, "Aegis Shield");

        // Canonical Triggers (`18` §3.1)
        reg.Triggers["TRG001"] = new TriggerData
        {
            Id = "TRG001", Event = TriggerEventType.OnCritical, Chance = 0.25f, Priority = 10, MinIntervalSeconds = 0.5f,
            Effects = [new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.EventTarget, StatusId = "STE001", DurationSeconds = 3.0f }]
        };
        reg.Triggers["TRG002"] = new TriggerData
        {
            Id = "TRG002", Event = TriggerEventType.OnHit, Chance = 0.20f, Priority = 20, MinIntervalSeconds = 0.2f,
            Effects = [new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.EventTarget, StatusId = "STE002", DurationSeconds = 5.0f }]
        };
        reg.Triggers["TRG003"] = new TriggerData
        {
            Id = "TRG003", Event = TriggerEventType.OnKill, Chance = 1.0f, Priority = 30, MinIntervalSeconds = 0.1f,
            Effects = [new SkillEffectDef { Kind = EffectKind.GrantResource, Target = EffectTarget.Self, Amount = 10f }]
        };
        reg.Triggers["TRG004"] = new TriggerData
        {
            Id = "TRG004", Event = TriggerEventType.OnDamageTaken, Chance = 0.35f, Priority = 40, MinIntervalSeconds = 1.0f,
            Effects = [new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.Self, StatusId = "STE010", DurationSeconds = 4.0f }]
        };
    }

    public static void PopulateSkillsAndSupports(ContentRegistry reg)
    {
        AddSkill(reg, new SkillData
        {
            Id = "SKL001", Name = "loc.skill.skl001.name", Description = "loc.skill.skl001.desc",
            Tags = ["Fire", "Spell", "Single Target", "Projectile"], RequiredLevel = 1,
            BaseDamage = 50f, WeaponDamageMultiplier = 0f, DamageType = DamageType.Fire,
            ResourceCost = 10f, ResourceType = ResourceType.Mana, Cooldown = 2.0f, CastTime = 0.5f,
            Targeting = SkillTargeting.Projectile, ProjectileSpeed = 18.0f, ProjectileCount = 1,
            Effects = [new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.EventTarget, StatusId = "STE001", DurationSeconds = 5.0f }],
            SupportedModifiers = ["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]
        }, "Fireball", "Launches a condensed ember orb that explodes on impact and ignites enemies.");

        AddSkill(reg, new SkillData
        {
            Id = "SKL002", Name = "loc.skill.skl002.name", Description = "loc.skill.skl002.desc",
            Tags = ["Cold", "Spell", "Area"], RequiredLevel = 1,
            BaseDamage = 40f, WeaponDamageMultiplier = 0f, DamageType = DamageType.Cold,
            ResourceCost = 15f, ResourceType = ResourceType.Mana, Cooldown = 3.0f, CastTime = 0.4f,
            Targeting = SkillTargeting.Area, AreaOfEffect = 4.5f,
            Effects = [new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.Area, StatusId = "STE005", DurationSeconds = 3.0f }],
            SupportedModifiers = ["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]
        }, "Ice Nova", "Unleashes an expanding ring of frost that damages and freezes nearby foes.");

        AddSkill(reg, new SkillData
        {
            Id = "SKL003", Name = "loc.skill.skl003.name", Description = "loc.skill.skl003.desc",
            Tags = ["Lightning", "Spell", "Single Target", "Projectile"], RequiredLevel = 1,
            BaseDamage = 40f, WeaponDamageMultiplier = 0f, DamageType = DamageType.Lightning,
            ResourceCost = 12f, ResourceType = ResourceType.Mana, Cooldown = 1.5f, CastTime = 0.3f,
            Targeting = SkillTargeting.Projectile, ProjectileSpeed = 22.0f, MultihitCount = 3, MultihitInterval = 0.3f,
            Effects = [new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.EventTarget, StatusId = "STE006", DurationSeconds = 4.0f }],
            SupportedModifiers = ["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]
        }, "Lightning Bolt", "Fires three surging arcs of stormglass lightning in rapid succession.");

        AddSkill(reg, new SkillData
        {
            Id = "SKL004", Name = "loc.skill.skl004.name", Description = "loc.skill.skl004.desc",
            Tags = ["Chaos", "Spell", "Area", "DoT"], RequiredLevel = 1,
            BaseDamage = 15f, WeaponDamageMultiplier = 0f, DamageType = DamageType.Chaos,
            ResourceCost = 18f, ResourceType = ResourceType.Mana, Cooldown = 4.0f, CastTime = 0.5f,
            Targeting = SkillTargeting.AoECircle, AreaOfEffect = 4.0f,
            Effects = [new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.Area, StatusId = "STE002", DurationSeconds = 5.0f }],
            SupportedModifiers = ["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]
        }, "Poison Cloud", "Blankets the target zone in corrupt miasma that stacks virulent poison.");

        AddSkill(reg, new SkillData
        {
            Id = "SKL005", Name = "loc.skill.skl005.name", Description = "loc.skill.skl005.desc",
            Tags = ["Fire", "Spell", "Area", "DoT"], RequiredLevel = 4,
            BaseDamage = 20f, WeaponDamageMultiplier = 0f, DamageType = DamageType.Fire,
            ResourceCost = 22f, ResourceType = ResourceType.Mana, Cooldown = 5.0f, CastTime = 0.6f,
            Targeting = SkillTargeting.AoECircle, AreaOfEffect = 3.0f,
            Effects =
            [
                new SkillEffectDef { Kind = EffectKind.Damage, Target = EffectTarget.Area, DamageType = DamageType.Fire, Amount = 20f },
                new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.Area, StatusId = "STE001", DurationSeconds = 5.0f },
                new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.Area, StatusId = "STE003", DurationSeconds = 6.0f }
            ],
            SupportedModifiers = ["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]
        }, "Emberfall", "Calls down burning shards that ignite targets and leave scorched earth.");

        AddSkill(reg, new SkillData
        {
            Id = "SKL006", Name = "loc.skill.skl006.name", Description = "loc.skill.skl006.desc",
            Tags = ["Lightning", "Attack", "Spell", "Single Target"], RequiredLevel = 1,
            BaseDamage = 30f, WeaponDamageMultiplier = 1.25f, DamageType = DamageType.Lightning,
            ResourceCost = 8f, ResourceType = ResourceType.Mana, Cooldown = 1.0f, CastTime = 0.2f,
            Targeting = SkillTargeting.SingleTarget, AreaOfEffect = 2.5f,
            Effects = [new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.EventTarget, StatusId = "STE006", DurationSeconds = 4.0f }],
            SupportedModifiers = ["Damage", "ResourceCost", "Cooldown", "AttackSpeed", "SpellSpeed"]
        }, "Arcane Lash", "Sweeps your equipped weapon through charged air, scaling from weapon damage and shocking foes.");

        AddSkill(reg, new SkillData
        {
            Id = "SKL007", Name = "loc.skill.skl007.name", Description = "loc.skill.skl007.desc",
            Tags = ["Cold", "Spell", "Single Target"], RequiredLevel = 6,
            BaseDamage = 65f, WeaponDamageMultiplier = 0f, DamageType = DamageType.Cold,
            ResourceCost = 16f, ResourceType = ResourceType.Mana, Cooldown = 4.0f, CastTime = 0.4f,
            Targeting = SkillTargeting.SingleTarget, AreaOfEffect = 1.0f,
            Effects =
            [
                new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.EventTarget, StatusId = "STE005", DurationSeconds = 3.0f },
                new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.EventTarget, StatusId = "STE007", DurationSeconds = 2.0f }
            ],
            SupportedModifiers = ["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]
        }, "Cold Snap", "Instantaneously crystallizes the moisture around a foe, freezing and stunning them.");

        AddSkill(reg, new SkillData
        {
            Id = "SKL008", Name = "loc.skill.skl008.name", Description = "loc.skill.skl008.desc",
            Tags = ["Acid", "Attack", "Area", "DoT"], RequiredLevel = 2,
            BaseDamage = 25f, WeaponDamageMultiplier = 1.10f, DamageType = DamageType.Acid,
            ResourceCost = 14f, ResourceType = ResourceType.Mana, Cooldown = 2.5f, CastTime = 0.3f,
            Targeting = SkillTargeting.Cone, AreaOfEffect = 6.0f, ConeAngleDegrees = 60.0f,
            Effects =
            [
                new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.Area, StatusId = "STE002", DurationSeconds = 5.0f },
                new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.Area, StatusId = "STE004", DurationSeconds = 8.0f }
            ],
            SupportedModifiers = ["Damage", "ResourceCost", "Cooldown", "AttackSpeed"]
        }, "Acid Spray", "Strikes in a caustic arc scaled by weapon power, inflicting stacking Poison and Bleed.");

        AddSkill(reg, new SkillData
        {
            Id = "SKL009", Name = "loc.skill.skl009.name", Description = "loc.skill.skl009.desc",
            Tags = ["Chaos", "Spell", "Area"], RequiredLevel = 8,
            BaseDamage = 75f, WeaponDamageMultiplier = 0f, DamageType = DamageType.Chaos,
            ResourceCost = 24f, ResourceType = ResourceType.Mana, Cooldown = 5.0f, CastTime = 0.6f,
            Targeting = SkillTargeting.Line, AreaOfEffect = 8.0f, LineWidth = 2.0f,
            Effects = [new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.Area, StatusId = "STE008", DurationSeconds = 5.0f }],
            SupportedModifiers = ["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]
        }, "Chaos Wave", "Projects a rift beam along a corridor that slows and ravages enemies with Chaos damage.");

        AddSkill(reg, new SkillData
        {
            Id = "SKL010", Name = "loc.skill.skl010.name", Description = "loc.skill.skl010.desc",
            Tags = ["Chaos", "Spell", "Area", "Summon"], RequiredLevel = 10,
            BaseDamage = 0f, WeaponDamageMultiplier = 0f, DamageType = DamageType.Chaos,
            ResourceCost = 30f, ResourceType = ResourceType.Mana, Cooldown = 10.0f, CastTime = 0.8f,
            Targeting = SkillTargeting.AoECircle, AreaOfEffect = 4.0f, SummonId = "MON005", SummonDuration = 30.0f,
            Effects = [new SkillEffectDef { Kind = EffectKind.Summon, Target = EffectTarget.Area, MonsterId = "MON005", Count = 1, DurationSeconds = 30.0f }],
            SupportedModifiers = ["Damage", "ResourceCost", "Cooldown", "SpellSpeed"]
        }, "Energy Vortex", "Binds an echoing Veil fracture that conjures an allied Storm Siren sentinel.");

        // 12 Supports (`SUP001–SUP012`)
        AddSupport(reg, new SupportData
        {
            Id = "SUP001", Name = "loc.support.sup001.name", Description = "loc.support.sup001.desc",
            RequiredTags = ["All"], ExcludedTags = [],
            Modifiers = [new Modifier { Id = "MOD_SUP001_01", Type = ModifierType.DamageMultiplier, Mode = ModifierMode.Increased, AppliesTo = "All", Value = 0.20f }]
        }, "Increased Damage", "+20% increased Damage on any linked skill.");

        AddSupport(reg, new SupportData
        {
            Id = "SUP002", Name = "loc.support.sup002.name", Description = "loc.support.sup002.desc",
            RequiredTags = ["Fire"], ExcludedTags = [],
            Modifiers = [new Modifier { Id = "MOD_SUP002_01", Type = ModifierType.DamageMultiplier, Mode = ModifierMode.Increased, AppliesTo = "Fire", Value = 0.50f }]
        }, "Increased Fire Damage", "+50% increased Fire Damage for Fire skills.");

        AddSupport(reg, new SupportData
        {
            Id = "SUP003", Name = "loc.support.sup003.name", Description = "loc.support.sup003.desc",
            RequiredTags = ["Cold"], ExcludedTags = [],
            Modifiers = [new Modifier { Id = "MOD_SUP003_01", Type = ModifierType.DamageMultiplier, Mode = ModifierMode.Increased, AppliesTo = "Cold", Value = 0.50f }]
        }, "Increased Cold Damage", "+50% increased Cold Damage for Cold skills.");

        AddSupport(reg, new SupportData
        {
            Id = "SUP004", Name = "loc.support.sup004.name", Description = "loc.support.sup004.desc",
            RequiredTags = ["Lightning"], ExcludedTags = [],
            Modifiers = [new Modifier { Id = "MOD_SUP004_01", Type = ModifierType.DamageMultiplier, Mode = ModifierMode.Increased, AppliesTo = "Lightning", Value = 0.50f }]
        }, "Increased Lightning Damage", "+50% increased Lightning Damage for Lightning skills.");

        AddSupport(reg, new SupportData
        {
            Id = "SUP005", Name = "loc.support.sup005.name", Description = "loc.support.sup005.desc",
            RequiredTags = ["Acid"], ExcludedTags = [],
            Modifiers = [new Modifier { Id = "MOD_SUP005_01", Type = ModifierType.DamageMultiplier, Mode = ModifierMode.Increased, AppliesTo = "Acid", Value = 0.50f }]
        }, "Increased Acid Damage", "+50% increased Acid Damage for Acid skills.");

        AddSupport(reg, new SupportData
        {
            Id = "SUP006", Name = "loc.support.sup006.name", Description = "loc.support.sup006.desc",
            RequiredTags = ["Chaos"], ExcludedTags = [],
            Modifiers = [new Modifier { Id = "MOD_SUP006_01", Type = ModifierType.DamageMultiplier, Mode = ModifierMode.Increased, AppliesTo = "Chaos", Value = 0.50f }]
        }, "Increased Chaos Damage", "+50% increased Chaos Damage for Chaos skills.");

        AddSupport(reg, new SupportData
        {
            Id = "SUP007", Name = "loc.support.sup007.name", Description = "loc.support.sup007.desc",
            RequiredTags = ["All"], ExcludedTags = ["Summon"],
            Modifiers = [new Modifier { Id = "MOD_SUP007_01", Type = ModifierType.CriticalMultiplier, Mode = ModifierMode.Added, AppliesTo = "All", Value = 0.25f }]
        }, "Critical Multiplier", "+25% Critical Strike Multiplier for non-summon skills.");

        AddSupport(reg, new SupportData
        {
            Id = "SUP008", Name = "loc.support.sup008.name", Description = "loc.support.sup008.desc",
            RequiredTags = ["All"], ExcludedTags = ["Summon"],
            Modifiers = [new Modifier { Id = "MOD_SUP008_01", Type = ModifierType.CriticalChance, Mode = ModifierMode.Increased, AppliesTo = "All", Value = 0.05f }]
        }, "Critical Chance", "+5% Critical Strike Chance for non-summon skills.");

        AddSupport(reg, new SupportData
        {
            Id = "SUP009", Name = "loc.support.sup009.name", Description = "loc.support.sup009.desc",
            RequiredTags = ["All"], ExcludedTags = [],
            Modifiers = [new Modifier { Id = "MOD_SUP009_01", Type = ModifierType.CooldownReduction, Mode = ModifierMode.Reduced, AppliesTo = "All", Value = 0.10f }]
        }, "Cooldown Reduction", "10% Cooldown Reduction on linked skills.");

        AddSupport(reg, new SupportData
        {
            Id = "SUP010", Name = "loc.support.sup010.name", Description = "loc.support.sup010.desc",
            RequiredTags = ["All"], ExcludedTags = [],
            Modifiers = [new Modifier { Id = "MOD_SUP010_01", Type = ModifierType.ResourceCost, Mode = ModifierMode.Reduced, AppliesTo = "Mana", Value = 0.10f }]
        }, "Reduced Resource Cost", "10% Reduced Mana Cost on linked skills.");

        AddSupport(reg, new SupportData
        {
            Id = "SUP011", Name = "loc.support.sup011.name", Description = "loc.support.sup011.desc",
            RequiredTags = ["Area"], ExcludedTags = [],
            Modifiers = [new Modifier { Id = "MOD_SUP011_01", Type = ModifierType.DamageMultiplier, Mode = ModifierMode.Increased, AppliesTo = "Area", Value = 0.30f }]
        }, "Increased Area of Effect", "+30% Area Radius & Area Damage on linked Area skills.");

        AddSupport(reg, new SupportData
        {
            Id = "SUP012", Name = "loc.support.sup012.name", Description = "loc.support.sup012.desc",
            RequiredTags = ["All"], ExcludedTags = [], ExecutionBehavior = "OnHit",
            Modifiers = [new Modifier { Id = "MOD_SUP012_01", Type = ModifierType.ResistancePenetration, Mode = ModifierMode.Added, AppliesTo = "All", Value = 10.0f }]
        }, "Reduced Enemy Resistance", "Hits penetrate 10% of enemy resistance across all damage types.");
    }

    public static void PopulatePassiveTree(ContentRegistry reg)
    {
        // Branch 1: Attributes (PNS001-PNS010) — Gateway PNS001, Alt pairs (004/005, 008/009), Keystone PNS010
        AddNode(reg, "PNS001", "Gate of Vigor", "+10 Strength", "Attributes", PassivePrerequisiteKind.None, "", [],
            [Mod("PNS001", ModifierType.Strength, ModifierMode.Added, "Strength", 10f)], false, 160, 120);
        AddNode(reg, "PNS002", "Nimble Footwork", "+10 Dexterity", "Attributes", PassivePrerequisiteKind.Linked, "PNS001", [],
            [Mod("PNS002", ModifierType.Dexterity, ModifierMode.Added, "Dexterity", 10f)], false, 240, 120);
        AddNode(reg, "PNS003", "Keen Mind", "+10 Intelligence", "Attributes", PassivePrerequisiteKind.Linked, "PNS002", [],
            [Mod("PNS003", ModifierType.Intelligence, ModifierMode.Added, "Intelligence", 10f)], false, 320, 120);
        AddNode(reg, "PNS004", "Path of Iron", "+15 Strength, +40 Health", "Attributes", PassivePrerequisiteKind.Alternative, "PNS003", ["PNS005"],
            [Mod("PNS004A", ModifierType.Strength, ModifierMode.Added, "Strength", 15f), Mod("PNS004B", ModifierType.Health, ModifierMode.Added, "Health", 40f)], false, 400, 80);
        AddNode(reg, "PNS005", "Path of Grace", "+15 Dexterity, +50 Evasion", "Attributes", PassivePrerequisiteKind.Alternative, "PNS003", ["PNS004"],
            [Mod("PNS005A", ModifierType.Dexterity, ModifierMode.Added, "Dexterity", 15f), Mod("PNS005B", ModifierType.Evasion, ModifierMode.Added, "Evasion", 50f)], false, 400, 160);
        AddNode(reg, "PNS006", "Mind Well", "+12 Intelligence, +25 Mana", "Attributes", PassivePrerequisiteKind.Linked, "PNS003", [],
            [Mod("PNS006A", ModifierType.Intelligence, ModifierMode.Added, "Intelligence", 12f), Mod("PNS006B", ModifierType.Mana, ModifierMode.Added, "Mana", 25f)], false, 480, 120);
        AddNode(reg, "PNS007", "Balanced Soul", "+8 STR / DEX / INT", "Attributes", PassivePrerequisiteKind.Linked, "PNS006", [],
            [Mod("PNS007A", ModifierType.Strength, ModifierMode.Added, "Strength", 8f), Mod("PNS007B", ModifierType.Dexterity, ModifierMode.Added, "Dexterity", 8f), Mod("PNS007C", ModifierType.Intelligence, ModifierMode.Added, "Intelligence", 8f)], false, 560, 120);
        AddNode(reg, "PNS008", "Scholar's Reservoir", "+20% Increased Mana", "Attributes", PassivePrerequisiteKind.Alternative, "PNS007", ["PNS009"],
            [Mod("PNS008", ModifierType.Mana, ModifierMode.Increased, "Mana", 0.20f)], false, 640, 80);
        AddNode(reg, "PNS009", "Titan's Frame", "+18% Increased Health", "Attributes", PassivePrerequisiteKind.Alternative, "PNS007", ["PNS008"],
            [Mod("PNS009", ModifierType.Health, ModifierMode.Increased, "Health", 0.18f)], false, 640, 160);
        AddNode(reg, "PNS010", "Omni-Stat Ascension", "+15% All Attributes & +20 Accuracy", "Attributes", PassivePrerequisiteKind.Linked, "PNS007", [],
            [Mod("PNS010A", ModifierType.Strength, ModifierMode.Increased, "Strength", 0.15f), Mod("PNS010B", ModifierType.Dexterity, ModifierMode.Increased, "Dexterity", 0.15f), Mod("PNS010C", ModifierType.Intelligence, ModifierMode.Increased, "Intelligence", 0.15f), Mod("PNS010D", ModifierType.Accuracy, ModifierMode.Added, "Accuracy", 20f)], true, 740, 120);

        // Branch 2: Combat & Crit (PNS011-PNS020) — Gateway PNS011, Alt pairs (014/015, 018/019), Keystone PNS020
        AddNode(reg, "PNS011", "Gate of Force", "+12% Damage", "Combat", PassivePrerequisiteKind.None, "", [],
            [Mod("PNS011", ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.12f)], false, 160, 260);
        AddNode(reg, "PNS012", "Precision Aim", "+30 Accuracy, +2% Crit Chance", "Combat", PassivePrerequisiteKind.Linked, "PNS011", [],
            [Mod("PNS012A", ModifierType.Accuracy, ModifierMode.Added, "Accuracy", 30f), Mod("PNS012B", ModifierType.CriticalChance, ModifierMode.Added, "All", 2f)], false, 240, 260);
        AddNode(reg, "PNS013", "Keen Edges", "+15% Damage, +4% Attack & Spell Speed", "Combat", PassivePrerequisiteKind.Linked, "PNS012", [],
            [Mod("PNS013A", ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.15f), Mod("PNS013B", ModifierType.AttackSpeed, ModifierMode.Increased, "Attack", 0.04f), Mod("PNS013C", ModifierType.SpellSpeed, ModifierMode.Increased, "Spell", 0.04f)], false, 320, 260);
        AddNode(reg, "PNS014", "Pyre & Storm", "+25% Elemental Damage", "Combat", PassivePrerequisiteKind.Alternative, "PNS013", ["PNS015"],
            [Mod("PNS014A", ModifierType.DamageMultiplier, ModifierMode.Increased, "Fire", 0.25f), Mod("PNS014B", ModifierType.DamageMultiplier, ModifierMode.Increased, "Cold", 0.25f), Mod("PNS014C", ModifierType.DamageMultiplier, ModifierMode.Increased, "Lightning", 0.25f)], false, 400, 220);
        AddNode(reg, "PNS015", "Shadow Brutality", "+25% Physical & Acid Damage", "Combat", PassivePrerequisiteKind.Alternative, "PNS013", ["PNS014"],
            [Mod("PNS015A", ModifierType.DamageMultiplier, ModifierMode.Increased, "Physical", 0.25f), Mod("PNS015B", ModifierType.DamageMultiplier, ModifierMode.Increased, "Acid", 0.25f)], false, 400, 300);
        AddNode(reg, "PNS016", "Ruthless Strikes", "+25% Critical Multiplier", "Combat", PassivePrerequisiteKind.Linked, "PNS013", [],
            [Mod("PNS016", ModifierType.CriticalMultiplier, ModifierMode.Added, "All", 0.25f)], false, 480, 260);
        AddNode(reg, "PNS017", "Arcane Tempo", "+8% Attack Speed & +8% Spell Speed", "Combat", PassivePrerequisiteKind.Linked, "PNS016", [],
            [Mod("PNS017A", ModifierType.AttackSpeed, ModifierMode.Increased, "Attack", 0.08f), Mod("PNS017B", ModifierType.SpellSpeed, ModifierMode.Increased, "Spell", 0.08f)], false, 560, 260);
        AddNode(reg, "PNS018", "Piercing Focus", "+10% Resistance Penetration", "Combat", PassivePrerequisiteKind.Alternative, "PNS017", ["PNS019"],
            [Mod("PNS018", ModifierType.ResistancePenetration, ModifierMode.Added, "All", 10f)], false, 640, 220);
        AddNode(reg, "PNS019", "Executioner's Eye", "+8% Critical Chance", "Combat", PassivePrerequisiteKind.Alternative, "PNS017", ["PNS018"],
            [Mod("PNS019", ModifierType.CriticalChance, ModifierMode.Added, "All", 8f)], false, 640, 300);
        AddNode(reg, "PNS020", "Glass Shard Savant", "+20% More Hit Damage", "Combat", PassivePrerequisiteKind.Linked, "PNS017", [],
            [Mod("PNS020", ModifierType.DamageMultiplier, ModifierMode.More, "All", 0.20f)], true, 740, 260);

        // Branch 3: DoT & Ailments (PNS021-PNS030) — Gateway PNS021, Alt pair (025/026), Keystone PNS030
        AddNode(reg, "PNS021", "Gate of Decay", "+15% Damage over Time", "DoT", PassivePrerequisiteKind.None, "", [],
            [Mod("PNS021", ModifierType.DamageOverTime, ModifierMode.Increased, "All", 0.15f)], false, 160, 400);
        AddNode(reg, "PNS022", "Venomous Coating", "+18% Poison & Acid Damage", "DoT", PassivePrerequisiteKind.Linked, "PNS021", [],
            [Mod("PNS022A", ModifierType.DamageOverTime, ModifierMode.Increased, "Chaos", 0.18f), Mod("PNS022B", ModifierType.DamageMultiplier, ModifierMode.Increased, "Acid", 0.18f)], false, 240, 400);
        AddNode(reg, "PNS023", "Kindled Embers", "+20% Fire DoT & Ignite Damage", "DoT", PassivePrerequisiteKind.Linked, "PNS022", [],
            [Mod("PNS023", ModifierType.DamageOverTime, ModifierMode.Increased, "Fire", 0.20f)], false, 320, 400);
        AddNode(reg, "PNS024", "Serrated Steel", "+20% Physical & Bleed DoT", "DoT", PassivePrerequisiteKind.Linked, "PNS023", [],
            [Mod("PNS024", ModifierType.DamageOverTime, ModifierMode.Increased, "Physical", 0.20f)], false, 400, 400);
        AddNode(reg, "PNS025", "Lingering Rot", "+20% Increased Chaos Damage over Time", "DoT", PassivePrerequisiteKind.Alternative, "PNS024", ["PNS026"],
            [Mod("PNS025", ModifierType.DamageOverTimeMultiplier, ModifierMode.Added, "Chaos", 0.20f)], false, 480, 360);
        AddNode(reg, "PNS026", "Flash Ignition", "+20% Fire Damage over Time Multiplier", "DoT", PassivePrerequisiteKind.Alternative, "PNS024", ["PNS025"],
            [Mod("PNS026", ModifierType.DamageOverTimeMultiplier, ModifierMode.Added, "Fire", 0.20f)], false, 480, 440);
        AddNode(reg, "PNS027", "Corrosive Blood", "+15% Physical DoT Multiplier", "DoT", PassivePrerequisiteKind.Linked, "PNS024", [],
            [Mod("PNS027", ModifierType.DamageOverTimeMultiplier, ModifierMode.Added, "Physical", 0.15f)], false, 560, 400);
        AddNode(reg, "PNS028", "Wretched Plague", "+20% DoT Damage & +5% Resistance Penetration", "DoT", PassivePrerequisiteKind.Linked, "PNS027", [],
            [Mod("PNS028A", ModifierType.DamageOverTime, ModifierMode.Increased, "All", 0.20f), Mod("PNS028B", ModifierType.ResistancePenetration, ModifierMode.Added, "Chaos", 5f)], false, 640, 400);
        AddNode(reg, "PNS029", "Entropic Resonance", "+20% Increased Chaos & Acid Damage", "DoT", PassivePrerequisiteKind.Linked, "PNS028", [],
            [Mod("PNS029A", ModifierType.DamageMultiplier, ModifierMode.Increased, "Chaos", 0.20f), Mod("PNS029B", ModifierType.DamageMultiplier, ModifierMode.Increased, "Acid", 0.20f)], false, 700, 400);
        AddNode(reg, "PNS030", "Rotkeeper's Pact", "+25% More Damage over Time", "DoT", PassivePrerequisiteKind.Linked, "PNS029", [],
            [Mod("PNS030", ModifierType.DamageOverTime, ModifierMode.More, "All", 0.25f)], true, 780, 400);

        // Branch 4: Defense & Utility (PNS031-PNS040) — Gateway PNS031, Alt pair (034/035), Keystone PNS040
        AddNode(reg, "PNS031", "Gate of Shelter", "+35 Health & +5% All Elemental Resistance", "Utility", PassivePrerequisiteKind.None, "", [],
            [Mod("PNS031A", ModifierType.Health, ModifierMode.Added, "Health", 35f), Mod("PNS031B", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 5f)], false, 160, 540);
        AddNode(reg, "PNS032", "Warden's Plating", "+60 Evasion & +20 Energy Shield", "Utility", PassivePrerequisiteKind.Linked, "PNS031", [],
            [Mod("PNS032A", ModifierType.Evasion, ModifierMode.Added, "Evasion", 60f), Mod("PNS032B", ModifierType.EnergyShield, ModifierMode.Added, "EnergyShield", 20f)], false, 240, 540);
        AddNode(reg, "PNS033", "Bastion Stance", "+8% Block Chance & +8% Block Effectiveness", "Utility", PassivePrerequisiteKind.Linked, "PNS032", [],
            [Mod("PNS033A", ModifierType.BlockChance, ModifierMode.Added, "Shield", 8f), Mod("PNS033B", ModifierType.BlockEffectiveness, ModifierMode.Added, "Shield", 8f)], false, 320, 540);
        AddNode(reg, "PNS034", "Spellward", "+10% All Elemental Resistance", "Utility", PassivePrerequisiteKind.Alternative, "PNS033", ["PNS035"],
            [Mod("PNS034", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 10f)], false, 400, 500);
        AddNode(reg, "PNS035", "Voidward", "+15% Chaos & Acid Resistance", "Utility", PassivePrerequisiteKind.Alternative, "PNS033", ["PNS034"],
            [Mod("PNS035A", ModifierType.ChaosResistance, ModifierMode.Added, "Chaos", 15f), Mod("PNS035B", ModifierType.AcidResistance, ModifierMode.Added, "Acid", 15f)], false, 400, 580);
        AddNode(reg, "PNS036", "Fleet Step", "+10% Cooldown Reduction", "Utility", PassivePrerequisiteKind.Linked, "PNS033", [],
            [Mod("PNS036", ModifierType.CooldownReduction, ModifierMode.Reduced, "All", 0.10f)], false, 480, 540);
        AddNode(reg, "PNS037", "Crit Deflection", "+25% Block Effectiveness", "Utility", PassivePrerequisiteKind.Linked, "PNS036", [],
            [Mod("PNS037", ModifierType.BlockEffectiveness, ModifierMode.Added, "Shield", 25f)], false, 560, 540);
        AddNode(reg, "PNS038", "Efficiency Lens", "-12% Resource Cost", "Utility", PassivePrerequisiteKind.Linked, "PNS037", [],
            [Mod("PNS038", ModifierType.ResourceCost, ModifierMode.Reduced, "Mana", 0.12f)], false, 640, 540);
        AddNode(reg, "PNS039", "Vigilant Heart", "+15% Health & +80 Energy Shield", "Utility", PassivePrerequisiteKind.Linked, "PNS038", [],
            [Mod("PNS039A", ModifierType.Health, ModifierMode.Increased, "Health", 0.15f), Mod("PNS039B", ModifierType.EnergyShield, ModifierMode.Added, "EnergyShield", 80f)], false, 700, 540);
        AddNode(reg, "PNS040", "Aegis of Hearthfall", "+15% Block Chance & +10% All Elemental Res", "Utility", PassivePrerequisiteKind.Linked, "PNS039", [],
            [Mod("PNS040A", ModifierType.BlockChance, ModifierMode.Added, "Shield", 15f), Mod("PNS040B", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 10f)], true, 780, 540);
    }

    private static void AddStatus(ContentRegistry reg, StatusEffectDefinition def, string enName)
    {
        reg.StatusEffects[def.Id] = def;
        Loc.Register(def.Name, enName);
    }

    private static void AddSkill(ContentRegistry reg, SkillData s, string enName, string enDesc)
    {
        reg.Skills[s.Id] = s;
        Loc.Register(s.Name, enName);
        Loc.Register(s.Description, enDesc);
    }

    private static void AddSupport(ContentRegistry reg, SupportData s, string enName, string enDesc)
    {
        reg.Supports[s.Id] = s;
        Loc.Register(s.Name, enName);
        Loc.Register(s.Description, enDesc);
    }

    private static void AddNode(
        ContentRegistry reg, string id, string enName, string enDesc, string branch,
        PassivePrerequisiteKind prereq, string prereqId, IReadOnlyList<string> alts,
        IReadOnlyList<Modifier> mods, bool isKeystone, float x, float y)
    {
        string nKey = $"loc.passive.{id.ToLowerInvariant()}.name";
        string dKey = $"loc.passive.{id.ToLowerInvariant()}.desc";
        Loc.Register(nKey, enName);
        Loc.Register(dKey, enDesc);

        reg.PassiveNodes[id] = new PassiveNodeData
        {
            Id = id, Name = nKey, Description = dKey, Branch = branch,
            Prerequisite = prereq, PrerequisiteNodeId = prereqId, AlternativeNodes = alts,
            Modifiers = mods, IsKeystone = isKeystone, UiX = x, UiY = y
        };
    }

    private static Modifier Mod(string id, ModifierType type, ModifierMode mode, string appliesTo, float value)
        => new() { Id = $"MOD_{id}", Type = type, Mode = mode, AppliesTo = appliesTo, Value = value };
}

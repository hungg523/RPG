using System.Numerics;
using Rpg.Core.AI;
using Rpg.Core.Common;
using Rpg.Core.Modifiers;
using Rpg.Core.Stats;
using Rpg.Core.World;

namespace Rpg.Content;

internal static partial class SliceCatalogItemsAndWorld
{
    public static void PopulateMonstersWorldAndLore(ContentRegistry reg)
    {
        // 5 Slice Monsters (`08` A.5 / `15` §6 / `26` §19) + Slice Boss B01
        AddMonster(reg, "MON001", "Hollow Thrall", CombatantKind.NormalMonster, 60f, 8f, 1.0f, 3.0f, 12f, 25, 1, false, 0f, MonsterAiBehavior.Aggressive,
            [], [new MonsterSkillEntry { SkillId = "MS_THRALL_CLAW", Weight = 1.0f, MaxRangeMeters = 2.0f, WindupMs = 450, RecoveryMs = 300, CooldownSeconds = 1.2f, DamageScale = 1.0f }]);

        AddMonster(reg, "MON002", "Cinder Acolyte", CombatantKind.NormalMonster, 45f, 12f, 1.1f, 3.2f, 12f, 32, 1, true, 0.25f, MonsterAiBehavior.Ranged,
            ["SKL001"], [new MonsterSkillEntry { SkillId = "SKL001", Weight = 1.5f, MinRangeMeters = 2.5f, MaxRangeMeters = 12.0f, IdealRangeMeters = 8.0f, WindupMs = 500, RecoveryMs = 400, CooldownSeconds = 2.2f, DamageScale = 1.0f, DamageType = DamageType.Fire }],
            new Dictionary<DamageType, float> { [DamageType.Fire] = 25f });

        AddMonster(reg, "MON003", "Plague Hound", CombatantKind.NormalMonster, 80f, 10f, 1.35f, 4.5f, 14f, 38, 1, false, 0f, MonsterAiBehavior.Aggressive,
            [], [new MonsterSkillEntry { SkillId = "MS_HOUND_LUNGE", Weight = 1.2f, MaxRangeMeters = 5.0f, IdealRangeMeters = 3.0f, WindupMs = 450, RecoveryMs = 300, CooldownSeconds = 2.0f, DamageScale = 1.15f, DamageType = DamageType.Chaos }],
            new Dictionary<DamageType, float> { [DamageType.Acid] = 20f });

        AddMonster(reg, "MON004", "Bone Guard", CombatantKind.EliteMonster, 260f, 18f, 0.9f, 2.8f, 20f, 120, 4, false, 0f, MonsterAiBehavior.Defensive,
            ["SKL007"], [new MonsterSkillEntry { SkillId = "SKL007", Weight = 1.4f, MaxRangeMeters = 3.0f, IdealRangeMeters = 2.0f, WindupMs = 550, RecoveryMs = 400, CooldownSeconds = 3.0f, DamageScale = 1.35f, DamageType = DamageType.Physical }],
            new Dictionary<DamageType, float> { [DamageType.Physical] = 25f, [DamageType.Chaos] = 15f });

        AddMonster(reg, "MON005", "Storm Siren", CombatantKind.EliteMonster, 180f, 22f, 1.2f, 3.8f, 20f, 130, 4, false, 0f, MonsterAiBehavior.Ranged,
            ["SKL003"], [new MonsterSkillEntry { SkillId = "SKL003", Weight = 1.5f, MinRangeMeters = 3.0f, MaxRangeMeters = 14.0f, IdealRangeMeters = 9.0f, WindupMs = 500, RecoveryMs = 350, CooldownSeconds = 2.5f, DamageScale = 1.2f, DamageType = DamageType.Lightning }],
            new Dictionary<DamageType, float> { [DamageType.Lightning] = 35f });

        AddMonster(reg, "B01", "The Warlord", CombatantKind.Boss, 5000f, 100f, 1.1f, 3.4f, 20f, 1500, 20, false, 0f, MonsterAiBehavior.Boss,
            ["SKL005", "SKL009"],
            [
                new MonsterSkillEntry { SkillId = "B01_CLEAVE", Weight = 1.5f, MaxRangeMeters = 3.2f, IdealRangeMeters = 2.0f, WindupMs = 650, RecoveryMs = 450, CooldownSeconds = 2.0f, DamageScale = 1.0f, DamageType = DamageType.Physical, UnlockPhase = 1 },
                new MonsterSkillEntry { SkillId = "SKL005", Weight = 1.8f, MaxRangeMeters = 10.0f, IdealRangeMeters = 5.0f, WindupMs = 700, RecoveryMs = 500, CooldownSeconds = 4.5f, DamageScale = 0.8f, DamageType = DamageType.Fire, UnlockPhase = 2 },
                new MonsterSkillEntry { SkillId = "SKL009", Weight = 2.0f, MaxRangeMeters = 14.0f, IdealRangeMeters = 6.0f, WindupMs = 800, RecoveryMs = 600, CooldownSeconds = 6.0f, DamageScale = 1.0f, DamageType = DamageType.Chaos, UnlockPhase = 3 }
            ],
            new Dictionary<DamageType, float> { [DamageType.Physical] = 20f, [DamageType.Fire] = 30f, [DamageType.Cold] = 30f, [DamageType.Lightning] = 30f },
            phaseThresholds: [0.66f, 0.33f]);

        // Core Extension Bosses (`B02-B06`, `SB01-SB02`) aligned with docs/27 canon in unified `Monsters`
        RegisterCoreBoss(reg, "B02", "The Answering Flame", 3200f, 75f, [0.50f]);
        RegisterCoreBoss(reg, "B03", "The Ossuary King", 4100f, 88f, [0.50f]);
        RegisterCoreBoss(reg, "B04", "The Cinder-Stuck", 5600f, 110f, [0.66f, 0.33f]);
        RegisterCoreBoss(reg, "B05", "The Plane-Bound Chorus", 6200f, 120f, [0.66f, 0.33f]);
        RegisterCoreBoss(reg, "B06", "The Mile-Warden", 6800f, 130f, [0.66f, 0.33f]);
        RegisterCoreBoss(reg, "SB01", "Furnace-Speaker Vael", 8500f, 150f, [0.66f, 0.33f]);
        RegisterCoreBoss(reg, "SB02", "Kennel-Master Vorn", 9200f, 165f, [0.66f, 0.33f]);

        // 10 Monster Mods (`MM01–MM10`, `15` §6.2) with mutual-exclusion and reward bonus metadata
        AddMonsterMod(reg, "MM01", "Armored", MonsterModScope.Defensive, 100, [Mod("MM01", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 20f)], excludedModIds: [], rewardBonus: 0.05f);
        AddMonsterMod(reg, "MM02", "Vital", MonsterModScope.Defensive, 100, [Mod("MM02", ModifierType.Health, ModifierMode.Increased, "Health", 0.35f)], excludedModIds: ["MM08"], rewardBonus: 0.08f);
        AddMonsterMod(reg, "MM03", "Brutal", MonsterModScope.Offensive, 100, [Mod("MM03", ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.25f)], excludedModIds: [], rewardBonus: 0.08f);
        AddMonsterMod(reg, "MM04", "Hasted", MonsterModScope.Offensive, 100, [Mod("MM04", ModifierType.AttackSpeed, ModifierMode.Increased, "Attack", 0.20f)], excludedModIds: [], rewardBonus: 0.08f);
        AddMonsterMod(reg, "MM05", "Cinderburst", MonsterModScope.OnDeath, 80, [Mod("MM05", ModifierType.DamageMultiplier, ModifierMode.Increased, "Fire", 0.15f)], excludedModIds: [], rewardBonus: 0.10f);
        AddMonsterMod(reg, "MM06", "Choir Aura", MonsterModScope.Aura, 80, [Mod("MM06", ModifierType.AllElementalResistance, ModifierMode.Added, "All", 10f)], excludedModIds: [], rewardBonus: 0.06f);
        AddMonsterMod(reg, "MM07", "Venomous", MonsterModScope.OnHit, 90, [Mod("MM07", ModifierType.DamageOverTime, ModifierMode.Increased, "Chaos", 0.20f)], excludedModIds: [], rewardBonus: 0.08f);
        AddMonsterMod(reg, "MM08", "Unstoppable", MonsterModScope.ControlImmune, 70, [Mod("MM08", ModifierType.PhysicalResistance, ModifierMode.Added, "Physical", 25f)], excludedModIds: ["MM02"], rewardBonus: 0.12f);
        AddMonsterMod(reg, "MM09", "Deadly", MonsterModScope.Damage, 90, [Mod("MM09", ModifierType.CriticalChance, ModifierMode.Added, "All", 10f)], excludedModIds: [], rewardBonus: 0.10f);
        AddMonsterMod(reg, "MM10", "Rift-Touched", MonsterModScope.Damage, 85, [Mod("MM10", ModifierType.DamageMultiplier, ModifierMode.Increased, "Chaos", 0.20f)], excludedModIds: [], rewardBonus: 0.12f);

        // Spawn & Loot Tables (`16` §3.3, `18` §3.5)
        reg.LootTables["LTT_AR01"] = new LootTableData
        {
            Id = "LTT_AR01", Kind = "Spawn",
            Entries = [new("MON001", 80, 2, 4), new("MON002", 15, 1, 2), new("MON003", 5, 1, 2)]
        };
        reg.LootTables["LTT_AR02"] = new LootTableData
        {
            Id = "LTT_AR02", Kind = "Spawn",
            Entries = [new("MON001", 50, 2, 4), new("MON002", 25, 1, 2), new("MON003", 20, 1, 3), new("MON004", 5, 1, 1)]
        };
        reg.LootTables["LTT_AR03"] = new LootTableData
        {
            Id = "LTT_AR03", Kind = "Spawn",
            Entries = [new("MON001", 40, 2, 3), new("MON003", 25, 1, 2), new("MON005", 20, 1, 1), new("MON004", 15, 1, 1)]
        };
        reg.LootTables["LTT_AR09"] = new LootTableData
        {
            Id = "LTT_AR09", Kind = "Spawn",
            Entries = [new("MON002", 45, 2, 3), new("MON001", 30, 2, 3), new("MON005", 25, 1, 2)]
        };
        reg.LootTables["LTT_AR10_11"] = new LootTableData
        {
            Id = "LTT_AR10_11", Kind = "Spawn",
            Entries = [new("MON005", 35, 1, 2), new("MON004", 35, 1, 2), new("MON002", 20, 1, 2), new("MON001", 10, 2, 3)]
        };
        reg.LootTables["LTT_AR12_14"] = new LootTableData
        {
            Id = "LTT_AR12_14", Kind = "Spawn",
            Entries = [new("MON003", 30, 2, 3), new("MON004", 25, 1, 2), new("MON005", 25, 1, 2), new("MON002", 20, 1, 2)]
        };

        reg.LootTables["LOT_AR01"] = new LootTableData { Id = "LOT_AR01", Kind = "Loot", BaseDropChance = 0.30f, Entries = [new("BASE001", 20), new("BASE003", 20), new("BASE007", 20), new("BASE010", 20), new("BASE023", 20)] };
        reg.LootTables["LOT_AR02"] = new LootTableData { Id = "LOT_AR02", Kind = "Loot", BaseDropChance = 0.38f, Entries = [new("BASE004", 20), new("BASE006", 20), new("BASE011", 20), new("BASE014", 20), new("BASE024", 20)] };
        reg.LootTables["LOT_AR03"] = new LootTableData
        {
            Id = "LOT_AR03", Kind = "Loot", BaseDropChance = 0.45f,
            Entries = [new("BASE002", 20), new("BASE005", 20), new("BASE012", 20), new("UNI001", 5), new("SKL005", 10), new("SUP011", 10)],
            BossGuarantees = new BossGuarantees(Unique: 1, Rare: 3, SkillGem: 1)
        };

        // 5 Slice Map Modifiers (`16` §4.2, MPD01-MPD05)
        AddMapMod(reg, "MPD01", "Empowered", MapModifierScope.Monster, ModifierType.DamageMultiplier, ModifierMode.Increased, "All", 0.25f, 100);
        AddMapMod(reg, "MPD02", "Fortified", MapModifierScope.Monster, ModifierType.Health, ModifierMode.Increased, "Health", 0.40f, 100);
        AddMapMod(reg, "MPD03", "Resistant", MapModifierScope.Monster, ModifierType.AllElementalResistance, ModifierMode.Added, "All", 15f, 100);
        AddMapMod(reg, "MPD04", "Frail", MapModifierScope.Player, ModifierType.Health, ModifierMode.Reduced, "Health", 0.10f, 100);
        AddMapMod(reg, "MPD05", "Rewarding", MapModifierScope.Loot, ModifierType.DamageMultiplier, ModifierMode.More, "Loot", 1.50f, 100);

        // 6 Environmental Hazards (`22` §6.4: HZ_01-HZ_06)
        reg.Hazards["HZ_01"] = new HazardData { Id = "HZ_01", Name = "Ember Vent", AreaIds = ["AR05", "AR06", "AR09"], WindupSeconds = 0.70f, RadiusMeters = 3.0f, DamageType = DamageType.Fire, BaseDamage = 35f, StatusId = "STE001", StatusDurationSeconds = 4.0f };
        reg.Hazards["HZ_02"] = new HazardData { Id = "HZ_02", Name = "Black-Water Miasma", AreaIds = ["AR02", "AR07", "AR13"], WindupSeconds = 0.60f, RadiusMeters = 4.0f, DamageType = DamageType.Chaos, BaseDamage = 0f, TickDpsMaxEhpFraction = 0.03f, StatusId = "STE008", StatusDurationSeconds = 3.0f };
        reg.Hazards["HZ_03"] = new HazardData { Id = "HZ_03", Name = "Ward-Laser Pylon", AreaIds = ["AR03", "AR11"], WindupSeconds = 0.65f, RadiusMeters = 3.5f, DamageType = DamageType.Lightning, BaseDamage = 45f, StatusId = "STE006", StatusDurationSeconds = 2.0f };
        reg.Hazards["HZ_04"] = new HazardData { Id = "HZ_04", Name = "Still-Frost Patch", AreaIds = ["AR10"], WindupSeconds = 0.75f, RadiusMeters = 4.0f, DamageType = DamageType.Cold, BaseDamage = 30f, StatusId = "STE005", StatusDurationSeconds = 2.0f };
        reg.Hazards["HZ_05"] = new HazardData { Id = "HZ_05", Name = "Weeping Fen Pool", AreaIds = ["AR12"], WindupSeconds = 0.65f, RadiusMeters = 3.5f, DamageType = DamageType.Acid, BaseDamage = 25f, StatusId = "STE002", StatusDurationSeconds = 5.0f };
        reg.Hazards["HZ_06"] = new HazardData { Id = "HZ_06", Name = "Sundered Mile Fault", AreaIds = ["AR08", "AR14"], WindupSeconds = 0.70f, RadiusMeters = 2.0f, LineWidthMeters = 1.5f, DamageType = DamageType.Physical, BaseDamage = 50f, StatusId = "STE004", StatusDurationSeconds = 8.0f };

        // 3 Slice Areas (`16` §2 & `23` §11: AR01-AR03)
        reg.Maps["AR01"] = new MapData
        {
            Id = "AR01", Name = "loc.map.ar01.name", Kind = MapKind.Campaign, RecommendedLevel = 1,
            Tileset = "fields", Layout = MapLayoutKey.Linear, SizePreset = MapSizePreset.Small,
            SpawnBudget = 36, SpawnTableId = "LTT_AR01", LootTableId = "LOT_AR01",
            MapModifiersAllowed = false, MaxMapModifiers = 0, Exits = [new MapExitDef("AR04")],
            AchievementIds = ["ACH001", "ACH003"],
            SpawnPoints = [new Vector2(14, 0), new Vector2(26, 5), new Vector2(38, -5), new Vector2(48, 2)],
            Checkpoints = [new Vector2(0, 0), new Vector2(28, 0)], VignetteKey = "vig.ar01", MotifKey = "motif.ash"
        };
        Loc.Register("loc.map.ar01.name", "Ashen Fields");

        reg.Maps["AR02"] = new MapData
        {
            Id = "AR02", Name = "loc.map.ar02.name", Kind = MapKind.Dungeon, RecommendedLevel = 8,
            Tileset = "crypt", Layout = MapLayoutKey.Rooms, SizePreset = MapSizePreset.Medium,
            SpawnBudget = 68, SpawnTableId = "LTT_AR02", LootTableId = "LOT_AR02",
            MapModifiersAllowed = true, MaxMapModifiers = 5, BossId = "SB02", Exits = [new MapExitDef("AR07")],
            AchievementIds = ["ACH002", "ACH007"],
            SpawnPoints = [new Vector2(14, 2), new Vector2(26, -8), new Vector2(40, 8), new Vector2(52, -6), new Vector2(62, 0)],
            Checkpoints = [new Vector2(0, 0), new Vector2(30, 0)], VignetteKey = "vig.ar02", MotifKey = "motif.rosters"
        };
        Loc.Register("loc.map.ar02.name", "Sunken Crypt");

        reg.Maps["AR03"] = new MapData
        {
            Id = "AR03", Name = "loc.map.ar03.name", Kind = MapKind.EndgameMap, RecommendedLevel = 20,
            Tileset = "keep", Layout = MapLayoutKey.ArenaSingle, SizePreset = MapSizePreset.Large,
            SpawnBudget = 92, SpawnTableId = "LTT_AR03", LootTableId = "LOT_AR03",
            MapModifiersAllowed = true, MaxMapModifiers = 5, MapModifiersApplyToBoss = true,
            BossId = "B01", EndgameTierBase = 20,
            Exits = [new MapExitDef("AR04", ExitGateType.BossAlive)],
            AchievementIds = ["ACH009", "ACH010", "ACH011"],
            SpawnPoints = [new Vector2(16, 0), new Vector2(28, 10), new Vector2(42, -10), new Vector2(54, 8), new Vector2(64, 0)],
            Checkpoints = [new Vector2(0, 0), new Vector2(42, 0)], VignetteKey = "vig.ar03", MotifKey = "motif.gates"
        };
        Loc.Register("loc.map.ar03.name", "Warlord's Keep");

        // 3 Campaign Acts (`23` §2.3 / §11: ACT01-ACT03) aligned to full core route
        reg.Acts["ACT01"] = new ActData
        {
            Id = "ACT01", TitleKey = "loc.act.act01.title", Order = 1, AreaIds = ["AR01", "AR04", "AR05", "AR06"],
            GateInType = ActGateType.None, CompletionType = ActCompletionType.ExitReached, CompletionRefId = "AR06",
            Unlocks = [new ActUnlockDef("Area", "AR02"), new ActUnlockDef("Area", "AR15")], FlavorKey = "loc.act.act01.flavor"
        };
        Loc.Register("loc.act.act01.title", "Act I — The Ashfall");
        Loc.Register("loc.act.act01.flavor", "Nineteen years after the Veil tore, the furrows still smolder.");

        reg.Acts["ACT02"] = new ActData
        {
            Id = "ACT02", TitleKey = "loc.act.act02.title", Order = 2, AreaIds = ["AR15", "AR02", "AR07"],
            GateInType = ActGateType.ActCompleted, GateInRefId = "ACT01", CompletionType = ActCompletionType.ExitReached, CompletionRefId = "AR07",
            Unlocks = [new ActUnlockDef("Area", "AR08"), new ActUnlockDef("Area", "AR16")], FlavorKey = "loc.act.act02.flavor"
        };
        Loc.Register("loc.act.act02.title", "Act II — Beneath the Waterline");
        Loc.Register("loc.act.act02.flavor", "The Bone Guard holds its rounds in black miasma.");

        reg.Acts["ACT03"] = new ActData
        {
            Id = "ACT03", TitleKey = "loc.act.act03.title", Order = 3, AreaIds = ["AR16", "AR08", "AR03"],
            GateInType = ActGateType.ActCompleted, GateInRefId = "ACT02", CompletionType = ActCompletionType.ExitReached, CompletionRefId = "AR03",
            Unlocks = [new ActUnlockDef("Area", "AR09"), new ActUnlockDef("EndgameTier", "T1")], FlavorKey = "loc.act.act03.flavor"
        };
        Loc.Register("loc.act.act03.title", "Act III — The Bound Gate");
        Loc.Register("loc.act.act03.flavor", "Behind humming wards, the Warlord keeps watch for an enemy that never came.");

        // 12 Slice Achievements (`16` §7.2: ACH001-ACH012)
        AddAch(reg, "ACH001", "First Blood", "Slay your first monster in the Ashen Reach.", AchievementCategory.Combat, false, [new("MonsterKilled", 1)]);
        AddAch(reg, "ACH002", "Cleared Out", "Defeat 100 monsters across your expeditions.", AchievementCategory.Combat, false, [new("MonsterKilled", 100)]);
        AddAch(reg, "ACH003", "Untouchable", "Clear Ashen Fields without taking damage.", AchievementCategory.Combat, false, [new("AreaCleared", 1, "AR01")]);
        AddAch(reg, "ACH004", "Ascendant", "Reach Character Level 10.", AchievementCategory.Progression, false, [new("LevelReached", 10)]);
        AddAch(reg, "ACH005", "Capstone", "Reach maximum Level 80.", AchievementCategory.Progression, false, [new("LevelReached", 80)]);
        AddAch(reg, "ACH006", "Hoarder", "Hold 20 items in your inventory simultaneously.", AchievementCategory.Loot, false, [new("ItemFound", 20)]);
        AddAch(reg, "ACH007", "Gilded", "Discover your first Rare item.", AchievementCategory.Loot, false, [new("ItemFound", 1, "Rare")]);
        AddAch(reg, "ACH008", "Unique Taste", "Discover your first Unique relic.", AchievementCategory.Loot, false, [new("ItemFound", 1, "Unique")]);
        AddAch(reg, "ACH009", "Warlord Slayer", "Defeat The Warlord at any Endgame Tier.", AchievementCategory.Endgame, false, [new("BossKilled", 1, "B01")]);
        AddAch(reg, "ACH010", "Warlord Slayer (T4)", "Defeat The Warlord at Endgame Tier 4.", AchievementCategory.Endgame, false, [new("BossKilled", 1, "B01")]);
        AddAch(reg, "ACH011", "Modified", "Complete an area with 5 map modifiers active.", AchievementCategory.Endgame, false, [new("AreaCleared", 1, "", 5)]);
        AddAch(reg, "ACH012", "Specialist", "Allocate all 40 passive tree points.", AchievementCategory.Progression, false, [new("PassiveAllocated", 40)]);

        // 13 Slice W0 Lore Entries (`21` §8.1-§8.5: LRE001-LRE013, 100% Loc.Key backed!)
        AddLore(reg, "LRE001", LoreKind.Area, "Ashen Fields", "AreaEntered", "AR01", 60,
            "Where the first fire fell. The soil fused to glass beneath a sky of settling ash, and nothing green has grown since. The hollowed dead still walk the furrows, and the Ashen Choir moves among them unbothered — they call this ground holy.");
        AddLore(reg, "LRE002", LoreKind.Area, "Sunken Crypt", "AreaEntered", "AR02", 60,
            "Beneath the fields lies the old kingdom's bone-house, sealed when the Veil broke. Chaos seeped down the way water finds low ground. What rests here did not stay resting — the Bone Guard still walks its ancient rounds through water black with corruption.");
        AddLore(reg, "LRE003", LoreKind.Area, "Warlord's Keep", "AreaEntered", "AR03", 60,
            "The fortress that held the pass while the world burned behind it. Its gates have not opened since the evacuation ended. The banners still hang, the wards still hum, and something inside keeps watch for an enemy that never came.");
        AddLore(reg, "LRE004", LoreKind.Monster, "Hollow Thrall", "MonsterKilled", "MON001", 80,
            "The cheapest victims of the Sundering — fieldhands, soldiers, children who could not run fast enough. The fall hollowed them out, and something without will fills the shape they left behind. They work the ash fields still, endlessly, as if the harvest were real.");
        AddLore(reg, "LRE005", LoreKind.Monster, "Cinder Acolyte", "MonsterKilled", "MON002", 80,
            "Not every survivor broke. The mages who led the failed ritual walked out of the crater certain the Veil was meant to shatter — that the fire was a baptism the world had refused. They tend the ash, harvest the embers, and welcome each convert with flame.");
        AddLore(reg, "LRE006", LoreKind.Monster, "Plague Hound", "MonsterKilled", "MON003", 80,
            "Chaos does not corrupt only the dead. The hounds of the old hunt-kennels drank from the seeping dark and came out wrong — longer-limbed, many-jointed, screaming when they lunge. They travel in packs now, nose-down for living flesh.");
        AddLore(reg, "LRE007", LoreKind.Monster, "Bone Guard", "MonsterKilled", "MON004", 80,
            "The royal guard took its oath in life and never heard the king's release. It walks the crypt's rounds in silence, plate furred with grave-moss, shield locked. It does not see you at all — you are simply not on the roster permitted to pass.");
        AddLore(reg, "LRE008", LoreKind.Monster, "Storm Siren", "MonsterKilled", "MON005", 80,
            "Bound to the keep's battlements by a command none can recall giving, the sirens circle and keel. Lightning walks their fingers; their scream splits stone. They are the Warlord's wards made manifest — proof that the banners still fly.");
        AddLore(reg, "LRE009", LoreKind.Boss, "The Warlord", "BossAggro", "B01", 55,
            "He held the pass so the world could run. When the run ended, he was still holding. The shard in his chest keeps his body at its post and his mind somewhere kinder. He does not want to kill you; he needs you to stop reaching for his gates.",
            introLine: "The gate holds. Turn back, traveler — none may pass before relief arrives.");
        AddLore(reg, "LRE010", LoreKind.Faction, "Ashen Choir", "Manual", "ACT01", 80,
            "Born from the order that broke the Veil, the Choir does not mourn the Sundering — it celebrates it. Under the High Cantor, its ranks sing the ash down and harvest embers for a second baptism.");
        AddLore(reg, "LRE011", LoreKind.Faction, "The Wardens", "Manual", "ACT02", 80,
            "The army that held the pass with the Warlord keeps the northern marches: rosters, maps, and Captain Rook's account of the night the shard was bound.");
        AddLore(reg, "LRE012", LoreKind.Faction, "The Bound", "Manual", "ACT03", 80,
            "Not a people but a pattern: the Warlord, his garrison, and the wards that outlived them, all moving to broken orders from nineteen years ago.");
        AddLore(reg, "LRE013", LoreKind.LoreFragment, "Fallglass Shards", "Manual", "SKL001", 80,
            "When the Veil broke, its heat fused the Reach into glass — and the glass drank the planes as it cooled. Hold a shard to the light and the pattern presses into your palm: that is an invocation.");

        // Core expansion Lore Entries (LRE014-LRE034: voices V1-V5, AR04-AR14, B02-B06, SB01-SB02)
        AddLore(reg, "LRE014", LoreKind.LoreFragment, "Warden Record", "Manual", "ACT02", 95,
            "After-action, third day. Gate shut at the fourth bell. Columns behind the wall: counted. Columns that did not reach it: not counted — that is the whole of the method. Captain's hand does not shake; the pen skips an hour. Rook, keeper of accounts.");
        AddLore(reg, "LRE015", LoreKind.LoreFragment, "Choir Liturgy", "Manual", "ACT01", 95,
            "You were not refused by the sky; you were chosen by it. When the Veil tore, it tore for you — every ash that lands on your tongue is a word you were meant to swallow. Sing, rapt. The second baptism awaits until every unbeliever is warm.");
        AddLore(reg, "LRE016", LoreKind.LoreFragment, "Hearthfall Counting Song", "Manual", "AR04", 95,
            "Ash on the sill, ash on the stair, one door shut and no one there. Two doors shut and a name I knew, three doors shut and the singing through. Four doors shut, and the ash is kind; it keeps the faces you left behind.");
        AddLore(reg, "LRE017", LoreKind.Area, "Hearthfall", "AreaEntered", "AR04", 95,
            "Twice rebuilt from the first settlement's ash, Hearthfall bars its doors at dusk and feeds its lamps until dawn. Its people count doors, names and days — never what they lost. Travelers call it the last lit window in the Reach.");
        AddLore(reg, "LRE018", LoreKind.Area, "The Glass March", "AreaEntered", "AR05", 95,
            "Beyond the Fields the blast walked on, fusing ditch and dune into one unbroken sheet. Wind across the ridges makes the march ring like struck glass. Harvest crews work it openly now, carting embers east behind warded wagons.");
        AddLore(reg, "LRE019", LoreKind.Area, "Cinderwatch", "AreaEntered", "AR06", 95,
            "The Choir's fortress stands around the largest vent — a wound that has burned without diminishing since the sky fell. Here the Hymn is carved into every wall, wagons unload, and the High Cantor keeps a room empty for fire itself.");
        AddLore(reg, "LRE020", LoreKind.Area, "Drowned Ossuary", "AreaEntered", "AR07", 95,
            "Below the crypt the old kingdom kept its kings, and black water rose patiently until the two met. The Bone Guard still presents arms to a throne standing in corruption. The rosters carved along the wall end mid-name.");
        AddLore(reg, "LRE021", LoreKind.Area, "Pass of Spears", "AreaEntered", "AR08", 95,
            "The old kingdom's last army stopped here and never unloaded. Thousands of spears stand where their owners fell, beneath the Keep's humming wards. The gate bears two closure times scratched into iron: the second an hour before the first.");
        AddLore(reg, "LRE022", LoreKind.Area, "Ashglass Caldera", "AreaEntered", "AR09", 95,
            "The ridge's twin: a crater burning from inside since the Fall, its floor glassed and its heat restless. The Keep's shard pulls at it; it pulls back. Walk the rim and your shadow leans toward the center.");
        AddLore(reg, "LRE023", LoreKind.Boss, "The Answering Flame", "BossAggro", "B02", 95,
            "The first to walk into the crater came back burning and has not cooled since. The Choir points at her as proof the fire answers. She does not preach — she repeats one hymn forever in a voice that lights the dark.",
            introLine: "She walked into the crater and the fire let her out. It has been waiting for her return.");
        AddLore(reg, "LRE024", LoreKind.Boss, "The Ossuary King", "BossAggro", "B03", 95,
            "The last king of a kingdom that ended centuries ago still holds court in black water. He does not rise, speak, or abdicate. His guard presents arms; he accepts. Whatever ended his people, he was there for it.",
            introLine: "He will not abdicate. The water rose to his knees and he called it a petition.");
        AddLore(reg, "LRE025", LoreKind.Boss, "The Cinder-Stuck", "BossAggro", "B04", 95,
            "Something native to the Emberwake came halfway through when the crater fused, and glass closed around its ribs before it could turn back. Every flame it throws tries to melt the rim wide enough to finish leaving.",
            introLine: "Halfway through the fused rim, it pushes back against the glass that trapped it.");
        AddLore(reg, "LRE026", LoreKind.Boss, "The Plane-Bound Chorus", "BossAggro", "B05", 95,
            "Four wounds refused to scar clean: Stillmere froze mid-splash, Roarcliff held lightning upright, Weeping Fen chewed bone, and Deepmouth exhaled stone. Each fracture grew a keeper around itself, answering a different plane as one chorus guarding the same quiet.",
            introLine: "Four fractures speak with one voice. Choose which quiet you disturb.");
        AddLore(reg, "LRE027", LoreKind.Boss, "The Mile-Warden", "BossAggro", "B06", 95,
            "He still measures every pace between milestone zero and milestone one, though the road folded ten leagues into eleven footsteps when the Veil broke. On his ledger you have not crossed the border yet, and only the dead keep marching.",
            introLine: "Ten leagues folded into eleven steps. Show your pass at milestone zero.");
        AddLore(reg, "LRE028", LoreKind.Area, "Stillmere", "AreaEntered", "AR10", 95,
            "A northern lake that froze mid-splash the night the Veil tore. Ripples stand erect like glass blades, and light refracts sideways through the Still. Everything caught below the surface is still trying to finish a single breath.");
        AddLore(reg, "LRE029", LoreKind.Area, "Roarcliff", "AreaEntered", "AR11", 95,
            "Struck at the same instant the Keep's wards woke, this granite ridge holds lightning that never finished grounding. Arcs walk the iron veins without thunder, waiting for any living spine to complete the circuit down to sea.");
        AddLore(reg, "LRE030", LoreKind.Area, "Weeping Fen", "AreaEntered", "AR12", 95,
            "Where the Blight seep first found open water, reeds dissolve before they rot and stone softens beneath boot leather. The fen digests rosters, roads, and memory alike, returning only pale acid mist when dawn fails to break.");
        AddLore(reg, "LRE031", LoreKind.Area, "Deepmouth", "AreaEntered", "AR13", 95,
            "A sinkhole that exhales warm dust every third bell. Surveyors who descend return with maps that disagree on the number of stairs. The Deep does not guard its wound; it simply refuses to be mapped twice.");
        AddLore(reg, "LRE032", LoreKind.Area, "The Sundered Mile", "AreaEntered", "AR14", 95,
            "The old north road folded back on itself during the Fall until distance stopped obeying iron chains. Milestones sit out of sequence beside wagons from forgotten years. Here, travel is measured in wounds rather than leagues.");
        AddLore(reg, "LRE033", LoreKind.Boss, "Furnace-Speaker Vael", "BossAggro", "SB01", 95,
            "Overseer of the eastbound ember wagons along the Glass March. In Choir blasphemy he took the ancient Warder's name, logging every crate of molten fallglass like a quartermaster and singing liturgy over the slag. Destroy his tally and the supply line falters.",
            introLine: "The eastbound wagons do not halt for ash or wanderers. Step off the glass.");
        AddLore(reg, "LRE034", LoreKind.Boss, "Kennel-Master Vorn", "BossAggro", "SB02", 95,
            "Keeper of the Old Kingdom's hunt-kennels beneath the crypt's east wing. Vorn stayed after the seepage flooded the drains, feeding black water to beasts that forgot their masters' names but kept the scent of living steps.",
            introLine: "The hounds drank first. Stay still and they will remember your scent.");
        AddLore(reg, "LRE035", LoreKind.Area, "Ironwatch Camp", "AreaEntered", "AR15", 95,
            "A timber-and-iron staging yard erected above the flooded crypt stairs. Warden quartermasters tally every lamp wick and ingot before descending toward the waterline, keeping the braziers lit in shifts so fog never climbs the ramp.");
        AddLore(reg, "LRE036", LoreKind.Area, "Frosthollow Haven", "AreaEntered", "AR16", 95,
            "A windbreak sanctum cut into the ridge overlooking the fractured roads. Couriers from every shattered province meet beneath its brass lanterns to trade sealed ledgers before stepping back into the storm.");

        // Rare Affix Pack localization keys (G1)
        Loc.Register("rare.vampiric_volley", "Vampiric Volley");
        Loc.Register("rare.frostbound_bulwark", "Frostbound Bulwark");
        Loc.Register("rare.voltaic_pursuer", "Voltaic Pursuer");
        Loc.Register("rare.blighted_juggernaut", "Blighted Juggernaut");
        Loc.Register("rare.ember_volatile", "Ember Volatile");
        Loc.Register("rare.nullifier_vanguard", "Nullifier Vanguard");
        Loc.Register("rare.counterplay.break_line_of_sight", "Break line of sight behind pillars.");
        Loc.Register("rare.counterplay.keep_moving", "Keep moving to avoid freezing pulses.");
        Loc.Register("rare.counterplay.use_cover", "Use cover to dodge surging arcs.");
        Loc.Register("rare.counterplay.attack_from_range", "Attack from range and kite the aura.");
        Loc.Register("rare.counterplay.retreat_before_death", "Retreat before death detonation.");
        Loc.Register("rare.counterplay.save_control_skills", "Save burst; control skills are resisted.");
    }

    private static void AddMonster(
        ContentRegistry reg, string id, string enName, CombatantKind kind, float hp, float baseDmg, float aps,
        float speed, float aggro, long xp, int cost, bool canFlee, float retreatThresh, MonsterAiBehavior ai,
        IReadOnlyList<string> skillIds, IReadOnlyList<MonsterSkillEntry> skillEntries,
        IReadOnlyDictionary<DamageType, float>? resistances = null, IReadOnlyList<float>? phaseThresholds = null)
    {
        string key = $"loc.mon.{id.ToLowerInvariant()}.name";
        Loc.Register(key, enName);
        reg.Monsters[id] = new MonsterData
        {
            Id = id, Name = key, Kind = kind, MaxHealth = hp, BaseDamage = baseDmg, AttackSpeed = aps,
            BaseResistances = resistances ?? new Dictionary<DamageType, float>(),
            MoveSpeedMeters = speed, AggroRadiusMeters = aggro, LeashRadiusMeters = 30f,
            ExperienceReward = xp, SpawnCost = cost, CanFlee = canFlee, RetreatThreshold = retreatThresh,
            AiBehavior = ai, SkillIds = skillIds, SkillEntries = skillEntries,
            PhaseThresholds = phaseThresholds ?? []
        };
    }

    private static void RegisterCoreBoss(ContentRegistry reg, string id, string enName, float hp, float dmg, IReadOnlyList<float> thresholds)
    {
        string key = $"loc.mon.{id.ToLowerInvariant()}.name";
        Loc.Register(key, enName);
        reg.Monsters[id] = new MonsterData
        {
            Id = id, Name = key, Kind = CombatantKind.Boss, MaxHealth = hp, BaseDamage = dmg, AttackSpeed = 1.15f,
            MoveSpeedMeters = 3.5f, AggroRadiusMeters = 20f, LeashRadiusMeters = 30f, ExperienceReward = 2000, SpawnCost = 20,
            AiBehavior = MonsterAiBehavior.Boss,
            SkillEntries = [new MonsterSkillEntry { SkillId = $"{id}_STRIKE", Weight = 1.0f, MaxRangeMeters = 4.0f, WindupMs = 650, RecoveryMs = 450, CooldownSeconds = 2.5f }],
            PhaseThresholds = thresholds
        };
    }

    private static void AddMonsterMod(
        ContentRegistry reg,
        string id,
        string enName,
        MonsterModScope scope,
        int weight,
        IReadOnlyList<Modifier> mods,
        IReadOnlyList<string>? excludedModIds = null,
        float rewardBonus = 0f)
    {
        string key = $"loc.mm.{id.ToLowerInvariant()}.name";
        Loc.Register(key, enName);
        reg.MonsterMods[id] = new MonsterModData
        {
            Id = id, Name = key, Scope = scope, Weight = weight, Modifiers = mods,
            ExcludedModIds = excludedModIds ?? [], RewardBonusMultiplier = rewardBonus
        };
    }

    private static void AddMapMod(ContentRegistry reg, string id, string enName, MapModifierScope scope, ModifierType type, ModifierMode mode, string appliesTo, float value, int weight)
    {
        string key = $"loc.mpd.{id.ToLowerInvariant()}.name";
        Loc.Register(key, enName);
        reg.MapModifiers[id] = new MapModifierData
        {
            Id = id, NameKey = key, Scope = scope, Weight = weight,
            Modifier = new Modifier { Id = id, Type = type, Mode = mode, AppliesTo = appliesTo, Value = value }
        };
    }

    private static void AddAch(ContentRegistry reg, string id, string enName, string enDesc, AchievementCategory cat, bool hidden, IReadOnlyList<AchievementRequirement> reqs)
    {
        string nKey = $"loc.ach.{id.ToLowerInvariant()}.name";
        string dKey = $"loc.ach.{id.ToLowerInvariant()}.desc";
        string rKey = $"loc.ach.{id.ToLowerInvariant()}.reward";
        Loc.Register(nKey, enName);
        Loc.Register(dKey, enDesc);
        Loc.Register(rKey, $"Title: {enName}");
        reg.Achievements[id] = new AchievementData
        {
            Id = id, NameKey = nKey, DescriptionKey = dKey, Category = cat, Hidden = hidden,
            Requirements = reqs, RewardTextKey = rKey
        };
    }

    private static void AddLore(ContentRegistry reg, string id, LoreKind kind, string enName, string unlockEvent, string refId, int maxWords, string enBody, string introLine = "")
    {
        string nKey = $"loc.lore.{id.ToLowerInvariant()}.name";
        string bKey = $"loc.lore.{id.ToLowerInvariant()}.body";
        string iKey = string.IsNullOrEmpty(introLine) ? "" : $"loc.lore.{id.ToLowerInvariant()}.intro";
        Loc.Register(nKey, enName);
        Loc.Register(bKey, enBody);
        if (!string.IsNullOrEmpty(iKey)) Loc.Register(iKey, introLine);

        reg.LoreEntries[id] = new LoreEntryData
        {
            Id = id, Kind = kind, Name = nKey, BodyKey = bKey, IntroKey = iKey,
            UnlockEvent = unlockEvent, UnlockRefId = refId, MaxWords = maxWords
        };
    }
}

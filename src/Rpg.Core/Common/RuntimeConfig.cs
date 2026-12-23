namespace Rpg.Core.Common;

/// <summary>
/// Canonical framework constants documented in 00, 03, 11, 12, 14, 15, and 22.
/// No tunable magic numbers should exist outside this configuration object (`24` N-6).
/// </summary>
public static class RuntimeConfig
{
    public const int MaxActiveMonstersSmall = 24;
    public const int MaxActiveMonstersMedium = 34;
    public const int MaxActiveMonstersLarge = 44;
    public const float MinMonsterSpawnSeparationMeters = 1.25f;
    public const float MagicPackCampaignBaseRate = 0.15f;
    public const float MagicPackDungeonBaseRate = 0.21f;
    public const float MagicPackEndgameBaseRate = 0.26f;
    public const float MagicPackMaxRate = 0.42f;
    public const float RareMonsterCampaignBaseRate = 0.05f;
    public const float RareMonsterDungeonBaseRate = 0.09f;
    public const float RareMonsterEndgameBaseRate = 0.12f;
    public const float RareMonsterMaxRate = 0.25f;
    public const float MagicMonsterHpMultiplier = 1.45f;
    public const float MagicMonsterDamageMultiplier = 1.15f;
    public const float MagicMonsterXpMultiplier = 1.65f;
    public const float MagicMonsterLootMultiplier = 1.45f;
    public const float RareMonsterHpMultiplier = 2.15f;
    public const float RareMonsterDamageMultiplier = 1.30f;
    public const float RareMonsterXpMultiplier = 2.75f;
    public const float RareMonsterLootMultiplier = 2.40f;
    public const int MaxLevel = 80;
    public const int BaseHealth = 100;
    public const int BaseMana = 50;
    public const int HealthPerLevel = 4;
    public const int ManaPerLevel = 2;
    public const int AttributesPerLevel = 3;
    public const int MaxBonusPassivePoints = 20;
    public const int BaseAccuracy = 100;
    public const int AccuracyPerLevel = 5;

    public const int DoTTicksPerSecond = 60;
    public const double FixedTickDelta = 1.0 / DoTTicksPerSecond;
    public const int MaxDoTPerTarget = 20;
    public const int MaxDoTsTotal = 100;

    public const int MaxEventsPerTick = 1000;
    public const int MaxTriggerDepth = 10;
    public const double SelfTriggerCooldownSeconds = 0.1;

    public const float BaseCritMultiplier = 2.0f;
    public const float PlayerResistanceMin = -50f;
    public const float PlayerResistanceMax = 50f;
    public const float EnemyResistanceMin = -50f;
    public const float EnemyResistanceMax = 75f;
    public const float PhysicalPenetrationMax = 50f;
    public const float ElementalPenetrationMax = 75f;
    public const float MaxBlockChance = 75f;
    public const float MaxBlockEffectiveness = 75f;
    public const float MaxArmourPhysicalReduction = 0.75f;
    public const float ArmourBaseConstant = 100f;
    public const float ArmourPerLevelConstant = 15f;
    public const float ReferenceEnemyEvasionPerLevel = 8f;
    public const float DoTMultiplierMin = 0f;
    public const float DoTMultiplierMax = 1.0f;
    public const float DexCritChanceBonusCap = 30f;

    public const float CombatTimeoutSeconds = 4.0f;
    public const float InCombatHealthRegenFraction = 0.005f;
    public const float InCombatManaRegenFraction = 0.030f;
    public const float OutOfCombatHealthRegenFraction = 0.060f;
    public const float OutOfCombatManaRegenFraction = 0.100f;
    public const float OutOfCombatEnergyShieldDelaySeconds = 2.0f;
    public const float OutOfCombatEnergyShieldRechargeFraction = 0.33333334f;

    public const float CastInterruptRecoverySeconds = 0.5f;

    public const float NormalLeashRadiusMeters = 18.0f;
    public const float EliteLeashRadiusMeters = 22.0f;
    public const float NormalMaxChaseDistanceMeters = 18.0f;
    public const float EliteMaxChaseDistanceMeters = 22.0f;
    public const float NormalDisengageSeconds = 2.5f;
    public const float EliteDisengageSeconds = 3.5f;
    public const float NormalNoLosLeashSeconds = 4.5f;
    public const float EliteNoLosLeashSeconds = 6.0f;
    public const float MonsterChaseStuckSeconds = 1.2f;
    public const float MonsterReturnSpeedMultiplier = 1.6f;
    public const float MonsterMinReturnSpeedMeters = 4.5f;
    public const float MonsterReturnStuckSnapSeconds = 1.5f;
    public const float MonsterReturnMaxSeconds = 8.0f;
    public const float MonsterReAggroGraceSeconds = 1.5f;
    public const float BossArenaResetSeconds = 5.0f;

    public const float PixelsPerMeter = 64f;
    public const float BasePlayerMoveSpeedMeters = 4.0f;
    public const float PlayerCollisionRadiusMeters = 0.34f;
    public const float GroundLootClickRadiusMeters = 2.0f;
    public const float GroundLootPickupRangeMeters = 3.5f;
    public const float AutoPickupRangeMeters = 3.2f;
    public const float WorldInteractRangeMeters = 3.0f;
    public const float MaxEffectiveAoeMeters = 10.0f;
    public const int MaxEffectiveProjectileCount = 9;
    public const int MaxEffectivePierceCount = 8;
    public const float DefaultSkillLineWidthMeters = 1.6f;

    public const int InventoryWidth = 12;
    public const int InventoryHeight = 8;
    public const int MaxSkillSockets = 3;
    public const int MaxSkillBarSlots = 8;
    public const int MaxMapModifiers = 5;

    public const uint SaveMagicHi = 0x47505241; // "ARPG"
    public const uint SaveMagicLo = 0x45564153; // "SAVE"
    public const uint CurrentSaveFormatVersion = 1;
}

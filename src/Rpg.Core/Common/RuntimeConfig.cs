namespace Rpg.Core.Common;

/// <summary>
/// Canonical framework constants documented in 00, 03, 11, 12, 14, 15, and 22.
/// No tunable magic numbers should exist outside this configuration object (`24` N-6).
/// </summary>
public static class RuntimeConfig
{
    public const int MaxLevel = 80;
    public const int BaseHealth = 100;
    public const int BaseMana = 50;
    public const int HealthPerLevel = 4;
    public const int ManaPerLevel = 2;
    public const int AttributesPerLevel = 3;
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

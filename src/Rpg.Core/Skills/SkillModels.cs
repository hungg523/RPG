using System.Numerics;
using Rpg.Core.Items;
using Rpg.Core.Modifiers;
using Rpg.Core.Stats;

namespace Rpg.Core.Skills;

public enum SkillTargeting
{
    SingleTarget,
    Area,
    Projectile,
    AoECircle,
    Line,
    Cone
}

public enum EffectKind
{
    Damage,
    ApplyStatus,
    RemoveStatus,
    Heal,
    GrantResource,
    Summon,
    Move,
    ModifyStat,
    PlayFeedback
}

public enum EffectTarget
{
    Self,
    EventTarget,
    Area
}

public sealed record SkillEffectDef
{
    public EffectKind Kind { get; init; }
    public EffectTarget Target { get; init; } = EffectTarget.EventTarget;
    public string StatusId { get; init; } = string.Empty;
    public DamageType DamageType { get; init; } = DamageType.Fire;
    public float Amount { get; init; }
    public float DurationSeconds { get; init; }
    public string MonsterId { get; init; } = string.Empty;
    public int Count { get; init; } = 1;
}

public sealed record SkillData
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public IReadOnlyList<string> Tags { get; init; } = [];
    public int RequiredLevel { get; init; } = 1;
    public int RequiredStrength { get; init; }
    public int RequiredDexterity { get; init; }
    public int RequiredIntelligence { get; init; }
    public float BaseDamage { get; init; }
    public float WeaponDamageMultiplier { get; init; }
    public DamageType DamageType { get; init; } = DamageType.Fire;
    public float ResourceCost { get; init; }
    public ResourceType ResourceType { get; init; } = ResourceType.Mana;
    public float Cooldown { get; init; }
    public float CastTime { get; init; }
    public SkillTargeting Targeting { get; init; } = SkillTargeting.SingleTarget;
    public float CastRangeMeters { get; init; }
    public float AreaOfEffect { get; init; } = 1.0f;
    public float ProjectileSpeed { get; init; }
    public int ProjectileCount { get; init; } = 1;
    public int PierceCount { get; init; }
    public float ConeAngleDegrees { get; init; } = 60f;
    public float LineWidth { get; init; } = 1.5f;
    public int MultihitCount { get; init; } = 1;
    public float MultihitInterval { get; init; }
    public string SummonId { get; init; } = string.Empty;
    public float SummonDuration { get; init; }
    public IReadOnlyList<SkillEffectDef> Effects { get; init; } = [];
    public IReadOnlyList<string> SupportedModifiers { get; init; } = [];
}

public sealed record SupportData
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public IReadOnlyList<string> RequiredTags { get; init; } = [];
    public IReadOnlyList<string> ExcludedTags { get; init; } = [];
    public IReadOnlyList<Modifier> Modifiers { get; init; } = [];
    public string ExecutionBehavior { get; init; } = "OnCast";
}

public sealed record SkillCompatibilityResult(bool IsCompatible, string FailureReason = "", string FailingTag = "");

public sealed class ComposedSkill
{
    public required SkillData BaseSkill { get; init; }
    public IReadOnlyList<SupportData> Supports { get; init; } = [];
    public IReadOnlyList<Modifier> CombinedModifiers { get; init; } = [];
    public float EffectiveResourceCost { get; init; }
    public float EffectiveCooldown { get; init; }
    public float EffectiveCastTime { get; init; }
    public float EffectiveAreaOfEffect { get; init; }
    public int EffectiveProjectileCount { get; init; } = 1;
    public int EffectivePierceCount { get; init; }
    public DamageType EffectiveDamageType { get; init; } = DamageType.Fire;
    public int AllocatedFishboneRanks { get; init; }
    public int ActiveGemSocketCount { get; init; }
    public float PreviewEstimatedDps { get; init; }
}

public sealed class SkillExecutionResult
{
    public bool Success { get; init; }
    public bool Interrupted { get; init; }
    public string FailureReason { get; init; } = string.Empty;
    public float ResourceSpent { get; init; }
    public float CooldownApplied { get; init; }
    public List<Combat.HitResult> Hits { get; } = [];
    public List<Guid> AffectedTargetIds { get; } = [];
    public List<string> SpawnedSummonIds { get; } = [];
}

public sealed record CastState
{
    public required SkillData Skill { get; init; }
    public IReadOnlyList<SupportData> Supports { get; init; } = [];
    public FishboneSkillTree? FishboneTree { get; init; }
    public IReadOnlyList<ItemComponentData>? SocketedGems { get; init; }
    public double StartedAt { get; init; }
    public double CompletesAt { get; init; }
    public Vector2 TargetPosition { get; init; }
}

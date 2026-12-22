using Rpg.Core.Modifiers;
using Rpg.Core.Stats;

namespace Rpg.Core.Status;

public enum StatusCategory
{
    DamageOverTime,
    Buff,
    Debuff,
    CrowdControl
}

public enum StatusStackingRule
{
    Independent,
    HighestOnly,
    SingleRefresh
}

public sealed record StatusEffectDefinition
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public StatusCategory Category { get; init; }
    public DamageType DamageType { get; init; } = DamageType.Physical;
    public float BaseDps { get; init; }
    public float AilmentShare { get; init; }
    public float DurationSeconds { get; init; }
    public int TickPerSecond { get; init; } = 60;
    public StatusStackingRule Stacking { get; init; }
    public int MaxStacks { get; init; } = 1;
    public IReadOnlyList<Modifier> Modifiers { get; init; } = [];
    public bool IsHidden { get; init; }
    public float BossDurationMultiplier { get; init; } = 1.0f;
    public bool AppliesFreeze { get; init; }
    public bool AppliesStun { get; init; }
}

public sealed class ActiveStatusInstance
{
    public Guid InstanceId { get; init; } = Guid.NewGuid();
    public string StatusId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public StatusCategory Category { get; init; }
    public StatusStackingRule Stacking { get; init; }
    public DamageType DamageType { get; init; }
    public Guid SourceId { get; init; }
    public Guid TargetId { get; init; }
    public float SnapshottedDps { get; set; }
    public double AppliedAtSeconds { get; init; }
    public float DurationSeconds { get; init; }
    public float RemainingSeconds { get; set; }
    public IReadOnlyList<Modifier> Modifiers { get; init; } = [];
    public bool AppliesFreeze { get; init; }
    public bool AppliesStun { get; init; }
}

using Rpg.Core.Stats;

namespace Rpg.Core.Modifiers;

/// <summary>
/// Single atomic modifier matching `05` §8.1 and `11` §1.2.
/// </summary>
public sealed record Modifier
{
    public string Id { get; init; } = string.Empty;
    public ModifierType Type { get; init; }
    public ModifierMode Mode { get; init; } = ModifierMode.Increased;
    public string AppliesTo { get; init; } = "All";
    public float Value { get; init; }
    public int Priority { get; init; }
    public string Description { get; init; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;

namespace Rpg.Api.Data;

public sealed class LiveEventEntity
{
    public Guid Id { get; set; }
    [MaxLength(48)] public string Code { get; set; } = string.Empty;
    [MaxLength(120)] public string Title { get; set; } = string.Empty;
    [MaxLength(400)] public string Description { get; set; } = string.Empty;
    [MaxLength(32)] public string EventType { get; set; } = string.Empty;
    public float ModifierValue { get; set; }
    public bool IsActive { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public Guid CreatedByUserId { get; set; }
}

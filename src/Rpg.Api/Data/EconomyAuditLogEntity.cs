using System.ComponentModel.DataAnnotations;

namespace Rpg.Api.Data;

public sealed class EconomyAuditLogEntity
{
    public Guid Id { get; set; }
    [MaxLength(32)]
    public string ActionType { get; set; } = string.Empty;
    public Guid ActorUserId { get; set; }
    public Guid? CounterpartyUserId { get; set; }
    public Guid? CharacterId { get; set; }
    public Guid? ItemInstanceId { get; set; }
    [MaxLength(120)]
    public string ItemDisplayName { get; set; } = string.Empty;
    [MaxLength(32)]
    public string? OrbType { get; set; }
    public int OrbDelta { get; set; }
    public Guid? ReferenceId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}

public sealed record EconomyAuditLogDto(
    Guid Id,
    string ActionType,
    Guid ActorUserId,
    Guid? CounterpartyUserId,
    Guid? CharacterId,
    Guid? ItemInstanceId,
    string ItemDisplayName,
    string? OrbType,
    int OrbDelta,
    Guid? ReferenceId,
    DateTimeOffset CreatedAtUtc);

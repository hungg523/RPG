using Rpg.Application.Contracts;

namespace Rpg.Api.Services;

/// <summary>
/// Thread-safe runtime gate controlling whether the API accepts non-admin player traffic
/// (Online vs Maintenance mode) with audit metadata.
/// </summary>
public sealed class ServerLifecycleState
{
    private readonly object _gate = new();
    private bool _isAcceptingPlayers = true;
    private string? _reason;
    private DateTimeOffset? _updatedAtUtc;
    private string? _updatedBy;

    public bool IsAcceptingPlayers
    {
        get { lock (_gate) return _isAcceptingPlayers; }
    }

    public string? MaintenanceReason
    {
        get { lock (_gate) return _reason; }
    }

    public ServerStatusDto GetSnapshot(int activeInstances)
    {
        lock (_gate)
        {
            return new ServerStatusDto(
                _isAcceptingPlayers,
                _isAcceptingPlayers ? "Online" : "Maintenance",
                _reason,
                _updatedAtUtc,
                _updatedBy,
                activeInstances);
        }
    }

    public ServerStatusDto SetState(bool isAcceptingPlayers, string? reason, string? updatedBy, int activeInstances)
    {
        string? normalizedReason = isAcceptingPlayers || string.IsNullOrWhiteSpace(reason)
            ? null
            : reason.Trim();
        string? normalizedActor = string.IsNullOrWhiteSpace(updatedBy) ? null : updatedBy.Trim();

        lock (_gate)
        {
            _isAcceptingPlayers = isAcceptingPlayers;
            _reason = normalizedReason;
            _updatedBy = normalizedActor;
            _updatedAtUtc = DateTimeOffset.UtcNow;
            return new ServerStatusDto(
                _isAcceptingPlayers,
                _isAcceptingPlayers ? "Online" : "Maintenance",
                _reason,
                _updatedAtUtc,
                _updatedBy,
                activeInstances);
        }
    }
}

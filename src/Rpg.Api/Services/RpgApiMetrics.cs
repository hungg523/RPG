using System.Diagnostics.Metrics;

namespace Rpg.Api.Services;

/// <summary>Lightweight OpenTelemetry-compatible runtime metrics for Rpg.Api.</summary>
public sealed class RpgApiMetrics
{
    public const string MeterName = "Rpg.Api";
    private readonly Meter _meter = new(MeterName, "1.0.0");

    public Counter<long> WorldActionsCounter { get; }
    public Counter<long> CheckpointSavesCounter { get; }
    public Histogram<double> TickDurationMs { get; }

    public RpgApiMetrics(Func<int>? activeInstancesProvider = null)
    {
        WorldActionsCounter = _meter.CreateCounter<long>("rpg.world_actions", "actions", "Count of processed world/build mutations.");
        CheckpointSavesCounter = _meter.CreateCounter<long>("rpg.checkpoint_saves", "saves", "Count of persisted character checkpoints.");
        TickDurationMs = _meter.CreateHistogram<double>("rpg.actor_tick_ms", "ms", "Measured simulation tick duration in milliseconds.");
        if (activeInstancesProvider != null)
        {
            _meter.CreateObservableGauge("rpg.active_instances", activeInstancesProvider, "instances", "Currently active world instance actors.");
        }
    }
}

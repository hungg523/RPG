using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace Rpg.Api.Modules.WorldRuntime;

public sealed record HubGuardMetricsDto(long ActiveConnections, long RateLimitedCalls, long RejectedInvalidPayloads);

public sealed class GameHubGuardFilter : IHubFilter
{
    private sealed class Window { public readonly object Gate = new(); public readonly Queue<DateTimeOffset> Calls = new(); }
    private readonly ConcurrentDictionary<(string ConnectionId, string Bucket), Window> _windows = new();
    private long _activeConnections, _rateLimitedCalls, _rejectedInvalidPayloads;

    public HubGuardMetricsDto GetMetrics() => new(Math.Max(0, Interlocked.Read(ref _activeConnections)), Interlocked.Read(ref _rateLimitedCalls), Interlocked.Read(ref _rejectedInvalidPayloads));

    public Task OnConnectedAsync(Hub hub, Func<Hub, Task> next)
    {
        Interlocked.Increment(ref _activeConnections);
        return next(hub);
    }

    public async Task OnDisconnectedAsync(Hub hub, Exception? exception, Func<Hub, Exception?, Task> next)
    {
        long prev;
        do
        {
            prev = Interlocked.Read(ref _activeConnections);
            if (prev <= 0) break;
        } while (Interlocked.CompareExchange(ref _activeConnections, prev - 1, prev) != prev);
        var id = hub.Context.ConnectionId;
        foreach (var key in _windows.Keys.Where(k => k.ConnectionId == id)) _windows.TryRemove(key, out _);
        await next(hub, exception).ConfigureAwait(false);
    }

    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocationContext, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        foreach (var arg in invocationContext.HubMethodArguments)
        {
            if (arg is float f && (!float.IsFinite(f) || Math.Abs((double)f) > 10_000.0) || arg is double d && (!double.IsFinite(d) || Math.Abs(d) > 10_000.0))
            {
                Interlocked.Increment(ref _rejectedInvalidPayloads);
                throw new HubException("Invalid numeric payload.");
            }
        }

        string method = invocationContext.HubMethodName;
        (string bucket, int limit, TimeSpan window, bool silent, string error) = method switch
        {
            "MoveTo" or "ForceMove" => ("movement", 45, TimeSpan.FromSeconds(1), true, ""),
            "CastSkill" or "CastSkillWithOptions" or "QuickInteract" or "UseFlask" or "Respawn" => ("actions", 25, TimeSpan.FromSeconds(1), true, ""),
            "SendChat" => ("chat", 5, TimeSpan.FromSeconds(5), false, "Chat rate limit exceeded."),
            _ => ("default", 60, TimeSpan.FromSeconds(1), false, "Rate limit exceeded.")
        };
        var key = (invocationContext.Context.ConnectionId, bucket);
        var state = _windows.GetOrAdd(key, _ => new Window());
        var now = DateTimeOffset.UtcNow;
        bool exceeded;
        lock (state.Gate)
        {
            while (state.Calls.Count > 0 && now - state.Calls.Peek() >= window) state.Calls.Dequeue();
            exceeded = state.Calls.Count >= limit;
            if (!exceeded) state.Calls.Enqueue(now);
        }
        if (exceeded)
        {
            Interlocked.Increment(ref _rateLimitedCalls);
            if (silent) return null;
            throw new HubException(error);
        }
        return await next(invocationContext).ConfigureAwait(false);
    }
}

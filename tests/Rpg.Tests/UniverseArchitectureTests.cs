using Rpg.Application.Modules;
using Xunit;

namespace Rpg.Tests;

public sealed class UniverseArchitectureTests
{
    [Fact]
    public async Task PublishesToSubscribers()
    {
        var bus = new InProcessModuleEventBus();
        RpgDomainEvent? received = null;
        using var subscription = bus.Subscribe("sample", e => { received = e; return Task.CompletedTask; });
        var expected = new RpgDomainEvent("sample", "test", DateTimeOffset.UtcNow, "{}");
        await bus.PublishAsync(expected);
        Assert.Equal(expected, received);
    }

    [Fact]
    public async Task HandlerFailureDoesNotBlockSiblings()
    {
        var bus = new InProcessModuleEventBus();
        var called = false;
        using var first = bus.Subscribe("sample", _ => throw new InvalidOperationException());
        using var second = bus.Subscribe("sample", _ => { called = true; return Task.CompletedTask; });
        await bus.PublishAsync(new RpgDomainEvent("sample", "test", DateTimeOffset.UtcNow, "{}"));
        Assert.True(called);
    }

    [Fact]
    public async Task SubscriptionCanBeDisposed()
    {
        var bus = new InProcessModuleEventBus();
        var calls = 0;
        var subscription = bus.Subscribe("sample", _ => { calls++; return Task.CompletedTask; });
        subscription.Dispose(); subscription.Dispose();
        await bus.PublishAsync(new RpgDomainEvent("sample", "test", DateTimeOffset.UtcNow, "{}"));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void ApplicationContractsHaveNoInfrastructureImportsAndApiBoundariesAreRespected()
    {
        var root = FindRepositoryRoot();
        var contract = File.ReadAllText(Path.Combine(root, "src/Rpg.Application/Modules/UniverseContracts.cs"));
        Assert.DoesNotContain("Microsoft.AspNetCore", contract, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", contract, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SignalR", contract, StringComparison.OrdinalIgnoreCase);
        CheckBoundary(Path.Combine(root, "src/Rpg.Api/Modules/LiveEvents"), Path.Combine(root, "src/Rpg.Api/Modules/AdminOps"));
    }

    private static void CheckBoundary(string liveEvents, string adminOps)
    {
        if (Directory.Exists(liveEvents)) Assert.DoesNotContain(Directory.EnumerateFiles(liveEvents, "*.cs", SearchOption.AllDirectories), p => File.ReadAllText(p).Contains("Rpg.Api.Modules.AdminOps", StringComparison.Ordinal));
        if (Directory.Exists(adminOps)) Assert.DoesNotContain(Directory.EnumerateFiles(adminOps, "*.cs", SearchOption.AllDirectories), p => File.ReadAllText(p).Contains("Rpg.Api.Modules.LiveEvents", StringComparison.Ordinal));
    }

    private static string FindRepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "src/Rpg.Application/Rpg.Application.csproj"))) return dir.FullName;
        throw new DirectoryNotFoundException("Repository root was not found.");
    }
}

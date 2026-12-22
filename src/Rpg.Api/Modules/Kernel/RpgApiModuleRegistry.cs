using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Rpg.Api.Modules.Kernel;

public interface IRpgApiModule
{
    string ModuleId { get; }
    string Version { get; }
    int Order { get; }
    IReadOnlyList<string> OwnedTablePrefixes { get; }
    IReadOnlyList<string> Dependencies { get; }
    void RegisterServices(IServiceCollection services, IConfiguration configuration);
    void MapEndpoints(IEndpointRouteBuilder app);
}

public sealed class RpgApiModuleRegistry
{
    public IReadOnlyList<IRpgApiModule> OrderedModules { get; }

    public RpgApiModuleRegistry(IEnumerable<IRpgApiModule> modules, IEnumerable<string>? disabledModuleIds = null)
    {
        var disabled = new HashSet<string>(disabledModuleIds ?? [], StringComparer.OrdinalIgnoreCase);
        var enabled = modules.Where(m => !disabled.Contains(m.ModuleId)).ToArray();
        if (enabled.Any(m => string.IsNullOrWhiteSpace(m.ModuleId)) || enabled.Select(m => m.ModuleId).Distinct(StringComparer.OrdinalIgnoreCase).Count() != enabled.Length)
            throw new InvalidOperationException("Enabled API modules must have non-empty, unique module IDs.");
        var prefixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var prefix in enabled.SelectMany(m => m.OwnedTablePrefixes))
            if (string.IsNullOrWhiteSpace(prefix) || !prefixes.Add(prefix)) throw new InvalidOperationException($"Duplicate or empty table prefix: '{prefix}'.");
        var byId = enabled.ToDictionary(m => m.ModuleId, StringComparer.OrdinalIgnoreCase);
        foreach (var module in enabled)
            foreach (var dependency in module.Dependencies)
                if (!byId.ContainsKey(dependency)) throw new InvalidOperationException($"Module '{module.ModuleId}' requires unavailable module '{dependency}'.");

        var pending = enabled.ToDictionary(m => m.ModuleId, m => new HashSet<string>(m.Dependencies, StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
        var ordered = new List<IRpgApiModule>();
        while (pending.Count > 0)
        {
            var next = enabled.Where(m => pending.ContainsKey(m.ModuleId) && !pending[m.ModuleId].Any()).OrderBy(m => m.Order).ThenBy(m => m.ModuleId, StringComparer.Ordinal).FirstOrDefault();
            if (next is null) throw new InvalidOperationException("API module dependency cycle detected.");
            ordered.Add(next);
            pending.Remove(next.ModuleId);
            foreach (var deps in pending.Values) deps.Remove(next.ModuleId);
        }
        OrderedModules = ordered;
    }

    public void RegisterAll(IServiceCollection services, IConfiguration configuration)
    { foreach (var module in OrderedModules) module.RegisterServices(services, configuration); }
    public void MapAll(IEndpointRouteBuilder app)
    { foreach (var module in OrderedModules) module.MapEndpoints(app); }
}

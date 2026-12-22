using Rpg.Content;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.World;

namespace Rpg.Api.Endpoints;

public static class CatalogEndpoints
{
    public static RouteGroupBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1")
            .WithTags("Catalog")
            .RequireRateLimiting("api");

        group.MapGet("/catalog", (ContentRegistry catalog, HttpResponse response) =>
        {
            response.Headers.CacheControl = "public, max-age=300";

            var maps = catalog.Maps.Values
                .Concat(catalog.CoreMapExtensions.Values)
                .GroupBy(m => m.Id, StringComparer.Ordinal)
                .Select(g => g.First())
                .OrderBy(m => m.Id, StringComparer.Ordinal)
                .Select(m => new
                {
                    m.Id,
                    Name = Loc.Key(m.Name),
                    NameKey = m.Name,
                    Kind = m.Kind.ToString(),
                    m.RecommendedLevel,
                    m.Tileset,
                    Layout = m.Layout.ToString(),
                    m.BossId,
                    Exits = m.Exits.Select(e => e.ToAreaId).ToList()
                })
                .ToList();

            var skills = catalog.Skills.Values
                .OrderBy(s => s.Id, StringComparer.Ordinal)
                .Select(s => new
                {
                    s.Id,
                    Name = Loc.Key(s.Name),
                    Description = Loc.Key(s.Description),
                    DamageType = s.DamageType.ToString(),
                    s.ResourceCost,
                    s.Cooldown,
                    s.AreaOfEffect,
                    s.Tags,
                    s.RequiredLevel
                })
                .ToList();

            var supports = catalog.Supports.Values
                .OrderBy(s => s.Id, StringComparer.Ordinal)
                .Select(s => new
                {
                    s.Id,
                    Name = Loc.Key(s.Name),
                    s.RequiredTags,
                    s.ExcludedTags
                })
                .ToList();

            var passives = catalog.PassiveNodes.Values
                .OrderBy(p => p.Id, StringComparer.Ordinal)
                .Select(p => new
                {
                    p.Id,
                    Name = Loc.Key(p.Name),
                    Description = Loc.Key(p.Description),
                    p.Branch,
                    Prerequisite = p.Prerequisite.ToString(),
                    p.PrerequisiteNodeId,
                    p.AlternativeNodes,
                    p.IsKeystone,
                    p.UiX,
                    p.UiY
                })
                .ToList();

            var fishbone = catalog.FishboneNodes.Values
                .OrderBy(f => f.CoreSkillId, StringComparer.Ordinal)
                .ThenBy(f => f.ColumnIndex)
                .Select(f => new
                {
                    f.Id,
                    f.CoreSkillId,
                    Name = Loc.Key(f.Name),
                    Description = Loc.Key(f.Description),
                    Lane = f.Lane.ToString(),
                    f.ColumnIndex,
                    f.ParentNodeId,
                    f.ExclusiveWithNodeId,
                    f.MaxRank,
                    f.AddedProjectilesPerRank,
                    f.AddedPiercePerRank,
                    f.AreaRadiusBonusPerRank,
                    f.CooldownReductionPerRank,
                    ConvertedDamageType = f.ConvertedDamageType?.ToString()
                })
                .ToList();

            var components = catalog.Components.Values
                .OrderBy(c => c.Id, StringComparer.Ordinal)
                .Select(c => new
                {
                    c.Id,
                    Name = Loc.Key(c.Name),
                    ApplicableSlots = c.ApplicableSlots.Select(s => s.ToString()).ToList(),
                    c.Description,
                    c.TargetCoreSkillIds
                })
                .ToList();

            var currencies = Enum.GetNames<CurrencyOrbType>();

            return Results.Ok(new
            {
                catalog.SchemaVersion,
                catalog.ContentVersion,
                Skills = skills,
                Supports = supports,
                PassiveNodes = passives,
                FishboneNodes = fishbone,
                Maps = maps,
                Components = components,
                Currencies = currencies,
                CanonicalCurrencies = FlameCrystalEconomy.All.Select(c => new { c.Id, c.DisplayName, c.SubunitValue, c.IsPrimaryTradeUnit }).ToList(),
                Npcs = catalog.Npcs.Count > 0 ? catalog.Npcs.Values.OrderBy(n => n.Id, StringComparer.Ordinal).ToList() : NpcCatalog.DefaultNpcs,
                Quests = catalog.Quests.Values.OrderBy(q => q.Id, StringComparer.Ordinal).Select(q => new { q.Id, q.ActId, Category = q.Category.ToString(), Title = Loc.Key(q.TitleKey), q.GiverNpcId, q.TurnInNpcId }).ToList()
            });
        });

        group.MapGet("/npcs", (ContentRegistry catalog, string? areaId, HttpResponse response) =>
        {
            response.Headers.CacheControl = "public, max-age=300";
            IReadOnlyList<NpcDefinition> source = catalog.Npcs.Count > 0
                ? catalog.Npcs.Values.OrderBy(n => n.Id, StringComparer.Ordinal).ToList()
                : NpcCatalog.DefaultNpcs;
            if (string.IsNullOrWhiteSpace(areaId)) return Results.Ok(source);
            return Results.Ok(source.Where(n => n.AreaId.Equals(areaId.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray());
        });

        group.MapGet("/locale/{lang}", (string lang, HttpResponse response) =>
        {
            string normalized = (lang ?? "en").Trim().ToLowerInvariant();
            if (normalized is not ("en" or "vi")) normalized = "en";
            response.Headers.CacheControl = "public, max-age=300";
            return Results.Ok(new
            {
                Locale = normalized,
                Entries = Loc.SnapshotLocale(normalized)
            });
        });

        return group;
    }
}

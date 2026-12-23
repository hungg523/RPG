using System.Numerics;

namespace Rpg.Core.World;

/// <summary>
/// Deterministically placed biome decoration on a generated map instance.
/// Blocking props (<see cref="BlocksMovement"/> with a positive <see cref="CollisionRadius"/>) reject actor footprints.
/// </summary>
public sealed record MapPropObject(
    string Id,
    string PropType,
    Vector2 Position,
    float Scale = 1.0f,
    bool BlocksMovement = false,
    float CollisionRadius = 0f,
    string Variant = "");

/// <summary>Placement rules for one biome prop type.</summary>
public sealed record BiomePropDescriptor(
    string PropType,
    float MinScale,
    float MaxScale,
    bool BlocksMovement,
    float CollisionRadius,
    int Weight,
    bool PreferPerimeter);

/// <summary>
/// Static catalog of biome prop descriptors keyed by map tileset. Unknown tilesets fall back to <c>fields</c>.
/// </summary>
public static class MapBiomePropCatalog
{
    public const string PROP_DEAD_TREE = "PROP_DEAD_TREE";
    public const string PROP_ASH_BOULDER = "PROP_ASH_BOULDER";
    public const string PROP_RUIN_PILLAR = "PROP_RUIN_PILLAR";
    public const string PROP_BURNT_WAGON = "PROP_BURNT_WAGON";
    public const string PROP_EMBER_BRAZIER = "PROP_EMBER_BRAZIER";
    public const string PROP_CRATER_SHARD = "PROP_CRATER_SHARD";
    public const string PROP_CRYPT_PILLAR = "PROP_CRYPT_PILLAR";
    public const string PROP_SARCOPHAGUS = "PROP_SARCOPHAGUS";
    public const string PROP_BONE_PILE = "PROP_BONE_PILE";
    public const string PROP_IRON_BRAZIER = "PROP_IRON_BRAZIER";
    public const string PROP_FLOODED_STATUE = "PROP_FLOODED_STATUE";
    public const string PROP_WAR_BANNER = "PROP_WAR_BANNER";
    public const string PROP_SPEAR_RACK = "PROP_SPEAR_RACK";
    public const string PROP_FORTRESS_PILLAR = "PROP_FORTRESS_PILLAR";
    public const string PROP_WARD_PYLON = "PROP_WARD_PYLON";
    public const string PROP_OBSIDIAN_SPIRE = "PROP_OBSIDIAN_SPIRE";
    public const string PROP_SANCTUARY_LANTERN = "PROP_SANCTUARY_LANTERN";
    public const string PROP_SUPPLY_CRATES = "PROP_SUPPLY_CRATES";
    public const string PropDeadTree = "PROP_DEAD_TREE";
    public const string PropAshBoulder = "PROP_ASH_BOULDER";
    public const string PropRuinPillar = "PROP_RUIN_PILLAR";
    public const string PropBurntWagon = "PROP_BURNT_WAGON";
    public const string PropEmberBrazier = "PROP_EMBER_BRAZIER";
    public const string PropCraterShard = "PROP_CRATER_SHARD";
    public const string PropCryptPillar = "PROP_CRYPT_PILLAR";
    public const string PropSarcophagus = "PROP_SARCOPHAGUS";
    public const string PropBonePile = "PROP_BONE_PILE";
    public const string PropIronBrazier = "PROP_IRON_BRAZIER";
    public const string PropFloodedStatue = "PROP_FLOODED_STATUE";
    public const string PropWarBanner = "PROP_WAR_BANNER";
    public const string PropSpearRack = "PROP_SPEAR_RACK";
    public const string PropFortressPillar = "PROP_FORTRESS_PILLAR";
    public const string PropWardPylon = "PROP_WARD_PYLON";
    public const string PropObsidianSpire = "PROP_OBSIDIAN_SPIRE";
    public const string PropSanctuaryLantern = "PROP_SANCTUARY_LANTERN";
    public const string PropSupplyCrates = "PROP_SUPPLY_CRATES";

    public const string FallbackTileset = "fields";

    private static readonly IReadOnlyList<BiomePropDescriptor> Fields =
    [
        new(PropDeadTree, 0.9f, 1.3f, true, 0.6f, 4, true),
        new(PropAshBoulder, 0.8f, 1.4f, true, 0.7f, 4, false),
        new(PropRuinPillar, 1.0f, 1.2f, true, 0.5f, 3, false),
        new(PropBurntWagon, 1.0f, 1.1f, true, 0.9f, 2, true),
        new(PropEmberBrazier, 0.9f, 1.1f, false, 0f, 3, false),
        new(PropCraterShard, 0.7f, 1.2f, false, 0f, 3, false)
    ];

    private static readonly IReadOnlyList<BiomePropDescriptor> Crypt =
    [
        new(PropCryptPillar, 1.0f, 1.2f, true, 0.55f, 4, true),
        new(PropSarcophagus, 0.9f, 1.1f, true, 0.8f, 3, true),
        new(PropBonePile, 0.7f, 1.2f, false, 0f, 4, false),
        new(PropIronBrazier, 0.9f, 1.1f, false, 0f, 3, false),
        new(PropFloodedStatue, 1.0f, 1.3f, true, 0.7f, 2, false)
    ];

    private static readonly IReadOnlyList<BiomePropDescriptor> Keep =
    [
        new(PropWarBanner, 1.0f, 1.2f, false, 0f, 3, true),
        new(PropSpearRack, 0.9f, 1.1f, true, 0.6f, 3, true),
        new(PropFortressPillar, 1.0f, 1.3f, true, 0.6f, 4, false),
        new(PropWardPylon, 0.9f, 1.1f, true, 0.5f, 2, false),
        new(PropIronBrazier, 0.9f, 1.1f, false, 0f, 3, false)
    ];

    private static readonly IReadOnlyList<BiomePropDescriptor> Caldera =
    [
        new(PropObsidianSpire, 1.0f, 1.4f, true, 0.6f, 4, true),
        new(PropEmberBrazier, 0.9f, 1.1f, false, 0f, 3, false),
        new(PropCraterShard, 0.7f, 1.2f, false, 0f, 4, false),
        new(PropAshBoulder, 0.8f, 1.4f, true, 0.7f, 3, false),
        new(PropRuinPillar, 1.0f, 1.2f, true, 0.5f, 2, true)
    ];

    private static readonly IReadOnlyList<BiomePropDescriptor> Hub =
    [
        new(PropSanctuaryLantern, 0.9f, 1.1f, true, 0.3f, 3, true),
        new(PropSupplyCrates, 0.9f, 1.2f, true, 0.6f, 2, true),
        new(PropWarBanner, 1.0f, 1.2f, false, 0f, 2, true)
    ];

    /// <summary>Returns the prop descriptors for <paramref name="tileset"/>, falling back to <c>fields</c>.</summary>
    public static IReadOnlyList<BiomePropDescriptor> GetDescriptors(string? tileset)
        => tileset switch
        {
            "fields" => Fields,
            "crypt" => Crypt,
            "keep" => Keep,
            "caldera" => Caldera,
            "hub" => Hub,
            _ => Fields
        };

    /// <summary>Resolves a descriptor by prop type within a tileset, or null when the type is not part of that biome.</summary>
    public static BiomePropDescriptor? FindDescriptor(string? tileset, string propType)
    {
        foreach (var d in GetDescriptors(tileset))
        {
            if (string.Equals(d.PropType, propType, StringComparison.Ordinal)) return d;
        }
        return null;
    }
}

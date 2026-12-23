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

/// <summary>Curated scene set-piece cluster stamped onto a generated map (pad, thematic props, breakables).</summary>
public sealed record MapSceneStamp(
    string Id,
    string SceneKind,
    Vector2 Center,
    float RadiusMeters,
    string BiomeProfile,
    string Label,
    bool HasAmbush = false);

/// <summary>Destructible world object (crate, urn, bone pile, glass cluster). Never blocks movement.</summary>
public sealed class MapBreakableObject
{
    public string Id { get; init; } = "";
    public string BreakableType { get; init; } = "";
    public Vector2 Position { get; init; }
    public bool IsBroken { get; set; }
    public float HitRadius { get; init; } = 1.15f;
}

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

    // Frost biome
    public const string PROP_ICE_SPIRE = "PROP_ICE_SPIRE";
    public const string PROP_FROZEN_SHARD = "PROP_FROZEN_SHARD";
    public const string PROP_CRACKED_ICE_PILLAR = "PROP_CRACKED_ICE_PILLAR";
    public const string PROP_FROST_BRAZIER = "PROP_FROST_BRAZIER";
    public const string PropIceSpire = "PROP_ICE_SPIRE";
    public const string PropFrozenShard = "PROP_FROZEN_SHARD";
    public const string PropCrackedIcePillar = "PROP_CRACKED_ICE_PILLAR";
    public const string PropFrostBrazier = "PROP_FROST_BRAZIER";

    // Fen biome
    public const string PROP_MIRE_TREE = "PROP_MIRE_TREE";
    public const string PROP_ACID_VENT = "PROP_ACID_VENT";
    public const string PROP_MOSS_MONOLITH = "PROP_MOSS_MONOLITH";
    public const string PROP_REED_CLUSTER = "PROP_REED_CLUSTER";
    public const string PropMireTree = "PROP_MIRE_TREE";
    public const string PropAcidVent = "PROP_ACID_VENT";
    public const string PropMossMonolith = "PROP_MOSS_MONOLITH";
    public const string PropReedCluster = "PROP_REED_CLUSTER";

    // Chasm biome
    public const string PROP_BASALT_ARCH = "PROP_BASALT_ARCH";
    public const string PROP_CHASM_CRYSTAL = "PROP_CHASM_CRYSTAL";
    public const string PROP_DEEP_OBELISK = "PROP_DEEP_OBELISK";
    public const string PropBasaltArch = "PROP_BASALT_ARCH";
    public const string PropChasmCrystal = "PROP_CHASM_CRYSTAL";
    public const string PropDeepObelisk = "PROP_DEEP_OBELISK";

    // Road / pass dressing
    public const string PROP_MILESTONE_STONE = "PROP_MILESTONE_STONE";
    public const string PROP_BARRICADE = "PROP_BARRICADE";
    public const string PropMilestoneStone = "PROP_MILESTONE_STONE";
    public const string PropBarricade = "PROP_BARRICADE";

    // Breakable object types (not props; see MapBreakableObject)
    public const string BREAK_CRATE = "BREAK_CRATE";
    public const string BREAK_URN = "BREAK_URN";
    public const string BREAK_BONE_CAIRN = "BREAK_BONE_CAIRN";
    public const string BREAK_GLASS_CLUSTER = "BREAK_GLASS_CLUSTER";
    public const string BreakCrate = "BREAK_CRATE";
    public const string BreakUrn = "BREAK_URN";
    public const string BreakBoneCairn = "BREAK_BONE_CAIRN";
    public const string BreakGlassCluster = "BREAK_GLASS_CLUSTER";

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

    private static readonly IReadOnlyList<BiomePropDescriptor> Frost =
    [
        new(PropIceSpire, 1.0f, 1.4f, true, 0.6f, 4, true),
        new(PropCrackedIcePillar, 1.0f, 1.2f, true, 0.55f, 3, false),
        new(PropFrozenShard, 0.7f, 1.2f, false, 0f, 4, false),
        new(PropFrostBrazier, 0.9f, 1.1f, false, 0f, 3, false),
        new(PropBonePile, 0.7f, 1.1f, false, 0f, 2, false)
    ];

    private static readonly IReadOnlyList<BiomePropDescriptor> Fen =
    [
        new(PropMireTree, 0.9f, 1.3f, true, 0.6f, 4, true),
        new(PropMossMonolith, 1.0f, 1.3f, true, 0.65f, 3, false),
        new(PropAcidVent, 0.8f, 1.1f, false, 0f, 3, false),
        new(PropReedCluster, 0.8f, 1.3f, false, 0f, 4, true),
        new(PropFloodedStatue, 1.0f, 1.2f, true, 0.7f, 2, false)
    ];

    private static readonly IReadOnlyList<BiomePropDescriptor> Chasm =
    [
        new(PropBasaltArch, 1.0f, 1.3f, true, 0.8f, 3, true),
        new(PropDeepObelisk, 1.0f, 1.3f, true, 0.55f, 3, false),
        new(PropChasmCrystal, 0.7f, 1.2f, false, 0f, 4, false),
        new(PropIronBrazier, 0.9f, 1.1f, false, 0f, 3, false),
        new(PropCryptPillar, 1.0f, 1.2f, true, 0.55f, 2, true)
    ];

    private static readonly IReadOnlyList<BiomePropDescriptor> GlassMarch =
    [
        new(PropCraterShard, 0.7f, 1.3f, false, 0f, 4, false),
        new(PropRuinPillar, 1.0f, 1.2f, true, 0.5f, 3, false),
        new(PropAshBoulder, 0.8f, 1.4f, true, 0.7f, 3, false),
        new(PropMilestoneStone, 0.9f, 1.1f, false, 0f, 3, true),
        new(PropBurntWagon, 1.0f, 1.1f, true, 0.9f, 2, true),
        new(PropEmberBrazier, 0.9f, 1.1f, false, 0f, 2, false)
    ];

    private static readonly IReadOnlyList<BiomePropDescriptor> SpearPass =
    [
        new(PropSpearRack, 0.9f, 1.1f, true, 0.6f, 3, true),
        new(PropBarricade, 0.9f, 1.2f, true, 0.7f, 3, true),
        new(PropFortressPillar, 1.0f, 1.3f, true, 0.6f, 3, false),
        new(PropWarBanner, 1.0f, 1.2f, false, 0f, 3, true),
        new(PropMilestoneStone, 0.9f, 1.1f, false, 0f, 2, false),
        new(PropIronBrazier, 0.9f, 1.1f, false, 0f, 2, false)
    ];

    private static readonly string[] BreakablesFields = [BreakCrate, BreakUrn, BreakCrate];
    private static readonly string[] BreakablesCrypt = [BreakUrn, BreakBoneCairn, BreakUrn];
    private static readonly string[] BreakablesKeep = [BreakCrate, BreakCrate, BreakUrn];
    private static readonly string[] BreakablesCaldera = [BreakGlassCluster, BreakCrate, BreakGlassCluster];
    private static readonly string[] BreakablesFrost = [BreakGlassCluster, BreakUrn, BreakBoneCairn];
    private static readonly string[] BreakablesFen = [BreakUrn, BreakBoneCairn, BreakCrate];
    private static readonly string[] BreakablesChasm = [BreakGlassCluster, BreakBoneCairn, BreakUrn];
    private static readonly string[] BreakablesGlassMarch = [BreakGlassCluster, BreakCrate, BreakUrn];
    private static readonly string[] BreakablesSpearPass = [BreakCrate, BreakCrate, BreakBoneCairn];

    /// <summary>
    /// Resolves the area-specific biome profile. Dedicated areas override the tileset; everything else maps by tileset,
    /// falling back to <c>fields</c>.
    /// </summary>
    public static string ResolveBiomeProfile(string? areaId, string? tileset)
        => areaId switch
        {
            "AR10" => "frost",
            "AR12" => "fen",
            "AR13" => "chasm",
            "AR05" or "AR14" => "glass_march",
            "AR08" or "AR11" => "spear_pass",
            _ => tileset switch
            {
                "fields" => "fields",
                "crypt" => "crypt",
                "keep" => "keep",
                "caldera" => "caldera",
                "hub" => "hub",
                _ => FallbackTileset
            }
        };

    /// <summary>Returns the prop descriptors for the biome profile resolved from <paramref name="areaId"/> and <paramref name="tileset"/>.</summary>
    public static IReadOnlyList<BiomePropDescriptor> GetDescriptorsForArea(string? areaId, string? tileset)
        => GetDescriptorsForProfile(ResolveBiomeProfile(areaId, tileset));

    private static IReadOnlyList<BiomePropDescriptor> GetDescriptorsForProfile(string profile)
        => profile switch
        {
            "frost" => Frost,
            "fen" => Fen,
            "chasm" => Chasm,
            "glass_march" => GlassMarch,
            "spear_pass" => SpearPass,
            _ => GetDescriptors(profile)
        };

    /// <summary>Returns a biome-appropriate <c>BREAK_*</c> type for the <paramref name="index"/>-th breakable.</summary>
    public static string PickBreakableType(string biomeProfile, int index)
    {
        string[] pool = biomeProfile switch
        {
            "crypt" => BreakablesCrypt,
            "keep" => BreakablesKeep,
            "caldera" => BreakablesCaldera,
            "frost" => BreakablesFrost,
            "fen" => BreakablesFen,
            "chasm" => BreakablesChasm,
            "glass_march" => BreakablesGlassMarch,
            "spear_pass" => BreakablesSpearPass,
            _ => BreakablesFields
        };
        int i = index % pool.Length;
        return pool[i < 0 ? i + pool.Length : i];
    }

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

using System.Numerics;
using Rpg.Core.Common;
using Rpg.Core.World;

namespace Rpg.Content;

internal static partial class SliceCatalogItemsAndWorld
{
    public static void PopulateCoreMaps(ContentRegistry reg)
    {
        AddCoreMap(reg, "AR04", "Hearthfall Sanctuary", MapKind.Campaign, 1, "hub", MapLayoutKey.Hub,
            MapSizePreset.Small, 0, "LTT_AR01", "LOT_AR01", false, 0, false, null, 1,
            [new MapExitDef("AR02"), new MapExitDef("AR05"), new MapExitDef("AR01"), new MapExitDef("AR03")],
            [], [new Vector2(0, 0)], "vig.ar04", "motif.lamps");

        AddCoreMap(reg, "AR05", "The Glass March", MapKind.Campaign, 4, "fields", MapLayoutKey.Linear,
            MapSizePreset.Medium, 40, "LTT_AR01", "LOT_AR01", false, 0, false, null, 1,
            [new MapExitDef("AR06")],
            [new Vector2(14, 0), new Vector2(26, 3), new Vector2(38, -2)],
            [new Vector2(0, 0), new Vector2(24, 0)], "vig.ar05", "motif.ash");

        AddCoreMap(reg, "AR06", "Cinderwatch Bastion", MapKind.Campaign, 6, "caldera", MapLayoutKey.ArenaSingle,
            MapSizePreset.Medium, 50, "LTT_AR02", "LOT_AR02", false, 0, false, "B02", 1,
            [new MapExitDef("AR04", ExitGateType.BossAlive)],
            [new Vector2(14, 0), new Vector2(28, 4), new Vector2(44, 0)],
            [new Vector2(0, 0), new Vector2(32, 0)], "vig.ar06", "motif.ash");

        AddCoreMap(reg, "AR07", "Drowned Ossuary", MapKind.Dungeon, 12, "crypt", MapLayoutKey.Rooms,
            MapSizePreset.Medium, 65, "LTT_AR02", "LOT_AR02", true, 5, false, "B03", 1,
            [new MapExitDef("AR08", ExitGateType.BossAlive)],
            [new Vector2(14, 2), new Vector2(28, -5), new Vector2(42, 4), new Vector2(52, 0)],
            [new Vector2(0, 0), new Vector2(34, 0)], "vig.ar07", "motif.rosters");

        AddCoreMap(reg, "AR08", "Pass of Spears", MapKind.Campaign, 16, "keep", MapLayoutKey.Linear,
            MapSizePreset.Medium, 70, "LTT_AR03", "LOT_AR03", true, 5, false, null, 1,
            [new MapExitDef("AR03")],
            [new Vector2(14, 0), new Vector2(28, 5), new Vector2(40, -4), new Vector2(50, 0)],
            [new Vector2(0, 0), new Vector2(34, 0)], "vig.ar08", "motif.gates");

        AddCoreMap(reg, "AR09", "Slag Choir Crater", MapKind.EndgameMap, 20, "caldera", MapLayoutKey.ArenaSingle,
            MapSizePreset.Large, 80, "LTT_AR03", "LOT_AR03", true, 5, true, "B04", 20,
            [new MapExitDef("AR04", ExitGateType.BossAlive)],
            [new Vector2(14, 0), new Vector2(28, 5), new Vector2(46, 0)],
            [new Vector2(0, 0), new Vector2(32, 0)], "vig.ar09", "motif.ash");

        AddCoreMap(reg, "AR10", "Rimebound Observatory", MapKind.EndgameMap, 20, "crypt", MapLayoutKey.ArenaSingle,
            MapSizePreset.Large, 80, "LTT_AR03", "LOT_AR03", true, 5, true, "B05", 20,
            [new MapExitDef("AR04", ExitGateType.BossAlive)],
            [new Vector2(14, 0), new Vector2(28, -5), new Vector2(46, 0)],
            [new Vector2(0, 0), new Vector2(32, 0)], "vig.ar10", "motif.rosters");

        AddCoreMap(reg, "AR11", "Fulgurite Conduit", MapKind.EndgameMap, 20, "keep", MapLayoutKey.ArenaSingle,
            MapSizePreset.Large, 80, "LTT_AR03", "LOT_AR03", true, 5, true, "B06", 20,
            [new MapExitDef("AR04", ExitGateType.BossAlive)],
            [new Vector2(14, 0), new Vector2(28, 5), new Vector2(46, 0)],
            [new Vector2(0, 0), new Vector2(32, 0)], "vig.ar11", "motif.gates");

        AddCoreMap(reg, "AR12", "Digesting Fen", MapKind.EndgameMap, 20, "crypt", MapLayoutKey.ArenaSingle,
            MapSizePreset.Large, 85, "LTT_AR03", "LOT_AR03", true, 5, true, "SB01", 20,
            [new MapExitDef("AR04", ExitGateType.BossAlive)],
            [new Vector2(14, 0), new Vector2(28, 4), new Vector2(48, 0)],
            [new Vector2(0, 0), new Vector2(34, 0)], "vig.ar12", "motif.rosters");

        AddCoreMap(reg, "AR13", "Black-Water Cistern", MapKind.EndgameMap, 20, "crypt", MapLayoutKey.ArenaSingle,
            MapSizePreset.Large, 85, "LTT_AR03", "LOT_AR03", true, 5, true, "SB02", 20,
            [new MapExitDef("AR04", ExitGateType.BossAlive)],
            [new Vector2(14, 0), new Vector2(28, -4), new Vector2(48, 0)],
            [new Vector2(0, 0), new Vector2(34, 0)], "vig.ar13", "motif.rosters");

        AddCoreMap(reg, "AR14", "Sundered Shear", MapKind.EndgameMap, 20, "fields", MapLayoutKey.ArenaSingle,
            MapSizePreset.Large, 85, "LTT_AR03", "LOT_AR03", true, 5, true, "B01", 20,
            [new MapExitDef("AR04", ExitGateType.BossAlive)],
            [new Vector2(14, 0), new Vector2(28, 5), new Vector2(48, 0)],
            [new Vector2(0, 0), new Vector2(34, 0)], "vig.ar14", "motif.ash");
    }

    private static void AddCoreMap(
        ContentRegistry reg,
        string id,
        string enName,
        MapKind kind,
        int recLevel,
        string tileset,
        MapLayoutKey layout,
        MapSizePreset sizePreset,
        int spawnBudget,
        string spawnTableId,
        string lootTableId,
        bool mapModsAllowed,
        int maxMapMods,
        bool modsApplyToBoss,
        string? bossId,
        int endgameBase,
        IReadOnlyList<MapExitDef> exits,
        IReadOnlyList<Vector2> spawnPoints,
        IReadOnlyList<Vector2> checkpoints,
        string vignetteKey,
        string motifKey)
    {
        string key = $"loc.map.{id.ToLowerInvariant()}.name";
        Loc.Register(key, enName);
        reg.CoreMapExtensions[id] = new MapData
        {
            Id = id,
            Name = key,
            Kind = kind,
            RecommendedLevel = recLevel,
            Tileset = tileset,
            Layout = layout,
            SizePreset = sizePreset,
            SpawnBudget = spawnBudget,
            SpawnTableId = spawnTableId,
            LootTableId = lootTableId,
            MapModifiersAllowed = mapModsAllowed,
            MaxMapModifiers = maxMapMods,
            MapModifiersApplyToBoss = modsApplyToBoss,
            BossId = bossId,
            EndgameTierBase = endgameBase,
            Exits = exits,
            SpawnPoints = spawnPoints,
            Checkpoints = checkpoints,
            VignetteKey = vignetteKey,
            MotifKey = motifKey
        };
    }
}

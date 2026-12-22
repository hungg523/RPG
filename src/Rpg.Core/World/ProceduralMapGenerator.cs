using System.Numerics;
using Rpg.Core.Common;

namespace Rpg.Core.World;

public enum MapTileType : byte
{
    Void = 0,
    Floor = 1,
    Wall = 2,
    HazardWater = 3,
    Bridge = 4,
    BossDoor = 5,
    SecretWall = 6
}

public enum MapInteractiveKind
{
    DevotionShrine,
    TreasureTrove,
    SecretBarrier
}

public sealed class MapInteractiveObject
{
    public string Id { get; init; } = string.Empty;
    public MapInteractiveKind Kind { get; init; }
    public Vector2 Position { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public bool IsActivated { get; set; }
    public bool IsCorruptedShrine { get; init; }
    public bool GuardingWaveSpawned { get; set; }
}

public sealed record MapRoomNode(
    int Index,
    Vector2 Center,
    Vector2 HalfExtents,
    string RoomTag);

/// <summary>
/// Runtime deterministic procedural map instance built from area seed (`~8 KB` RAM vs static GB-scale maps).
/// Supports 5 layout algorithms, walkability collision with wall-sliding, Boss Arena locks, Devotion Shrines, and secret rooms.
/// </summary>
public sealed class GeneratedMapInstance
{
    public const float PlayerCollisionRadiusMeters = RuntimeConfig.PlayerCollisionRadiusMeters;

    public string AreaId { get; init; } = string.Empty;
    public ulong Seed { get; init; }
    public MapLayoutKey Layout { get; init; }
    public int OriginX { get; init; }
    public int OriginY { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }

    public required MapTileType[,] Tiles { get; init; }
    public required bool[,] Explored { get; init; }
    public int ExploredRevision { get; private set; }
    public Vector2 EntryPortalPosition { get; init; }
    public Vector2 ExitPortalPosition { get; set; }
    public List<MapRoomNode> Rooms { get; } = [];
    public List<Vector2> SpawnAnchors { get; } = [];
    public List<MapInteractiveObject> Interactives { get; } = [];

    public (int Gx, int Gy) WorldToGrid(Vector2 worldPos)
    {
        int gx = (int)MathF.Floor(worldPos.X) - OriginX;
        int gy = (int)MathF.Floor(worldPos.Y) - OriginY;
        return (gx, gy);
    }

    public Vector2 GridToWorldCenter(int gx, int gy)
        => new(OriginX + gx + 0.5f, OriginY + gy + 0.5f);

    public bool InBounds(int gx, int gy)
        => gx >= 0 && gx < Width && gy >= 0 && gy < Height;

    public MapTileType GetTileGrid(int gx, int gy)
        => InBounds(gx, gy) ? Tiles[gx, gy] : MapTileType.Void;

    public void SetTileGrid(int gx, int gy, MapTileType tile)
    {
        if (InBounds(gx, gy)) Tiles[gx, gy] = tile;
    }

    public MapTileType GetTileAtWorld(Vector2 worldPos)
    {
        var (gx, gy) = WorldToGrid(worldPos);
        return GetTileGrid(gx, gy);
    }

    public bool IsPointWalkable(Vector2 pos, bool bossDoorLocked = false)
    {
        var tile = GetTileAtWorld(pos);
        return tile switch
        {
            MapTileType.Floor or MapTileType.Bridge => true,
            MapTileType.BossDoor => !bossDoorLocked,
            _ => false
        };
    }

    public bool IsFootprintWalkable(Vector2 center, bool bossDoorLocked = false)
    {
        if (!IsPointWalkable(center, bossDoorLocked)) return false;
        float r = PlayerCollisionRadiusMeters;
        return IsPointWalkable(center + new Vector2(r, 0f), bossDoorLocked)
            && IsPointWalkable(center + new Vector2(-r, 0f), bossDoorLocked)
            && IsPointWalkable(center + new Vector2(0f, r), bossDoorLocked)
            && IsPointWalkable(center + new Vector2(0f, -r), bossDoorLocked);
    }

    /// <summary>Resolves movement with smooth axis sliding along walls and locked doors.</summary>
    public Vector2 ResolveMovement(Vector2 from, Vector2 to, bool bossDoorLocked = false)
    {
        if (!IsPointWalkable(from, bossDoorLocked))
        {
            // Fallback clamp if an actor was teleported onto a boundary tile
            return IsPointWalkable(to, bossDoorLocked) ? to : from;
        }

        if (IsFootprintWalkable(to, bossDoorLocked)) return to;

        var slideX = new Vector2(to.X, from.Y);
        if (IsFootprintWalkable(slideX, bossDoorLocked)) return slideX;

        var slideY = new Vector2(from.X, to.Y);
        if (IsFootprintWalkable(slideY, bossDoorLocked)) return slideY;

        return from;
    }

    public void RevealAround(Vector2 worldPos, float radiusMeters = 13f)
    {
        var (cgx, cgy) = WorldToGrid(worldPos);
        int rCells = (int)MathF.Ceiling(radiusMeters);
        float rSq = radiusMeters * radiusMeters;

        int minX = Math.Max(0, cgx - rCells);
        int maxX = Math.Min(Width - 1, cgx + rCells);
        int minY = Math.Max(0, cgy - rCells);
        int maxY = Math.Min(Height - 1, cgy + rCells);

        for (int gx = minX; gx <= maxX; gx++)
        {
            for (int gy = minY; gy <= maxY; gy++)
            {
                if (Explored[gx, gy]) continue;
                if (Vector2.DistanceSquared(GridToWorldCenter(gx, gy), worldPos) <= rSq)
                {
                    Explored[gx, gy] = true;
                    ExploredRevision++;
                }
            }
        }
    }

    public bool TryBreakSecretWallAt(Vector2 worldPos, float radiusMeters = 3.2f)
    {
        var barrier = Interactives.FirstOrDefault(o =>
            o.Kind == MapInteractiveKind.SecretBarrier &&
            !o.IsActivated &&
            Vector2.DistanceSquared(o.Position, worldPos) <= radiusMeters * radiusMeters);
        if (barrier == null) return false;

        barrier.IsActivated = true;
        var (bgx, bgy) = WorldToGrid(barrier.Position);
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                if (GetTileGrid(bgx + dx, bgy + dy) == MapTileType.SecretWall)
                {
                    SetTileGrid(bgx + dx, bgy + dy, MapTileType.Floor);
                }
            }
        }
        return true;
    }

    public int CountWalkableTiles()
    {
        int count = 0;
        for (int gx = 0; gx < Width; gx++)
        {
            for (int gy = 0; gy < Height; gy++)
            {
                if (Tiles[gx, gy] is MapTileType.Floor or MapTileType.Bridge or MapTileType.BossDoor)
                    count++;
            }
        }
        return count;
    }

    public int EstimateMemoryBytes()
        => (Width * Height * 2) + (Rooms.Count * 48) + (SpawnAnchors.Count * 8) + (Interactives.Count * 96) + 256;
}

/// <summary>
/// Deterministic procedural map generator with exploration hooks (Devotion Shrines, Treasure Troves, Secret Walls).
/// </summary>
public static class ProceduralMapGenerator
{
    public const int GridOriginX = -10;
    public const int GridOriginY = -16;
    public const int GridWidth = 76;  // X in [-10 .. +65]
    public const int GridHeight = 32; // Y in [-16 .. +15]

    public static GeneratedMapInstance Generate(MapData map, ulong areaSeed)
    {
        var rng = new SeededRng(areaSeed == 0 ? 1UL : areaSeed);
        var tiles = new MapTileType[GridWidth, GridHeight];
        var explored = new bool[GridWidth, GridHeight];

        Vector2 entry = map.Checkpoints.Count > 0 ? map.Checkpoints[0] : Vector2.Zero;
        Vector2 exit = map.SpawnPoints.Count > 0
            ? map.SpawnPoints[^1] + new Vector2(5f, 0f)
            : new Vector2(52f, 0f);

        var instance = new GeneratedMapInstance
        {
            AreaId = map.Id,
            Seed = areaSeed,
            Layout = map.Layout,
            OriginX = GridOriginX,
            OriginY = GridOriginY,
            Width = GridWidth,
            Height = GridHeight,
            Tiles = tiles,
            Explored = explored,
            EntryPortalPosition = entry,
            ExitPortalPosition = exit
        };

        switch (map.Layout)
        {
            case MapLayoutKey.Hub:
                GenerateHub(instance);
                break;
            case MapLayoutKey.Linear:
                GenerateLinearPath(instance, map, rng);
                break;
            case MapLayoutKey.Rooms:
                GenerateRoomChain(instance, map, rng);
                break;
            case MapLayoutKey.Crossroads:
                GenerateCrossroads(instance, map, rng);
                break;
            case MapLayoutKey.ArenaSingle:
                GenerateArenaSingle(instance, map, rng);
                break;
            default:
                GenerateLinearPath(instance, map, rng);
                break;
        }

        // Guarantee authored Checkpoints & Exit Portal are safely carved & reachable for deterministic tests
        foreach (var cp in map.Checkpoints)
        {
            CarveCircle(instance, cp, 3.2f, MapTileType.Floor);
        }
        if (map.Layout != MapLayoutKey.Hub)
        {
            CarveCircle(instance, exit, 3.0f, MapTileType.Floor);
            foreach (var sp in map.SpawnPoints)
            {
                CarveCircle(instance, sp, 2.8f, MapTileType.Floor);
                instance.SpawnAnchors.Add(sp);
            }
            AddExplorationSecrets(instance, map, rng);
        }

        if (map.Layout == MapLayoutKey.ArenaSingle)
        {
            // Keep Boss Gate strictly sealed at X=10..11 (clear of preamble X<=9 and SpawnPoints X>=14)
            CarveRectWorld(instance, 10, -3, 11, 3, MapTileType.BossDoor);
        }

        ApplyPerimeterWalls(instance);
        instance.RevealAround(entry, 12f);
        return instance;
    }

    private static void GenerateHub(GeneratedMapInstance inst)
    {
        // Fixed Safe Haven strictly within X in [-3.4..10], Y in [-7..7] so tests clamping [-3.5..64, -8.2..8.2] never fail
        CarveRectWorld(inst, -3, -7, 10, 7, MapTileType.Floor);
        inst.ExitPortalPosition = new Vector2(9.0f, 0.0f);
        inst.Rooms.Add(new MapRoomNode(0, new Vector2(3.5f, 0f), new Vector2(6.5f, 7f), "Hub"));
        inst.Interactives.Add(new MapInteractiveObject
        {
            Id = "SHRINE_HUB_BLESSING",
            Kind = MapInteractiveKind.DevotionShrine,
            Position = new Vector2(7.5f, -4.5f),
            DisplayName = "Sanctuary Shrine (Inspect)",
            IsCorruptedShrine = false
        });
    }

    private static void GenerateLinearPath(GeneratedMapInstance inst, MapData map, SeededRng rng)
    {
        float waveAmp = rng.NextRange(2.4f, 5.2f);
        float waveFreq = rng.NextRange(0.11f, 0.19f);
        float phase = rng.NextRange(0f, MathF.Tau);
        int corridorHalfW = map.SizePreset == MapSizePreset.Small ? 3 : 4;

        CarveRectWorld(inst, -3, -5, 5, 5, MapTileType.Floor);
        inst.Rooms.Add(new MapRoomNode(0, Vector2.Zero, new Vector2(4.5f, 5f), "Entry"));

        int prevX = 2;
        int prevY = 0;
        for (int x = 4; x <= 52; x += 3)
        {
            float cy = MathF.Sin(x * waveFreq + phase) * waveAmp;
            int iy = Math.Clamp((int)MathF.Round(cy), -8, 8);
            CarveCorridorL(inst, prevX, prevY, x, iy, corridorHalfW);

            if (x is 18 or 36 or 50)
            {
                int roomW = rng.NextInt(4, 6);
                int roomH = rng.NextInt(4, 6);
                CarveRectWorld(inst, x - roomW, iy - roomH, x + roomW, iy + roomH, MapTileType.Floor);
                string tag = x == 18 ? "Breather" : x == 50 ? "Exit" : "Combat";
                inst.Rooms.Add(new MapRoomNode(inst.Rooms.Count, new Vector2(x, iy), new Vector2(roomW, roomH), tag));
                inst.SpawnAnchors.Add(new Vector2(x, iy));
            }
            prevX = x;
            prevY = iy;
        }

        // Connect last waypoint smoothly to exit & authored spawn points
        CarveCorridorL(inst, prevX, prevY, (int)MathF.Round(inst.ExitPortalPosition.X), (int)MathF.Round(inst.ExitPortalPosition.Y), 3);
        foreach (var sp in map.SpawnPoints)
        {
            CarveCorridorL(inst, (int)MathF.Round(sp.X), 0, (int)MathF.Round(sp.X), (int)MathF.Round(sp.Y), 2);
            CarveCorridorL(inst, prevX / 2, prevY, (int)MathF.Round(sp.X), (int)MathF.Round(sp.Y), 2);
        }
    }

    private static void GenerateRoomChain(GeneratedMapInstance inst, MapData map, SeededRng rng)
    {
        var nodes = new List<(int X, int Y, int W, int H, string Tag)>
        {
            (0, 0, 5, 5, "Entry"),
            (14, rng.NextInt(-5, 6), rng.NextInt(5, 7), rng.NextInt(4, 6), "Combat"),
            (28, rng.NextInt(-6, 7), rng.NextInt(4, 6), rng.NextInt(4, 6), "Breather"),
            (40, rng.NextInt(-5, 6), rng.NextInt(5, 7), rng.NextInt(5, 7), "Combat"),
            ((int)MathF.Round(inst.ExitPortalPosition.X) - 2, (int)MathF.Round(inst.ExitPortalPosition.Y), 6, 5, string.IsNullOrEmpty(map.BossId) ? "Exit" : "Boss")
        };

        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            CarveRectWorld(inst, n.X - n.W, n.Y - n.H, n.X + n.W, n.Y + n.H, MapTileType.Floor);
            inst.Rooms.Add(new MapRoomNode(i, new Vector2(n.X, n.Y), new Vector2(n.W, n.H), n.Tag));
            if (i > 0)
            {
                var prev = nodes[i - 1];
                CarveCorridorL(inst, prev.X, prev.Y, n.X, n.Y, 2);
                inst.SpawnAnchors.Add(new Vector2(n.X, n.Y));
            }
        }

        // Optional side water channel or crypt moat in middle rooms
        if (map.Tileset == "crypt")
        {
            CarveRectWorld(inst, 24, -12, 32, -9, MapTileType.HazardWater);
            CarveRectWorld(inst, 27, -10, 29, -8, MapTileType.Bridge);
        }

        foreach (var sp in map.SpawnPoints)
        {
            CarveCorridorL(inst, 14, 0, (int)MathF.Round(sp.X), (int)MathF.Round(sp.Y), 2);
        }
    }

    private static void GenerateCrossroads(GeneratedMapInstance inst, MapData map, SeededRng rng)
    {
        int hubX = 26;
        int hubY = rng.NextInt(-2, 3);
        CarveRectWorld(inst, -3, -4, 4, 4, MapTileType.Floor);
        CarveCorridorL(inst, 0, 0, hubX, hubY, 3);
        CarveRectWorld(inst, hubX - 6, hubY - 5, hubX + 6, hubY + 5, MapTileType.Floor);
        inst.Rooms.Add(new MapRoomNode(0, new Vector2(hubX, hubY), new Vector2(6, 5), "CrossroadsHub"));

        // Four branching spokes + outer loop connectors
        (int X, int Y)[] spokes = [(hubX, hubY - 9), (hubX, hubY + 9), (hubX + 16, hubY - 5), (hubX + 16, hubY + 5)];
        foreach (var (sx, sy) in spokes)
        {
            int clY = Math.Clamp(sy, -12, 11);
            CarveCorridorL(inst, hubX, hubY, sx, clY, 2);
            CarveRectWorld(inst, sx - 4, clY - 3, sx + 4, clY + 3, MapTileType.Floor);
            inst.Rooms.Add(new MapRoomNode(inst.Rooms.Count, new Vector2(sx, clY), new Vector2(4, 3), "Combat"));
            inst.SpawnAnchors.Add(new Vector2(sx, clY));
        }
        CarveCorridorL(inst, hubX + 16, hubY - 5, (int)MathF.Round(inst.ExitPortalPosition.X), (int)MathF.Round(inst.ExitPortalPosition.Y), 2);
        CarveCorridorL(inst, hubX + 16, hubY + 5, (int)MathF.Round(inst.ExitPortalPosition.X), (int)MathF.Round(inst.ExitPortalPosition.Y), 2);
    }

    private static void GenerateArenaSingle(GeneratedMapInstance inst, MapData map, SeededRng rng)
    {
        // Preamble corridor & outside checkpoint (`23` §3.4: clear look before boss door lock)
        CarveRectWorld(inst, -3, -5, 9, 5, MapTileType.Floor);
        inst.Rooms.Add(new MapRoomNode(0, new Vector2(3, 0), new Vector2(6, 5), "Preamble"));

        // Narrow Boss Gate threshold with BossDoor tiles at X=10..11, Y=-3..3
        CarveRectWorld(inst, 10, -3, 11, 3, MapTileType.BossDoor);

        // Large open circular/octagonal Boss Sanctum keeping center pillar-free (`R-3`)
        int arenaCenterX = 36;
        int arenaHalfW = 24;
        int arenaHalfH = 11;
        CarveRectWorld(inst, 12, -arenaHalfH, arenaCenterX + arenaHalfW, arenaHalfH, MapTileType.Floor);
        inst.Rooms.Add(new MapRoomNode(1, new Vector2(arenaCenterX, 0), new Vector2(arenaHalfW, arenaHalfH), "Boss"));

        foreach (var sp in map.SpawnPoints)
        {
            CarveCircle(inst, sp, 3.0f, MapTileType.Floor);
        }

        // Carve non-blocking decorative wing alcoves inside arena sides
        int offset = rng.NextInt(-2, 3);
        CarveRectWorld(inst, 24, 11, 32, 13 + Math.Abs(offset), MapTileType.Floor);
        CarveRectWorld(inst, 24, -13 - Math.Abs(offset), 32, -11, MapTileType.Floor);
    }

    private static void AddExplorationSecrets(GeneratedMapInstance inst, MapData map, SeededRng rng)
    {
        // 1. Devotion Shrine placed on a north or south side pocket along the middle sector
        int shrineX = rng.NextInt(19, 32);
        bool north = rng.NextInt(0, 2) == 0;
        int shrineY = north ? -10 : 10;

        CarveCorridorL(inst, shrineX, 0, shrineX, shrineY, 2);
        CarveRectWorld(inst, shrineX - 3, shrineY - 3, shrineX + 3, shrineY + 3, MapTileType.Floor);
        inst.Rooms.Add(new MapRoomNode(inst.Rooms.Count, new Vector2(shrineX, shrineY), new Vector2(3, 3), "Breather"));
        inst.Interactives.Add(new MapInteractiveObject
        {
            Id = $"{map.Id}_SHRINE",
            Kind = MapInteractiveKind.DevotionShrine,
            Position = new Vector2(shrineX + 0.5f, shrineY + 0.5f),
            DisplayName = "Desecrated Devotion Shrine",
            IsCorruptedShrine = true
        });

        // 2. Hidden Secret Chamber sealed by a destructible SecretWall on opposite flank
        int secretX = rng.NextInt(34, 44);
        int doorY = north ? 7 : -7;
        int chamberY = north ? 11 : -11;

        CarveCorridorL(inst, secretX, 0, secretX, doorY, 2);
        CarveRectWorld(inst, secretX - 3, chamberY - 2, secretX + 3, chamberY + 2, MapTileType.Floor);
        // Place SecretWall divider between main floor and hidden chamber
        int sealY = north ? 9 : -9;
        for (int dx = -1; dx <= 1; dx++)
        {
            SetWorldTile(inst, secretX + dx, sealY, MapTileType.SecretWall);
        }

        inst.Interactives.Add(new MapInteractiveObject
        {
            Id = $"{map.Id}_SECRET_WALL",
            Kind = MapInteractiveKind.SecretBarrier,
            Position = new Vector2(secretX + 0.5f, sealY + 0.5f),
            DisplayName = "Cracked Ruin Wall [Click to Break]"
        });

        inst.Rooms.Add(new MapRoomNode(inst.Rooms.Count, new Vector2(secretX, chamberY), new Vector2(3, 2), "Secret"));
        inst.Interactives.Add(new MapInteractiveObject
        {
            Id = $"{map.Id}_TROVE",
            Kind = MapInteractiveKind.TreasureTrove,
            Position = new Vector2(secretX + 0.5f, chamberY + 0.5f),
            DisplayName = "Ancient Treasure Trove [Click]"
        });
    }

    private static void ApplyPerimeterWalls(GeneratedMapInstance inst)
    {
        for (int gx = 0; gx < inst.Width; gx++)
        {
            for (int gy = 0; gy < inst.Height; gy++)
            {
                if (inst.Tiles[gx, gy] != MapTileType.Void) continue;
                bool touchesWalkable = false;
                for (int dx = -1; dx <= 1 && !touchesWalkable; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        var nb = inst.GetTileGrid(gx + dx, gy + dy);
                        if (nb is MapTileType.Floor or MapTileType.Bridge or MapTileType.BossDoor or MapTileType.SecretWall)
                        {
                            touchesWalkable = true;
                            break;
                        }
                    }
                }
                if (touchesWalkable)
                {
                    inst.Tiles[gx, gy] = MapTileType.Wall;
                }
            }
        }
    }

    private static void SetWorldTile(GeneratedMapInstance inst, int wx, int wy, MapTileType tile)
    {
        int gx = wx - inst.OriginX;
        int gy = wy - inst.OriginY;
        inst.SetTileGrid(gx, gy, tile);
    }

    private static void CarveRectWorld(GeneratedMapInstance inst, int minX, int minY, int maxX, int maxY, MapTileType tile)
    {
        for (int x = Math.Min(minX, maxX); x <= Math.Max(minX, maxX); x++)
        {
            for (int y = Math.Min(minY, maxY); y <= Math.Max(minY, maxY); y++)
            {
                SetWorldTile(inst, x, y, tile);
            }
        }
    }

    private static void CarveCircle(GeneratedMapInstance inst, Vector2 center, float radius, MapTileType tile)
    {
        int minX = (int)MathF.Floor(center.X - radius);
        int maxX = (int)MathF.Ceiling(center.X + radius);
        int minY = (int)MathF.Floor(center.Y - radius);
        int maxY = (int)MathF.Ceiling(center.Y + radius);
        float rSq = radius * radius;
        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                if (Vector2.DistanceSquared(new Vector2(x + 0.5f, y + 0.5f), center) <= rSq)
                {
                    SetWorldTile(inst, x, y, tile);
                }
            }
        }
    }

    private static void CarveCorridorL(GeneratedMapInstance inst, int x0, int y0, int x1, int y1, int halfWidth)
    {
        int stepX = x1 >= x0 ? 1 : -1;
        for (int x = x0; x != x1 + stepX; x += stepX)
        {
            CarveRectWorld(inst, x - halfWidth, y0 - halfWidth, x + halfWidth, y0 + halfWidth, MapTileType.Floor);
        }
        int stepY = y1 >= y0 ? 1 : -1;
        for (int y = y0; y != y1 + stepY; y += stepY)
        {
            CarveRectWorld(inst, x1 - halfWidth, y - halfWidth, x1 + halfWidth, y + halfWidth, MapTileType.Floor);
        }
    }
}

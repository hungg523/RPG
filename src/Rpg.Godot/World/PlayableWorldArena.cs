using Godot;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Stats;
using Rpg.Core.World;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.World;

/// <summary>
/// Playable 2D isometric ARPG arena implementing the 8 canonical layers (`22` §2 L0–L7),
/// `1.0 m = 64 px` metric scale (`D-T10`), hostile/beneficial/interactable color discipline (`22` §6.1),
/// boss clear floor ring (`22` R-3), and up to 30 pooled floating damage numbers (`17` §3.3).
/// </summary>
public partial class PlayableWorldArena : Control
{
    private const float IsoHalfW = 32f; // 64 px horizontal per 1m tile diagonal (`D-T10`)
    private const float IsoHalfH = 16f; // 2:1 isometric projection (`22` §2.1)

    private GameSessionController? _session;
    private readonly List<Vector2> _ashMotes = [];
    private float _elapsedAnim;

    public bool IsStandaloneMode { get; set; } = true;
    public event Action? WorldStateChanged;
    public event Action<string>? NavigateRequested;

    public void BindSession(GameSessionController session)
    {
        _session = session;
        QueueRedraw();
    }

    public override void _Ready()
    {
        AssetRegistry.MarkGodotRuntimeActive();
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Pass;

        var rng = new SeededRng(1337UL);
        for (int i = 0; i < 64; i++)
        {
            _ashMotes.Add(new Vector2(rng.NextRange(0f, 1920f), rng.NextRange(0f, 1080f)));
        }

        // Support standalone F6 scene inspection with live session + screenshot helper
        if (GetParent() == GetTree().Root)
        {
            IsStandaloneMode = true;
            _session ??= new GameSessionController();
            _session.PrepareRichPreviewState("AR03", "ASSASSIN", 2);
            var helper = new UiScreenshotHelper { Name = "WorldScreenshotHelper" };
            helper.Configure("WorldArena", _session.UiScalePercent);
            AddChild(helper);
        }
    }

    public override void _Process(double delta)
    {
        if (_session == null) return;
        float dt = (float)delta;
        _elapsedAnim += dt;

        if (IsStandaloneMode && _session.IsRealTimeMode)
        {
            _session.TickRealTime(dt);
        }

        // Ambient ash fall drift (visual FX only — never mutates combat sim `22` C-4)
        for (int i = 0; i < _ashMotes.Count; i++)
        {
            var m = _ashMotes[i];
            m += new Vector2(18f * dt, 34f * dt);
            if (m.X > 1920f) m.X -= 1920f;
            if (m.Y > 1080f) m.Y -= 1080f;
            _ashMotes[i] = m;
        }

        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (_session == null || @event is not InputEventMouseButton mb || !mb.Pressed) return;

        var camWorld = GetCameraCenterWorld();
        var worldPt = ScreenToWorld(mb.Position, camWorld);

        if (mb.ButtonIndex == MouseButton.Left)
        {
            string? navScreen = null;
            if (!_session.TryPickupGroundLootAt(worldPt) &&
                !_session.TryInteractWorldObjectAt(worldPt, out navScreen) &&
                !_session.TryUseExitPortalAt(worldPt))
            {
                _session.MoveTargetWorld = worldPt;
                if (!_session.IsRealTimeMode)
                {
                    _session.StepSimulationTicks(15);
                }
            }
            QueueRedraw();
            WorldStateChanged?.Invoke();
            if (!string.IsNullOrEmpty(navScreen))
            {
                NavigateRequested?.Invoke(navScreen);
            }
        }
        else if (mb.ButtonIndex == MouseButton.Right)
        {
            _session.CastSlotSkillAtTarget(1, worldPt);
            if (!_session.IsRealTimeMode)
            {
                _session.StepSimulationTicks(12);
            }
            QueueRedraw();
            WorldStateChanged?.Invoke();
        }
    }

    public override void _Draw()
    {
        if (_session == null) return;
        var map = _session.WorldMap.CurrentArea;
        string areaId = map?.Id ?? "AR01";
        string tileset = map?.Tileset ?? "fields";
        var palette = UiDesignTokens.GetTilesetPalette(tileset);
        var camWorld = GetCameraCenterWorld();
        var font = ThemeDB.FallbackFont;

        // Backdrop fill
        DrawRect(new Rect2(Vector2.Zero, Size == Vector2.Zero ? new Vector2(1920, 1080) : Size), palette.Floor.Darkened(0.45f));

        // L0 Terrain: Isometric metric diamond tile floor
        int minU = (int)MathF.Floor(camWorld.X) - 18;
        int maxU = minU + 36;
        int minV = (int)MathF.Floor(camWorld.Y) - 18;
        int maxV = minV + 36;

        string fallbackTileAssetId = tileset switch
        {
            "crypt" => "AR02",
            "keep" => "AR03",
            "hub" => "AR04",
            _ => "AR01"
        };
        if (!AssetRegistry.TryLoadTexture2D(areaId, out var floorTex) || floorTex == null)
        {
            AssetRegistry.TryLoadTexture2D(fallbackTileAssetId, out floorTex);
        }

        string altFloorId = tileset switch
        {
            "crypt" => "TILE_FLOOR_ALT_CRYPT",
            "keep" => "TILE_FLOOR_ALT_KEEP",
            _ => "TILE_FLOOR_ALT_FIELDS"
        };
        AssetRegistry.TryLoadTexture2D(altFloorId, out var floorAltTex);
        AssetRegistry.TryLoadTexture2D("TILE_BRIDGE", out var bridgeTex);
        AssetRegistry.TryLoadTexture2D("TILE_WATER", out var waterTex);
        AssetRegistry.TryLoadTexture2D("TILE_BOSS_DOOR", out var bossDoorTex);
        AssetRegistry.TryLoadTexture2D("TILE_SECRET_WALL", out var secretWallTex);
        string wallTexId = tileset is "crypt" or "keep" or "hub" ? "TILE_WALL_BRICK" : "TILE_WALL_STONE";
        AssetRegistry.TryLoadTexture2D(wallTexId, out var wallTex);
        Vector2[] isoUvs = [new(0f, 0f), new(1f, 0f), new(1f, 1f), new(0f, 1f)];

        var mapInst = _session.WorldMap.CurrentMapInstance;
        bool bossLocked = _session.WorldMap.IsBossDoorLocked;

        for (int u = minU; u <= maxU; u++)
        {
            for (int v = minV; v <= maxV; v++)
            {
                var tileType = mapInst != null
                    ? mapInst.GetTileAtWorld(new System.Numerics.Vector2(u + 0.5f, v + 0.5f))
                    : MapTileType.Floor;

                if (tileType == MapTileType.Void) continue;

                var p0 = WorldToScreen(new System.Numerics.Vector2(u, v), camWorld);
                var p1 = WorldToScreen(new System.Numerics.Vector2(u + 1, v), camWorld);
                var p2 = WorldToScreen(new System.Numerics.Vector2(u + 1, v + 1), camWorld);
                var p3 = WorldToScreen(new System.Numerics.Vector2(u, v + 1), camWorld);

                bool isWaterCrypt = tileType == MapTileType.HazardWater || (mapInst == null && tileset == "crypt" && Math.Abs(v) >= 6 && Math.Abs(v) <= 8);
                bool isBridge = tileType == MapTileType.Bridge;
                bool isBossDoorFloor = tileType == MapTileType.BossDoor;
                bool isCarpetKeep = tileset == "keep" && Math.Abs(v) <= 1 && u >= 14 && u <= 58;
                bool isFurrow = tileset == "fields" && ((u + v * 2) % 7 == 0) && tileType == MapTileType.Floor;
                bool isHearthWarm = tileset == "hub" && Math.Abs(u - 3) <= 5 && Math.Abs(v) <= 4;

                Color tileCol = palette.Floor;
                if (tileType is MapTileType.Wall or MapTileType.SecretWall) tileCol = palette.Wall.Darkened(0.30f);
                else if (isWaterCrypt) tileCol = palette.Floor.Darkened(0.62f);
                else if (isBridge) tileCol = UiDesignTokens.BorderGold.Darkened(0.45f);
                else if (isBossDoorFloor) tileCol = bossLocked ? UiDesignTokens.TelegraphDanger.Darkened(0.35f) : UiDesignTokens.BeneficialTeal.Darkened(0.45f);
                else if (isCarpetKeep) tileCol = UiDesignTokens.ResourceHealth.Darkened(0.45f);
                else if (isHearthWarm) tileCol = palette.Floor.Lightened(0.12f);
                else if ((u + v) % 2 == 0) tileCol = palette.Floor.Darkened(0.08f);

                DrawColoredPolygon([p0, p1, p2, p3], tileCol);
                bool useAltFloor = floorAltTex != null && ((u * 31 + v * 17) & 7) < 2;
                Texture2D? activeTex = tileType switch
                {
                    MapTileType.Wall => wallTex,
                    MapTileType.SecretWall => secretWallTex ?? wallTex,
                    MapTileType.Bridge => bridgeTex ?? floorTex,
                    MapTileType.BossDoor => bossDoorTex ?? wallTex,
                    MapTileType.HazardWater => waterTex ?? floorTex,
                    _ when isWaterCrypt => waterTex ?? floorTex,
                    _ => useAltFloor ? floorAltTex : floorTex
                };
                if (activeTex != null)
                {
                    float alpha = tileType is MapTileType.Wall or MapTileType.SecretWall ? 0.52f : 0.42f;
                    Color uvTint = isBossDoorFloor
                        ? (bossLocked ? new Color(1f, 0.52f, 0.52f, 0.62f) : new Color(0.55f, 1f, 0.88f, 0.55f))
                        : new Color(0.92f, 0.90f, 0.88f, alpha);
                    DrawPolygon([p0, p1, p2, p3], [uvTint, uvTint, uvTint, uvTint], isoUvs, activeTex);
                }
                DrawPolyline([p0, p1, p2, p3, p0], palette.Wall.Darkened(0.25f) with { A = 0.25f }, 1.0f);

                if (isFurrow)
                {
                    DrawLine(p0.Lerp(p1, 0.2f), p2.Lerp(p3, 0.8f), palette.Accent with { A = 0.35f }, 2.0f);
                }
            }
        }

        // L1 Structure: Perimeter bastion walls & non-blocking L2 corridor pillars outside Boss clear floor ring (`22` R-3)
        DrawStructureAndVignette(areaId, palette, camWorld);

        // L4 Lighting: Practical lamps / ward circles / crypt lanterns (`22` §4.1)
        DrawLightingPools(areaId, palette, camWorld);

        // L7 Readability Layer (`22` §6.1: ALWAYS TOP — never occluded by scenery)
        DrawHazardsAndTelegraphs(areaId, camWorld);
        DrawCheckpointsExitsAndLoot(camWorld, font);
        DrawCombatants(camWorld, font);
        DrawVisualSkillPings(camWorld);
        DrawFloatingNumbers(camWorld, font);

        // L6 Global Weather FX (`22` §8: constant falling ash / embers outside telegraph fill hue)
        foreach (var mote in _ashMotes)
        {
            float shimmer = 0.7f + 0.3f * MathF.Sin(_elapsedAnim * 2f + mote.X * 0.02f);
            DrawCircle(mote, 1.8f, palette.Mote with { A = palette.Mote.A * shimmer });
        }
    }
}

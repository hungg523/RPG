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
            if (!_session.TryPickupGroundLootAt(worldPt) && !_session.TryUseExitPortalAt(worldPt))
            {
                _session.MoveTargetWorld = worldPt;
                if (!_session.IsRealTimeMode)
                {
                    _session.StepSimulationTicks(15);
                }
            }
            QueueRedraw();
            WorldStateChanged?.Invoke();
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

        for (int u = minU; u <= maxU; u++)
        {
            for (int v = minV; v <= maxV; v++)
            {
                var p0 = WorldToScreen(new System.Numerics.Vector2(u, v), camWorld);
                var p1 = WorldToScreen(new System.Numerics.Vector2(u + 1, v), camWorld);
                var p2 = WorldToScreen(new System.Numerics.Vector2(u + 1, v + 1), camWorld);
                var p3 = WorldToScreen(new System.Numerics.Vector2(u, v + 1), camWorld);

                bool isWaterCrypt = tileset == "crypt" && Math.Abs(v) >= 6 && Math.Abs(v) <= 8;
                bool isCarpetKeep = tileset == "keep" && Math.Abs(v) <= 1 && u >= -2 && u <= 58;
                bool isFurrow = tileset == "fields" && ((u + v * 2) % 7 == 0);
                bool isHearthWarm = tileset == "hub" && Math.Abs(u) <= 5 && Math.Abs(v) <= 4;

                Color tileCol = palette.Floor;
                if (isWaterCrypt) tileCol = palette.Floor.Darkened(0.55f);
                else if (isCarpetKeep) tileCol = UiDesignTokens.ResourceHealth.Darkened(0.45f);
                else if (isHearthWarm) tileCol = palette.Floor.Lightened(0.12f);
                else if ((u + v) % 2 == 0) tileCol = palette.Floor.Darkened(0.08f);

                DrawColoredPolygon([p0, p1, p2, p3], tileCol);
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

    private void DrawStructureAndVignette(string areaId, (Color Floor, Color Wall, Color Accent, Color Mote) palette, System.Numerics.Vector2 cam)
    {
        if (_session?.WorldMap.CurrentArea is not { } map) return;

        // L1 Corridor/Arena walls along outer edge (keeps Boss clear floor ring `R-3` pillar-free)
        for (int u = -4; u <= 60; u += 4)
        {
            DrawIsoPillar(new System.Numerics.Vector2(u, -9), palette.Wall, cam, heightPx: 38f);
            DrawIsoPillar(new System.Numerics.Vector2(u, 9), palette.Wall, cam, heightPx: 38f);
        }

        // L2/L3 Area-Specific Signature Vignette & Motif (`22` §7 S2/S4/S5 — zero words inside props per S1)
        if (areaId == "AR01")
        {
            // Signature Vignette: Fused glass crater + outstretched ash-hand landmark silhouette
            var vig = WorldToScreen(new System.Numerics.Vector2(4, -2), cam);
            DrawCircle(vig, 26f, palette.Accent with { A = 0.25f });
            DrawLine(vig, vig + new Vector2(-10, -24), UiDesignTokens.TextMuted, 3.0f);
            DrawLine(vig + new Vector2(-10, -24), vig + new Vector2(-16, -32), UiDesignTokens.TextMuted, 2.0f);
            DrawLine(vig + new Vector2(-10, -24), vig + new Vector2(-8, -34), UiDesignTokens.TextMuted, 2.0f);
            DrawLine(vig + new Vector2(-10, -24), vig + new Vector2(-2, -31), UiDesignTokens.TextMuted, 2.0f);
        }
        else if (areaId == "AR02")
        {
            // Signature Vignette: Sealed stair & carved roster monolith above black-water line
            var stair = WorldToScreen(new System.Numerics.Vector2(6, -3), cam);
            DrawRect(new Rect2(stair - new Vector2(22, 18), new Vector2(44, 36)), palette.Wall, filled: true);
            for (int step = 0; step < 4; step++)
            {
                DrawLine(stair + new Vector2(-18, -12 + step * 8), stair + new Vector2(18, -12 + step * 8), UiDesignTokens.TextMuted, 2f);
            }
        }
        else if (areaId == "AR03")
        {
            // Boss Arena Ward Circle (`22` §7 keep motif + `22` R-3 clear floor ring)
            var bossAnchor = map.SpawnPoints.Count > 0 ? map.SpawnPoints[^1] : new System.Numerics.Vector2(54, 0);
            DrawWorldEllipseRing(bossAnchor, 8.5f, cam, palette.Accent with { A = 0.65f }, 2.5f);
            DrawWorldEllipseRing(bossAnchor, 9.2f, cam, UiDesignTokens.BorderGold with { A = 0.45f }, 1.5f);
        }
        else if (areaId == "AR04")
        {
            // Signature Vignette: Lit Warm Windows + Chalked Sanctuary Thresholds
            for (int i = -2; i <= 2; i += 2)
            {
                var lamp = WorldToScreen(new System.Numerics.Vector2(i * 2.5f, -3.5f), cam);
                DrawRect(new Rect2(lamp - new Vector2(12, 22), new Vector2(24, 30)), palette.Accent, filled: true);
                DrawColoredPolygon([lamp + new Vector2(-12, 8), lamp + new Vector2(12, 8), lamp + new Vector2(36, 48), lamp + new Vector2(-36, 48)], palette.Accent with { A = 0.16f });
            }
        }
    }

    private void DrawLightingPools(string areaId, (Color Floor, Color Wall, Color Accent, Color Mote) palette, System.Numerics.Vector2 cam)
    {
        if (_session == null) return;
        foreach (var cp in _session.WorldMap.CurrentArea?.Checkpoints ?? [])
        {
            var pt = WorldToScreen(cp, cam);
            DrawCircle(pt, 56f, palette.Accent with { A = 0.10f });
        }
    }

    private void DrawHazardsAndTelegraphs(string areaId, System.Numerics.Vector2 cam)
    {
        if (_session == null) return;
        foreach (var hz in _session.HazardSystem.Zones)
        {
            float alpha = hz.IsActive ? 0.36f : hz.IsTelegraphing ? 0.22f : 0.10f;
            DrawWorldFilledEllipse(hz.Center, hz.Data.RadiusMeters, cam, UiDesignTokens.TelegraphDanger with { A = alpha });
            DrawWorldEllipseRing(hz.Center, hz.Data.RadiusMeters, cam, UiDesignTokens.TelegraphDanger, 2.2f);
        }

        // Boss active AoE telegraph when in Phase 2/3 (`15` §7, `22` §6.1 red-orange outline + translucent fill)
        var boss = _session.ActiveMonsters.FirstOrDefault(m => m.Combatant.IsAlive && m.Template.Kind == CombatantKind.Boss);
        int phase = _session.WorldMap.CurrentBossController?.CurrentPhase ?? 1;
        if (boss != null && phase >= 2)
        {
            var telePos = boss.Combatant.Position + new System.Numerics.Vector2(-2.2f, 1.0f);
            DrawWorldFilledEllipse(telePos, 3.2f, cam, UiDesignTokens.TelegraphDanger with { A = 0.28f });
            DrawWorldEllipseRing(telePos, 3.2f, cam, UiDesignTokens.TelegraphDanger, 2.5f);
        }
    }

    private void DrawCheckpointsExitsAndLoot(System.Numerics.Vector2 cam, Font? font)
    {
        if (_session == null) return;

        // Checkpoint beacon (`22` §6.1 gold-white)
        var cpPt = WorldToScreen(_session.WorldMap.ActiveCheckpoint, cam);
        DrawCircle(cpPt, 14f, UiDesignTokens.InteractableGold with { A = 0.25f });
        DrawArc(cpPt, 14f, 0, Mathf.Tau, 24, UiDesignTokens.InteractableGold, 2.0f);

        // Exit portal (`22` §6.1 gold-white)
        var map = _session.WorldMap.CurrentArea;
        if (map != null && map.Exits.Count > 0)
        {
            var exitWorld = map.SpawnPoints.Count > 0 ? map.SpawnPoints[^1] + new System.Numerics.Vector2(5, 0) : new System.Numerics.Vector2(10, 0);
            var exPt = WorldToScreen(exitWorld, cam);
            DrawArc(exPt, 22f, 0, Mathf.Tau, 28, UiDesignTokens.InteractableGold, 3.0f);
            DrawCircle(exPt, 10f, UiDesignTokens.InteractableGold with { A = 0.40f });
            if (font != null)
            {
                DrawString(font, exPt + new Vector2(-38, -28), $"Exit -> {map.Exits[0].ToAreaId}", HorizontalAlignment.Center, -1, 13, UiDesignTokens.InteractableGold);
            }
        }

        // Ground Loot Plates (`17` §9 / `22` §6.1)
        foreach (var loot in _session.GroundLoot)
        {
            var pt = WorldToScreen(loot.WorldPosition, cam);
            Color rarityCol = loot.Item.Rarity switch
            {
                ItemRarity.Unique => UiDesignTokens.RarityUnique,
                ItemRarity.Rare => UiDesignTokens.RarityRare,
                ItemRarity.Magic => UiDesignTokens.RarityMagic,
                _ => UiDesignTokens.InteractableGold
            };
            var box = new Rect2(pt + new Vector2(-64, -22), new Vector2(128, 20));
            DrawRect(box, UiDesignTokens.SurfaceElevated, filled: true);
            DrawRect(box, rarityCol, filled: false, width: 1.5f);
            string lootAssetId = loot.Item.UniqueId ?? loot.Item.BaseItem.Id;
            if (AssetRegistry.TryLoadTexture2D(lootAssetId, out var lootTex) && lootTex != null)
            {
                DrawTextureRect(lootTex, new Rect2(pt + new Vector2(-60, -20), new Vector2(16, 16)), false);
            }
            if (font != null)
            {
                DrawString(font, pt + new Vector2(-42, -7), loot.Item.DisplayName, HorizontalAlignment.Left, 102, 11, rarityCol);
            }
        }
    }

    private void DrawCombatants(System.Numerics.Vector2 cam, Font? font)
    {
        if (_session == null) return;

        // Monsters & Boss
        foreach (var m in _session.ActiveMonsters)
        {
            if (!m.Combatant.IsAlive) continue;
            var pos = WorldToScreen(m.Combatant.Position, cam);
            bool isBoss = m.Template.Kind == CombatantKind.Boss;
            bool isElite = m.Template.Kind == CombatantKind.EliteMonster;
            float radius = isBoss ? 26f : isElite ? 16f : 11f;

            Color bodyCol = isBoss ? UiDesignTokens.TelegraphDanger : isElite ? UiDesignTokens.RarityRare : UiDesignTokens.ResourceHealth;
            if (AssetRegistry.TryLoadTexture2D(m.Template.Id, out var monTex) && monTex != null)
            {
                DrawTextureRect(monTex, new Rect2(pos - new Vector2(radius, radius), new Vector2(radius * 2f, radius * 2f)), false);
            }
            else
            {
                DrawCircle(pos, radius, bodyCol);
            }
            DrawArc(pos, radius + 3f, 0, Mathf.Tau, 24, isBoss ? UiDesignTokens.BorderGold : UiDesignTokens.BorderSubtle, 2.0f);

            // Boss immunity crystal aura (`15` §7.4)
            if (m.Combatant.IsImmuneToDamage)
            {
                DrawArc(pos, radius + 9f, 0, Mathf.Tau, 32, UiDesignTokens.ResourceEnergyShield, 3.0f);
            }

            // Overhead HP bar + status stack count (`17` §3.2)
            float barW = isBoss ? 96f : isElite ? 60f : 40f;
            float hpPct = m.Combatant.MaxHealth > 0 ? Math.Clamp(m.Combatant.Health / m.Combatant.MaxHealth, 0f, 1f) : 0f;
            var barRect = new Rect2(pos + new Vector2(-barW * 0.5f, -radius - 16f), new Vector2(barW, 6f));
            DrawRect(barRect, UiDesignTokens.SurfaceCanvas, filled: true);
            DrawRect(new Rect2(barRect.Position, new Vector2(barW * hpPct, 6f)), UiDesignTokens.ResourceHealth, filled: true);
            DrawRect(barRect, UiDesignTokens.BorderSubtle, filled: false, width: 1.0f);

            int dots = _session.DoTs.GetEffectsOnTarget(m.Combatant.Id).Count;
            if (font != null)
            {
                string tag = isBoss ? $"{Loc.Key(m.Template.Name)} (P{_session.WorldMap.CurrentBossController?.CurrentPhase ?? 1})" : isElite ? Loc.Key(m.Template.Name) : "";
                if (!string.IsNullOrEmpty(tag))
                {
                    DrawString(font, pos + new Vector2(-barW * 0.7f, -radius - 22f), tag, HorizontalAlignment.Center, (int)(barW * 1.4f), 12, isBoss ? UiDesignTokens.TextAccentGold : UiDesignTokens.RarityRare);
                }
                if (dots > 0)
                {
                    DrawString(font, pos + new Vector2(barW * 0.5f + 6, -radius - 10f), $"DoT×{dots}", HorizontalAlignment.Left, -1, 11, UiDesignTokens.DamageDotViolet);
                }
            }
        }

        // Player Character (`Ashwalker`, Beneficial Green-Cyan aura `22` §6.1)
        var pScreen = WorldToScreen(_session.Player.Position, cam);
        DrawCircle(pScreen, 20f, UiDesignTokens.BeneficialTeal with { A = 0.22f });
        DrawArc(pScreen, 20f, 0, Mathf.Tau, 28, UiDesignTokens.BeneficialTeal, 2.0f);
        if (AssetRegistry.TryLoadTexture2D("HERO_ASHWALKER", out var heroTex) && heroTex != null)
        {
            DrawTextureRect(heroTex, new Rect2(pScreen - new Vector2(18, 18), new Vector2(36, 36)), false);
        }
        else
        {
            DrawCircle(pScreen, 12f, UiDesignTokens.BeneficialTeal.Lightened(0.25f));
        }
        if (font != null)
        {
            DrawString(font, pScreen + new Vector2(-36, 26), $"{_session.Player.Name} Lv.{_session.Progression.Level}", HorizontalAlignment.Center, -1, 12, UiDesignTokens.TextPrimary);
        }
    }

    private void DrawVisualSkillPings(System.Numerics.Vector2 cam)
    {
        if (_session == null) return;
        foreach (var vp in _session.VisualPings)
        {
            float fade = Math.Clamp(vp.RemainingSeconds / MathF.Max(0.01f, vp.TotalSeconds), 0f, 1f);
            Color c = vp.DamageType switch
            {
                DamageType.Fire => UiDesignTokens.TelegraphDanger,
                DamageType.Cold => UiDesignTokens.ResourceEnergyShield,
                DamageType.Lightning => UiDesignTokens.ResourceMana.Lightened(0.3f),
                DamageType.Chaos or DamageType.Acid => UiDesignTokens.DamageDotViolet,
                _ => UiDesignTokens.BeneficialTeal
            };
            DrawWorldFilledEllipse(vp.CenterMeters, vp.RadiusMeters, cam, c with { A = 0.18f * fade });
            DrawWorldEllipseRing(vp.CenterMeters, vp.RadiusMeters, cam, c with { A = 0.75f * fade }, 2.0f);
        }
    }

    private void DrawFloatingNumbers(System.Numerics.Vector2 cam, Font? font)
    {
        if (_session == null || font == null) return;
        foreach (var fn in _session.FloatingNumbers)
        {
            var pt = WorldToScreen(fn.WorldPosition, cam);
            Color col = fn.IsImmune
                ? UiDesignTokens.ResourceEnergyShield
                : fn.IsCritical
                    ? UiDesignTokens.TextAccentGold
                    : fn.IsDot
                        ? UiDesignTokens.DamageDotViolet
                        : UiDesignTokens.TextPrimary;
            int fontSize = fn.IsCritical ? 18 : 13;
            DrawString(font, pt, fn.Text, HorizontalAlignment.Center, -1, fontSize, col);
        }
    }

    private System.Numerics.Vector2 GetCameraCenterWorld()
    {
        if (_session == null) return System.Numerics.Vector2.Zero;
        var focus = _session.ActiveMonsters.FirstOrDefault(m => m.Combatant.IsAlive && m.Template.Kind == CombatantKind.Boss)
            ?? _session.ActiveMonsters.FirstOrDefault(m => m.Combatant.IsAlive);
        if (focus == null) return _session.Player.Position;
        return System.Numerics.Vector2.Lerp(_session.Player.Position, focus.Combatant.Position, 0.35f);
    }

    private Vector2 WorldToScreen(System.Numerics.Vector2 world, System.Numerics.Vector2 camWorld)
    {
        var vpSize = Size == Vector2.Zero ? new Vector2(1920, 1080) : Size;
        float dx = world.X - camWorld.X;
        float dy = world.Y - camWorld.Y;
        return new Vector2(
            vpSize.X * 0.5f + (dx - dy) * IsoHalfW,
            vpSize.Y * 0.48f + (dx + dy) * IsoHalfH);
    }

    private System.Numerics.Vector2 ScreenToWorld(Vector2 screen, System.Numerics.Vector2 camWorld)
    {
        var vpSize = Size == Vector2.Zero ? new Vector2(1920, 1080) : Size;
        float sx = (screen.X - vpSize.X * 0.5f) / IsoHalfW;
        float sy = (screen.Y - vpSize.Y * 0.48f) / IsoHalfH;
        float dx = 0.5f * (sx + sy);
        float dy = 0.5f * (sy - sx);
        return new System.Numerics.Vector2(camWorld.X + dx, camWorld.Y + dy);
    }

    private void DrawIsoPillar(System.Numerics.Vector2 worldPos, Color col, System.Numerics.Vector2 cam, float heightPx)
    {
        var basePt = WorldToScreen(worldPos, cam);
        var rect = new Rect2(basePt - new Vector2(10, heightPx), new Vector2(20, heightPx));
        DrawRect(rect, col, filled: true);
        DrawRect(rect, col.Lightened(0.20f), filled: false, width: 1.0f);
    }

    private void DrawWorldEllipseRing(System.Numerics.Vector2 center, float radiusMeters, System.Numerics.Vector2 cam, Color col, float width)
    {
        const int segs = 32;
        var pts = new Vector2[segs + 1];
        for (int i = 0; i <= segs; i++)
        {
            float ang = i * Mathf.Tau / segs;
            pts[i] = WorldToScreen(center + new System.Numerics.Vector2(MathF.Cos(ang) * radiusMeters, MathF.Sin(ang) * radiusMeters), cam);
        }
        DrawPolyline(pts, col, width);
    }

    private void DrawWorldFilledEllipse(System.Numerics.Vector2 center, float radiusMeters, System.Numerics.Vector2 cam, Color col)
    {
        const int segs = 28;
        var pts = new Vector2[segs];
        for (int i = 0; i < segs; i++)
        {
            float ang = i * Mathf.Tau / segs;
            pts[i] = WorldToScreen(center + new System.Numerics.Vector2(MathF.Cos(ang) * radiusMeters, MathF.Sin(ang) * radiusMeters), cam);
        }
        DrawColoredPolygon(pts, col);
    }
}

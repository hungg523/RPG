using Godot;
using Rpg.Core.Combat;
using Rpg.Core.Stats;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.World;

public partial class PlayableWorldArena : Control
{
    private void DrawStructureAndVignette(
        string areaId,
        (Color Floor, Color Wall, Color Accent, Color Mote) palette,
        System.Numerics.Vector2 cam)
    {
        if (_session?.WorldMap.CurrentArea is not { } map) return;
        var font = ThemeDB.FallbackFont;

        // L1 Corridor/Arena walls along outer edge (keeps Boss clear floor ring `R-3` pillar-free)
        for (int u = -4; u <= 60; u += 4)
        {
            DrawIsoPillar(new System.Numerics.Vector2(u, -9), palette.Wall, cam, heightPx: 38f);
            DrawIsoPillar(new System.Numerics.Vector2(u, 9), palette.Wall, cam, heightPx: 38f);
        }

        if (areaId == "AR01")
        {
            // Prologue Intro: Fused ash-hand crater, ruined Wayfarer Caravan, Supply Cache, & guide braziers
            var vig = WorldToScreen(new System.Numerics.Vector2(4, -2), cam);
            DrawCircle(vig, 26f, palette.Accent with { A = 0.25f });
            DrawLine(vig, vig + new Vector2(-10, -24), UiDesignTokens.TextMuted, 3.0f);
            DrawLine(vig + new Vector2(-10, -24), vig + new Vector2(-16, -32), UiDesignTokens.TextMuted, 2.0f);
            DrawLine(vig + new Vector2(-10, -24), vig + new Vector2(-8, -34), UiDesignTokens.TextMuted, 2.0f);
            DrawLine(vig + new Vector2(-10, -24), vig + new Vector2(-2, -31), UiDesignTokens.TextMuted, 2.0f);

            var cachePt = WorldToScreen(new System.Numerics.Vector2(6f, 2f), cam);
            bool opened = _session.IntroSupplyCacheOpened;
            Color cacheCol = opened ? UiDesignTokens.TextMuted : UiDesignTokens.InteractableGold;
            DrawRect(new Rect2(cachePt - new Vector2(14, 10), new Vector2(28, 20)), UiDesignTokens.SurfaceElevated, filled: true);
            DrawRect(new Rect2(cachePt - new Vector2(14, 10), new Vector2(28, 20)), cacheCol, filled: false, width: 2.2f);
            if (!opened) DrawCircle(cachePt, 20f, cacheCol with { A = 0.14f });
            if (font != null)
            {
                DrawString(font, cachePt + new Vector2(-54, -16), opened ? "Cache Opened" : "Supply Cache [Click]", HorizontalAlignment.Center, -1, 11, cacheCol);
            }

            foreach (float bx in new[] { 10f, 22f, 34f })
            {
                var bPt = WorldToScreen(new System.Numerics.Vector2(bx, -2.5f), cam);
                DrawCircle(bPt, 6f, UiDesignTokens.TelegraphDanger with { A = 0.65f });
                DrawCircle(bPt, 18f, palette.Accent with { A = 0.14f });
            }
        }
        else if (areaId == "AR02")
        {
            // Act II Crypt: Sealed stair & carved roster monolith above black-water line
            var stair = WorldToScreen(new System.Numerics.Vector2(6, -3), cam);
            DrawRect(new Rect2(stair - new Vector2(22, 18), new Vector2(44, 36)), palette.Wall, filled: true);
            for (int step = 0; step < 4; step++)
            {
                DrawLine(stair + new Vector2(-18, -12 + step * 8), stair + new Vector2(18, -12 + step * 8), UiDesignTokens.TextMuted, 2f);
            }
        }
        else if (areaId == "AR04")
        {
            // Safe Hub: Lit warm sanctuary lamps + 3 Interactive Hub Stations
            for (int i = -2; i <= 2; i += 2)
            {
                var lamp = WorldToScreen(new System.Numerics.Vector2(i * 2.5f, -3.5f), cam);
                DrawRect(new Rect2(lamp - new Vector2(12, 22), new Vector2(24, 30)), palette.Accent, filled: true);
                DrawColoredPolygon([lamp + new Vector2(-12, 8), lamp + new Vector2(12, 8), lamp + new Vector2(36, 48), lamp + new Vector2(-36, 48)], palette.Accent with { A = 0.16f });
            }

            DrawHubStation(new(-4f, 2.5f), cam, font, UiDesignTokens.BeneficialTeal, "Sanctuary Healer [Click]", isChest: false);
            DrawHubStation(new(0f, -3.5f), cam, font, UiDesignTokens.BorderGold, "Caravan Stash [Click / I]", isChest: true);
            DrawHubStation(new(4.5f, 2.5f), cam, font, UiDesignTokens.ResourceEnergyShield, "Riftgate Obelisk [Click / M]", isChest: false);
        }
        else if (areaId == "AR05")
        {
            // Act I Map 1 (The Glass March): Fallglass Spires + Molten Fractures
            System.Numerics.Vector2[] spires = [new(10, -4), new(22, 4), new(34, -3)];
            foreach (var sp in spires)
            {
                var p = WorldToScreen(sp, cam);
                DrawColoredPolygon([p + new Vector2(-8, 4), p + new Vector2(0, -34), p + new Vector2(10, 4)], UiDesignTokens.ResourceEnergyShield with { A = 0.72f });
                DrawLine(p + new Vector2(-16, 8), p + new Vector2(20, -6), palette.Accent with { A = 0.65f }, 2.2f);
            }
        }
        else if (areaId == "AR06")
        {
            // Act I Boss Arena (Cinderwatch Bastion, B02): Ashen Choir Ritual Ring + 4 Cardinal Censer Braziers
            var bossAnchor = map.SpawnPoints.Count > 0 ? map.SpawnPoints[^1] : new System.Numerics.Vector2(44, 0);
            DrawWorldEllipseRing(bossAnchor, 8.5f, cam, UiDesignTokens.TelegraphDanger with { A = 0.65f }, 2.5f);
            DrawWorldEllipseRing(bossAnchor, 9.2f, cam, UiDesignTokens.BorderGold with { A = 0.50f }, 1.6f);
            foreach (var off in new System.Numerics.Vector2[] { new(-7, -7), new(7, -7), new(-7, 7), new(7, 7) })
            {
                var cPt = WorldToScreen(bossAnchor + off, cam);
                DrawCircle(cPt, 7f, UiDesignTokens.TelegraphDanger with { A = 0.75f });
                DrawCircle(cPt, 20f, palette.Accent with { A = 0.16f });
            }
        }
        else if (map.BossId != null || areaId == "AR03")
        {
            var bossAnchor = map.SpawnPoints.Count > 0 ? map.SpawnPoints[^1] : new System.Numerics.Vector2(54, 0);
            DrawWorldEllipseRing(bossAnchor, 8.5f, cam, palette.Accent with { A = 0.65f }, 2.5f);
            DrawWorldEllipseRing(bossAnchor, 9.2f, cam, UiDesignTokens.BorderGold with { A = 0.45f }, 1.5f);
        }
    }

    private void DrawHubStation(
        System.Numerics.Vector2 worldPos,
        System.Numerics.Vector2 cam,
        Font? font,
        Color col,
        string label,
        bool isChest)
    {
        var pt = WorldToScreen(worldPos, cam);
        DrawCircle(pt, 22f, col with { A = 0.16f });
        if (isChest)
        {
            var box = new Rect2(pt - new Vector2(14, 10), new Vector2(28, 20));
            DrawRect(box, UiDesignTokens.SurfaceElevated, filled: true);
            DrawRect(box, col, filled: false, width: 2.2f);
        }
        else
        {
            DrawArc(pt, 16f, 0f, Mathf.Tau, 24, col, 2.4f);
            DrawCircle(pt, 6f, col.Lightened(0.25f));
        }
        if (font != null)
        {
            DrawString(font, pt + new Vector2(-72, -22), label, HorizontalAlignment.Center, 144, 11, col.Lightened(0.2f));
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

        // Boss active AoE telegraph when in Phase 2/3 (`15` §7, `22` §6.1)
        var boss = _session.ActiveMonsters.FirstOrDefault(m => m.Combatant.IsAlive && m.Template.Kind == CombatantKind.Boss);
        int phase = _session.WorldMap.CurrentBossController?.CurrentPhase ?? 1;
        if (boss != null && phase >= 2)
        {
            var telePos = boss.Combatant.Position + new System.Numerics.Vector2(-2.2f, 1.0f);
            DrawWorldFilledEllipse(telePos, 3.2f, cam, UiDesignTokens.TelegraphDanger with { A = 0.28f });
            DrawWorldEllipseRing(telePos, 3.2f, cam, UiDesignTokens.TelegraphDanger, 2.5f);
        }
    }
}

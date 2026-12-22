using Godot;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Stats;
using Rpg.Core.World;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.World;

public partial class PlayableWorldArena : Control
{
    private void DrawCheckpointsExitsAndLoot(System.Numerics.Vector2 cam, Font? font)
    {
        if (_session == null) return;

        // Checkpoint beacon (`22` §6.1 gold-white)
        var cpPt = WorldToScreen(_session.WorldMap.ActiveCheckpoint, cam);
        DrawCircle(cpPt, 14f, UiDesignTokens.InteractableGold with { A = 0.25f });
        DrawArc(cpPt, 14f, 0, Mathf.Tau, 24, UiDesignTokens.InteractableGold, 2.0f);

        // Exit portal (`22` §6.1 gold-white / locked crimson)
        var map = _session.WorldMap.CurrentArea;
        var exitWorld = _session.GetExitPortalWorldPosition();
        if (map != null && exitWorld != null && map.Exits.Count > 0)
        {
            var exPt = WorldToScreen(exitWorld.Value, cam);
            bool unlocked = _session.WorldMap.CanUseExit(map.Exits[0], _session.Catalog.Acts);
            Color ringCol = unlocked ? UiDesignTokens.InteractableGold : UiDesignTokens.TelegraphDanger;
            DrawArc(exPt, 22f, 0, Mathf.Tau, 28, ringCol, 3.0f);
            DrawCircle(exPt, 10f, ringCol with { A = 0.40f });
            if (font != null)
            {
                string nextTarget = _session.GetNextExitAreaId() ?? map.Exits[0].ToAreaId;
                string label = unlocked ? $"Exit -> {nextTarget}" : $"Exit -> {nextTarget} [LOCKED]";
                DrawString(font, exPt + new Vector2(-46, -28), label, HorizontalAlignment.Center, -1, 13, ringCol);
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
                    var tagBg = new Rect2(pos + new Vector2(-barW * 0.7f, -radius - 38f), new Vector2(barW * 1.4f, 17f));
                    DrawRect(tagBg, UiDesignTokens.SurfaceCanvas with { A = 0.78f }, filled: true);
                    DrawString(font, pos + new Vector2(-barW * 0.7f, -radius - 24f), tag, HorizontalAlignment.Center, (int)(barW * 1.4f), 12, isBoss ? UiDesignTokens.TextAccentGold : UiDesignTokens.RarityRare);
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
            DrawRect(new Rect2(pScreen + new Vector2(-56, 18), new Vector2(112, 18)), UiDesignTokens.SurfaceCanvas with { A = 0.80f }, filled: true);
            DrawString(font, pScreen + new Vector2(-56, 32), $"{_session.Player.Name} Lv.{_session.Progression.Level}", HorizontalAlignment.Center, 112, 12, UiDesignTokens.TextPrimary);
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
            if (fn.DelaySeconds > 0f) continue;
            var pt = WorldToScreen(fn.WorldPosition, cam) + new Vector2(0f, -32f);
            Color col = fn.IsImmune
                ? UiDesignTokens.ResourceEnergyShield
                : fn.IsCritical
                    ? UiDesignTokens.TextAccentGold
                    : fn.IsDot
                        ? UiDesignTokens.DamageDotViolet
                        : UiDesignTokens.TextPrimary;
            int fontSize = fn.IsCritical ? 18 : 13;
            DrawString(font, pt + new Vector2(1, 1), fn.Text, HorizontalAlignment.Center, -1, fontSize, Colors.Black);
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

    private void DrawIsoPillar(System.Numerics.Vector2 worldPos, Color col, System.Numerics.Vector2 cam, float heightPx, Texture2D? surfaceTex = null)
    {
        var b = WorldToScreen(worldPos, cam);
        Vector2 top = b - new Vector2(0, heightPx);
        Vector2[] leftFace = [b + new Vector2(-14, -7), b, top, top + new Vector2(-14, -7)];
        Vector2[] rightFace = [b, b + new Vector2(14, -7), top + new Vector2(14, -7), top];
        Vector2[] roof = [top + new Vector2(0, -14), top + new Vector2(14, -7), top, top + new Vector2(-14, -7)];
        DrawColoredPolygon(leftFace, col.Darkened(0.18f));
        DrawColoredPolygon(rightFace, col.Darkened(0.34f));
        DrawColoredPolygon(roof, col.Lightened(0.16f));
        if (surfaceTex != null)
        {
            Vector2[] uvs = [new(0f, 0f), new(1f, 0f), new(1f, 1f), new(0f, 1f)];
            Color leftTint = new(0.75f, 0.75f, 0.78f, 0.55f);
            Color rightTint = new(0.55f, 0.55f, 0.60f, 0.55f);
            Color roofTint = new(0.95f, 0.95f, 0.95f, 0.60f);
            DrawPolygon(leftFace, [leftTint, leftTint, leftTint, leftTint], uvs, surfaceTex);
            DrawPolygon(rightFace, [rightTint, rightTint, rightTint, rightTint], uvs, surfaceTex);
            DrawPolygon(roof, [roofTint, roofTint, roofTint, roofTint], uvs, surfaceTex);
        }
        DrawPolyline([roof[0], roof[1], roof[2], roof[3], roof[0]], col.Lightened(0.32f), 1.2f);
        DrawLine(b, top, col.Lightened(0.24f), 1.2f);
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

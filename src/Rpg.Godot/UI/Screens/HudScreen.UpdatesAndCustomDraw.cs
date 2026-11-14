using Godot;
using Rpg.Core.Common;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;
using Rpg.Godot.World;

namespace Rpg.Godot.UI.Screens;

public partial class HudScreen : UiScreenBase
{
    protected override void OnSessionBound(GameSessionController session)
    {
        RefreshLiveCombatHud(session);

        foreach (var ch in _skillSlotsRow.GetChildren()) ch.QueueFree();
        for (int i = 1; i <= RuntimeConfig.MaxSkillBarSlots; i++)
        {
            int slotIndex = i;
            var composed = session.GetComposedSlotSkill(slotIndex);
            string label = composed != null
                ? $"{slotIndex}: {Loc.Key(composed.BaseSkill.Name)}\n{composed.PreviewEstimatedDps:F0} DPS"
                : $"[{slotIndex}]\nEmpty";
            Color accent = composed != null
                ? UiDesignTokens.GetDamageTypeColor(composed.BaseSkill.DamageType)
                : UiDesignTokens.BorderSubtle;
            var btn = new Button { Text = label, CustomMinimumSize = new Vector2(107, 56), ClipText = true, FocusMode = FocusModeEnum.None };
            if (composed != null && AssetRegistry.TryLoadTexture2D(composed.BaseSkill.Id, out var skTex) && skTex != null)
            {
                btn.Icon = skTex;
                btn.ExpandIcon = true;
            }
            UiDesignTokens.ApplyBeveledButtonTheme(btn, accent, UiDesignTokens.SurfacePanel, null, padX: 4, padY: 2);
            btn.Pressed += () =>
            {
                if (Session == null) return;
                Session.CastSlotSkillAtTarget(slotIndex);
                if (!Session.IsRealTimeMode)
                {
                    Session.StepSimulationTicks(12);
                }
                RefreshLiveCombatHud(Session);
            };
            _skillSlotsRow.AddChild(btn);
        }
    }

    private void RefreshLiveCombatHud(GameSessionController session)
    {
        _worldArena.BindSession(session);
        _minimapRadar.QueueRedraw();
        _lifeGlobeCanvas.QueueRedraw();
        _manaGlobeCanvas.QueueRedraw();
        _xpSegmentOverlay.QueueRedraw();
        _bossTickOverlay.QueueRedraw();

        var p = session.Player;
        _conBar.MaxValue = Math.Max(1, p.MaxHealth);
        _conBar.Value = p.Health;
        _hpGlobeLabel.Text = $"HP {p.Health:F0}/{p.MaxHealth:F0}";
        _esGlobeLabel.Text = $"ES {p.EnergyShield:F0}/{p.MaxEnergyShield:F0}";

        _manaMiniBar.MaxValue = Math.Max(1, p.MaxMana);
        _manaMiniBar.Value = p.Mana;
        _manaGlobeLabel.Text = $"MP {p.Mana:F0}/{p.MaxMana:F0}";

        double xpNorm = session.Progression.GetNormalizedLevelProgress();
        _xpBar.Value = xpNorm;
        _xpLevelLabel.Text = $"Lv.{session.Progression.Level} ({xpNorm * 100.0:F0}%)";
        _realTimeToggleBtn.Text = session.IsRealTimeMode ? "RT: 60Hz" : "RT: OFF";
        _buildToggleBtn.Text = $"{session.ActiveBuildArchetype}";

        string areaId = session.WorldMap.CurrentArea?.Id ?? "AR01";
        string areaName = session.WorldMap.CurrentArea != null ? Loc.Key(session.WorldMap.CurrentArea.Name) : "Ashen Fields";
        string stage = areaId switch
        {
            "AR01" => session.WorldMap.CompletedActIds.Contains("ACT01") ? "ACT I" : "PROLOGUE INTRO",
            "AR04" => "SAFE HUB",
            "AR02" => "ACT II",
            "AR03" => "ACT III BOSS",
            _ => "ZONE"
        };
        int mods = session.WorldMap.ActiveMapModifiers.Count;
        _mapLabel.Text = $"[{stage}] {areaName} (Lv.{session.WorldMap.EffectiveMonsterLevel})\nMods: {mods} | Foes: {session.ActiveMonsters.Count(m => m.Combatant.IsAlive)}";

        var boss = session.ActiveMonsters.FirstOrDefault(m => m.Template.Kind == CombatantKind.Boss);
        if (boss != null)
        {
            int phase = session.WorldMap.CurrentBossController?.CurrentPhase ?? 1;
            string imm = boss.Combatant.IsImmuneToDamage ? " [WARD IMMUNE]" : "";
            _bossHpBar.Visible = true;
            _bossHpBar.MaxValue = boss.Combatant.MaxHealth;
            _bossHpBar.Value = boss.Combatant.Health;
            _bossLabel.Text = $"{Loc.Key(boss.Template.Name)} — {boss.Combatant.Health:F0}/{boss.Combatant.MaxHealth:F0} (Phase {phase}/3){imm}";
            var res = boss.Combatant.Derived.Resistances;
            _bossResistLabel.Text =
                $"RES: PHYS {Val(res, DamageType.Physical):F0}% | FIRE {Val(res, DamageType.Fire):F0}% | COLD {Val(res, DamageType.Cold):F0}% | LIGHT {Val(res, DamageType.Lightning):F0}% | ACID {Val(res, DamageType.Acid):F0}% | CHAOS {Val(res, DamageType.Chaos):F0}%";
        }
        else
        {
            _bossHpBar.Visible = false;
            _bossLabel.Text = $"{areaName} — Sanctuary / Cleared Zone (Riftgates Active)";
            _bossResistLabel.Text = "ZONE STATUS: RIFTGATE ONLINE · PORTALS UNLOCKED";
        }

        foreach (var ch in _statusRow.GetChildren()) ch.QueueFree();
        AddStatusBadge(
            session.ActiveBuildArchetype == "ASSASSIN" ? "Shadow Veil (+25% Crit)" : "Arcane Aegis (+ES)",
            UiDesignTokens.BeneficialTeal);
        if (!string.IsNullOrEmpty(_flaskToast))
        {
            AddStatusBadge(_flaskToast, UiDesignTokens.BorderGold);
        }
        foreach (var st in session.DoTs.GetEffectsOnTarget(p.Id))
        {
            AddStatusBadge($"{Loc.Key(st.Name)} {st.RemainingSeconds:F1}s", UiDesignTokens.DamageDotViolet);
        }

        if (!p.IsAlive && Visible)
        {
            session.IsRealTimeMode = false;
            NavigateRequested?.Invoke("Death");
        }
    }

    private void AddStatusBadge(string text, Color border)
    {
        var pill = new PanelContainer();
        pill.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceCanvas, border, 3, 5));
        var lbl = new Label { Text = text };
        lbl.AddThemeColorOverride("font_color", border.Lightened(0.30f));
        pill.AddChild(lbl);
        _statusRow.AddChild(pill);
    }

    private static float Val(IReadOnlyDictionary<DamageType, float> map, DamageType dt)
        => map.TryGetValue(dt, out float v) ? v : 0f;

    private void OnDrawLifeGlobe()
    {
        var size = _lifeGlobeCanvas.Size;
        var center = size * 0.5f;
        float radius = Math.Min(size.X, size.Y) * 0.44f;
        float hpPct = Session != null ? Math.Clamp(Session.Player.Health / Math.Max(1f, Session.Player.MaxHealth), 0f, 1f) : 1f;
        float esPct = Session != null && Session.Player.MaxEnergyShield > 0f
            ? Math.Clamp(Session.Player.EnergyShield / Session.Player.MaxEnergyShield, 0f, 1f) : 0f;

        // Glass bowl background
        _lifeGlobeCanvas.DrawCircle(center, radius, UiDesignTokens.SurfaceCanvas);

        // Filled crimson life fluid (clipped polygon rows)
        DrawGlobeFluid(_lifeGlobeCanvas, center, radius - 3f, hpPct, UiDesignTokens.ResourceHealth, new Color(0.95f, 0.34f, 0.30f, 0.90f));

        // PoE / Last Epoch outer cyan Energy Shield crescent
        if (esPct > 0.01f)
        {
            _lifeGlobeCanvas.DrawArc(center, radius + 3.5f, -MathF.PI * 0.5f, -MathF.PI * 0.5f + MathF.Tau * esPct, 32, UiDesignTokens.ResourceEnergyShield.Lightened(0.25f), 4.0f);
        }

        // Brass cage ring & meridian rivets
        _lifeGlobeCanvas.DrawArc(center, radius, 0f, MathF.Tau, 40, UiDesignTokens.BorderGold, 3.0f);
        _lifeGlobeCanvas.DrawArc(center, radius - 4f, -MathF.PI * 0.85f, -MathF.PI * 0.40f, 16, new Color(1f, 0.95f, 0.90f, 0.35f), 2.5f);
        _lifeGlobeCanvas.DrawArc(center, radius * 0.72f, 0f, MathF.Tau, 24, UiDesignTokens.BorderSubtle with { A = 0.45f }, 1.0f);
    }

    private void OnDrawManaGlobe()
    {
        var size = _manaGlobeCanvas.Size;
        var center = size * 0.5f;
        float radius = Math.Min(size.X, size.Y) * 0.46f;
        float mpPct = Session != null ? Math.Clamp(Session.Player.Mana / Math.Max(1f, Session.Player.MaxMana), 0f, 1f) : 1f;

        _manaGlobeCanvas.DrawCircle(center, radius, UiDesignTokens.SurfaceCanvas);
        DrawGlobeFluid(_manaGlobeCanvas, center, radius - 2f, mpPct, UiDesignTokens.ResourceMana, new Color(0.36f, 0.66f, 0.98f, 0.90f));
        _manaGlobeCanvas.DrawArc(center, radius, 0f, MathF.Tau, 32, UiDesignTokens.BorderGold, 2.5f);
    }

    private static void DrawGlobeFluid(Control canvas, Vector2 center, float radius, float fillPct, Color bodyColor, Color surfaceGlow)
    {
        if (fillPct <= 0.01f) return;
        float fillTopY = center.Y + radius - (2f * radius * fillPct);
        var pts = new List<Vector2>();
        const int steps = 28;
        for (int i = 0; i <= steps; i++)
        {
            float a = MathF.PI * (float)i / steps; // bottom semicircle 0..PI, mirrored cleanly
            float x = center.X + MathF.Cos(a) * radius;
            float yBottom = center.Y + MathF.Sin(a) * radius;
            if (yBottom >= fillTopY)
            {
                pts.Add(new Vector2(x, yBottom));
            }
        }
        // Scanline horizontal bands give rock-solid convex circle-chord fill in Godot `_Draw`
        int bandCount = 24;
        for (int b = 0; b < bandCount; b++)
        {
            float y = Mathf.Lerp(fillTopY, center.Y + radius, (b + 0.5f) / bandCount);
            float dy = y - center.Y;
            float halfW = MathF.Sqrt(Math.Max(0f, radius * radius - dy * dy));
            if (halfW > 0.5f)
            {
                Color tint = b == 0 ? surfaceGlow : bodyColor.Darkened(b / (float)bandCount * 0.35f);
                canvas.DrawLine(new Vector2(center.X - halfW, y), new Vector2(center.X + halfW, y), tint, (2f * radius / bandCount) + 0.9f);
            }
        }
    }

    private void OnDrawXpSegments()
    {
        var rect = new Rect2(Vector2.Zero, _xpSegmentOverlay.Size);
        for (int s = 1; s < 10; s++)
        {
            float x = rect.Size.X * (s / 10f);
            _xpSegmentOverlay.DrawLine(new Vector2(x, 0), new Vector2(x, rect.Size.Y), UiDesignTokens.SurfaceCanvas, 2.0f);
        }
    }

    private void OnDrawBossPhaseTicks()
    {
        if (!_bossHpBar.Visible) return;
        var s = _bossTickOverlay.Size;
        foreach (float frac in new[] { 0.35f, 0.70f })
        {
            float x = s.X * frac;
            _bossTickOverlay.DrawLine(new Vector2(x, 0), new Vector2(x, s.Y), UiDesignTokens.BorderGold, 2.2f);
        }
    }

    private void OnDrawMinimapRadar()
    {
        var rect = new Rect2(Vector2.Zero, _minimapRadar.Size);
        _minimapRadar.DrawRect(rect, UiDesignTokens.SurfaceCanvas, filled: true);
        _minimapRadar.DrawRect(rect, UiDesignTokens.BorderGold, filled: false, width: 1.5f);

        var center = rect.Size * 0.5f;
        float ringR = Math.Min(rect.Size.X, rect.Size.Y) * 0.43f;
        _minimapRadar.DrawArc(center, ringR, 0f, MathF.Tau, 8, UiDesignTokens.BorderSubtle, 1.5f);
        _minimapRadar.DrawLine(new Vector2(center.X, 4), new Vector2(center.X, 12), UiDesignTokens.TextAccentGold, 1.5f);
        _minimapRadar.DrawLine(new Vector2(center.X, rect.Size.Y - 12), new Vector2(center.X, rect.Size.Y - 4), UiDesignTokens.BorderSubtle, 1.2f);
        UiDesignTokens.DrawCornerBrackets(_minimapRadar, rect, UiDesignTokens.BorderGold, 10f, 1.8f);

        if (Session == null) return;
        const float mapScale = 2.6f;

        foreach (var hz in Session.HazardSystem.Zones)
        {
            var rel = hz.Center - Session.Player.Position;
            var pt = center + new Vector2(rel.X * mapScale, rel.Y * mapScale);
            if (rect.HasPoint(pt)) _minimapRadar.DrawCircle(pt, 4.2f, UiDesignTokens.TelegraphDanger with { A = 0.55f });
        }

        foreach (var m in Session.ActiveMonsters)
        {
            if (!m.Combatant.IsAlive) continue;
            var rel = m.Combatant.Position - Session.Player.Position;
            var pt = center + new Vector2(rel.X * mapScale, rel.Y * mapScale);
            if (!rect.HasPoint(pt)) continue;
            bool isBoss = m.Template.Kind == CombatantKind.Boss;
            _minimapRadar.DrawCircle(pt, isBoss ? 5.5f : 2.8f, isBoss ? UiDesignTokens.TextAccentGold : UiDesignTokens.TelegraphDanger);
        }

        _minimapRadar.DrawCircle(center, 4.2f, UiDesignTokens.BeneficialTeal);
    }

    private Button MakeQuickBtn(string text, string target)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(74, 56), ClipText = true, FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(b, UiDesignTokens.BorderGold, null, null, padX: 3, padY: 2);
        b.Pressed += () => NavigateRequested?.Invoke(target);
        return b;
    }
}

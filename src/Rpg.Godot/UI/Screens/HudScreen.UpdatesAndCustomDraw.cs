using Godot;
using Rpg.Core.Common;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.World;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;
using Rpg.Godot.World;

namespace Rpg.Godot.UI.Screens;

public partial class HudScreen : UiScreenBase
{
    private void BuildQuestAndCastOverlays()
    {
        var questPanel = new PanelContainer { Name = "QuestTrackerPanel", Position = new Vector2(1540, 336), Size = new Vector2(356, 114) };
        questPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderSubtle, 7));
        AddChild(questPanel);
        var qStack = new VBoxContainer();
        qStack.AddThemeConstantOverride("separation", 4);
        questPanel.AddChild(qStack);
        var qTop = new HBoxContainer();
        qTop.AddThemeConstantOverride("separation", 6);
        qStack.AddChild(qTop);
        _questHeaderLabel = new Label { Text = "CAMPAIGN OBJECTIVE", CustomMinimumSize = new Vector2(210, 22), ClipText = true };
        _questHeaderLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        qTop.AddChild(_questHeaderLabel);
        _windupToggleBtn = new Button { Text = "Windup: OFF", CustomMinimumSize = new Vector2(120, 24), ClipText = true, FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(_windupToggleBtn, UiDesignTokens.BorderSubtle, null, null, padX: 3, padY: 1);
        _windupToggleBtn.Pressed += () => { if (Session != null) { Session.UseCastWindup = !Session.UseCastWindup; RefreshLiveCombatHud(Session); } };
        qTop.AddChild(_windupToggleBtn);
        _questObjectiveLabel = new Label { Text = "Loading...", AutowrapMode = TextServer.AutowrapMode.Word };
        _questObjectiveLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextPrimary);
        qStack.AddChild(_questObjectiveLabel);

        _castPanel = new PanelContainer { Name = "CastWindupPanel", Position = new Vector2(760, 822), Size = new Vector2(400, 34), Visible = false };
        _castPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.TextAccentGold, 4, 4));
        AddChild(_castPanel);
        _castBar = new ProgressBar { MinValue = 0, MaxValue = 1, Value = 0, ShowPercentage = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        UiDesignTokens.ApplyResourceBarStyle(_castBar, UiDesignTokens.TextAccentGold, UiDesignTokens.SurfaceCanvas);
        _castPanel.AddChild(_castBar);
        _castLabel = new Label { Text = "Channeling...", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        _castLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextPrimary);
        _castPanel.AddChild(_castLabel);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        _skillButtons.Clear();
        foreach (var ch in _skillSlotsRow.GetChildren()) ch.QueueFree();
        for (int i = 1; i <= RuntimeConfig.MaxSkillBarSlots; i++)
        {
            int slotIndex = i;
            var composed = session.GetComposedSlotSkill(slotIndex);
            string shortName = Loc.Key(composed?.BaseSkill.Name ?? "Empty");
            Color accent = composed != null ? UiDesignTokens.GetDamageTypeColor(composed.BaseSkill.DamageType) : UiDesignTokens.BorderSubtle;
            var btn = new Button { Text = composed == null ? $"[{slotIndex}]\nEmpty" : string.Empty, CustomMinimumSize = new Vector2(107, 56), ClipText = true, FocusMode = FocusModeEnum.None };
            UiDesignTokens.ApplyBeveledButtonTheme(btn, accent, UiDesignTokens.SurfacePanel, null, padX: 4, padY: 2);
            if (composed != null)
            {
                var stack = new VBoxContainer { Position = new Vector2(4, 3), Size = new Vector2(99, 50), MouseFilter = MouseFilterEnum.Ignore };
                stack.AddThemeConstantOverride("separation", 2);
                var topRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
                topRow.AddThemeConstantOverride("separation", 4);
                if (AssetRegistry.TryLoadTexture2D(composed.BaseSkill.Id, out var skTex) && skTex != null)
                    topRow.AddChild(new TextureRect { Texture = skTex, CustomMinimumSize = new Vector2(20, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore });
                var topLbl = new Label { Name = "TopStat", Text = $"[{slotIndex}] {composed.PreviewEstimatedDps:F0} DPS", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
                topLbl.AddThemeFontSizeOverride("font_size", 11);
                topLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
                topRow.AddChild(topLbl);
                var nameLbl = new Label { Name = "SkillTitle", Text = shortName, CustomMinimumSize = new Vector2(99, 22), ClipText = true, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
                nameLbl.AddThemeFontSizeOverride("font_size", 11);
                nameLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextPrimary);
                stack.AddChild(topRow);
                stack.AddChild(nameLbl);
                btn.AddChild(stack);
            }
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
            _skillButtons[slotIndex] = btn;
            _skillSlotsRow.AddChild(btn);
        }

        RefreshLiveCombatHud(session);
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

        _vitalsHeaderLabel.Text = Loc.Key("loc.ui.hud.vitals");
        _questHeaderLabel.Text = Loc.Key("loc.ui.hud.quest_header");
        _questObjectiveLabel.Text = session.GetActiveQuestObjectiveText();
        _windupToggleBtn.Text = session.UseCastWindup ? "Windup: ON" : "Windup: OFF";

        double now = session.Clock.ElapsedSeconds;
        foreach (var kv in _skillButtons)
        {
            var composed = session.GetComposedSlotSkill(kv.Key);
            if (composed == null || kv.Value.FindChild("TopStat", true, false) is not Label topLbl) continue;
            float cd = session.SkillExecutor.GetCooldownRemaining(p.Id, composed.BaseSkill.Id, now);
            bool onCd = cd > 0.05f;
            topLbl.Text = onCd ? $"[{kv.Key}] {cd:F1}s CD" : $"[{kv.Key}] {composed.PreviewEstimatedDps:F0} DPS";
            topLbl.AddThemeColorOverride("font_color", onCd ? UiDesignTokens.TextAccentGold : UiDesignTokens.TextMuted);
        }
        foreach (var kv in _flaskButtons)
        {
            string key = _flaskKeys.GetValueOrDefault(kv.Key, "F");
            bool onCd = session.FlaskCooldownUntil.TryGetValue(kv.Key, out double readyAt) && readyAt > now;
            kv.Value.Text = onCd ? $"[{key}] {readyAt - now:F1}s" : $"[{key}] {kv.Key}";
        }

        var activeCast = session.SkillExecutor.GetActiveCast(p.Id);
        _castPanel.Visible = activeCast != null;
        if (activeCast != null)
        {
            double dur = Math.Max(0.01, activeCast.CompletesAt - activeCast.StartedAt);
            _castBar.Value = Math.Clamp((now - activeCast.StartedAt) / dur, 0.0, 1.0);
            _castLabel.Text = $"{Loc.Key(activeCast.Skill.Name)} ({Math.Max(0.0, activeCast.CompletesAt - now):F2}s)";
        }

        string areaId = session.WorldMap.CurrentArea?.Id ?? "AR01";
        string areaName = session.WorldMap.CurrentArea != null ? Loc.Key(session.WorldMap.CurrentArea.Name) : "Ashen Fields";
        string stage = areaId switch
        {
            "AR01" => session.WorldMap.CompletedActIds.Contains("ACT01") ? "ACT I" : "PROLOGUE INTRO",
            "AR04" => "SAFE HUB",
            "AR05" => "ACT I (1/2)",
            "AR06" => "ACT I BOSS",
            "AR02" => "ACT II",
            "AR07" => "ACT II BOSS",
            "AR08" => "ACT III",
            "AR03" => "ACT III BOSS",
            "AR09" or "AR10" or "AR11" or "AR12" or "AR13" or "AR14" => "ENDGAME",
            _ => "ZONE"
        };
        int mods = session.WorldMap.ActiveMapModifiers.Count;
        int foes = session.ActiveMonsters.Count(m => m.Combatant.IsAlive);
        _mapLabel.Text = $"[{stage}] {areaName} (Lv.{session.WorldMap.EffectiveMonsterLevel})\nMods: {mods} | Foes: {foes}";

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
            _bossLabel.Text = foes > 0 ? $"{areaName} — Hostile Sector ({foes} Foes Active)" : $"{areaName} — Sanctuary / Cleared Zone (Riftgates Active)";
            _bossResistLabel.Text = foes > 0 ? "SECTOR STATUS: CLEAR HOSTILE PACKS TO SECURE RIFTGATE" : "ZONE STATUS: RIFTGATE ONLINE · PORTALS UNLOCKED";
        }

        foreach (var ch in _statusRow.GetChildren()) ch.QueueFree();
        string auraText = session.ActiveBuildArchetype switch
        {
            "ASSASSIN" => "Shadow Veil (+25% Crit)",
            "VANGUARD" => "Vanguard Bastion (+Armor)",
            _ => "Arcane Aegis (+ES)"
        };
        AddStatusBadge(auraText, UiDesignTokens.BeneficialTeal);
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
        if (AssetRegistry.TryLoadTexture2D("UI_GLOBE_MASK", out var maskTex) && maskTex != null)
        {
            _lifeGlobeCanvas.DrawTextureRect(maskTex, new Rect2(center - new Vector2(radius, radius), new Vector2(radius * 2f, radius * 2f)), false, new Color(1f, 1f, 1f, 0.22f));
        }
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
        if (AssetRegistry.TryLoadTexture2D("UI_GLOBE_MASK", out var maskTex) && maskTex != null)
        {
            _manaGlobeCanvas.DrawTextureRect(maskTex, new Rect2(center - new Vector2(radius, radius), new Vector2(radius * 2f, radius * 2f)), false, new Color(1f, 1f, 1f, 0.22f));
        }
        _manaGlobeCanvas.DrawArc(center, radius, 0f, MathF.Tau, 32, UiDesignTokens.BorderGold, 2.5f);
    }

    private static void DrawGlobeFluid(Control canvas, Vector2 center, float radius, float fillPct, Color bodyColor, Color surfaceGlow)
    {
        if (fillPct <= 0.01f) return;
        float fillTopY = center.Y + radius - (2f * radius * fillPct);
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
        const float mapScale = 2.8f;

        // Draw explored procedural tiles with Fog-of-War (`Explored` grid)
        if (Session.WorldMap.CurrentMapInstance is { } mapInst)
        {
            float cellPx = mapScale;
            for (int gx = 0; gx < mapInst.Width; gx++)
            {
                for (int gy = 0; gy < mapInst.Height; gy++)
                {
                    if (!mapInst.Explored[gx, gy]) continue;
                    var t = mapInst.Tiles[gx, gy];
                    if (t == MapTileType.Void) continue;

                    var cellWorld = mapInst.GridToWorldCenter(gx, gy);
                    var rel = cellWorld - Session.Player.Position;
                    var pt = center + new Vector2(rel.X * mapScale, rel.Y * mapScale);
                    if (!rect.HasPoint(pt)) continue;

                    Color tileCol = t switch
                    {
                        MapTileType.Wall => UiDesignTokens.BorderSubtle with { A = 0.80f },
                        MapTileType.SecretWall => UiDesignTokens.InteractableGold with { A = 0.85f },
                        MapTileType.BossDoor => Session.WorldMap.IsBossDoorLocked
                            ? UiDesignTokens.TelegraphDanger with { A = 0.85f }
                            : UiDesignTokens.BeneficialTeal with { A = 0.65f },
                        MapTileType.HazardWater => UiDesignTokens.ResourceMana.Darkened(0.4f) with { A = 0.6f },
                        _ => new Color(0.26f, 0.25f, 0.28f, 0.65f)
                    };
                    _minimapRadar.DrawRect(new Rect2(pt - new Vector2(cellPx * 0.5f, cellPx * 0.5f), new Vector2(cellPx + 0.5f, cellPx + 0.5f)), tileCol, true);
                }
            }

            foreach (var obj in mapInst.Interactives)
            {
                if (obj.IsActivated) continue;
                var (ogx, ogy) = mapInst.WorldToGrid(obj.Position);
                if (!mapInst.InBounds(ogx, ogy) || !mapInst.Explored[ogx, ogy]) continue;
                var rel = obj.Position - Session.Player.Position;
                var pt = center + new Vector2(rel.X * mapScale, rel.Y * mapScale);
                if (!rect.HasPoint(pt)) continue;
                Color iconCol = obj.Kind == MapInteractiveKind.DevotionShrine
                    ? UiDesignTokens.ResourceEnergyShield
                    : UiDesignTokens.InteractableGold;
                _minimapRadar.DrawCircle(pt, 3.6f, iconCol);
            }

            var exitRel = mapInst.ExitPortalPosition - Session.Player.Position;
            var exitPt = center + new Vector2(exitRel.X * mapScale, exitRel.Y * mapScale);
            if (rect.HasPoint(exitPt))
            {
                _minimapRadar.DrawArc(exitPt, 4.5f, 0f, MathF.Tau, 12, UiDesignTokens.InteractableGold, 2.0f);
            }
        }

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

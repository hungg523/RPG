using Godot;
using Rpg.Core.Common;
using Rpg.Core.Skills;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI.Screens;

public partial class SkillsScreen : UiScreenBase
{
    public override string ScreenId => "Skills";
    public event Action? CloseRequested;

    private VBoxContainer _skillRoster = null!;
    private VBoxContainer _socketComposer = null!;
    private VBoxContainer _supportStash = null!;
    private VBoxContainer _previewInspector = null!;
    private int _selectedSlot = 1;

    protected override void BuildScreenUi()
    {
        var bg = new ColorRect { Color = UiDesignTokens.SurfaceCanvas };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        // Left Column: Mastery Bar + Skill Roster (`X=48..496`)
        var rosterPanel = new PanelContainer { Name = "ActiveSkillsList", Position = new Vector2(48, 96), Size = new Vector2(448, 900) };
        rosterPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 10));
        AddChild(rosterPanel);
        _skillRoster = new VBoxContainer();
        _skillRoster.AddThemeConstantOverride("separation", 6);
        rosterPanel.AddChild(_skillRoster);

        // Center Top: PoE 4-Socket Linked Skill Chain (`X=516..1372, Y=96..552`)
        var socketPanel = new PanelContainer { Name = "SocketComposerPanel", Position = new Vector2(516, 96), Size = new Vector2(856, 456) };
        socketPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold, 10));
        AddChild(socketPanel);
        _socketComposer = new VBoxContainer();
        _socketComposer.AddThemeConstantOverride("separation", 8);
        socketPanel.AddChild(_socketComposer);

        // Center Bottom: 2-Column Support Gem Compatibility Matrix (`X=516..1372, Y=568..996`)
        var stashPanel = new PanelContainer { Name = "SupportStashPanel", Position = new Vector2(516, 568), Size = new Vector2(856, 428) };
        stashPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderSubtle, 10));
        AddChild(stashPanel);
        _supportStash = new VBoxContainer();
        _supportStash.AddThemeConstantOverride("separation", 6);
        stashPanel.AddChild(_supportStash);

        // Right Column: Last Epoch / PoB Live DPS Telemetry (`X=1392..1872`)
        var prevPanel = new PanelContainer { Name = "SkillPreviewInspector", Position = new Vector2(1392, 96), Size = new Vector2(480, 900) };
        prevPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 10));
        AddChild(prevPanel);
        _previewInspector = new VBoxContainer();
        _previewInspector.AddThemeConstantOverride("separation", 8);
        prevPanel.AddChild(_previewInspector);

        var closeBtn = new Button { Text = "Close [K / ESC]", Position = new Vector2(48, 36), Size = new Vector2(160, 42), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(closeBtn, UiDesignTokens.BorderGold);
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        AddChild(closeBtn);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        if (!session.SkillBar.TryGetValue(_selectedSlot, out var slotInfo))
            slotInfo = ("SKL001", []);

        var activeSkill = session.Catalog.Skills[slotInfo.SkillId];
        var activeSups = slotInfo.SupportIds.Where(session.Catalog.Supports.ContainsKey).Select(id => session.Catalog.Supports[id]).ToList();
        var composed = SkillComposer.Compose(activeSkill, activeSups, session.Player, session.Equipment.GetEquippedWeaponAverageDamage());

        // 1. Left Column: Mastery Thermometer + Slot Picker + Active Skills
        foreach (var c in _skillRoster.GetChildren()) c.QueueFree();
        _skillRoster.AddThemeConstantOverride("separation", 5);
        int masteryRank = Math.Clamp(session.PassiveTree.AllocatedNodeIds.Count * 4 + session.Progression.Level, 1, 50);
        var mastHdr = new Label { Text = $"{Loc.Key("loc.ui.skills.mastery")} · RANK {masteryRank} / 50" };
        mastHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _skillRoster.AddChild(mastHdr);

        var mastBar = new ProgressBar { MinValue = 0, MaxValue = 50, Value = masteryRank, CustomMinimumSize = new Vector2(420, 18) };
        UiDesignTokens.ApplyResourceBarStyle(mastBar, UiDesignTokens.BorderGold);
        _skillRoster.AddChild(mastBar);

        var slotHdr = new Label { Text = $"EDITING HOTBAR SLOT [{_selectedSlot}]:" };
        slotHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        _skillRoster.AddChild(slotHdr);

        var slotGrid = new GridContainer { Columns = 4 };
        slotGrid.AddThemeConstantOverride("h_separation", 6);
        slotGrid.AddThemeConstantOverride("v_separation", 4);
        _skillRoster.AddChild(slotGrid);
        for (int s = 1; s <= RuntimeConfig.MaxSkillBarSlots; s++)
        {
            int slotNum = s;
            bool bound = session.SkillBar.ContainsKey(slotNum);
            var sb = new Button { Text = $"Slot {slotNum}", CustomMinimumSize = new Vector2(98, 30), ClipText = true, FocusMode = FocusModeEnum.None };
            Color sCol = slotNum == _selectedSlot
                ? UiDesignTokens.TextAccentGold
                : bound ? UiDesignTokens.BorderGold : UiDesignTokens.BorderSubtle;
            UiDesignTokens.ApplyBeveledButtonTheme(sb, sCol, slotNum == _selectedSlot ? UiDesignTokens.SurfaceHeader : null, padX: 3, padY: 2);
            sb.Pressed += () => { _selectedSlot = slotNum; OnSessionBound(session); };
            slotGrid.AddChild(sb);
        }

        var rosterTitle = new Label { Text = Loc.Key("loc.ui.skills.roster") };
        rosterTitle.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _skillRoster.AddChild(rosterTitle);

        foreach (var sk in session.Catalog.Skills.Values.OrderBy(s => s.Id, StringComparer.Ordinal))
        {
            bool selected = sk.Id == activeSkill.Id;
            Color dtColor = UiDesignTokens.GetDamageTypeColor(sk.DamageType);
            var btn = new Button
            {
                Text = $"{sk.Id}: {Loc.Key(sk.Name)} [{sk.DamageType}]",
                Alignment = HorizontalAlignment.Left,
                ClipText = true,
                CustomMinimumSize = new Vector2(420, 36),
                FocusMode = FocusModeEnum.None
            };
            if (AssetRegistry.TryLoadTexture2D(sk.Id, out var skTex) && skTex != null)
            {
                btn.Icon = skTex;
                btn.ExpandIcon = true;
            }
            UiDesignTokens.ApplyBeveledButtonTheme(btn, selected ? UiDesignTokens.TextAccentGold : dtColor, selected ? UiDesignTokens.SurfaceHeader : UiDesignTokens.SurfaceCanvas, selected ? UiDesignTokens.TextAccentGold : UiDesignTokens.TextPrimary);
            btn.Pressed += () =>
            {
                session.SkillBar[_selectedSlot] = (sk.Id, session.SkillBar.TryGetValue(_selectedSlot, out var e) ? e.SupportIds : []);
                OnSessionBound(session);
            };
            _skillRoster.AddChild(btn);
        }

        // 2. Center Top: PoE 4-Socket Linked Skill Chain
        foreach (var c in _socketComposer.GetChildren()) c.QueueFree();
        var compHdr = new Label { Text = $"POE LINKED SKILL CHAIN — SLOT {_selectedSlot}: {Loc.Key(activeSkill.Name)} (Max {RuntimeConfig.MaxSkillSockets} Links)" };
        compHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _socketComposer.AddChild(compHdr);

        var chainCanvas = new Control { CustomMinimumSize = new Vector2(820, 230) };
        chainCanvas.Draw += () => DrawLinkedGemChain(chainCanvas, activeSkill, activeSups);
        _socketComposer.AddChild(chainCanvas);

        var sockRow = new HBoxContainer();
        sockRow.AddThemeConstantOverride("separation", 6);
        _socketComposer.AddChild(sockRow);
        for (int i = 0; i < RuntimeConfig.MaxSkillSockets; i++)
        {
            int idx = i;
            bool hasSup = i < activeSups.Count;
            string supText = hasSup ? $"S{i + 1}: {Loc.Key(activeSups[i].Name)} [X]" : $"Socket {i + 1}: Empty";
            var sBtn = new Button
            {
                Text = supText,
                CustomMinimumSize = new Vector2(272, 46),
                ClipText = true,
                Disabled = !hasSup,
                FocusMode = FocusModeEnum.None
            };
            if (hasSup && AssetRegistry.TryLoadTexture2D(activeSups[idx].Id, out var sTex) && sTex != null)
            {
                sBtn.Icon = sTex;
                sBtn.ExpandIcon = true;
            }
            UiDesignTokens.ApplyBeveledButtonTheme(sBtn, hasSup ? UiDesignTokens.BeneficialTeal : UiDesignTokens.BorderSubtle, padX: 5, padY: 2);
            if (hasSup)
            {
                string supId = activeSups[idx].Id;
                sBtn.Pressed += () =>
                {
                    if (session.SkillBar.TryGetValue(_selectedSlot, out var current))
                    {
                        current.SupportIds.Remove(supId);
                        OnSessionBound(session);
                    }
                };
            }
            sockRow.AddChild(sBtn);
        }

        _socketComposer.AddChild(new Label
        {
            Text = $"Active Tags: [{string.Join(", ", activeSkill.Tags)}] · Click any compatible gem below to socket, or click a filled socket above to unlink.",
            AutowrapMode = TextServer.AutowrapMode.Word
        });

        // 3. Center Bottom: 2-Column Support Gem Matrix (all 12 fit with 0 overflow)
        foreach (var c in _supportStash.GetChildren()) c.QueueFree();
        var stashHdr = new Label { Text = Loc.Key("loc.ui.skills.supports") };
        stashHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _supportStash.AddChild(stashHdr);

        var supGrid = new GridContainer { Columns = 2 };
        supGrid.AddThemeConstantOverride("h_separation", 10);
        supGrid.AddThemeConstantOverride("v_separation", 8);
        _supportStash.AddChild(supGrid);

        foreach (var sup in session.Catalog.Supports.Values.OrderBy(s => s.Id, StringComparer.Ordinal))
        {
            var compat = SkillComposer.CheckCompatibility(activeSkill, sup);
            bool alreadyLinked = slotInfo.SupportIds.Contains(sup.Id);
            string tag = alreadyLinked ? "[LINK]" : compat.IsCompatible ? "[+LINK]" : $"[!{compat.FailingTag}]";
            var btn = new Button
            {
                Text = $"{sup.Id}: {Loc.Key(sup.Name)} {tag}",
                Alignment = HorizontalAlignment.Left,
                ClipText = true,
                CustomMinimumSize = new Vector2(408, 48),
                Disabled = !compat.IsCompatible || alreadyLinked,
                FocusMode = FocusModeEnum.None
            };
            if (AssetRegistry.TryLoadTexture2D(sup.Id, out var supTex) && supTex != null)
            {
                btn.Icon = supTex;
                btn.ExpandIcon = true;
            }
            Color col = alreadyLinked ? UiDesignTokens.TextAccentGold : compat.IsCompatible ? UiDesignTokens.BeneficialTeal : UiDesignTokens.BorderSubtle;
            UiDesignTokens.ApplyBeveledButtonTheme(btn, col, padX: 5, padY: 2);
            btn.Pressed += () =>
            {
                if (!session.SkillBar.TryGetValue(_selectedSlot, out var current))
                {
                    current = (activeSkill.Id, []);
                    session.SkillBar[_selectedSlot] = current;
                }
                if (!current.SupportIds.Contains(sup.Id) && current.SupportIds.Count < RuntimeConfig.MaxSkillSockets)
                {
                    current.SupportIds.Add(sup.Id);
                    OnSessionBound(session);
                }
            };
            supGrid.AddChild(btn);
        }

        // 4. Right Column: Last Epoch / PoB Live Telemetry
        foreach (var c in _previewInspector.GetChildren()) c.QueueFree();
        var prevHdr = new PanelContainer();
        prevHdr.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceHeader, UiDesignTokens.TextAccentGold, 3, 10));
        var dpsLbl = new Label { Text = $"LIVE COMPOSED TELEMETRY\nESTIMATED DPS: {composed.PreviewEstimatedDps:F1}" };
        dpsLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        prevHdr.AddChild(dpsLbl);
        _previewInspector.AddChild(prevHdr);

        Color skillDtCol = UiDesignTokens.GetDamageTypeColor(composed.BaseSkill.DamageType);
        var dmgLbl = new Label { Text = $"Damage Profile: {composed.BaseSkill.BaseDamage:F1} Base ({composed.BaseSkill.DamageType})" };
        dmgLbl.AddThemeColorOverride("font_color", skillDtCol);
        _previewInspector.AddChild(dmgLbl);

        var dpsBar = new ProgressBar { MinValue = 0, MaxValue = 2500, Value = Math.Clamp(composed.PreviewEstimatedDps, 0f, 2500f), CustomMinimumSize = new Vector2(440, 20) };
        UiDesignTokens.ApplyResourceBarStyle(dpsBar, skillDtCol, UiDesignTokens.BorderGold);
        _previewInspector.AddChild(dpsBar);

        _previewInspector.AddChild(new Label { Text = $"Effective Resource Cost: {composed.EffectiveResourceCost:F1} {activeSkill.ResourceType}" });
        _previewInspector.AddChild(new Label { Text = $"Effective Cooldown: {composed.EffectiveCooldown:F2}s" });
        _previewInspector.AddChild(new Label { Text = $"Effective Cast Time: {composed.EffectiveCastTime:F2}s" });
        _previewInspector.AddChild(new Label { Text = $"Effective AoE Radius: {composed.EffectiveAreaOfEffect:F2}m" });

        var linkedHdr = new Label { Text = "─── SOCKETED SUPPORT MODIFIERS ───" };
        linkedHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _previewInspector.AddChild(linkedHdr);
        if (activeSups.Count == 0)
        {
            _previewInspector.AddChild(new Label { Text = "No Support Gems linked to this slot." });
        }
        else
        {
            foreach (var sup in activeSups)
            {
                var sl = new Label { Text = $"◆ {sup.Id}: {Loc.Key(sup.Name)} [{sup.ExecutionBehavior}, {sup.Modifiers.Count} mods]", AutowrapMode = TextServer.AutowrapMode.Word };
                sl.AddThemeColorOverride("font_color", UiDesignTokens.BeneficialTeal.Lightened(0.20f));
                _previewInspector.AddChild(sl);
            }
        }
    }

    private static void DrawLinkedGemChain(Control canvas, SkillData activeSkill, List<SupportData> activeSups)
    {
        var rect = new Rect2(Vector2.Zero, canvas.Size);
        canvas.DrawRect(rect, UiDesignTokens.SurfaceCanvas, true);
        canvas.DrawRect(rect, UiDesignTokens.BorderSubtle, false, 1.5f);
        UiDesignTokens.DrawCornerBrackets(canvas, rect, UiDesignTokens.BorderGold, 12f, 2f);

        Vector2[] centers = [new(130, 96), new(350, 96), new(550, 96), new(730, 96)];
        var font = ThemeDB.FallbackFont;
        Color activeColor = UiDesignTokens.GetDamageTypeColor(activeSkill.DamageType);

        // PoE Link Bridges between sockets
        for (int i = 0; i < 3; i++)
        {
            bool linked = i < activeSups.Count;
            Color linkCol = linked ? UiDesignTokens.TextAccentGold : UiDesignTokens.BorderSubtle;
            canvas.DrawLine(centers[i] + new Vector2(42, 0), centers[i + 1] - new Vector2(36, 0), linkCol, linked ? 6.0f : 3.0f);
            if (linked)
            {
                canvas.DrawLine(centers[i] + new Vector2(42, 0), centers[i + 1] - new Vector2(36, 0), UiDesignTokens.InteractableGold, 2.0f);
            }
        }

        // Socket 0: Main Active Skill Octagon
        canvas.DrawCircle(centers[0], 54f, UiDesignTokens.SurfaceHeader);
        if (AssetRegistry.TryLoadTexture2D(activeSkill.Id, out var mainTex) && mainTex != null)
        {
            canvas.DrawTextureRect(mainTex, new Rect2(centers[0] - new Vector2(26, 26), new Vector2(52, 52)), false);
        }
        canvas.DrawArc(centers[0], 54f, 0f, MathF.Tau, 8, activeColor, 4.0f);
        canvas.DrawArc(centers[0], 42f, 0f, MathF.Tau, 24, UiDesignTokens.BorderGold, 1.8f);
        if (font != null)
        {
            canvas.DrawString(font, centers[0] + new Vector2(-46, 70), activeSkill.Id, HorizontalAlignment.Center, 92, 13, activeColor);
            canvas.DrawString(font, centers[0] + new Vector2(-70, 86), Loc.Key(activeSkill.Name), HorizontalAlignment.Center, 140, 12, UiDesignTokens.TextPrimary);
        }

        // Support Sockets 1..3
        for (int i = 0; i < RuntimeConfig.MaxSkillSockets; i++)
        {
            var c = centers[i + 1];
            bool filled = i < activeSups.Count;
            Color rim = filled ? UiDesignTokens.BeneficialTeal : UiDesignTokens.BorderSubtle;
            canvas.DrawCircle(c, 42f, filled ? UiDesignTokens.SurfaceElevated : UiDesignTokens.SurfaceCanvas);
            if (filled && AssetRegistry.TryLoadTexture2D(activeSups[i].Id, out var supSocketTex) && supSocketTex != null)
            {
                canvas.DrawTextureRect(supSocketTex, new Rect2(c - new Vector2(22, 22), new Vector2(44, 44)), false);
            }
            canvas.DrawArc(c, 42f, 0f, MathF.Tau, 32, rim, filled ? 3.5f : 2.0f);
            if (font != null)
            {
                string idTxt = filled ? activeSups[i].Id : "EMPTY";
                canvas.DrawString(font, c + new Vector2(-40, 58), idTxt, HorizontalAlignment.Center, 80, 12, filled ? UiDesignTokens.TextAccentGold : UiDesignTokens.TextMuted);
                if (filled)
                {
                    canvas.DrawString(font, c + new Vector2(-60, 74), Loc.Key(activeSups[i].Name), HorizontalAlignment.Center, 120, 11, UiDesignTokens.TextPrimary);
                }
            }
        }
    }
}

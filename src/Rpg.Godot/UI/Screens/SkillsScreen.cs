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
        var bg = new ColorRect { Color = new Color(0.04f, 0.045f, 0.055f, 0.94f) };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var rosterPanel = new PanelContainer { Name = "ActiveSkillsList", Position = new Vector2(48, 104), Size = new Vector2(456, 860) };
        rosterPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(rosterPanel);
        _skillRoster = new VBoxContainer();
        rosterPanel.AddChild(_skillRoster);

        var socketPanel = new PanelContainer { Name = "SocketComposerPanel", Position = new Vector2(524, 104), Size = new Vector2(848, 440) };
        socketPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold));
        AddChild(socketPanel);
        _socketComposer = new VBoxContainer();
        socketPanel.AddChild(_socketComposer);

        var stashPanel = new PanelContainer { Name = "SupportStashPanel", Position = new Vector2(524, 560), Size = new Vector2(848, 404) };
        stashPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(stashPanel);
        _supportStash = new VBoxContainer();
        stashPanel.AddChild(_supportStash);

        var prevPanel = new PanelContainer { Name = "SkillPreviewInspector", Position = new Vector2(1396, 104), Size = new Vector2(476, 860) };
        prevPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(prevPanel);
        _previewInspector = new VBoxContainer();
        prevPanel.AddChild(_previewInspector);

        var closeBtn = new Button { Text = "Close [K / ESC]", Position = new Vector2(48, 44), Size = new Vector2(160, 40) };
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        AddChild(closeBtn);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        foreach (var c in _skillRoster.GetChildren()) c.QueueFree();
        _skillRoster.AddChild(new Label { Text = "ACTIVE SKILLS (SKL001-SKL010)" });
        foreach (var sk in session.Catalog.Skills.Values.OrderBy(s => s.Id, StringComparer.Ordinal))
        {
            var btn = new Button
            {
                Text = $"{sk.Id}: {Loc.Key(sk.Name)} [{string.Join(", ", sk.Tags)}]",
                Alignment = HorizontalAlignment.Left,
                ClipText = true,
                CustomMinimumSize = new Vector2(420, 32)
            };
            btn.Pressed += () =>
            {
                session.SkillBar[_selectedSlot] = (sk.Id, session.SkillBar.TryGetValue(_selectedSlot, out var e) ? e.SupportIds : []);
                OnSessionBound(session);
            };
            _skillRoster.AddChild(btn);
        }

        if (!session.SkillBar.TryGetValue(_selectedSlot, out var slotInfo))
            slotInfo = ("SKL001", []);

        var activeSkill = session.Catalog.Skills[slotInfo.SkillId];
        var activeSups = slotInfo.SupportIds.Where(session.Catalog.Supports.ContainsKey).Select(id => session.Catalog.Supports[id]).ToList();
        var composed = SkillComposer.Compose(activeSkill, activeSups, session.Player, session.Equipment.GetEquippedWeaponAverageDamage());

        foreach (var c in _socketComposer.GetChildren()) c.QueueFree();
        _socketComposer.AddChild(new Label { Text = $"SLOT {_selectedSlot} SOCKET COMPOSER: {Loc.Key(activeSkill.Name)} (Max {RuntimeConfig.MaxSkillSockets} Supports)" });
        for (int i = 0; i < RuntimeConfig.MaxSkillSockets; i++)
        {
            string supText = i < activeSups.Count ? $"{activeSups[i].Id} — {Loc.Key(activeSups[i].Name)}" : "(Empty Socket)";
            _socketComposer.AddChild(new Label { Text = $"  Socket {i + 1}: {supText}" });
        }

        foreach (var c in _supportStash.GetChildren()) c.QueueFree();
        _supportStash.AddChild(new Label { Text = "SUPPORT GEMS (SUP001-SUP012 Compatibility Matrix)" });
        foreach (var sup in session.Catalog.Supports.Values.OrderBy(s => s.Id, StringComparer.Ordinal))
        {
            var compat = SkillComposer.CheckCompatibility(activeSkill, sup);
            string tag = compat.IsCompatible ? "[COMPATIBLE]" : $"[BLOCKED: {compat.FailingTag}]";
            var btn = new Button
            {
                Text = $"{sup.Id} {Loc.Key(sup.Name)} — {tag}",
                Alignment = HorizontalAlignment.Left,
                ClipText = true,
                CustomMinimumSize = new Vector2(800, 26),
                Disabled = !compat.IsCompatible
            };
            btn.Pressed += () =>
            {
                if (!slotInfo.SupportIds.Contains(sup.Id) && slotInfo.SupportIds.Count < RuntimeConfig.MaxSkillSockets)
                {
                    slotInfo.SupportIds.Add(sup.Id);
                    OnSessionBound(session);
                }
            };
            _supportStash.AddChild(btn);
        }

        foreach (var c in _previewInspector.GetChildren()) c.QueueFree();
        _previewInspector.AddChild(new Label { Text = "LIVE COMPOSED PREVIEW (Sec 07.10)" });
        _previewInspector.AddChild(new Label { Text = $"Skill Base Damage: {composed.BaseSkill.BaseDamage:F1} ({composed.BaseSkill.DamageType})" });
        _previewInspector.AddChild(new Label { Text = $"Live Preview DPS: {composed.PreviewEstimatedDps:F1}" });
        _previewInspector.AddChild(new Label { Text = $"Effective Resource Cost: {composed.EffectiveResourceCost:F1} {activeSkill.ResourceType}" });
        _previewInspector.AddChild(new Label { Text = $"Effective Cooldown: {composed.EffectiveCooldown:F2}s" });
        _previewInspector.AddChild(new Label { Text = $"Effective Cast Time: {composed.EffectiveCastTime:F2}s" });
        _previewInspector.AddChild(new Label { Text = $"Effective AoE Radius: {composed.EffectiveAreaOfEffect:F2}m" });
    }
}

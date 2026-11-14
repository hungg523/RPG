using System.IO;
using Godot;
using Rpg.Core.Common;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;
using Rpg.Godot.World;

namespace Rpg.Godot.UI.Screens;

public partial class MainMenuScreen : UiScreenBase
{
    public override string ScreenId => "MainMenu";
    public event Action<string>? NavigateRequested;

    private PlayableWorldArena _worldBackdrop = null!;
    private VBoxContainer _expeditionBox = null!;
    private VBoxContainer _slotsBox = null!;
    private string _selectedArchetype = "ARCANIST";
    private string _slotStatusText = "Select any archive slot to Save or Load (ARPGSAVE V1 CRC32 + GZip).";

    protected override void BuildScreenUi()
    {
        _worldBackdrop = new PlayableWorldArena { Name = "WorldBackdrop", IsStandaloneMode = false, MouseFilter = MouseFilterEnum.Ignore };
        _worldBackdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_worldBackdrop);

        var bg = new ColorRect { Color = new Color(0.035f, 0.028f, 0.024f, 0.72f), MouseFilter = MouseFilterEnum.Ignore };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var headerPanel = new PanelContainer { Name = "TitleHeader", Position = new Vector2(640, 110), Size = new Vector2(640, 128) };
        headerPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold, 16));
        AddChild(headerPanel);

        var titleStack = new VBoxContainer();
        titleStack.AddThemeConstantOverride("separation", 6);
        headerPanel.AddChild(titleStack);
        var title = new Label { Text = "ASHEN REACH", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 32);
        title.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        titleStack.AddChild(title);
        var subtitle = new Label { Text = "Dark-Fantasy ARPG Framework · Ashwalker Chronicles", HorizontalAlignment = HorizontalAlignment.Center };
        subtitle.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        titleStack.AddChild(subtitle);

        var btnCol = new VBoxContainer { Name = "ActionButtons", Position = new Vector2(740, 272), Size = new Vector2(440, 340) };
        btnCol.AddThemeConstantOverride("separation", 12);
        AddChild(btnCol);

        btnCol.AddChild(MakeNavBtn("Enter The Reach (Live Arena HUD)", "HUD", true));
        btnCol.AddChild(MakeNavBtn("Paper-Doll Inventory & Stash [I]", "Inventory", false));
        btnCol.AddChild(MakeNavBtn("Devotion Constellation Tree [P]", "PassiveTree", false));
        btnCol.AddChild(MakeNavBtn("Character & Offense Split Dock [C]", "CharacterSheet", false));
        btnCol.AddChild(MakeNavBtn("Settings & Scaling Options", "Settings", false));

        var expPanel = new PanelContainer { Name = "NewExpeditionPanel", Position = new Vector2(60, 240), Size = new Vector2(540, 460) };
        expPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 14));
        AddChild(expPanel);
        _expeditionBox = new VBoxContainer();
        _expeditionBox.AddThemeConstantOverride("separation", 8);
        expPanel.AddChild(_expeditionBox);

        var slotsPanel = new PanelContainer { Name = "SaveSlotsPanel", Position = new Vector2(1320, 240), Size = new Vector2(540, 460) };
        slotsPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 14));
        AddChild(slotsPanel);

        _slotsBox = new VBoxContainer();
        _slotsBox.AddThemeConstantOverride("separation", 6);
        slotsPanel.AddChild(_slotsBox);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        _worldBackdrop.BindSession(session);
        PopulateExpeditionPanel(session);
        foreach (var child in _slotsBox.GetChildren()) child.QueueFree();

        var hdr = new Label { Text = Loc.Key("loc.ui.main.archives") };
        hdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _slotsBox.AddChild(hdr);

        string saveDir = OS.GetUserDataDir();
        for (int i = 1; i <= 3; i++)
        {
            int slotNum = i;
            AddArchiveCard(
                session,
                title: $"Slot {slotNum}: save_{slotNum}.dat",
                filePath: Path.Combine(saveDir, $"save_{slotNum}.dat"),
                saveLabel: $"Save Slot {slotNum}",
                loadLabel: $"Load Slot {slotNum}",
                allowSave: true);
        }

        AddArchiveCard(
            session,
            title: "Autosave: save_auto.dat (Riftgate Safe-Point)",
            filePath: Path.Combine(saveDir, "save_auto.dat"),
            saveLabel: "Save Auto",
            loadLabel: "Load Auto",
            allowSave: true);

        var statusLbl = new Label { Text = _slotStatusText, AutowrapMode = TextServer.AutowrapMode.Word };
        statusLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        _slotsBox.AddChild(statusLbl);
    }

    private void AddArchiveCard(
        GameSessionController session,
        string title,
        string filePath,
        string saveLabel,
        string loadLabel,
        bool allowSave)
    {
        bool exists = File.Exists(filePath);
        string stateTag = exists ? "Saved" : $"{session.Player.Name} Lv.{session.Progression.Level}";

        var slotCard = new PanelContainer();
        slotCard.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderSubtle, 2, 5));

        var stack = new VBoxContainer();
        stack.AddThemeConstantOverride("separation", 3);
        slotCard.AddChild(stack);

        stack.AddChild(new Label { Text = $"{title} — {stateTag}", ClipText = true });

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 6);
        stack.AddChild(actions);

        if (allowSave)
        {
            var saveBtn = new Button { Text = saveLabel, CustomMinimumSize = new Vector2(154, 28), ClipText = true, FocusMode = FocusModeEnum.None };
            UiDesignTokens.ApplyBeveledButtonTheme(saveBtn, UiDesignTokens.BeneficialTeal, padX: 4, padY: 2);
            saveBtn.Pressed += () =>
            {
                var res = session.SaveSlot(filePath);
                _slotStatusText = res.Success ? $"Saved {Path.GetFileName(filePath)} cleanly." : $"Save blocked: {res.ErrorMessage}";
                OnSessionBound(session);
            };
            actions.AddChild(saveBtn);
        }

        var loadBtn = new Button { Text = loadLabel, CustomMinimumSize = new Vector2(154, 28), ClipText = true, FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(loadBtn, exists ? UiDesignTokens.BorderGold : UiDesignTokens.BorderSubtle, padX: 4, padY: 2);
        loadBtn.Pressed += () =>
        {
            var res = session.LoadSlot(filePath);
            _slotStatusText = res.Success ? $"Loaded {Path.GetFileName(filePath)} cleanly." : $"Load {Path.GetFileName(filePath)}: {res.ErrorMessage}";
            OnSessionBound(session);
        };
        actions.AddChild(loadBtn);

        var enterBtn = new Button { Text = "Enter Arena", CustomMinimumSize = new Vector2(154, 28), ClipText = true, FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(enterBtn, UiDesignTokens.TextAccentGold, UiDesignTokens.SurfaceHeader, padX: 4, padY: 2);
        enterBtn.Pressed += () => NavigateRequested?.Invoke("HUD");
        actions.AddChild(enterBtn);

        _slotsBox.AddChild(slotCard);
    }

    private void PopulateExpeditionPanel(GameSessionController session)
    {
        foreach (var child in _expeditionBox.GetChildren()) child.QueueFree();

        var hdr = new Label { Text = Loc.Key("loc.ui.main.new_expedition") };
        hdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _expeditionBox.AddChild(hdr);

        var archRow = new HBoxContainer();
        archRow.AddThemeConstantOverride("separation", 8);
        _expeditionBox.AddChild(archRow);
        foreach (string arch in new[] { "ARCANIST", "ASSASSIN", "VANGUARD" })
        {
            string archetype = arch;
            bool selected = string.Equals(_selectedArchetype, archetype, StringComparison.OrdinalIgnoreCase);
            var btn = new Button { Text = archetype, CustomMinimumSize = new Vector2(160, 42), ClipText = true, FocusMode = FocusModeEnum.None };
            UiDesignTokens.ApplyBeveledButtonTheme(btn, selected ? UiDesignTokens.TextAccentGold : UiDesignTokens.BorderSubtle, selected ? UiDesignTokens.SurfaceHeader : UiDesignTokens.SurfaceCanvas, padX: 4, padY: 2);
            btn.Pressed += () => { _selectedArchetype = archetype; OnSessionBound(session); };
            archRow.AddChild(btn);
        }

        var roleDesc = new Label
        {
            Text = "Arcanist: Fireball + Arcane Surge + ES | Assassin: Riposte + Ambush + Crit | Vanguard: Slam + Shield + Armor",
            AutowrapMode = TextServer.AutowrapMode.Word
        };
        roleDesc.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        _expeditionBox.AddChild(roleDesc);

        var starterBtn = new Button { Text = Loc.Key("loc.ui.main.start_lv1"), CustomMinimumSize = new Vector2(496, 48), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(starterBtn, UiDesignTokens.BeneficialTeal, UiDesignTokens.SurfaceHeader);
        starterBtn.Pressed += () =>
        {
            session.StartNewCampaignCharacter("Ashwalker", _selectedArchetype, trueLevel1Starter: true);
            NavigateRequested?.Invoke("HUD");
        };
        _expeditionBox.AddChild(starterBtn);

        var sandboxBtn = new Button { Text = Loc.Key("loc.ui.main.start_sandbox"), CustomMinimumSize = new Vector2(496, 44), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(sandboxBtn, UiDesignTokens.TextAccentGold, UiDesignTokens.SurfacePanel);
        sandboxBtn.Pressed += () =>
        {
            session.PrepareRichPreviewState("AR03", _selectedArchetype, 2);
            NavigateRequested?.Invoke("HUD");
        };
        _expeditionBox.AddChild(sandboxBtn);

        var act1Row = new HBoxContainer();
        act1Row.AddThemeConstantOverride("separation", 8);
        _expeditionBox.AddChild(act1Row);

        var ar05Btn = new Button { Text = "Act I: AR05 Glass March", CustomMinimumSize = new Vector2(244, 44), ClipText = true, FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(ar05Btn, UiDesignTokens.BorderGold);
        ar05Btn.Pressed += () =>
        {
            session.ApplyBuildArchetype(_selectedArchetype);
            session.EnterArea("AR05", tier: 1);
            NavigateRequested?.Invoke("HUD");
        };
        act1Row.AddChild(ar05Btn);

        var ar06Btn = new Button { Text = "Act I Boss: AR06 (B02)", CustomMinimumSize = new Vector2(244, 44), ClipText = true, FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(ar06Btn, UiDesignTokens.BorderCrimson);
        ar06Btn.Pressed += () =>
        {
            session.ApplyBuildArchetype(_selectedArchetype);
            session.EnterArea("AR06", tier: 1);
            NavigateRequested?.Invoke("HUD");
        };
        act1Row.AddChild(ar06Btn);

        var statusLbl = new Label
        {
            Text = $"Mode: {(session.IsTrueStarterMode ? "Lv.1 Starter Intro" : "Lv.24 Sandbox")} · Class: {session.ActiveBuildArchetype} · Zone: {session.WorldMap.CurrentArea?.Id ?? "AR01"}",
            AutowrapMode = TextServer.AutowrapMode.Word
        };
        statusLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _expeditionBox.AddChild(statusLbl);
    }

    private Button MakeNavBtn(string label, string screenTarget, bool primary)
    {
        var btn = new Button { Text = label, CustomMinimumSize = new Vector2(400, 52), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(btn, primary ? UiDesignTokens.TextAccentGold : UiDesignTokens.BorderGold, primary ? UiDesignTokens.SurfaceHeader : UiDesignTokens.SurfacePanel);
        btn.Pressed += () => NavigateRequested?.Invoke(screenTarget);
        return btn;
    }
}

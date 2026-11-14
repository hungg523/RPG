using System.Text.Json;
using Godot;

namespace Rpg.Godot.UI.Common;

/// <summary>
/// Pre-embedded UI Screenshot & Alignment Inspector layer (`CanvasLayer`) attached to every screen:
/// - `F12`: Capture full clean viewport PNG (auto-hides dev bar before capture)
/// - `Shift+F12`: Export active panel crops + `.layout.json` node tree geometry
/// - `Ctrl+Shift+F12`: Emit batch-capture request (handled cleanly by ScreenPreviewGallery or single screen fallback)
/// - `F11`: Toggle 8px/32px/64px alignment grid + safe-margin frame + hovered Control rect readout
/// </summary>
public partial class UiScreenshotHelper : CanvasLayer
{
    public const string HandlerMetaKey = "ui_screenshot_handler_owner";

    private string _screenId = "Screen";
    private bool _gridVisible;
    private float _uiScalePercent = 100f;

    private Control _gridOverlay = null!;
    private PanelContainer _devToolbar = null!;
    private Label _hoverInfoLabel = null!;
    private Label _toastLabel = null!;
    private Button _scaleButton = null!;

    public event Action? BatchCaptureRequested;
    public event Action<float>? UiScaleChanged;

    public bool IsGridVisible => _gridVisible;
    public float UiScalePercent => _uiScalePercent;

    public void Configure(string screenId, float initialUiScale = 100f)
    {
        _screenId = screenId;
        _uiScalePercent = Math.Clamp(initialUiScale, 80f, 120f);
        UpdateScaleButtonText();
    }

    public override void _Ready()
    {
        Layer = 120;
        ProcessMode = ProcessModeEnum.Always;

        // Avoid double-firing if GDScript companion (`ui_screenshot_helper.gd`) handles runtime when C# isn't driving
        if (!GetParent().HasMeta(HandlerMetaKey))
        {
            GetParent().SetMeta(HandlerMetaKey, "csharp");
        }

        BuildOverlayUi();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!string.Equals(GetParent().GetMeta(HandlerMetaKey, "csharp").AsString(), "csharp", StringComparison.Ordinal))
            return;

        if (@event is not InputEventKey key || !key.IsPressed() || key.IsEcho()) return;

        if (key.Keycode == Key.F11)
        {
            ToggleGridInspector();
            GetViewport().SetInputAsHandled();
        }
        else if (key.Keycode == Key.F12 && key.CtrlPressed && key.ShiftPressed)
        {
            BatchCaptureRequested?.Invoke();
            ShowToast("Batch capture triggered for all 10 UI screens.");
            GetViewport().SetInputAsHandled();
        }
        else if (key.Keycode == Key.F12 && key.ShiftPressed)
        {
            CaptureScreenAndLayoutJson(capturePanelCrops: true);
            GetViewport().SetInputAsHandled();
        }
        else if (key.Keycode == Key.F12)
        {
            CaptureScreenAndLayoutJson(capturePanelCrops: false);
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        if (!_gridVisible) return;
        UpdateHoveredControlReadout();
    }

    public void ToggleGridInspector()
    {
        _gridVisible = !_gridVisible;
        _gridOverlay.Visible = _gridVisible;
        _hoverInfoLabel.Visible = _gridVisible;
        QueueRedrawGrid();
        ShowToast(_gridVisible ? "Grid & Layout Inspector ON (8/32/64 px)" : "Grid Inspector OFF");
    }

    public void SetUiScalePercent(float scalePercent)
    {
        _uiScalePercent = Math.Clamp(scalePercent, 80f, 120f);
        if (GetParent() is Control rootCtrl)
        {
            float factor = _uiScalePercent / 100f;
            rootCtrl.Scale = new Vector2(factor, factor);
        }
        UpdateScaleButtonText();
        UiScaleChanged?.Invoke(_uiScalePercent);
    }

    public void CycleUiScale()
    {
        float next = _uiScalePercent switch
        {
            < 95f => 100f,
            < 115f => 120f,
            _ => 80f
        };
        SetUiScalePercent(next);
        ShowToast($"UI Scale set to {_uiScalePercent:F0}%");
    }

    /// <summary>
    /// Saves clean PNG capture + `.layout.json` file to both `res://screenshots/` (when writable) and `user://screenshots/`.
    /// </summary>
    public async void CaptureScreenAndLayoutJson(bool capturePanelCrops)
    {
        await CaptureScreenAndLayoutJsonAsync(capturePanelCrops);
    }

    public async Task<string> CaptureScreenAndLayoutJsonAsync(bool capturePanelCrops)
    {
        bool prevToolbar = _devToolbar.Visible;
        bool prevGrid = _gridOverlay.Visible;
        _devToolbar.Visible = false;
        _gridOverlay.Visible = false;

        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

        string stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        string folder = ResolveScreenshotDirectory();
        Directory.CreateDirectory(folder);

        var img = GetViewport().GetTexture().GetImage();
        string pngPath = Path.Combine(folder, $"{_screenId}_{stamp}_{_uiScalePercent:F0}pct.png");
        img.SavePng(pngPath);

        if (capturePanelCrops && GetParent() is Control parentControl)
        {
            var manifest = ExtractLiveLayoutManifest(parentControl, _screenId, _uiScalePercent);
            string jsonPath = Path.Combine(folder, $"{_screenId}_{stamp}_{_uiScalePercent:F0}pct.layout.json");
            File.WriteAllText(jsonPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));

            foreach (var child in parentControl.GetChildren().OfType<Control>())
            {
                if (!child.Visible || child == _gridOverlay) continue;
                var rect = child.GetGlobalRect();
                int rx = Math.Clamp((int)rect.Position.X, 0, Math.Max(0, img.GetWidth() - 2));
                int ry = Math.Clamp((int)rect.Position.Y, 0, Math.Max(0, img.GetHeight() - 2));
                int rw = Math.Clamp((int)rect.Size.X, 1, img.GetWidth() - rx);
                int rh = Math.Clamp((int)rect.Size.Y, 1, img.GetHeight() - ry);
                if (rw < 8 || rh < 8) continue;

                var crop = img.GetRegion(new Rect2I(rx, ry, rw, rh));
                crop.SavePng(Path.Combine(folder, $"{_screenId}_{child.Name}_{stamp}.png"));
            }
        }

        _devToolbar.Visible = prevToolbar;
        _gridOverlay.Visible = prevGrid;
        ShowToast(capturePanelCrops
            ? $"Saved PNG + panel crops + .layout.json -> {pngPath}"
            : $"Saved screenshot -> {pngPath}");
        return pngPath;
    }

    public static UiScreenLayoutManifest ExtractLiveLayoutManifest(Control root, string screenId, float uiScalePercent)
    {
        var panels = new List<UiWidgetLayoutDto>();
        CollectControlRects(root, panels, 0);
        return new UiScreenLayoutManifest
        {
            ScreenId = screenId,
            ScreenTitle = root.Name,
            ScenePath = root.SceneFilePath ?? string.Empty,
            UiScalePercent = uiScalePercent,
            Panels = panels
        };
    }

    private static void CollectControlRects(Control node, List<UiWidgetLayoutDto> target, int depth)
    {
        if (depth > 3) return;
        var rect = node.GetGlobalRect();
        target.Add(new UiWidgetLayoutDto(
            node.Name,
            node.GetPath().ToString(),
            node.GetType().Name,
            new UiRectDto(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y),
            node.Visible));

        foreach (var child in node.GetChildren().OfType<Control>())
        {
            CollectControlRects(child, target, depth + 1);
        }
    }

    private static string ResolveScreenshotDirectory()
    {
        string projPath = ProjectSettings.GlobalizePath("res://screenshots");
        if (!string.IsNullOrEmpty(projPath) && Directory.Exists(Path.GetDirectoryName(projPath) ?? ""))
        {
            return projPath;
        }
        return Path.Combine(OS.GetUserDataDir(), "screenshots");
    }

    private void BuildOverlayUi()
    {
        _gridOverlay = new GridOverlayControl { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _gridOverlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_gridOverlay);

        _devToolbar = new PanelContainer { Name = "ScreenshotToolbar" };
        _devToolbar.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold, 6, 6));
        _devToolbar.AnchorLeft = 1.0f;
        _devToolbar.AnchorRight = 1.0f;
        _devToolbar.OffsetLeft = -510;
        _devToolbar.OffsetTop = 12;
        _devToolbar.OffsetRight = -12;
        _devToolbar.OffsetBottom = 56;
        AddChild(_devToolbar);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        _devToolbar.AddChild(row);

        row.AddChild(MakeActionBtn("📷 Capture F12", () => CaptureScreenAndLayoutJson(false)));
        row.AddChild(MakeActionBtn("🔍 Crop+JSON", () => CaptureScreenAndLayoutJson(true)));
        row.AddChild(MakeActionBtn("📐 Grid F11", ToggleGridInspector));
        row.AddChild(MakeActionBtn("📚 All 10", () => BatchCaptureRequested?.Invoke()));
        _scaleButton = MakeActionBtn($"Scale: {_uiScalePercent:F0}%", CycleUiScale);
        row.AddChild(_scaleButton);

        _hoverInfoLabel = new Label
        {
            Visible = false,
            Position = new Vector2(24, 24),
            Text = "Hover control to inspect Rect..."
        };
        _hoverInfoLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        AddChild(_hoverInfoLabel);

        _toastLabel = new Label
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            AnchorTop = 0.0f,
            OffsetLeft = -240,
            OffsetTop = 64,
            OffsetRight = 240,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _toastLabel.AddThemeColorOverride("font_color", UiDesignTokens.BeneficialTeal);
        AddChild(_toastLabel);
    }

    private Button MakeActionBtn(string label, Action onClick)
    {
        var btn = new Button { Text = label, FocusMode = Control.FocusModeEnum.None };
        btn.Pressed += onClick;
        return btn;
    }

    private void UpdateScaleButtonText()
    {
        if (_scaleButton != null)
            _scaleButton.Text = $"Scale: {_uiScalePercent:F0}%";
    }

    private void QueueRedrawGrid() => _gridOverlay?.QueueRedraw();

    private void UpdateHoveredControlReadout()
    {
        if (GetParent() is not Control root) return;
        var mouse = GetViewport().GetMousePosition();
        var hit = FindTopControlAt(root, mouse);
        if (hit != null)
        {
            var r = hit.GetGlobalRect();
            _hoverInfoLabel.Text = $"[{hit.Name} : {hit.GetType().Name}] X={r.Position.X:F0} Y={r.Position.Y:F0} W={r.Size.X:F0} H={r.Size.Y:F0}";
        }
    }

    private static Control? FindTopControlAt(Control node, Vector2 pt)
    {
        if (!node.Visible) return null;
        foreach (var child in node.GetChildren().OfType<Control>().Reverse())
        {
            var found = FindTopControlAt(child, pt);
            if (found != null) return found;
        }
        return node.GetGlobalRect().HasPoint(pt) ? node : null;
    }

    private void ShowToast(string msg)
    {
        if (_toastLabel == null) return;
        _toastLabel.Text = msg;
        _toastLabel.Visible = true;
    }

    private sealed partial class GridOverlayControl : Control
    {
        public override void _Draw()
        {
            var size = GetViewportRect().Size;
            var fineColor = new Color(0.55f, 0.65f, 0.78f, 0.14f);
            var majorColor = new Color(0.85f, 0.72f, 0.35f, 0.28f);
            var safeColor = new Color(0.18f, 0.67f, 0.52f, 0.50f);

            for (float x = 0; x <= size.X; x += UiDesignTokens.BaseGridPx)
            {
                bool isMajor = ((int)x % UiDesignTokens.MajorGridPx) == 0;
                DrawLine(new Vector2(x, 0), new Vector2(x, size.Y), isMajor ? majorColor : fineColor, isMajor ? 1.2f : 1.0f);
            }
            for (float y = 0; y <= size.Y; y += UiDesignTokens.BaseGridPx)
            {
                bool isMajor = ((int)y % UiDesignTokens.MajorGridPx) == 0;
                DrawLine(new Vector2(0, y), new Vector2(size.X, y), isMajor ? majorColor : fineColor, isMajor ? 1.2f : 1.0f);
            }

            float m = UiDesignTokens.SafeMarginPx;
            DrawRect(new Rect2(m, m, size.X - 2 * m, size.Y - 2 * m), safeColor, filled: false, width: 1.5f);
            DrawLine(new Vector2(size.X * 0.5f, 0), new Vector2(size.X * 0.5f, size.Y), safeColor, 1.5f);
            DrawLine(new Vector2(0, size.Y * 0.5f), new Vector2(size.X, size.Y * 0.5f), safeColor, 1.5f);
        }
    }
}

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

        if (GetParent() is Control parent)
        {
            Visible = parent.IsVisibleInTree();
            parent.VisibilityChanged += () => Visible = parent.IsVisibleInTree();
        }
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
            int scaledFontSize = Math.Clamp((int)MathF.Round(15f * factor), 12, 18);
            rootCtrl.Scale = Vector2.One;
            var scaledTheme = rootCtrl.Theme ?? new Theme();
            scaledTheme.DefaultFontSize = scaledFontSize;
            rootCtrl.Theme = scaledTheme;
            ApplyFontScaleRecursive(rootCtrl, scaledFontSize);
        }
        UpdateScaleButtonText();
        UiScaleChanged?.Invoke(_uiScalePercent);
    }

    private static void ApplyFontScaleRecursive(Node node, int fontSize)
    {
        if (node is CanvasLayer) return;
        if (node is Label or Button or CheckBox or LineEdit or RichTextLabel)
        {
            if (node is Control ctrl)
            {
                ctrl.AddThemeFontSizeOverride("font_size", fontSize);
            }
        }
        foreach (var child in node.GetChildren())
        {
            ApplyFontScaleRecursive(child, fontSize);
        }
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
    /// Saves clean PNG capture + `.layout.json` file to `res://screenshots/` (when writable) or `user://screenshots/`.
    /// </summary>
    public async void CaptureScreenAndLayoutJson(bool capturePanelCrops)
    {
        await CaptureScreenAndLayoutJsonAsync(capturePanelCrops);
    }

    public Task<string> CaptureScreenAndLayoutJsonAsync(bool capturePanelCrops)
    {
        string stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        return CaptureDeterministicNamedPngAsync(
            $"{_screenId}_{stamp}_{_uiScalePercent:F0}pct.png",
            showGridOverlay: false,
            capturePanelCrops: capturePanelCrops,
            subFolder: "",
            layoutJsonFileName: capturePanelCrops ? $"{_screenId}_{stamp}_{_uiScalePercent:F0}pct.layout.json" : null,
            cropTag: stamp,
            showToast: true);
    }

    public async Task<string> CaptureDeterministicNamedPngAsync(
        string fileName,
        bool showGridOverlay,
        bool capturePanelCrops,
        string subFolder = "",
        string? layoutJsonFileName = null,
        string cropTag = "",
        bool showToast = false)
    {
        bool prevToolbar = _devToolbar.Visible;
        bool prevGrid = _gridOverlay.Visible;
        bool prevToast = _toastLabel.Visible;
        _devToolbar.Visible = false;
        _toastLabel.Visible = false;
        _gridOverlay.Visible = showGridOverlay;
        if (showGridOverlay)
        {
            _gridOverlay.QueueRedraw();
        }

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

        string rootFolder = ResolveScreenshotDirectory();
        string outFolder = string.IsNullOrWhiteSpace(subFolder) ? rootFolder : Path.Combine(rootFolder, subFolder);
        Directory.CreateDirectory(outFolder);

        var img = GetViewport().GetTexture().GetImage();
        if (img.GetWidth() != 1920 || img.GetHeight() != 1080)
        {
            img.Resize(1920, 1080, Image.Interpolation.Lanczos);
        }
        string pngPath = Path.Combine(outFolder, fileName);
        SavePngSafe(img, pngPath);

        if (capturePanelCrops && GetParent() is Control parentControl)
        {
            var manifest = ExtractLiveLayoutManifest(parentControl, _screenId, _uiScalePercent);
            string jsonDir = Path.Combine(rootFolder, "live_layouts");
            Directory.CreateDirectory(jsonDir);
            string jsonName = layoutJsonFileName ?? $"{_screenId}_{_uiScalePercent:F0}pct.layout.json";
            File.WriteAllText(
                Path.Combine(jsonDir, jsonName),
                JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));

            string cropsDir = Path.Combine(rootFolder, "crops", _screenId);
            Directory.CreateDirectory(cropsDir);
            string suffix = string.IsNullOrWhiteSpace(cropTag) ? $"{_uiScalePercent:F0}pct" : cropTag;

            foreach (var child in parentControl.GetChildren().OfType<Control>())
            {
                if (!child.Visible || child == _gridOverlay || child.Name.ToString().StartsWith('@')) continue;
                var rect = child.GetGlobalRect();
                int rx = Math.Clamp((int)rect.Position.X, 0, Math.Max(0, img.GetWidth() - 2));
                int ry = Math.Clamp((int)rect.Position.Y, 0, Math.Max(0, img.GetHeight() - 2));
                int rw = Math.Clamp((int)rect.Size.X, 1, img.GetWidth() - rx);
                int rh = Math.Clamp((int)rect.Size.Y, 1, img.GetHeight() - ry);
                if (rw < 8 || rh < 8) continue;

                var crop = img.GetRegion(new Rect2I(rx, ry, rw, rh));
                SavePngSafe(crop, Path.Combine(cropsDir, $"{_screenId}_{child.Name}_{suffix}.png"));
            }
        }

        _devToolbar.Visible = prevToolbar;
        _gridOverlay.Visible = prevGrid;
        if (showToast)
        {
            ShowToast(capturePanelCrops
                ? $"Saved PNG + panel crops + .layout.json -> {pngPath}"
                : $"Saved screenshot -> {pngPath}");
        }
        else
        {
            _toastLabel.Visible = prevToast;
        }
        return pngPath;
    }

    private static void SavePngSafe(Image img, string path)
    {
        byte[] bytes = img.SavePngToBuffer();
        try
        {
            File.WriteAllBytes(path, bytes);
        }
        catch (IOException)
        {
            System.Threading.Thread.Sleep(25);
            File.WriteAllBytes(path, bytes);
        }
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
        _gridOverlay = new Control { Name = "GridOverlay", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _gridOverlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _gridOverlay.Draw += OnDrawGridOverlay;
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

        row.AddChild(MakeActionBtn("Capture F12", () => CaptureScreenAndLayoutJson(false)));
        row.AddChild(MakeActionBtn("Crop+JSON", () => CaptureScreenAndLayoutJson(true)));
        row.AddChild(MakeActionBtn("Grid F11", ToggleGridInspector));
        row.AddChild(MakeActionBtn("All 10", () => BatchCaptureRequested?.Invoke()));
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

    private void OnDrawGridOverlay()
    {
        var size = _gridOverlay.GetViewportRect().Size;
        var fineColor = new Color(0.55f, 0.65f, 0.78f, 0.10f);
        var majorColor = new Color(0.85f, 0.72f, 0.35f, 0.24f);
        var meterColor = new Color(0.22f, 0.65f, 0.85f, 0.30f);
        var safeColor = new Color(0.18f, 0.67f, 0.52f, 0.65f);
        var boundsColor = new Color(0.95f, 0.78f, 0.30f, 0.85f);

        for (float x = 0; x <= size.X; x += UiDesignTokens.BaseGridPx)
        {
            int ix = (int)x;
            bool isMeter = ix % UiDesignTokens.MeterPx == 0;
            bool isMajor = ix % UiDesignTokens.MajorGridPx == 0;
            var col = isMeter ? meterColor : isMajor ? majorColor : fineColor;
            _gridOverlay.DrawLine(new Vector2(x, 0), new Vector2(x, size.Y), col, isMeter ? 1.4f : 1.0f);
        }
        for (float y = 0; y <= size.Y; y += UiDesignTokens.BaseGridPx)
        {
            int iy = (int)y;
            bool isMeter = iy % UiDesignTokens.MeterPx == 0;
            bool isMajor = iy % UiDesignTokens.MajorGridPx == 0;
            var col = isMeter ? meterColor : isMajor ? majorColor : fineColor;
            _gridOverlay.DrawLine(new Vector2(0, y), new Vector2(size.X, y), col, isMeter ? 1.4f : 1.0f);
        }

        float m = UiDesignTokens.SafeMarginPx;
        _gridOverlay.DrawRect(new Rect2(m, m, size.X - 2 * m, size.Y - 2 * m), safeColor, filled: false, width: 2.0f);
        _gridOverlay.DrawLine(new Vector2(size.X * 0.5f, 0), new Vector2(size.X * 0.5f, size.Y), safeColor, 1.5f);
        _gridOverlay.DrawLine(new Vector2(0, size.Y * 0.5f), new Vector2(size.X, size.Y * 0.5f), safeColor, 1.5f);

        if (GetParent() is Control root)
        {
            var font = ThemeDB.FallbackFont;
            var panelQueue = new List<Control>();
            CollectInspectablePanels(root, panelQueue, 0);
            foreach (var p in panelQueue)
            {
                if (!p.Visible || p == root) continue;
                var r = p.GetGlobalRect();
                if (r.Size.X >= size.X - 2 && r.Size.Y >= size.Y - 2) continue;
                _gridOverlay.DrawRect(r, boundsColor, filled: false, width: 1.5f);
                if (font != null)
                {
                    _gridOverlay.DrawString(
                        font,
                        new Vector2(r.Position.X + 4, Math.Max(14f, r.Position.Y - 4)),
                        $"{p.Name} ({r.Position.X:F0},{r.Position.Y:F0} {r.Size.X:F0}x{r.Size.Y:F0})",
                        HorizontalAlignment.Left,
                        -1,
                        12,
                        boundsColor);
                }
            }
        }
    }

    private static void CollectInspectablePanels(Control node, List<Control> acc, int depth)
    {
        if (depth > 1) return;
        if (depth == 1 && (node is PanelContainer || (node is Container && node.Size.X > 64)))
        {
            acc.Add(node);
        }
        foreach (var child in node.GetChildren().OfType<Control>())
        {
            CollectInspectablePanels(child, acc, depth + 1);
        }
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
}

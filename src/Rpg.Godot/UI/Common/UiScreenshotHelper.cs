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
        for (int attempt = 1; attempt <= 6; attempt++)
        {
            string tmp = $"{path}.{Guid.NewGuid():N}.tmp";
            try
            {
                File.WriteAllBytes(tmp, bytes);
                File.Move(tmp, path, overwrite: true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && attempt < 6)
            {
                System.Threading.Thread.Sleep(60 * attempt);
            }
            finally
            {
                if (File.Exists(tmp)) try { File.Delete(tmp); } catch { }
            }
        }
        File.WriteAllBytes(path, bytes);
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
}

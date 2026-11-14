using System.Text.Json;
using Godot;

namespace Rpg.Godot.UI.Common;

public partial class UiScreenshotHelper : CanvasLayer
{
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

using Godot;
using Rpg.Core.Progression;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI.Screens;

public partial class PassiveTreeScreen : UiScreenBase
{
    public override string ScreenId => "PassiveTree";
    public event Action? CloseRequested;

    private Label _pointsLabel = null!;
    private Control _graphCanvas = null!;
    private VBoxContainer _inspectorBox = null!;
    private string _selectedNodeId = "PNS001";

    protected override void BuildScreenUi()
    {
        var bg = new ColorRect { Color = new Color(0.04f, 0.045f, 0.055f, 0.94f) };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var header = new PanelContainer { Name = "Header", Position = new Vector2(48, 24), Size = new Vector2(920, 64) };
        header.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(header);
        var hRow = new HBoxContainer();
        hRow.AddThemeConstantOverride("separation", 16);
        header.AddChild(hRow);

        _pointsLabel = new Label { Text = "Available Points: 1" };
        hRow.AddChild(_pointsLabel);

        var undoBtn = new Button { Text = "Undo Last" };
        undoBtn.Pressed += () =>
        {
            if (Session != null)
            {
                Session.PassiveTree.UndoLast(Session.Player);
                OnSessionBound(Session);
            }
        };
        hRow.AddChild(undoBtn);

        var respecBtn = new Button { Text = "Respec Selected (Cascade)" };
        respecBtn.Pressed += () =>
        {
            if (Session != null)
            {
                Session.PassiveTree.RefundWithCascade(_selectedNodeId, Session.Player);
                OnSessionBound(Session);
            }
        };
        hRow.AddChild(respecBtn);

        var closeBtn = new Button { Text = "Close [P / ESC]" };
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        hRow.AddChild(closeBtn);

        var canvasPanel = new PanelContainer { Name = "GraphCanvas", Position = new Vector2(48, 104), Size = new Vector2(1340, 880) };
        canvasPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(canvasPanel);
        _graphCanvas = new Control();
        canvasPanel.AddChild(_graphCanvas);

        var inspector = new PanelContainer { Name = "NodeInspector", Position = new Vector2(1412, 104), Size = new Vector2(460, 420) };
        inspector.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold));
        AddChild(inspector);
        _inspectorBox = new VBoxContainer();
        inspector.AddChild(_inspectorBox);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        int avail = session.PassiveTree.GetAvailablePoints(session.Progression);
        _pointsLabel.Text = $"Passive Points Available: {avail} | Allocated: {session.PassiveTree.AllocatedNodeIds.Count} / {session.Catalog.PassiveNodes.Count}";

        foreach (var ch in _graphCanvas.GetChildren()) ch.QueueFree();
        foreach (var node in session.Catalog.PassiveNodes.Values.OrderBy(n => n.Id, StringComparer.Ordinal))
        {
            bool taken = session.PassiveTree.AllocatedNodeIds.Contains(node.Id);
            string tag = node.IsKeystone ? " [KS]" : node.Prerequisite == PassivePrerequisiteKind.Alternative ? " [ALT]" : "";
            var btn = new Button
            {
                Text = $"{node.Id}{tag}",
                Position = new Vector2(Math.Max(8, node.UiX - 100), Math.Max(8, node.UiY - 60)),
                Size = new Vector2(96, 36)
            };
            if (taken) btn.Modulate = UiDesignTokens.TextAccentGold;
            btn.Pressed += () =>
            {
                _selectedNodeId = node.Id;
                RenderInspector(session, node);
            };
            _graphCanvas.AddChild(btn);
        }

        if (session.Catalog.PassiveNodes.TryGetValue(_selectedNodeId, out var sel))
        {
            RenderInspector(session, sel);
        }
    }

    private void RenderInspector(GameSessionController session, PassiveNodeData node)
    {
        foreach (var ch in _inspectorBox.GetChildren()) ch.QueueFree();
        _inspectorBox.AddChild(new Label { Text = $"{node.Id} — {Rpg.Core.Common.Loc.Key(node.Name)} ({node.Branch})" });
        _inspectorBox.AddChild(new Label { Text = Rpg.Core.Common.Loc.Key(node.Description), AutowrapMode = TextServer.AutowrapMode.Word });
        _inspectorBox.AddChild(new Label { Text = $"Prerequisite: {node.Prerequisite} {(string.IsNullOrEmpty(node.PrerequisiteNodeId) ? "" : node.PrerequisiteNodeId)}" });
        if (node.AlternativeNodes.Count > 0)
        {
            _inspectorBox.AddChild(new Label { Text = $"Exclusive With: {string.Join(", ", node.AlternativeNodes)}" });
        }

        var allocBtn = new Button { Text = "Allocate Point" };
        allocBtn.Pressed += () =>
        {
            session.AllocatePassive(node.Id);
            OnSessionBound(session);
        };
        _inspectorBox.AddChild(allocBtn);
    }
}

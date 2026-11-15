using Godot;
using Rpg.Core.Common;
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
    private readonly List<(Vector2 Pos, float Size, float Alpha)> _stars = [];

    protected override void BuildScreenUi()
    {
        var rng = new SeededRng(777UL);
        for (int i = 0; i < 140; i++)
        {
            _stars.Add((new Vector2(rng.NextRange(12f, 1300f), rng.NextRange(12f, 860f)), rng.NextRange(1.0f, 2.5f), rng.NextRange(0.20f, 0.70f)));
        }

        var bg = new ColorRect { Color = UiDesignTokens.SurfaceCanvas };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        // Devotion Header: Affinity Totals + Points + Respec (`X=48..1228`)
        var header = new PanelContainer { Name = "Header", Position = new Vector2(48, 20), Size = new Vector2(1180, 64) };
        header.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold, 8));
        AddChild(header);
        var hRow = new HBoxContainer();
        hRow.AddThemeConstantOverride("separation", 10);
        header.AddChild(hRow);

        _pointsLabel = new Label { Text = "Devotion: Avail 1 | Alloc 0/40", CustomMinimumSize = new Vector2(640, 36), VerticalAlignment = VerticalAlignment.Center, ClipText = true };
        _pointsLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        hRow.AddChild(_pointsLabel);

        var undoBtn = new Button { Text = "Undo Last", CustomMinimumSize = new Vector2(128, 38), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(undoBtn, UiDesignTokens.BorderGold);
        undoBtn.Pressed += () =>
        {
            if (Session != null)
            {
                Session.PassiveTree.UndoLast(Session.Player);
                OnSessionBound(Session);
            }
        };
        hRow.AddChild(undoBtn);

        var respecBtn = new Button { Text = "Respec Cascade", CustomMinimumSize = new Vector2(168, 38), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(respecBtn, UiDesignTokens.BorderCrimson);
        respecBtn.Pressed += () =>
        {
            if (Session != null)
            {
                Session.PassiveTree.RefundWithCascade(_selectedNodeId, Session.Player);
                OnSessionBound(Session);
            }
        };
        hRow.AddChild(respecBtn);

        var closeBtn = new Button { Text = "Close [P / ESC]", CustomMinimumSize = new Vector2(160, 38), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(closeBtn, UiDesignTokens.BorderGold);
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        hRow.AddChild(closeBtn);

        // Starry Constellation Canvas (`X=48..1388, Y=96..996`)
        var canvasPanel = new PanelContainer { Name = "GraphCanvas", Position = new Vector2(48, 96), Size = new Vector2(1340, 900) };
        canvasPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.DevotionSkyBg, UiDesignTokens.BorderGold, 8));
        AddChild(canvasPanel);
        _graphCanvas = new Control { Name = "EdgeAndNodeCanvas", CustomMinimumSize = new Vector2(1316, 876) };
        _graphCanvas.Draw += OnDrawTreeEdges;
        canvasPanel.AddChild(_graphCanvas);

        // Right-Docked Devotion Tome Node Inspector (`X=1408..1872, Y=96..996`)
        var inspector = new PanelContainer { Name = "NodeInspector", Position = new Vector2(1408, 96), Size = new Vector2(464, 900) };
        inspector.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 10));
        AddChild(inspector);
        _inspectorBox = new VBoxContainer();
        _inspectorBox.AddThemeConstantOverride("separation", 10);
        inspector.AddChild(_inspectorBox);
    }

    private static Vector2 MapNodePos(PassiveNodeData node)
        => new(44f + (node.UiX - 160f) * 1.86f, 64f + (node.UiY - 120f) * 1.54f);

    private void OnDrawTreeEdges()
    {
        var canvasRect = new Rect2(Vector2.Zero, _graphCanvas.Size);
        _graphCanvas.DrawRect(canvasRect, UiDesignTokens.DevotionSkyBg, true);
        UiDesignTokens.DrawCornerBrackets(_graphCanvas, canvasRect, UiDesignTokens.BorderGold, 14f, 2f);

        // Celestial devotion starry nebula sky
        foreach (var st in _stars)
        {
            _graphCanvas.DrawCircle(st.Pos, st.Size, new Color(0.82f, 0.86f, 0.96f, st.Alpha));
        }

        float[] bandYs = [120f, 336f, 552f, 768f];
        Color[] bandColors =
        [
            new Color(0.80f, 0.65f, 0.28f, 0.06f),
            new Color(0.75f, 0.25f, 0.22f, 0.06f),
            new Color(0.55f, 0.28f, 0.78f, 0.06f),
            new Color(0.22f, 0.60f, 0.56f, 0.06f)
        ];
        for (int b = 0; b < 4; b++)
        {
            _graphCanvas.DrawRect(new Rect2(10f, bandYs[b] - 96f, canvasRect.Size.X - 20f, 194f), bandColors[b], true);
            _graphCanvas.DrawLine(new Vector2(16f, bandYs[b] + 98f), new Vector2(canvasRect.Size.X - 16f, bandYs[b] + 98f), UiDesignTokens.BorderSubtle with { A = 0.35f }, 1.0f);
        }

        if (Session == null) return;
        var font = ThemeDB.FallbackFont;
        string[] branchTitles =
        [
            "CONSTELLATION I · ASCENDANT MIGHT (ATTRIBUTES)",
            "CONSTELLATION II · CRIMSON REAVER (COMBAT & CRIT)",
            "CONSTELLATION III · ELDRITCH PLAGUE (DOT & AILMENTS)",
            "CONSTELLATION IV · BASTION OF IRON (DEFENSE & UTILITY)"
        ];
        float[] branchYs = [36f, 248f, 464f, 680f];
        for (int i = 0; i < branchTitles.Length && font != null; i++)
        {
            _graphCanvas.DrawString(font, new Vector2(18, branchYs[i]), branchTitles[i], HorizontalAlignment.Left, -1, 13, UiDesignTokens.TextAccentGold);
        }

        // Prerequisite energy beams & PoE mutual-exclusion chains
        foreach (var node in Session.Catalog.PassiveNodes.Values)
        {
            var nodeCenter = MapNodePos(node) + new Vector2(56, 22);
            if (!string.IsNullOrEmpty(node.PrerequisiteNodeId) &&
                Session.Catalog.PassiveNodes.TryGetValue(node.PrerequisiteNodeId, out var req))
            {
                var reqCenter = MapNodePos(req) + new Vector2(56, 22);
                bool bothAllocated = Session.PassiveTree.AllocatedNodeIds.Contains(node.Id) &&
                                     Session.PassiveTree.AllocatedNodeIds.Contains(req.Id);
                if (bothAllocated)
                {
                    _graphCanvas.DrawLine(reqCenter, nodeCenter, UiDesignTokens.BorderGold with { A = 0.25f }, 8.0f);
                    _graphCanvas.DrawLine(reqCenter, nodeCenter, UiDesignTokens.TextAccentGold, 3.4f);
                }
                else
                {
                    _graphCanvas.DrawLine(reqCenter, nodeCenter, UiDesignTokens.BorderSubtle, 1.8f);
                }
            }

            foreach (var altId in node.AlternativeNodes)
            {
                if (string.CompareOrdinal(node.Id, altId) < 0 &&
                    Session.Catalog.PassiveNodes.TryGetValue(altId, out var altNode))
                {
                    var altCenter = MapNodePos(altNode) + new Vector2(56, 22);
                    _graphCanvas.DrawDashedLine(nodeCenter, altCenter, UiDesignTokens.TelegraphDanger with { A = 0.80f }, 2.2f, 6.0f);
                }
            }

            bool taken = Session.PassiveTree.AllocatedNodeIds.Contains(node.Id);
            if (node.IsKeystone)
            {
                _graphCanvas.DrawArc(nodeCenter, 36f, 0f, MathF.Tau, 8, taken ? UiDesignTokens.TextAccentGold : UiDesignTokens.BorderGold with { A = 0.65f }, taken ? 2.6f : 1.6f);
                _graphCanvas.DrawArc(nodeCenter, 30f, 0f, MathF.Tau, 8, UiDesignTokens.BorderGold with { A = 0.45f }, 1.2f);
            }
            else if (taken)
            {
                _graphCanvas.DrawCircle(nodeCenter, 26f, UiDesignTokens.TextAccentGold with { A = 0.22f });
            }
        }
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        int avail = session.PassiveTree.GetAvailablePoints(session.Progression);
        int allocCount = session.PassiveTree.AllocatedNodeIds.Count;
        int asc = 0, rev = 0, eld = 0, bas = 0;
        foreach (string nid in session.PassiveTree.AllocatedNodeIds)
        {
            if (!session.Catalog.PassiveNodes.TryGetValue(nid, out var pn)) continue;
            string b = pn.Branch.ToString();
            if (b.Contains("Attr", StringComparison.OrdinalIgnoreCase)) asc++;
            else if (b.Contains("Combat", StringComparison.OrdinalIgnoreCase)) rev++;
            else if (b.Contains("Dot", StringComparison.OrdinalIgnoreCase)) eld++;
            else bas++;
        }

        _pointsLabel.Text = $"Devotion ◆ Asc:{asc} Rev:{rev} Eld:{eld} Bast:{bas} | Avail:{avail} · Alloc:{allocCount}/{session.Catalog.PassiveNodes.Count}";

        foreach (var ch in _graphCanvas.GetChildren()) ch.QueueFree();
        foreach (var node in session.Catalog.PassiveNodes.Values.OrderBy(n => n.Id, StringComparer.Ordinal))
        {
            bool taken = session.PassiveTree.AllocatedNodeIds.Contains(node.Id);
            bool lockedByAlt = !taken && node.AlternativeNodes.Any(a => session.PassiveTree.AllocatedNodeIds.Contains(a));
            string glyph = node.IsKeystone ? "❖" : taken ? "★" : lockedByAlt ? "✖" : node.Prerequisite == PassivePrerequisiteKind.Alternative ? "◇" : "◆";
            string shortTitle = Loc.Key(node.Name);
            string statHint = Loc.Key(node.Description);
            if (statHint.Length > 18) statHint = statHint[..18];
            string nodeText = $"{glyph} {shortTitle}\n{statHint}";
            var btn = new Button
            {
                Text = nodeText,
                Position = MapNodePos(node),
                Size = new Vector2(112, 44),
                ClipText = true,
                FocusMode = FocusModeEnum.None
            };

            Color border = taken ? UiDesignTokens.TextAccentGold
                : node.IsKeystone ? UiDesignTokens.BorderGold
                : lockedByAlt ? UiDesignTokens.BorderCrimson
                : UiDesignTokens.BorderSubtle;
            Color bgCol = taken ? UiDesignTokens.SurfaceHeader : UiDesignTokens.SurfaceCanvas;
            Color txtCol = taken ? UiDesignTokens.TextAccentGold : lockedByAlt ? UiDesignTokens.TextMuted : UiDesignTokens.TextPrimary;
            UiDesignTokens.ApplyBeveledButtonTheme(btn, border, bgCol, txtCol, padX: 3, padY: 2);

            btn.Pressed += () =>
            {
                _selectedNodeId = node.Id;
                RenderInspector(session, node);
            };
            _graphCanvas.AddChild(btn);
        }

        _graphCanvas.QueueRedraw();

        if (session.Catalog.PassiveNodes.TryGetValue(_selectedNodeId, out var sel))
        {
            RenderInspector(session, sel);
        }
    }

    private void RenderInspector(GameSessionController session, PassiveNodeData node)
    {
        foreach (var ch in _inspectorBox.GetChildren()) ch.QueueFree();

        bool taken = session.PassiveTree.AllocatedNodeIds.Contains(node.Id);
        bool lockedByAlt = !taken && node.AlternativeNodes.Any(a => session.PassiveTree.AllocatedNodeIds.Contains(a));

        var hdrPanel = new PanelContainer();
        hdrPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceHeader, taken ? UiDesignTokens.TextAccentGold : UiDesignTokens.BorderGold, 3, 8));
        var hdrLbl = new Label { Text = $"{node.Id} — {Loc.Key(node.Name)}\nConstellation: {node.Branch}{(node.IsKeystone ? " [KEYSTONE]" : "")}", AutowrapMode = TextServer.AutowrapMode.Word };
        hdrLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        hdrPanel.AddChild(hdrLbl);
        _inspectorBox.AddChild(hdrPanel);

        var desc = new Label { Text = Loc.Key(node.Description), AutowrapMode = TextServer.AutowrapMode.Word };
        _inspectorBox.AddChild(desc);

        string status = taken ? "STATUS: ALLOCATED IN CONSTELLATION" : lockedByAlt ? "STATUS: MUTUALLY EXCLUDED" : "STATUS: AVAILABLE TO UNLOCK";
        var statusLbl = new Label { Text = status };
        statusLbl.AddThemeColorOverride("font_color", taken ? UiDesignTokens.BeneficialTeal : lockedByAlt ? UiDesignTokens.TelegraphDanger : UiDesignTokens.TextPrimary);
        _inspectorBox.AddChild(statusLbl);

        _inspectorBox.AddChild(new Label { Text = $"Prerequisite: {node.Prerequisite} {(string.IsNullOrEmpty(node.PrerequisiteNodeId) ? "Root" : node.PrerequisiteNodeId)}" });
        if (node.AlternativeNodes.Count > 0)
        {
            var altLbl = new Label { Text = $"Exclusive With: {string.Join(", ", node.AlternativeNodes)}", AutowrapMode = TextServer.AutowrapMode.Word };
            altLbl.AddThemeColorOverride("font_color", UiDesignTokens.TelegraphDanger);
            _inspectorBox.AddChild(altLbl);
        }

        var allocBtn = new Button
        {
            Text = taken ? "Already Allocated" : lockedByAlt ? "Locked by Choice" : "Allocate Devotion Point",
            Disabled = taken || lockedByAlt,
            CustomMinimumSize = new Vector2(420, 44),
            FocusMode = FocusModeEnum.None
        };
        UiDesignTokens.ApplyBeveledButtonTheme(allocBtn, UiDesignTokens.BorderGold);
        allocBtn.Pressed += () =>
        {
            session.AllocatePassive(node.Id);
            OnSessionBound(session);
        };
        _inspectorBox.AddChild(allocBtn);
    }
}

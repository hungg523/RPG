using Godot;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Skills;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI.Screens;

public partial class SkillsScreen
{
    private void BuildFishboneStudioPanel(GameSessionController session, SkillData activeSkill, List<SupportData> activeSups)
    {
        var nodes = session.FishboneTree.GetNodesForSkill(activeSkill.Id);
        int availablePts = session.FishboneTree.GetAvailablePoints(session.Progression);

        var topRow = new HBoxContainer();
        topRow.AddThemeConstantOverride("separation", 10);
        _socketComposer.AddChild(topRow);

        var titleLbl = new Label
        {
            Text = nodes.Count > 0
                ? $"{Loc.Key("loc.ui.skills.fishbone")} · {Loc.Key(activeSkill.Name)} · PTS: {availablePts}"
                : $"POE LINKED SKILL CHAIN — SLOT {_selectedSlot}: {Loc.Key(activeSkill.Name)}"
        };
        titleLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        topRow.AddChild(titleLbl);

        if (nodes.Count > 0)
        {
            var toggleBtn = new Button
            {
                Text = _showFishboneView ? "View Support Sockets" : "View Fishbone Tree",
                CustomMinimumSize = new Vector2(180, 28),
                FocusMode = FocusModeEnum.None
            };
            UiDesignTokens.ApplyBeveledButtonTheme(toggleBtn, UiDesignTokens.BeneficialTeal, padX: 4, padY: 2);
            toggleBtn.Pressed += () => { _showFishboneView = !_showFishboneView; OnSessionBound(session); };
            topRow.AddChild(toggleBtn);
        }

        if (_showFishboneView && nodes.Count > 0)
        {
            var fbCanvas = new Control { CustomMinimumSize = new Vector2(820, 210) };
            fbCanvas.Draw += () => DrawFishboneGraph(fbCanvas, session, activeSkill, nodes);
            _socketComposer.AddChild(fbCanvas);

            var nodeGrid = new GridContainer { Columns = 5 };
            nodeGrid.AddThemeConstantOverride("h_separation", 6);
            nodeGrid.AddThemeConstantOverride("v_separation", 4);
            _socketComposer.AddChild(nodeGrid);

            foreach (var node in nodes)
            {
                int rank = session.FishboneTree.GetNodeRank(node.Id);
                bool canAlloc = session.FishboneTree.CanAllocate(node.Id, session.Progression).Success;
                string laneTag = node.Lane == FishboneLane.UpperBranch ? "U" : node.Lane == FishboneLane.LowerBranch ? "L" : "M";
                var nb = new Button
                {
                    Text = $"[{laneTag}{node.ColumnIndex}] {node.Name} ({rank}/{node.MaxRank})",
                    CustomMinimumSize = new Vector2(158, 36),
                    ClipText = true,
                    TooltipText = node.Description + " (Left-click: +1, Right-click/Shift: Refund)",
                    FocusMode = FocusModeEnum.None
                };
                Color bCol = rank > 0 ? UiDesignTokens.TextAccentGold : canAlloc ? UiDesignTokens.BeneficialTeal : UiDesignTokens.BorderSubtle;
                UiDesignTokens.ApplyBeveledButtonTheme(nb, bCol, rank > 0 ? UiDesignTokens.SurfaceHeader : UiDesignTokens.SurfaceCanvas, padX: 3, padY: 2);
                nb.Pressed += () =>
                {
                    if (Input.IsKeyPressed(Key.Shift))
                        session.RefundFishboneNode(node.Id);
                    else
                        session.AllocateFishboneNode(node.Id);
                    OnSessionBound(session);
                };
                nodeGrid.AddChild(nb);
            }
            return;
        }

        // Standard PoE 4-Socket Linked Skill Chain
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
    }

    private static void DrawFishboneGraph(
        Control canvas,
        GameSessionController session,
        SkillData activeSkill,
        IReadOnlyList<FishboneNodeData> nodes)
    {
        var rect = new Rect2(Vector2.Zero, canvas.Size);
        canvas.DrawRect(rect, UiDesignTokens.SurfaceCanvas, true);
        canvas.DrawRect(rect, UiDesignTokens.BorderSubtle, false, 1.5f);
        UiDesignTokens.DrawCornerBrackets(canvas, rect, UiDesignTokens.BorderGold, 10f, 2f);

        var font = ThemeDB.FallbackFont;
        var rootPt = new Vector2(80f, 105f);
        var positions = new Dictionary<string, Vector2>(StringComparer.Ordinal);
        foreach (var n in nodes)
        {
            float px = 180f + (n.ColumnIndex - 1) * 185f;
            float py = n.Lane == FishboneLane.UpperBranch ? 42f : n.Lane == FishboneLane.LowerBranch ? 168f : 105f;
            positions[n.Id] = new Vector2(px, py);
        }

        foreach (var n in nodes)
        {
            var fromPt = string.IsNullOrEmpty(n.ParentNodeId) ? rootPt : positions.GetValueOrDefault(n.ParentNodeId, rootPt);
            var toPt = positions[n.Id];
            bool lit = session.FishboneTree.GetNodeRank(n.Id) > 0;
            canvas.DrawLine(fromPt, toPt, lit ? UiDesignTokens.TextAccentGold : UiDesignTokens.BorderSubtle, lit ? 3.5f : 2.0f);
        }

        Color coreCol = UiDesignTokens.GetDamageTypeColor(activeSkill.DamageType);
        canvas.DrawCircle(rootPt, 32f, UiDesignTokens.SurfaceHeader);
        if (AssetRegistry.TryLoadTexture2D(activeSkill.Id, out var coreTex) && coreTex != null)
        {
            canvas.DrawTextureRect(coreTex, new Rect2(rootPt - new Vector2(18, 18), new Vector2(36, 36)), false);
        }
        canvas.DrawArc(rootPt, 32f, 0f, MathF.Tau, 8, coreCol, 3.0f);

        foreach (var n in nodes)
        {
            var pt = positions[n.Id];
            int rank = session.FishboneTree.GetNodeRank(n.Id);
            bool isTrans = !string.IsNullOrEmpty(n.ExclusiveWithNodeId) || n.ColumnIndex == 4;
            float radius = isTrans ? 22f : 17f;
            Color rim = rank > 0 ? UiDesignTokens.TextAccentGold : UiDesignTokens.BeneficialTeal;
            canvas.DrawCircle(pt, radius, rank > 0 ? UiDesignTokens.SurfaceHeader : UiDesignTokens.SurfaceElevated);
            canvas.DrawArc(pt, radius, 0f, MathF.Tau, isTrans ? 6 : 20, rim, rank > 0 ? 3.0f : 1.6f);
            if (font != null)
            {
                canvas.DrawString(font, pt + new Vector2(-18, 4), $"{rank}/{n.MaxRank}", HorizontalAlignment.Center, 36, 11, UiDesignTokens.TextPrimary);
            }
        }
    }

    private void AppendEquippedGemSocketsInspector(GameSessionController session, IReadOnlyList<ItemComponentData> equippedGems)
    {
        var gemHdr = new Label { Text = Loc.Key("loc.ui.skills.gem_sockets") };
        gemHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _previewInspector.AddChild(gemHdr);

        if (equippedGems.Count == 0)
        {
            _previewInspector.AddChild(new Label { Text = "No Gem Components socketed into equipped items yet." });
            return;
        }

        foreach (var gem in equippedGems)
        {
            var gl = new Label { Text = $"◈ {gem.Id}: {gem.Name} — {gem.Description}", AutowrapMode = TextServer.AutowrapMode.Word };
            gl.AddThemeColorOverride("font_color", UiDesignTokens.InteractableGold);
            _previewInspector.AddChild(gl);
        }
    }
}

using Rpg.Content;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Progression;
using Rpg.Core.Stats;
using Xunit;

namespace Rpg.Tests;

public sealed class ProgressionAndTreeTests
{
    [Fact]
    public void P1_P4_XpCurvePointBudgetsAndLv80MathMatchSpecs()
    {
        Assert.Equal(100L, CharacterProgression.XpForNextLevel(1));
        Assert.Equal((long)Math.Round(100.0 * Math.Pow(10, 1.8)), CharacterProgression.XpForNextLevel(10));

        var player = new Combatant("Ashwalker", CombatantKind.Player, 1);
        var prog = new CharacterProgression();
        int gained = prog.GrantExperience(CharacterProgression.CumulativeXpForLevel(80), player);

        Assert.Equal(79, gained);
        Assert.Equal(80, prog.Level);
        Assert.Equal(40, prog.TotalPassivePointsEarned);      // D-P02
        Assert.Equal(237, prog.UnspentAttributePoints);       // 79 * 3
        Assert.Equal(70, prog.SpecializationPointsEarned);      // 80 - 10

        // +4 HP & +2 Mana per level (+79*4 = +316 HP -> 416 HP base; +79*2 = +158 Mana -> 208 + 10*2? INT 10 = +20 -> 228)
        Assert.True(player.MaxHealth >= 100f + 79f * 4f);
        Assert.True(player.MaxMana >= 50f + 79f * 2f);
    }

    [Fact]
    public void P5_P9_U5_U6_PassiveTreePrerequisitesAlternativeExclusionCascadeRespecAndUndo()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var player = new Combatant("TreeTester", CombatantKind.Player, 1);
        var prog = new CharacterProgression();
        prog.GrantExperience(CharacterProgression.CumulativeXpForLevel(30), player); // 15 passives
        var tree = new PassiveTree(catalog.PassiveNodes.Values);

        // Cannot skip prerequisite root
        Assert.False(tree.Allocate("PNS002", prog, player).Success);

        // Allocate chain PNS001 -> PNS002 -> PNS003 -> PNS004
        Assert.True(tree.Allocate("PNS001", prog, player).Success);
        Assert.True(tree.Allocate("PNS002", prog, player).Success);
        Assert.True(tree.Allocate("PNS003", prog, player).Success);
        Assert.True(tree.Allocate("PNS004", prog, player).Success);

        // U5: Alternative choice PNS005 is mutually blocked once PNS004 is allocated
        var altBlock = tree.CanAllocate("PNS005", prog);
        Assert.False(altBlock.Success);

        // Allocate PNS006 -> PNS007 past PNS003
        Assert.True(tree.Allocate("PNS006", prog, player).Success);
        Assert.True(tree.Allocate("PNS007", prog, player).Success);

        // Single-action UndoLast reverts PNS007 only once
        Assert.True(tree.UndoLast(player).Success);
        Assert.DoesNotContain("PNS007", tree.AllocatedNodeIds);
        Assert.False(tree.UndoLast(player).Success);

        // U6: Cascade respec removing PNS002 orphans PNS003, PNS004, PNS006 cleanly while keeping root PNS001
        var refund = tree.RefundWithCascade("PNS002", player);
        Assert.True(refund.Success);
        Assert.Contains("PNS001", tree.AllocatedNodeIds);
        Assert.DoesNotContain("PNS002", tree.AllocatedNodeIds);
        Assert.DoesNotContain("PNS003", tree.AllocatedNodeIds);
        Assert.DoesNotContain("PNS004", tree.AllocatedNodeIds);
        Assert.DoesNotContain("PNS006", tree.AllocatedNodeIds);

        // Now Alternative branch PNS005 can be unlocked cleanly on fresh run
        Assert.Single(tree.AllocatedNodeIds);
        Assert.Equal(prog.TotalPassivePointsEarned - 1, tree.GetAvailablePoints(prog));
    }
}

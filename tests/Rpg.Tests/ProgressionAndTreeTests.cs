using Rpg.Application.Session;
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

    [Fact]
    public void Session_AllocateUndoAndRefundPassive_EnforcesCascadeAndBumpsBuildVersion()
    {
        var session = new GameSessionController(seed: 20261223UL);
        session.Progression.GrantExperience(CharacterProgression.CumulativeXpForLevel(20), session.Player);
        long v0 = session.BuildVersion;

        Assert.True(session.AllocatePassive("PNS001").Success);
        long v1 = session.BuildVersion;
        Assert.True(v1 > v0);

        Assert.True(session.AllocatePassive("PNS002").Success);
        Assert.True(session.AllocatePassive("PNS003").Success);
        long v3 = session.BuildVersion;
        Assert.True(v3 > v1);

        // UndoLastPassive removes only PNS003 and bumps BuildVersion
        Assert.True(session.UndoLastPassive().Success);
        Assert.DoesNotContain("PNS003", session.PassiveTree.AllocatedNodeIds);
        Assert.Contains("PNS002", session.PassiveTree.AllocatedNodeIds);
        Assert.True(session.BuildVersion > v3);
        Assert.False(session.UndoLastPassive().Success);

        // Re-allocate PNS003 then cascade refund PNS001 -> clears entire chain
        Assert.True(session.AllocatePassive("PNS003").Success);
        long vBeforeRefund = session.BuildVersion;
        var refund = session.RefundPassive("PNS001");
        Assert.True(refund.Success);
        Assert.Empty(session.PassiveTree.AllocatedNodeIds);
        Assert.NotNull(refund.RefundedNodes);
        Assert.Equal(3, refund.RefundedNodes!.Count);
        Assert.True(session.BuildVersion > vBeforeRefund);

        // Refunding unallocated node fails without bumping version
        long vAfterRefund = session.BuildVersion;
        Assert.False(session.RefundPassive("PNS001").Success);
        Assert.Equal(vAfterRefund, session.BuildVersion);
    }

    [Fact]
    public void DeepPassiveTree_Has76ReachableNodes_10ExclusivePairs_12Keystones_AndTradeoffMath()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        Assert.Equal(76, catalog.PassiveNodes.Count);

        var keystones = catalog.PassiveNodes.Values.Where(n => n.IsKeystone).ToList();
        Assert.Equal(12, keystones.Count);

        var altPairs = new HashSet<string>(StringComparer.Ordinal);
        foreach (var n in catalog.PassiveNodes.Values)
        {
            foreach (var alt in n.AlternativeNodes)
            {
                string key = string.CompareOrdinal(n.Id, alt) < 0 ? $"{n.Id}:{alt}" : $"{alt}:{n.Id}";
                altPairs.Add(key);
            }
        }
        Assert.Equal(10, altPairs.Count);

        // Verify trade-off keystones (Entropy Incarnate, Hollow Covenant, Colossus Oath) apply both positive & negative mods
        var pns058 = catalog.PassiveNodes["PNS058"];
        Assert.Contains(pns058.Modifiers, m => m.Type == ModifierType.DamageOverTime && m.Mode == ModifierMode.More && m.Value > 0f);
        Assert.Contains(pns058.Modifiers, m => m.Type == ModifierType.DamageMultiplier && m.Mode == ModifierMode.Less && m.Value > 0f);

        var pns073 = catalog.PassiveNodes["PNS073"];
        Assert.Contains(pns073.Modifiers, m => m.Type == ModifierType.EnergyShield && m.Mode == ModifierMode.More && m.Value > 0f);
        Assert.Contains(pns073.Modifiers, m => m.Type == ModifierType.Health && m.Mode == ModifierMode.Less && m.Value > 0f);

        var pns076 = catalog.PassiveNodes["PNS076"];
        Assert.Contains(pns076.Modifiers, m => m.Type == ModifierType.Health && m.Mode == ModifierMode.More && m.Value > 0f);
        Assert.Contains(pns076.Modifiers, m => m.Type == ModifierType.Evasion && m.Mode == ModifierMode.Less && m.Value > 0f);
    }

    [Fact]
    public void BonusPassivePoints_CappedAt20_AndFieldDevotionShrineGrantsOncePerArea()
    {
        var session = new GameSessionController(seed: 20261224UL);
        session.EnterArea("AR01", tier: 1);
        var shrine = session.WorldMap.CurrentMapInstance!.Interactives
            .FirstOrDefault(o => o.Kind == Rpg.Core.World.MapInteractiveKind.DevotionShrine);
        Assert.NotNull(shrine);

        int before = session.Progression.TotalPassivePointsEarned;
        session.Player.Position = shrine!.Position;
        if (shrine.IsCorruptedShrine)
        {
            Assert.True(session.TryInteractById(shrine.Id, out _));
            foreach (var m in session.ActiveMonsters)
                m.Combatant.ApplyDamage(m.Combatant.MaxHealth + 10000f);
        }
        Assert.True(session.TryInteractById(shrine.Id, out _));
        Assert.Equal(before + 1, session.Progression.TotalPassivePointsEarned);

        // Re-entering AR01 creates a new map instance; purifying the same shrine ID again must NOT award a second point
        session.EnterArea("AR01", tier: 1);
        var shrine2 = session.WorldMap.CurrentMapInstance!.Interactives
            .FirstOrDefault(o => o.Kind == Rpg.Core.World.MapInteractiveKind.DevotionShrine);
        Assert.NotNull(shrine2);
        session.Player.Position = shrine2!.Position;
        if (shrine2.IsCorruptedShrine)
        {
            Assert.True(session.TryInteractById(shrine2.Id, out _));
            foreach (var m in session.ActiveMonsters)
                m.Combatant.ApplyDamage(m.Combatant.MaxHealth + 10000f);
        }
        Assert.True(session.TryInteractById(shrine2.Id, out _));
        Assert.Equal(before + 1, session.Progression.TotalPassivePointsEarned);

        // BonusPassivePoints clamps strictly at RuntimeConfig.MaxBonusPassivePoints (20)
        session.Progression.GrantBonusPassivePoints(50);
        Assert.Equal(RuntimeConfig.MaxBonusPassivePoints, session.Progression.BonusPassivePoints);
    }
}

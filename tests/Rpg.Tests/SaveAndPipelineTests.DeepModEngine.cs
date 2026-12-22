using System.Numerics;
using Rpg.Content;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Godot.Adapters;
using Xunit;

namespace Rpg.Tests;

public sealed partial class SaveAndPipelineTests
{
    [Fact]
    public void FishboneSkillTree_EnforcesSpineConnectivity_MutualExclusiveTransmuters_CascadeRefund_And_MutatesCoreSkills()
    {
        var session = new GameSessionController();
        session.Progression.GrantExperience(50000, session.Player, session.Events);

        // 1. Catalog exposes 30 fishbone nodes (10 each for SKL001, SKL004, SKL006)
        Assert.Equal(30, session.Catalog.FishboneNodes.Count);
        foreach (string skillId in FishboneSkillTree.CoreClassSkillIds)
        {
            Assert.Equal(10, session.FishboneTree.GetNodesForSkill(skillId).Count);
        }

        // 2. Spine prerequisite enforcement: cannot allocate M2 before root M1
        var blocked = session.AllocateFishboneNode("FB_SKL001_M2");
        Assert.False(blocked.Success);

        // Allocate Spine M1 -> M2 (2 ranks = +2 projectiles) and Upper Branch U1 -> U2 -> U3 (Rimefire Transmuter -> Cold)
        Assert.True(session.AllocateFishboneNode("FB_SKL001_M1").Success);
        Assert.True(session.AllocateFishboneNode("FB_SKL001_M2").Success);
        Assert.True(session.AllocateFishboneNode("FB_SKL001_M2").Success);
        Assert.True(session.AllocateFishboneNode("FB_SKL001_U1").Success);
        Assert.True(session.AllocateFishboneNode("FB_SKL001_U2").Success);
        Assert.True(session.AllocateFishboneNode("FB_SKL001_U3").Success);

        // Allocate Lower Branch L1 -> L2, then assert Apex Transmuter L3 is locked by U3
        Assert.True(session.AllocateFishboneNode("FB_SKL001_L1").Success);
        Assert.True(session.AllocateFishboneNode("FB_SKL001_L2").Success);
        var mutualExclusiveBlocked = session.AllocateFishboneNode("FB_SKL001_L3");
        Assert.False(mutualExclusiveBlocked.Success);

        // SkillBar[1] is SKL001 (Fireball)
        var composedCold = session.GetComposedSlotSkill(1);
        Assert.NotNull(composedCold);
        Assert.True(composedCold!.EffectiveProjectileCount >= 3);
        Assert.Equal(DamageType.Cold, composedCold.EffectiveDamageType);
        Assert.True(composedCold.AllocatedFishboneRanks >= 8);

        // 3. Refund U1 cascades to prune U2 and U3, unlocking L3 (Abyssal Brimstone -> Chaos)
        var refundRes = session.RefundFishboneNode("FB_SKL001_U1");
        Assert.True(refundRes.Success);
        Assert.NotNull(refundRes.RefundedNodes);
        Assert.Contains("FB_SKL001_U1", refundRes.RefundedNodes!);
        Assert.Contains("FB_SKL001_U2", refundRes.RefundedNodes!);
        Assert.Contains("FB_SKL001_U3", refundRes.RefundedNodes!);
        Assert.Equal(0, session.FishboneTree.GetNodeRank("FB_SKL001_U3"));

        Assert.True(session.AllocateFishboneNode("FB_SKL001_L3").Success);
        var composedChaos = session.GetComposedSlotSkill(1);
        Assert.NotNull(composedChaos);
        Assert.Equal(DamageType.Chaos, composedChaos!.EffectiveDamageType);
    }

    [Fact]
    public void SocketableGemComponents_MutateAll3CoreSkills_StackWithFishboneTree_And_RoundTripSave()
    {
        var session = new GameSessionController();
        session.Progression.GrantExperience(50000, session.Player, session.Events);

        // 1. All 8 components act as Gem Sockets targeting SKL001, SKL004, and SKL006
        Assert.Equal(8, session.Catalog.Components.Count);
        foreach (var cmp in session.Catalog.Components.Values)
        {
            Assert.NotNull(cmp.TargetCoreSkillIds);
            foreach (string coreId in FishboneSkillTree.CoreClassSkillIds)
            {
                Assert.Contains(coreId, cmp.TargetCoreSkillIds!, StringComparer.OrdinalIgnoreCase);
            }
        }

        // Allocate FB_SKL001_M1 + FB_SKL001_M2 (+1 projectile)
        Assert.True(session.AllocateFishboneNode("FB_SKL001_M1").Success);
        Assert.True(session.AllocateFishboneNode("FB_SKL001_M2").Success);

        // Allocate spare attributes so starter-tier equipment always satisfies stat gates
        session.Progression.TryAllocateAttribute("Strength", 40, session.Player);
        session.Progression.TryAllocateAttribute("Dexterity", 40, session.Player);
        session.Progression.TryAllocateAttribute("Intelligence", 40, session.Player);

        var weaponBase = session.Catalog.BaseItems.Values
            .Where(b => b.Slot == ItemSlot.MainHand)
            .OrderBy(b => b.RequiredLevel)
            .First();
        var chestBase = session.Catalog.BaseItems.Values
            .Where(b => b.Slot == ItemSlot.Chest)
            .OrderBy(b => b.RequiredLevel)
            .First();

        var weapon = new ItemInstance { BaseItem = weaponBase, Rarity = ItemRarity.Magic };
        var chest = new ItemInstance { BaseItem = chestBase, Rarity = ItemRarity.Magic };
        Assert.True(session.Inventory.TryAddItem(weapon));
        Assert.True(session.Inventory.TryAddItem(chest));

        // Socket CMP007 (+2 Proj, +1 Pierce on MainHand) and CMP003 (+1 Pierce, Chaos conversion on Chest)
        Assert.True(session.AttachComponentToItem(weapon.InstanceId, "CMP007").Success);
        Assert.True(session.AttachComponentToItem(chest.InstanceId, "CMP003").Success);

        var tooltip = TooltipBuilder.BuildItemTooltip(weapon);
        Assert.Contains(tooltip.Lines, l => l.Text == "[Gem Socket: Mutates Core Skills (SKL001/004/006)]");

        Assert.True(session.EquipFromInventory(weapon.InstanceId).Success);
        Assert.True(session.EquipFromInventory(chest.InstanceId).Success);
        var equippedGems = session.GetEquippedGemComponents();
        Assert.Equal(2, equippedGems.Count);

        // 2. Verify all 3 core skills are mutated by equipped gem sockets + fishbone tree
        foreach (string coreId in FishboneSkillTree.CoreClassSkillIds)
        {
            var skill = session.Catalog.Skills[coreId];
            var baseline = SkillComposer.Compose(skill, []);
            var mutated = SkillComposer.Compose(skill, [], session.Player, session.Equipment.GetEquippedWeaponAverageDamage(), session.FishboneTree, equippedGems);

            Assert.Equal(2, mutated.ActiveGemSocketCount);
            Assert.Equal(DamageType.Chaos, mutated.EffectiveDamageType);
            Assert.True(mutated.EffectivePierceCount >= baseline.EffectivePierceCount + 2);
            int expectedExtraProj = coreId == "SKL001" ? 3 : 2;
            Assert.True(mutated.EffectiveProjectileCount >= baseline.EffectiveProjectileCount + expectedExtraProj);
        }

        // 3. Save & reload preserves both Fishbone allocations and equipped Socketed Gems
        string tempSavePath = Path.Combine(Path.GetTempPath(), $"rpg_deepmod_{Guid.NewGuid():N}.json");
        try
        {
            Assert.True(session.SaveSlot(tempSavePath).Success);
            var reloaded = new GameSessionController();
            Assert.True(reloaded.LoadSlot(tempSavePath).Success);
            Assert.Equal(1, reloaded.FishboneTree.GetNodeRank("FB_SKL001_M1"));
            Assert.Equal(1, reloaded.FishboneTree.GetNodeRank("FB_SKL001_M2"));
            Assert.Equal(2, reloaded.GetEquippedGemComponents().Count);
        }
        finally
        {
            if (File.Exists(tempSavePath)) File.Delete(tempSavePath);
        }
    }
}

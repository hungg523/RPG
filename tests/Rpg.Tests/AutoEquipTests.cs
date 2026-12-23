using Rpg.Application.Session;
using Rpg.Core.Items;
using Xunit;

namespace Rpg.Tests;

public sealed class AutoEquipTests
{
    [Fact]
    public void AutoEquipBest_FillsEligibleSlotsKeepsLockedItemsAndNeverLosesItems()
    {
        var session = new GameSessionController(seed: 4242UL);
        var affixes = session.Catalog.Affixes.Values.ToList();
        ItemInstance Make(string baseId, ItemRarity rarity) =>
            AffixAndLootGenerator.GenerateItem(session.Catalog.BaseItems[baseId], rarity, 1, affixes, session.Rng);

        var helm = Make("BASE007", ItemRarity.Rare);
        var ringA = Make("BASE023", ItemRarity.Magic);
        var ringB = Make("BASE023", ItemRarity.Magic);
        var lockedChest = Make("BASE012", ItemRarity.Rare);
        foreach (var item in new[] { helm, ringA, ringB, lockedChest })
        {
            Assert.True(session.Inventory.TryAddItem(item));
        }
        session.Equipment.Unequip(ItemSlot.Helm, session.Player);
        session.Equipment.Unequip(ItemSlot.RingLeft, session.Player);
        session.Equipment.Unequip(ItemSlot.RingRight, session.Player);

        int OwnedCount() => session.Inventory.Items.Count + session.Inventory.OverflowItems.Count + session.Equipment.EquippedItems.Count;
        int ownedBefore = OwnedCount();
        float healthBefore = session.Player.Health;

        int equipped = session.AutoEquipBest();

        Assert.True(equipped >= 3);
        Assert.Same(helm, session.Equipment.GetEquipped(ItemSlot.Helm));
        var rings = new[] { session.Equipment.GetEquipped(ItemSlot.RingLeft), session.Equipment.GetEquipped(ItemSlot.RingRight) };
        Assert.Contains(ringA, rings);
        Assert.Contains(ringB, rings);
        Assert.Contains(session.Inventory.Items, p => p.Item == lockedChest);
        Assert.Equal(ownedBefore, OwnedCount());
        Assert.True(session.Player.Health <= healthBefore + 0.001f);

        Assert.Equal(0, session.AutoEquipBest());
    }
}

using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Modifiers;

namespace Rpg.Core.Items;

public sealed record EquipValidationResult(bool Success, string Reason = "", ItemInstance? DisplacedItem = null);

/// <summary>
/// Manages the 10 canonical equipment slots (`14` §5) with classless level/attribute gating,
/// two-handed offhand eviction, quiver-requires-bow rule, and derived-stat recompute.
/// </summary>
public sealed class EquipmentManager
{
    private readonly Dictionary<ItemSlot, ItemInstance> _equipped = new();

    public IReadOnlyDictionary<ItemSlot, ItemInstance> EquippedItems => _equipped;

    public ItemInstance? GetEquipped(ItemSlot slot)
        => _equipped.TryGetValue(slot, out var item) ? item : null;

    public float GetEquippedWeaponAverageDamage()
    {
        if (!_equipped.TryGetValue(ItemSlot.MainHand, out var weapon)) return 0f;
        var local = weapon.GetResolvedLocalStats();
        return (local.MinDmg + local.MaxDmg) * 0.5f;
    }

    public List<ItemComponentData> GetSocketedComponents(IReadOnlyDictionary<string, ItemComponentData> componentCatalog)
    {
        var list = new List<ItemComponentData>();
        foreach (var item in _equipped.Values)
        {
            if (!string.IsNullOrEmpty(item.AttachedComponentId) &&
                componentCatalog.TryGetValue(item.AttachedComponentId, out var cmp))
            {
                list.Add(cmp);
            }
        }
        return list;
    }

    public EquipValidationResult TryEquip(
        ItemInstance item,
        Combatant character,
        EventBus? events = null,
        ItemSlot? explicitRingSlot = null)
    {
        // `14` §5.3 equip checks in order:
        // 1. Level requirement
        if (character.Level < item.BaseItem.RequiredLevel)
        {
            return new EquipValidationResult(false, $"Requires Level {item.BaseItem.RequiredLevel}");
        }

        // 2. Attributes (STR/DEX/INT)
        if (character.Derived.Strength < item.BaseItem.RequiredStrength)
            return new EquipValidationResult(false, $"Requires {item.BaseItem.RequiredStrength} Strength");
        if (character.Derived.Dexterity < item.BaseItem.RequiredDexterity)
            return new EquipValidationResult(false, $"Requires {item.BaseItem.RequiredDexterity} Dexterity");
        if (character.Derived.Intelligence < item.BaseItem.RequiredIntelligence)
            return new EquipValidationResult(false, $"Requires {item.BaseItem.RequiredIntelligence} Intelligence");

        // 3. Determine slot (rings can equip into RingLeft or RingRight)
        ItemSlot targetSlot = item.BaseItem.Slot;
        if (item.BaseItem.ItemClass == ItemClass.Ring)
        {
            targetSlot = explicitRingSlot ?? (!_equipped.ContainsKey(ItemSlot.RingLeft) ? ItemSlot.RingLeft : ItemSlot.RingRight);
        }

        // Two-hand vs OffHand mutual rule (`14` §5.2)
        if (targetSlot == ItemSlot.OffHand &&
            _equipped.TryGetValue(ItemSlot.MainHand, out var mh) &&
            mh.BaseItem.Hands == WeaponHands.TwoHand)
        {
            return new EquipValidationResult(false, "Two-handed weapon occupies off-hand");
        }

        // Quiver requires a Bow in MainHand (`14` §5.2)
        if (targetSlot == ItemSlot.Quiver &&
            (!_equipped.TryGetValue(ItemSlot.MainHand, out var mainWep) || mainWep.BaseItem.ItemClass != ItemClass.Bow))
        {
            return new EquipValidationResult(false, "Quiver requires a Bow in MainHand");
        }

        _equipped.TryGetValue(targetSlot, out var displaced);
        _equipped[targetSlot] = item;

        // If equipping a TwoHand weapon, clear OffHand (except Quiver for Bows!)
        if (targetSlot == ItemSlot.MainHand && item.BaseItem.Hands == WeaponHands.TwoHand)
        {
            if (_equipped.TryGetValue(ItemSlot.OffHand, out var offHandItem))
            {
                displaced ??= offHandItem;
                _equipped.Remove(ItemSlot.OffHand);
            }
            if (item.BaseItem.ItemClass != ItemClass.Bow)
            {
                _equipped.Remove(ItemSlot.Quiver);
            }
        }

        SyncModifiersToCharacter(character);
        events?.Publish(new CombatEvent(CombatEventKind.ItemEquipped, character.Id, character.Id, RefId: item.BaseItem.Id), character, character);
        return new EquipValidationResult(true, "Equipped", displaced);
    }

    public ItemInstance? Unequip(ItemSlot slot, Combatant character)
    {
        if (!_equipped.Remove(slot, out var removed)) return null;
        SyncModifiersToCharacter(character);
        return removed;
    }

    public void RestoreSnapshot(IReadOnlyDictionary<ItemSlot, ItemInstance> snapshot, Combatant character)
    {
        _equipped.Clear();
        foreach (var kv in snapshot) _equipped[kv.Key] = kv.Value;
        SyncModifiersToCharacter(character);
    }

    public void SyncModifiersToCharacter(Combatant character)
    {
        var mods = new List<Modifier>();
        foreach (var item in _equipped.Values)
        {
            mods.AddRange(item.GetCharacterModifiers());
        }
        character.BaseArmour = _equipped.Values.Sum(i => i.GetResolvedLocalStats().Armour);
        character.SetEquipmentModifiers(mods);
    }
}

/// <summary>
/// 12×8 grid inventory with overflow list (`17` §4.1, Test U4 — drops are never silently lost).
/// </summary>
public sealed class InventoryGrid
{
    public sealed record PlacedItem(ItemInstance Item, int GridX, int GridY);

    private readonly bool[,] _occupied = new bool[RuntimeConfig.InventoryWidth, RuntimeConfig.InventoryHeight];
    private readonly List<PlacedItem> _items = [];
    private readonly List<ItemInstance> _overflow = [];

    public IReadOnlyList<PlacedItem> Items => _items;
    public IReadOnlyList<ItemInstance> OverflowItems => _overflow;

    public bool TryAddItem(ItemInstance item)
    {
        int w = Math.Clamp(item.BaseItem.Width, 1, RuntimeConfig.InventoryWidth);
        int h = Math.Clamp(item.BaseItem.Height, 1, RuntimeConfig.InventoryHeight);

        for (int y = 0; y <= RuntimeConfig.InventoryHeight - h; y++)
        {
            for (int x = 0; x <= RuntimeConfig.InventoryWidth - w; x++)
            {
                if (CanFitAt(x, y, w, h))
                {
                    MarkCells(x, y, w, h, true);
                    _items.Add(new PlacedItem(item, x, y));
                    return true;
                }
            }
        }

        _overflow.Add(item);
        return false;
    }

    public void AddOverflowItem(ItemInstance item) => _overflow.Add(item);

    public bool RemoveItem(Guid instanceId)
    {
        var placed = _items.FirstOrDefault(p => p.Item.InstanceId == instanceId);
        if (placed != null)
        {
            MarkCells(placed.GridX, placed.GridY, placed.Item.BaseItem.Width, placed.Item.BaseItem.Height, false);
            _items.Remove(placed);
            return true;
        }

        var ov = _overflow.FirstOrDefault(i => i.InstanceId == instanceId);
        if (ov != null)
        {
            _overflow.Remove(ov);
            return true;
        }

        return false;
    }

    private bool CanFitAt(int startX, int startY, int w, int h)
    {
        for (int dy = 0; dy < h; dy++)
            for (int dx = 0; dx < w; dx++)
                if (_occupied[startX + dx, startY + dy])
                    return false;
        return true;
    }

    private void MarkCells(int startX, int startY, int w, int h, bool value)
    {
        for (int dy = 0; dy < h; dy++)
            for (int dx = 0; dx < w; dx++)
                _occupied[startX + dx, startY + dy] = value;
    }
}

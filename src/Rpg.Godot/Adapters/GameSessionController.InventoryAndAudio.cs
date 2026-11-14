using Rpg.Content;
using Rpg.Core.AI;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Items;
using Rpg.Core.Progression;
using Rpg.Core.Save;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.Status;
using Rpg.Core.World;

namespace Rpg.Godot.Adapters;

public sealed partial class GameSessionController
{
    public bool TryPickupGroundLootAt(System.Numerics.Vector2 worldPos, float radiusMeters = 2.2f)
    {
        if (GroundLoot.Count == 0) return false;
        float rSq = radiusMeters * radiusMeters;
        int bestIdx = -1;
        float bestDistSq = float.MaxValue;
        for (int i = 0; i < GroundLoot.Count; i++)
        {
            float dSq = System.Numerics.Vector2.DistanceSquared(GroundLoot[i].WorldPosition, worldPos);
            if (dSq <= rSq && dSq < bestDistSq)
            {
                bestDistSq = dSq;
                bestIdx = i;
            }
        }

        if (bestIdx < 0) return false;
        var entry = GroundLoot[bestIdx];
        GroundLoot.RemoveAt(bestIdx);
        bool stowed = Inventory.TryAddItem(entry.Item);
        RecordAudioVfx("SFX_LOOT_PICKUP");
        LastStatusToast = stowed
            ? $"Picked up {entry.Item.DisplayName}"
            : $"Picked up {entry.Item.DisplayName} -> Overflow Tray";
        return true;
    }

    public EquipValidationResult EquipFromInventory(Guid itemInstanceId)
    {
        var item = Inventory.Items.FirstOrDefault(p => p.Item.InstanceId == itemInstanceId)?.Item
            ?? Inventory.OverflowItems.FirstOrDefault(i => i.InstanceId == itemInstanceId);
        if (item == null)
        {
            LastStatusToast = "Item not found in satchel.";
            return new EquipValidationResult(false, "Item not found in satchel.");
        }

        var res = Equipment.TryEquip(item, Player, Events);
        if (!res.Success)
        {
            LastStatusToast = res.Reason;
            return res;
        }

        Inventory.RemoveItem(itemInstanceId);
        if (res.DisplacedItem != null)
        {
            Inventory.TryAddItem(res.DisplacedItem);
        }

        LastStatusToast = $"Equipped {item.DisplayName}";
        return res;
    }

    public bool UnequipToInventory(ItemSlot slot)
    {
        var removed = Equipment.Unequip(slot, Player);
        if (removed == null) return false;
        Inventory.TryAddItem(removed);
        LastStatusToast = $"Unequipped {removed.DisplayName}";
        return true;
    }

    public ComposedSkill? GetComposedSlotSkill(int slotIndex)
    {
        if (!SkillBar.TryGetValue(slotIndex, out var entry) || !Catalog.Skills.TryGetValue(entry.SkillId, out var skill))
            return null;

        var sups = entry.SupportIds
            .Where(Catalog.Supports.ContainsKey)
            .Select(id => Catalog.Supports[id])
            .ToList();

        return SkillComposer.Compose(skill, sups, Player, Equipment.GetEquippedWeaponAverageDamage());
    }

    public ItemTooltipModel BuildTooltip(ItemInstance item)
    {
        Equipment.EquippedItems.TryGetValue(item.BaseItem.Slot, out var equipped);
        return TooltipBuilder.BuildItemTooltip(item, equipped, Player);
    }

    private void RegisterAudioVfxObservers()
    {
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_CRIT", CombatEventKind.OnCritical, 900, (_, _, _) => RecordAudioVfx("SFX_HIT_CRIT")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_HIT", CombatEventKind.OnHit, 900, (_, _, _) => RecordAudioVfx("SFX_HIT_PHYS")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_CAST", CombatEventKind.OnStart, 900, (_, _, _) => RecordAudioVfx("SFX_SKILL_CAST")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_KILL", CombatEventKind.OnKill, 900, (_, _, _) => RecordAudioVfx("SFX_LOOT_DROP")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_BOSS", CombatEventKind.BossPhaseChanged, 900, (_, _, _) => RecordAudioVfx("SFX_BOSS_PHASE")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_EQUIP", CombatEventKind.ItemEquipped, 900, (_, _, _) => RecordAudioVfx("SFX_EQUIP")));
        Events.RegisterHandler(new TriggerHandlerEntry("AUDIO_LVL", CombatEventKind.LevelUp, 900, (_, _, _) => RecordAudioVfx("SFX_LEVEL_UP")));
    }

    private void RecordAudioVfx(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        RecentAudioVfxEvents.Add(key);
        if (RecentAudioVfxEvents.Count > 32)
        {
            RecentAudioVfxEvents.RemoveAt(0);
        }
    }

    public Dictionary<string, double> FlaskCooldownUntil { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool TryUseUtilityFlask(string flaskName, float cooldownSeconds = 8.0f)
    {
        if (string.IsNullOrWhiteSpace(flaskName) || !Player.IsAlive) return false;

        if (FlaskCooldownUntil.TryGetValue(flaskName, out double readyAt) && Clock.ElapsedSeconds < readyAt)
        {
            double rem = readyAt - Clock.ElapsedSeconds;
            LastStatusToast = $"{flaskName} Flask on cooldown ({rem:F1}s)";
            return false;
        }

        DoTs.ClearTarget(Player.Id);
        Player.SetStatusModifiers([]);
        Player.RestoreFullResources();
        FlaskCooldownUntil[flaskName] = Clock.ElapsedSeconds + cooldownSeconds;
        LastStatusToast = $"[{flaskName} Flask Active — Cleansed & Restored ({cooldownSeconds:F0}s CD)]";
        return true;
    }
}

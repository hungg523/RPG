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

namespace Rpg.Application.Session;

public sealed partial class GameSessionController
{
    public bool TryPickupGroundLootAt(System.Numerics.Vector2 worldPos, float radiusMeters = RuntimeConfig.GroundLootClickRadiusMeters, float playerPickupRangeMeters = RuntimeConfig.GroundLootPickupRangeMeters)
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
        float playerDistSq = System.Numerics.Vector2.DistanceSquared(Player.Position, entry.WorldPosition);
        if (playerDistSq > playerPickupRangeMeters * playerPickupRangeMeters)
        {
            MoveTargetWorld = entry.WorldPosition;
            LastStatusToast = $"Moving to pick up {entry.Item.DisplayName}...";
            return true;
        }

        GroundLoot.RemoveAt(bestIdx);
        bool stowed = Inventory.TryAddItem(entry.Item);
        BumpBuildVersion();
        RecordAudioVfx("SFX_LOOT_PICKUP");
        LastStatusToast = stowed
            ? $"Picked up {entry.Item.DisplayName}"
            : $"Picked up {entry.Item.DisplayName} -> Overflow Tray";
        return true;
    }

    public bool TryPickupGroundLootById(Guid itemInstanceId, float playerPickupRangeMeters = RuntimeConfig.GroundLootPickupRangeMeters + 0.4f)
    {
        int idx = GroundLoot.FindIndex(g => g.Item.InstanceId == itemInstanceId);
        if (idx < 0) return false;

        var entry = GroundLoot[idx];
        float playerDistSq = System.Numerics.Vector2.DistanceSquared(Player.Position, entry.WorldPosition);
        if (playerDistSq > playerPickupRangeMeters * playerPickupRangeMeters)
        {
            MoveTargetWorld = entry.WorldPosition;
            LastStatusToast = $"Moving to pick up {entry.Item.DisplayName}...";
            return true;
        }

        GroundLoot.RemoveAt(idx);
        bool stowed = Inventory.TryAddItem(entry.Item);
        BumpBuildVersion();
        RecordAudioVfx("SFX_LOOT_PICKUP");
        LastStatusToast = stowed
            ? $"Picked up {entry.Item.DisplayName}"
            : $"Picked up {entry.Item.DisplayName} -> Overflow Tray";
        return true;
    }

    public bool TryPickupNearestLoot(float rangeMeters = RuntimeConfig.GroundLootPickupRangeMeters, ItemRarity minRarity = ItemRarity.Common, string? lootFilterMode = null)
    {
        if (GroundLoot.Count == 0) return false;
        float rSq = rangeMeters * rangeMeters;
        int bestIdx = -1;
        float bestDistSq = float.MaxValue;
        bool currencyOnly = string.Equals(lootFilterMode, "currency", StringComparison.OrdinalIgnoreCase);
        for (int i = 0; i < GroundLoot.Count; i++)
        {
            var item = GroundLoot[i].Item;
            if (currencyOnly)
            {
                if (!IsPriorityLoot(item)) continue;
            }
            else if (item.Rarity < minRarity)
            {
                continue;
            }
            float dSq = System.Numerics.Vector2.DistanceSquared(GroundLoot[i].WorldPosition, Player.Position);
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

    private static bool IsPriorityLoot(ItemInstance item)
    {
        if (item.Rarity == ItemRarity.Unique || !string.IsNullOrEmpty(item.UniqueId)) return true;
        if (item.IsMonsterInfrequent || !string.IsNullOrEmpty(item.MonsterInfrequentId)) return true;
        if (!string.IsNullOrEmpty(item.AttachedComponentId)) return true;
        string name = (item.DisplayName ?? string.Empty).ToUpperInvariant();
        string baseId = (item.BaseItem.Id ?? string.Empty).ToUpperInvariant();
        return baseId.StartsWith("CUR_", StringComparison.Ordinal) ||
               baseId.StartsWith("CMP", StringComparison.Ordinal) ||
               name.Contains("FLAME CRYSTAL", StringComparison.Ordinal) ||
               name.Contains("FLAME DUST", StringComparison.Ordinal) ||
               name.Contains("FLAME SAND", StringComparison.Ordinal) ||
               name.Contains("SOVEREIGN FLAME CORE", StringComparison.Ordinal) ||
               name.Contains("KINDLING MARK", StringComparison.Ordinal) ||
               name.Contains("CINDERWAKE", StringComparison.Ordinal) ||
               name.Contains("ASHEN SEAL", StringComparison.Ordinal) ||
               name.Contains("FURNACE BLOOM", StringComparison.Ordinal) ||
               name.Contains("SUNDERING EMBER", StringComparison.Ordinal) ||
               name.Contains("SOVEREIGN BRAND", StringComparison.Ordinal);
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

        BumpBuildVersion();
        LastStatusToast = $"Equipped {item.DisplayName}";
        return res;
    }

    public bool UnequipToInventory(ItemSlot slot)
    {
        var removed = Equipment.Unequip(slot, Player);
        if (removed == null) return false;
        Inventory.TryAddItem(removed);
        BumpBuildVersion();
        LastStatusToast = $"Unequipped {removed.DisplayName}";
        return true;
    }

    public void SeedStarterCraftingResources()
    {
        CurrencyStash.Clear();
        CurrencyStash[CurrencyOrbType.Transmutation] = 5;
        CurrencyStash[CurrencyOrbType.Alteration] = 5;
        CurrencyStash[CurrencyOrbType.Regal] = 3;
        CurrencyStash[CurrencyOrbType.Alchemy] = 3;
        CurrencyStash[CurrencyOrbType.Chaos] = 3;
        CurrencyStash[CurrencyOrbType.Exalted] = 2;

        ComponentStash.Clear();
        foreach (string compId in Catalog.Components.Keys)
        {
            ComponentStash[compId] = 2;
        }
        ComponentStash["MAT_IRONSHARD"] = 4;
        ComponentStash["MAT_FALLGLASSDUST"] = 4;
        ComponentStash["MAT_ASHHIDE"] = 3;
        ComponentStash["MAT_VOIDESSENCE"] = 2;
    }

    public ItemInstance? FindOwnedItem(Guid itemInstanceId, out bool isEquipped)
    {
        var equipped = Equipment.EquippedItems.Values.FirstOrDefault(e => e.InstanceId == itemInstanceId);
        if (equipped != null)
        {
            isEquipped = true;
            return equipped;
        }

        isEquipped = false;
        return Inventory.Items.FirstOrDefault(p => p.Item.InstanceId == itemInstanceId)?.Item
            ?? Inventory.OverflowItems.FirstOrDefault(o => o.InstanceId == itemInstanceId);
    }

    public CraftingActionResult CraftItemWithOrb(Guid itemInstanceId, CurrencyOrbType orb)
    {
        int available = CurrencyStash.GetValueOrDefault(orb, 0);
        if (available <= 0)
        {
            LastStatusToast = $"No {orb} Orbs remaining in stash.";
            return new CraftingActionResult(false, LastStatusToast);
        }

        var item = FindOwnedItem(itemInstanceId, out bool isEquipped);
        if (item == null)
        {
            LastStatusToast = "Target item not found.";
            return new CraftingActionResult(false, LastStatusToast);
        }

        var result = HybridCraftingAndComponentSystem.ApplyCurrencyOrb(item, orb, Catalog.Affixes.Values.ToList(), Rng, Catalog.ItemRules.CraftingRules);
        if (!result.Success)
        {
            LastStatusToast = result.Message;
            return result;
        }

        CurrencyStash[orb] = available - 1;
        if (isEquipped)
        {
            Equipment.SyncModifiersToCharacter(Player);
            Player.RecomputeStats(preserveRatios: true);
        }

        BumpBuildVersion();
        RecordAudioVfx("SFX_EQUIP");
        Events.Publish(new Rpg.Core.Events.CombatEvent(Rpg.Core.Events.CombatEventKind.ItemCrafted, Player.Id, Guid.Empty, RefId: orb.ToString()));
        foreach (var grant in Quests.RecordProgress(Rpg.Core.World.QuestObjectiveKind.CraftItem, orb.ToString(), 1, playerLevel: Progression.Level))
            ApplyQuestRewards(grant);
        LastStatusToast = result.Message;
        return result;
    }

    public CraftingActionResult AttachComponentToItem(Guid itemInstanceId, string componentId)
    {
        int available = ComponentStash.GetValueOrDefault(componentId, 0);
        if (available <= 0)
        {
            LastStatusToast = $"No {componentId} component remaining in stash.";
            return new CraftingActionResult(false, LastStatusToast);
        }

        if (!Catalog.Components.TryGetValue(componentId, out var component))
        {
            LastStatusToast = $"Unknown component {componentId}.";
            return new CraftingActionResult(false, LastStatusToast);
        }

        var item = FindOwnedItem(itemInstanceId, out bool isEquipped);
        if (item == null)
        {
            LastStatusToast = "Target item not found.";
            return new CraftingActionResult(false, LastStatusToast);
        }

        var result = HybridCraftingAndComponentSystem.AttachComponent(item, component);
        if (!result.Success)
        {
            LastStatusToast = result.Message;
            return result;
        }

        ComponentStash[componentId] = available - 1;
        if (isEquipped)
        {
            Equipment.SyncModifiersToCharacter(Player);
            Player.RecomputeStats(preserveRatios: true);
        }

        BumpBuildVersion();
        RecordAudioVfx("SFX_EQUIP");
        Events.Publish(new Rpg.Core.Events.CombatEvent(Rpg.Core.Events.CombatEventKind.ItemCrafted, Player.Id, Guid.Empty, RefId: componentId));
        foreach (var grant in Quests.RecordProgress(Rpg.Core.World.QuestObjectiveKind.CraftItem, componentId, 1, playerLevel: Progression.Level))
            ApplyQuestRewards(grant);
        LastStatusToast = result.Message;
        return result;
    }

    public ItemInstance? TryRollMonsterInfrequentDrop(string monsterTemplateId, int areaLevel, bool guaranteedForBoss = false)
    {
        if (Catalog.MonsterInfrequents.Count == 0)
            return null;

        var matching = Catalog.MonsterInfrequents.Values
            .Where(mi => mi.DropSourceMonsterIds.Contains(monsterTemplateId, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (matching.Count == 0 && guaranteedForBoss)
            matching = Catalog.MonsterInfrequents.Values.ToList();

        if (matching.Count == 0)
            return null;

        var chosen = matching[Rng.NextInt(0, matching.Count)];
        if (!guaranteedForBoss && Rng.NextFloat() > chosen.DropChance)
            return null;

        if (!Catalog.BaseItems.TryGetValue(chosen.BaseItemId, out var baseItem))
            return null;

        return HybridCraftingAndComponentSystem.CreateMonsterInfrequentItem(
            chosen, baseItem, areaLevel, Catalog.Affixes.Values.ToList(), Rng);
    }

    private void GrantRandomOrbAndComponent(int orbCount = 1, int componentCount = 1, bool allowMythic = false)
    {
        var grantedLabels = new List<string>();
        Catalog.DropTables.TryGetValue(Rpg.Content.DropTableCatalogFactory.IdCurrencyPool, out var currencyTable);
        Catalog.DropTables.TryGetValue(Rpg.Content.DropTableCatalogFactory.IdComponentPool, out var componentTable);

        for (int i = 0; i < orbCount; i++)
        {
            var orb = (currencyTable != null
                ? DropTableResolver.RollCurrencyFromTable(currencyTable, WorldMap.CurrentEndgameTier, Rng)
                : null)
                ?? AffixAndLootGenerator.RollCurrencyOrb(Rng, WorldMap.CurrentEndgameTier);
            CurrencyStash[orb] = CurrencyStash.GetValueOrDefault(orb, 0) + 1;
            string curLabel = CurrencyAliasResolver.GetDisplayName(orb.ToString());
            grantedLabels.Add($"+1 {curLabel}");
            if (orb is CurrencyOrbType.Chaos or CurrencyOrbType.Exalted)
            {
                AddFloatingNumber($"+1 {curLabel}", Player.Position, isCritical: true, isDot: false, isImmune: false);
            }
        }

        var compKeys = Catalog.Components.Keys.ToList();
        int scaledComponentCount = ScaleComponentDropCount(componentCount);
        for (int i = 0; i < scaledComponentCount && compKeys.Count > 0; i++)
        {
            string? cid = (componentTable != null
                ? DropTableResolver.RollComponentFromTable(componentTable, WorldMap.EffectiveMonsterLevel, allowMythic, Rng)
                : null)
                ?? AffixAndLootGenerator.RollComponentId(Rng, compKeys, WorldMap.EffectiveMonsterLevel, allowMythic);
            if (string.IsNullOrEmpty(cid)) continue;
            ComponentStash[cid] = ComponentStash.GetValueOrDefault(cid, 0) + 1;
            string compName = Catalog.Components.TryGetValue(cid, out var cDef) ? cDef.Name : cid;
            grantedLabels.Add($"+1 {compName}");
            AddFloatingNumber($"+1 {compName}", Player.Position, isCritical: false, isDot: true, isImmune: false);
        }

        if (grantedLabels.Count > 0)
        {
            LastStatusToast = $"Loot: {string.Join(", ", grantedLabels)}";
        }
    }

    public IReadOnlyList<ItemComponentData> GetEquippedGemComponents()
        => Equipment.GetSocketedComponents(Catalog.Components);

    public ComposedSkill? GetComposedSlotSkill(int slotIndex)
    {
        if (!SkillBar.TryGetValue(slotIndex, out var entry) || !Catalog.Skills.TryGetValue(entry.SkillId, out var skill))
            return null;

        var sups = entry.SupportIds
            .Where(Catalog.Supports.ContainsKey)
            .Select(id => Catalog.Supports[id])
            .ToList();

        return SkillComposer.Compose(skill, sups, Player, Equipment.GetEquippedWeaponAverageDamage(), FishboneTree, GetEquippedGemComponents());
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
        SequencedAudioVfxEvents.Add(new Rpg.Application.Contracts.AudioVfxEventDto(++_audioSequence, key));
        if (SequencedAudioVfxEvents.Count > 32)
        {
            SequencedAudioVfxEvents.RemoveAt(0);
        }
    }

    public const int MaxFlaskCharges = 3;
    public const float DefaultFlaskCooldownSeconds = 8.0f;

    private static readonly HashSet<string> AllowedFlaskNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Life", "Mana", "Quicksilver", "Amethyst", "Granite", "Diamond", "Utility"
    };

    public Dictionary<string, double> FlaskCooldownUntil { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> FlaskCharges { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Life"] = MaxFlaskCharges,
        ["Mana"] = MaxFlaskCharges
    };

    public void RefillAllFlaskCharges()
    {
        FlaskCharges["Life"] = MaxFlaskCharges;
        FlaskCharges["Mana"] = MaxFlaskCharges;
        foreach (var k in FlaskCharges.Keys.ToList())
            FlaskCharges[k] = MaxFlaskCharges;
    }

    public void GrantFlaskCharge(int amount = 1)
    {
        if (amount <= 0) return;
        foreach (var k in FlaskCharges.Keys.ToList())
            FlaskCharges[k] = Math.Min(MaxFlaskCharges, FlaskCharges[k] + amount);
    }

    public bool TryUseUtilityFlask(string flaskName, float cooldownSeconds = DefaultFlaskCooldownSeconds)
    {
        if (string.IsNullOrWhiteSpace(flaskName) || !Player.IsAlive) return false;
        string normalized = flaskName.Trim();
        if (!AllowedFlaskNames.Contains(normalized)) return false;

        if (FlaskCooldownUntil.TryGetValue(normalized, out double readyAt) && Clock.ElapsedSeconds < readyAt)
        {
            double rem = readyAt - Clock.ElapsedSeconds;
            LastStatusToast = $"{normalized} Flask on cooldown ({rem:F1}s)";
            return false;
        }

        if (!FlaskCharges.TryGetValue(normalized, out int charges))
            charges = MaxFlaskCharges;
        if (charges <= 0)
        {
            LastStatusToast = $"{normalized} Flask empty — defeat enemies or visit the Wellspring.";
            return false;
        }

        DoTs.ClearTarget(Player.Id);
        Player.SetStatusModifiers([]);
        if (normalized.Equals("Life", StringComparison.OrdinalIgnoreCase))
        {
            Player.Health = Player.MaxHealth;
            Player.Mana = MathF.Min(Player.MaxMana, Player.Mana + Player.MaxMana * 0.35f);
        }
        else if (normalized.Equals("Mana", StringComparison.OrdinalIgnoreCase))
        {
            Player.Mana = Player.MaxMana;
            Player.Health = MathF.Min(Player.MaxHealth, Player.Health + Player.MaxHealth * 0.35f);
        }
        else
        {
            Player.RestoreFullResources();
        }
        FlaskCharges[normalized] = charges - 1;
        FlaskCooldownUntil[normalized] = Clock.ElapsedSeconds + MathF.Max(0.5f, cooldownSeconds);
        LastStatusToast = $"[{normalized} Flask Active ({charges - 1}/{MaxFlaskCharges} charges, {cooldownSeconds:F0}s CD)]";
        return true;
    }
}

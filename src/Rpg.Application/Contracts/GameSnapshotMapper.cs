using System.Numerics;
using Rpg.Application.Channels;
using Rpg.Application.Session;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Progression;
using Rpg.Core.Stats;
using Rpg.Core.World;

namespace Rpg.Application.Contracts;

/// <summary>
/// Maps live `GameSessionController` state into JSON-safe DTO snapshots (`Vec2Dto`, Base64 tiles).
/// Must only be called from inside the owning `GameInstanceActor` single-writer loop.
/// </summary>
public static class GameSnapshotMapper
{
    public static Vec2Dto ToDto(Vector2 v) => new(v.X, v.Y);

    public static MapTerrainSnapshot BuildMapTerrain(
        GameSessionController session,
        string channelId = "",
        string channelName = "")
    {
        var map = session.WorldMap.CurrentArea;
        var inst = session.WorldMap.CurrentMapInstance;
        string areaId = map?.Id ?? "AR01";
        string areaName = map != null ? Loc.Key(map.Name) : areaId;
        string tileset = map?.Tileset ?? "fields";

        int originX = inst?.OriginX ?? -8;
        int originY = inst?.OriginY ?? -10;
        int width = inst?.Width ?? 0;
        int height = inst?.Height ?? 0;
        string tilesBase64 = string.Empty;

        if (inst != null && width > 0 && height > 0)
        {
            var raw = new byte[width * height];
            for (int y = 0; y < height; y++)
            {
                int rowOffset = y * width;
                for (int x = 0; x < width; x++)
                {
                    raw[rowOffset + x] = (byte)inst.Tiles[x, y];
                }
            }
            tilesBase64 = Convert.ToBase64String(raw);
        }

        var exitPos = session.GetExitPortalWorldPosition();
        bool isExitUnlocked = map != null && map.Exits.Count > 0 &&
            session.WorldMap.CanUseExit(map.Exits[0], session.Catalog.Acts);

        return new MapTerrainSnapshot(
            AreaId: areaId,
            AreaName: areaName,
            Tileset: tileset,
            AreaSeed: session.WorldMap.CurrentAreaSeed,
            OriginX: originX,
            OriginY: originY,
            Width: width,
            Height: height,
            TilesBase64: tilesBase64,
            ActiveCheckpoint: ToDto(session.WorldMap.ActiveCheckpoint),
            ExitPortalPosition: exitPos.HasValue ? ToDto(exitPos.Value) : null,
            NextExitAreaId: session.GetNextExitAreaId(),
            IsExitUnlocked: isExitUnlocked,
            EffectiveMonsterLevel: session.WorldMap.EffectiveMonsterLevel,
            CurrentEndgameTier: session.WorldMap.CurrentEndgameTier,
            HighestTierUnlocked: session.WorldMap.HighestTierUnlocked,
            ActiveMapModifiers: session.WorldMap.ActiveMapModifiers.Select(m => Loc.Key(m.NameKey)).ToList(),
            QuestObjective: session.GetActiveQuestObjectiveText(),
            Interactives: MapInteractives(session),
            ChannelId: channelId,
            ChannelName: channelName,
            IsPrivateInstance: session.IsPrivateMapInstance);
    }

    public static WorldTickSnapshot BuildWorldTick(
        GameSessionController session,
        Guid instanceId,
        Guid characterId,
        bool includeExplored,
        string channelId = "",
        string channelName = "",
        IReadOnlyList<OtherPlayerDto>? otherPlayers = null)
    {
        double now = session.Clock.ElapsedSeconds;
        var player = session.Player;
        var map = session.WorldMap.CurrentArea;

        var skillCooldowns = new Dictionary<int, float>(session.SkillBar.Count);
        foreach (var kv in session.SkillBar)
        {
            float rem = session.SkillExecutor.GetCooldownRemaining(player.Id, kv.Value.SkillId, now);
            if (rem > 0.01f) skillCooldowns[kv.Key] = MathF.Round(rem, 2);
        }

        var flaskCooldowns = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in session.FlaskCooldownUntil)
        {
            float rem = MathF.Max(0f, (float)(kv.Value - now));
            if (rem > 0.01f) flaskCooldowns[kv.Key] = MathF.Round(rem, 2);
        }

        int level = session.Progression.Level;
        long floorXp = CharacterProgression.CumulativeXpForLevel(level);
        long nextXp = level >= RuntimeConfig.MaxLevel
            ? floorXp
            : CharacterProgression.CumulativeXpForLevel(level + 1);

        var playerDto = new PlayerTickDto(
            Id: player.Id,
            Name: player.Name,
            Archetype: session.ActiveBuildArchetype,
            Level: level,
            ExperienceTotal: session.Progression.ExperienceTotal,
            CurrentLevelFloorXp: floorXp,
            NextLevelXp: nextXp,
            Position: ToDto(player.Position),
            MoveTarget: session.MoveTargetWorld.HasValue ? ToDto(session.MoveTargetWorld.Value) : null,
            Health: player.Health,
            MaxHealth: player.MaxHealth,
            Mana: player.Mana,
            MaxMana: player.MaxMana,
            EnergyShield: player.EnergyShield,
            MaxEnergyShield: player.MaxEnergyShield,
            IsAlive: player.IsAlive,
            InCombat: player.InCombat(now),
            UnspentAttributePoints: session.Progression.UnspentAttributePoints,
            UnspentPassivePoints: session.PassiveTree.GetAvailablePoints(session.Progression),
            SkillCooldowns: skillCooldowns,
            FlaskCooldowns: flaskCooldowns,
            RespawnGraceRemainingSeconds: MathF.Round(session.RespawnGraceRemainingSeconds, 1));

        int bossPhase = session.WorldMap.CurrentBossController?.CurrentPhase ?? 1;
        var monsters = new List<MonsterTickDto>(session.ActiveMonsters.Count);
        foreach (var m in session.ActiveMonsters)
        {
            if (!m.Combatant.IsAlive) continue;
            monsters.Add(new MonsterTickDto(
                Id: m.Combatant.Id,
                TemplateId: m.Template.Id,
                Name: Loc.Key(m.Template.Name),
                Kind: m.Template.Kind.ToString(),
                Level: m.Combatant.Level,
                Position: ToDto(m.Combatant.Position),
                Health: m.Combatant.Health,
                MaxHealth: m.Combatant.MaxHealth,
                IsImmuneToDamage: m.Combatant.IsImmuneToDamage,
                DotCount: session.DoTs.GetEffectsOnTarget(m.Combatant.Id).Count,
                BossPhase: m.Template.Kind == CombatantKind.Boss ? bossPhase : 0));
        }

        var loot = session.GroundLoot
            .Select(g => new GroundLootDto(
                g.Item.InstanceId,
                g.Item.DisplayName,
                g.Item.BaseItem.Id,
                g.Item.UniqueId,
                g.Item.Rarity.ToString(),
                ToDto(g.WorldPosition),
                ClassifyLootCategory(g.Item),
                g.Item.MonsterInfrequentId))
            .ToList();

        var floating = session.FloatingNumbers
            .Select(f => new FloatingNumberDto(
                f.Text,
                ToDto(f.WorldPosition),
                f.IsCritical,
                f.IsDot,
                f.IsImmune,
                f.RemainingSeconds,
                f.TotalSeconds))
            .ToList();

        var pings = session.VisualPings
            .Select(p => new VisualPingDto(
                ToDto(p.CenterMeters),
                p.RadiusMeters,
                p.DamageType.ToString(),
                p.IsBeneficial,
                p.RemainingSeconds,
                p.TotalSeconds))
            .ToList();

        string? exploredBase64 = includeExplored ? EncodeExplored(session.WorldMap.CurrentMapInstance) : null;
        bool isExitUnlocked = map != null && map.Exits.Count > 0 &&
            session.WorldMap.CanUseExit(map.Exits[0], session.Catalog.Acts);

        return new WorldTickSnapshot(
            InstanceId: instanceId,
            CharacterId: characterId,
            ServerTick: session.Clock.TickCount,
            ElapsedSeconds: now,
            AreaId: map?.Id ?? "AR01",
            AreaSeed: session.WorldMap.CurrentAreaSeed,
            IsBossDoorLocked: session.WorldMap.IsBossDoorLocked,
            IsExitUnlocked: isExitUnlocked,
            Player: playerDto,
            Monsters: monsters,
            GroundLoot: loot,
            FloatingNumbers: floating,
            VisualPings: pings,
            ExploredBase64: exploredBase64,
            RecentAudioVfx: session.RecentAudioVfxEvents.TakeLast(6).ToList(),
            LastStatusToast: session.LastStatusToast,
            Interactives: MapInteractives(session),
            ChannelId: channelId,
            ChannelName: channelName,
            IsPrivateInstance: session.IsPrivateMapInstance,
            OtherPlayers: otherPlayers ?? []);
    }

    public static InventoryAndBuildSnapshot BuildInventoryAndBuild(GameSessionController session, Guid characterId)
    {
        var equipment = new Dictionary<string, ItemSummaryDto>(session.Equipment.EquippedItems.Count);
        foreach (var kv in session.Equipment.EquippedItems)
        {
            equipment[kv.Key.ToString()] = MapItem(session, kv.Value, 0, 0);
        }

        var bag = session.Inventory.Items
            .Select(p => MapItem(session, p.Item, p.GridX, p.GridY))
            .ToList();

        var overflow = session.Inventory.OverflowItems
            .Select(i => MapItem(session, i, -1, -1))
            .ToList();

        var currencies = session.CurrencyStash.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value);
        var components = new Dictionary<string, int>(session.ComponentStash, StringComparer.Ordinal);

        var skillBar = session.SkillBar
            .OrderBy(kv => kv.Key)
            .Select(kv =>
            {
                var composed = session.GetComposedSlotSkill(kv.Key);
                string skillName = session.Catalog.Skills.TryGetValue(kv.Value.SkillId, out var sk)
                    ? Loc.Key(sk.Name)
                    : kv.Value.SkillId;
                return new SkillSlotDto(
                    kv.Key,
                    kv.Value.SkillId,
                    skillName,
                    kv.Value.SupportIds.ToList(),
                    composed?.EffectiveResourceCost ?? 0f,
                    composed?.EffectiveCooldown ?? 0f,
                    composed?.PreviewEstimatedDps ?? 0f,
                    (composed?.EffectiveDamageType ?? DamageType.Physical).ToString());
            })
            .ToList();

        int armourTotal = session.Equipment.EquippedItems.Values.Sum(i => i.GetResolvedLocalStats().Armour);
        var d = session.Player.Derived;
        var resistances = Enum.GetValues<DamageType>()
            .ToDictionary(dt => dt.ToString(), dt => d.Resistances.TryGetValue(dt, out float val) ? val : 0f);

        var statsDto = new DerivedStatsDto(
            d.MaxHealth,
            d.MaxMana,
            d.MaxEnergyShield,
            d.Strength,
            d.Dexterity,
            d.Intelligence,
            d.Accuracy,
            d.Evasion,
            armourTotal,
            d.CritChance,
            d.CritMultiplier,
            d.BlockChance,
            resistances);

        var quests = session.Quests.Catalog.Values
            .OrderBy(q => q.Category == Rpg.Core.World.QuestCategory.Main ? 0 : 1)
            .ThenBy(q => q.Id, StringComparer.Ordinal)
            .Select(q =>
            {
                session.Quests.States.TryGetValue(q.Id, out var st);
                int stepIdx = st?.CurrentStepIndex ?? 0;
                var step = stepIdx < q.Steps.Count ? q.Steps[stepIdx] : q.Steps.LastOrDefault();
                var objs = (step?.Objectives ?? [])
                    .Select(o =>
                    {
                        int cur = st?.ObjectiveCounts.GetValueOrDefault(o.Id, 0) ?? 0;
                        string desc = !string.IsNullOrEmpty(o.DescriptionKey) ? Loc.Key(o.DescriptionKey) : $"{o.Kind}: {o.RefId}";
                        return new QuestObjectiveSnapshotDto(o.Id, desc, cur, o.RequiredCount, o.Optional, cur >= o.RequiredCount);
                    })
                    .ToList();
                return new QuestSnapshotDto(
                    q.Id, q.ActId, q.Category.ToString(), Loc.Key(q.TitleKey), Loc.Key(q.SummaryKey),
                    (st?.Status ?? Rpg.Core.World.QuestStatus.Locked).ToString(),
                    q.GiverNpcId, q.TurnInNpcId, step?.TargetAreaId, objs, q.Rewards.Xp, q.Rewards.FlameDust);
            })
            .ToList();

        var npcMarkers = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var npcId in session.Catalog.Npcs.Keys)
        {
            string? marker = session.Quests.GetNpcMarker(npcId);
            if (!string.IsNullOrEmpty(marker)) npcMarkers[npcId] = marker;
        }

        return new InventoryAndBuildSnapshot(
            CharacterId: characterId,
            CharacterName: session.Player.Name,
            Archetype: session.ActiveBuildArchetype,
            Level: session.Progression.Level,
            UnspentAttributePoints: session.Progression.UnspentAttributePoints,
            UnspentPassivePoints: session.PassiveTree.GetAvailablePoints(session.Progression),
            TotalPassivePointsEarned: session.Progression.TotalPassivePointsEarned,
            Equipment: equipment,
            BagItems: bag,
            OverflowItems: overflow,
            CurrencyStash: currencies,
            ComponentStash: components,
            SkillBar: skillBar,
            UnlockedSkillIds: session.Progression.UnlockedSkillIds.ToList(),
            UnlockedSupportIds: session.Progression.UnlockedSupportIds.ToList(),
            AllocatedPassiveIds: session.PassiveTree.AllocatedNodeIds.ToList(),
            FishboneNodeRanks: new Dictionary<string, int>(session.FishboneTree.AllocatedRanks, StringComparer.Ordinal),
            DerivedStats: statsDto,
            UnlockedWaypointIds: session.UnlockedWaypointIds.OrderBy(x => x, StringComparer.Ordinal).ToList(),
            ClearedAreaIds: session.WorldMap.ClearedAreaIds.OrderBy(x => x, StringComparer.Ordinal).ToList(),
            CompletedActIds: session.WorldMap.CompletedActIds.OrderBy(x => x, StringComparer.Ordinal).ToList(),
            CurrentAreaId: session.WorldMap.CurrentArea?.Id ?? "AR01",
            CurrentEndgameTier: session.WorldMap.CurrentEndgameTier,
            HighestTierUnlocked: session.WorldMap.HighestTierUnlocked,
            LastStatusToast: session.LastStatusToast,
            Quests: quests,
            NpcQuestMarkers: npcMarkers);
    }

    private static ItemSummaryDto MapItem(GameSessionController session, ItemInstance item, int gridX, int gridY)
    {
        var tooltip = session.BuildTooltip(item);
        return new ItemSummaryDto(
            item.InstanceId,
            item.BaseItem.Id,
            item.UniqueId,
            item.DisplayName,
            item.BaseItem.Slot.ToString(),
            item.BaseItem.ItemClass.ToString(),
            item.Rarity.ToString(),
            item.ItemLevel,
            item.BaseItem.Width,
            item.BaseItem.Height,
            gridX,
            gridY,
            item.AttachedComponentId,
            item.MonsterInfrequentId,
            item.BaseItem.RequiredLevel,
            tooltip.Lines.Select(l => new TooltipLineDto(l.Text, l.ColorHex, l.ModeLabel)).ToList(),
            tooltip.CompareDiffLines.Select(l => new TooltipLineDto(l.Text, l.ColorHex, l.ModeLabel)).ToList());
    }

    private static List<MapInteractiveDto> MapInteractives(GameSessionController session)
    {
        var list = new List<MapInteractiveDto>();
        string areaId = session.WorldMap.CurrentArea?.Id ?? string.Empty;

        if (areaId == "AR01" && !session.IntroSupplyCacheOpened)
        {
            list.Add(new MapInteractiveDto(
                "AR01_CACHE",
                "SupplyCache",
                new Vec2Dto(6f, 2f),
                "Wayfarer Supply Cache",
                false,
                false,
                false));
        }
        else if (areaId == "AR04")
        {
            list.Add(new MapInteractiveDto("AR04_WELL", "Wellspring", new Vec2Dto(-4f, 2.5f), "Sanctuary Wellspring", false, false, false));
            list.Add(new MapInteractiveDto("AR04_STASH", "Stash", new Vec2Dto(0f, -3.5f), "Caravan Stash", false, false, false));
            list.Add(new MapInteractiveDto("AR04_OBELISK", "Obelisk", new Vec2Dto(4.5f, 2.5f), "Waygate Obelisk", false, false, false));
        }

        if (session.WorldMap.CurrentMapInstance is { } inst)
        {
            foreach (var obj in inst.Interactives)
            {
                list.Add(new MapInteractiveDto(
                    obj.Id,
                    obj.Kind.ToString(),
                    ToDto(obj.Position),
                    obj.DisplayName,
                    obj.IsActivated,
                    obj.IsCorruptedShrine,
                    obj.GuardingWaveSpawned));
            }
        }
        return list;
    }

    private static string ClassifyLootCategory(ItemInstance item)
    {
        string id = $"{item.BaseItem.Id} {item.DisplayName}".ToUpperInvariant();
        if (id.Contains("FLAME CRYSTAL", StringComparison.Ordinal) ||
            id.Contains("FLAME_CRYSTAL", StringComparison.Ordinal) ||
            id.Contains("SOVEREIGN FLAME CORE", StringComparison.Ordinal) ||
            id.Contains("FLAME SAND", StringComparison.Ordinal) ||
            id.Contains("FLAME DUST", StringComparison.Ordinal))
        {
            return "FlameCrystal";
        }
        if (id.Contains("CUR_", StringComparison.Ordinal) ||
            id.Contains("ORB_", StringComparison.Ordinal) ||
            id.Contains("KINDLING MARK", StringComparison.Ordinal) ||
            id.Contains("SUNDERING EMBER", StringComparison.Ordinal) ||
            id.Contains("ASHEN SEAL", StringComparison.Ordinal) ||
            id.Contains("SOVEREIGN BRAND", StringComparison.Ordinal) ||
            id.Contains("FURNACE BLOOM", StringComparison.Ordinal) ||
            id.Contains("CINDERWAKE SPARK", StringComparison.Ordinal))
        {
            return "Currency";
        }
        if (id.Contains("CMP", StringComparison.Ordinal)) return "Component";
        if (!string.IsNullOrWhiteSpace(item.MonsterInfrequentId) ||
            item.DisplayName.StartsWith("[MI]", StringComparison.OrdinalIgnoreCase) ||
            id.Contains("ASHMARKED", StringComparison.Ordinal))
        {
            return "AshmarkedRelic";
        }
        if (item.Rarity == ItemRarity.Unique || !string.IsNullOrWhiteSpace(item.UniqueId))
        {
            return "Unique";
        }
        return "Equipment";
    }

    private static string? EncodeExplored(GeneratedMapInstance? inst)
    {
        if (inst == null || inst.Width <= 0 || inst.Height <= 0) return null;
        int total = inst.Width * inst.Height;
        int byteLen = (total + 7) / 8;
        var bytes = new byte[byteLen];
        for (int y = 0; y < inst.Height; y++)
        {
            int rowOffset = y * inst.Width;
            for (int x = 0; x < inst.Width; x++)
            {
                if (!inst.Explored[x, y]) continue;
                int bitIndex = rowOffset + x;
                bytes[bitIndex >> 3] |= (byte)(1 << (bitIndex & 7));
            }
        }
        return Convert.ToBase64String(bytes);
    }
}

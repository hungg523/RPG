using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Modifiers;
using Rpg.Core.Progression;
using Rpg.Core.Stats;
using Rpg.Core.World;

namespace Rpg.Core.Save;

public sealed record SavedAffixDto(string AffixId, int TierNumber, float Value);

public sealed record SavedItemDto
{
    public string BaseItemId { get; init; } = string.Empty;
    public ItemRarity Rarity { get; init; }
    public int ItemLevel { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string? UniqueId { get; init; }
    public List<SavedAffixDto> Prefixes { get; init; } = [];
    public List<SavedAffixDto> Suffixes { get; init; } = [];
}

public sealed record SavedSkillSlotDto(int SlotIndex, string SkillId, List<string> SupportIds);

public sealed record SaveRngStateDto(ulong Seed, ulong S0, ulong S1, ulong S2, ulong S3);

public sealed class SaveModel
{
    public int FormatVersion { get; set; } = (int)RuntimeConfig.CurrentSaveFormatVersion;
    public string CharacterName { get; set; } = "Ashwalker";
    public int Level { get; set; } = 1;
    public long ExperienceTotal { get; set; }
    public int UnspentAttributePoints { get; set; }
    public int Strength { get; set; } = 10;
    public int Dexterity { get; set; } = 10;
    public int Intelligence { get; set; } = 10;

    public List<string> PassiveNodeIds { get; set; } = [];
    public List<string> UnlockedSkillIds { get; set; } = [];
    public List<string> UnlockedSupportIds { get; set; } = [];
    public List<SavedSkillSlotDto> SkillBar { get; set; } = [];
    public Dictionary<ItemSlot, SavedItemDto> Equipment { get; set; } = new();
    public List<SavedItemDto> Inventory { get; set; } = [];

    public string CurrentAreaId { get; set; } = "AR01";
    public int HighestEndgameTierUnlocked { get; set; } = 4;
    public List<string> ClearedAreaIds { get; set; } = [];
    public List<string> CompletedActIds { get; set; } = [];
    public List<string> KilledBossIds { get; set; } = [];
    public List<string> UnlockedAchievementIds { get; set; } = [];
    public Dictionary<string, int> AchievementCounters { get; set; } = new();
    public List<string> UnlockedLoreIds { get; set; } = [];

    public float UiScalePercent { get; set; } = 100f;
    public float MasterVolume { get; set; } = 0.8f;

    public SaveRngStateDto RngState { get; set; } = new(1, 1, 2, 3, 4);
    public double GameClockSeconds { get; set; }
    public long TickCount { get; set; }
    public double PlaytimeSeconds { get; set; }
    public string ContentHash { get; set; } = "v1.11-slice";
}

public sealed record SaveSlotMeta(int Slot, string CharacterName, int Level, double PlaytimeSeconds, string AreaId, DateTimeOffset SavedAt);

public interface ISaveMigration
{
    int FromVersion { get; }
    int ToVersion { get; }
    JsonObject Apply(JsonObject payload);
}

public sealed class SaveV0ToV1Migration : ISaveMigration
{
    public int FromVersion => 0;
    public int ToVersion => 1;

    public JsonObject Apply(JsonObject payload)
    {
        var copy = JsonNode.Parse(payload.ToJsonString())!.AsObject();
        copy["FormatVersion"] = 1;
        if (!copy.ContainsKey("UiScalePercent")) copy["UiScalePercent"] = 100f;
        if (!copy.ContainsKey("UnlockedLoreIds")) copy["UnlockedLoreIds"] = new JsonArray();
        if (!copy.ContainsKey("KilledBossIds")) copy["KilledBossIds"] = new JsonArray();
        return copy;
    }
}

public sealed record SaveLoadResult(bool Success, SaveModel? Model, IReadOnlyList<string> Warnings, string ErrorMessage = "");

/// <summary>
/// Binary crash-safe save serializer implementing `13` §2–§8 (`"ARPGSAVE"` header + uint32 version +
/// uint32 length + uint32 crc32 + GZip(UTF-8 JSON)), migration chain, atomic `.tmp`/`.bak` swap, and mod tolerance.
/// </summary>
public sealed class SaveManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true
    };

    private static readonly uint[] Crc32Table = BuildCrc32Table();
    private readonly Dictionary<int, ISaveMigration> _migrations = new();
    private SaveModel? _pendingAutosave;

    public bool HasPendingCombatSave => _pendingAutosave != null;

    public SaveManager()
    {
        RegisterMigration(new SaveV0ToV1Migration());
    }

    public void RegisterMigration(ISaveMigration migration)
        => _migrations[migration.FromVersion] = migration;

    public byte[] SerializeToBytes(SaveModel model)
    {
        model.FormatVersion = (int)RuntimeConfig.CurrentSaveFormatVersion;
        string json = JsonSerializer.Serialize(model, JsonOptions);
        byte[] utf8 = Encoding.UTF8.GetBytes(json);

        byte[] gzBytes;
        using (var ms = new MemoryStream())
        {
            using (var gz = new GZipStream(ms, CompressionLevel.Optimal, leaveOpen: true))
            {
                gz.Write(utf8, 0, utf8.Length);
            }
            gzBytes = ms.ToArray();
        }

        uint crc = ComputeCrc32(gzBytes);

        using var outStream = new MemoryStream(20 + gzBytes.Length);
        using var writer = new BinaryWriter(outStream, Encoding.UTF8, leaveOpen: true);
        writer.Write(RuntimeConfig.SaveMagicHi);
        writer.Write(RuntimeConfig.SaveMagicLo);
        writer.Write((uint)model.FormatVersion);
        writer.Write((uint)gzBytes.Length);
        writer.Write(crc);
        writer.Write(gzBytes);
        writer.Flush();
        return outStream.ToArray();
    }

    public SaveLoadResult SaveToFile(string filePath, SaveModel model, bool isInCombat = false)
    {
        if (isInCombat)
        {
            _pendingAutosave = model;
            return new SaveLoadResult(true, model, ["Save deferred until outside active combat tick."]);
        }

        _pendingAutosave = null;
        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        byte[] bytes = SerializeToBytes(model);
        string tmpPath = filePath + ".tmp";
        string bakPath = filePath + ".bak";

        using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            fs.Write(bytes, 0, bytes.Length);
            fs.Flush(flushToDisk: true);
        }

        if (File.Exists(filePath))
        {
            File.Copy(filePath, bakPath, overwrite: true);
            File.Replace(tmpPath, filePath, bakPath, ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(tmpPath, filePath, overwrite: true);
        }

        return new SaveLoadResult(true, model, []);
    }

    public SaveLoadResult FlushDeferredSave(string filePath, bool isInCombat)
    {
        if (_pendingAutosave == null || isInCombat)
        {
            return new SaveLoadResult(false, null, [], "No flushable pending save.");
        }
        return SaveToFile(filePath, _pendingAutosave, isInCombat: false);
    }

    public SaveLoadResult LoadFromFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return new SaveLoadResult(false, null, [], $"Save file not found: {filePath}");
        }

        byte[] raw = File.ReadAllBytes(filePath);
        var result = DeserializeFromBytes(raw);
        if (result.Success) return result;

        // Auto-restore `.bak` on CRC/payload corruption (`13` §6, Test S5)
        string bakPath = filePath + ".bak";
        if (File.Exists(bakPath))
        {
            byte[] bakRaw = File.ReadAllBytes(bakPath);
            var bakRes = DeserializeFromBytes(bakRaw);
            if (bakRes.Success)
            {
                var warnings = bakRes.Warnings.ToList();
                warnings.Add($"Primary save corrupt ({result.ErrorMessage}); restored from .bak.");
                File.Copy(bakPath, filePath, overwrite: true);
                return new SaveLoadResult(true, bakRes.Model, warnings);
            }
        }

        return result;
    }

    public SaveLoadResult DeserializeFromBytes(byte[] raw)
    {
        if (raw.Length < 20) return new SaveLoadResult(false, null, [], "Not a valid save file (header too short).");

        using var ms = new MemoryStream(raw);
        using var reader = new BinaryReader(ms, Encoding.UTF8, leaveOpen: true);

        uint magicHi = reader.ReadUInt32();
        uint magicLo = reader.ReadUInt32();
        if (magicHi != RuntimeConfig.SaveMagicHi || magicLo != RuntimeConfig.SaveMagicLo)
        {
            return new SaveLoadResult(false, null, [], "Not a save file (invalid ARPGSAVE magic).");
        }

        int version = (int)reader.ReadUInt32();
        if (version > RuntimeConfig.CurrentSaveFormatVersion)
        {
            return new SaveLoadResult(false, null, [], $"Save is from a newer version ({version} > {RuntimeConfig.CurrentSaveFormatVersion}).");
        }

        uint payloadLength = reader.ReadUInt32();
        uint expectedCrc = reader.ReadUInt32();
        if (ms.Position + payloadLength > raw.Length)
        {
            return new SaveLoadResult(false, null, [], "Save payload length truncated.");
        }

        byte[] gzBytes = reader.ReadBytes((int)payloadLength);
        uint actualCrc = ComputeCrc32(gzBytes);
        if (actualCrc != expectedCrc)
        {
            return new SaveLoadResult(false, null, [], $"Save CRC mismatch (expected 0x{expectedCrc:X8}, got 0x{actualCrc:X8}).");
        }

        string json;
        try
        {
            using var gzStream = new GZipStream(new MemoryStream(gzBytes), CompressionMode.Decompress);
            using var sr = new StreamReader(gzStream, Encoding.UTF8);
            json = sr.ReadToEnd();
        }
        catch (Exception ex)
        {
            return new SaveLoadResult(false, null, [], $"Save decompression failed: {ex.Message}");
        }

        JsonObject? node;
        try
        {
            node = JsonNode.Parse(json)?.AsObject();
        }
        catch (Exception ex)
        {
            return new SaveLoadResult(false, null, [], $"Save JSON parse error: {ex.Message}");
        }
        if (node == null) return new SaveLoadResult(false, null, [], "Empty save payload.");

        while (version < RuntimeConfig.CurrentSaveFormatVersion)
        {
            if (!_migrations.TryGetValue(version, out var mig))
            {
                return new SaveLoadResult(false, null, [], $"Missing save migration from version {version}.");
            }
            node = mig.Apply(node);
            version = mig.ToVersion;
        }

        var model = node.Deserialize<SaveModel>(JsonOptions);
        if (model == null) return new SaveLoadResult(false, null, [], "Failed to deserialize SaveModel.");

        var warnings = ClampUnvalidatedFields(model);
        return new SaveLoadResult(true, model, warnings);
    }

    /// <summary>
    /// Security & content tolerance pass (`13` §4.3 / §8, Tests S7–S9):
    /// clamps legal attribute/level bounds and recomputes derived state into live entities without hard crashes.
    /// </summary>
    public static List<string> ClampUnvalidatedFields(SaveModel model)
    {
        var warnings = new List<string>();
        int clampedLevel = Math.Clamp(model.Level, 1, RuntimeConfig.MaxLevel);
        if (clampedLevel != model.Level)
        {
            warnings.Add($"Level {model.Level} clamped to {clampedLevel}.");
            model.Level = clampedLevel;
        }

        int maxAttrBudget = 30 + (model.Level - 1) * RuntimeConfig.AttributesPerLevel;
        int totalAllocated = Math.Max(0, model.Strength) + Math.Max(0, model.Dexterity) + Math.Max(0, model.Intelligence) + Math.Max(0, model.UnspentAttributePoints);
        if (totalAllocated > maxAttrBudget)
        {
            warnings.Add($"Attribute points ({totalAllocated}) exceed legal cap ({maxAttrBudget}); clamped.");
            model.Strength = Math.Clamp(model.Strength, 10, maxAttrBudget);
            model.Dexterity = Math.Clamp(model.Dexterity, 10, Math.Max(10, maxAttrBudget - model.Strength));
            model.Intelligence = Math.Clamp(model.Intelligence, 10, Math.Max(10, maxAttrBudget - model.Strength - model.Dexterity));
            model.UnspentAttributePoints = Math.Max(0, maxAttrBudget - (model.Strength + model.Dexterity + model.Intelligence));
        }

        int maxPassives = CharacterProgression.GetPassivePointsForLevel(model.Level);
        if (model.PassiveNodeIds.Count > maxPassives)
        {
            warnings.Add($"Passive allocation count truncated from {model.PassiveNodeIds.Count} to {maxPassives}.");
            model.PassiveNodeIds = model.PassiveNodeIds.Take(maxPassives).ToList();
        }

        model.UiScalePercent = Math.Clamp(model.UiScalePercent, 80f, 120f);
        model.MasterVolume = Math.Clamp(model.MasterVolume, 0f, 1f);
        return warnings;
    }

    public static SaveModel CaptureState(
        Combatant player,
        CharacterProgression progression,
        PassiveTree tree,
        EquipmentManager equipment,
        InventoryGrid inventory,
        IReadOnlyList<SavedSkillSlotDto> skillBar,
        WorldMapManager world,
        AchievementTracker achievements,
        IReadOnlyCollection<string> unlockedLoreIds,
        SeededRng rng,
        GameClock clock,
        float uiScalePercent = 100f)
    {
        var state = rng.GetState();
        var model = new SaveModel
        {
            CharacterName = player.Name,
            Level = progression.Level,
            ExperienceTotal = progression.ExperienceTotal,
            UnspentAttributePoints = progression.UnspentAttributePoints,
            Strength = progression.AllocatedStrength,
            Dexterity = progression.AllocatedDexterity,
            Intelligence = progression.AllocatedIntelligence,
            PassiveNodeIds = tree.AllocatedNodeIds.ToList(),
            UnlockedSkillIds = progression.UnlockedSkillIds.ToList(),
            UnlockedSupportIds = progression.UnlockedSupportIds.ToList(),
            SkillBar = skillBar.ToList(),
            CurrentAreaId = world.CurrentArea?.Id ?? "AR01",
            HighestEndgameTierUnlocked = world.HighestTierUnlocked,
            ClearedAreaIds = world.ClearedAreaIds.ToList(),
            CompletedActIds = world.CompletedActIds.ToList(),
            KilledBossIds = world.KilledBossIds.ToList(),
            UnlockedAchievementIds = achievements.UnlockedIds.ToList(),
            AchievementCounters = new Dictionary<string, int>(achievements.ProgressCounters),
            UnlockedLoreIds = unlockedLoreIds.ToList(),
            UiScalePercent = uiScalePercent,
            RngState = new SaveRngStateDto(rng.Seed, state.S0, state.S1, state.S2, state.S3),
            GameClockSeconds = clock.ElapsedSeconds,
            TickCount = clock.TickCount,
            PlaytimeSeconds = clock.ElapsedSeconds
        };

        foreach (var kv in equipment.EquippedItems)
        {
            model.Equipment[kv.Key] = ToSavedItem(kv.Value);
        }

        foreach (var placed in inventory.Items)
        {
            model.Inventory.Add(ToSavedItem(placed.Item));
        }

        return model;
    }

    public static List<string> ApplyToRuntime(
        SaveModel model,
        Combatant player,
        CharacterProgression progression,
        PassiveTree tree,
        EquipmentManager equipment,
        InventoryGrid inventory,
        WorldMapManager world,
        AchievementTracker achievements,
        GameClock clock,
        IReadOnlyDictionary<string, BaseItemData> bases,
        IReadOnlyDictionary<string, AffixData> affixes,
        IReadOnlyDictionary<string, UniqueItemData> uniques,
        IReadOnlyDictionary<string, Rpg.Core.Skills.SkillData> skills,
        out List<SavedSkillSlotDto> restoredSkillBar,
        out SeededRng restoredRng)
    {
        var warnings = ClampUnvalidatedFields(model);
        progression.RestoreState(model.Level, model.ExperienceTotal, model.UnspentAttributePoints, model.Strength, model.Dexterity, model.Intelligence, player);

        foreach (var s in model.UnlockedSkillIds)
        {
            if (skills.ContainsKey(s)) progression.UnlockedSkillIds.Add(s);
            else warnings.Add($"Deleted skill ID {s} skipped on load.");
        }

        restoredSkillBar = [];
        foreach (var slot in model.SkillBar)
        {
            if (!skills.ContainsKey(slot.SkillId))
            {
                warnings.Add($"Skill bar slot {slot.SlotIndex} cleared (missing skill {slot.SkillId}).");
                continue;
            }
            restoredSkillBar.Add(slot);
        }

        var validPassives = new List<string>();
        foreach (var pid in model.PassiveNodeIds)
        {
            if (tree.Catalog.ContainsKey(pid)) validPassives.Add(pid);
            else warnings.Add($"Unknown passive node {pid} refunded on load.");
        }

        player.Name = model.CharacterName;
        player.Level = progression.Level;
        player.Attributes = new AttributeSet(progression.AllocatedStrength, progression.AllocatedDexterity, progression.AllocatedIntelligence);

        // Rebuild equipment from item content definitions (`13` §4.3)
        foreach (var kv in model.Equipment)
        {
            var inst = FromSavedItem(kv.Value, bases, affixes, uniques, warnings);
            if (inst != null) equipment.TryEquip(inst, player, explicitRingSlot: kv.Key);
        }

        foreach (var dto in model.Inventory)
        {
            var inst = FromSavedItem(dto, bases, affixes, uniques, warnings);
            if (inst != null) inventory.TryAddItem(inst);
        }

        tree.RestoreAllocated(validPassives, player);
        equipment.SyncModifiersToCharacter(player);
        player.RestoreFullResources();

        world.ClearedAreaIds.Clear();
        foreach (var a in model.ClearedAreaIds) world.ClearedAreaIds.Add(a);
        world.CompletedActIds.Clear();
        foreach (var a in model.CompletedActIds) world.CompletedActIds.Add(a);
        world.KilledBossIds.Clear();
        foreach (var b in model.KilledBossIds) world.KilledBossIds.Add(b);

        achievements.RestoreState(model.UnlockedAchievementIds, model.AchievementCounters);
        clock.Restore(model.GameClockSeconds, model.TickCount);
        restoredRng = new SeededRng(model.RngState.Seed, model.RngState.S0, model.RngState.S1, model.RngState.S2, model.RngState.S3);

        return warnings;
    }

    private static SavedItemDto ToSavedItem(ItemInstance item)
        => new()
        {
            BaseItemId = item.BaseItem.Id,
            Rarity = item.Rarity,
            ItemLevel = item.ItemLevel,
            DisplayName = item.DisplayName,
            UniqueId = item.UniqueId,
            Prefixes = item.Prefixes.Select(p => new SavedAffixDto(p.AffixId, p.TierNumber, p.Modifier.Value)).ToList(),
            Suffixes = item.Suffixes.Select(s => new SavedAffixDto(s.AffixId, s.TierNumber, s.Modifier.Value)).ToList()
        };

    private static ItemInstance? FromSavedItem(
        SavedItemDto dto,
        IReadOnlyDictionary<string, BaseItemData> bases,
        IReadOnlyDictionary<string, AffixData> affixes,
        IReadOnlyDictionary<string, UniqueItemData> uniques,
        List<string> warnings)
    {
        if (!bases.TryGetValue(dto.BaseItemId, out var baseItem))
        {
            warnings.Add($"Missing base item {dto.BaseItemId} removed on load.");
            return null;
        }

        var inst = new ItemInstance
        {
            BaseItem = baseItem,
            Rarity = dto.Rarity,
            ItemLevel = dto.ItemLevel,
            DisplayName = string.IsNullOrEmpty(dto.DisplayName) ? baseItem.Name : dto.DisplayName,
            UniqueId = dto.UniqueId
        };

        if (!string.IsNullOrEmpty(dto.UniqueId))
        {
            if (uniques.TryGetValue(dto.UniqueId, out var uni))
            {
                inst.UniqueModifiers.AddRange(uni.UniqueEffects);
            }
            else
            {
                warnings.Add($"Missing unique {dto.UniqueId} stripped.");
            }
            return inst;
        }

        foreach (var p in dto.Prefixes)
        {
            if (affixes.TryGetValue(p.AffixId, out var afx))
            {
                inst.Prefixes.Add(new RolledAffixInstance(afx.Id, afx.DisplayName, AffixSlotKind.Prefix, afx.Scope, p.TierNumber, afx.ModifierTemplate with { Value = p.Value }));
            }
            else warnings.Add($"Missing affix {p.AffixId} stripped.");
        }

        foreach (var s in dto.Suffixes)
        {
            if (affixes.TryGetValue(s.AffixId, out var afx))
            {
                inst.Suffixes.Add(new RolledAffixInstance(afx.Id, afx.DisplayName, AffixSlotKind.Suffix, afx.Scope, s.TierNumber, afx.ModifierTemplate with { Value = s.Value }));
            }
            else warnings.Add($"Missing affix {s.AffixId} stripped.");
        }

        return inst;
    }

    private static uint[] BuildCrc32Table()
    {
        const uint poly = 0xEDB88320u;
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? (poly ^ (c >> 1)) : (c >> 1);
            }
            table[i] = c;
        }
        return table;
    }

    public static uint ComputeCrc32(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFFu;
        foreach (byte b in data)
        {
            crc = Crc32Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }
        return crc ^ 0xFFFFFFFFu;
    }
}

using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Rpg.Core.AI;
using Rpg.Core.Items;
using Rpg.Core.Progression;
using Rpg.Core.Skills;
using Rpg.Core.Status;
using Rpg.Core.World;

namespace Rpg.Content;

public enum TriggerEventType
{
    OnHit,
    OnCritical,
    OnKill,
    OnDamageTaken,
    OnStart,
    OnEnd
}

public sealed record TriggerData
{
    public string Id { get; init; } = string.Empty;
    public TriggerEventType Event { get; init; } = TriggerEventType.OnHit;
    public float Chance { get; init; } = 1.0f;
    public int Priority { get; init; }
    public float MinIntervalSeconds { get; init; } = 0.1f;
    public IReadOnlyList<SkillEffectDef> Effects { get; init; } = [];
}

/// <summary>
/// Central content registry holding every authored game definition (`18` §2.2, `26` §19).
/// Call `Freeze()` after bootstrap validation before sharing across concurrent sessions.
/// </summary>
public sealed class ContentRegistry
{
    private ItemRulesPack _itemRules = ItemRulesCatalog.CreateDefault();
    private EconomyRulesPack _economyRules = EconomyRulesPack.CreateDefault();

    public string SchemaVersion { get; init; } = "1.0.0";
    public string ContentVersion { get; init; } = "1.11.0";
    public bool IsFrozen { get; private set; }

    public Dictionary<string, StatusEffectDefinition> StatusEffects { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, TriggerData> Triggers { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, SkillData> Skills { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, SupportData> Supports { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, PassiveNodeData> PassiveNodes { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, BaseItemData> BaseItems { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, AffixData> Affixes { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, UniqueItemData> UniqueItems { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, MonsterData> Monsters { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, MonsterModData> MonsterMods { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, LootTableData> LootTables { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, MapData> Maps { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, ActData> Acts { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, MapModifierData> MapModifiers { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, HazardData> Hazards { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, AchievementData> Achievements { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, LoreEntryData> LoreEntries { get; } = new(StringComparer.Ordinal);

    /// <summary>Socketable item components authored in the original catalog.</summary>
    public Dictionary<string, ItemComponentData> Components { get; } = new(StringComparer.Ordinal);

    /// <summary>Currency crafting orb metadata loaded from data/CraftingOrbs.</summary>
    public Dictionary<string, CurrencyOrbData> CraftingOrbs { get; } = new(StringComparer.Ordinal);

    /// <summary>Ashmarked Relics target-farmable from specific elites &amp; bosses.</summary>
    public Dictionary<string, MonsterInfrequentData> MonsterInfrequents { get; } = new(StringComparer.Ordinal);

    /// <summary>Deep Fishbone Skill Tree nodes for Core Class Skills (SKL001, SKL004, SKL006).</summary>
    public Dictionary<string, FishboneNodeData> FishboneNodes { get; } = new(StringComparer.Ordinal);

    /// <summary>Unified nested drop tables driving monster, elite, mini-boss, and boss rewards.</summary>
    public Dictionary<string, DropTableV2> DropTables { get; } = new(StringComparer.Ordinal);

    /// <summary>Canonical Flame Crystal economy currency definitions (CUR_*).</summary>
    public Dictionary<string, CanonicalCurrencyDef> Currencies { get; } = new(StringComparer.Ordinal);

    /// <summary>Data-driven rarity affix rules and currency crafting rules loaded from data/Rules/item_rules.json.</summary>
    public ItemRulesPack ItemRules
    {
        get => _itemRules;
        set
        {
            AssertNotFrozen();
            _itemRules = value;
        }
    }

    /// <summary>Data-driven Flame Crystal economy rules loaded from data/Rules/economy.json.</summary>
    public EconomyRulesPack EconomyRules
    {
        get => _economyRules;
        set
        {
            AssertNotFrozen();
            _economyRules = value;
        }
    }

    /// <summary>Boss encounter phase scripts and on-kill progression effects (ENC_*).</summary>
    public Dictionary<string, BossEncounterData> BossEncounters { get; } = new(StringComparer.Ordinal);

    /// <summary>Canonical data-driven quests (QST_*).</summary>
    public Dictionary<string, QuestDefinition> Quests { get; } = new(StringComparer.Ordinal);

    /// <summary>Canonical data-driven NPCs (NPC_*).</summary>
    public Dictionary<string, NpcDefinition> Npcs { get; } = new(StringComparer.Ordinal);

    /// <summary>Deterministic 16-hex content digest stamped by <see cref="Freeze"/>; empty until frozen.</summary>
    public string ContentHash { get; private set; } = string.Empty;

    /// <summary>Resolved data directory path, or "SliceCatalog" when the built-in slice factory was used.</summary>
    public string DataSource { get; set; } = "SliceCatalog";

    private FrozenDictionary<string, MonsterData>? _frozenMonsters;
    private FrozenDictionary<string, MonsterModData>? _frozenMonsterMods;
    // Hold the ImmutableArray snapshots pre-boxed so the IReadOnlyList getters never re-box per call.
    private IReadOnlyList<MonsterModData>? _monsterModPool;
    private IReadOnlyList<MapModifierData>? _mapModifierPool;
    private IReadOnlyList<HazardData>? _hazardPool;
    private IReadOnlyList<NpcDefinition>? _sortedNpcs;
    private IReadOnlyList<AffixData>? _affixPool;
    private IReadOnlyList<BaseItemData>? _baseItemPool;
    private IReadOnlyList<UniqueItemData>? _uniqueItemPool;
    private IReadOnlyList<string>? _skillAndSupportIdPool;
    private static readonly byte[] UnitSeparator = [0x1F];
    private static readonly byte[] RecordSeparator = [0x1E];

    /// <summary>Cached immutable monster snapshot after <see cref="Freeze"/>; on-demand snapshot of <see cref="Monsters"/> before.</summary>
    public FrozenDictionary<string, MonsterData> FrozenMonsters
        => _frozenMonsters ?? Monsters.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Cached immutable monster-mod snapshot after <see cref="Freeze"/>; on-demand snapshot of <see cref="MonsterMods"/> before.</summary>
    public FrozenDictionary<string, MonsterModData> FrozenMonsterMods
        => _frozenMonsterMods ?? MonsterMods.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Monster mods sorted by Id (Ordinal); cached once frozen.</summary>
    public IReadOnlyList<MonsterModData> MonsterModPool => _monsterModPool ?? SortById(MonsterMods.Values, m => m.Id);

    /// <summary>Map modifiers sorted by Id (Ordinal); cached once frozen.</summary>
    public IReadOnlyList<MapModifierData> MapModifierPool => _mapModifierPool ?? SortById(MapModifiers.Values, m => m.Id);

    /// <summary>Hazards sorted by Id (Ordinal); cached once frozen.</summary>
    public IReadOnlyList<HazardData> HazardPool => _hazardPool ?? SortById(Hazards.Values, h => h.Id);

    /// <summary>NPCs sorted by Id (Ordinal); cached once frozen.</summary>
    public IReadOnlyList<NpcDefinition> SortedNpcs => _sortedNpcs ?? SortById(Npcs.Values, n => n.Id);

    /// <summary>Affixes sorted by Id (Ordinal); cached once frozen.</summary>
    public IReadOnlyList<AffixData> AffixPool => _affixPool ?? SortById(Affixes.Values, a => a.Id);

    /// <summary>Base items sorted by Id (Ordinal); cached once frozen.</summary>
    public IReadOnlyList<BaseItemData> BaseItemPool => _baseItemPool ?? SortById(BaseItems.Values, b => b.Id);

    /// <summary>Unique items sorted by Id (Ordinal); cached once frozen.</summary>
    public IReadOnlyList<UniqueItemData> UniqueItemPool => _uniqueItemPool ?? SortById(UniqueItems.Values, u => u.Id);

    /// <summary>Ordinal-sorted skill ids followed by Ordinal-sorted support ids; cached once frozen.</summary>
    public IReadOnlyList<string> SkillAndSupportIdPool => _skillAndSupportIdPool ?? BuildSkillAndSupportIds();

    private string[] BuildSkillAndSupportIds()
        => Skills.Keys.OrderBy(k => k, StringComparer.Ordinal)
            .Concat(Supports.Keys.OrderBy(k => k, StringComparer.Ordinal))
            .ToArray();

    public void Freeze()
    {
        _affixPool = SortById(Affixes.Values, a => a.Id).ToImmutableArray();
        _baseItemPool = SortById(BaseItems.Values, b => b.Id).ToImmutableArray();
        _uniqueItemPool = SortById(UniqueItems.Values, u => u.Id).ToImmutableArray();
        _skillAndSupportIdPool = BuildSkillAndSupportIds().ToImmutableArray();
        _frozenMonsters = Monsters.ToFrozenDictionary(StringComparer.Ordinal);
        _frozenMonsterMods = MonsterMods.ToFrozenDictionary(StringComparer.Ordinal);
        _monsterModPool = SortById(MonsterMods.Values, m => m.Id).ToImmutableArray();
        _mapModifierPool = SortById(MapModifiers.Values, m => m.Id).ToImmutableArray();
        _hazardPool = SortById(Hazards.Values, h => h.Id).ToImmutableArray();
        _sortedNpcs = SortById(Npcs.Values, n => n.Id).ToImmutableArray();
        ContentHash = ComputeContentHash();
        IsFrozen = true;
    }

    /// <summary>
    /// Computes a deterministic lowercase 16-hex SHA-256 digest over versions and canonical, Id-sorted
    /// JSON of the gameplay-relevant collections. Safe to call before or after <see cref="Freeze"/>.
    /// </summary>
    public string ComputeContentHash()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendText(hash, "schema", SchemaVersion);
        AppendText(hash, "content", ContentVersion);
        AppendCollection(hash, nameof(Monsters), Monsters);
        AppendCollection(hash, nameof(MonsterMods), MonsterMods);
        AppendCollection(hash, nameof(Affixes), Affixes);
        AppendCollection(hash, nameof(MapModifiers), MapModifiers);
        AppendCollection(hash, nameof(Skills), Skills);
        AppendCollection(hash, nameof(Supports), Supports);
        AppendCollection(hash, nameof(BaseItems), BaseItems);
        AppendCollection(hash, nameof(UniqueItems), UniqueItems);
        AppendCollection(hash, nameof(Maps), Maps);
        AppendCollection(hash, nameof(Hazards), Hazards);
        AppendCollection(hash, nameof(Quests), Quests);
        AppendCollection(hash, nameof(Npcs), Npcs);
        return Convert.ToHexString(hash.GetHashAndReset(), 0, 8).ToLowerInvariant();
    }

    private static readonly JsonSerializerOptions HashJsonOptions = CreateHashJsonOptions();

    private static JsonSerializerOptions CreateHashJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = false,
            ReferenceHandler = ReferenceHandler.IgnoreCycles,
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    private static T[] SortById<T>(IEnumerable<T> source, Func<T, string> idSelector)
        => source.OrderBy(idSelector, StringComparer.Ordinal).ToArray();

    private static void AppendText(IncrementalHash hash, string label, string value)
    {
        hash.AppendData(Encoding.UTF8.GetBytes(label));
        hash.AppendData(UnitSeparator);
        hash.AppendData(Encoding.UTF8.GetBytes(value ?? string.Empty));
        hash.AppendData(RecordSeparator);
    }

    private static void AppendCollection<T>(IncrementalHash hash, string label, Dictionary<string, T> source)
    {
        AppendText(hash, label, source.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        foreach (var key in source.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            AppendText(hash, key, SerializeForHash(source[key]));
        }
    }

    private static string SerializeForHash<T>(T value)
    {
        try
        {
            return JsonSerializer.Serialize(value, HashJsonOptions);
        }
        catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException or JsonException)
        {
            // Non-serializable members degrade to the record's textual form; Id ordering keeps it deterministic.
            return value?.ToString() ?? string.Empty;
        }
    }

    private void AssertNotFrozen()
    {
        if (IsFrozen) throw new InvalidOperationException("ContentRegistry is frozen and cannot be mutated at runtime.");
    }

    public Dictionary<string, MonsterData> GetCombinedMonsters()
        => new(Monsters, StringComparer.Ordinal);

    public IEnumerable<string> EnumerateAllIds()
    {
        foreach (var id in StatusEffects.Keys) yield return id;
        foreach (var id in Triggers.Keys) yield return id;
        foreach (var id in Skills.Keys) yield return id;
        foreach (var id in Supports.Keys) yield return id;
        foreach (var id in PassiveNodes.Keys) yield return id;
        foreach (var id in BaseItems.Keys) yield return id;
        foreach (var id in Affixes.Keys) yield return id;
        foreach (var id in UniqueItems.Keys) yield return id;
        foreach (var id in Monsters.Keys) yield return id;
        foreach (var id in MonsterMods.Keys) yield return id;
        foreach (var id in LootTables.Keys) yield return id;
        foreach (var id in Maps.Keys) yield return id;
        foreach (var id in Acts.Keys) yield return id;
        foreach (var id in MapModifiers.Keys) yield return id;
        foreach (var id in Hazards.Keys) yield return id;
        foreach (var id in Achievements.Keys) yield return id;
        foreach (var id in LoreEntries.Keys) yield return id;
        foreach (var id in Components.Keys) yield return id;
        foreach (var id in CraftingOrbs.Keys) yield return id;
        foreach (var id in MonsterInfrequents.Keys) yield return id;
        foreach (var id in FishboneNodes.Keys) yield return id;
        foreach (var id in DropTables.Keys) yield return id;
        foreach (var id in Currencies.Keys) yield return id;
        foreach (var id in BossEncounters.Keys) yield return id;
        foreach (var id in Quests.Keys) yield return id;
        foreach (var id in Npcs.Keys) yield return id;
    }
}

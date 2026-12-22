using Rpg.Core.AI;
using Rpg.Core.Items;
using Rpg.Core.Progression;
using Rpg.Core.World;

namespace Rpg.Application.Session;

/// <summary>
/// Wave 2 LiveOps modifiers and G1-G5 gameplay system wiring kept decoupled from core determinism.
/// When no server LiveEvent provider is attached, all multipliers resolve to 1.0f.
/// </summary>
public sealed partial class GameSessionController
{
    public Func<float>? XpEventMultiplierResolver { get; set; }
    public Func<float>? ComponentDropMultiplierResolver { get; set; }

    public BestiaryMasteryTracker BestiaryMastery { get; } = new();
    public MaterialMasteryTracker MaterialMastery { get; } = new();
    public HashSet<string> UnlockedCraftingBlueprints { get; } = new(StringComparer.Ordinal);
    public EndlessSpireRunState SpireRun { get; } = new();
    public BossEncounterChoreographer? ActiveBossChoreographer { get; private set; }
    public Dictionary<Guid, RareAffixRollResult> ActiveRarePacks { get; } = [];

    private IDisposable? _bestiarySubscription;

    private void AttachWave2Systems()
    {
        _bestiarySubscription?.Dispose();
        _bestiarySubscription = BestiaryMastery.AttachToEventBus(Events);
    }

    public float GetEffectiveXpMultiplier()
    {
        float raw = XpEventMultiplierResolver?.Invoke() ?? 1f;
        return float.IsFinite(raw) ? Math.Clamp(raw, 1f, 5f) : 1f;
    }

    public float GetEffectiveComponentDropMultiplier()
    {
        float raw = ComponentDropMultiplierResolver?.Invoke() ?? 1f;
        return float.IsFinite(raw) ? Math.Clamp(raw, 1f, 5f) : 1f;
    }

    public long GrantXpWithEventBonus(long baseXp)
    {
        if (baseXp <= 0) return 0;
        long scaled = Math.Max(1L, (long)Math.Round(baseXp * GetEffectiveXpMultiplier(), MidpointRounding.AwayFromZero));
        Progression.GrantExperience(scaled, Player, Events);
        return scaled;
    }

    public int ScaleComponentDropCount(int baseCount)
    {
        if (baseCount <= 0) return 0;
        float mult = GetEffectiveComponentDropMultiplier();
        int guaranteed = (int)MathF.Floor(baseCount * mult);
        float remainder = (baseCount * mult) - guaranteed;
        if (remainder > 0.001f && Rng.NextFloat() < remainder)
        {
            guaranteed++;
        }
        return Math.Max(baseCount, guaranteed);
    }

    /// <summary>G1: Rolls and attaches a telegraphed rare affix pack aura onto an elite/rare monster.</summary>
    public RareAffixRollResult? RollRareAffixPack(MonsterEntity monster, int maxMods = 2)
    {
        if (monster.Template.Kind is not (Rpg.Core.Stats.CombatantKind.EliteMonster or Rpg.Core.Stats.CombatantKind.Boss))
            return null;

        var result = RareAffixPackRoller.RollPack(Catalog.MonsterMods.Values.ToList(), Rng, maxMods);
        ActiveRarePacks[monster.Combatant.Id] = result;

        foreach (var aura in result.Pack.PackAuraModifiers)
        {
            monster.Combatant.AddTemporaryModifier(aura);
        }
        foreach (var mod in result.SelectedMods)
        {
            foreach (var m in mod.Modifiers)
            {
                monster.Combatant.AddTemporaryModifier(m);
            }
        }
        monster.Combatant.RecomputeStats(preserveRatios: true);
        LastStatusToast = $"Rare Pack: {result.Pack.NameKey}";
        return result;
    }

    /// <summary>G2: Lazily initializes and advances the deterministic boss encounter choreographer using catalog data.</summary>
    public IReadOnlyList<BossTransitionAction> TickBossChoreography(MonsterEntity boss, float dt, int aliveTransitionAdds)
    {
        if (ActiveBossChoreographer == null)
        {
            var enc = Catalog.BossEncounters.Values.FirstOrDefault(e =>
                e.BossMonsterId.Equals(boss.Template.Id, StringComparison.OrdinalIgnoreCase));
            ActiveBossChoreographer = enc != null
                ? new BossEncounterChoreographer(enc.PhaseScripts, enc.EnrageSeconds)
                : new BossEncounterChoreographer();
        }
        float ratio = boss.Combatant.MaxHealth <= 0f ? 0f : boss.Combatant.Health / boss.Combatant.MaxHealth;
        var actions = ActiveBossChoreographer.Tick(ratio, dt, aliveTransitionAdds);
        foreach (var action in actions)
        {
            if (action.Kind == BossTransitionActionKind.EmitTelegraph)
            {
                LastStatusToast = $"Boss Phase {action.Phase} telegraph: {action.RefId}";
            }
            else if (action.Kind == BossTransitionActionKind.OpenVulnerableWindow)
            {
                LastStatusToast = $"Boss vulnerable ({action.DurationSeconds:F0}s)";
            }
            else if (action.Kind == BossTransitionActionKind.TriggerEnrage)
            {
                LastStatusToast = "Boss enraged!";
            }
        }
        return actions;
    }

    /// <summary>G4: Salvages an inventory item into crafting materials and advances Material Mastery.</summary>
    public SalvageResult? SalvageInventoryItem(Guid itemInstanceId)
    {
        var item = Inventory.Items.FirstOrDefault(p => p.Item.InstanceId == itemInstanceId)?.Item
            ?? Inventory.OverflowItems.FirstOrDefault(o => o.InstanceId == itemInstanceId);
        if (item == null)
        {
            LastStatusToast = "Item not found in satchel.";
            return null;
        }

        Inventory.RemoveItem(itemInstanceId);
        var result = ComponentCraftingWorkbench.SalvageItem(item, MaterialMastery, Rng);
        foreach (var (materialId, qty) in result.YieldedMaterials)
        {
            ComponentStash[materialId] = ComponentStash.GetValueOrDefault(materialId, 0) + qty;
        }
        BumpBuildVersion();
        RecordAudioVfx("SFX_EQUIP");
        LastStatusToast = result.Summary;
        return result;
    }

    /// <summary>G4: Experiments with stashed materials in the crafting crucible.</summary>
    public CrucibleResult ExperimentInCrucible(IReadOnlyList<string> inputMaterials, IReadOnlyList<CraftingRecipeDef> recipes)
    {
        var requiredCounts = inputMaterials
            .GroupBy(m => m, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

        foreach (var (matId, needed) in requiredCounts)
        {
            if (ComponentStash.GetValueOrDefault(matId, 0) < needed)
            {
                LastStatusToast = $"Insufficient material: {matId}";
                return new CrucibleResult(CrucibleOutcomeKind.ByproductSalvaged, null, null, 0, LastStatusToast);
            }
        }

        foreach (var (matId, needed) in requiredCounts)
        {
            ComponentStash[matId] = Math.Max(0, ComponentStash.GetValueOrDefault(matId, 0) - needed);
        }

        var result = ComponentCraftingWorkbench.ExperimentInCrucible(inputMaterials, recipes, UnlockedCraftingBlueprints, Rng);
        if (!string.IsNullOrEmpty(result.ProducedMaterialOrComponentId) && result.Outcome != CrucibleOutcomeKind.BlueprintDiscovered)
        {
            ComponentStash[result.ProducedMaterialOrComponentId] = ComponentStash.GetValueOrDefault(result.ProducedMaterialOrComponentId, 0) + 1;
        }
        BumpBuildVersion();
        LastStatusToast = result.Hint;
        return result;
    }

    /// <summary>G5: Starts or advances the Endless Spire run deterministically using the run seed.</summary>
    public SpireFloorConfig StartOrAdvanceSpireFloor(ulong? runSeed = null)
    {
        if (!SpireRun.IsActive)
        {
            SpireRun.StartRun(runSeed ?? (Rng.NextUInt64() ^ 0x517CC1B727220A95UL), startFloor: 1);
        }
        var floor = EndlessSpireEngine.GenerateFloor(SpireRun.RunSeed, SpireRun.CurrentFloor);
        LastStatusToast = floor.IsBossMilestone
            ? $"Spire Floor {floor.FloorNumber} — Milestone Boss {floor.MilestoneBossId}"
            : $"Spire Floor {floor.FloorNumber} (Lv.{floor.EffectiveMonsterLevel})";
        return floor;
    }

    public int CompleteCurrentSpireFloor()
    {
        if (!SpireRun.IsActive) return SpireRun.HighestFloorCleared;
        int cleared = SpireRun.CurrentFloor;
        SpireRun.CompleteCurrentFloor();
        LastStatusToast = $"Cleared Spire Floor {cleared} (Best: {SpireRun.HighestFloorCleared})";
        return SpireRun.HighestFloorCleared;
    }

    public void AbandonSpireRun()
    {
        SpireRun.AbandonRun();
        LastStatusToast = $"Exited Endless Spire (Best: {SpireRun.HighestFloorCleared})";
    }
}

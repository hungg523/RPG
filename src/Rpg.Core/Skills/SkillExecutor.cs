using System.Numerics;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Items;
using Rpg.Core.Status;

namespace Rpg.Core.Skills;

/// <summary>
/// Synchronous skill execution engine (`07` §6, `11` §4.5, `24` N-2 / K-8).
/// </summary>
public sealed class SkillExecutor
{
    private readonly Dictionary<(Guid CasterId, string SkillId), double> _cooldownReadyAt = new();
    private readonly Dictionary<Guid, CastState> _activeCasts = new();

    public bool IsOnCooldown(Guid casterId, string skillId, double nowSeconds)
        => _cooldownReadyAt.TryGetValue((casterId, skillId), out double readyAt) && nowSeconds < readyAt;

    public float GetCooldownRemaining(Guid casterId, string skillId, double nowSeconds)
        => _cooldownReadyAt.TryGetValue((casterId, skillId), out double readyAt) ? MathF.Max(0f, (float)(readyAt - nowSeconds)) : 0f;

    public CastState? GetActiveCast(Guid casterId)
        => _activeCasts.TryGetValue(casterId, out var c) ? c : null;

    /// <summary>
    /// Interrupts any active windup cast on Stun/Freeze (`11` §4.5): zero Mana spent and zero full cooldown triggered.
    /// </summary>
    public bool TryInterruptCast(Combatant caster, double nowSeconds)
    {
        if (!_activeCasts.Remove(caster.Id)) return false;
        caster.CastLockoutUntil = nowSeconds + RuntimeConfig.CastInterruptRecoverySeconds;
        return true;
    }

    public bool BeginCast(
        Combatant caster,
        SkillData skill,
        IReadOnlyList<SupportData> supports,
        Vector2 targetPosition,
        GameClock clock,
        out string failureReason,
        FishboneSkillTree? fishboneTree = null,
        IReadOnlyList<ItemComponentData>? socketedGems = null)
    {
        failureReason = string.Empty;
        if (!caster.IsAlive || caster.IsStunned || caster.IsFrozen)
        {
            failureReason = "Cannot cast while dead or crowd-controlled.";
            return false;
        }

        if (clock.ElapsedSeconds < caster.CastLockoutUntil)
        {
            failureReason = "In interrupt recovery lockout.";
            return false;
        }

        if (_activeCasts.ContainsKey(caster.Id))
        {
            failureReason = "Already casting a skill.";
            return false;
        }

        if (caster.Level < skill.RequiredLevel ||
            caster.Derived.Strength < skill.RequiredStrength ||
            caster.Derived.Dexterity < skill.RequiredDexterity ||
            caster.Derived.Intelligence < skill.RequiredIntelligence)
        {
            failureReason = "Attribute or level requirements not met.";
            return false;
        }

        var composed = SkillComposer.Compose(skill, supports, caster, 0f, fishboneTree, socketedGems);
        if (IsOnCooldown(caster.Id, skill.Id, clock.ElapsedSeconds))
        {
            failureReason = $"Skill {skill.Id} is on cooldown ({GetCooldownRemaining(caster.Id, skill.Id, clock.ElapsedSeconds):F2}s).";
            return false;
        }

        if (!HasEnoughResource(caster, skill.ResourceType, composed.EffectiveResourceCost))
        {
            failureReason = $"Insufficient {skill.ResourceType} (need {composed.EffectiveResourceCost:F1}).";
            return false;
        }

        if (composed.EffectiveCastTime <= 0f)
        {
            return true; // instant skill should execute directly via Execute()
        }

        _activeCasts[caster.Id] = new CastState
        {
            Skill = skill,
            Supports = supports,
            FishboneTree = fishboneTree,
            SocketedGems = socketedGems,
            StartedAt = clock.ElapsedSeconds,
            CompletesAt = clock.ElapsedSeconds + composed.EffectiveCastTime,
            TargetPosition = targetPosition
        };
        return true;
    }

    public SkillExecutionResult TickCastAndExecuteIfReady(
        Combatant caster,
        IReadOnlyList<Combatant> targets,
        GameClock clock,
        SeededRng rng,
        DoTManager dotManager,
        EventBus events,
        IReadOnlyDictionary<string, StatusEffectDefinition> statusCatalog,
        float weaponAverageDamage = 0f)
    {
        if (!_activeCasts.TryGetValue(caster.Id, out var cast))
        {
            return new SkillExecutionResult { Success = false, FailureReason = "No active cast." };
        }

        if (caster.IsStunned || caster.IsFrozen || !caster.IsAlive)
        {
            TryInterruptCast(caster, clock.ElapsedSeconds);
            return new SkillExecutionResult
            {
                Success = false,
                Interrupted = true,
                FailureReason = "Cast interrupted by CC; 0 Mana spent and 0 Cooldown triggered."
            };
        }

        if (clock.ElapsedSeconds < cast.CompletesAt)
        {
            return new SkillExecutionResult { Success = false, FailureReason = "Cast still charging." };
        }

        _activeCasts.Remove(caster.Id);
        return Execute(caster, cast.Skill, cast.Supports, targets, cast.TargetPosition, clock, rng, dotManager, events, statusCatalog, weaponAverageDamage, skipCastWindup: true, cast.FishboneTree, cast.SocketedGems);
    }

    public SkillExecutionResult Execute(
        Combatant caster,
        SkillData skill,
        IReadOnlyList<SupportData> supports,
        IReadOnlyList<Combatant> candidateTargets,
        Vector2 targetPosition,
        GameClock clock,
        SeededRng rng,
        DoTManager dotManager,
        EventBus events,
        IReadOnlyDictionary<string, StatusEffectDefinition> statusCatalog,
        float weaponAverageDamage = 0f,
        bool skipCastWindup = false,
        FishboneSkillTree? fishboneTree = null,
        IReadOnlyList<ItemComponentData>? socketedGems = null)
    {
        if (!caster.IsAlive || caster.IsStunned || caster.IsFrozen)
        {
            return new SkillExecutionResult { Success = false, FailureReason = "Caster cannot act." };
        }

        var composed = SkillComposer.Compose(skill, supports, caster, weaponAverageDamage, fishboneTree, socketedGems);
        if (IsOnCooldown(caster.Id, skill.Id, clock.ElapsedSeconds))
        {
            return new SkillExecutionResult { Success = false, FailureReason = "OnCooldown" };
        }

        if (!HasEnoughResource(caster, skill.ResourceType, composed.EffectiveResourceCost))
        {
            return new SkillExecutionResult { Success = false, FailureReason = $"Insufficient{skill.ResourceType}" };
        }

        // Commit resource & cooldown now that cast point succeeded (`11` §4.5)
        SpendResource(caster, skill.ResourceType, composed.EffectiveResourceCost);
        if (composed.EffectiveCooldown > 0f)
        {
            _cooldownReadyAt[(caster.Id, skill.Id)] = clock.ElapsedSeconds + composed.EffectiveCooldown;
        }
        caster.MarkCombatAction(clock.ElapsedSeconds);

        events.Publish(new CombatEvent(CombatEventKind.OnStart, caster.Id, caster.Id, RefId: skill.Id), caster, caster);

        bool isAttack = skill.Tags.Contains("Attack", StringComparer.OrdinalIgnoreCase);
        bool isSpell = skill.Tags.Contains("Spell", StringComparer.OrdinalIgnoreCase);
        bool isArea = skill.Tags.Contains("Area", StringComparer.OrdinalIgnoreCase);
        float baseHit = skill.BaseDamage + (isAttack ? weaponAverageDamage * skill.WeaponDamageMultiplier : 0f);

        var selectedTargets = SelectTargets(caster, skill, composed.EffectiveAreaOfEffect, composed.EffectiveProjectileCount, composed.EffectivePierceCount, targetPosition, candidateTargets);
        var result = new SkillExecutionResult
        {
            Success = true,
            ResourceSpent = composed.EffectiveResourceCost,
            CooldownApplied = composed.EffectiveCooldown
        };

        if (!string.IsNullOrEmpty(skill.SummonId))
        {
            result.SpawnedSummonIds.Add(skill.SummonId);
        }

        int hitLoops = Math.Max(1, skill.MultihitCount);
        foreach (var target in selectedTargets)
        {
            result.AffectedTargetIds.Add(target.Id);
            if (!target.IsAlive) continue;

            float preModBaseForEffects = baseHit;
            for (int hitIdx = 0; hitIdx < hitLoops; hitIdx++)
            {
                if (!target.IsAlive) break;

                if (baseHit > 0f)
                {
                    var hitReq = new HitRequest
                    {
                        BaseDamage = baseHit,
                        DamageType = composed.EffectiveDamageType,
                        IsAttack = isAttack,
                        IsSpell = isSpell,
                        IsArea = isArea,
                        Tags = skill.Tags,
                        ExtraModifiers = composed.CombinedModifiers
                    };

                    var hit = DamagePipeline.CalculateHit(caster, target, hitReq, rng);
                    preModBaseForEffects = hit.BaseDamage;
                    result.Hits.Add(hit);

                    if (hit.HitConfirmed)
                    {
                        target.MarkDamageTaken(clock.ElapsedSeconds);
                        if (!hit.Immune && hit.FinalDamage > 0f)
                        {
                            bool wasAlive = target.IsAlive;
                            target.ApplyDamage(hit.FinalDamage);

                            events.Publish(new CombatEvent(CombatEventKind.OnHit, caster.Id, target.Id, hit.FinalDamage, hit.Type, hit.IsCritical, RefId: skill.Id), caster, target);
                            if (hit.IsCritical)
                            {
                                events.Publish(new CombatEvent(CombatEventKind.OnCritical, caster.Id, target.Id, hit.FinalDamage, hit.Type, true, RefId: skill.Id), caster, target);
                            }
                            events.Publish(new CombatEvent(CombatEventKind.OnDamageTaken, target.Id, caster.Id, hit.FinalDamage, hit.Type), target, caster);

                            if (wasAlive && !target.IsAlive)
                            {
                                events.Publish(new CombatEvent(CombatEventKind.OnKill, caster.Id, target.Id, hit.FinalDamage, hit.Type, RefId: skill.Id), caster, target);
                            }
                        }
                    }
                }
            }

            // Apply authored skill effects (`ApplyStatus`, `Damage`, `Summon`) on live targets
            if (target.IsAlive)
            {
                ApplySkillEffects(caster, target, skill, composed, preModBaseForEffects, clock, dotManager, statusCatalog, result);
            }
        }

        events.Publish(new CombatEvent(CombatEventKind.OnEnd, caster.Id, caster.Id, RefId: skill.Id), caster, caster);
        return result;
    }

    private static void ApplySkillEffects(
        Combatant caster,
        Combatant target,
        SkillData skill,
        ComposedSkill composed,
        float hitBaseDamage,
        GameClock clock,
        DoTManager dotManager,
        IReadOnlyDictionary<string, StatusEffectDefinition> statusCatalog,
        SkillExecutionResult result)
    {
        foreach (var eff in skill.Effects)
        {
            if (eff.Kind == EffectKind.Summon && !string.IsNullOrEmpty(eff.MonsterId))
            {
                result.SpawnedSummonIds.Add(eff.MonsterId);
                continue;
            }

            if (eff.Kind != EffectKind.ApplyStatus || string.IsNullOrEmpty(eff.StatusId)) continue;
            if (!statusCatalog.TryGetValue(eff.StatusId, out var statusDef)) continue;

            Combatant statusTarget = eff.Target == EffectTarget.Self ? caster : target;
            float dps = 0f;
            if (statusDef.Category == StatusCategory.DamageOverTime)
            {
                bool useHitAilment = statusDef.AilmentShare > 0f && statusDef.BaseDps <= 0f;
                float sourceBase = useHitAilment ? hitBaseDamage : statusDef.BaseDps;
                dps = DamagePipeline.CalculateDoTDps(
                    sourceBase,
                    statusDef.AilmentShare,
                    useHitAilment,
                    statusDef.DamageType,
                    caster,
                    statusTarget,
                    composed.CombinedModifiers);
            }

            dotManager.ApplyStatus(
                statusDef,
                caster,
                statusTarget,
                dps,
                clock.ElapsedSeconds,
                eff.DurationSeconds > 0f ? eff.DurationSeconds : null);
        }
    }

    private static List<Combatant> SelectTargets(
        Combatant caster,
        SkillData skill,
        float effectiveAoe,
        int projectileCount,
        int pierceCount,
        Vector2 targetPos,
        IReadOnlyList<Combatant> candidates)
    {
        var alive = candidates.Where(c => c.Id != caster.Id && c.IsAlive).ToList();
        if (alive.Count == 0) return alive;

        int maxProjTargets = Math.Max(1, projectileCount + pierceCount);
        return skill.Targeting switch
        {
            SkillTargeting.SingleTarget or SkillTargeting.Projectile =>
                alive.OrderBy(c => Vector2.DistanceSquared(c.Position, targetPos)).Take(maxProjTargets).ToList(),
            SkillTargeting.Area or SkillTargeting.AoECircle =>
                alive.Where(c => Vector2.Distance(c.Position, targetPos) <= effectiveAoe).DefaultIfEmpty(alive[0]).ToList(),
            SkillTargeting.Cone or SkillTargeting.Line =>
                alive.Where(c => Vector2.Distance(c.Position, caster.Position) <= MathF.Max(effectiveAoe, 6f)).DefaultIfEmpty(alive[0]).ToList(),
            _ => alive
        };
    }

    private static bool HasEnoughResource(Combatant caster, Stats.ResourceType type, float cost) => type switch
    {
        Stats.ResourceType.Mana => caster.Mana >= cost,
        Stats.ResourceType.Energy => caster.Energy >= cost,
        Stats.ResourceType.Life => caster.Health > cost,
        _ => true
    };

    private static void SpendResource(Combatant caster, Stats.ResourceType type, float cost)
    {
        switch (type)
        {
            case Stats.ResourceType.Mana:
                caster.Mana = MathF.Max(0f, caster.Mana - cost);
                break;
            case Stats.ResourceType.Energy:
                caster.Energy = MathF.Max(0f, caster.Energy - cost);
                break;
            case Stats.ResourceType.Life:
                caster.Health = MathF.Max(1f, caster.Health - cost);
                break;
        }
    }
}

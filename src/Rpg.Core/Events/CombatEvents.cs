using Rpg.Core.Stats;

namespace Rpg.Core.Events;

public enum CombatEventKind
{
    OnHit,
    OnCritical,
    OnKill,
    OnDamageTaken,
    OnStart,
    OnEnd,
    BossPhaseChanged,
    BossAggro,
    AreaEntered,
    ItemEquipped,
    LevelUp,
    AchievementUnlocked,
    NpcTalked,
    PropInteracted,
    ItemCrafted,
    QuestCompleted
}

public sealed record CombatEvent(
    CombatEventKind Kind,
    Guid SourceId,
    Guid TargetId,
    float Value = 0f,
    DamageType DamageType = DamageType.Physical,
    bool IsCritical = false,
    bool IsDotKill = false,
    string StatusId = "",
    string RefId = "",
    int Phase = 0,
    string MonsterId = "");

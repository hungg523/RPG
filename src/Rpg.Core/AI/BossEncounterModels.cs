namespace Rpg.Core.AI;

public enum BossOnKillEffectKind
{
    CompleteAct,
    UnlockEndgameTiers,
    UnlockWaypoints,
    SetStoryFlag,
    GrantDropTable
}

public sealed record BossOnKillEffectDef(
    BossOnKillEffectKind Kind,
    string RefId = "",
    int Value = 0,
    IReadOnlyList<string>? RefIds = null);

public sealed record BossEncounterData(
    string Id,
    string BossMonsterId,
    string AreaId,
    float EnrageSeconds,
    IReadOnlyList<BossPhaseScript> PhaseScripts,
    IReadOnlyList<BossOnKillEffectDef> OnKillEffects,
    string? BonusDropTableId = null);

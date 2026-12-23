using Rpg.Core.Skills;

namespace Rpg.Application.Session;

/// <summary>
/// Seconds between a cast and the moment its effect visibly lands. Presentation only: hits are already resolved,
/// this just holds back damage numbers so they appear on contact. Must stay in sync with `web-client/src/game/skillVfx.ts`.
/// </summary>
public static class SkillPresentationTiming
{
    public static float ImpactDelaySeconds(SkillData skill, float distanceMeters) => skill.Id switch
    {
        "SKL003" => 0.05f,
        "SKL005" => 0.35f,
        _ => skill.Targeting switch
        {
            SkillTargeting.Projectile => Math.Clamp(distanceMeters / MathF.Max(1f, skill.ProjectileSpeed), 0.08f, 0.9f),
            SkillTargeting.Cone => 0.12f,
            SkillTargeting.Line => 0.15f,
            _ => 0f
        }
    };
}

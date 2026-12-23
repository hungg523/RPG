import type { MonsterTickDto, Vec2Dto } from "../api/types";

export const BOSS_NEAR_RADIUS_METERS = 18;
export const BOSS_DISENGAGE_RADIUS_METERS = 26;

export function selectVisibleBoss(
  monsters: MonsterTickDto[],
  playerPosition: Vec2Dto | null | undefined,
  previouslyVisibleBossId?: string | null,
  focusedMonsterId?: string | null
): MonsterTickDto | null {
  let best: MonsterTickDto | null = null;
  let bestDist = Infinity;

  for (const m of monsters) {
    if (m.kind !== "Boss" || m.health <= 0) continue;
    const dist = playerPosition
      ? Math.hypot(m.position.x - playerPosition.x, m.position.y - playerPosition.y)
      : 0;
    const engaged =
      (m.aiState ?? "Idle") !== "Idle" ||
      m.health < m.maxHealth ||
      Boolean(m.telegraphSkillName);
    const isNear = dist <= BOSS_NEAR_RADIUS_METERS;
    const isEngagedInRange = engaged && dist <= BOSS_DISENGAGE_RADIUS_METERS;
    const isSticky = previouslyVisibleBossId === m.id && dist <= BOSS_DISENGAGE_RADIUS_METERS;
    const isFocused = focusedMonsterId === m.id;

    if ((isNear || isEngagedInRange || isSticky || isFocused) && dist < bestDist) {
      best = m;
      bestDist = dist;
    }
  }

  return best;
}

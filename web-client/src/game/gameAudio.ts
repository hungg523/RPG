import type { MapTerrainSnapshot, WorldTickSnapshot } from "../api/types";
import { selectVisibleBoss } from "./bossProximity";
import { playAmbience, playMusic, playSfx, type AmbienceId, type MusicId } from "./soundEngine";

const STEP_BY_TILESET: Record<string, string> = {
  fields: "STEP_GRASS",
  crypt: "STEP_STONE",
  keep: "STEP_STONE",
  caldera: "STEP_STONE",
  hub: "STEP_WOOD",
};

const AMBIENCE_BY_TILESET: Record<string, AmbienceId | null> = {
  fields: null,
  crypt: "dungeon",
  keep: "dungeon",
  caldera: "dungeon",
  hub: "vault",
};

/** Seconds the boss-intro sting plays before the looping fight track takes over. */
const BOSS_INTRO_SECONDS = 7;

interface DirectorState {
  areaSeed: number | null;
  tileset: string;
  alive: boolean;
  health: number;
  goldCount: number;
  bossId: string | null;
  bossEngagedFor: number;
  inWorldSeconds: number;
}

const state: DirectorState = {
  areaSeed: null,
  tileset: "fields",
  alive: true,
  health: 0,
  goldCount: 0,
  bossId: null,
  bossEngagedFor: 0,
  inWorldSeconds: 0,
};

function isGold(category: string | undefined, baseItemId: string): boolean {
  return category === "Currency" || /gold|coin/i.test(baseItemId);
}

let musicOverride: MusicId | null = null;

/** Cutscenes pin a track; `null` hands control back to the area/boss logic. */
export function setMusicOverride(id: MusicId | null): void {
  musicOverride = id;
  if (id) playMusic(id);
}

/** Per-frame audio director: picks music/ambience and fires state-change cues (portal, death, respawn, hurt). */
export function updateGameAudio(terrain: MapTerrainSnapshot, tick: WorldTickSnapshot, dt: number): void {
  const tileset = terrain.tileset || "fields";
  state.tileset = tileset;

  state.inWorldSeconds += dt;
  if (state.areaSeed !== terrain.areaSeed) {
    if (state.areaSeed !== null && state.inWorldSeconds > 2) playSfx("TELEPORT");
    state.areaSeed = terrain.areaSeed;
    state.bossId = null;
    state.bossEngagedFor = 0;
  }

  const p = tick.player;
  if (state.alive && !p.isAlive) playSfx("PLAYER_DIE");
  else if (!state.alive && p.isAlive) playSfx("RESPAWN");
  else if (p.isAlive && p.health < state.health - Math.max(1, p.maxHealth * 0.01)) playSfx("PLAYER_HURT");
  state.alive = p.isAlive;
  state.health = p.health;

  const gold = tick.groundLoot.reduce((n, g) => n + (isGold(g.category, g.baseItemId) ? 1 : 0), 0);
  if (gold < state.goldCount) playSfx("GOLD");
  state.goldCount = gold;

  const boss = selectVisibleBoss(tick.monsters, p.position, state.bossId);
  const engaged = !!boss;
  if (engaged && boss) {
    if (state.bossId !== boss.id) {
      state.bossId = boss.id;
      state.bossEngagedFor = 0;
    }
    state.bossEngagedFor += dt;
  } else {
    state.bossId = null;
    state.bossEngagedFor = 0;
  }

  let music: MusicId;
  if (musicOverride) {
    music = musicOverride;
  } else if (engaged && boss) {
    const lastPhase = (boss.bossMaxPhases ?? 0) > 1 && boss.bossPhase >= (boss.bossMaxPhases ?? 0);
    music = boss.bossIsEnraged || lastPhase ? "climax" : state.bossEngagedFor < BOSS_INTRO_SECONDS ? "boss_intro" : "boss";
  } else {
    music = tileset === "hub" ? "title" : "explore";
  }
  playMusic(music);
  playAmbience(AMBIENCE_BY_TILESET[tileset] ?? null);
}

export function playFootstep(heavy = false): void {
  playSfx(heavy ? "BOSS_STEP" : STEP_BY_TILESET[state.tileset] ?? "STEP_STONE");
}

export function playImpact(damageType: string, crit: boolean): void {
  if (crit) playSfx("IMPACT_CRIT");
  else if (damageType === "Cold") playSfx("IMPACT_COLD");
  else if (damageType === "Lightning") playSfx("IMPACT_SHOCK");
  else if (damageType === "Physical") playSfx("IMPACT");
  else playSfx("IMPACT_MAGIC");
}

/** Leaving the world (roster, login): drop the area loops back to the title theme. */
export function enterMenuAudio(): void {
  state.areaSeed = null;
  state.inWorldSeconds = 0;
  playMusic("title");
  playAmbience(null);
}

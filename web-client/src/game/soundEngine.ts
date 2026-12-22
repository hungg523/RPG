const VOLUME_STORAGE_KEY = "ashwalker_sfx_volume";
const MUTED_STORAGE_KEY = "ashwalker_sfx_muted";
const DEFAULT_VOLUME = 0.45;
const CUE_COOLDOWN_MS = 80;
const MAX_POOL_PER_KEY = 4;

export type SfxKey =
  | "SFX_HIT_PHYS"
  | "SFX_HIT_CRIT"
  | "SFX_SKILL_CAST"
  | "SFX_LOOT_DROP"
  | "SFX_LOOT_PICKUP"
  | "SFX_EQUIP"
  | "SFX_BOSS_PHASE"
  | "SFX_LEVEL_UP";

export interface SoundSettings {
  volume: number;
  muted: boolean;
}

const lastPlayedAt = new Map<string, number>();
const audioPools = new Map<string, { items: HTMLAudioElement[]; nextIdx: number }>();
let cachedSettings: SoundSettings | null = null;

function clampVolume(value: number): number {
  if (!Number.isFinite(value)) return DEFAULT_VOLUME;
  return Math.min(1, Math.max(0, value));
}

function readStorage(key: string): string | null {
  try {
    if (typeof localStorage === "undefined") return null;
    return localStorage.getItem(key);
  } catch {
    return null;
  }
}

function writeStorage(key: string, value: string): void {
  try {
    if (typeof localStorage === "undefined") return;
    localStorage.setItem(key, value);
  } catch {
    // Storage may be unavailable (private mode, quota); settings stay in-memory.
  }
}

function ensureSettings(): SoundSettings {
  if (cachedSettings) return cachedSettings;
  const rawVolume = readStorage(VOLUME_STORAGE_KEY);
  const parsedVolume = rawVolume === null ? NaN : Number(rawVolume);
  const volume = Number.isFinite(parsedVolume) ? clampVolume(parsedVolume) : DEFAULT_VOLUME;
  const muted = readStorage(MUTED_STORAGE_KEY) === "true";
  cachedSettings = { volume, muted };
  return cachedSettings;
}

export function getSoundSettings(): SoundSettings {
  const s = ensureSettings();
  return { volume: s.volume, muted: s.muted };
}

export function setSoundVolume(v: number): void {
  const next = clampVolume(v);
  cachedSettings = { ...ensureSettings(), volume: next };
  writeStorage(VOLUME_STORAGE_KEY, String(next));
}

export function setSoundMuted(m: boolean): void {
  cachedSettings = { ...ensureSettings(), muted: m };
  writeStorage(MUTED_STORAGE_KEY, m ? "true" : "false");
}

function acquirePooledAudio(key: string): HTMLAudioElement {
  let pool = audioPools.get(key);
  if (!pool) {
    pool = { items: [], nextIdx: 0 };
    audioPools.set(key, pool);
  }

  for (const el of pool.items) {
    if (el.paused || el.ended) return el;
  }
  if (pool.items.length < MAX_POOL_PER_KEY) {
    const created = new Audio(`/assets/audio/${key}.wav`);
    pool.items.push(created);
    return created;
  }

  const reused = pool.items[pool.nextIdx % pool.items.length];
  pool.nextIdx = (pool.nextIdx + 1) % pool.items.length;
  return reused;
}

export function playSfx(key: string): void {
  if (typeof Audio === "undefined") return;

  const { volume, muted } = ensureSettings();
  if (muted || volume <= 0) return;

  const now = Date.now();
  const last = lastPlayedAt.get(key) ?? 0;
  if (now - last < CUE_COOLDOWN_MS) return;
  lastPlayedAt.set(key, now);

  try {
    const audio = acquirePooledAudio(key);
    audio.volume = volume;
    audio.currentTime = 0;
    const result = audio.play();
    if (result && typeof result.catch === "function") {
      result.catch(() => {
        // Autoplay policies may reject playback before user interaction.
      });
    }
  } catch {
    // Audio construction or playback failures must never break gameplay.
  }
}

export function playAudioEventsDelta(prev: string[], next: string[]): void {
  const remaining = new Map<string, number>();
  for (const event of prev) {
    remaining.set(event, (remaining.get(event) ?? 0) + 1);
  }

  for (const event of next) {
    const count = remaining.get(event) ?? 0;
    if (count > 0) {
      remaining.set(event, count - 1);
      continue;
    }
    playSfx(event);
  }
}

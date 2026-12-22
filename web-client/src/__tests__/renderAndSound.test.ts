import { afterEach, describe, expect, it, vi } from "vitest";
import { screenToWorld, worldToScreen } from "../game/isoRenderer";
import { getSoundSettings, playSfx, setSoundMuted, setSoundVolume } from "../game/soundEngine";

describe("isoMath coordinate transforms", () => {
  it("round-trips world -> screen -> world accurately", () => {
    const cam = { x: 14.5, y: 22.25 };
    const world = { x: 19.75, y: 17.5 };
    const screen = worldToScreen(world, cam, 1280, 720, 1.15, 0.5);
    const back = screenToWorld(screen.x, screen.y, cam, 1280, 720, 1.15, 0.5);
    expect(back.x).toBeCloseTo(world.x, 5);
    expect(back.y).toBeCloseTo(world.y, 5);
  });
});

describe("soundEngine caching and pooling", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it("caches settings in memory without re-reading storage and reuses pooled Audio instances", () => {
    const storage = new Map<string, string>();
    const getItem = vi.fn((k: string) => storage.get(k) ?? null);
    const setItem = vi.fn((k: string, v: string) => {
      storage.set(k, v);
    });
    vi.stubGlobal("localStorage", { getItem, setItem });

    const instances: Array<{ volume: number; currentTime: number; paused: boolean; ended: boolean; play: () => Promise<void> }> = [];
    class FakeAudio {
      volume = 1;
      currentTime = 0;
      paused = true;
      ended = false;
      play = vi.fn(() => {
        this.paused = true;
        return Promise.resolve();
      });
      constructor() {
        instances.push(this);
      }
    }
    vi.stubGlobal("Audio", FakeAudio);

    setSoundMuted(false);
    setSoundVolume(0.6);
    expect(getSoundSettings()).toEqual({ volume: 0.6, muted: false });
    const readsAfterInit = getItem.mock.calls.length;
    expect(getSoundSettings()).toEqual({ volume: 0.6, muted: false });
    expect(getItem.mock.calls.length).toBe(readsAfterInit);

    const nowSpy = vi.spyOn(Date, "now");
    nowSpy.mockReturnValue(1000);
    playSfx("SFX_HIT_PHYS");
    nowSpy.mockReturnValue(1200);
    playSfx("SFX_HIT_PHYS");

    expect(instances.length).toBe(1);
    expect(instances[0].volume).toBeCloseTo(0.6, 5);
    expect(instances[0].play).toHaveBeenCalledTimes(2);
  });
});

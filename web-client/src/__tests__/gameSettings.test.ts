import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

function createStorage() {
  const map = new Map<string, string>();
  return {
    getItem: (k: string) => map.get(k) ?? null,
    setItem: (k: string, v: string) => void map.set(k, v),
    removeItem: (k: string) => void map.delete(k),
    clear: () => map.clear(),
  };
}

describe("gameSettings", () => {
  beforeEach(() => {
    vi.resetModules();
    vi.stubGlobal("localStorage", createStorage());
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("persists updates, clamps ranges, and notifies subscribers", async () => {
    const mod = await import("../game/gameSettings");
    const seen: number[] = [];
    const unsub = mod.subscribeGameSettings((next) => seen.push(next.cameraZoom));

    const updated = mod.updateGameSettings({ cameraZoom: 99, autoPickupFilter: "currency" });
    expect(updated.cameraZoom).toBeLessThanOrEqual(2.5);
    expect(updated.autoPickupFilter).toBe("currency");
    expect(seen.length).toBe(1);

    const persisted = JSON.parse(localStorage.getItem("ashwalker_settings_v1") ?? "{}");
    expect(persisted.autoPickupFilter).toBe("currency");

    unsub();
    mod.resetGameSettings();
    expect(seen.length).toBe(1);
  });
});

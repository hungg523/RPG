import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { api, clearTokens, getAccessToken, getValidAccessToken, setTokens } from "../api/client";

function makeJwt(expSeconds: number): string {
  const header = btoa(JSON.stringify({ alg: "HS256", typ: "JWT" })).replace(/=/g, "");
  const payload = btoa(JSON.stringify({ exp: expSeconds })).replace(/=/g, "");
  return `${header}.${payload}.sig`;
}

function createStorage() {
  const map = new Map<string, string>();
  return {
    getItem: (k: string) => map.get(k) ?? null,
    setItem: (k: string, v: string) => void map.set(k, v),
    removeItem: (k: string) => void map.delete(k),
    clear: () => map.clear(),
  };
}

describe("api client", () => {
  beforeEach(() => {
    vi.stubGlobal("localStorage", createStorage());
    vi.stubGlobal("fetch", vi.fn());
  });

  afterEach(() => {
    clearTokens();
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it("returns cached access token when not expiring soon", async () => {
    const valid = makeJwt(Math.floor(Date.now() / 1000) + 3600);
    setTokens(valid, "ref-1");
    expect(await getValidAccessToken()).toBe(valid);
    expect(fetch).not.toHaveBeenCalled();
  });

  it("refreshes expiring token and handles empty 200/202/204 responses", async () => {
    const expired = makeJwt(Math.floor(Date.now() / 1000) - 10);
    const fresh = makeJwt(Math.floor(Date.now() / 1000) + 3600);
    setTokens(expired, "ref-old");

    vi.mocked(fetch).mockResolvedValueOnce(
      new Response(JSON.stringify({ accessToken: fresh, refreshToken: "ref-new", accessTokenExpiresAtUtc: "", user: {} }), {
        status: 200,
        headers: { "Content-Type": "application/json" },
      })
    );
    expect(await getValidAccessToken()).toBe(fresh);
    expect(getAccessToken()).toBe(fresh);

    vi.mocked(fetch).mockResolvedValueOnce(new Response(null, { status: 204 }));
    await expect(api.deleteCharacter("char-1")).resolves.toBeUndefined();

    vi.mocked(fetch).mockResolvedValueOnce(new Response("", { status: 200, headers: { "content-length": "0" } }));
    await expect(api.deleteCharacter("char-2")).resolves.toBeUndefined();
  });

  it("parses ProblemDetails errors and retries once on 401", async () => {
    const oldToken = makeJwt(Math.floor(Date.now() / 1000) + 3600);
    const freshToken = makeJwt(Math.floor(Date.now() / 1000) + 7200);
    setTokens(oldToken, "ref-a");

    vi.mocked(fetch)
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(
        new Response(JSON.stringify({ accessToken: freshToken, refreshToken: "ref-b", accessTokenExpiresAtUtc: "", user: {} }), {
          status: 200,
        })
      )
      .mockResolvedValueOnce(new Response(JSON.stringify([]), { status: 200 }));

    await expect(api.listCharacters()).resolves.toEqual([]);
    expect(fetch).toHaveBeenCalledTimes(3);

    vi.mocked(fetch).mockResolvedValueOnce(
      new Response(JSON.stringify({ title: "Denied", detail: "Forbidden resource" }), { status: 403 })
    );
    await expect(api.listCharacters()).rejects.toThrow("Forbidden resource");
  });

  it("calls admin server control endpoints with expected payloads", async () => {
    const valid = makeJwt(Math.floor(Date.now() / 1000) + 3600);
    setTokens(valid, "ref-admin");

    vi.mocked(fetch)
      .mockResolvedValueOnce(new Response(JSON.stringify({ isAcceptingPlayers: true, status: "Online", activeInstances: 1 }), { status: 200 }))
      .mockResolvedValueOnce(new Response(JSON.stringify({ server: { isAcceptingPlayers: false, status: "Maintenance", activeInstances: 0 }, drainedInstances: 1, message: "stopped" }), { status: 200 }))
      .mockResolvedValueOnce(new Response(JSON.stringify({ server: { isAcceptingPlayers: true, status: "Online", activeInstances: 0 }, drainedInstances: 0, message: "started" }), { status: 200 }));

    const st = await api.getAdminServerStatus();
    expect(st.status).toBe("Online");

    const stopped = await api.stopServer("Patch", true);
    expect(stopped.drainedInstances).toBe(1);
    const stopCall = vi.mocked(fetch).mock.calls[1];
    expect(String(stopCall[0])).toContain("/api/v1/admin/server/stop");
    expect(stopCall[1]?.method).toBe("POST");
    expect(stopCall[1]?.body).toBe(JSON.stringify({ reason: "Patch", drainInstances: true }));

    const started = await api.startServer();
    expect(started.server.isAcceptingPlayers).toBe(true);
    const startCall = vi.mocked(fetch).mock.calls[2];
    expect(String(startCall[0])).toContain("/api/v1/admin/server/start");
    expect(startCall[1]?.method).toBe("POST");
  });
});

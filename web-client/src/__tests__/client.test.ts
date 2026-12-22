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
});

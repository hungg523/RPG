import { beforeAll, describe, expect, it } from "vitest";

interface NodeFsLike {
  readdirSync: (path: URL) => string[];
  readFileSync: (path: URL, encoding: "utf8") => string;
}

const LOCAL_SCOPED_VARS = new Set([
  "--from-origin",
  "--to-origin",
  "--from-scale",
  "--to-scale",
  "--fill",
  "--text-highlight",
]);

function collectDefinedVars(css: string): Set<string> {
  const vars = new Set<string>();
  for (const m of css.matchAll(/(--[a-zA-Z0-9-]+)\s*:/g)) {
    vars.add(m[1]);
  }
  return vars;
}

describe("CSS design system invariants", () => {
  let sheets: Array<{ name: string; content: string }> = [];
  let tokensCss = "";
  let definedTokens = new Set<string>();

  beforeAll(async () => {
    const fsSpec = "node:fs";
    const fs = (await import(/* @vite-ignore */ fsSpec)) as NodeFsLike;
    const stylesDir = new URL("../styles/", import.meta.url);
    sheets = fs
      .readdirSync(stylesDir)
      .filter((f) => f.endsWith(".css"))
      .sort()
      .map((name) => ({
        name,
        content: fs.readFileSync(new URL(name, stylesDir), "utf8"),
      }));
    tokensCss = sheets.find((s) => s.name === "tokens.css")?.content ?? "";
    definedTokens = collectDefinedVars(tokensCss);
  });

  it("loads non-empty stylesheets and defines every referenced CSS custom property", () => {
    expect(sheets.length).toBeGreaterThanOrEqual(10);
    expect(tokensCss.length).toBeGreaterThan(500);
    const missing: string[] = [];
    for (const sheet of sheets) {
      expect(sheet.content.length, `${sheet.name} should not be empty`).toBeGreaterThan(0);
      const localDefs = collectDefinedVars(sheet.content);
      for (const m of sheet.content.matchAll(/var\((--[a-zA-Z0-9-]+)/g)) {
        const token = m[1];
        if (!definedTokens.has(token) && !localDefs.has(token) && !LOCAL_SCOPED_VARS.has(token)) {
          missing.push(`${sheet.name}: ${token}`);
        }
      }
    }
    expect(missing).toEqual([]);
  });

  it("contains zero hardcoded hex color literals outside tokens.css", () => {
    const offenders: string[] = [];
    for (const sheet of sheets) {
      if (sheet.name === "tokens.css") continue;
      for (const m of sheet.content.matchAll(/#[0-9a-fA-F]{3,8}\b/g)) {
        offenders.push(`${sheet.name}: ${m[0]}`);
      }
    }
    expect(offenders).toEqual([]);
  });

  it("avoids layout-thrashing width/height CSS transitions", () => {
    const offenders: string[] = [];
    for (const sheet of sheets) {
      if (/transition\s*:[^;]*\b(width|height)\b/.test(sheet.content)) {
        offenders.push(sheet.name);
      }
    }
    expect(offenders).toEqual([]);
  });

  it("declares the canonical z-index scale in strictly ascending order", () => {
    const orderedKeys = [
      "--z-vignette",
      "--z-hud",
      "--z-hud-elevated",
      "--z-hud-tooltip",
      "--z-window",
      "--z-dialogue",
      "--z-death",
      "--z-confirm",
      "--z-context-menu",
      "--z-tooltip",
      "--z-loading",
      "--z-cutscene",
    ];
    let prev = -Infinity;
    for (const key of orderedKeys) {
      const match = tokensCss.match(new RegExp(`${key}\\s*:\\s*(\\d+)`));
      expect(match, `missing ${key} in tokens.css`).not.toBeNull();
      const val = Number(match![1]);
      expect(val, `${key} (${val}) must be > ${prev}`).toBeGreaterThan(prev);
      prev = val;
    }
  });

  it("prevents Character Drawer tab bar and status strip from collapsing vertically", () => {
    const charCss = sheets.find((s) => s.name === "character-drawer.css")?.content ?? "";
    const charTabsBlock = charCss.match(/\.char-tabs\s*\{([^}]*)\}/)?.[1] ?? "";
    const statusStripBlock = charCss.match(/\.char-status-strip\s*\{([^}]*)\}/)?.[1] ?? "";
    expect(charTabsBlock).toMatch(/flex-shrink\s*:\s*0\s*;/);
    expect(statusStripBlock).toMatch(/flex-shrink\s*:\s*0\s*;/);
  });
});

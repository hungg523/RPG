import { useMemo } from "react";
import type { CatalogResponse, PartyMemberDto } from "../api/types";
import { t, type UiLang } from "../i18n/uiText";

export type AtlasFilter = "all" | "campaign" | "endgame" | "bosses";

type AtlasMap = CatalogResponse["maps"][number];

export interface WorldAtlasGraphProps {
  maps: CatalogResponse["maps"];
  selectedAreaId: string;
  currentAreaId: string;
  unlockedWaypointIds: string[];
  clearedAreaIds: string[];
  playerLevel: number;
  areaPopulation: Record<string, number>;
  partyMembers: PartyMemberDto[];
  filter: AtlasFilter;
  searchTerm: string;
  lang: UiLang;
  onSelectArea: (areaId: string) => void;
  onNodeContextMenu?: (areaId: string, clientX: number, clientY: number) => void;
}

const NODE_W = 76;
const NODE_H = 40;
const VIEW_W = 560;
const GRID_COLS = 5;
const GRID_ORIGIN_X = 62;
const GRID_ORIGIN_Y = 408;
const GRID_STEP_X = 112;
const GRID_STEP_Y = 46;
const NAME_MAX = 11;

const FIXED_CENTERS: Record<string, { x: number; y: number }> = {
  AR01: { x: 62, y: 100 },
  AR02: { x: 156, y: 100 },
  AR03: { x: 282, y: 118 },
  AR04: { x: 195, y: 215 },
  AR05: { x: 68, y: 290 },
  AR06: { x: 162, y: 350 },
  AR07: { x: 248, y: 326 },
  AR08: { x: 310, y: 236 },
  AR09: { x: 392, y: 88 },
  AR10: { x: 434, y: 174 },
  AR11: { x: 434, y: 266 },
  AR12: { x: 512, y: 134 },
  AR13: { x: 512, y: 304 },
  AR14: { x: 392, y: 352 },
};

const FALLBACK_LINKS: Array<readonly [string, string]> = [
  ["AR01", "AR02"],
  ["AR02", "AR03"],
  ["AR04", "AR01"],
  ["AR04", "AR02"],
  ["AR04", "AR03"],
  ["AR04", "AR05"],
  ["AR05", "AR06"],
  ["AR07", "AR08"],
  ["AR08", "AR03"],
  ["AR04", "AR09"],
  ["AR04", "AR10"],
  ["AR04", "AR11"],
  ["AR04", "AR12"],
  ["AR04", "AR13"],
  ["AR04", "AR14"],
];

const REGION_LABELS = [
  { x: 195, y: 178, label: "TOWN HUB" },
  { x: 145, y: 58, label: "CAMPAIGN & DUNGEONS" },
  { x: 400, y: 46, label: "ENDGAME ATLAS" },
  { x: 512, y: 92, label: "PINNACLE" },
];

function isPinnacle(m: AtlasMap): boolean {
  return m.isPinnacle ?? (m.id === "AR12" || m.id === "AR13");
}

function resolveCenters(maps: AtlasMap[]): Record<string, { x: number; y: number }> {
  const centers: Record<string, { x: number; y: number }> = {};
  let extra = 0;
  for (const m of maps) {
    if (typeof m.atlasX === "number" && typeof m.atlasY === "number" && (m.atlasX > 0 || m.atlasY > 0)) {
      centers[m.id] = { x: m.atlasX, y: m.atlasY };
      continue;
    }
    const fixed = FIXED_CENTERS[m.id];
    if (fixed) {
      centers[m.id] = fixed;
      continue;
    }
    const col = extra % GRID_COLS;
    const row = Math.floor(extra / GRID_COLS);
    extra += 1;
    centers[m.id] = {
      x: Math.min(VIEW_W - NODE_W / 2 - 2, GRID_ORIGIN_X + col * GRID_STEP_X),
      y: Math.max(NODE_H / 2 + 2, GRID_ORIGIN_Y - row * GRID_STEP_Y),
    };
  }
  return centers;
}

function buildEdges(maps: AtlasMap[]): Array<readonly [string, string]> {
  const ids = new Set(maps.map((m) => m.id));
  const seen = new Set<string>();
  const edges: Array<readonly [string, string]> = [];
  const stranded: string[] = [];
  function add(a: string, b: string) {
    if (a === b || !ids.has(a) || !ids.has(b)) return;
    const key = a < b ? `${a}|${b}` : `${b}|${a}`;
    if (seen.has(key)) return;
    seen.add(key);
    edges.push([a, b]);
  }
  for (const m of maps) {
    const exits = m.exits ?? [];
    if (exits.length === 0) stranded.push(m.id);
    else for (const exit of exits) add(m.id, exit);
  }
  for (const [a, b] of FALLBACK_LINKS) {
    if (edges.length === 0 || stranded.includes(a) || stranded.includes(b)) add(a, b);
  }
  return edges;
}

function levelClass(recommendedLevel: number, playerLevel: number): string {
  const delta = recommendedLevel - playerLevel;
  if (delta <= -3) return "level-easy";
  if (delta >= 3) return "level-danger";
  return "level-match";
}

function truncateName(name: string): string {
  const trimmed = name.trim();
  return trimmed.length <= NAME_MAX ? trimmed : `${trimmed.slice(0, NAME_MAX - 1).trimEnd()}…`;
}

function matchesAtlas(m: AtlasMap, filter: AtlasFilter, searchTerm: string): boolean {
  if (filter === "campaign" && m.kind !== "Campaign" && m.kind !== "Dungeon") return false;
  if (filter === "endgame" && m.kind !== "EndgameMap") return false;
  if (filter === "bosses" && !m.bossId) return false;
  const term = searchTerm.trim().toLowerCase();
  if (!term) return true;
  return (
    m.id.toLowerCase().includes(term) ||
    m.name.toLowerCase().includes(term) ||
    m.tileset.toLowerCase().includes(term)
  );
}

export function WorldAtlasGraph(props: WorldAtlasGraphProps) {
  const {
    maps,
    selectedAreaId,
    currentAreaId,
    unlockedWaypointIds,
    clearedAreaIds,
    playerLevel,
    areaPopulation,
    partyMembers,
    filter,
    searchTerm,
    lang,
    onSelectArea,
    onNodeContextMenu,
  } = props;

  const centers = useMemo(() => resolveCenters(maps), [maps]);
  const edges = useMemo(() => buildEdges(maps), [maps]);
  const unlockedIds = useMemo(() => new Set(unlockedWaypointIds), [unlockedWaypointIds]);
  const clearedIds = useMemo(() => new Set(clearedAreaIds), [clearedAreaIds]);
  const partyAreas = useMemo(() => new Set(partyMembers.map((pm) => pm.areaId)), [partyMembers]);

  const legend = [
    { label: t(lang, "current"), fill: "var(--beneficial-teal)", ring: "var(--beneficial-teal)" },
    { label: t(lang, "party"), fill: "var(--text-gold)", ring: "var(--text-gold)" },
    { label: t(lang, "bossActive"), fill: "var(--text-danger)", ring: "var(--text-danger)" },
    { label: t(lang, "bossCleared"), fill: "var(--text-success)", ring: "var(--text-success)" },
    { label: t(lang, "pinnacle"), fill: "var(--border-gold)", ring: "var(--border-gold)" },
    { label: t(lang, "locked"), fill: "var(--bg-header)", ring: "var(--text-muted)" },
  ];

  return (
    <div className="atlas-canvas-wrap">
      <svg className="atlas-svg" viewBox="0 0 560 430" role="img" aria-label="World Atlas map">
        <defs>
          <radialGradient id="atlasVignette" cx="50%" cy="50%" r="65%">
            <stop offset="0%" stopColor="var(--bg-canvas)" stopOpacity="0.28" />
            <stop offset="68%" stopColor="var(--bg-canvas)" stopOpacity="0.52" />
            <stop offset="100%" stopColor="var(--bg-canvas)" stopOpacity="0.82" />
          </radialGradient>
        </defs>
        <image
          className="atlas-bg-image"
          href="/assets/ui/UI_WORLD_ATLAS_MAP.png"
          x="0"
          y="0"
          width="560"
          height="430"
          preserveAspectRatio="xMidYMid slice"
        />
        <rect
          x="0"
          y="0"
          width="560"
          height="430"
          fill="url(#atlasVignette)"
          pointerEvents="none"
        />
        {REGION_LABELS.map((region) => (
          <text
            key={region.label}
            className="atlas-region-label"
            x={region.x}
            y={region.y}
            textAnchor="middle"
          >
            {region.label}
          </text>
        ))}

        {edges.map(([from, to]) => {
          const a = centers[from];
          const b = centers[to];
          if (!a || !b) return null;
          const open = unlockedIds.has(from) && unlockedIds.has(to);
          return (
            <line
              key={`${from}|${to}`}
              className={`atlas-edge${open ? " unlocked" : ""}`}
              x1={a.x}
              y1={a.y}
              x2={b.x}
              y2={b.y}
            />
          );
        })}

        {maps.map((m) => {
          const c = centers[m.id];
          if (!c) return null;
          const unlocked = unlockedIds.has(m.id);
          const isCurrent = m.id === currentAreaId;
          const selected = m.id === selectedAreaId;
          const partyHere = partyAreas.has(m.id);
          const cleared = clearedIds.has(m.id);
          const online = areaPopulation[m.id] ?? 0;
          const dimmed = !matchesAtlas(m, filter, searchTerm);
          const state: string[] = [];
          if (isCurrent) state.push(t(lang, "here"));
          if (!unlocked) state.push(t(lang, "locked"));
          if (partyHere) state.push(t(lang, "partyHere"));
          if (m.bossId) state.push(cleared ? t(lang, "bossCleared") : t(lang, "bossActive"));
          if (online > 0) state.push(`${online} ${t(lang, "onlineHere")}`);
          const ariaLabel = [
            `${m.name} (${m.id})`,
            `${t(lang, "area")} Lv.${m.recommendedLevel}`,
            isPinnacle(m) && m.bossId ? `${t(lang, "pinnacle")} ${m.bossId}` : "",
            state.join(", "),
          ]
            .filter(Boolean)
            .join(" — ");

          return (
            <g
              key={m.id}
              role="button"
              tabIndex={0}
              className={`atlas-node-hit${dimmed ? " dimmed" : ""}`}
              aria-label={ariaLabel}
              onClick={() => onSelectArea(m.id)}
              onContextMenu={(event) => {
                if (!onNodeContextMenu) return;
                event.preventDefault();
                onNodeContextMenu(m.id, event.clientX, event.clientY);
              }}
              onKeyDown={(event) => {
                if (event.key !== "Enter" && event.key !== " ") return;
                event.preventDefault();
                onSelectArea(m.id);
              }}
            >
              <rect
                className={[
                  "atlas-node-box",
                  unlocked ? "unlocked" : "",
                  isPinnacle(m) ? "pinnacle" : "",
                  isCurrent ? "current" : "",
                  selected ? "selected" : "",
                ]
                  .filter(Boolean)
                  .join(" ")}
                x={c.x - NODE_W / 2}
                y={c.y - NODE_H / 2}
                width={NODE_W}
                height={NODE_H}
                rx="6"
              />
              {partyHere && (
                <circle
                  cx={c.x - NODE_W / 2 + 8}
                  cy={c.y - NODE_H / 2 + 8}
                  r="3.4"
                  fill="var(--text-gold)"
                />
              )}
              {m.bossId && (
                <circle
                  cx={c.x + NODE_W / 2 - 8}
                  cy={c.y - NODE_H / 2 + 8}
                  r="3.4"
                  fill={cleared ? "var(--beneficial-teal)" : "var(--text-danger)"}
                />
              )}
              <text
                className={levelClass(m.recommendedLevel, playerLevel)}
                fill="currentColor"
                x={c.x}
                y={c.y - 4}
                textAnchor="middle"
                fontSize="10"
                fontWeight="700"
              >
                {m.id}
                <tspan fontSize="8.5" fontWeight="400">
                  {" "}
                  Lv.{m.recommendedLevel}
                </tspan>
              </text>
              <text
                x={c.x}
                y={c.y + 8}
                textAnchor="middle"
                fontSize="9"
                fill="var(--text-muted)"
              >
                {truncateName(m.name)}
              </text>
              {online > 0 && (
                <text
                  x={c.x + NODE_W / 2 - 5}
                  y={c.y + NODE_H / 2 - 4}
                  textAnchor="end"
                  fontSize="8"
                  fill="var(--text-primary)"
                >
                  {online}
                </text>
              )}
            </g>
          );
        })}
      </svg>

      <div className="atlas-legend">
        {legend.map((item) => (
          <span key={item.label} style={{ display: "inline-flex", alignItems: "center", gap: 4 }}>
            <span
              aria-hidden="true"
              style={{
                width: 8,
                height: 8,
                borderRadius: 999,
                background: item.fill,
                border: `1px solid ${item.ring}`,
                display: "inline-block",
              }}
            />
            {item.label}
          </span>
        ))}
      </div>
    </div>
  );
}

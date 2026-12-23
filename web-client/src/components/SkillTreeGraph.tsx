import { useMemo, useRef, useState } from "react";
import { Minus, Plus, RotateCcw, Sparkles } from "lucide-react";
import { api } from "../api/client";
import type { CatalogResponse, InventoryAndBuildSnapshot } from "../api/types";
import { getImageUrlForAsset, getSupportUrl } from "../game/assetLoader";
import {
  getDamageTypeLabel,
  getSkillDisplayName,
  isSupportCompatibleWithSkill,
} from "../game/displayNames";
import { t, type UiLang } from "../i18n/uiText";

type Passive = CatalogResponse["passiveNodes"][number];
type Fishbone = CatalogResponse["fishboneNodes"][number];

const SLOTS_8 = [1, 2, 3, 4, 5, 6, 7, 8] as const;

const ASTROLABE_STARS = [
  { x: 48, y: 42, r: 1.1, o: 0.34, c: "var(--interactable-gold)" },
  { x: 108, y: 88, r: 0.8, o: 0.28, c: "var(--text-secondary)" },
  { x: 164, y: 34, r: 1.0, o: 0.24, c: "var(--text-primary)" },
  { x: 222, y: 66, r: 0.7, o: 0.22, c: "var(--text-secondary)" },
  { x: 286, y: 28, r: 1.2, o: 0.36, c: "var(--interactable-gold)" },
  { x: 356, y: 44, r: 0.8, o: 0.20, c: "var(--text-primary)" },
  { x: 432, y: 30, r: 1.0, o: 0.32, c: "var(--interactable-gold)" },
  { x: 504, y: 58, r: 0.8, o: 0.25, c: "var(--text-secondary)" },
  { x: 576, y: 38, r: 1.3, o: 0.38, c: "var(--interactable-gold)" },
  { x: 642, y: 74, r: 0.9, o: 0.26, c: "var(--text-primary)" },
  { x: 688, y: 46, r: 0.7, o: 0.22, c: "var(--text-secondary)" },
  { x: 36, y: 158, r: 0.9, o: 0.24, c: "var(--text-primary)" },
  { x: 84, y: 218, r: 1.2, o: 0.30, c: "var(--interactable-gold)" },
  { x: 52, y: 298, r: 0.8, o: 0.22, c: "var(--text-secondary)" },
  { x: 96, y: 364, r: 1.1, o: 0.35, c: "var(--interactable-gold)" },
  { x: 162, y: 388, r: 0.8, o: 0.20, c: "var(--text-primary)" },
  { x: 244, y: 372, r: 1.0, o: 0.26, c: "var(--text-secondary)" },
  { x: 320, y: 396, r: 0.7, o: 0.22, c: "var(--interactable-gold)" },
  { x: 408, y: 382, r: 1.1, o: 0.30, c: "var(--text-primary)" },
  { x: 488, y: 394, r: 0.9, o: 0.25, c: "var(--interactable-gold)" },
  { x: 564, y: 368, r: 1.2, o: 0.34, c: "var(--text-secondary)" },
  { x: 628, y: 386, r: 0.8, o: 0.24, c: "var(--interactable-gold)" },
  { x: 676, y: 326, r: 1.0, o: 0.28, c: "var(--text-primary)" },
  { x: 662, y: 232, r: 0.8, o: 0.22, c: "var(--text-secondary)" },
  { x: 696, y: 162, r: 1.2, o: 0.32, c: "var(--interactable-gold)" },
  { x: 196, y: 174, r: 0.7, o: 0.18, c: "var(--interactable-gold)" },
  { x: 526, y: 186, r: 0.8, o: 0.20, c: "var(--text-primary)" },
  { x: 446, y: 288, r: 0.7, o: 0.18, c: "var(--text-secondary)" },
] as const;

function sameStringSet(a: string[], b: string[]): boolean {
  if (a.length !== b.length) return false;
  const setA = new Set(a);
  return b.every((item) => setA.has(item));
}

export function PassiveTreeGraph({
  nodes,
  allocatedIds,
  unspentPoints,
  busy,
  onAllocate,
  lang = "en",
}: {
  nodes: Passive[];
  allocatedIds: string[];
  unspentPoints: number;
  busy: boolean;
  onAllocate: (id: string) => void;
  lang?: UiLang;
}) {
  const [selected, setSelected] = useState<string | null>(null);
  const [zoom, setZoom] = useState(1);
  const [pan, setPan] = useState({ x: 30, y: 30 });
  const drag = useRef<{ x: number; y: number; px: number; py: number } | null>(null);
  const allocated = useMemo(() => new Set(allocatedIds), [allocatedIds]);

  const branchIds = useMemo(() => [...new Set(nodes.map((n) => n.branch))], [nodes]);

  const positions = useMemo(() => {
    return Object.fromEntries(
      nodes.map((n) => [
        n.id,
        {
          x: n.uiX ?? 90 + Math.max(0, branchIds.indexOf(n.branch)) * 190,
          y:
            n.uiY ??
            55 +
              nodes
                .filter((x) => x.branch === n.branch)
                .sort((a, b) => a.id.localeCompare(b.id))
                .findIndex((x) => x.id === n.id) *
                92,
        },
      ])
    ) as Record<string, { x: number; y: number }>;
  }, [branchIds, nodes]);

  const branchHeaders = useMemo(() => {
    return branchIds.map((branch) => {
      const branchNodes = nodes.filter((n) => n.branch === branch);
      const xs = branchNodes.map((n) => positions[n.id]?.x ?? 0);
      const minY = Math.min(...branchNodes.map((n) => positions[n.id]?.y ?? 55));
      const avgX = xs.length > 0 ? xs.reduce((s, v) => s + v, 0) / xs.length : 0;
      return { branch, x: avgX, y: Math.max(18, minY - 30) };
    });
  }, [branchIds, nodes, positions]);

  const clampPan = (x: number, y: number) => ({
    x: Math.max(-420, Math.min(420, x)),
    y: Math.max(-280, Math.min(280, y)),
  });

  const getAllocBlockReason = (node: Passive): string | null => {
    if (allocated.has(node.id)) return t(lang, "alreadyAllocated");
    if (node.alternativeNodes.some((altId) => allocated.has(altId))) return t(lang, "exclusiveBlocked");
    if (node.prerequisiteNodeId && !allocated.has(node.prerequisiteNodeId)) return t(lang, "prereqRequired");
    if (unspentPoints < 1) return t(lang, "noPassivePoints");
    return null;
  };

  const canAllocateNode = (node: Passive): boolean => getAllocBlockReason(node) === null;

  const selectedNode = nodes.find((n) => n.id === selected);
  const selectedBlockReason = selectedNode ? getAllocBlockReason(selectedNode) : null;
  const allocatedCount = allocatedIds.length;

  return (
    <section className="tree-section">
      <div className="char-tree-header">
        <div className="char-tree-meta">
          <span className="badge tabular">
            {t(lang, "allocatedCount")}: {allocatedCount}/{nodes.length}
          </span>
          <span className={`char-status-pill ${unspentPoints > 0 ? "ok" : ""}`}>
            {t(lang, "unspentPassiveShort")}: {unspentPoints}
          </span>
        </div>
        <div className="char-tree-controls">
          <button
            className="btn btn-icon btn-sm"
            type="button"
            aria-label="Zoom out"
            onClick={() => setZoom((z) => Math.max(0.5, z - 0.15))}
          >
            <Minus size={12} aria-hidden="true" />
          </button>
          <span className="char-tree-zoom-label">{Math.round(zoom * 100)}%</span>
          <button
            className="btn btn-icon btn-sm"
            type="button"
            aria-label="Zoom in"
            onClick={() => setZoom((z) => Math.min(2, z + 0.15))}
          >
            <Plus size={12} aria-hidden="true" />
          </button>
          <button
            className="btn btn-sm"
            type="button"
            aria-label={t(lang, "zoomReset")}
            onClick={() => {
              setZoom(1);
              setPan({ x: 30, y: 30 });
            }}
          >
            <RotateCcw size={12} aria-hidden="true" />
            {t(lang, "zoomReset")}
          </button>
        </div>
      </div>

      <div className="char-tree-legend">
        <span className="char-legend-item">
          <span className="char-legend-dot allocated" aria-hidden="true" />
          {t(lang, "legendAllocated")}
        </span>
        <span className="char-legend-item">
          <span className="char-legend-dot available" aria-hidden="true" />
          {t(lang, "legendAvailable")}
        </span>
        <span className="char-legend-item">
          <span className="char-legend-dot keystone" aria-hidden="true" />
          {t(lang, "legendKeystone")}
        </span>
        <span className="char-legend-item">
          <span className="char-legend-dot exclusive" aria-hidden="true" />
          {t(lang, "legendExclusive")}
        </span>
      </div>

      <svg
        className="passive-tree-svg"
        viewBox="0 0 720 420"
        onWheel={(e) => {
          e.preventDefault();
          setZoom((z) => Math.max(0.5, Math.min(2, z + (e.deltaY < 0 ? 0.08 : -0.08))));
        }}
        onPointerDown={(e) => {
          drag.current = { x: e.clientX, y: e.clientY, px: pan.x, py: pan.y };
          e.currentTarget.setPointerCapture(e.pointerId);
        }}
        onPointerMove={(e) => {
          if (drag.current) {
            setPan(
              clampPan(
                drag.current.px + e.clientX - drag.current.x,
                drag.current.py + e.clientY - drag.current.y
              )
            );
          }
        }}
        onPointerUp={() => {
          drag.current = null;
        }}
      >
        <defs>
          <radialGradient id="pt-node-allocated" cx="38%" cy="32%" r="68%">
            <stop offset="0%" stopColor="var(--interactable-gold)" />
            <stop offset="52%" stopColor="var(--text-gold)" />
            <stop offset="100%" stopColor="var(--btn-primary-bg)" />
          </radialGradient>
          <radialGradient id="pt-node-available" cx="38%" cy="32%" r="68%">
            <stop offset="0%" stopColor="var(--text-success)" />
            <stop offset="54%" stopColor="var(--beneficial-teal)" />
            <stop offset="100%" stopColor="var(--bg-surface)" />
          </radialGradient>
          <radialGradient id="pt-node-locked" cx="38%" cy="32%" r="68%">
            <stop offset="0%" stopColor="var(--border-subtle)" />
            <stop offset="60%" stopColor="var(--bg-elevated)" />
            <stop offset="100%" stopColor="var(--bg-void)" />
          </radialGradient>
          <radialGradient id="pt-keystone-halo" cx="50%" cy="50%" r="50%">
            <stop offset="0%" stopColor="var(--text-gold)" stopOpacity="0.46" />
            <stop offset="100%" stopColor="var(--text-gold)" stopOpacity="0" />
          </radialGradient>
          <radialGradient id="pt-available-halo" cx="50%" cy="50%" r="50%">
            <stop offset="0%" stopColor="var(--beneficial-teal)" stopOpacity="0.36" />
            <stop offset="100%" stopColor="var(--beneficial-teal)" stopOpacity="0" />
          </radialGradient>
        </defs>

        {/* Astrolabe runic rings & astral starfield */}
        <g pointerEvents="none">
          {ASTROLABE_STARS.map((s, idx) => (
            <circle key={`star-${idx}`} cx={s.x} cy={s.y} r={s.r} fill={s.c} opacity={s.o} />
          ))}
          <circle cx="360" cy="210" r="196" fill="none" stroke="var(--border-gold)" strokeWidth="0.9" strokeOpacity="0.16" strokeDasharray="3 5" />
          <circle cx="360" cy="210" r="152" fill="none" stroke="var(--border-strong)" strokeWidth="0.9" strokeOpacity="0.22" />
          <circle cx="360" cy="210" r="106" fill="none" stroke="var(--border-gold)" strokeWidth="0.8" strokeOpacity="0.14" strokeDasharray="6 6" />
          <circle cx="360" cy="210" r="58" fill="none" stroke="var(--border-strong)" strokeWidth="0.8" strokeOpacity="0.20" />
          <g stroke="var(--border-gold)" strokeWidth="0.8" strokeOpacity="0.12">
            <line x1="360" y1="8" x2="360" y2="26" />
            <line x1="360" y1="394" x2="360" y2="412" />
            <line x1="158" y1="210" x2="176" y2="210" />
            <line x1="544" y1="210" x2="562" y2="210" />
            <line x1="218" y1="68" x2="502" y2="352" strokeOpacity="0.06" />
            <line x1="502" y1="68" x2="218" y2="352" strokeOpacity="0.06" />
          </g>
        </g>

        <g transform={`translate(${pan.x} ${pan.y}) scale(${zoom})`}>
          {branchHeaders.map(({ branch, x, y }) => (
            <text
              key={`hdr-${branch}`}
              x={x}
              y={y}
              textAnchor="middle"
              fontFamily="var(--font-display)"
              fontSize="12"
              fontWeight="700"
              letterSpacing="0.1em"
              fill="var(--text-gold)"
              paintOrder="stroke"
              stroke="var(--bg-void)"
              strokeWidth="3"
              strokeLinejoin="round"
              opacity="0.92"
            >
              {branch.toUpperCase()}
            </text>
          ))}

          {nodes.map((n) => {
            const p = positions[n.id];
            const parent = positions[n.prerequisiteNodeId];
            if (!parent) return null;
            const bothAllocated = allocated.has(n.id) && allocated.has(n.prerequisiteNodeId);
            const parentAllocated = !bothAllocated && allocated.has(n.prerequisiteNodeId);
            return (
              <g key={`edge-${n.id}`}>
                {bothAllocated && (
                  <line
                    x1={parent.x}
                    y1={parent.y}
                    x2={p.x}
                    y2={p.y}
                    stroke="var(--text-gold)"
                    strokeOpacity="0.26"
                    strokeWidth="6"
                    strokeLinecap="round"
                  />
                )}
                <line
                  x1={parent.x}
                  y1={parent.y}
                  x2={p.x}
                  y2={p.y}
                  stroke={
                    bothAllocated
                      ? "var(--text-gold)"
                      : parentAllocated
                        ? "var(--beneficial-teal)"
                        : "var(--border-subtle)"
                  }
                  strokeOpacity={bothAllocated ? 1 : parentAllocated ? 0.58 : 0.65}
                  strokeWidth={bothAllocated ? "2.2" : parentAllocated ? "1.9" : "1.6"}
                  strokeLinecap="round"
                />
              </g>
            );
          })}

          {nodes.flatMap((n) =>
            n.alternativeNodes.map((id) => {
              const a = positions[n.id];
              const b = positions[id];
              return b && n.id < id ? (
                <line
                  key={`alt-${n.id}-${id}`}
                  x1={a.x}
                  y1={a.y}
                  x2={b.x}
                  y2={b.y}
                  stroke="var(--text-danger)"
                  strokeOpacity="0.72"
                  strokeWidth="1.4"
                  strokeDasharray="5 4"
                />
              ) : null;
            })
          )}

          {nodes.map((n) => {
            const p = positions[n.id];
            const on = allocated.has(n.id);
            const available = canAllocateNode(n);
            const isSel = selected === n.id;
            const coreFill = on
              ? "url(#pt-node-allocated)"
              : available
                ? "url(#pt-node-available)"
                : "url(#pt-node-locked)";
            const bezelStroke = isSel
              ? "var(--text-primary)"
              : on
                ? "var(--text-gold)"
                : available
                  ? "var(--beneficial-teal)"
                  : "var(--border-strong)";
            const haloUrl = on
              ? "url(#pt-keystone-halo)"
              : available
                ? "url(#pt-available-halo)"
                : null;
            return (
              <g
                key={n.id}
                onClick={() => setSelected(n.id)}
                onDoubleClick={() => {
                  if (!busy && available) onAllocate(n.id);
                }}
                className="passive-node-hit"
              >
                <title>{n.name}</title>
                {haloUrl && (
                  <circle
                    cx={p.x}
                    cy={p.y}
                    r={n.isKeystone ? 29 : 21}
                    fill={haloUrl}
                    pointerEvents="none"
                  />
                )}
                {isSel && (
                  <circle
                    cx={p.x}
                    cy={p.y}
                    r={n.isKeystone ? 24 : 18.5}
                    fill="none"
                    stroke="var(--text-gold)"
                    strokeWidth="1.8"
                    strokeDasharray="3 2"
                  />
                )}
                {n.isKeystone ? (
                  <>
                    <polygon
                      points={`${p.x},${p.y - 18.5} ${p.x + 18.5},${p.y} ${p.x},${p.y + 18.5} ${p.x - 18.5},${p.y}`}
                      fill="var(--bg-void)"
                      stroke={bezelStroke}
                      strokeWidth="1.8"
                    />
                    <polygon
                      points={`${p.x},${p.y - 12.5} ${p.x + 12.5},${p.y} ${p.x},${p.y + 12.5} ${p.x - 12.5},${p.y}`}
                      fill={coreFill}
                      stroke={on ? "var(--interactable-gold)" : available ? "var(--border-gold)" : "var(--border-subtle)"}
                      strokeWidth="1.2"
                    />
                  </>
                ) : (
                  <>
                    <circle
                      cx={p.x}
                      cy={p.y}
                      r="13.5"
                      fill="var(--bg-void)"
                      stroke={bezelStroke}
                      strokeWidth="1.6"
                    />
                    <circle
                      cx={p.x}
                      cy={p.y}
                      r="9.5"
                      fill={coreFill}
                      stroke={on ? "var(--interactable-gold)" : available ? "var(--border-gold)" : "var(--border-subtle)"}
                      strokeWidth="1"
                    />
                  </>
                )}
                <text
                  x={p.x}
                  y={p.y + (n.isKeystone ? 30 : 25)}
                  textAnchor="middle"
                  fontSize="9.5"
                  fontWeight={on || n.isKeystone ? "600" : "500"}
                  fill={on ? "var(--text-gold)" : "var(--text-secondary)"}
                  paintOrder="stroke"
                  stroke="var(--bg-void)"
                  strokeWidth="3"
                  strokeLinejoin="round"
                >
                  {n.name.length > 16 ? `${n.name.slice(0, 15)}...` : n.name}
                </text>
              </g>
            );
          })}
        </g>
      </svg>

      <div className="char-tree-inspector">
        {selectedNode ? (
          <>
            <div className="drawer-section-head">
              <div className="inline-icon-row wrap">
                <strong>{selectedNode.name}</strong>
                {selectedNode.isKeystone && (
                  <span className="char-status-pill keystone">
                    <Sparkles size={11} aria-hidden="true" />
                    {t(lang, "keystoneBadge")}
                  </span>
                )}
              </div>
              <span className="badge">{selectedNode.branch}</span>
            </div>
            <div className="muted small-label">{selectedNode.description}</div>
            <div className="drawer-section-head">
              <div className="inline-icon-row wrap">
                {allocated.has(selectedNode.id) ? (
                  <span className="char-status-pill ok">{t(lang, "allocated")}</span>
                ) : selectedBlockReason ? (
                  <span className="char-status-pill warn">{selectedBlockReason}</span>
                ) : (
                  <span className="char-status-pill ok">{t(lang, "legendAvailable")}</span>
                )}
              </div>
              <button
                className="btn btn-primary btn-sm"
                type="button"
                disabled={busy || selectedBlockReason !== null}
                title={selectedBlockReason ?? t(lang, "allocate")}
                onClick={() => onAllocate(selectedNode.id)}
              >
                {allocated.has(selectedNode.id) ? t(lang, "allocated") : t(lang, "allocate")}
              </button>
            </div>
          </>
        ) : (
          <span className="muted small-label">{t(lang, "selectNodeHint")}</span>
        )}
      </div>
    </section>
  );
}

export function FishboneTreeGraph({
  nodes,
  ranks,
  busy,
  onRankUp,
  onRefund,
  catalog,
  lang = "en",
}: {
  nodes: Fishbone[];
  ranks: Record<string, number>;
  busy: boolean;
  onRankUp: (id: string) => void;
  onRefund: (id: string) => void;
  catalog?: CatalogResponse | null;
  lang?: UiLang;
}) {
  const cores = useMemo(() => [...new Set(nodes.map((n) => n.coreSkillId))], [nodes]);
  const [core, setCore] = useState(cores[0] ?? "");
  const activeCore = cores.includes(core) ? core : cores[0];
  const visible = useMemo(
    () =>
      nodes
        .filter((n) => n.coreSkillId === activeCore)
        .sort((a, b) => a.columnIndex - b.columnIndex || a.lane.localeCompare(b.lane)),
    [activeCore, nodes]
  );

  const laneLabel = (lane: "UpperBranch" | "CenterTrunk" | "LowerBranch") => {
    if (lane === "UpperBranch") return t(lang, "upperBranch");
    if (lane === "CenterTrunk") return t(lang, "centerTrunk");
    return t(lang, "lowerBranch");
  };

  return (
    <section className="tree-section">
      <div className="filter-pills">
        {cores.map((id) => {
          const coreNodes = nodes.filter((n) => n.coreSkillId === id);
          const curRank = coreNodes.reduce((sum, n) => sum + (ranks[n.id] ?? 0), 0);
          const maxRank = coreNodes.reduce((sum, n) => sum + n.maxRank, 0);
          return (
            <button
              type="button"
              className={`filter-pill char-fishbone-core-pill ${id === activeCore ? "active" : ""}`}
              key={id}
              onClick={() => setCore(id)}
            >
              <img src={getImageUrlForAsset("skill", id)} alt="" className="inline-currency-icon" />
              <span>{getSkillDisplayName(id, catalog)}</span>
              <span className="char-fishbone-rank-badge">{curRank}/{maxRank}</span>
            </button>
          );
        })}
      </div>

      <div className="fishbone-lanes">
        {(["UpperBranch", "CenterTrunk", "LowerBranch"] as const).map((lane) => {
          const laneNodes = visible.filter((n) => n.lane === lane);
          if (laneNodes.length === 0) return null;
          return (
            <div key={lane} className="fishbone-lane-row">
              <div className="fishbone-lane-label">{laneLabel(lane)}</div>
              <div className="fishbone-lane-cards">
                {laneNodes.map((n) => {
                  const rank = ranks[n.id] ?? 0;
                  const parentMissing = Boolean(n.parentNodeId && (ranks[n.parentNodeId] ?? 0) <= 0);
                  const exclusiveTaken = Boolean(n.exclusiveWithNodeId && (ranks[n.exclusiveWithNodeId] ?? 0) > 0);
                  const rankUpReason =
                    rank >= n.maxRank
                      ? t(lang, "maxRankReached")
                      : exclusiveTaken
                        ? t(lang, "exclusiveBlocked")
                        : parentMissing
                          ? t(lang, "prereqRequired")
                          : null;
                  const refundReason = rank <= 0 ? t(lang, "noRanksToRefund") : null;
                  const pipCount = Math.min(n.maxRank, 8);
                  return (
                    <article key={n.id} className={`node-card fishbone-card ${rank > 0 ? "allocated" : ""}`}>
                      <div className="char-fishbone-card-head">
                        <strong className="small-label">{n.name}</strong>
                        <span className="badge tabular">{rank}/{n.maxRank}</span>
                      </div>

                      <div className="char-fishbone-pips" aria-hidden="true">
                        {Array.from({ length: pipCount }).map((_, idx) => (
                          <span
                            key={idx}
                            className={`char-fishbone-pip ${idx < rank ? "filled" : ""}`}
                          />
                        ))}
                      </div>

                      <div className="muted tiny-label">{n.description}</div>

                      {(parentMissing || exclusiveTaken) && (
                        <div className="char-fishbone-meta">
                          {exclusiveTaken && (
                            <span className="char-status-pill warn">{t(lang, "exclusiveBlocked")}</span>
                          )}
                          {!exclusiveTaken && parentMissing && (
                            <span className="char-status-pill">{t(lang, "prereqRequired")}</span>
                          )}
                        </div>
                      )}

                      <div className="fishbone-actions">
                        <button
                          className="btn btn-primary btn-sm"
                          type="button"
                          disabled={busy || rankUpReason !== null}
                          title={rankUpReason ?? t(lang, "rankUp")}
                          onClick={() => onRankUp(n.id)}
                        >
                          {t(lang, "rankUp")}
                        </button>
                        <button
                          className="btn btn-sm"
                          type="button"
                          disabled={busy || refundReason !== null}
                          title={refundReason ?? t(lang, "refund")}
                          onClick={() => onRefund(n.id)}
                        >
                          {t(lang, "refund")}
                        </button>
                      </div>
                    </article>
                  );
                })}
              </div>
            </div>
          );
        })}
      </div>
    </section>
  );
}

export function SkillBarCustomizer({
  instanceId,
  build,
  catalog,
  busy,
  onBuildUpdated,
  onError,
  lang = "en",
}: {
  instanceId: string;
  build: InventoryAndBuildSnapshot;
  catalog: CatalogResponse;
  busy: boolean;
  onBuildUpdated: (build: InventoryAndBuildSnapshot, toast: string) => void;
  onError: (message: string) => void;
  lang?: UiLang;
}) {
  const [drafts, setDrafts] = useState<Record<number, { skill: string; supports: string[] }>>({});
  const update = (slot: number, value: { skill: string; supports: string[] }) =>
    setDrafts((d) => ({ ...d, [slot]: value }));

  return (
    <div className="skill-customizer-grid">
      {SLOTS_8.map((slot) => {
        const saved = build.skillBar.find((s) => s.slotIndex === slot);
        const draft = drafts[slot] ?? { skill: saved?.skillId ?? "", supports: saved?.supportIds ?? [] };
        const selectedSkillDef = catalog.skills.find((s) => s.id === draft.skill);
        const isDirty =
          draft.skill !== (saved?.skillId ?? "") ||
          !sameStringSet(draft.supports, saved?.supportIds ?? []);
        const canSave = Boolean(draft.skill) && isDirty && !busy;
        const saveDisabledTitle = !draft.skill
          ? t(lang, "noSkillEquipped")
          : !isDirty
            ? t(lang, "saveUpToDate")
            : t(lang, "saveSlot");

        return (
          <article className={`char-skill-card ${isDirty ? "unsaved" : ""}`} key={slot}>
            <div className="char-skill-head">
              <span className="char-skill-slot-pill">{slot}</span>
              <div className="char-skill-icon-wrap">
                {draft.skill ? (
                  <img
                    src={getImageUrlForAsset("skill", draft.skill)}
                    alt={selectedSkillDef?.name ?? draft.skill}
                    className="char-skill-icon"
                  />
                ) : (
                  <span className="tiny-label muted">-</span>
                )}
              </div>
              <select
                className="input skill-select"
                value={draft.skill}
                disabled={busy}
                aria-label={`Skill slot ${slot}`}
                onChange={(e) => {
                  const nextSkillId = e.target.value;
                  const nextSkill = catalog.skills.find((s) => s.id === nextSkillId);
                  const validSupports = draft.supports.filter((supId) => {
                    const sup = catalog.supports.find((x) => x.id === supId);
                    return sup ? isSupportCompatibleWithSkill(nextSkill, sup).compatible : false;
                  });
                  update(slot, { skill: nextSkillId, supports: validSupports });
                }}
              >
                <option value="">{t(lang, "chooseSkill")}</option>
                {catalog.skills
                  .filter((s) => build.unlockedSkillIds.includes(s.id))
                  .map((s) => (
                    <option key={s.id} value={s.id}>{s.name}</option>
                  ))}
              </select>
              {isDirty && (
                <span className="char-unsaved-dot" title={t(lang, "unsavedChanges")} aria-label={t(lang, "unsavedChanges")} />
              )}
              <button
                className="btn btn-primary btn-sm"
                type="button"
                disabled={!canSave}
                title={saveDisabledTitle}
                onClick={() =>
                  void api
                    .assignSkillSlot(instanceId, slot, draft.skill, draft.supports)
                    .then((r) => onBuildUpdated(r.build, r.message))
                    .catch((e: unknown) => onError(e instanceof Error ? e.message : "Unable to save skill slot."))
                }
              >
                {t(lang, "saveSlot")}
              </button>
            </div>

            {selectedSkillDef && (
              <div className="char-skill-meta-row">
                <span className="char-skill-dmg-pill">
                  {getDamageTypeLabel(selectedSkillDef.damageType, lang)}
                </span>
                <span className="char-skill-stat">
                  <span className="muted">{t(lang, "costLabel")}:</span>
                  <strong>{saved?.skillId === draft.skill ? saved.manaCost : selectedSkillDef.resourceCost}</strong>
                </span>
                <span className="char-skill-stat">
                  <span className="muted">{t(lang, "cooldownLabel")}:</span>
                  <strong>{(saved?.skillId === draft.skill ? saved.cooldownSeconds : selectedSkillDef.cooldown).toFixed(1)}s</strong>
                </span>
                {saved?.skillId === draft.skill && (
                  <span className="char-skill-stat">
                    <span className="muted">DPS:</span>
                    <strong>{Math.round(saved.estimatedDps)}</strong>
                  </span>
                )}
              </div>
            )}

            <div className="char-skill-links-head">
              <span>{t(lang, "linksLabel")}</span>
              <span className="tabular">{draft.supports.length}/3</span>
            </div>

            <div className="support-chip-grid">
              {catalog.supports
                .filter((s) => build.unlockedSupportIds.includes(s.id))
                .map((sup) => {
                  const checked = draft.supports.includes(sup.id);
                  const compat = isSupportCompatibleWithSkill(selectedSkillDef, sup);
                  const disabled = busy || (!checked && (draft.supports.length >= 3 || !compat.compatible));
                  return (
                    <button
                      key={sup.id}
                      type="button"
                      disabled={disabled}
                      title={compat.compatible ? sup.name : compat.reason}
                      className={`support-toggle-btn ${checked ? "active" : ""} ${!compat.compatible ? "incompatible" : ""}`}
                      onClick={() =>
                        update(slot, {
                          ...draft,
                          supports: checked
                            ? draft.supports.filter((id) => id !== sup.id)
                            : [...draft.supports, sup.id],
                        })
                      }
                    >
                      <img src={getSupportUrl(sup.id)} alt="" className="support-mini-icon" />
                      <span>{sup.name}</span>
                    </button>
                  );
                })}
            </div>
          </article>
        );
      })}
    </div>
  );
}

import { useMemo, useRef, useState } from "react";
import { api } from "../api/client";
import type { CatalogResponse, InventoryAndBuildSnapshot } from "../api/types";
import { getImageUrlForAsset, getSupportUrl } from "../game/assetLoader";
import {
  getSkillDisplayName,
  isSupportCompatibleWithSkill,
} from "../game/displayNames";
import { t, type UiLang } from "../i18n/uiText";

type Passive = CatalogResponse["passiveNodes"][number];
type Fishbone = CatalogResponse["fishboneNodes"][number];

const SLOTS_8 = [1, 2, 3, 4, 5, 6, 7, 8] as const;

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

  const positions = useMemo(() => {
    const branchIds = [...new Set(nodes.map((n) => n.branch))];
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
  }, [nodes]);

  const clampPan = (x: number, y: number) => ({
    x: Math.max(-420, Math.min(420, x)),
    y: Math.max(-280, Math.min(280, y)),
  });

  const canAllocateNode = (node: Passive): boolean => {
    if (allocated.has(node.id) || unspentPoints < 1) return false;
    if (node.prerequisiteNodeId && !allocated.has(node.prerequisiteNodeId)) return false;
    if (node.alternativeNodes.some((altId) => allocated.has(altId))) return false;
    return true;
  };

  const selectedNode = nodes.find((n) => n.id === selected);

  return (
    <section className="tree-section">
      <div className="tree-toolbar">
        <button className="btn btn-sm" type="button" onClick={() => setZoom((z) => Math.max(0.5, z - 0.15))}>-</button>
        <button className="btn btn-sm" type="button" onClick={() => setZoom((z) => Math.min(2, z + 0.15))}>+</button>
        <button
          className="btn btn-sm"
          type="button"
          onClick={() => {
            setZoom(1);
            setPan({ x: 30, y: 30 });
          }}
        >
          Reset
        </button>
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
            setPan(clampPan(drag.current.px + e.clientX - drag.current.x, drag.current.py + e.clientY - drag.current.y));
          }
        }}
        onPointerUp={() => {
          drag.current = null;
        }}
      >
        <g transform={`translate(${pan.x} ${pan.y}) scale(${zoom})`}>
          {nodes.map((n) => {
            const p = positions[n.id];
            const parent = positions[n.prerequisiteNodeId];
            return parent ? (
              <line
                key={`edge-${n.id}`}
                x1={parent.x}
                y1={parent.y}
                x2={p.x}
                y2={p.y}
                stroke={
                  allocated.has(n.id) && allocated.has(n.prerequisiteNodeId)
                    ? "var(--border-gold)"
                    : "var(--border-subtle)"
                }
                strokeWidth="2"
              />
            ) : null;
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
            const fill = on ? "var(--border-gold)" : available ? "var(--bg-header)" : "var(--bg-surface)";
            const stroke = isSel
              ? "var(--text-primary)"
              : on
                ? "var(--border-gold)"
                : available
                  ? "var(--beneficial-teal)"
                  : "var(--border-subtle)";
            return (
              <g key={n.id} onClick={() => setSelected(n.id)} className="passive-node-hit">
                <title>{n.name}</title>
                {isSel && <circle cx={p.x} cy={p.y} r="19" fill="none" stroke="var(--text-gold)" strokeWidth="2" strokeDasharray="3 2" />}
                {n.isKeystone ? (
                  <polygon
                    points={`${p.x},${p.y - 15} ${p.x + 15},${p.y} ${p.x},${p.y + 15} ${p.x - 15},${p.y}`}
                    fill={fill}
                    stroke={stroke}
                    strokeWidth="2"
                  />
                ) : (
                  <circle cx={p.x} cy={p.y} r="11" fill={fill} stroke={stroke} strokeWidth="2" />
                )}
                <text x={p.x} y={p.y + 24} textAnchor="middle" fontSize="9" fill={on ? "var(--text-gold)" : "var(--text-secondary)"}>
                  {n.name.length > 16 ? `${n.name.slice(0, 15)}...` : n.name}
                </text>
              </g>
            );
          })}
        </g>
      </svg>
      <div className="panel tree-inspector">
        {selectedNode ? (
          <>
            <div className="drawer-section-head">
              <strong>{selectedNode.name}</strong>
              <span className="badge">{selectedNode.branch}</span>
            </div>
            <div className="muted small-label">{selectedNode.description}</div>
            <div>
              <button
                className="btn btn-primary btn-sm"
                type="button"
                disabled={busy || !canAllocateNode(selectedNode)}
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

  return (
    <section className="tree-section">
      <div className="filter-pills">
        {cores.map((id) => (
          <button
            type="button"
            className={`filter-pill ${id === activeCore ? "active" : ""}`}
            key={id}
            onClick={() => setCore(id)}
          >
            <img src={getImageUrlForAsset("skill", id)} alt="" className="inline-currency-icon" />
            <span>{getSkillDisplayName(id, catalog)}</span>
          </button>
        ))}
      </div>
      <div className="fishbone-lanes">
        {(["UpperBranch", "CenterTrunk", "LowerBranch"] as const).map((lane) => {
          const laneNodes = visible.filter((n) => n.lane === lane);
          if (laneNodes.length === 0) return null;
          return (
            <div key={lane} className="fishbone-lane-row">
              <div className="fishbone-lane-label">{lane.replace(/([A-Z])/g, " $1").trim()}</div>
              <div className="fishbone-lane-cards">
                {laneNodes.map((n) => {
                  const rank = ranks[n.id] ?? 0;
                  return (
                    <article key={n.id} className={`node-card fishbone-card ${rank > 0 ? "allocated" : ""}`}>
                      <div className="drawer-section-head">
                        <strong className="small-label">{n.name}</strong>
                        <span className="badge tabular">{rank}/{n.maxRank}</span>
                      </div>
                      <div className="muted tiny-label">{n.description}</div>
                      <div className="fishbone-actions">
                        <button
                          className="btn btn-primary btn-sm"
                          type="button"
                          disabled={busy || rank >= n.maxRank}
                          onClick={() => onRankUp(n.id)}
                        >
                          {t(lang, "rankUp")}
                        </button>
                        <button
                          className="btn btn-sm"
                          type="button"
                          disabled={busy || rank <= 0}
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
        return (
          <article className="node-card skill-customizer-card" key={slot}>
            <div className="drawer-section-head">
              <strong className="small-label">Slot {slot}</strong>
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
              <button
                className="btn btn-primary btn-sm"
                type="button"
                disabled={busy || !draft.skill}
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

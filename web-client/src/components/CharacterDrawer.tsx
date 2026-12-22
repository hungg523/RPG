import { useState } from "react";
import { X, Plus, Activity, GitBranch, Network, Swords, ScrollText } from "lucide-react";
import { api, ApiError } from "../api/client";
import type { CatalogResponse, InventoryAndBuildSnapshot } from "../api/types";
import { FishboneTreeGraph, PassiveTreeGraph, SkillBarCustomizer } from "./SkillTreeGraph";
import { t, type UiLang } from "../i18n/uiText";

interface Props {
  instanceId: string;
  build: InventoryAndBuildSnapshot;
  catalog: CatalogResponse | null;
  onBuildUpdated: (build: InventoryAndBuildSnapshot, toast: string) => void;
  onClose: () => void;
  lang?: UiLang;
  initialTab?: "stats" | "passives" | "fishbone" | "skills" | "quests";
}

export function CharacterDrawer({ instanceId, build, catalog, onBuildUpdated, onClose, lang = "en", initialTab = "stats" }: Props) {
  const [tab, setTab] = useState<"stats" | "passives" | "fishbone" | "skills" | "quests">(initialTab);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function run(fn: () => Promise<{ message: string; build: InventoryAndBuildSnapshot }>) {
    setBusy(true);
    setError(null);
    try {
      const res = await fn();
      onBuildUpdated(res.build, res.message);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Action failed.");
    } finally {
      setBusy(false);
    }
  }

  const d = build.derivedStats;
  const tabs = [
    { id: "stats" as const, icon: Activity, label: t(lang, "stats") },
    { id: "passives" as const, icon: GitBranch, label: t(lang, "passives") },
    { id: "fishbone" as const, icon: Network, label: t(lang, "fishbone") },
    { id: "skills" as const, icon: Swords, label: t(lang, "skills") },
    { id: "quests" as const, icon: ScrollText, label: "Quests" },
  ];

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <div className="drawer-panel" onClick={(e) => e.stopPropagation()}>
        <div className="drawer-header">
          <h2>{build.characterName}</h2>
          <button type="button" className="btn btn-icon" onClick={onClose} aria-label={t(lang, "close")}>
            <X size={16} />
          </button>
        </div>

        <div className="drawer-body">
          <div className="hero-summary-banner">
            <div>
              <div style={{ fontWeight: 700, color: "var(--text-gold)" }}>
                Lv.{build.level} {build.archetype}
              </div>
              <div className="drawer-section-head" style={{ marginTop: 4 }}>
                <span className="badge">
                  {t(lang, "unspent")} ATTR {build.unspentAttributePoints}
                </span>
                <span className="badge">
                  {t(lang, "unspent")} PASSIVE {build.unspentPassivePoints}
                </span>
              </div>
            </div>
            <div className="tabular" style={{ display: "flex", gap: 12, fontSize: 11, color: "var(--text-secondary)" }}>
              <span>HP {d.maxHealth.toFixed(0)}</span>
              <span>AR {d.armour}</span>
              <span>CRIT {d.critChance.toFixed(1)}%</span>
            </div>
          </div>

          <div className="drawer-tabs" role="tablist">
            {tabs.map(({ id, icon: Icon, label }) => (
              <button
                key={id}
                type="button"
                role="tab"
                aria-selected={tab === id}
                className={`drawer-tab ${tab === id ? "active" : ""}`}
                onClick={() => setTab(id)}
              >
                <Icon size={14} />
                {label}
              </button>
            ))}
          </div>

          {error && <div className="error-banner" role="alert">{error}</div>}

          {tab === "stats" && (
            <>
              <div className="field-label">
                Attributes ({t(lang, "unspent")}: {build.unspentAttributePoints})
              </div>
              <div className="stat-grid tabular">
                {(["str", "dex", "int"] as const).map((attr) => {
                  const label = attr === "str" ? "Strength" : attr === "dex" ? "Dexterity" : "Intelligence";
                  const val = attr === "str" ? d.strength : attr === "dex" ? d.dexterity : d.intelligence;
                  return (
                    <div key={attr} className="stat-cell" style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                      <div>
                        <div className="label">{label}</div>
                        <div className="value">{val}</div>
                      </div>
                      <button
                        type="button"
                        className="btn btn-icon"
                        disabled={busy || build.unspentAttributePoints <= 0}
                        aria-label={`Allocate ${label}`}
                        onClick={() => void run(() => api.allocateAttribute(instanceId, attr, 1))}
                      >
                        <Plus size={13} />
                      </button>
                    </div>
                  );
                })}
              </div>

              <div className="field-label">{t(lang, "vitalsCombat")}</div>
              <div className="stat-grid tabular">
                <div className="stat-cell"><div className="label">Max HP</div><div className="value">{d.maxHealth.toFixed(0)}</div></div>
                <div className="stat-cell"><div className="label">Max Mana</div><div className="value">{d.maxMana.toFixed(0)}</div></div>
                <div className="stat-cell"><div className="label">Energy Shield</div><div className="value">{d.maxEnergyShield.toFixed(0)}</div></div>
                <div className="stat-cell"><div className="label">Accuracy</div><div className="value">{d.accuracy.toFixed(0)}</div></div>
                <div className="stat-cell"><div className="label">Evasion</div><div className="value">{d.evasion.toFixed(0)}</div></div>
                <div className="stat-cell"><div className="label">Armour</div><div className="value">{d.armour}</div></div>
                <div className="stat-cell"><div className="label">Crit Chance</div><div className="value">{d.critChance.toFixed(1)}%</div></div>
                <div className="stat-cell"><div className="label">Crit Mult</div><div className="value">{(d.critMultiplier * 100).toFixed(0)}%</div></div>
                <div className="stat-cell"><div className="label">Block</div><div className="value">{d.blockChance.toFixed(1)}%</div></div>
              </div>

              <div className="field-label">{t(lang, "resistances")}</div>
              <div className="stat-grid tabular">
                {Object.entries(d.resistances).map(([k, v]) => (
                  <div className="res-bar-cell" key={k}>
                    <div className="drawer-section-head">
                      <span className="label">{k}</span>
                      <span className="value">{v.toFixed(0)}%</span>
                    </div>
                    <div className="res-bar-track">
                      <div
                        className="res-bar-fill"
                        style={{ width: `${Math.max(0, Math.min(100, (v / 75) * 100))}%` }}
                      />
                    </div>
                  </div>
                ))}
              </div>
            </>
          )}

          {tab === "passives" && (
            catalog && <PassiveTreeGraph nodes={catalog.passiveNodes} allocatedIds={build.allocatedPassiveIds} unspentPoints={build.unspentPassivePoints} busy={busy} onAllocate={(id) => void run(() => api.allocatePassive(instanceId, id))} />
          )}

          {tab === "fishbone" && (
            catalog && <FishboneTreeGraph nodes={catalog.fishboneNodes} ranks={build.fishboneNodeRanks} busy={busy} onRankUp={(id) => void run(() => api.allocateFishbone(instanceId, id))} onRefund={(id) => void run(() => api.refundFishbone(instanceId, id))} />
          )}
          {tab === "skills" && catalog && <SkillBarCustomizer instanceId={instanceId} build={build} catalog={catalog} busy={busy} onBuildUpdated={(updated, toast) => onBuildUpdated(updated, toast)} onError={setError} />}
          {tab === "quests" && (
            <section style={{ display: "flex", flexDirection: "column", gap: 8 }}>
              <div className="field-label" style={{ margin: 0 }}>Quest Journal</div>
              {(!build.quests || build.quests.length === 0) ? (
                <div className="muted">No quests available yet.</div>
              ) : (
                <div className="node-list">
                  {build.quests.map((q) => (
                    <div key={q.id} className="node-card" style={{ flexDirection: "column", alignItems: "stretch", gap: 6 }}>
                      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8 }}>
                        <strong style={{ fontSize: 12, color: q.status === "Completed" ? "var(--text-secondary)" : "var(--text-gold)" }}>
                          {q.title}
                        </strong>
                        <span className="badge">{q.status}</span>
                      </div>
                      <div className="muted" style={{ fontSize: 11 }}>{q.summary}</div>
                      {q.objectives.map((obj) => (
                        <div key={obj.id} className="tabular" style={{ display: "flex", justifyContent: "space-between", fontSize: 11 }}>
                          <span>{obj.optional ? "[Optional] " : ""}{obj.description}</span>
                          <span style={{ color: obj.completed ? "var(--text-gold)" : "var(--text-secondary)" }}>
                            {obj.currentCount}/{obj.requiredCount}
                          </span>
                        </div>
                      ))}
                      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", fontSize: 10 }}>
                        <span className="muted tabular">Reward: +{q.rewardXp} XP{q.rewardFlameDust > 0 ? ` · ${q.rewardFlameDust} Dust` : ""}</span>
                        {q.status === "Available" && !q.giverNpcId && (
                          <button type="button" className="btn btn-primary" disabled={busy} onClick={() => void run(() => api.acceptQuest(instanceId, q.id))}>Accept</button>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </section>
          )}
        </div>
      </div>
    </div>
  );
}

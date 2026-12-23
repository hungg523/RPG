import { useEffect, useRef, useState } from "react";
import { Activity, BookOpen, GitBranch, Network, Plus, ScrollText, Swords, X } from "lucide-react";
import { api, ApiError } from "../api/client";
import type { CatalogResponse, InventoryAndBuildSnapshot } from "../api/types";
import { formatReadableId, getArchetypeLabel, getDamageTypeLabel, getQuestStatusLabel } from "../game/displayNames";
import { useDialogA11y } from "../hooks/useDialogA11y";
import { t, type UiLang } from "../i18n/uiText";
import { BestiaryCodexPanel } from "./BestiaryCodexPanel";
import { FishboneTreeGraph, PassiveTreeGraph, SkillBarCustomizer } from "./SkillTreeGraph";

interface Props {
  instanceId: string;
  build: InventoryAndBuildSnapshot;
  catalog: CatalogResponse | null;
  onBuildUpdated: (build: InventoryAndBuildSnapshot, toast: string) => void;
  onClose: () => void;
  lang?: UiLang;
  initialTab?: "stats" | "passives" | "fishbone" | "skills" | "quests" | "codex";
}

const PLAYER_RESISTANCE_CAP = 50;

export function CharacterDrawer({
  instanceId,
  build,
  catalog,
  onBuildUpdated,
  onClose,
  lang = "en",
  initialTab = "stats",
}: Props) {
  const [tab, setTab] = useState<"stats" | "passives" | "fishbone" | "skills" | "quests" | "codex">(initialTab);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const panelRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    setTab(initialTab);
  }, [initialTab]);

  useDialogA11y(panelRef, onClose);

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
    { id: "quests" as const, icon: ScrollText, label: t(lang, "questsTab") },
    { id: "codex" as const, icon: BookOpen, label: t(lang, "codexTab") },
  ];

  const loreList = build.unlockedLoreIds ?? [];
  const achList = build.unlockedAchievementIds ?? [];

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <div
        ref={panelRef}
        className="drawer-panel char-drawer-panel"
        role="dialog"
        aria-modal="true"
        aria-label={build.characterName}
        onClick={(e) => e.stopPropagation()}
      >
        <div className="drawer-header">
          <h2>{build.characterName}</h2>
          <button type="button" className="btn btn-icon" onClick={onClose} aria-label={t(lang, "close")}>
            <X size={16} />
          </button>
        </div>

        <div className="drawer-body">
          <div className="hero-summary-banner">
            <div>
              <div className="hero-banner-title">
                Lv.{build.level} {getArchetypeLabel(build.archetype, lang)}
              </div>
              <div className="drawer-section-head hero-banner-badges">
                <span className="badge">{t(lang, "unspent")} ATTR {build.unspentAttributePoints}</span>
                <span className="badge">{t(lang, "unspent")} PASSIVE {build.unspentPassivePoints}</span>
              </div>
            </div>
            <div className="hero-banner-vitals tabular">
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
                {t(lang, "attributesLabel")} ({t(lang, "unspent")}: {build.unspentAttributePoints})
              </div>
              <div className="stat-grid tabular">
                {(["str", "dex", "int"] as const).map((attr) => {
                  const label = attr === "str" ? "Strength" : attr === "dex" ? "Dexterity" : "Intelligence";
                  const val = attr === "str" ? d.strength : attr === "dex" ? d.dexterity : d.intelligence;
                  return (
                    <div key={attr} className="stat-cell attr-cell">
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

              <div className="field-label">
                {t(lang, "resistances")} (Cap {PLAYER_RESISTANCE_CAP}%)
              </div>
              <div className="stat-grid tabular">
                {Object.entries(d.resistances).map(([k, v]) => {
                  const isNeg = v < 0;
                  const fillRatio = Math.max(0, Math.min(1, Math.abs(v) / PLAYER_RESISTANCE_CAP));
                  return (
                    <div className="res-bar-cell" key={k}>
                      <div className="drawer-section-head">
                        <span className="label">{getDamageTypeLabel(k, lang)}</span>
                        <span className={`value ${isNeg ? "res-negative" : v >= PLAYER_RESISTANCE_CAP ? "res-capped" : ""}`}>
                          {v.toFixed(0)}%
                        </span>
                      </div>
                      <div className="res-bar-track">
                        <div
                          className={`res-bar-fill ${isNeg ? "negative" : ""}`}
                          style={{ transform: `scaleX(${fillRatio})` }}
                        />
                      </div>
                    </div>
                  );
                })}
              </div>
            </>
          )}

          {tab === "passives" && catalog && (
            <PassiveTreeGraph
              lang={lang}
              nodes={catalog.passiveNodes}
              allocatedIds={build.allocatedPassiveIds}
              unspentPoints={build.unspentPassivePoints}
              busy={busy}
              onAllocate={(id) => void run(() => api.allocatePassive(instanceId, id))}
            />
          )}

          {tab === "fishbone" && catalog && (
            <FishboneTreeGraph
              lang={lang}
              catalog={catalog}
              nodes={catalog.fishboneNodes}
              ranks={build.fishboneNodeRanks}
              busy={busy}
              onRankUp={(id) => void run(() => api.allocateFishbone(instanceId, id))}
              onRefund={(id) => void run(() => api.refundFishbone(instanceId, id))}
            />
          )}

          {tab === "skills" && catalog && (
            <SkillBarCustomizer
              lang={lang}
              instanceId={instanceId}
              build={build}
              catalog={catalog}
              busy={busy}
              onBuildUpdated={onBuildUpdated}
              onError={setError}
            />
          )}

          {tab === "codex" && (
            <BestiaryCodexPanel lang={lang} build={build} catalog={catalog} />
          )}

          {tab === "quests" && (
            <section className="satchel-section">
              <div className="field-label no-margin">{t(lang, "questJournal")}</div>
              {(!build.quests || build.quests.length === 0) ? (
                <div className="muted empty-copy">{t(lang, "noQuestsYet")}</div>
              ) : (
                <div className="node-list">
                  {build.quests.map((q) => (
                    <div key={q.id} className="node-card quest-card">
                      <div className="drawer-section-head">
                        <strong className={`quest-title ${q.status === "Completed" ? "completed" : ""}`}>
                          {q.title}
                        </strong>
                        <span className="badge">{getQuestStatusLabel(q.status, lang)}</span>
                      </div>
                      <div className="muted small-label">{q.summary}</div>
                      {q.objectives.map((obj) => (
                        <div key={obj.id} className="quest-obj-row tabular">
                          <span>{obj.optional ? `[${t(lang, "optionalTag")}] ` : ""}{obj.description}</span>
                          <span className={obj.completed ? "quest-obj-done" : "muted"}>
                            {obj.currentCount}/{obj.requiredCount}
                          </span>
                        </div>
                      ))}
                      <div className="drawer-section-head tiny-label">
                        <span className="muted tabular">
                          {t(lang, "rewardLabel")}: +{q.rewardXp} XP{q.rewardFlameDust > 0 ? ` - ${q.rewardFlameDust} Dust` : ""}
                        </span>
                        {q.status === "Available" && !q.giverNpcId && (
                          <button type="button" className="btn btn-sm btn-primary" disabled={busy} onClick={() => void run(() => api.acceptQuest(instanceId, q.id))}>
                            {t(lang, "accept")}
                          </button>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              )}

              {loreList.length > 0 && (
                <div className="satchel-section">
                  <div className="field-label no-margin">{t(lang, "loreLabel")} ({loreList.length})</div>
                  <div className="filter-pills">
                    {loreList.map((id) => (
                      <span key={id} className="badge">{formatReadableId(id)}</span>
                    ))}
                  </div>
                </div>
              )}

              {achList.length > 0 && (
                <div className="satchel-section">
                  <div className="field-label no-margin">{t(lang, "achievementsLabel")} ({achList.length})</div>
                  <div className="filter-pills">
                    {achList.map((id) => (
                      <span key={id} className="badge">{formatReadableId(id)}</span>
                    ))}
                  </div>
                </div>
              )}
            </section>
          )}
        </div>
      </div>
    </div>
  );
}

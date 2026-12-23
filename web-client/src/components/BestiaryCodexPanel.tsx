import { useMemo, useState } from "react";
import { Award, BookOpen, CheckCircle2, Lock, Skull } from "lucide-react";
import type { CatalogResponse, InventoryAndBuildSnapshot } from "../api/types";
import { getImageUrlForAsset, getPortraitUrl } from "../game/assetLoader";
import { t, tServer, type UiLang } from "../i18n/uiText";

type CodexTab = "bestiary" | "lore" | "achievements";
type LoreFilter = "All" | "Area" | "Boss" | "Monster" | "Faction" | "LoreFragment";

interface Props {
  lang: UiLang;
  build: InventoryAndBuildSnapshot;
  catalog: CatalogResponse | null;
}

const LORE_FILTERS: LoreFilter[] = ["All", "Area", "Boss", "Monster", "Faction", "LoreFragment"];

export function BestiaryCodexPanel({ lang, build, catalog }: Props) {
  const [subTab, setSubTab] = useState<CodexTab>("bestiary");
  const [loreFilter, setLoreFilter] = useState<LoreFilter>("All");
  const [fallbackIds, setFallbackIds] = useState<Record<string, boolean>>({});

  const bestiaryMap = useMemo(() => {
    const map = new Map<string, NonNullable<InventoryAndBuildSnapshot["bestiaryEntries"]>[number]>();
    for (const entry of build.bestiaryEntries ?? []) {
      map.set(entry.monsterId, entry);
    }
    return map;
  }, [build.bestiaryEntries]);

  const unlockedLore = useMemo(() => new Set(build.unlockedLoreIds ?? []), [build.unlockedLoreIds]);
  const unlockedAch = useMemo(() => new Set(build.unlockedAchievementIds ?? []), [build.unlockedAchievementIds]);

  const monsters = catalog?.monsters ?? [];
  const loreEntries = useMemo(() => {
    const all = catalog?.loreEntries ?? [];
    if (loreFilter === "All") return all;
    return all.filter((l) => l.kind === loreFilter);
  }, [catalog?.loreEntries, loreFilter]);
  const achievements = catalog?.achievements ?? [];

  function intelBonusText(intelLevel: string): string {
    if (intelLevel === "Mastered") return "+5% inc / +2% more";
    if (intelLevel === "TacticsRevealed") return "+3% inc";
    return t(lang, "noBonusYet");
  }

  function nextThreshold(kills: number): number {
    if (kills < 5) return 5;
    if (kills < 20) return 20;
    return 50;
  }

  return (
    <section className="satchel-section">
      <div className="filter-pills">
        <button
          type="button"
          className={`filter-pill inline-icon-row ${subTab === "bestiary" ? "active" : ""}`}
          onClick={() => setSubTab("bestiary")}
        >
          <Skull size={13} /> {t(lang, "bestiaryTab")} ({bestiaryMap.size}/{monsters.length})
        </button>
        <button
          type="button"
          className={`filter-pill inline-icon-row ${subTab === "lore" ? "active" : ""}`}
          onClick={() => setSubTab("lore")}
        >
          <BookOpen size={13} /> {t(lang, "loreCodexTab")} ({unlockedLore.size}/{(catalog?.loreEntries ?? []).length})
        </button>
        <button
          type="button"
          className={`filter-pill inline-icon-row ${subTab === "achievements" ? "active" : ""}`}
          onClick={() => setSubTab("achievements")}
        >
          <Award size={13} /> {t(lang, "achievementsLabel")} ({unlockedAch.size}/{achievements.length})
        </button>
      </div>

      {subTab === "bestiary" && (
        <div className="codex-grid">
          {monsters.map((mon) => {
            const entry = bestiaryMap.get(mon.id);
            const kills = entry?.killCount ?? 0;
            const intel = entry?.intelLevel ?? "None";
            const target = nextThreshold(kills);
            const pct = Math.min(1, kills / target);
            const portrait = fallbackIds[mon.id]
              ? getImageUrlForAsset("combatant", mon.id)
              : getPortraitUrl(mon.id);
            const resists = Object.entries(mon.resistances ?? {}).filter(([, val]) => Math.abs(val) > 0);
            const localizedName = tServer(lang, mon.nameKey, mon.name);

            return (
              <div key={mon.id} className={`node-card codex-card ${kills > 0 ? "unlocked" : ""}`}>
                <div className="drawer-section-head">
                  <div className="inline-icon-row">
                    <img
                      src={portrait}
                      alt={localizedName}
                      className="codex-portrait"
                      onError={() => {
                        if (!fallbackIds[mon.id]) {
                          setFallbackIds((prev) => ({ ...prev, [mon.id]: true }));
                        }
                      }}
                    />
                    <div>
                      <div className="slot-item-name">{localizedName}</div>
                      <div className="tiny-label muted tabular">
                        {mon.kind} · {kills} {t(lang, "killsLabel")}
                      </div>
                    </div>
                  </div>
                  <span className={`badge ${intel !== "None" ? "codex-intel-badge" : ""}`}>{intel}</span>
                </div>

                <div className="vital-track">
                  <div className="vital-fill xp" style={{ transform: `scaleX(${pct})` }} />
                </div>
                <div className="drawer-section-head tiny-label muted tabular">
                  <span>{intelBonusText(intel)}</span>
                  <span>{Math.min(kills, target)}/{target}</span>
                </div>

                {entry?.weaknessIntelUnlocked && resists.length > 0 && (
                  <div className="filter-pills">
                    {resists.map(([dt, val]) => (
                      <span key={dt} className="target-chip resist tabular">
                        {dt} {Math.round(val)}%
                      </span>
                    ))}
                  </div>
                )}
              </div>
            );
          })}
        </div>
      )}

      {subTab === "lore" && (
        <>
          <div className="filter-pills">
            {LORE_FILTERS.map((f) => (
              <button
                key={f}
                type="button"
                className={`filter-pill ${loreFilter === f ? "active" : ""}`}
                onClick={() => setLoreFilter(f)}
              >
                {f}
              </button>
            ))}
          </div>
          <div className="node-list">
            {loreEntries.map((entry) => {
              const isUnlocked = unlockedLore.has(entry.id);
              const title = tServer(lang, entry.nameKey, entry.name);
              const body = tServer(lang, entry.bodyKey, entry.name);
              return (
                <div key={entry.id} className={`node-card codex-lore-card ${isUnlocked ? "unlocked" : "locked"}`}>
                  <div className="drawer-section-head">
                    <strong className="small-label">{isUnlocked ? title : entry.id}</strong>
                    <span className="badge inline-icon-row">
                      {isUnlocked ? <BookOpen size={11} /> : <Lock size={11} />}
                      {entry.kind}
                    </span>
                  </div>
                  {isUnlocked ? (
                    <p className="codex-lore-body small-label">{body}</p>
                  ) : (
                    <p className="tiny-label muted no-margin">
                      {t(lang, "unlockHint")}: {entry.unlockEvent} ({entry.unlockRefId})
                    </p>
                  )}
                </div>
              );
            })}
          </div>
        </>
      )}

      {subTab === "achievements" && (
        <div className="node-list">
          {achievements.map((ach) => {
            const isUnlocked = unlockedAch.has(ach.id);
            const title = tServer(lang, ach.nameKey, ach.name);
            const desc = tServer(lang, ach.descriptionKey, ach.description);
            return (
              <div key={ach.id} className={`node-card codex-lore-card ${isUnlocked ? "unlocked" : "locked"}`}>
                <div className="drawer-section-head">
                  <strong className="small-label inline-icon-row">
                    {isUnlocked ? <CheckCircle2 size={14} className="quest-obj-done" /> : <Lock size={13} className="muted" />}
                    {ach.hidden && !isUnlocked ? t(lang, "hiddenAchievement") : title}
                  </strong>
                  <span className="badge">{ach.category}</span>
                </div>
                <p className="tiny-label muted no-margin">
                  {ach.hidden && !isUnlocked ? t(lang, "discoverHint") : desc}
                </p>
              </div>
            );
          })}
        </div>
      )}
    </section>
  );
}

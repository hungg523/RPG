import { useEffect, useState } from "react";
import { ImmuneShieldIcon } from "../GameIcons";
import type { MonsterTickDto } from "../../api/types";
import { getImageUrlForAsset, getPortraitUrl } from "../../game/assetLoader";
import { t, tServer, type UiLang } from "../../i18n/uiText";

interface Props {
  lang: UiLang;
  target: MonsterTickDto | null;
}

export function TargetFrame({ lang, target }: Props) {
  const [fallbackIds, setFallbackIds] = useState<Record<string, boolean>>({});
  const activeTarget = target && target.kind !== "Boss" && target.health > 0 ? target : null;
  const targetId = activeTarget?.id ?? null;
  const pct = activeTarget && activeTarget.maxHealth > 0
    ? Math.max(0, Math.min(1, activeTarget.health / activeTarget.maxHealth))
    : 0;
  const [lagState, setLagState] = useState<{ id: string | null; ratio: number }>({ id: null, ratio: 0 });

  useEffect(() => {
    if (!targetId) {
      setLagState({ id: null, ratio: 0 });
      return;
    }
    setLagState((prev) => {
      if (prev.id !== targetId || pct >= prev.ratio) {
        return { id: targetId, ratio: pct };
      }
      return prev;
    });
    const timer = window.setTimeout(() => {
      setLagState({ id: targetId, ratio: pct });
    }, 120);
    return () => window.clearTimeout(timer);
  }, [targetId, pct]);

  if (!activeTarget) return null;

  const lagRatio = lagState.id === targetId ? Math.max(pct, lagState.ratio) : pct;
  const rarity = activeTarget.rarity ?? (activeTarget.kind === "EliteMonster" ? "Rare" : "Normal");
  const isRare = rarity === "Rare" || activeTarget.kind === "EliteMonster" || activeTarget.kind === "RareMonster";
  const isMagic = rarity === "Magic" || activeTarget.kind === "Champion";
  const rarityClass = isRare ? "rare" : isMagic ? "magic" : "normal";
  const portraitSrc = fallbackIds[activeTarget.templateId]
    ? getImageUrlForAsset("combatant", activeTarget.templateId)
    : getPortraitUrl(activeTarget.templateId);

  const resists = Object.entries(activeTarget.resistances ?? {}).filter(([, val]) => Math.abs(val) >= 5);

  return (
    <div className={`target-frame panel ${rarityClass}`} aria-live="polite">
      <div className="target-portrait-wrap">
        <img
          src={portraitSrc}
          alt={activeTarget.name}
          className="target-portrait"
          onError={() => {
            if (!fallbackIds[activeTarget.templateId]) {
              setFallbackIds((prev) => ({ ...prev, [activeTarget.templateId]: true }));
            }
          }}
        />
      </div>
      <div className="target-body">
        <div className="target-heading">
          <strong className="target-name">{activeTarget.name}</strong>
          {(isRare || isMagic) && <span className={`target-rarity-badge ${isRare ? "rare" : "magic"}`}>{isRare ? "Rare" : "Magic"}</span>}
          <span className="badge tabular">Lv.{activeTarget.level}</span>
          {activeTarget.isImmuneToDamage && (
            <span className="badge target-immune">
              <ImmuneShieldIcon size={11} /> {t(lang, "immune")}
            </span>
          )}
          <span className="target-hp-text tabular">
            {Math.ceil(activeTarget.health).toLocaleString()} / {Math.ceil(activeTarget.maxHealth).toLocaleString()}
          </span>
        </div>
        <div className="target-track">
          <span className="target-track-lag" style={{ transform: `scaleX(${lagRatio})` }} />
          <span className="target-track-fill" style={{ transform: `scaleX(${pct})` }} />
        </div>
        {(activeTarget.rarePackNameKey || activeTarget.affixNames?.length || activeTarget.activeStatuses?.length || resists.length > 0) && (
          <div className="target-meta-row">
            {activeTarget.rarePackNameKey && (
              <span className="target-chip affix rare-pack-chip">
                {activeTarget.rarePackColorHex && (
                  <span
                    className="target-pack-dot"
                    style={{ backgroundColor: activeTarget.rarePackColorHex }}
                    aria-hidden="true"
                  />
                )}
                {tServer(lang, activeTarget.rarePackNameKey)}
              </span>
            )}
            {activeTarget.affixNames?.slice(0, 4).map((af) => (
              <span key={af} className="target-chip affix">{af}</span>
            ))}
            {activeTarget.activeStatuses?.slice(0, 3).map((st) => (
              <span key={st.statusId} className="target-chip status">
                {st.name} {st.remainingSeconds.toFixed(0)}s
              </span>
            ))}
            {resists.slice(0, 3).map(([dt, val]) => (
              <span key={dt} className="target-chip resist tabular">
                {dt} {Math.round(val)}%
              </span>
            ))}
          </div>
        )}
        {activeTarget.rarePackCounterplayKey && (
          <div className="tiny-label muted target-counterplay-hint">
            {tServer(lang, activeTarget.rarePackCounterplayKey)}
          </div>
        )}
      </div>
    </div>
  );
}

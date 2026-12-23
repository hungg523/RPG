import { useState } from "react";
import { Shield } from "lucide-react";
import type { MonsterTickDto } from "../../api/types";
import { getImageUrlForAsset, getPortraitUrl } from "../../game/assetLoader";
import { t, tServer, type UiLang } from "../../i18n/uiText";

interface Props {
  lang: UiLang;
  target: MonsterTickDto | null;
}

export function TargetFrame({ lang, target }: Props) {
  const [fallbackIds, setFallbackIds] = useState<Record<string, boolean>>({});
  if (!target || target.kind === "Boss" || target.health <= 0) return null;

  const pct = target.maxHealth > 0 ? Math.max(0, Math.min(1, target.health / target.maxHealth)) : 0;
  const rarity = target.rarity ?? (target.kind === "EliteMonster" ? "Rare" : "Normal");
  const isRare = rarity === "Rare" || target.kind === "EliteMonster" || target.kind === "RareMonster";
  const isMagic = rarity === "Magic" || target.kind === "Champion";
  const rarityClass = isRare ? "rare" : isMagic ? "magic" : "normal";
  const portraitSrc = fallbackIds[target.templateId]
    ? getImageUrlForAsset("combatant", target.templateId)
    : getPortraitUrl(target.templateId);

  const resists = Object.entries(target.resistances ?? {}).filter(([, val]) => Math.abs(val) >= 5);

  return (
    <div className={`target-frame panel ${rarityClass}`} aria-live="polite">
      <div className="target-portrait-wrap">
        <img
          src={portraitSrc}
          alt={target.name}
          className="target-portrait"
          onError={() => {
            if (!fallbackIds[target.templateId]) {
              setFallbackIds((prev) => ({ ...prev, [target.templateId]: true }));
            }
          }}
        />
      </div>
      <div className="target-body">
        <div className="target-heading">
          <strong className="target-name">{target.name}</strong>
          {(isRare || isMagic) && <span className={`target-rarity-badge ${isRare ? "rare" : "magic"}`}>{isRare ? "Rare" : "Magic"}</span>}
          <span className="badge tabular">Lv.{target.level}</span>
          {target.isImmuneToDamage && (
            <span className="badge target-immune">
              <Shield size={11} /> {t(lang, "immune")}
            </span>
          )}
          <span className="target-hp-text tabular">
            {Math.ceil(target.health).toLocaleString()} / {Math.ceil(target.maxHealth).toLocaleString()}
          </span>
        </div>
        <div className="target-track">
          <span className="target-track-fill" style={{ transform: `scaleX(${pct})` }} />
        </div>
        {(target.rarePackNameKey || target.affixNames?.length || target.activeStatuses?.length || resists.length > 0) && (
          <div className="target-meta-row">
            {target.rarePackNameKey && (
              <span className="target-chip affix">{tServer(lang, target.rarePackNameKey)}</span>
            )}
            {target.affixNames?.slice(0, 3).map((af) => (
              <span key={af} className="target-chip affix">{af}</span>
            ))}
            {target.activeStatuses?.slice(0, 3).map((st) => (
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
        {target.rarePackCounterplayKey && (
          <div className="tiny-label muted target-counterplay-hint">
            {tServer(lang, target.rarePackCounterplayKey)}
          </div>
        )}
      </div>
    </div>
  );
}

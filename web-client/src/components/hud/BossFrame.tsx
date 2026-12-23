import { useState } from "react";
import { Shield } from "lucide-react";
import type { MonsterTickDto } from "../../api/types";
import { getImageUrlForAsset, getPortraitUrl } from "../../game/assetLoader";
import { t, type UiLang } from "../../i18n/uiText";

interface Props {
  lang: UiLang;
  monsters: MonsterTickDto[];
}

export function BossFrame({ lang, monsters }: Props) {
  const [fallbackIds, setFallbackIds] = useState<Record<string, boolean>>({});
  const boss = monsters.find((m) => m.kind === "Boss" && m.health > 0);
  if (!boss) return null;

  const phase = `P${Math.max(1, boss.bossPhase || 1)}`;
  const maxPhases = Math.max(1, boss.bossMaxPhases ?? 3);
  const ratio = boss.maxHealth > 0 ? Math.max(0, Math.min(1, boss.health / boss.maxHealth)) : 0;
  const portraitSrc = fallbackIds[boss.templateId]
    ? getImageUrlForAsset("combatant", boss.templateId)
    : getPortraitUrl(boss.templateId);

  const castRatio =
    boss.telegraphSkillName && (boss.telegraphRemainingSeconds ?? 0) > 0
      ? Math.max(0, Math.min(1, 1 - (boss.telegraphRemainingSeconds ?? 0) / Math.max(0.05, boss.telegraphTotalSeconds ?? 1)))
      : null;

  return (
    <div className="boss-hud panel-ornate">
      <div className="boss-row">
        <img
          src={portraitSrc}
          alt={boss.name}
          className="boss-portrait"
          onError={() => {
            if (!fallbackIds[boss.templateId]) {
              setFallbackIds((prev) => ({ ...prev, [boss.templateId]: true }));
            }
          }}
        />
        <div className="boss-body">
          <div className="boss-heading">
            <strong className="boss-name">{boss.name}</strong>
            <span className="badge tabular">Lv.{boss.level}</span>
            <span className="badge">{phase}/{maxPhases}</span>
            {boss.bossIsVulnerable && (
              <span className="badge boss-state-vulnerable">{t(lang, "bossVulnerable")}</span>
            )}
            {boss.bossIsEnraged && (
              <span className="badge boss-state-enraged">{t(lang, "bossEnraged")}</span>
            )}
            {boss.bossChoreographyState &&
              boss.bossChoreographyState !== "Combat" &&
              boss.bossChoreographyState !== "Vulnerable" &&
              boss.bossChoreographyState !== "Enraged" && (
                <span className="badge">{boss.bossChoreographyState}</span>
              )}
            {boss.isImmuneToDamage && (
              <span className="badge target-immune">
                <Shield size={12} /> {t(lang, "immune")}
              </span>
            )}
            <span className="boss-hp-text tabular">
              {Math.ceil(boss.health).toLocaleString()} / {Math.ceil(boss.maxHealth).toLocaleString()}
            </span>
          </div>
          <div className="boss-track">
            <span className="boss-track-fill" style={{ transform: `scaleX(${ratio})` }} />
            {Array.from({ length: Math.max(0, maxPhases - 1) }).map((_, idx) => (
              <i
                key={idx}
                className="boss-phase-tick"
                style={{ left: `${((idx + 1) / maxPhases) * 100}%` }}
              />
            ))}
          </div>
          {castRatio !== null && boss.telegraphSkillName && (
            <div className="boss-cast-bar">
              <span className="boss-cast-fill" style={{ transform: `scaleX(${castRatio})` }} />
              <span className="boss-cast-label">{t(lang, "castingLabel")}: {boss.telegraphSkillName}</span>
            </div>
          )}
          {(boss.activeStatuses?.length ?? 0) > 0 && (
            <div className="target-meta-row">
              {boss.activeStatuses?.slice(0, 5).map((st) => (
                <span key={st.statusId} className="target-chip status">
                  {st.name} {st.remainingSeconds.toFixed(0)}s
                </span>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

import type { TooltipLineDto } from "../../api/types";
import { getImageUrlForAsset } from "../../game/assetLoader";
import { getComponentDisplayName, getRarityLabel, getSlotLabel } from "../../game/displayNames";
import type { CatalogResponse } from "../../api/types";
import { t, type UiLang } from "../../i18n/uiText";

export interface ItemTooltipData {
  displayName: string;
  baseItemId: string;
  uniqueId?: string | null;
  rarity: string;
  slot: string;
  itemClass?: string | null;
  itemLevel: number;
  requiredLevel?: number | null;
  attachedComponentId?: string | null;
  monsterInfrequentId?: string | null;
  affixLines?: TooltipLineDto[] | null;
  compareLines?: TooltipLineDto[] | null;
}

interface Props {
  item: ItemTooltipData;
  lang: UiLang;
  playerLevel?: number;
  catalog?: CatalogResponse | null;
  compact?: boolean;
}

export function ItemTooltipCard({ item, lang, playerLevel, catalog, compact = false }: Props) {
  const iconSrc = item.uniqueId
    ? getImageUrlForAsset("unique", item.uniqueId)
    : getImageUrlForAsset("item", item.baseItemId);
  const reqLevel = item.requiredLevel ?? 1;
  const reqTooHigh = typeof playerLevel === "number" && reqLevel > playerLevel;

  return (
    <div className={`item-tooltip-card rarity-border-${item.rarity} ${compact ? "compact" : ""}`}>
      <div className="tooltip-card-header">
        <img className="item-icon tooltip-card-icon" src={iconSrc} alt="" />
        <div className="tooltip-card-title-wrap">
          <div className={`tooltip-card-title rarity-${item.rarity}`}>{item.displayName}</div>
          <div className="muted tabular tooltip-card-sub">
            {getRarityLabel(item.rarity, lang)} · {getSlotLabel(item.slot, lang)}
            {item.itemClass ? ` · ${item.itemClass}` : ""} · ilvl {item.itemLevel}
          </div>
          {item.requiredLevel ? (
            <div className={`tabular tooltip-card-req ${reqTooHigh ? "too-high" : ""}`}>
              {t(lang, "reqLevel")}
              {reqLevel}
            </div>
          ) : null}
        </div>
      </div>

      {(item.attachedComponentId || item.monsterInfrequentId) && (
        <div className="tooltip-card-badges">
          {item.monsterInfrequentId && <span className="badge tooltip-badge-mi">{t(lang, "relicLabel")}</span>}
          {item.attachedComponentId && (
            <span className="badge tooltip-badge-comp">
              {getComponentDisplayName(item.attachedComponentId, catalog)}
            </span>
          )}
        </div>
      )}

      {item.affixLines && item.affixLines.length > 0 && (
        <div className="tooltip-card-lines">
          {item.affixLines.map((line, i) => (
            <div key={i} className="tooltip-line" style={{ color: line.colorHex || "var(--text-secondary)" }}>
              {line.text}
            </div>
          ))}
        </div>
      )}

      {item.compareLines && item.compareLines.length > 0 && (
        <div className="tooltip-card-compare">
          {item.compareLines.map((line, i) => (
            <div key={`c-${i}`} className="tooltip-line compare" style={{ color: line.colorHex || "var(--text-secondary)" }}>
              {line.text}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

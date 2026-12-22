import { Backpack, GitBranch, LogOut, Map as MapIcon, Settings, Sparkles, Swords, Trophy, User } from "lucide-react";
import type { CSSProperties } from "react";
import type { InventoryAndBuildSnapshot, PlayerTickDto } from "../../api/types";
import { getImageUrlForAsset } from "../../game/assetLoader";
import { formatKeybindLabel, type GameSettings } from "../../game/gameSettings";
import { t, type UiLang } from "../../i18n/uiText";
import type { ContextMenuState } from "../ContextMenu";

export type DrawerKind = null | "inventory" | "character" | "map" | "economy" | "settings";

interface Props {
  lang: UiLang;
  player: PlayerTickDto;
  build: InventoryAndBuildSnapshot;
  settings: GameSettings;
  drawer: DrawerKind;
  pendingPayoutCount: number;
  onToggleDrawer: (kind: Exclude<DrawerKind, null>, charTab?: "stats" | "skills" | "fishbone") => void;
  onExit: () => void;
  onCastSkill: (slotIndex: number) => void;
  onUseFlask: (kind: "Life" | "Mana") => void;
  onHoverSkillRange: (skillId: string | null) => void;
  onOpenContextMenu: (menu: ContextMenuState) => void;
}

export function HudActionBar({
  lang,
  player: p,
  build,
  settings,
  drawer,
  pendingPayoutCount,
  onToggleDrawer,
  onExit,
  onCastSkill,
  onUseFlask,
  onHoverSkillRange,
  onOpenContextMenu,
}: Props) {
  const hpPct = p.maxHealth > 0 ? Math.max(0, Math.min(100, (p.health / p.maxHealth) * 100)) : 0;
  const esPct = p.maxEnergyShield > 0 ? Math.max(0, Math.min(100, (p.energyShield / p.maxEnergyShield) * 100)) : 0;
  const esCirc = 2 * Math.PI * 45;
  const esOffset = esCirc * (1 - esPct / 100);
  const mpPct = p.maxMana > 0 ? Math.max(0, Math.min(100, (p.mana / p.maxMana) * 100)) : 0;
  const xpSpan = Math.max(1, p.nextLevelXp - p.currentLevelFloorXp);
  const xpPct = Math.max(0, Math.min(100, ((p.experienceTotal - p.currentLevelFloorXp) / xpSpan) * 100));
  const kb = settings.keybindings;

  return (
    <div
      className="hud-bottom"
      style={settings.hudScale !== 1 ? { transform: `translateX(-50%) scale(${settings.hudScale})`, transformOrigin: "bottom center" } : undefined}
    >
      <div
        className="resource-globe health-globe"
        style={{ "--fill": `${hpPct}%` } as CSSProperties}
        title={
          p.maxEnergyShield > 0
            ? `HP ${Math.ceil(p.health)}/${Math.ceil(p.maxHealth)} · ES ${Math.ceil(p.energyShield)}/${Math.ceil(p.maxEnergyShield)}`
            : `HP ${Math.ceil(p.health)}/${Math.ceil(p.maxHealth)}`
        }
        aria-label={
          p.maxEnergyShield > 0
            ? `Health ${Math.ceil(p.health)} of ${Math.ceil(p.maxHealth)}, Energy Shield ${Math.ceil(p.energyShield)} of ${Math.ceil(p.maxEnergyShield)}`
            : `Health ${Math.ceil(p.health)} of ${Math.ceil(p.maxHealth)}`
        }
      >
        <span className="globe-liquid" />
        <span className="globe-glass" />
        {p.maxEnergyShield > 0 && (
          <svg className="globe-es-ring" viewBox="0 0 100 100" aria-hidden="true">
            <circle
              cx="50"
              cy="50"
              r="45"
              fill="none"
              stroke="var(--res-es)"
              strokeWidth="4.5"
              strokeLinecap="round"
              strokeDasharray={esCirc}
              strokeDashoffset={esOffset}
            />
          </svg>
        )}
        <strong className="globe-readout tabular">
          {Math.ceil(p.health)}
          <small> / {Math.ceil(p.maxHealth)}</small>
          {p.maxEnergyShield > 0 && <span className="globe-es-readout tabular">+{Math.ceil(p.energyShield)}</span>}
        </strong>
      </div>

      <div className="panel-ornate hud-center-deck">
        <nav className="hud-micro-menu" aria-label="Game menu">
          <div className="hud-micro-group">
            <button
              type="button"
              className={`hud-micro-btn ${drawer === "inventory" ? "active" : ""}`}
              title={`${t(lang, "bag")} (${formatKeybindLabel(kb.bag)})`}
              aria-label={t(lang, "bag")}
              onClick={() => onToggleDrawer("inventory")}
            >
              <Backpack size={13} />
              <span className="hud-micro-label">{t(lang, "bag")}</span>
              <span className="hud-kbd">{formatKeybindLabel(kb.bag)}</span>
              {build.bagItems.length > 0 && <span className="hud-inline-pill tabular">{build.bagItems.length}</span>}
            </button>
            <button
              type="button"
              className={`hud-micro-btn ${drawer === "character" ? "active" : ""}`}
              title={`${t(lang, "hero")} (${formatKeybindLabel(kb.hero)})`}
              aria-label={t(lang, "hero")}
              onClick={() => onToggleDrawer("character", "stats")}
            >
              <User size={13} />
              <span className="hud-micro-label">{t(lang, "hero")}</span>
              <span className="hud-kbd">{formatKeybindLabel(kb.hero)}</span>
              {build.unspentAttributePoints + build.unspentPassivePoints > 0 && (
                <span className="hud-inline-pill gold tabular">
                  {build.unspentAttributePoints + build.unspentPassivePoints}
                </span>
              )}
            </button>
            <button
              type="button"
              className={`hud-micro-btn ${drawer === "map" ? "active" : ""}`}
              title={`${t(lang, "map")} (${formatKeybindLabel(kb.map)})`}
              aria-label={t(lang, "map")}
              onClick={() => onToggleDrawer("map")}
            >
              <MapIcon size={13} />
              <span className="hud-micro-label">{t(lang, "map")}</span>
              <span className="hud-kbd">{formatKeybindLabel(kb.map)}</span>
            </button>
            <button
              type="button"
              className={`hud-micro-btn ${drawer === "economy" ? "active" : ""}`}
              title={`${t(lang, "market")} (${formatKeybindLabel(kb.market)})`}
              aria-label={t(lang, "market")}
              onClick={() => onToggleDrawer("economy")}
            >
              <Trophy size={13} />
              <span className="hud-micro-label">{t(lang, "market")}</span>
              <span className="hud-kbd">{formatKeybindLabel(kb.market)}</span>
              {pendingPayoutCount > 0 && <span className="hud-inline-pill gold tabular">{pendingPayoutCount}</span>}
            </button>
          </div>
          <div className="hud-micro-group">
            <span className="hud-divider" />
            <button
              type="button"
              className={`hud-micro-btn icon-only ${drawer === "settings" ? "active" : ""}`}
              title={t(lang, "settings")}
              aria-label={t(lang, "settings")}
              onClick={() => onToggleDrawer("settings")}
            >
              <Settings size={13} />
            </button>
            <button
              type="button"
              className="hud-micro-btn icon-only"
              title={t(lang, "exit")}
              aria-label={t(lang, "exit")}
              onClick={onExit}
            >
              <LogOut size={13} />
            </button>
          </div>
        </nav>

        <div className="skill-bar">
          <div className="skill-slots">
            {[1, 2, 3, 4].map((slotNum) => {
              const slot = build.skillBar.find((s) => s.slotIndex === slotNum);
              const slotKey = slotNum === 1 ? kb.skill1 : slotNum === 2 ? kb.skill2 : slotNum === 3 ? kb.skill3 : kb.skill4;
              const slotKeyLabel = formatKeybindLabel(slotKey);
              if (!slot) {
                return (
                  <button
                    key={slotNum}
                    type="button"
                    className="skill-slot skill-slot-empty"
                    title={`${t(lang, "skills")} (${slotKeyLabel})`}
                    aria-label={`Empty skill slot ${slotNum}`}
                    onClick={() => onToggleDrawer("character", "skills")}
                  >
                    <span className="skill-hotkey">{slotKeyLabel}</span>
                  </button>
                );
              }
              const cd = p.skillCooldowns[String(slot.slotIndex)] ?? 0;
              return (
                <button
                  key={slotNum}
                  type="button"
                  className="skill-slot"
                  title={`${slot.skillName} · ${slot.damageType} Damage · ${slot.manaCost.toFixed(0)} Mana · ${slot.estimatedDps.toFixed(0)} DPS · ${slot.cooldownSeconds.toFixed(1)}s cooldown`}
                  aria-label={slot.skillName}
                  onMouseEnter={() => onHoverSkillRange(slot.skillId)}
                  onMouseLeave={() => onHoverSkillRange(null)}
                  onClick={() => onCastSkill(slot.slotIndex)}
                  onContextMenu={(e) => {
                    e.preventDefault();
                    onOpenContextMenu({
                      x: e.clientX,
                      y: e.clientY,
                      title: slot.skillName,
                      entries: [
                        {
                          kind: "action",
                          id: "cast",
                          label: t(lang, "ctxCastNow"),
                          icon: <Swords size={13} />,
                          shortcut: slotKeyLabel,
                          onSelect: () => onCastSkill(slot.slotIndex),
                        },
                        {
                          kind: "action",
                          id: "skills",
                          label: t(lang, "ctxConfigureSkills"),
                          icon: <Sparkles size={13} />,
                          onSelect: () => onToggleDrawer("character", "skills"),
                        },
                        {
                          kind: "action",
                          id: "fishbone",
                          label: t(lang, "ctxOpenFishbone"),
                          icon: <GitBranch size={13} />,
                          onSelect: () => onToggleDrawer("character", "fishbone"),
                        },
                      ],
                    });
                  }}
                >
                  <img src={getImageUrlForAsset("skill", slot.skillId)} alt={slot.skillName} />
                  <span className="skill-hotkey">{slotKeyLabel}</span>
                  {cd > 0.05 && <span className="skill-cd-overlay tabular">{cd.toFixed(1)}</span>}
                </button>
              );
            })}
            <span className="slot-divider" />
            <button
              type="button"
              className="skill-slot flask-life"
              title={`Vitality Flask (${formatKeybindLabel(kb.flaskLife)})`}
              aria-label={`Vitality Flask (${formatKeybindLabel(kb.flaskLife)})`}
              onClick={() => onUseFlask("Life")}
              onContextMenu={(e) => {
                e.preventDefault();
                onOpenContextMenu({
                  x: e.clientX,
                  y: e.clientY,
                  title: "Vitality Flask",
                  entries: [
                    {
                      kind: "action",
                      id: "use-life",
                      label: t(lang, "ctxUseFlask"),
                      shortcut: formatKeybindLabel(kb.flaskLife),
                      onSelect: () => onUseFlask("Life"),
                    },
                  ],
                });
              }}
            >
              <img src={getImageUrlForAsset("uiIcon", "FLASK_LIFE")} alt="Vitality Flask" />
              <span className="skill-hotkey">{formatKeybindLabel(kb.flaskLife)}</span>
              {(p.flaskCooldowns["Life"] ?? 0) > 0.05 && (
                <span className="skill-cd-overlay tabular">{p.flaskCooldowns["Life"].toFixed(1)}</span>
              )}
            </button>
            <button
              type="button"
              className="skill-slot flask-mana"
              title={`Mana Flask (${formatKeybindLabel(kb.flaskMana)})`}
              aria-label={`Mana Flask (${formatKeybindLabel(kb.flaskMana)})`}
              onClick={() => onUseFlask("Mana")}
              onContextMenu={(e) => {
                e.preventDefault();
                onOpenContextMenu({
                  x: e.clientX,
                  y: e.clientY,
                  title: "Mana Flask",
                  entries: [
                    {
                      kind: "action",
                      id: "use-mana",
                      label: t(lang, "ctxUseFlask"),
                      shortcut: formatKeybindLabel(kb.flaskMana),
                      onSelect: () => onUseFlask("Mana"),
                    },
                  ],
                });
              }}
            >
              <img src={getImageUrlForAsset("uiIcon", "FLASK_MANA")} alt="Mana Flask" />
              <span className="skill-hotkey">{formatKeybindLabel(kb.flaskMana)}</span>
              {(p.flaskCooldowns["Mana"] ?? 0) > 0.05 && (
                <span className="skill-cd-overlay tabular">{p.flaskCooldowns["Mana"].toFixed(1)}</span>
              )}
            </button>
          </div>
          <div className="xp-wrap">
            <span className="badge tabular">Lv.{p.level}</span>
            <div className="vital-track xp-track">
              <div className="vital-fill xp" style={{ width: `${xpPct}%` }} />
            </div>
            <span className="tabular xp-number">{Math.floor(xpPct)}%</span>
          </div>
        </div>
      </div>

      <div
        className="resource-globe mana-globe"
        style={{ "--fill": `${mpPct}%` } as CSSProperties}
        title={`MP ${Math.ceil(p.mana)}/${Math.ceil(p.maxMana)}`}
        aria-label={`Mana ${Math.ceil(p.mana)} of ${Math.ceil(p.maxMana)}`}
      >
        <span className="globe-liquid" />
        <span className="globe-glass" />
        <strong className="globe-readout tabular">
          {Math.ceil(p.mana)}
          <small> / {Math.ceil(p.maxMana)}</small>
        </strong>
      </div>
    </div>
  );
}

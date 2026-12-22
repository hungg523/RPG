import { useEffect, useState } from "react";
import {
  Camera,
  Gamepad2,
  Globe,
  Monitor,
  Play,
  RotateCcw,
  Sliders,
  Volume2,
  VolumeX,
  X,
} from "lucide-react";
import {
  applyQualityPreset,
  formatKeybindLabel,
  getGameSettings,
  resetGameSettings,
  updateGameSettings,
  type AutoPickupFilter,
  type CameraSmoothing,
  type DamageNumbersMode,
  type DprScale,
  type FpsCap,
  type GameKeybindings,
  type GameSettings,
  type HealthBarsMode,
  type HudScale,
  type LootFilterMode,
  type MinimapSize,
  type QualityPreset,
  type RmbSkillSlot,
  type SkillRangeRingMode,
  type VfxLevel,
} from "../game/gameSettings";
import {
  getSoundSettings,
  playSfx,
  setSoundMuted,
  setSoundVolume,
} from "../game/soundEngine";
import { setSavedLang, t, type UiLang } from "../i18n/uiText";

type SettingsTab = "graphics" | "camera" | "interface" | "controls" | "audio";

interface Props {
  lang: UiLang;
  onLangChange: (lang: UiLang) => void;
  onClose: () => void;
}

const KEYBIND_ROWS: Array<{ key: keyof GameKeybindings; label: string }> = [
  { key: "skill1", label: "Skill 1" },
  { key: "skill2", label: "Skill 2" },
  { key: "skill3", label: "Skill 3" },
  { key: "skill4", label: "Skill 4" },
  { key: "flaskLife", label: "Life Flask" },
  { key: "flaskMana", label: "Mana Flask" },
  { key: "quickLoot", label: "Quick Loot / Interact" },
  { key: "forceMove", label: "Force Move" },
  { key: "toggleMap", label: "Toggle Map" },
  { key: "bag", label: "Bag" },
  { key: "hero", label: "Hero" },
  { key: "map", label: "Atlas" },
  { key: "market", label: "Market" },
];

export function SettingsDrawer({ lang, onLangChange, onClose }: Props) {
  const [tab, setTab] = useState<SettingsTab>("graphics");
  const [settings, setSettings] = useState<GameSettings>(() => getGameSettings());
  const [volume, setVolume] = useState(() => getSoundSettings().volume);
  const [muted, setMuted] = useState(() => getSoundSettings().muted);
  const [listeningKey, setListeningKey] = useState<keyof GameKeybindings | null>(null);
  const [bindNotice, setBindNotice] = useState<string | null>(null);

  const percent = Math.round(volume * 100);

  useEffect(() => {
    if (!listeningKey) return;
    const onKey = (e: KeyboardEvent) => {
      e.preventDefault();
      e.stopPropagation();
      const raw = e.key === " " ? " " : e.key.toLowerCase();
      if (raw === "escape") {
        setListeningKey(null);
        setBindNotice(null);
        return;
      }
      const conflict = (Object.entries(settings.keybindings) as Array<[keyof GameKeybindings, string]>)
        .find(([k, v]) => k !== listeningKey && v === raw);
      if (conflict) {
        setBindNotice(`Key "${formatKeybindLabel(raw)}" already bound to ${conflict[0]}.`);
        setListeningKey(null);
        return;
      }
      setBindNotice(null);
      setSettings(updateGameSettings({ keybindings: { ...settings.keybindings, [listeningKey]: raw } }));
      setListeningKey(null);
    };
    window.addEventListener("keydown", onKey, true);
    return () => window.removeEventListener("keydown", onKey, true);
  }, [listeningKey, settings.keybindings]);

  function patch(next: Partial<GameSettings>) {
    setSettings(updateGameSettings(next));
  }

  function handleVolumeChange(value: number) {
    const next = Math.min(1, Math.max(0, value / 100));
    setVolume(next);
    setSoundVolume(next);
  }

  function handleMuteChange(next: boolean) {
    setMuted(next);
    setSoundMuted(next);
  }

  function handleLangChange(next: UiLang) {
    setSavedLang(next);
    onLangChange(next);
  }

  function handleReset() {
    setBindNotice(null);
    setListeningKey(null);
    setSettings(resetGameSettings());
  }

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <div className="drawer-panel settings-drawer-panel" onClick={(e) => e.stopPropagation()}>
        <div className="drawer-header">
          <h2>{t(lang, "settings")}</h2>
          <div style={{ display: "flex", alignItems: "center", gap: 6 }}>
            <button type="button" className="btn btn-sm" onClick={handleReset}>
              <RotateCcw size={13} />
              {t(lang, "resetDefaults")}
            </button>
            <button
              type="button"
              className="btn btn-icon"
              onClick={onClose}
              aria-label={t(lang, "close")}
            >
              <X size={16} />
            </button>
          </div>
        </div>

        <div className="drawer-body" style={{ display: "flex", flexDirection: "column", gap: 10 }}>
          <div className="drawer-tabs" role="tablist" aria-label={t(lang, "settings")}>
            <button type="button" role="tab" aria-selected={tab === "graphics"} className={`drawer-tab ${tab === "graphics" ? "active" : ""}`} onClick={() => setTab("graphics")}>
              <Monitor size={13} /> {t(lang, "graphics")}
            </button>
            <button type="button" role="tab" aria-selected={tab === "camera"} className={`drawer-tab ${tab === "camera" ? "active" : ""}`} onClick={() => setTab("camera")}>
              <Camera size={13} /> {t(lang, "camera")}
            </button>
            <button type="button" role="tab" aria-selected={tab === "interface"} className={`drawer-tab ${tab === "interface" ? "active" : ""}`} onClick={() => setTab("interface")}>
              <Sliders size={13} /> {t(lang, "interfaceTab")}
            </button>
            <button type="button" role="tab" aria-selected={tab === "controls"} className={`drawer-tab ${tab === "controls" ? "active" : ""}`} onClick={() => setTab("controls")}>
              <Gamepad2 size={13} /> {t(lang, "controls")}
            </button>
            <button type="button" role="tab" aria-selected={tab === "audio"} className={`drawer-tab ${tab === "audio" ? "active" : ""}`} onClick={() => setTab("audio")}>
              <Volume2 size={13} /> {t(lang, "audio")}
            </button>
          </div>

          {tab === "graphics" && (
            <div className="settings-card">
              <div className="settings-row">
                <span className="field-label" style={{ margin: 0 }}>{t(lang, "qualityPreset")}</span>
                <div className="filter-pills">
                  {(["low", "medium", "high"] as QualityPreset[]).map((preset) => (
                    <button
                      key={preset}
                      type="button"
                      className={`filter-pill ${settings.qualityPreset === preset ? "active" : ""}`}
                      onClick={() => setSettings(applyQualityPreset(preset))}
                    >
                      {preset.charAt(0).toUpperCase() + preset.slice(1)}
                    </button>
                  ))}
                </div>
              </div>
              <div className="settings-grid">
                <label className="settings-card" style={{ padding: 8, gap: 4 }}>
                  <span className="muted" style={{ fontSize: 11 }}>{t(lang, "resolutionScale")}</span>
                  <select className="input" aria-label={t(lang, "resolutionScale")} value={settings.dprScale} onChange={(e) => patch({ dprScale: e.target.value as DprScale })}>
                    <option value="0.75">0.75x</option>
                    <option value="1.0">1.0x</option>
                    <option value="auto">Auto</option>
                  </select>
                </label>
                <label className="settings-card" style={{ padding: 8, gap: 4 }}>
                  <span className="muted" style={{ fontSize: 11 }}>{t(lang, "fpsCap")}</span>
                  <select className="input" aria-label={t(lang, "fpsCap")} value={String(settings.fpsCap)} onChange={(e) => patch({ fpsCap: Number(e.target.value) as FpsCap })}>
                    <option value="30">30 FPS</option>
                    <option value="60">60 FPS</option>
                    <option value="0">Uncapped</option>
                  </select>
                </label>
                <label className="settings-card" style={{ padding: 8, gap: 4 }}>
                  <span className="muted" style={{ fontSize: 11 }}>{t(lang, "vfxDensity")}</span>
                  <select className="input" aria-label={t(lang, "vfxDensity")} value={settings.vfxLevel} onChange={(e) => patch({ vfxLevel: e.target.value as VfxLevel })}>
                    <option value="low">Low</option>
                    <option value="medium">Medium</option>
                    <option value="high">High</option>
                  </select>
                </label>
                <label className="settings-card" style={{ padding: 8, gap: 4 }}>
                  <span className="muted" style={{ fontSize: 11 }}>{t(lang, "damageNumbers")}</span>
                  <select className="input" aria-label={t(lang, "damageNumbers")} value={settings.damageNumbers} onChange={(e) => patch({ damageNumbers: e.target.value as DamageNumbersMode })}>
                    <option value="all">All</option>
                    <option value="crits">Crits Only</option>
                    <option value="off">Off</option>
                  </select>
                </label>
              </div>
              <label className="settings-row" style={{ cursor: "pointer", fontSize: 12 }}>
                <span>{t(lang, "showShadows")}</span>
                <input type="checkbox" checked={settings.showShadows} onChange={(e) => patch({ showShadows: e.target.checked })} style={{ accentColor: "var(--border-gold)" }} />
              </label>
            </div>
          )}

          {tab === "camera" && (
            <div className="settings-card">
              <div className="settings-row">
                <span className="muted" style={{ fontSize: 12 }}>{t(lang, "cameraHeight")}</span>
                <span className="tabular" style={{ color: "var(--text-gold)", fontWeight: 600 }}>{settings.cameraZoom.toFixed(2)}x</span>
              </div>
              <input
                type="range"
                min={0.7}
                max={1.45}
                step={0.05}
                value={settings.cameraZoom}
                aria-label={t(lang, "cameraHeight")}
                onChange={(e) => patch({ cameraZoom: Number(e.target.value) })}
                style={{ width: "100%", accentColor: "var(--border-gold)" }}
              />
              <label className="settings-row" style={{ cursor: "pointer", fontSize: 12 }}>
                <span>{t(lang, "lockZoom")}</span>
                <input type="checkbox" checked={settings.lockCameraZoom} onChange={(e) => patch({ lockCameraZoom: e.target.checked })} style={{ accentColor: "var(--border-gold)" }} />
              </label>
              <div className="settings-row">
                <span className="muted" style={{ fontSize: 12 }}>{t(lang, "isoPitch")}</span>
                <span className="tabular" style={{ color: "var(--text-gold)", fontWeight: 600 }}>{settings.isoPitch.toFixed(2)}</span>
              </div>
              <input
                type="range"
                min={0.45}
                max={0.62}
                step={0.01}
                value={settings.isoPitch}
                aria-label={t(lang, "isoPitch")}
                onChange={(e) => patch({ isoPitch: Number(e.target.value) })}
                style={{ width: "100%", accentColor: "var(--border-gold)" }}
              />
              <div className="settings-row">
                <span className="muted" style={{ fontSize: 12 }}>{t(lang, "lookAhead")}</span>
                <span className="tabular" style={{ color: "var(--text-gold)", fontWeight: 600 }}>{Math.round(settings.cursorLookAhead * 100)}%</span>
              </div>
              <input
                type="range"
                min={0}
                max={0.25}
                step={0.01}
                value={settings.cursorLookAhead}
                aria-label={t(lang, "lookAhead")}
                onChange={(e) => patch({ cursorLookAhead: Number(e.target.value) })}
                style={{ width: "100%", accentColor: "var(--border-gold)" }}
              />
              <div className="settings-row">
                <span className="muted" style={{ fontSize: 12 }}>{t(lang, "screenShake")}</span>
                <span className="tabular" style={{ color: "var(--text-gold)", fontWeight: 600 }}>{Math.round(settings.screenShake * 100)}%</span>
              </div>
              <input
                type="range"
                min={0}
                max={1}
                step={0.1}
                value={settings.screenShake}
                aria-label={t(lang, "screenShake")}
                onChange={(e) => patch({ screenShake: Number(e.target.value) })}
                style={{ width: "100%", accentColor: "var(--border-gold)" }}
              />
              <label className="settings-row" style={{ fontSize: 12 }}>
                <span className="muted">{t(lang, "cameraSmoothing")}</span>
                <select className="input" style={{ width: 140 }} aria-label={t(lang, "cameraSmoothing")} value={settings.cameraSmoothing} onChange={(e) => patch({ cameraSmoothing: e.target.value as CameraSmoothing })}>
                  <option value="instant">Instant</option>
                  <option value="balanced">Balanced</option>
                  <option value="cinematic">Cinematic</option>
                </select>
              </label>
            </div>
          )}

          {tab === "interface" && (
            <div className="settings-card">
              <div className="settings-grid">
                <label className="settings-card" style={{ padding: 8, gap: 4 }}>
                  <span className="muted" style={{ fontSize: 11 }}>{t(lang, "hudScale")}</span>
                  <select className="input" aria-label={t(lang, "hudScale")} value={String(settings.hudScale)} onChange={(e) => patch({ hudScale: Number(e.target.value) as HudScale })}>
                    <option value="0.85">85%</option>
                    <option value="1">100%</option>
                    <option value="1.15">115%</option>
                  </select>
                </label>
                <label className="settings-card" style={{ padding: 8, gap: 4 }}>
                  <span className="muted" style={{ fontSize: 11 }}>{t(lang, "lootFilter")}</span>
                  <select className="input" aria-label={t(lang, "lootFilter")} value={settings.lootFilter} onChange={(e) => patch({ lootFilter: e.target.value as LootFilterMode })}>
                    <option value="starter">Starter (All)</option>
                    <option value="standard">Standard (Magic+ / Relics)</option>
                    <option value="strict">Strict (Rare+ / FC / Relics)</option>
                    <option value="all">All (Legacy)</option>
                    <option value="magic">Magic+ (Legacy)</option>
                    <option value="rare">Rare+ (Legacy)</option>
                    <option value="unique">Unique Only</option>
                  </select>
                </label>
                <label className="settings-card" style={{ padding: 8, gap: 4 }}>
                  <span className="muted" style={{ fontSize: 11 }}>{t(lang, "healthBars")}</span>
                  <select className="input" aria-label={t(lang, "healthBars")} value={settings.healthBars} onChange={(e) => patch({ healthBars: e.target.value as HealthBarsMode })}>
                    <option value="always">Always</option>
                    <option value="damaged">Damaged Only</option>
                    <option value="boss">Boss Only</option>
                  </select>
                </label>
                <label className="settings-card" style={{ padding: 8, gap: 4 }}>
                  <span className="muted" style={{ fontSize: 11 }}>{t(lang, "minimapSize")}</span>
                  <select className="input" aria-label={t(lang, "minimapSize")} value={settings.minimapSize} onChange={(e) => patch({ minimapSize: e.target.value as MinimapSize })}>
                    <option value="compact">Compact</option>
                    <option value="medium">Medium</option>
                    <option value="large">Large</option>
                  </select>
                </label>
              </div>
              <div className="settings-row">
                <span className="muted" style={{ fontSize: 12 }}>{t(lang, "minimapOpacity")}</span>
                <span className="tabular" style={{ color: "var(--text-gold)", fontWeight: 600 }}>{Math.round(settings.minimapOpacity * 100)}%</span>
              </div>
              <input
                type="range"
                min={0.4}
                max={1}
                step={0.05}
                value={settings.minimapOpacity}
                aria-label={t(lang, "minimapOpacity")}
                onChange={(e) => patch({ minimapOpacity: Number(e.target.value) })}
                style={{ width: "100%", accentColor: "var(--border-gold)" }}
              />
              <label className="settings-row" style={{ cursor: "pointer", fontSize: 12 }}>
                <span>{t(lang, "perfOverlay")}</span>
                <input type="checkbox" checked={settings.showPerfOverlay} onChange={(e) => patch({ showPerfOverlay: e.target.checked })} style={{ accentColor: "var(--border-gold)" }} />
              </label>
              <div className="settings-row">
                <span style={{ display: "inline-flex", alignItems: "center", gap: 6, fontSize: 12 }}>
                  <Globe size={14} /> {t(lang, "language")}
                </span>
                <div className="filter-pills">
                  <button type="button" className={`filter-pill ${lang === "en" ? "active" : ""}`} onClick={() => handleLangChange("en")}>EN</button>
                  <button type="button" className={`filter-pill ${lang === "vi" ? "active" : ""}`} onClick={() => handleLangChange("vi")}>VI</button>
                </div>
              </div>
            </div>
          )}

          {tab === "controls" && (
            <div className="settings-card">
              <label className="settings-row" style={{ cursor: "pointer", fontSize: 12 }}>
                <span>{t(lang, "holdLmbMove")}</span>
                <input type="checkbox" checked={settings.holdLmbMove} onChange={(e) => patch({ holdLmbMove: e.target.checked })} style={{ accentColor: "var(--border-gold)" }} />
              </label>
              <div className="settings-grid">
                <label className="settings-card" style={{ padding: 8, gap: 4 }}>
                  <span className="muted" style={{ fontSize: 11 }}>{t(lang, "skillRangeRing")}</span>
                  <select className="input" aria-label={t(lang, "skillRangeRing")} value={settings.showSkillRangeRing} onChange={(e) => patch({ showSkillRangeRing: e.target.value as SkillRangeRingMode })}>
                    <option value="hover">On Hover</option>
                    <option value="always">Always</option>
                    <option value="off">Off</option>
                  </select>
                </label>
                <label className="settings-card" style={{ padding: 8, gap: 4 }}>
                  <span className="muted" style={{ fontSize: 11 }}>{t(lang, "autoPickup")}</span>
                  <select className="input" aria-label={t(lang, "autoPickup")} value={settings.autoPickupFilter} onChange={(e) => patch({ autoPickupFilter: e.target.value as AutoPickupFilter })}>
                    <option value="off">Off</option>
                    <option value="currency">Flame Crystal / Currency</option>
                    <option value="rare">Rare+ & Relics</option>
                    <option value="all">All</option>
                  </select>
                </label>
                <label className="settings-card" style={{ padding: 8, gap: 4 }}>
                  <span className="muted" style={{ fontSize: 11 }}>{t(lang, "rmbSkill")}</span>
                  <select className="input" aria-label={t(lang, "rmbSkill")} value={String(settings.rmbSkillSlot)} onChange={(e) => patch({ rmbSkillSlot: Number(e.target.value) as RmbSkillSlot })}>
                    <option value="1">Slot 1</option>
                    <option value="2">Slot 2</option>
                    <option value="3">Slot 3</option>
                    <option value="4">Slot 4</option>
                  </select>
                </label>
              </div>
              <div className="field-label" style={{ margin: "4px 0 0" }}>{t(lang, "keybindings")}</div>
              {bindNotice && <div className="error-banner" role="alert">{bindNotice}</div>}
              <div className="settings-grid">
                {KEYBIND_ROWS.map((row) => {
                  const isListening = listeningKey === row.key;
                  return (
                    <div key={row.key} className="settings-row" style={{ padding: "4px 6px", background: "var(--bg-header)", borderRadius: "var(--radius-sm)", border: "1px solid var(--border-subtle)" }}>
                      <span style={{ fontSize: 11 }}>{row.label}</span>
                      <button
                        type="button"
                        className={`keybind-btn ${isListening ? "listening" : ""}`}
                        aria-label={`Bind ${row.label}`}
                        onClick={() => {
                          setBindNotice(null);
                          setListeningKey(isListening ? null : row.key);
                        }}
                      >
                        {isListening ? t(lang, "pressKeyHint") : formatKeybindLabel(settings.keybindings[row.key])}
                      </button>
                    </div>
                  );
                })}
              </div>
            </div>
          )}

          {tab === "audio" && (
            <div className="settings-card">
              <div className="settings-row">
                <span style={{ display: "inline-flex", alignItems: "center", gap: 6, fontSize: 12, fontWeight: 600 }}>
                  {muted ? <VolumeX size={14} /> : <Volume2 size={14} />}
                  {t(lang, "soundVolume")}
                </span>
                <span className="tabular" style={{ color: "var(--text-gold)", fontWeight: 600 }}>{percent}%</span>
              </div>
              <input
                type="range"
                min={0}
                max={100}
                step={1}
                value={percent}
                disabled={muted}
                aria-label={t(lang, "soundVolume")}
                onChange={(e) => handleVolumeChange(Number(e.target.value))}
                style={{ width: "100%", accentColor: "var(--border-gold)" }}
              />
              <div className="settings-row">
                <label style={{ display: "inline-flex", alignItems: "center", gap: 6, cursor: "pointer", fontSize: 12 }}>
                  <input type="checkbox" checked={muted} onChange={(e) => handleMuteChange(e.target.checked)} style={{ accentColor: "var(--border-gold)" }} />
                  {t(lang, "muteSfx")}
                </label>
                <button type="button" className="btn btn-sm" onClick={() => playSfx("SFX_LEVEL_UP")}>
                  <Play size={13} />
                  {t(lang, "testSound")}
                </button>
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

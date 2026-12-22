import { useState } from "react";
import { Globe, Play, Volume2, VolumeX, X } from "lucide-react";
import {
  getSoundSettings,
  playSfx,
  setSoundMuted,
  setSoundVolume,
} from "../game/soundEngine";
import { setSavedLang, t, type UiLang } from "../i18n/uiText";

interface Props {
  lang: UiLang;
  onLangChange: (lang: UiLang) => void;
  onClose: () => void;
}

const sectionStyle = {
  display: "flex",
  flexDirection: "column",
  gap: 8,
  padding: "10px 12px",
  background: "var(--bg-elevated)",
  border: "1px solid var(--border-subtle)",
  borderRadius: "var(--radius-sm)",
} as const;

const rowStyle = {
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  gap: 10,
} as const;

const labelStyle = {
  display: "inline-flex",
  alignItems: "center",
  gap: 6,
  color: "var(--text-secondary)",
  fontSize: 12,
  fontWeight: 600,
} as const;

export function SettingsDrawer({ lang, onLangChange, onClose }: Props) {
  const [volume, setVolume] = useState(() => getSoundSettings().volume);
  const [muted, setMuted] = useState(() => getSoundSettings().muted);

  const percent = Math.round(volume * 100);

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

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <div className="drawer-panel" onClick={(e) => e.stopPropagation()}>
        <div className="drawer-header">
          <h2>{t(lang, "settings")}</h2>
          <button
            type="button"
            className="btn btn-icon"
            onClick={onClose}
            aria-label={t(lang, "close")}
          >
            <X size={16} />
          </button>
        </div>

        <div className="drawer-body">
          <div style={sectionStyle}>
            <div style={rowStyle}>
              <span style={labelStyle}>
                {muted ? <VolumeX size={14} /> : <Volume2 size={14} />}
                {t(lang, "soundVolume")}
              </span>
              <span className="tabular" style={{ color: "var(--text-gold)", fontWeight: 600 }}>
                {percent}%
              </span>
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
            <div style={rowStyle}>
              <label style={{ ...labelStyle, cursor: "pointer" }}>
                <input
                  type="checkbox"
                  checked={muted}
                  onChange={(e) => handleMuteChange(e.target.checked)}
                  style={{ accentColor: "var(--border-gold)" }}
                />
                {t(lang, "muteSfx")}
              </label>
              <button
                type="button"
                className="btn"
                onClick={() => playSfx("SFX_LEVEL_UP")}
              >
                <Play size={13} />
                {t(lang, "testSound")}
              </button>
            </div>
          </div>

          <div style={sectionStyle}>
            <span style={labelStyle}>
              <Globe size={14} />
              {t(lang, "language")}
            </span>
            <div style={{ display: "flex", gap: 6 }}>
              <button
                type="button"
                className={`btn ${lang === "en" ? "btn-primary" : ""}`}
                aria-pressed={lang === "en"}
                onClick={() => handleLangChange("en")}
              >
                English
              </button>
              <button
                type="button"
                className={`btn ${lang === "vi" ? "btn-primary" : ""}`}
                aria-pressed={lang === "vi"}
                onClick={() => handleLangChange("vi")}
              >
                Tiếng Việt
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

import { useCallback, useEffect, useState, type FormEvent } from "react";
import { Globe, LogOut, Play, Plus, RefreshCw, Shield, Swords, Trash2 } from "lucide-react";
import { api, ApiError } from "../api/client";
import type { CatalogResponse, ChannelSummaryDto, CharacterSummaryDto, EnterWorldResponse, UserProfileDto } from "../api/types";
import { getHeroPortraitUrl } from "../game/assetLoader";
import { getArchetypeLabel, getAreaDisplayName } from "../game/displayNames";
import { setSavedLang, t, type UiLang } from "../i18n/uiText";
import { ConfirmModal } from "./hud/ConfirmModal";
import { LoadingScreen } from "./LoadingScreen";

interface Props {
  user: UserProfileDto;
  lang: UiLang;
  catalog: CatalogResponse | null;
  onLangChange: (lang: UiLang) => void;
  onEnterWorld: (session: EnterWorldResponse) => void;
  onOpenAdmin?: () => void;
  onLogout: () => void;
}

const APPEARANCES = ["ASHWALKER_MALE", "ASHWALKER_FEMALE"] as const;

export function CharacterSelectScreen({
  user,
  lang,
  catalog,
  onLangChange,
  onEnterWorld,
  onOpenAdmin,
  onLogout,
}: Props) {
  const [characters, setCharacters] = useState<CharacterSummaryDto[]>([]);
  const [channels, setChannels] = useState<ChannelSummaryDto[]>([]);
  const [selectedChannelId, setSelectedChannelId] = useState("");
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [entering, setEntering] = useState(false);

  const [name, setName] = useState("");
  const [archetype, setArchetype] = useState<string>("ASHWALKER_MALE");
  const [sandbox, setSandbox] = useState(false);
  const [creating, setCreating] = useState(false);
  const [createError, setCreateError] = useState<string | null>(null);
  const [pendingDelete, setPendingDelete] = useState<CharacterSummaryDto | null>(null);

  const loadCharacters = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [list, realms] = await Promise.all([api.listCharacters(), api.listChannels()]);
      setCharacters(list);
      setChannels(realms);
      setSelectedChannelId((current) =>
        current && realms.some((c) => c.id === current && c.loadStatus !== "Full")
          ? current
          : realms.find((c) => c.loadStatus !== "Full")?.id ?? ""
      );
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Failed to load characters.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadCharacters();
  }, [loadCharacters]);

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    setCreateError(null);
    setCreating(true);
    try {
      await api.createCharacter(name.trim(), archetype, sandbox);
      setName("");
      await loadCharacters();
    } catch (err) {
      setCreateError(err instanceof ApiError ? err.message : "Creation failed.");
    } finally {
      setCreating(false);
    }
  }

  async function handlePlay(charId: string) {
    setBusyId(charId);
    setEntering(true);
    setError(null);
    try {
      const entered = await api.enterWorld(charId, selectedChannelId || undefined);
      onEnterWorld(entered);
    } catch (err) {
      setEntering(false);
      setError(err instanceof ApiError ? err.message : "Could not enter world instance.");
    } finally {
      setBusyId(null);
    }
  }

  async function confirmDelete(char: CharacterSummaryDto) {
    setPendingDelete(null);
    setBusyId(char.id);
    setError(null);
    try {
      await api.deleteCharacter(char.id);
      await loadCharacters();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Delete failed.");
    } finally {
      setBusyId(null);
    }
  }

  const pickLang = (next: UiLang) => {
    setSavedLang(next);
    onLangChange(next);
  };

  return (
    <div className="screen-center roster-screen">
      <div className="roster-shell">
        <div className="panel-ornate roster-header">
          <div className="inline-icon-row">
            <Swords size={20} color="var(--text-gold)" />
            <div>
              <h1 className="roster-title">{t(lang, "characterRoster")}</h1>
              <div className="muted small-label">
                {t(lang, "signedInAs")} {user.username}
              </div>
            </div>
          </div>
          <div className="inline-icon-row wrap">
            <div className="filter-pills" aria-label={t(lang, "language")}>
              <Globe size={13} color="var(--text-muted)" />
              <button type="button" className={`filter-pill ${lang === "en" ? "active" : ""}`} onClick={() => pickLang("en")}>EN</button>
              <button type="button" className={`filter-pill ${lang === "vi" ? "active" : ""}`} onClick={() => pickLang("vi")}>VI</button>
            </div>
            {onOpenAdmin && user.role === "Admin" && (
              <button type="button" className="btn" onClick={onOpenAdmin}>
                <Shield size={15} /> {t(lang, "adminOps")}
              </button>
            )}
            <button type="button" className="btn" onClick={() => void loadCharacters()}>
              <RefreshCw size={15} /> {t(lang, "refresh")}
            </button>
            <button type="button" className="btn" onClick={onLogout}>
              <LogOut size={15} /> {t(lang, "signOut")}
            </button>
          </div>
        </div>

        <div className="roster-grid">
          <section className="panel channel-select-panel">
            <h2>{t(lang, "realmChannels")}</h2>
            <div className="realm-grid">
              {channels.map((channel) => (
                <button
                  type="button"
                  key={channel.id}
                  disabled={channel.loadStatus === "Full"}
                  aria-pressed={selectedChannelId === channel.id}
                  className={`realm-card ${selectedChannelId === channel.id ? "active" : ""}`}
                  onClick={() => setSelectedChannelId(channel.id)}
                >
                  <strong>{channel.code}</strong>
                  <span>{channel.name}</span>
                  <small>{channel.region} - <b>{channel.kind}</b></small>
                  <span className="tabular">{channel.onlinePlayers} / {channel.maxPlayers}</span>
                  <i className={`load-${channel.loadStatus.toLowerCase()}`}>{channel.loadStatus}</i>
                </button>
              ))}
            </div>
          </section>

          <section className="panel roster-card-panel">
            <h2 className="roster-card-title">{t(lang, "yourCharacters")}</h2>

            {error && (
              <div className="error-banner drawer-section-head" role="alert">
                <span>{error}</span>
                <button type="button" className="btn btn-sm" onClick={() => void loadCharacters()}>
                  {t(lang, "retry")}
                </button>
              </div>
            )}

            {loading ? (
              <div className="char-list">
                <div className="skeleton-row" />
                <div className="skeleton-row" />
              </div>
            ) : characters.length === 0 ? (
              <div className="muted empty-copy">{t(lang, "noCharactersYet")}</div>
            ) : (
              <div className="char-list">
                {characters.map((c) => (
                  <div className="char-card" key={c.id}>
                    <div className="char-identity">
                      <span className="class-emblem">
                        <img className="roster-avatar" src={getHeroPortraitUrl(c.archetype)} alt={getArchetypeLabel(c.archetype, lang)} />
                      </span>
                      <div>
                        <div className="slot-item-name">{c.name}</div>
                        <div className="muted tabular small-label">
                          Lv.{c.level} {getArchetypeLabel(c.archetype, lang)} - {getAreaDisplayName(c.currentAreaId, catalog)}
                        </div>
                      </div>
                    </div>
                    <div className="inline-icon-row">
                      <button
                        type="button"
                        className="btn btn-primary"
                        disabled={busyId === c.id}
                        onClick={() => void handlePlay(c.id)}
                      >
                        <Play size={14} /> {busyId === c.id ? t(lang, "entering") : t(lang, "play")}
                      </button>
                      <button
                        type="button"
                        className="btn btn-danger btn-icon"
                        disabled={busyId === c.id}
                        aria-label={`${t(lang, "deleteCharTitle")} ${c.name}`}
                        onClick={() => setPendingDelete(c)}
                      >
                        <Trash2 size={14} />
                      </button>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </section>

          <form className="panel roster-card-panel" onSubmit={handleCreate}>
            <h2 className="roster-card-title">{t(lang, "createCharacter")}</h2>

            <div>
              <label className="field-label" htmlFor="char-name">{t(lang, "characterName")}</label>
              <input
                id="char-name"
                className="input"
                type="text"
                value={name}
                onChange={(e) => setName(e.target.value)}
                minLength={2}
                maxLength={24}
                required
                placeholder="Ashblade"
              />
            </div>

            <div>
              <span className="field-label">{t(lang, "appearanceLabel")}</span>
              <div className="archetype-grid" role="group" aria-label={t(lang, "appearanceLabel")}>
                {APPEARANCES.map((id) => (
                  <button
                    key={id}
                    type="button"
                    aria-pressed={archetype === id}
                    className={`archetype-card ${archetype === id ? "active" : ""}`}
                    onClick={() => setArchetype(id)}
                  >
                    <img className="roster-portrait-pick" src={getHeroPortraitUrl(id)} alt={getArchetypeLabel(id, lang)} />
                    <strong>{getArchetypeLabel(id, lang)}</strong>
                  </button>
                ))}
              </div>
              <div className="muted tiny-label">{t(lang, "appearanceHint")}</div>
            </div>

            <label className="inline-icon-row checkbox-row">
              <input type="checkbox" checked={sandbox} onChange={(e) => setSandbox(e.target.checked)} />
              <span>{t(lang, "sandboxStart")}</span>
            </label>

            {createError && <div className="error-banner" role="alert">{createError}</div>}

            <button className="btn btn-primary" type="submit" disabled={creating}>
              <Plus size={15} /> {t(lang, "createCharacter")}
            </button>
          </form>
        </div>
      </div>

      {pendingDelete && (
        <ConfirmModal
          lang={lang}
          danger
          title={t(lang, "deleteCharTitle")}
          message={`${t(lang, "deleteCharMsg")} ${pendingDelete.name}?`}
          confirmLabel={t(lang, "deleteCharTitle")}
          onCancel={() => setPendingDelete(null)}
          onConfirm={() => void confirmDelete(pendingDelete)}
        />
      )}

      {entering && <LoadingScreen overlay progress={0} label={t(lang, "loadingConnecting")} />}
    </div>
  );
}

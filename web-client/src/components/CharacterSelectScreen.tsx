import { useCallback, useEffect, useState, type FormEvent } from "react";
import { Play, Plus, Trash2, LogOut, RefreshCw, Swords, Shield } from "lucide-react";
import { api, ApiError } from "../api/client";
import type { CharacterSummaryDto, ChannelSummaryDto, EnterWorldResponse, UserProfileDto } from "../api/types";
import { getImageUrlForAsset } from "../game/assetLoader";
import { ConfirmModal } from "./hud/ConfirmModal";

interface Props {
  user: UserProfileDto;
  onEnterWorld: (session: EnterWorldResponse) => void;
  onOpenAdmin?: () => void;
  onLogout: () => void;
}

const APPEARANCES = [
  { id: "ASHWALKER_MALE", label: "Male Ashwalker", detail: "Classless · Fallglass Gems" },
  { id: "ASHWALKER_FEMALE", label: "Female Ashwalker", detail: "Classless · Fallglass Gems" },
] as const;

export function CharacterSelectScreen({ user, onEnterWorld, onOpenAdmin, onLogout }: Props) {
  const [characters, setCharacters] = useState<CharacterSummaryDto[]>([]);
  const [channels, setChannels] = useState<ChannelSummaryDto[]>([]);
  const [selectedChannelId, setSelectedChannelId] = useState("");
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [busyId, setBusyId] = useState<string | null>(null);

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
      setSelectedChannelId((current) => current && realms.some((c) => c.id === current && c.loadStatus !== "Full") ? current : (realms.find((c) => c.loadStatus !== "Full")?.id ?? ""));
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
    setError(null);
    try {
      const entered = await api.enterWorld(charId, selectedChannelId || undefined);
      onEnterWorld(entered);
    } catch (err) {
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

  return (
    <div className="screen-center" style={{ justifyContent: "flex-start" }}>
      <div className="roster-shell">
        <div className="panel-ornate roster-header">
          <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
            <Swords size={20} color="var(--text-gold)" />
            <div>
              <h1 style={{ margin: 0, fontSize: 18, color: "var(--text-gold)" }}>Character Roster</h1>
              <div className="muted" style={{ fontSize: 12 }}>
                Signed in as {user.username}
              </div>
            </div>
          </div>
          <div style={{ display: "flex", gap: 8 }}>
            {onOpenAdmin && user.role === "Admin" && (
              <button type="button" className="btn" onClick={onOpenAdmin}>
                <Shield size={15} />
                Admin Ops
              </button>
            )}
            <button type="button" className="btn" onClick={() => void loadCharacters()}>
              <RefreshCw size={15} />
              Refresh
            </button>
            <button type="button" className="btn" onClick={onLogout}>
              <LogOut size={15} />
              Sign Out
            </button>
          </div>
        </div>

        <div className="roster-grid">
          <section className="panel channel-select-panel">
            <h2>Realm Channels</h2>
            <div className="realm-grid">{channels.map((channel) => <button type="button" key={channel.id} disabled={channel.loadStatus === "Full"} aria-pressed={selectedChannelId === channel.id} className={`realm-card ${selectedChannelId === channel.id ? "active" : ""}`} onClick={() => setSelectedChannelId(channel.id)}><strong>{channel.code}</strong><span>{channel.name}</span><small>{channel.region} · <b>{channel.kind}</b></small><span className="tabular">{channel.onlinePlayers} / {channel.maxPlayers}</span><i className={`load-${channel.loadStatus.toLowerCase()}`}>{channel.loadStatus}</i></button>)}</div>
          </section>
          <section className="panel" style={{ padding: 16, display: "flex", flexDirection: "column", gap: 12 }}>
            <h2 style={{ margin: 0, fontSize: 14, color: "var(--text-gold)" }}>Your Characters</h2>

            {error && (
              <div className="error-banner" role="alert" style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8 }}>
                <span>{error}</span>
                <button type="button" className="btn" onClick={() => void loadCharacters()}>
                  Retry
                </button>
              </div>
            )}

            {loading ? (
              <div className="char-list">
                <div className="skeleton-row" />
                <div className="skeleton-row" />
              </div>
            ) : characters.length === 0 ? (
              <div className="muted" style={{ padding: "24px 0", textAlign: "center" }}>
                No characters yet. Forge your first Ashwalker on the right panel.
              </div>
            ) : (
              <div className="char-list">
                {characters.map((c) => (
                  <div className="char-card" key={c.id}>
                    <div className="char-identity">
                      <span className="class-emblem"><img src={getImageUrlForAsset("combatant", `HERO_${c.archetype.toUpperCase()}`)} alt={c.archetype} style={{ width: 32, height: 32, objectFit: "contain" }} /></span><div>
                      <div style={{ fontWeight: 600, fontSize: 14 }}>{c.name}</div>
                      <div className="muted tabular" style={{ fontSize: 12 }}>
                        Lv.{c.level} {c.archetype} · Area {c.currentAreaId}
                      </div>
                      </div>
                    </div>
                    <div style={{ display: "flex", gap: 6 }}>
                      <button
                        type="button"
                        className="btn btn-primary"
                        disabled={busyId === c.id}
                        onClick={() => void handlePlay(c.id)}
                      >
                        <Play size={14} />
                        {busyId === c.id ? "Entering..." : "Play"}
                      </button>
                      <button
                        type="button"
                        className="btn btn-danger btn-icon"
                        disabled={busyId === c.id}
                        aria-label={`Delete ${c.name}`}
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

          <form className="panel" style={{ padding: 16, display: "flex", flexDirection: "column", gap: 12 }} onSubmit={handleCreate}>
            <h2 style={{ margin: 0, fontSize: 14, color: "var(--text-gold)" }}>Create Character</h2>

            <div>
              <label className="field-label" htmlFor="char-name">
                Character Name
              </label>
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
              <span className="field-label">Appearance (Classless Ashwalker)</span>
              <div className="archetype-grid" role="group" aria-label="Character appearance">
                {APPEARANCES.map(({ id, label, detail }) => (
                  <button
                    key={id}
                    type="button"
                    aria-pressed={archetype === id}
                    className={`archetype-card ${archetype === id ? "active" : ""}`}
                    onClick={() => setArchetype(id)}
                  >
                    <img
                      src={getImageUrlForAsset("combatant", id === "ASHWALKER_FEMALE" ? "HERO_ASHWALKER_FEMALE" : "HERO_ASHWALKER_MALE")}
                      onError={(e) => {
                        e.currentTarget.src = getImageUrlForAsset("combatant", "HERO_ASHWALKER");
                      }}
                      alt={label}
                      style={{ width: 38, height: 38, objectFit: "contain" }}
                    />
                    <strong>{label}</strong>
                    <span>{detail}</span>
                  </button>
                ))}
              </div>
              <div className="muted" style={{ fontSize: 11, marginTop: 6 }}>
                No preset class. All skills are Fallglass Gems unlocked & linked freely via attributes.
              </div>
            </div>

            <label style={{ display: "flex", alignItems: "center", gap: 8, cursor: "pointer", fontSize: 12 }}>
              <input type="checkbox" checked={sandbox} onChange={(e) => setSandbox(e.target.checked)} />
              Start as Lv.24 Sandbox (all waypoints + endgame gear)
            </label>

            {createError && (
              <div className="error-banner" role="alert">
                {createError}
              </div>
            )}

            <button className="btn btn-primary" type="submit" disabled={creating}>
              <Plus size={15} />
              {creating ? "Creating..." : "Create Character"}
            </button>
          </form>
        </div>
      </div>
      {pendingDelete && (
        <ConfirmModal
          title="Delete Character"
          message={`Delete "${pendingDelete.name}" permanently? This action cannot be undone.`}
          confirmLabel="Delete"
          cancelLabel="Cancel"
          danger
          onConfirm={() => void confirmDelete(pendingDelete)}
          onCancel={() => setPendingDelete(null)}
        />
      )}
    </div>
  );
}

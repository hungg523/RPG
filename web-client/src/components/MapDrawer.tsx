import { useCallback, useEffect, useMemo, useState } from "react";
import {
  Compass,
  Home,
  Lock,
  RefreshCw,
  Shield,
  Skull,
  Users,
  X,
} from "lucide-react";
import { api, ApiError } from "../api/client";
import type {
  ActionWorldResponse,
  CatalogResponse,
  ChannelSummaryDto,
  InventoryAndBuildSnapshot,
  PartyDto,
  SwitchChannelResponse,
} from "../api/types";
import { getImageUrlForAsset } from "../game/assetLoader";
import { t, type UiLang } from "../i18n/uiText";
import { ContextMenu, type ContextMenuState } from "./ContextMenu";
import { WorldAtlasGraph, type AtlasFilter } from "./WorldAtlasGraph";

interface Props {
  instanceId: string;
  build: InventoryAndBuildSnapshot;
  catalog: CatalogResponse | null;
  onWorldUpdated: (res: ActionWorldResponse) => void;
  onClose: () => void;
  initialTab?: "atlas" | "channels";
  currentChannelId?: string;
  onChannelSwitched?: (res: SwitchChannelResponse) => void;
  party?: PartyDto | null;
  onWarped?: () => void;
  lang?: UiLang;
}

const FILTER_OPTIONS: AtlasFilter[] = ["all", "campaign", "endgame", "bosses"];

export function MapDrawer({
  instanceId,
  build,
  catalog,
  onWorldUpdated,
  onClose,
  initialTab = "atlas",
  currentChannelId,
  onChannelSwitched,
  party = null,
  onWarped,
  lang = "en",
}: Props) {
  const [tab, setTab] = useState(initialTab);
  const [channels, setChannels] = useState<ChannelSummaryDto[]>([]);
  const [tier, setTier] = useState(build.currentEndgameTier || 1);
  const [selectedAreaId, setSelectedAreaId] = useState(build.currentAreaId || "AR04");
  const [filter, setFilter] = useState<AtlasFilter>("all");
  const [searchTerm, setSearchTerm] = useState("");
  const [previewFailed, setPreviewFailed] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [ctxMenu, setCtxMenu] = useState<ContextMenuState | null>(null);

  const loadChannels = useCallback(async () => {
    try {
      setChannels(await api.listChannels());
    } catch {
      setError("Could not load channels.");
    }
  }, []);

  useEffect(() => {
    void loadChannels();
  }, [loadChannels]);

  useEffect(() => {
    if (tab === "channels") void loadChannels();
  }, [tab, loadChannels]);

  useEffect(() => {
    setPreviewFailed(false);
  }, [selectedAreaId]);

  const maps = useMemo(() => catalog?.maps ?? [], [catalog?.maps]);
  const currentChannel = useMemo(
    () => channels.find((c) => c.id === currentChannelId) ?? channels[0] ?? null,
    [channels, currentChannelId]
  );

  const quieterChannel = useMemo(() => {
    if (!currentChannel) return null;
    if (currentChannel.loadStatus !== "Crowded" && currentChannel.loadStatus !== "Full") {
      return null;
    }
    const candidates = channels
      .filter((c) => c.id !== currentChannel.id && c.loadStatus !== "Full")
      .sort((a, b) => a.onlinePlayers - b.onlinePlayers);
    return candidates[0] ?? null;
  }, [channels, currentChannel]);

  const selectedMap = useMemo(
    () => maps.find((m) => m.id === selectedAreaId) ?? maps.find((m) => m.id === build.currentAreaId) ?? maps[0] ?? null,
    [maps, selectedAreaId, build.currentAreaId]
  );

  async function switchChannel(id: string) {
    setBusy(true);
    setError(null);
    try {
      const res = await api.switchChannel(instanceId, id);
      onChannelSwitched?.(res);
      onClose();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Channel switch failed.");
    } finally {
      setBusy(false);
    }
  }

  async function travel(areaId: string) {
    setBusy(true);
    setError(null);
    try {
      const res = await api.travelWaypoint(instanceId, areaId, tier);
      onWorldUpdated(res);
      onClose();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Waypoint travel failed.");
    } finally {
      setBusy(false);
    }
  }

  async function newInstance(areaId: string) {
    setBusy(true);
    setError(null);
    try {
      const res = await api.openNewInstance(instanceId, areaId, tier);
      onWorldUpdated(res);
      onClose();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Failed to open new map instance.");
    } finally {
      setBusy(false);
    }
  }

  async function warpToLeader() {
    setBusy(true);
    setError(null);
    try {
      const res = await api.warpToLeader(instanceId);
      onChannelSwitched?.(res);
      onWarped?.();
      onClose();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Warp to leader failed.");
    } finally {
      setBusy(false);
    }
  }

  function levelToneClass(recLevel: number): string {
    const diff = recLevel - build.level;
    if (diff <= -3) return "level-easy";
    if (diff >= 3) return "level-danger";
    return "level-match";
  }

  function kindLabel(m: CatalogResponse["maps"][number]): string {
    if (m.isHub ?? m.id === "AR04") return t(lang, "townHub");
    if (m.isPinnacle ?? (m.id === "AR12" || m.id === "AR13")) return t(lang, "pinnacle");
    return m.kind;
  }

  function filterLabel(f: AtlasFilter): string {
    switch (f) {
      case "campaign":
        return t(lang, "filterCampaign");
      case "endgame":
        return t(lang, "filterEndgame");
      case "bosses":
        return t(lang, "filterBosses");
      default:
        return t(lang, "filterAll");
    }
  }

  const hubAreaId = useMemo(() => maps.find((m) => m.isHub)?.id ?? "AR04", [maps]);
  const hubUnlocked = build.unlockedWaypointIds.includes(hubAreaId);
  const partyMembers = party?.members ?? [];
  const selectedUnlocked = selectedMap ? build.unlockedWaypointIds.includes(selectedMap.id) : false;
  const selectedIsCurrent = selectedMap ? build.currentAreaId === selectedMap.id : false;
  const selectedCleared = selectedMap ? build.clearedAreaIds.includes(selectedMap.id) : false;
  const selectedOnline = selectedMap ? currentChannel?.areaPopulation[selectedMap.id] ?? 0 : 0;
  const selectedPartyMembers = selectedMap
    ? partyMembers.filter((pm) => pm.areaId === selectedMap.id)
    : [];
  const canWarpToLeaderHere = Boolean(
    selectedMap &&
      selectedMap.id !== build.currentAreaId &&
      selectedPartyMembers.some((pm) => pm.isLeader && pm.characterId !== build.characterId)
  );

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <div className="drawer-panel atlas-drawer-panel" onClick={(e) => e.stopPropagation()}>
        <div className="drawer-header">
          <h2>Waypoints &amp; World Map</h2>
          <button type="button" className="btn btn-icon" onClick={onClose} aria-label={t(lang, "close")}>
            <X size={16} />
          </button>
        </div>

        <div className="drawer-body">
          <div className="drawer-tabs" role="tablist">
            <button
              type="button"
              role="tab"
              aria-selected={tab === "atlas"}
              className={`drawer-tab ${tab === "atlas" ? "active" : ""}`}
              onClick={() => setTab("atlas")}
            >
              <Compass size={14} />
              {t(lang, "worldAtlas")}
            </button>
            <button
              type="button"
              role="tab"
              aria-selected={tab === "channels"}
              className={`drawer-tab ${tab === "channels" ? "active" : ""}`}
              onClick={() => setTab("channels")}
            >
              <Users size={14} />
              {t(lang, "channels")}
            </button>
          </div>

          {error && <div className="error-banner" role="alert">{error}</div>}

          {tab === "channels" ? (
            <>
              <button type="button" className="btn" onClick={() => void loadChannels()}>
                <RefreshCw size={14} /> {t(lang, "refresh")}
              </button>
              {channels.map((c) => {
                const isCurrent = c.id === currentChannelId;
                const pct = Math.max(0, Math.min(100, (c.onlinePlayers / Math.max(1, c.maxPlayers)) * 100));
                return (
                  <div className={`channel-card ${isCurrent ? "current" : ""}`} key={c.id}>
                    <div className="drawer-section-head">
                      <div>
                        <strong>{c.code} · {c.name}</strong>{" "}
                        {isCurrent && <span className="badge">{t(lang, "current")}</span>}
                      </div>
                      <span className={`badge tabular load-${c.loadStatus.toLowerCase()}`}>
                        {c.onlinePlayers}/{c.maxPlayers}
                      </span>
                    </div>
                    <div className="channel-load-track">
                      <div className={`channel-load-fill load-${c.loadStatus.toLowerCase()}`} style={{ width: `${pct}%` }} />
                    </div>
                    <div className="muted tabular" style={{ fontSize: 11 }}>
                      {c.region} · {c.onlinePlayers}/{c.maxPlayers} · {c.loadStatus}
                    </div>
                    <div className="area-pop-tags">
                      {Object.entries(c.areaPopulation).map(([id, n]) => (
                        <span className="badge tabular" key={id}>{id}: {n}</span>
                      ))}
                    </div>
                    <button
                      type="button"
                      className="btn btn-primary"
                      disabled={busy || isCurrent || c.loadStatus === "Full"}
                      onClick={() => void switchChannel(c.id)}
                    >
                      <Users size={14} /> {t(lang, "switchChannel")}
                    </button>
                  </div>
                );
              })}
            </>
          ) : (
            <>
              <div className="atlas-toolbar">
                <div className="filter-pills" role="group" aria-label="Filter world map">
                  {FILTER_OPTIONS.map((f) => (
                    <button
                      key={f}
                      type="button"
                      className={`filter-pill ${filter === f ? "active" : ""}`}
                      onClick={() => setFilter(f)}
                    >
                      {filterLabel(f)}
                    </button>
                  ))}
                </div>
                <div style={{ display: "flex", alignItems: "center", gap: 6, flexWrap: "wrap" }}>
                  <input
                    className="input"
                    style={{ maxWidth: 190, padding: "4px 8px" }}
                    aria-label={t(lang, "searchMaps")}
                    placeholder={t(lang, "searchMaps")}
                    value={searchTerm}
                    onChange={(e) => setSearchTerm(e.target.value)}
                  />
                  <button
                    type="button"
                    className="btn btn-sm"
                    disabled={busy || build.currentAreaId === hubAreaId || !hubUnlocked}
                    onClick={() => void travel(hubAreaId)}
                  >
                    <Home size={13} />
                    {t(lang, "returnToHub")}
                  </button>
                </div>
              </div>

              {quieterChannel && currentChannel && (
                <div className="panel" style={{ padding: "7px 10px", display: "flex", alignItems: "center", justifyContent: "space-between", gap: 8 }}>
                  <span className="muted tabular" style={{ fontSize: 12 }}>
                    {currentChannel.code} ({currentChannel.loadStatus}: {currentChannel.onlinePlayers}/{currentChannel.maxPlayers}) →{" "}
                    <strong>{quieterChannel.code}</strong> ({quieterChannel.onlinePlayers}/{quieterChannel.maxPlayers})
                  </span>
                  <button
                    type="button"
                    className="btn btn-sm btn-primary"
                    disabled={busy}
                    onClick={() => void switchChannel(quieterChannel.id)}
                  >
                    {t(lang, "switchQuieterChannel")}
                  </button>
                </div>
              )}

              <div className="atlas-layout">
                <WorldAtlasGraph
                  maps={maps}
                  selectedAreaId={selectedMap?.id ?? build.currentAreaId}
                  currentAreaId={build.currentAreaId}
                  unlockedWaypointIds={build.unlockedWaypointIds}
                  clearedAreaIds={build.clearedAreaIds}
                  playerLevel={build.level}
                  areaPopulation={currentChannel?.areaPopulation ?? {}}
                  partyMembers={partyMembers}
                  filter={filter}
                  searchTerm={searchTerm}
                  lang={lang}
                  onSelectArea={setSelectedAreaId}
                  onNodeContextMenu={(areaId, clientX, clientY) => {
                    setSelectedAreaId(areaId);
                    const nodeMap = maps.find((m) => m.id === areaId);
                    const unlocked = build.unlockedWaypointIds.includes(areaId);
                    setCtxMenu({
                      x: clientX,
                      y: clientY,
                      title: nodeMap ? `${nodeMap.id} · ${nodeMap.name}` : areaId,
                      entries: [
                        {
                          kind: "action",
                          id: "travel",
                          label: unlocked ? t(lang, "travelShared") : t(lang, "locked"),
                          icon: unlocked ? <Compass size={13} /> : <Lock size={13} />,
                          disabled: busy || !unlocked,
                          onSelect: () => void travel(areaId),
                        },
                        {
                          kind: "action",
                          id: "private",
                          label: t(lang, "openPrivate"),
                          icon: <RefreshCw size={13} />,
                          disabled: busy || !unlocked,
                          onSelect: () => void newInstance(areaId),
                        },
                        { kind: "separator", id: "sep" },
                        {
                          kind: "action",
                          id: "hub",
                          label: t(lang, "returnToHub"),
                          icon: <Home size={13} />,
                          disabled: busy || build.currentAreaId === hubAreaId || !hubUnlocked,
                          onSelect: () => void travel(hubAreaId),
                        },
                        {
                          kind: "action",
                          id: "inspect",
                          label: t(lang, "mapDetails"),
                          onSelect: () => setSelectedAreaId(areaId),
                        },
                      ],
                    });
                  }}
                />

                <aside className="atlas-inspector" aria-label={t(lang, "mapDetails")}>
                  {selectedMap ? (
                    <>
                      <div className="atlas-preview-wrap">
                        {!previewFailed && (
                          <img
                            className="atlas-preview-img"
                            src={getImageUrlForAsset("tileset", selectedMap.id)}
                            alt={selectedMap.name}
                            onError={() => setPreviewFailed(true)}
                          />
                        )}
                        <div className="atlas-preview-overlay">
                          <div style={{ minWidth: 0 }}>
                            <div style={{ fontWeight: 700, fontSize: 13 }}>
                              {selectedMap.id} · {selectedMap.name}
                            </div>
                          </div>
                          <span className="badge">{kindLabel(selectedMap)}</span>
                        </div>
                      </div>

                      <div className="atlas-meta-grid tabular">
                        <div className="stat-cell">
                          <div className="label">Lv</div>
                          <div className={`value ${levelToneClass(selectedMap.recommendedLevel)}`}>
                            Lv.{selectedMap.recommendedLevel}
                          </div>
                        </div>
                        <div className="stat-cell">
                          <div className="label">{t(lang, "onlineHere")}</div>
                          <div className="value">{selectedOnline}</div>
                        </div>
                        <div className="stat-cell">
                          <div className="label">Tileset</div>
                          <div className="value" style={{ fontSize: 12 }}>
                            {selectedMap.tileset}
                            {selectedMap.layout ? ` · ${selectedMap.layout}` : ""}
                          </div>
                        </div>
                        <div className="stat-cell">
                          <div className="label">Boss</div>
                          <div className="value" style={{ fontSize: 12, display: "flex", alignItems: "center", gap: 4 }}>
                            {selectedMap.bossId ? (
                              selectedCleared ? (
                                <>
                                  <Shield size={13} color="var(--beneficial-teal)" />
                                  <span style={{ color: "var(--beneficial-teal)" }}>{t(lang, "bossCleared")}</span>
                                </>
                              ) : (
                                <>
                                  <Skull size={13} color="var(--text-danger)" />
                                  <span style={{ color: "var(--text-danger)" }}>{t(lang, "bossActive")} ({selectedMap.bossId})</span>
                                </>
                              )
                            ) : (
                              <span className="muted">—</span>
                            )}
                          </div>
                        </div>
                      </div>

                      {selectedPartyMembers.length > 0 && (
                        <div style={{ display: "flex", flexDirection: "column", gap: 5 }}>
                          <div className="field-label" style={{ margin: 0 }}>{t(lang, "partyHere")}</div>
                          <div style={{ display: "flex", flexWrap: "wrap", gap: 4 }}>
                            {selectedPartyMembers.map((pm) => (
                              <span key={pm.characterId} className="badge">
                                {pm.name} (Lv.{pm.level})
                              </span>
                            ))}
                          </div>
                          {canWarpToLeaderHere && (
                            <button
                              type="button"
                              className="btn btn-sm btn-primary"
                              disabled={busy}
                              onClick={() => void warpToLeader()}
                            >
                              {t(lang, "warpToLeader")}
                            </button>
                          )}
                        </div>
                      )}

                      {(selectedMap.exits?.length ?? 0) > 0 && (
                        <div style={{ display: "flex", flexDirection: "column", gap: 5 }}>
                          <div className="field-label" style={{ margin: 0 }}>{t(lang, "connections")}</div>
                          <div className="filter-pills">
                            {selectedMap.exits?.map((exitId) => (
                              <button
                                key={exitId}
                                type="button"
                                className={`filter-pill ${exitId === selectedAreaId ? "active" : ""}`}
                                onClick={() => setSelectedAreaId(exitId)}
                              >
                                {exitId}
                              </button>
                            ))}
                          </div>
                        </div>
                      )}

                      {(selectedMap.kind === "EndgameMap" || build.highestTierUnlocked > 1) && (
                        <label style={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: 8 }}>
                          <span className="field-label" style={{ margin: 0 }}>{t(lang, "endgameTier")}</span>
                          <select
                            className="input"
                            aria-label={t(lang, "endgameTier")}
                            style={{ width: 96, padding: "4px 8px" }}
                            value={tier}
                            onChange={(e) => setTier(Number(e.target.value))}
                          >
                            {Array.from({ length: Math.max(1, build.highestTierUnlocked) }, (_, i) => i + 1).map((n) => (
                              <option key={n} value={n}>Tier {n}</option>
                            ))}
                          </select>
                        </label>
                      )}

                      <div className="atlas-actions">
                        <button
                          type="button"
                          className="btn btn-primary"
                          disabled={busy || !selectedUnlocked}
                          onClick={() => void travel(selectedMap.id)}
                        >
                          {selectedUnlocked ? <Compass size={14} /> : <Lock size={14} />}
                          {!selectedUnlocked
                            ? t(lang, "locked")
                            : selectedIsCurrent
                              ? `${t(lang, "here")} · ${t(lang, "travelShared")}`
                              : t(lang, "travelShared")}
                        </button>
                        <button
                          type="button"
                          className="btn"
                          disabled={busy || !selectedUnlocked}
                          onClick={() => void newInstance(selectedMap.id)}
                        >
                          <RefreshCw size={14} />
                          {t(lang, "openPrivate")}
                        </button>
                      </div>
                    </>
                  ) : (
                    <div className="muted">{t(lang, "noItems")}</div>
                  )}
                </aside>
              </div>
            </>
          )}
        </div>
      </div>
      <ContextMenu menu={ctxMenu} onClose={() => setCtxMenu(null)} />
    </div>
  );
}

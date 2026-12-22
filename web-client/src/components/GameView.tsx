import { useCallback, useEffect, useRef, useState } from "react";
import { Backpack, User, Map as MapIcon, LogOut, Skull, Shield, Users, MessageCircle, Send, Trophy, Settings, Cloud, CloudOff } from "lucide-react";
import { api } from "../api/client";
import { GameHubClient } from "../api/gameHub";
import type {
  ActionWorldResponse,
  CatalogResponse,
  EnterWorldResponse,
  InventoryAndBuildSnapshot,
  MapTerrainSnapshot,
  WorldTickSnapshot,
  ChannelChatMessageDto,
  PartyDto,
  PartyInviteDto,
} from "../api/types";
import { getImageUrlForAsset } from "../game/assetLoader";
import { createRenderState, getCameraCenter, renderArena, screenToWorld } from "../game/isoRenderer";
import { renderMinimap } from "../game/minimapRenderer";
import { playAudioEventsDelta } from "../game/soundEngine";
import { getSavedLang, t, type UiLang } from "../i18n/uiText";
import { CharacterDrawer } from "./CharacterDrawer";
import { InventoryDrawer } from "./InventoryDrawer";
import { MapDrawer } from "./MapDrawer";
import { PartyHud } from "./PartyHud";
import { SettingsDrawer } from "./SettingsDrawer";
import { SocialEconomyDrawer } from "./SocialEconomyDrawer";

type DrawerKind = null | "inventory" | "character" | "map" | "economy" | "settings";

interface Props {
  initialSession: EnterWorldResponse;
  userId: string;
  catalog: CatalogResponse | null;
  onExitToRoster: () => void;
}

export function GameView({ initialSession, userId, catalog, onExitToRoster }: Props) {
  const instanceId = initialSession.instanceId;
  const [terrain, setTerrain] = useState<MapTerrainSnapshot>(initialSession.mapTerrain);
  const [tick, setTick] = useState<WorldTickSnapshot>(initialSession.worldTick);
  const [build, setBuild] = useState<InventoryAndBuildSnapshot>(initialSession.build);
  const [connected, setConnected] = useState(false);
  const [drawer, setDrawer] = useState<DrawerKind>(null);
  const [toast, setToast] = useState<string>(initialSession.worldTick.lastStatusToast);
  const [chat, setChat] = useState<ChannelChatMessageDto[]>(initialSession.recentChat ?? []);
  const [chatOpen, setChatOpen] = useState(false);
  const [unreadChat, setUnreadChat] = useState(0);
  const [pendingPayoutCount, setPendingPayoutCount] = useState(0);
  const [chatScope, setChatScope] = useState<"Channel" | "Area">("Channel");
  const [chatText, setChatText] = useState("");
  const [mapTab, setMapTab] = useState<"atlas" | "channels">("atlas");
  const [lang, setLang] = useState<UiLang>(() => getSavedLang());
  const [party, setParty] = useState<PartyDto | null>(null);
  const [pendingInvites, setPendingInvites] = useState<PartyInviteDto[]>([]);
  const prevAudioRef = useRef<string[]>(initialSession.worldTick.recentAudioVfx ?? []);
  const chatOpenRef = useRef(false);
  const lastUiCommitMsRef = useRef(0);
  const isDraggingMoveRef = useRef(false);
  const lastDragMoveMsRef = useRef(0);
  const lastCommittedTickRef = useRef<WorldTickSnapshot>(initialSession.worldTick);

  useEffect(() => {
    void api.listPendingPayouts().then((items) => setPendingPayoutCount(items.length)).catch(() => {});
  }, []);

  function toggleChat() {
    setChatOpen((open) => {
      const next = !open;
      chatOpenRef.current = next;
      if (next) setUnreadChat(0);
      return next;
    });
  }

  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const minimapRef = useRef<HTMLCanvasElement | null>(null);
  const hubRef = useRef<GameHubClient | null>(null);
  const terrainRef = useRef<MapTerrainSnapshot>(terrain);
  const tickRef = useRef<WorldTickSnapshot>(tick);
  const renderStateRef = useRef(createRenderState());

  useEffect(() => {
    terrainRef.current = terrain;
  }, [terrain]);

  const refreshBuild = useCallback(async () => {
    try {
      const state = await api.getInstanceState(instanceId);
      setBuild(state.build);
    } catch {
      // ignore transient poll failures
    }
  }, [instanceId]);

  useEffect(() => {
    const hub = new GameHubClient();
    hubRef.current = hub;
    void hub
      .connect(instanceId, {
        onMapTerrain: (snap) => {
          terrainRef.current = snap;
          setTerrain(snap);
        },
        onWorldTick: (snap) => {
          playAudioEventsDelta(prevAudioRef.current, snap.recentAudioVfx ?? []);
          prevAudioRef.current = snap.recentAudioVfx ?? [];
          tickRef.current = snap;

          const prev = lastCommittedTickRef.current;
          const prevBoss = prev.monsters.some((m) => m.kind === "Boss" && m.health > 0);
          const nextBoss = snap.monsters.some((m) => m.kind === "Boss" && m.health > 0);
          const urgent =
            prev.player.isAlive !== snap.player.isAlive ||
            Math.ceil(prev.player.respawnGraceRemainingSeconds ?? 0) !== Math.ceil(snap.player.respawnGraceRemainingSeconds ?? 0) ||
            prev.areaSeed !== snap.areaSeed ||
            prev.player.level !== snap.player.level ||
            (prev.otherPlayers?.length ?? 0) !== (snap.otherPlayers?.length ?? 0) ||
            prev.lastStatusToast !== snap.lastStatusToast ||
            prevBoss !== nextBoss;

          if (urgent || performance.now() - lastUiCommitMsRef.current >= 95) {
            lastUiCommitMsRef.current = performance.now();
            lastCommittedTickRef.current = snap;
            setTick(snap);
            if (snap.lastStatusToast) setToast(snap.lastStatusToast);
          }
        },
        onNavigateScreen: (screen) => {
          if (screen === "Inventory") {
            void refreshBuild();
            setDrawer("inventory");
          } else if (screen === "Map") {
            void refreshBuild();
            setDrawer("map");
          }
        },
        onConnectionChanged: setConnected,
        onChatMessage: (message) => {
          setChat((old) => [...old.filter((m) => m.id !== message.id), message].slice(-60));
          if (!chatOpenRef.current) setUnreadChat((count) => count + 1);
        },
        onPartyUpdated: (nextParty) => {
          setParty(nextParty);
          if (nextParty) {
            setPendingInvites((prev) => prev.filter((i) => i.partyId !== nextParty.partyId));
          }
        },
        onPartyInvite: (invite) => {
          setPendingInvites((prev) => [...prev.filter((i) => i.inviteId !== invite.inviteId), invite]);
          setToast(`${invite.fromName} invited you to a party.`);
        },
      })
      .catch(() => {
        setToast("WebSocket connection failed. Retrying...");
        setConnected(false);
      });

    return () => {
      void hub.disconnect();
      hubRef.current = null;
    };
  }, [instanceId, refreshBuild]);

  // 60fps animation loop with snapshot interpolation
  useEffect(() => {
    let rafId = 0;
    let lastTime = performance.now();
    let elapsed = 0;

    const frame = (now: number) => {
      const dt = Math.min(0.05, Math.max(0.001, (now - lastTime) / 1000));
      lastTime = now;
      elapsed += dt;

      const canvas = canvasRef.current;
      if (canvas) {
        const dpr = Math.min(2, window.devicePixelRatio || 1);
        const w = canvas.clientWidth;
        const h = canvas.clientHeight;
        if (canvas.width !== Math.floor(w * dpr) || canvas.height !== Math.floor(h * dpr)) {
          canvas.width = Math.floor(w * dpr);
          canvas.height = Math.floor(h * dpr);
        }
        const ctx = canvas.getContext("2d");
        if (ctx) {
          ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
          renderArena(ctx, w, h, dt, elapsed, terrainRef.current, tickRef.current, renderStateRef.current);
        }
      }

      const mini = minimapRef.current;
      if (mini) {
        const mctx = mini.getContext("2d");
        if (mctx) {
          renderMinimap(mctx, mini.width, mini.height, terrainRef.current, tickRef.current);
        }
      }

      rafId = requestAnimationFrame(frame);
    };

    rafId = requestAnimationFrame(frame);
    return () => cancelAnimationFrame(rafId);
  }, []);

  // Keyboard shortcuts (guarding inputs and Vietnamese IME composition)
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.isComposing || e.keyCode === 229) return;
      const tag = (e.target as HTMLElement | null)?.tagName;
      if (tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT") return;

      const key = e.key.toLowerCase();
      if (key === "escape") {
        setDrawer(null);
      } else if (key === "i") {
        void refreshBuild();
        setDrawer((prev) => (prev === "inventory" ? null : "inventory"));
      } else if (key === "p" || key === "c") {
        void refreshBuild();
        setDrawer((prev) => (prev === "character" ? null : "character"));
      } else if (key === "m") {
        void refreshBuild();
        setDrawer((prev) => (prev === "map" ? null : "map"));
      } else if (key === "l") {
        void refreshBuild();
        setDrawer((prev) => (prev === "economy" ? null : "economy"));
      } else if (["1", "2", "3", "4"].includes(key)) {
        const slot = Number(key);
        const target = renderStateRef.current.hoverWorld;
        hubRef.current?.castSkill(slot, target?.x ?? null, target?.y ?? null);
      } else if (key === "q") {
        hubRef.current?.useFlask("Life");
      } else if (key === "e") {
        hubRef.current?.useFlask("Mana");
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [refreshBuild]);

  function pointerToWorld(clientX: number, clientY: number) {
    const canvas = canvasRef.current;
    if (!canvas) return null;
    const rect = canvas.getBoundingClientRect();
    const cam = getCameraCenter(renderStateRef.current, tickRef.current);
    return screenToWorld(clientX - rect.left, clientY - rect.top, cam, rect.width, rect.height);
  }

  async function handleExit() {
    await hubRef.current?.disconnect();
    onExitToRoster();
  }

  function handleWorldUpdated(res: ActionWorldResponse) {
    terrainRef.current = res.mapTerrain;
    tickRef.current = res.worldTick;
    setTerrain(res.mapTerrain);
    setTick(res.worldTick);
    setBuild(res.build);
    setToast(res.message);
  }
  async function handleChannelSwitched(res: import("../api/types").SwitchChannelResponse) {
    await hubRef.current?.syncChannelGroup();
    terrainRef.current = res.mapTerrain; tickRef.current = res.worldTick;
    setTerrain(res.mapTerrain); setTick(res.worldTick); setBuild(res.build); setChat(res.recentChat.slice(-60)); setToast(res.message);
  }

  const p = tick.player;
  const hpPct = p.maxHealth > 0 ? Math.max(0, Math.min(100, (p.health / p.maxHealth) * 100)) : 0;
  const esPct = p.maxEnergyShield > 0 ? Math.max(0, Math.min(100, (p.energyShield / p.maxEnergyShield) * 100)) : 0;
  const mpPct = p.maxMana > 0 ? Math.max(0, Math.min(100, (p.mana / p.maxMana) * 100)) : 0;
  const xpSpan = Math.max(1, p.nextLevelXp - p.currentLevelFloorXp);
  const xpPct = Math.max(0, Math.min(100, ((p.experienceTotal - p.currentLevelFloorXp) / xpSpan) * 100));

  return (
    <div className="game-root">
      <canvas
        ref={canvasRef}
        className="arena-canvas"
        onPointerDown={(e) => {
          if (e.button !== 0) return;
          isDraggingMoveRef.current = true;
          const w = pointerToWorld(e.clientX, e.clientY);
          if (w) {
            lastDragMoveMsRef.current = performance.now();
            hubRef.current?.moveTo(w.x, w.y);
          }
        }}
        onPointerMove={(e) => {
          const w = pointerToWorld(e.clientX, e.clientY);
          renderStateRef.current.hoverWorld = w;
          if (isDraggingMoveRef.current && w && performance.now() - lastDragMoveMsRef.current >= 85) {
            lastDragMoveMsRef.current = performance.now();
            hubRef.current?.moveTo(w.x, w.y);
          }
        }}
        onPointerUp={() => { isDraggingMoveRef.current = false; }}
        onPointerLeave={() => { isDraggingMoveRef.current = false; }}
        onContextMenu={(e) => {
          e.preventDefault();
          const w = pointerToWorld(e.clientX, e.clientY);
          hubRef.current?.castSkill(1, w?.x ?? null, w?.y ?? null);
        }}
      />

      {/* Top-Left Stacked Area, Quest & Party */}
      <div className="hud-left-stack">
        <div className="panel hud-top-left">
          <div className="hud-area-title">
            <span className={`status-dot ${connected ? "" : "offline"}`} title={connected ? "Connected" : "Reconnecting"} />
            <span>{terrain.areaName}</span>
            <span className="badge tabular">Lv.{terrain.effectiveMonsterLevel}</span>
            <span className={`sync-pill ${connected ? "" : "offline"}`}>
              {connected ? <Cloud size={11} /> : <CloudOff size={11} />}
              {t(lang, connected ? "onlineSync" : "reconnecting")}
            </span>
          </div>
          {(p.respawnGraceRemainingSeconds ?? 0) > 0 && (
            <div
              className="sync-pill"
              style={{ marginLeft: 0, alignSelf: "flex-start", color: "var(--text-gold)", borderColor: "var(--border-gold)" }}
            >
              <Shield size={12} /> {t(lang, "respawnGrace")} · <span className="tabular">{Math.ceil(p.respawnGraceRemainingSeconds ?? 0)}s</span>
            </div>
          )}
          <p className="hud-quest">{terrain.questObjective}</p>
          <button
            type="button"
            className="btn channel-pill"
            onClick={() => { setMapTab("channels"); setDrawer("map"); }}
          >
            <span style={{ display: "inline-flex", alignItems: "center", gap: 5 }}>
              <Users size={13} />
              {terrain.channelId} · {terrain.channelName}
            </span>
            <span className="badge tabular">{tick.otherPlayers?.length ?? 0}</span>
          </button>
        </div>

        <PartyHud
          instanceId={instanceId}
          lang={lang}
          myCharacterId={build.characterId}
          currentAreaId={terrain.areaId}
          party={party}
          pendingInvites={pendingInvites}
          otherPlayers={tick.otherPlayers ?? []}
          onPartyChanged={(next) => setParty(next)}
          onWarped={() => void refreshBuild()}
          onToast={setToast}
        />
      </div>

      {/* Top-Right Compact Minimap */}
      <div className="hud-top-right">
        <div className="panel minimap-frame">
          <canvas ref={minimapRef} className="minimap-canvas" width={176} height={132} />
          <button
            type="button"
            className="btn btn-icon minimap-expand-btn"
            aria-label={t(lang, "map")}
            title={`${t(lang, "map")} (M)`}
            onClick={() => { void refreshBuild(); setMapTab("atlas"); setDrawer("map"); }}
          >
            <MapIcon size={12} />
          </button>
        </div>
      </div>

      {toast && <div className="hud-toast">{toast}</div>}
      <section className="chat-widget">
        <button type="button" className="btn btn-sm" onClick={toggleChat}>
          <MessageCircle size={14} /> {chatOpen ? t(lang, "hideChat") : t(lang, "chat")}
          {!chatOpen && unreadChat > 0 && <span className="chat-unread-badge tabular">{unreadChat}</span>}
        </button>
        {chatOpen && <div className="panel chat-panel">
          <div className="drawer-tabs">
            <button type="button" className={`btn ${chatScope === "Channel" ? "btn-primary" : ""}`} onClick={() => setChatScope("Channel")}>{t(lang, "channel")}</button>
            <button type="button" className={`btn ${chatScope === "Area" ? "btn-primary" : ""}`} onClick={() => setChatScope("Area")}>{t(lang, "area")}</button>
          </div>
          <div className="chat-messages">{chat.filter((m) => m.scope === "Channel" || m.areaId === terrain.areaId).map((m) => <p className="chat-message" key={m.id}><strong>{m.senderName}</strong> <time className="tabular">{new Date(m.sentAtUtc).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}</time>: {m.message}</p>)}</div>
          <form className="chat-compose" onSubmit={(e) => { e.preventDefault(); const msg = chatText.trim(); if (msg) void hubRef.current?.sendChat(msg, chatScope); setChatText(""); }}>
            <input className="input" value={chatText} onChange={(e) => setChatText(e.target.value)} aria-label="Chat message" onKeyDown={(e) => { if (e.nativeEvent.isComposing || e.keyCode === 229) return; e.stopPropagation(); }} />
            <button className="btn btn-primary" type="submit" aria-label={t(lang, "send")}><Send size={14} /></button>
          </form>
        </div>}
      </section>

      {tick.monsters.find((m) => m.kind === "Boss" && m.health > 0) && (() => {
        const boss = tick.monsters.find((m) => m.kind === "Boss" && m.health > 0)!;
        const phase = boss.maxHealth > 0 ? (boss.health / boss.maxHealth > .66 ? "P1" : boss.health / boss.maxHealth > .33 ? "P2" : "P3") : "P1";
        return <div className="boss-hud panel-ornate"><div className="boss-heading"><strong>{boss.name}</strong><span className="badge">{phase}</span>{boss.isImmuneToDamage && <span className="badge" style={{ display: "inline-flex", alignItems: "center", gap: 4 }}><Shield size={12} /> Immune</span>}<span className="tabular">{Math.ceil(boss.health).toLocaleString()} / {Math.ceil(boss.maxHealth).toLocaleString()}</span></div><div className="boss-track"><span style={{ width: `${Math.max(0, Math.min(100, boss.maxHealth ? boss.health / boss.maxHealth * 100 : 0))}%` }} /></div></div>;
      })()}
      {/* Bottom ARPG Action Hub */}
      <div className="panel-ornate hud-bottom">
        <div className={`resource-globe health-globe ${p.maxEnergyShield > 0 ? "has-shield" : ""}`} style={{ "--fill": `${hpPct}%`, "--shield": `${esPct}%` } as React.CSSProperties} aria-label={`Health ${Math.ceil(p.health)} of ${Math.ceil(p.maxHealth)}`}><span className="globe-liquid"/><span className="globe-glass"/><strong className="globe-readout tabular">{Math.ceil(p.health)}<small> / {Math.ceil(p.maxHealth)}</small></strong></div>

        <div className="hud-center-console">
          <nav className="hud-micro-menu" aria-label="Game menu">
            <span className="hud-btn-wrap">
              <button
                type="button"
                className={`hud-micro-btn ${drawer === "inventory" ? "active" : ""}`}
                aria-label={t(lang, "bag")}
                onClick={() => { void refreshBuild(); setDrawer((prev) => (prev === "inventory" ? null : "inventory")); }}
              >
                <Backpack size={13} />
                <span className="hud-micro-label">{t(lang, "bag")}</span>
                <span className="hud-kbd">I</span>
              </button>
              {build.bagItems.length > 0 && <span className="hud-badge tabular">{build.bagItems.length}</span>}
            </span>
            <span className="hud-btn-wrap">
              <button
                type="button"
                className={`hud-micro-btn ${drawer === "character" ? "active" : ""}`}
                aria-label={t(lang, "hero")}
                onClick={() => { void refreshBuild(); setDrawer((prev) => (prev === "character" ? null : "character")); }}
              >
                <User size={13} />
                <span className="hud-micro-label">{t(lang, "hero")}</span>
                <span className="hud-kbd">P</span>
              </button>
              {build.unspentAttributePoints + build.unspentPassivePoints > 0 && (
                <span className="hud-badge hud-badge-gold tabular">{build.unspentAttributePoints + build.unspentPassivePoints}</span>
              )}
            </span>
            <button
              type="button"
              className={`hud-micro-btn ${drawer === "map" ? "active" : ""}`}
              aria-label={t(lang, "map")}
              onClick={() => { void refreshBuild(); setDrawer((prev) => (prev === "map" ? null : "map")); }}
            >
              <MapIcon size={13} />
              <span className="hud-micro-label">{t(lang, "map")}</span>
              <span className="hud-kbd">M</span>
            </button>
            <span className="hud-btn-wrap">
              <button
                type="button"
                className={`hud-micro-btn ${drawer === "economy" ? "active" : ""}`}
                aria-label={t(lang, "market")}
                onClick={() => { void refreshBuild(); setDrawer((prev) => (prev === "economy" ? null : "economy")); }}
              >
                <Trophy size={13} />
                <span className="hud-micro-label">{t(lang, "market")}</span>
                <span className="hud-kbd">L</span>
              </button>
              {pendingPayoutCount > 0 && <span className="hud-badge hud-badge-gold tabular">{pendingPayoutCount}</span>}
            </span>
            <span className="hud-divider" />
            <button
              type="button"
              className={`hud-micro-btn icon-only ${drawer === "settings" ? "active" : ""}`}
              title={t(lang, "settings")}
              aria-label={t(lang, "settings")}
              onClick={() => setDrawer((prev) => (prev === "settings" ? null : "settings"))}
            >
              <Settings size={13} />
            </button>
            <button
              type="button"
              className="hud-micro-btn icon-only"
              title={t(lang, "exit")}
              aria-label={t(lang, "exit")}
              onClick={() => void handleExit()}
            >
              <LogOut size={13} />
            </button>
          </nav>

          <div className="skill-bar">
            <div className="skill-slots">
              {build.skillBar.slice(0, 4).map((slot) => {
                const cd = p.skillCooldowns[String(slot.slotIndex)] ?? 0;
                return (
                  <button
                    key={slot.slotIndex}
                    type="button"
                    className="skill-slot"
                    title={`${slot.skillName} · ${slot.damageType} Damage · ${slot.manaCost.toFixed(0)} Mana · ${slot.estimatedDps.toFixed(0)} DPS · ${slot.cooldownSeconds.toFixed(1)}s cooldown`}
                    aria-label={slot.skillName}
                    onClick={() => {
                      const target = renderStateRef.current.hoverWorld;
                      hubRef.current?.castSkill(slot.slotIndex, target?.x ?? null, target?.y ?? null);
                    }}
                  >
                    <img src={getImageUrlForAsset("skill", slot.skillId)} alt={slot.skillName} />
                    <span className="skill-hotkey">{slot.slotIndex}</span>
                    {cd > 0.05 && <span className="skill-cd-overlay tabular">{cd.toFixed(1)}</span>}
                  </button>
                );
              })}
              <span className="slot-divider" />
              <button
                type="button"
                className="skill-slot"
                title="Vitality Flask (Q)"
                aria-label="Vitality Flask (Q)"
                onClick={() => hubRef.current?.useFlask("Life")}
              >
                <img src={getImageUrlForAsset("uiIcon", "FLASK_LIFE")} alt="Vitality Flask" />
                <span className="skill-hotkey">Q</span>
                {(p.flaskCooldowns["Life"] ?? 0) > 0.05 && (
                  <span className="skill-cd-overlay tabular">{p.flaskCooldowns["Life"].toFixed(1)}</span>
                )}
              </button>
              <button type="button" className="skill-slot" title="Mana Flask (E)" aria-label="Mana Flask (E)" onClick={() => hubRef.current?.useFlask("Mana")}><img src={getImageUrlForAsset("uiIcon", "FLASK_MANA")} alt="Mana Flask" /><span className="skill-hotkey">E</span>{(p.flaskCooldowns["Mana"] ?? 0) > .05 && <span className="skill-cd-overlay tabular">{p.flaskCooldowns["Mana"].toFixed(1)}</span>}</button>
            </div>
            <div className="xp-wrap"><span className="badge tabular">Lv.{p.level}</span><div className="vital-track xp-track"><div className="vital-fill xp" style={{ width: `${xpPct}%` }} /></div><span className="tabular xp-number">{Math.floor(xpPct)}%</span></div>
          </div>
        </div>

        <div className="resource-globe mana-globe" style={{ "--fill": `${mpPct}%` } as React.CSSProperties} aria-label={`Mana ${Math.ceil(p.mana)} of ${Math.ceil(p.maxMana)}`}><span className="globe-liquid"/><span className="globe-glass"/><strong className="globe-readout tabular">{Math.ceil(p.mana)}<small> / {Math.ceil(p.maxMana)}</small></strong></div>
      </div>

      {/* Drawers */}
      {drawer === "inventory" && (
        <InventoryDrawer
          instanceId={instanceId}
          build={build}
          lang={lang}
          catalog={catalog}
          onBuildUpdated={(next, msg) => {
            setBuild(next);
            setToast(msg);
          }}
          onClose={() => setDrawer(null)}
        />
      )}
      {drawer === "character" && (
        <CharacterDrawer
          instanceId={instanceId}
          build={build}
          lang={lang}
          catalog={catalog}
          onBuildUpdated={(next, msg) => {
            setBuild(next);
            setToast(msg);
          }}
          onClose={() => setDrawer(null)}
        />
      )}
      {drawer === "map" && (
        <MapDrawer
          instanceId={instanceId}
          build={build}
          lang={lang}
          catalog={catalog}
          party={party}
          onWarped={() => void refreshBuild()}
          onWorldUpdated={handleWorldUpdated}
          initialTab={mapTab}
          currentChannelId={terrain.channelId}
          onChannelSwitched={handleChannelSwitched}
          onClose={() => setDrawer(null)}
        />
      )}
      {drawer === "economy" && (
        <SocialEconomyDrawer
          instanceId={instanceId}
          myUserId={userId}
          build={build}
          lang={lang}
          onBuildUpdated={(next, msg) => {
            setBuild(next);
            setToast(msg);
          }}
          onClose={() => { setDrawer(null); void api.listPendingPayouts().then((items) => setPendingPayoutCount(items.length)).catch(() => {}); }}
        />
      )}
      {drawer === "settings" && (
        <SettingsDrawer
          lang={lang}
          onLangChange={setLang}
          onClose={() => setDrawer(null)}
        />
      )}

      {/* Death Overlay */}
      {!p.isAlive && (
        <div className="death-overlay">
          <div className="panel-ornate death-card">
            <Skull size={36} color="var(--telegraph-danger)" style={{ margin: "0 auto" }} />
            <h2 style={{ margin: 0, color: "var(--text-danger)" }}>You Have Fallen</h2>
            <p className="muted" style={{ margin: 0 }}>Return to the last checkpoint to continue your expedition.</p>
            <button
              type="button"
              className="btn btn-primary"
              onClick={() => hubRef.current?.respawn()}
            >
              Respawn at Checkpoint
            </button>
          </div>
        </div>
      )}
    </div>
  );
}


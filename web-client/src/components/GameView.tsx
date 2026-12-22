import { useCallback, useEffect, useRef, useState } from "react";
import { Backpack, User, Map as MapIcon, LogOut, Skull, Shield, Users, MessageCircle, Send, Trophy, Settings, Cloud, CloudOff, GitBranch, Sparkles, Swords } from "lucide-react";
import { api } from "../api/client";
import { GameHubClient } from "../api/gameHub";
import type {
  ActionWorldResponse,
  CatalogResponse,
  EnterWorldResponse,
  InventoryAndBuildSnapshot,
  MapTerrainSnapshot,
  NpcDto,
  WorldTickSnapshot,
  ChannelChatMessageDto,
  PartyDto,
  PartyInviteDto,
} from "../api/types";
import { getImageUrlForAsset } from "../game/assetLoader";
import {
  formatKeybindLabel,
  getGameSettings,
  subscribeGameSettings,
  updateGameSettings,
  type GameSettings,
} from "../game/gameSettings";
import { createRenderState, findNpcAtWorld, getCameraCenter, renderArena, screenToWorld } from "../game/isoRenderer";
import { evaluateGroundLoot } from "../game/lootFilter";
import { renderMinimap } from "../game/minimapRenderer";
import { playAudioEventsDelta } from "../game/soundEngine";
import { hydrateCurrencyCatalog } from "../game/currencyDisplay";
import { getSavedLang, hydrateServerLocale, t, type UiLang } from "../i18n/uiText";
import { CharacterDrawer } from "./CharacterDrawer";
import { ContextMenu, type ContextMenuState } from "./ContextMenu";
import { InventoryDrawer } from "./InventoryDrawer";
import { MapDrawer } from "./MapDrawer";
import { NpcDialogueModal } from "./NpcDialogueModal";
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
  const [charTab, setCharTab] = useState<"stats" | "passives" | "fishbone" | "skills" | "quests">("stats");
  const [lang, setLang] = useState<UiLang>(() => getSavedLang());
  const [settings, setSettings] = useState<GameSettings>(() => getGameSettings());
  const [fps, setFps] = useState(60);
  const [pingMs, setPingMs] = useState(0);
  const [ctxMenu, setCtxMenu] = useState<ContextMenuState | null>(null);
  const [party, setParty] = useState<PartyDto | null>(null);
  const [pendingInvites, setPendingInvites] = useState<PartyInviteDto[]>([]);
  const [areaNpcs, setAreaNpcs] = useState<NpcDto[]>([]);
  const [activeNpc, setActiveNpc] = useState<NpcDto | null>(null);
  const [hoveringNpc, setHoveringNpc] = useState(false);
  const npcsRef = useRef<NpcDto[]>([]);
  const npcMarkersRef = useRef<Record<string, string> | undefined>(build.npcQuestMarkers);

  useEffect(() => {
    npcMarkersRef.current = build.npcQuestMarkers;
  }, [build.npcQuestMarkers]);
  const prevAudioRef = useRef<string[]>(initialSession.worldTick.recentAudioVfx ?? []);
  const chatOpenRef = useRef(false);
  const lastUiCommitMsRef = useRef(0);
  const isDraggingMoveRef = useRef(false);
  const lastDragMoveMsRef = useRef(0);
  const lastAutoPickupMsRef = useRef(0);
  const settingsRef = useRef<GameSettings>(settings);
  const lastCommittedTickRef = useRef<WorldTickSnapshot>(initialSession.worldTick);

  useEffect(() => {
    settingsRef.current = settings;
  }, [settings]);

  useEffect(() => subscribeGameSettings((next) => {
    settingsRef.current = next;
    setSettings(next);
  }), []);

  useEffect(() => {
    hydrateCurrencyCatalog(catalog?.canonicalCurrencies);
  }, [catalog]);

  useEffect(() => {
    let cancelled = false;
    void api.getLocale(lang)
      .then((res) => {
        if (!cancelled && res?.entries) hydrateServerLocale(lang, res.entries);
      })
      .catch(() => {});
    return () => { cancelled = true; };
  }, [lang]);

  useEffect(() => {
    void api.listPendingPayouts().then((items) => setPendingPayoutCount(items.length)).catch(() => {});
    void api.getMyParty(instanceId).then((st) => {
      setParty(st.party);
      setPendingInvites(st.pendingInvites ?? []);
    }).catch(() => {});
  }, [instanceId]);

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

  useEffect(() => {
    let cancelled = false;
    setActiveNpc(null);
    void api.listNpcs(terrain.areaId)
      .then((list) => {
        if (cancelled) return;
        npcsRef.current = list;
        setAreaNpcs(list);
      })
      .catch(() => {
        if (cancelled) return;
        npcsRef.current = [];
        setAreaNpcs([]);
      });
    return () => { cancelled = true; };
  }, [terrain.areaId]);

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

  // 60fps animation loop with snapshot interpolation, FPS cap, DPR scale, and perf overlay
  useEffect(() => {
    let rafId = 0;
    let lastTime = performance.now();
    let lastFrameDrawn = 0;
    let frameCount = 0;
    let fpsWindowStart = performance.now();
    let elapsed = 0;

    const frame = (now: number) => {
      const cfg = settingsRef.current;
      if (cfg.fpsCap > 0 && now - lastFrameDrawn < 1000 / cfg.fpsCap - 1) {
        rafId = requestAnimationFrame(frame);
        return;
      }
      lastFrameDrawn = now;

      const dt = Math.min(0.05, Math.max(0.001, (now - lastTime) / 1000));
      lastTime = now;
      elapsed += dt;

      frameCount++;
      if (now - fpsWindowStart >= 500) {
        const measured = Math.round((frameCount * 1000) / Math.max(1, now - fpsWindowStart));
        frameCount = 0;
        fpsWindowStart = now;
        if (cfg.showPerfOverlay) {
          setFps(measured);
          setPingMs(hubRef.current?.lastPingMs ?? 0);
        }
      }

      const canvas = canvasRef.current;
      if (canvas) {
        const dpr = cfg.dprScale === "0.75"
          ? 0.75
          : cfg.dprScale === "1.0"
            ? 1
            : Math.min(2, window.devicePixelRatio || 1);
        const w = canvas.clientWidth;
        const h = canvas.clientHeight;
        if (canvas.width !== Math.floor(w * dpr) || canvas.height !== Math.floor(h * dpr)) {
          canvas.width = Math.floor(w * dpr);
          canvas.height = Math.floor(h * dpr);
        }
        const ctx = canvas.getContext("2d");
        if (ctx) {
          ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
          renderArena(ctx, w, h, dt, elapsed, terrainRef.current, tickRef.current, renderStateRef.current, cfg, npcsRef.current, npcMarkersRef.current);
        }
      }

      // Throttled auto-pickup nearby ground loot (uses multi-criteria lootFilter + canonical 3.2m range)
      if (cfg.autoPickupFilter !== "off" && hubRef.current && now - lastAutoPickupMsRef.current >= 450) {
        const curTick = tickRef.current;
        const hasNearby = curTick.groundLoot.some((g) => {
          const ev = evaluateGroundLoot(g, cfg.lootFilter, cfg.autoPickupFilter, false);
          if (!ev.autoPickup) return false;
          return Math.hypot(g.position.x - curTick.player.position.x, g.position.y - curTick.player.position.y) <= 3.2;
        });
        if (hasNearby) {
          lastAutoPickupMsRef.current = now;
          hubRef.current.quickInteract(cfg.autoPickupFilter === "rare" ? "Rare" : "Common", cfg.autoPickupFilter);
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

  // Keyboard shortcuts (dynamic keybindings + Alt loot reveal + Shift stand still)
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Alt") renderStateRef.current.altHeld = true;
      if (e.isComposing || e.keyCode === 229) return;
      const tag = (e.target as HTMLElement | null)?.tagName;
      if (tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT") return;

      const kb = settingsRef.current.keybindings;
      const key = e.key === " " ? " " : e.key.toLowerCase();
      if (key === "escape") {
        setCtxMenu(null);
        setDrawer(null);
      } else if (key === kb.bag) {
        void refreshBuild();
        setDrawer((prev) => (prev === "inventory" ? null : "inventory"));
      } else if (key === kb.hero || key === "c") {
        void refreshBuild();
        setCharTab("stats");
        setDrawer((prev) => (prev === "character" ? null : "character"));
      } else if (key === kb.map || key === kb.toggleMap) {
        e.preventDefault();
        void refreshBuild();
        setDrawer((prev) => (prev === "map" ? null : "map"));
      } else if (key === kb.market) {
        void refreshBuild();
        setDrawer((prev) => (prev === "economy" ? null : "economy"));
      } else if (key === kb.quickLoot) {
        hubRef.current?.quickInteract("Common");
      } else if (key === kb.forceMove) {
        e.preventDefault();
        const target = renderStateRef.current.hoverWorld;
        if (target) hubRef.current?.forceMove(target.x, target.y);
      } else if (key === kb.skill1 || key === kb.skill2 || key === kb.skill3 || key === kb.skill4) {
        const slot = key === kb.skill1 ? 1 : key === kb.skill2 ? 2 : key === kb.skill3 ? 3 : 4;
        const target = renderStateRef.current.hoverWorld;
        hubRef.current?.castSkillWithOptions(slot, target?.x ?? null, target?.y ?? null, e.shiftKey);
      } else if (key === kb.flaskLife) {
        hubRef.current?.useFlask("Life");
      } else if (key === kb.flaskMana) {
        hubRef.current?.useFlask("Mana");
      }
    };
    const onKeyUp = (e: KeyboardEvent) => {
      if (e.key === "Alt") renderStateRef.current.altHeld = false;
    };
    const onBlur = () => {
      renderStateRef.current.altHeld = false;
    };
    window.addEventListener("keydown", onKeyDown);
    window.addEventListener("keyup", onKeyUp);
    window.addEventListener("blur", onBlur);
    return () => {
      window.removeEventListener("keydown", onKeyDown);
      window.removeEventListener("keyup", onKeyUp);
      window.removeEventListener("blur", onBlur);
    };
  }, [refreshBuild]);

  function pointerToWorld(clientX: number, clientY: number) {
    const canvas = canvasRef.current;
    if (!canvas) return null;
    const rect = canvas.getBoundingClientRect();
    const cam = getCameraCenter(renderStateRef.current, tickRef.current);
    const cfg = settingsRef.current;
    return screenToWorld(clientX - rect.left, clientY - rect.top, cam, rect.width, rect.height, cfg.cameraZoom, cfg.isoPitch);
  }

  function estimateSkillRangeMeters(skillId: string | undefined): number {
    const def = skillId ? catalog?.skills.find((s) => s.id === skillId) : undefined;
    if (!def) return 11.5;
    if (typeof def.rangeMeters === "number" && def.rangeMeters > 0) return def.rangeMeters;
    if (def.tags.some((tag) => tag.toLowerCase() === "melee")) return 3.5;
    if (def.tags.some((tag) => tag.toLowerCase() === "cone" || tag.toLowerCase() === "line")) return 6.5;
    return 11.5;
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
  const esCirc = 2 * Math.PI * 45;
  const esOffset = esCirc * (1 - esPct / 100);
  const mpPct = p.maxMana > 0 ? Math.max(0, Math.min(100, (p.mana / p.maxMana) * 100)) : 0;
  const xpSpan = Math.max(1, p.nextLevelXp - p.currentLevelFloorXp);
  const xpPct = Math.max(0, Math.min(100, ((p.experienceTotal - p.currentLevelFloorXp) / xpSpan) * 100));
  const minimapDims = settings.minimapSize === "compact" ? { w: 140, h: 105 } : settings.minimapSize === "large" ? { w: 224, h: 168 } : { w: 176, h: 132 };
  const kb = settings.keybindings;

  return (
    <div className="game-root">
      <canvas
        ref={canvasRef}
        className="arena-canvas"
        style={hoveringNpc ? { cursor: "pointer" } : undefined}
        onPointerDown={(e) => {
          if (e.button !== 0) return;
          const w = pointerToWorld(e.clientX, e.clientY);
          if (w) {
            const clickedNpc = findNpcAtWorld(w, npcsRef.current);
            if (clickedNpc) {
              isDraggingMoveRef.current = false;
              setActiveNpc(clickedNpc);
              return;
            }
            isDraggingMoveRef.current = settingsRef.current.holdLmbMove;
            lastDragMoveMsRef.current = performance.now();
            hubRef.current?.moveTo(w.x, w.y);
          }
        }}
        onPointerMove={(e) => {
          const rect = e.currentTarget.getBoundingClientRect();
          renderStateRef.current.pointerScreen = { x: e.clientX - rect.left, y: e.clientY - rect.top };
          const w = pointerToWorld(e.clientX, e.clientY);
          renderStateRef.current.hoverWorld = w;
          const nextHoverNpc = Boolean(w && findNpcAtWorld(w, npcsRef.current));
          setHoveringNpc((prev) => (prev === nextHoverNpc ? prev : nextHoverNpc));
          if (isDraggingMoveRef.current && settingsRef.current.holdLmbMove && w && performance.now() - lastDragMoveMsRef.current >= 85) {
            lastDragMoveMsRef.current = performance.now();
            hubRef.current?.moveTo(w.x, w.y);
          }
        }}
        onPointerUp={() => { isDraggingMoveRef.current = false; }}
        onPointerLeave={() => { isDraggingMoveRef.current = false; renderStateRef.current.pointerScreen = null; }}
        onWheel={(e) => {
          if (settingsRef.current.lockCameraZoom) return;
          const delta = e.deltaY > 0 ? -0.06 : 0.06;
          updateGameSettings({ cameraZoom: Math.round((settingsRef.current.cameraZoom + delta) * 100) / 100 });
        }}
        onContextMenu={(e) => {
          e.preventDefault();
          const w = pointerToWorld(e.clientX, e.clientY);
          hubRef.current?.castSkillWithOptions(settingsRef.current.rmbSkillSlot, w?.x ?? null, w?.y ?? null, e.shiftKey);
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
          onInviteResolved={(id) => setPendingInvites((prev) => prev.filter((i) => i.inviteId !== id))}
          onWarped={(res) => void handleChannelSwitched(res)}
          onToast={setToast}
        />
      </div>

      {/* Top-Right Compact Minimap */}
      <div className="hud-top-right">
        <div className="panel minimap-frame" style={{ opacity: settings.minimapOpacity }}>
          <canvas
            ref={minimapRef}
            className="minimap-canvas"
            width={minimapDims.w}
            height={minimapDims.h}
            style={{ width: minimapDims.w, height: minimapDims.h }}
          />
          <button
            type="button"
            className="btn btn-icon minimap-expand-btn"
            aria-label={t(lang, "map")}
            title={`${t(lang, "map")} (${formatKeybindLabel(kb.map)})`}
            onClick={() => { void refreshBuild(); setMapTab("atlas"); setDrawer("map"); }}
          >
            <MapIcon size={12} />
          </button>
        </div>
        {settings.showPerfOverlay && (
          <div className="perf-overlay tabular">
            <span>{fps} FPS</span>
            <span>{pingMs} ms</span>
          </div>
        )}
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
        const phase = `P${Math.max(1, boss.bossPhase || 1)}`;
        return <div className="boss-hud panel-ornate"><div className="boss-heading"><strong>{boss.name}</strong><span className="badge">{phase}</span>{boss.isImmuneToDamage && <span className="badge" style={{ display: "inline-flex", alignItems: "center", gap: 4 }}><Shield size={12} /> Immune</span>}<span className="tabular">{Math.ceil(boss.health).toLocaleString()} / {Math.ceil(boss.maxHealth).toLocaleString()}</span></div><div className="boss-track"><span style={{ width: `${Math.max(0, Math.min(100, boss.maxHealth ? boss.health / boss.maxHealth * 100 : 0))}%` }} /></div></div>;
      })()}
      {/* Bottom ARPG Action Hub */}
      <div
        className="hud-bottom"
        style={settings.hudScale !== 1 ? { transform: `translateX(-50%) scale(${settings.hudScale})`, transformOrigin: "bottom center" } : undefined}
      >
        <div
          className="resource-globe health-globe"
          style={{ "--fill": `${hpPct}%` } as React.CSSProperties}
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
            {p.maxEnergyShield > 0 && (
              <span className="globe-es-readout tabular">+{Math.ceil(p.energyShield)}</span>
            )}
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
                onClick={() => { void refreshBuild(); setDrawer((prev) => (prev === "inventory" ? null : "inventory")); }}
              >
                <Backpack size={13} />
                <span className="hud-micro-label">{t(lang, "bag")}</span>
                <span className="hud-kbd">{formatKeybindLabel(kb.bag)}</span>
                {build.bagItems.length > 0 && (
                  <span className="hud-inline-pill tabular">{build.bagItems.length}</span>
                )}
              </button>
              <button
                type="button"
                className={`hud-micro-btn ${drawer === "character" ? "active" : ""}`}
                title={`${t(lang, "hero")} (${formatKeybindLabel(kb.hero)})`}
                aria-label={t(lang, "hero")}
                onClick={() => { void refreshBuild(); setCharTab("stats"); setDrawer((prev) => (prev === "character" ? null : "character")); }}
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
                onClick={() => { void refreshBuild(); setDrawer((prev) => (prev === "map" ? null : "map")); }}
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
                onClick={() => { void refreshBuild(); setDrawer((prev) => (prev === "economy" ? null : "economy")); }}
              >
                <Trophy size={13} />
                <span className="hud-micro-label">{t(lang, "market")}</span>
                <span className="hud-kbd">{formatKeybindLabel(kb.market)}</span>
                {pendingPayoutCount > 0 && (
                  <span className="hud-inline-pill gold tabular">{pendingPayoutCount}</span>
                )}
              </button>
            </div>
            <div className="hud-micro-group">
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
                      onClick={() => { void refreshBuild(); setCharTab("skills"); setDrawer("character"); }}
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
                    onMouseEnter={() => {
                      renderStateRef.current.hoveredRangeMeters = estimateSkillRangeMeters(slot.skillId);
                    }}
                    onMouseLeave={() => {
                      renderStateRef.current.hoveredRangeMeters = null;
                    }}
                    onClick={() => {
                      const target = renderStateRef.current.hoverWorld;
                      hubRef.current?.castSkillWithOptions(slot.slotIndex, target?.x ?? null, target?.y ?? null, false);
                    }}
                    onContextMenu={(e) => {
                      e.preventDefault();
                      setCtxMenu({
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
                            onSelect: () => {
                              const target = renderStateRef.current.hoverWorld;
                              hubRef.current?.castSkillWithOptions(slot.slotIndex, target?.x ?? null, target?.y ?? null, false);
                            },
                          },
                          {
                            kind: "action",
                            id: "skills",
                            label: t(lang, "ctxConfigureSkills"),
                            icon: <Sparkles size={13} />,
                            onSelect: () => {
                              void refreshBuild();
                              setCharTab("skills");
                              setDrawer("character");
                            },
                          },
                          {
                            kind: "action",
                            id: "fishbone",
                            label: t(lang, "ctxOpenFishbone"),
                            icon: <GitBranch size={13} />,
                            onSelect: () => {
                              void refreshBuild();
                              setCharTab("fishbone");
                              setDrawer("character");
                            },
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
                onClick={() => hubRef.current?.useFlask("Life")}
                onContextMenu={(e) => {
                  e.preventDefault();
                  setCtxMenu({
                    x: e.clientX,
                    y: e.clientY,
                    title: "Vitality Flask",
                    entries: [{ kind: "action", id: "use-life", label: t(lang, "ctxUseFlask"), shortcut: formatKeybindLabel(kb.flaskLife), onSelect: () => hubRef.current?.useFlask("Life") }],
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
                onClick={() => hubRef.current?.useFlask("Mana")}
                onContextMenu={(e) => {
                  e.preventDefault();
                  setCtxMenu({
                    x: e.clientX,
                    y: e.clientY,
                    title: "Mana Flask",
                    entries: [{ kind: "action", id: "use-mana", label: t(lang, "ctxUseFlask"), shortcut: formatKeybindLabel(kb.flaskMana), onSelect: () => hubRef.current?.useFlask("Mana") }],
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
          style={{ "--fill": `${mpPct}%` } as React.CSSProperties}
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
          initialTab={charTab}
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
      {activeNpc && (
        <NpcDialogueModal
          npc={activeNpc}
          instanceId={instanceId}
          build={build}
          onBuildUpdated={(next, msg) => {
            setBuild(next);
            setToast(msg);
          }}
          onClose={() => setActiveNpc(null)}
          onQuickAction={(screen) => {
            if (screen === "Map") {
              setMapTab("atlas");
              setDrawer("map");
            } else if (screen === "Market") {
              void refreshBuild();
              setDrawer("economy");
            } else if (screen === "Inventory") {
              void refreshBuild();
              setDrawer("inventory");
            } else {
              void refreshBuild();
              setCharTab(screen === "Lore" ? "quests" : "stats");
              setDrawer("character");
            }
          }}
        />
      )}
      {areaNpcs.length > 0 && (
        <div className="panel" aria-label="Area NPCs" style={{ position: "fixed", right: 16, bottom: 16, padding: "6px 8px", display: "flex", gap: 6, flexWrap: "wrap", justifyContent: "flex-end", maxWidth: 280, zIndex: 9 }}>
          {areaNpcs.map((npc) => (
            <button
              key={npc.id}
              type="button"
              className="btn btn-sm"
              onClick={() => setActiveNpc(npc)}
              title={`${npc.name} — ${npc.title}`}
            >
              {npc.name.split(" ").slice(-1)[0]}
            </button>
          ))}
        </div>
      )}
      <ContextMenu menu={ctxMenu} onClose={() => setCtxMenu(null)} />
    </div>
  );
}


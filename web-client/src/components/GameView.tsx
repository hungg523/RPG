import { useCallback, useEffect, useRef, useState } from "react";
import { Skull } from "lucide-react";
import { api } from "../api/client";
import type {
  ActionWorldResponse,
  CatalogResponse,
  ChannelChatMessageDto,
  EnterWorldResponse,
  InventoryAndBuildSnapshot,
  NpcDto,
  PartyDto,
  PartyInviteDto,
  SwitchChannelResponse,
} from "../api/types";
import { hydrateCurrencyCatalog } from "../game/currencyDisplay";
import { getGameSettings, subscribeGameSettings, updateGameSettings, type GameSettings } from "../game/gameSettings";
import { createRenderState, findNpcAtWorld, getCameraCenter, screenToWorld } from "../game/isoRenderer";
import { useGameHubSession } from "../hooks/useGameHubSession";
import { useGameLoop } from "../hooks/useGameLoop";
import { getSavedLang, hydrateServerLocale, type UiLang } from "../i18n/uiText";
import { CharacterDrawer } from "./CharacterDrawer";
import { ContextMenu, type ContextMenuState } from "./ContextMenu";
import { InventoryDrawer } from "./InventoryDrawer";
import { MapDrawer } from "./MapDrawer";
import { NpcDialogueModal } from "./NpcDialogueModal";
import { SettingsDrawer } from "./SettingsDrawer";
import { SocialEconomyDrawer } from "./SocialEconomyDrawer";
import { BossFrame } from "./hud/BossFrame";
import { ChatWidget } from "./hud/ChatWidget";
import { HudActionBar, type DrawerKind } from "./hud/HudActionBar";
import { HudTopBar } from "./hud/HudTopBar";

interface Props {
  initialSession: EnterWorldResponse;
  userId: string;
  catalog: CatalogResponse | null;
  onExitToRoster: () => void;
}

export function GameView({ initialSession, userId, catalog, onExitToRoster }: Props) {
  const instanceId = initialSession.instanceId;
  const [build, setBuild] = useState<InventoryAndBuildSnapshot>(initialSession.build);
  const [drawer, setDrawer] = useState<DrawerKind>(null);
  const [toast, setToast] = useState<string>(initialSession.worldTick.lastStatusToast);
  const [chat, setChat] = useState<ChannelChatMessageDto[]>(initialSession.recentChat ?? []);
  const [chatOpen, setChatOpen] = useState(false);
  const [unreadChat, setUnreadChat] = useState(0);
  const [pendingPayoutCount, setPendingPayoutCount] = useState(0);
  const [mapTab, setMapTab] = useState<"atlas" | "channels">("atlas");
  const [charTab, setCharTab] = useState<"stats" | "passives" | "fishbone" | "skills" | "quests">("stats");
  const [lang, setLang] = useState<UiLang>(() => getSavedLang());
  const [settings, setSettings] = useState<GameSettings>(() => getGameSettings());
  const [ctxMenu, setCtxMenu] = useState<ContextMenuState | null>(null);
  const [party, setParty] = useState<PartyDto | null>(null);
  const [pendingInvites, setPendingInvites] = useState<PartyInviteDto[]>([]);
  const [areaNpcs, setAreaNpcs] = useState<NpcDto[]>([]);
  const [activeNpc, setActiveNpc] = useState<NpcDto | null>(null);
  const [hoveringNpc, setHoveringNpc] = useState(false);

  const npcsRef = useRef<NpcDto[]>([]);
  const npcMarkersRef = useRef<Record<string, string> | undefined>(build.npcQuestMarkers);
  const chatOpenRef = useRef(false);
  const isDraggingMoveRef = useRef(false);
  const lastDragMoveMsRef = useRef(0);
  const settingsRef = useRef<GameSettings>(settings);
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const minimapRef = useRef<HTMLCanvasElement | null>(null);
  const renderStateRef = useRef(createRenderState());

  useEffect(() => {
    npcMarkersRef.current = build.npcQuestMarkers;
  }, [build.npcQuestMarkers]);

  useEffect(() => {
    settingsRef.current = settings;
  }, [settings]);

  useEffect(
    () =>
      subscribeGameSettings((next) => {
        settingsRef.current = next;
        setSettings(next);
      }),
    []
  );

  useEffect(() => {
    hydrateCurrencyCatalog(catalog?.canonicalCurrencies);
  }, [catalog]);

  useEffect(() => {
    let cancelled = false;
    void api
      .getLocale(lang)
      .then((res) => {
        if (!cancelled && res?.entries) hydrateServerLocale(lang, res.entries);
      })
      .catch(() => {});
    return () => {
      cancelled = true;
    };
  }, [lang]);

  useEffect(() => {
    void api.listPendingPayouts().then((items) => setPendingPayoutCount(items.length)).catch(() => {});
    void api
      .getMyParty(instanceId)
      .then((st) => {
        setParty(st.party);
        setPendingInvites(st.pendingInvites ?? []);
      })
      .catch(() => {});
  }, [instanceId]);

  const refreshBuild = useCallback(async () => {
    try {
      const state = await api.getInstanceState(instanceId);
      setBuild(state.build);
    } catch {
      // ignore transient poll failures
    }
  }, [instanceId]);

  const { terrain, setTerrain, tick, setTick, connected, hubRef, terrainRef, tickRef } = useGameHubSession({
    instanceId,
    initialSession,
    chatOpenRef,
    onRefreshBuild: refreshBuild,
    onOpenDrawer: (next) => setDrawer(next),
    onToast: setToast,
    onChatReceived: (message) => {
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
  });

  const { fps, pingMs } = useGameLoop({
    canvasRef,
    minimapRef,
    hubRef,
    terrainRef,
    tickRef,
    renderStateRef,
    settingsRef,
    npcsRef,
    npcMarkersRef,
  });

  useEffect(() => {
    let cancelled = false;
    setActiveNpc(null);
    void api
      .listNpcs(terrain.areaId)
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
    return () => {
      cancelled = true;
    };
  }, [terrain.areaId]);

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
  }, [refreshBuild, hubRef]);

  const toggleChat = useCallback(() => {
    setChatOpen((open) => {
      const next = !open;
      chatOpenRef.current = next;
      if (next) setUnreadChat(0);
      return next;
    });
  }, []);

  const closeChat = useCallback(() => {
    chatOpenRef.current = false;
    setChatOpen(false);
  }, []);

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

  async function handleChannelSwitched(res: SwitchChannelResponse) {
    await hubRef.current?.syncChannelGroup();
    terrainRef.current = res.mapTerrain;
    tickRef.current = res.worldTick;
    setTerrain(res.mapTerrain);
    setTick(res.worldTick);
    setBuild(res.build);
    setChat(res.recentChat.slice(-60));
    setToast(res.message);
  }

  const p = tick.player;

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

      <HudTopBar
        instanceId={instanceId}
        lang={lang}
        connected={connected}
        terrain={terrain}
        tick={tick}
        build={build}
        settings={settings}
        party={party}
        pendingInvites={pendingInvites}
        fps={fps}
        pingMs={pingMs}
        minimapRef={minimapRef}
        onOpenChannels={() => { setMapTab("channels"); setDrawer("map"); }}
        onOpenAtlas={() => { void refreshBuild(); setMapTab("atlas"); setDrawer("map"); }}
        onPartyChanged={(next) => setParty(next)}
        onInviteResolved={(id) => setPendingInvites((prev) => prev.filter((i) => i.inviteId !== id))}
        onWarped={(res) => void handleChannelSwitched(res)}
        onToast={setToast}
      />

      {toast && <div className="hud-toast">{toast}</div>}

      <ChatWidget
        lang={lang}
        areaId={terrain.areaId}
        messages={chat}
        open={chatOpen}
        unreadCount={unreadChat}
        onToggle={toggleChat}
        onClose={closeChat}
        onSend={(msg, scope) => void hubRef.current?.sendChat(msg, scope)}
      />

      <BossFrame monsters={tick.monsters} />

      <HudActionBar
        lang={lang}
        player={p}
        build={build}
        settings={settings}
        drawer={drawer}
        pendingPayoutCount={pendingPayoutCount}
        onToggleDrawer={(kind, nextCharTab) => {
          if (kind !== "settings") void refreshBuild();
          if (nextCharTab) setCharTab(nextCharTab);
          setDrawer((prev) => (prev === kind && !nextCharTab ? null : kind));
        }}
        onExit={() => void handleExit()}
        onCastSkill={(slotIndex) => {
          const target = renderStateRef.current.hoverWorld;
          hubRef.current?.castSkillWithOptions(slotIndex, target?.x ?? null, target?.y ?? null, false);
        }}
        onUseFlask={(kind) => hubRef.current?.useFlask(kind)}
        onHoverSkillRange={(skillId) => {
          renderStateRef.current.hoveredRangeMeters = skillId ? estimateSkillRangeMeters(skillId) : null;
        }}
        onOpenContextMenu={setCtxMenu}
      />

      {drawer === "inventory" && (
        <InventoryDrawer
          instanceId={instanceId}
          build={build}
          lang={lang}
          catalog={catalog}
          onBuildUpdated={(next, msg) => { setBuild(next); setToast(msg); }}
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
          onBuildUpdated={(next, msg) => { setBuild(next); setToast(msg); }}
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
          onBuildUpdated={(next, msg) => { setBuild(next); setToast(msg); }}
          onClose={() => {
            setDrawer(null);
            void api.listPendingPayouts().then((items) => setPendingPayoutCount(items.length)).catch(() => {});
          }}
        />
      )}
      {drawer === "settings" && (
        <SettingsDrawer lang={lang} onLangChange={setLang} onClose={() => setDrawer(null)} />
      )}

      {!p.isAlive && (
        <div className="death-overlay">
          <div className="panel-ornate death-card">
            <Skull size={36} color="var(--telegraph-danger)" style={{ margin: "0 auto" }} />
            <h2 style={{ margin: 0, color: "var(--text-danger)" }}>You Have Fallen</h2>
            <p className="muted" style={{ margin: 0 }}>Return to the last checkpoint to continue your expedition.</p>
            <button type="button" className="btn btn-primary" onClick={() => hubRef.current?.respawn()}>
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
          onBuildUpdated={(next, msg) => { setBuild(next); setToast(msg); }}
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
        <div className="panel area-npc-bar" aria-label="Area NPCs">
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

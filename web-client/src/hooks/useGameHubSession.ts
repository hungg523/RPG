import { useEffect, useRef, useState } from "react";
import { GameHubClient } from "../api/gameHub";
import type {
  ChannelChatMessageDto,
  EnterWorldResponse,
  MapTerrainSnapshot,
  PartyDto,
  PartyInviteDto,
  WorldTickSnapshot,
} from "../api/types";
import { playAudioEventsDelta } from "../game/soundEngine";

interface Options {
  instanceId: string;
  initialSession: EnterWorldResponse;
  chatOpenRef: React.MutableRefObject<boolean>;
  onRefreshBuild: () => Promise<void>;
  onOpenDrawer: (drawer: "inventory" | "map") => void;
  onToast: (message: string) => void;
  onChatReceived: (message: ChannelChatMessageDto) => void;
  onPartyUpdated: (party: PartyDto | null) => void;
  onPartyInvite: (invite: PartyInviteDto) => void;
}

export function useGameHubSession({
  instanceId,
  initialSession,
  chatOpenRef,
  onRefreshBuild,
  onOpenDrawer,
  onToast,
  onChatReceived,
  onPartyUpdated,
  onPartyInvite,
}: Options) {
  const [terrain, setTerrain] = useState<MapTerrainSnapshot>(initialSession.mapTerrain);
  const [tick, setTick] = useState<WorldTickSnapshot>(initialSession.worldTick);
  const [connected, setConnected] = useState(false);

  const hubRef = useRef<GameHubClient | null>(null);
  const terrainRef = useRef<MapTerrainSnapshot>(initialSession.mapTerrain);
  const tickRef = useRef<WorldTickSnapshot>(initialSession.worldTick);
  const lastCommittedTickRef = useRef<WorldTickSnapshot>(initialSession.worldTick);
  const prevAudioRef = useRef<string[]>(initialSession.worldTick.recentAudioVfx ?? []);
  const lastUiCommitMsRef = useRef(0);

  const callbacksRef = useRef({
    chatOpenRef,
    onRefreshBuild,
    onOpenDrawer,
    onToast,
    onChatReceived,
    onPartyUpdated,
    onPartyInvite,
  });
  callbacksRef.current = {
    chatOpenRef,
    onRefreshBuild,
    onOpenDrawer,
    onToast,
    onChatReceived,
    onPartyUpdated,
    onPartyInvite,
  };

  useEffect(() => {
    terrainRef.current = terrain;
  }, [terrain]);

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
            if (snap.lastStatusToast) callbacksRef.current.onToast(snap.lastStatusToast);
          }
        },
        onNavigateScreen: (screen) => {
          if (screen === "Inventory") {
            void callbacksRef.current.onRefreshBuild();
            callbacksRef.current.onOpenDrawer("inventory");
          } else if (screen === "Map") {
            void callbacksRef.current.onRefreshBuild();
            callbacksRef.current.onOpenDrawer("map");
          }
        },
        onConnectionChanged: setConnected,
        onChatMessage: (message) => {
          callbacksRef.current.onChatReceived(message);
        },
        onPartyUpdated: (nextParty) => {
          callbacksRef.current.onPartyUpdated(nextParty);
        },
        onPartyInvite: (invite) => {
          callbacksRef.current.onPartyInvite(invite);
        },
      })
      .catch(() => {
        callbacksRef.current.onToast("WebSocket connection failed. Retrying...");
        setConnected(false);
      });

    return () => {
      void hub.disconnect();
      hubRef.current = null;
    };
  }, [instanceId]);

  return {
    terrain,
    setTerrain,
    tick,
    setTick,
    connected,
    hubRef,
    terrainRef,
    tickRef,
  };
}

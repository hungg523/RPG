import { Cloud, CloudOff, Map as MapIcon, Shield, Users } from "lucide-react";
import type {
  InventoryAndBuildSnapshot,
  MapTerrainSnapshot,
  PartyDto,
  PartyInviteDto,
  SwitchChannelResponse,
  WorldTickSnapshot,
} from "../../api/types";
import { formatKeybindLabel, type GameSettings } from "../../game/gameSettings";
import { t, type UiLang } from "../../i18n/uiText";
import { PartyHud } from "../PartyHud";

interface Props {
  instanceId: string;
  lang: UiLang;
  connected: boolean;
  terrain: MapTerrainSnapshot;
  tick: WorldTickSnapshot;
  build: InventoryAndBuildSnapshot;
  settings: GameSettings;
  party: PartyDto | null;
  pendingInvites: PartyInviteDto[];
  fps: number;
  pingMs: number;
  minimapRef: React.MutableRefObject<HTMLCanvasElement | null>;
  onOpenChannels: () => void;
  onOpenAtlas: () => void;
  onPartyChanged: (next: PartyDto | null) => void;
  onInviteResolved: (inviteId: string) => void;
  onWarped: (res: SwitchChannelResponse) => void;
  onToast: (message: string) => void;
}

export function HudTopBar({
  instanceId,
  lang,
  connected,
  terrain,
  tick,
  build,
  settings,
  party,
  pendingInvites,
  fps,
  pingMs,
  minimapRef,
  onOpenChannels,
  onOpenAtlas,
  onPartyChanged,
  onInviteResolved,
  onWarped,
  onToast,
}: Props) {
  const p = tick.player;
  const minimapDims = settings.minimapSize === "compact"
    ? { w: 140, h: 105 }
    : settings.minimapSize === "large"
      ? { w: 224, h: 168 }
      : { w: 176, h: 132 };

  return (
    <>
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
              <Shield size={12} /> {t(lang, "respawnGrace")} ·{" "}
              <span className="tabular">{Math.ceil(p.respawnGraceRemainingSeconds ?? 0)}s</span>
            </div>
          )}
          <p className="hud-quest">{terrain.questObjective}</p>
          <button type="button" className="btn channel-pill" onClick={onOpenChannels}>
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
          onPartyChanged={onPartyChanged}
          onInviteResolved={onInviteResolved}
          onWarped={onWarped}
          onToast={onToast}
        />
      </div>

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
            title={`${t(lang, "map")} (${formatKeybindLabel(settings.keybindings.map)})`}
            onClick={onOpenAtlas}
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
    </>
  );
}

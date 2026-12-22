import * as signalR from "@microsoft/signalr";
import { getAccessToken } from "./client";
import type { ChannelChatMessageDto, MapTerrainSnapshot, PartyDto, PartyInviteDto, WorldTickSnapshot } from "./types";

export interface GameHubHandlers {
  onMapTerrain: (snap: MapTerrainSnapshot) => void;
  onWorldTick: (snap: WorldTickSnapshot) => void;
  onNavigateScreen: (screen: string) => void;
  onConnectionChanged: (connected: boolean) => void;
  onChatMessage: (message: ChannelChatMessageDto) => void;
  onPartyUpdated?: (party: PartyDto | null) => void;
  onPartyInvite?: (invite: PartyInviteDto) => void;
}

export class GameHubClient {
  private connection: signalR.HubConnection | null = null;
  private instanceId: string | null = null;

  async connect(instanceId: string, handlers: GameHubHandlers): Promise<void> {
    this.instanceId = instanceId;
    const connection = new signalR.HubConnectionBuilder()
      .withUrl("/hubs/game", {
        accessTokenFactory: () => getAccessToken() ?? "",
      })
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    connection.on("MapTerrain", handlers.onMapTerrain);
    connection.on("WorldTick", handlers.onWorldTick);
    connection.on("NavigateScreen", handlers.onNavigateScreen);
    connection.on("ChatMessage", handlers.onChatMessage);
    connection.on("PartyUpdated", (party: PartyDto | null) => handlers.onPartyUpdated?.(party));
    connection.on("PartyInvite", (invite: PartyInviteDto) => handlers.onPartyInvite?.(invite));

    connection.onreconnecting(() => handlers.onConnectionChanged(false));
    connection.onreconnected(async () => {
      handlers.onConnectionChanged(true);
      if (this.instanceId) {
        try {
          await connection.invoke("JoinInstance", this.instanceId);
        } catch {
          // handled by reconnect UI
        }
      }
    });
    connection.onclose(() => handlers.onConnectionChanged(false));

    await connection.start();
    await connection.invoke("JoinInstance", instanceId);
    handlers.onConnectionChanged(true);
    this.connection = connection;
  }

  moveTo(x: number, y: number): void {
    if (!this.connection || !this.instanceId) return;
    if (this.connection.state !== signalR.HubConnectionState.Connected) return;
    void this.connection.invoke("MoveTo", this.instanceId, x, y).catch(() => {});
  }

  async syncChannelGroup(): Promise<void> { if (this.connection && this.instanceId && this.connection.state === signalR.HubConnectionState.Connected) await this.connection.invoke("SyncChannelGroup", this.instanceId); }
  async sendChat(message: string, scope: "Channel" | "Area"): Promise<void> { if (this.connection && this.instanceId && this.connection.state === signalR.HubConnectionState.Connected) await this.connection.invoke("SendChat", this.instanceId, message, scope); }

  castSkill(slotIndex: number, targetX: number | null, targetY: number | null): void {
    if (!this.connection || !this.instanceId) return;
    if (this.connection.state !== signalR.HubConnectionState.Connected) return;
    void this.connection.invoke("CastSkill", this.instanceId, slotIndex, targetX, targetY).catch(() => {});
  }

  useFlask(flaskName: string): void {
    if (!this.connection || !this.instanceId) return;
    if (this.connection.state !== signalR.HubConnectionState.Connected) return;
    void this.connection.invoke("UseFlask", this.instanceId, flaskName).catch(() => {});
  }

  respawn(): void {
    if (!this.connection || !this.instanceId) return;
    if (this.connection.state !== signalR.HubConnectionState.Connected) return;
    void this.connection.invoke("Respawn", this.instanceId).catch(() => {});
  }

  async disconnect(): Promise<void> {
    const conn = this.connection;
    const instId = this.instanceId;
    this.connection = null;
    this.instanceId = null;
    if (!conn) return;
    try {
      if (instId && conn.state === signalR.HubConnectionState.Connected) {
        await conn.invoke("LeaveInstance", instId);
      }
    } catch {
      // ignore disconnect errors
    }
    try {
      await conn.stop();
    } catch {
      // ignore
    }
  }
}

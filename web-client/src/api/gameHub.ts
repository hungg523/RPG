import * as signalR from "@microsoft/signalr";
import { getAccessToken, getValidAccessToken } from "./client";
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
  private connectGen = 0;
  private disposed = false;
  public lastPingMs = 0;
  private lastPingAtMs = 0;

  async connect(instanceId: string, handlers: GameHubHandlers): Promise<void> {
    const gen = ++this.connectGen;
    this.disposed = false;
    this.instanceId = instanceId;
    const connection = new signalR.HubConnectionBuilder()
      .withUrl("/hubs/game", {
        accessTokenFactory: async () => (await getValidAccessToken()) ?? getAccessToken() ?? "",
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
      if (this.disposed || this.connectGen !== gen) return;
      handlers.onConnectionChanged(true);
      if (this.instanceId) {
        try {
          await connection.invoke("JoinInstance", this.instanceId);
        } catch {
          handlers.onConnectionChanged(false);
        }
      }
    });
    connection.onclose(() => handlers.onConnectionChanged(false));

    this.connection = connection;
    await connection.start();
    if (this.disposed || this.connectGen !== gen) {
      await connection.stop().catch(() => {});
      return;
    }
    await connection.invoke("JoinInstance", instanceId);
    if (this.disposed || this.connectGen !== gen) {
      await connection.invoke("LeaveInstance", instanceId).catch(() => {});
      await connection.stop().catch(() => {});
      return;
    }
    handlers.onConnectionChanged(true);
  }

  moveTo(x: number, y: number): void {
    if (!this.connection || !this.instanceId) return;
    if (this.connection.state !== signalR.HubConnectionState.Connected) return;
    const sent = performance.now();
    this.lastPingAtMs = sent;
    void this.connection.invoke("MoveTo", this.instanceId, x, y)
      .then(() => {
        if (this.lastPingAtMs === sent) {
          this.lastPingMs = Math.round(performance.now() - sent);
        }
      })
      .catch(() => {});
  }

  forceMove(x: number, y: number): void {
    if (!this.connection || !this.instanceId) return;
    if (this.connection.state !== signalR.HubConnectionState.Connected) return;
    const sent = performance.now();
    this.lastPingAtMs = sent;
    void this.connection.invoke("ForceMove", this.instanceId, x, y)
      .then(() => {
        if (this.lastPingAtMs === sent) {
          this.lastPingMs = Math.round(performance.now() - sent);
        }
      })
      .catch(() => {});
  }

  quickInteract(minLootRarity: "Common" | "Magic" | "Rare" | "Unique" = "Common", lootFilterMode?: string): void {
    if (!this.connection || !this.instanceId) return;
    if (this.connection.state !== signalR.HubConnectionState.Connected) return;
    const sent = performance.now();
    void this.connection.invoke("QuickInteract", this.instanceId, minLootRarity, lootFilterMode ?? null)
      .then(() => { this.lastPingMs = Math.round(performance.now() - sent); })
      .catch(() => {});
  }

  async syncChannelGroup(): Promise<void> { if (this.connection && this.instanceId && this.connection.state === signalR.HubConnectionState.Connected) await this.connection.invoke("SyncChannelGroup", this.instanceId); }
  async sendChat(message: string, scope: "Channel" | "Area"): Promise<void> { if (this.connection && this.instanceId && this.connection.state === signalR.HubConnectionState.Connected) await this.connection.invoke("SendChat", this.instanceId, message, scope); }

  castSkill(slotIndex: number, targetX: number | null, targetY: number | null): void {
    if (!this.connection || !this.instanceId) return;
    if (this.connection.state !== signalR.HubConnectionState.Connected) return;
    const sent = performance.now();
    void this.connection.invoke("CastSkill", this.instanceId, slotIndex, targetX, targetY)
      .then(() => { this.lastPingMs = Math.round(performance.now() - sent); })
      .catch(() => {});
  }

  castSkillWithOptions(slotIndex: number, targetX: number | null, targetY: number | null, standStill: boolean): void {
    if (!this.connection || !this.instanceId) return;
    if (this.connection.state !== signalR.HubConnectionState.Connected) return;
    const sent = performance.now();
    void this.connection.invoke("CastSkillWithOptions", this.instanceId, slotIndex, targetX, targetY, standStill)
      .then(() => { this.lastPingMs = Math.round(performance.now() - sent); })
      .catch(() => {});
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
    this.disposed = true;
    this.connectGen++;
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

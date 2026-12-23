import { useEffect, useRef, useState } from "react";
import type { GameHubClient } from "../api/gameHub";
import type { MapTerrainSnapshot, NpcDto, WorldTickSnapshot } from "../api/types";
import { updateGameAudio } from "../game/gameAudio";
import type { GameSettings } from "../game/gameSettings";
import { renderArena, type RenderState } from "../game/isoRenderer";
import { evaluateGroundLoot } from "../game/lootFilter";
import { renderMinimap } from "../game/minimapRenderer";

interface Options {
  canvasRef: React.MutableRefObject<HTMLCanvasElement | null>;
  minimapRef: React.MutableRefObject<HTMLCanvasElement | null>;
  hubRef: React.MutableRefObject<GameHubClient | null>;
  terrainRef: React.MutableRefObject<MapTerrainSnapshot>;
  tickRef: React.MutableRefObject<WorldTickSnapshot>;
  renderStateRef: React.MutableRefObject<RenderState>;
  settingsRef: React.MutableRefObject<GameSettings>;
  npcsRef: React.MutableRefObject<NpcDto[]>;
  npcMarkersRef: React.MutableRefObject<Record<string, string> | undefined>;
}

export function useGameLoop({
  canvasRef,
  minimapRef,
  hubRef,
  terrainRef,
  tickRef,
  renderStateRef,
  settingsRef,
  npcsRef,
  npcMarkersRef,
}: Options) {
  const [fps, setFps] = useState(60);
  const [pingMs, setPingMs] = useState(0);
  const lastAutoPickupMsRef = useRef(0);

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
        }
        const livePing = hubRef.current?.lastPingMs ?? 0;
        setPingMs((prev) => (prev === livePing ? prev : livePing));
      }

      updateGameAudio(terrainRef.current, tickRef.current, dt);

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
          renderArena(
            ctx,
            w,
            h,
            dt,
            elapsed,
            terrainRef.current,
            tickRef.current,
            renderStateRef.current,
            cfg,
            npcsRef.current,
            npcMarkersRef.current
          );
        }
      }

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
          renderMinimap(mctx, mini.width, mini.height, terrainRef.current, tickRef.current, npcsRef.current, npcMarkersRef.current);
        }
      }

      rafId = requestAnimationFrame(frame);
    };

    rafId = requestAnimationFrame(frame);
    return () => cancelAnimationFrame(rafId);
  }, [canvasRef, minimapRef, hubRef, terrainRef, tickRef, renderStateRef, settingsRef, npcsRef, npcMarkersRef]);

  return { fps, pingMs };
}

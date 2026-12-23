import type { MapTerrainSnapshot, NpcDto, Vec2Dto, WorldTickSnapshot } from "../../api/types";
import { getCombatantImage, getHeroSheetImage, getHeroSpriteImage, getNpcSpriteImage } from "../assetLoader";
import { playFootstep } from "../gameAudio";
import type { GameSettings } from "../gameSettings";
import { computePose, deathPose, drawPosedSprite, pendingImpacts, shadowScale, type Pose, type SpriteSource } from "./entityAnimator";
import { ISO_HALF_H, ISO_HALF_W, findNpcAtWorld, type RenderState } from "./isoMath";
import type { Palette } from "./terrainLayer";
import { drawDirectionalShadow, resolveBiomeProfile } from "./biomeVisuals";
import { CANVAS_FONTS, getCanvasTheme } from "./themeTokens";
import { drawBreakable, drawSingleProp } from "./propLayer";

const MAX_FLOATING_NUMBERS = 30;
const PLAYER_ATTACK_SECONDS = 0.34;
const DUST_RGB = "196,182,158";

type DrawKind = "prop" | "breakable" | "monster" | "other" | "npc" | "player";

interface DrawSlot {
  kind: DrawKind;
  depth: number;
  index: number;
  screenX: number;
  screenY: number;
}

const drawSlotPool: DrawSlot[] = [];
const activeDrawQueue: DrawSlot[] = [];
const scratchScreen: Vec2Dto = { x: 0, y: 0 };
const floatingNumberFonts = new Map<string, string>();

function enqueueDrawSlot(kind: DrawKind, depth: number, index: number, screenX = 0, screenY = 0): void {
  const slotIdx = activeDrawQueue.length;
  let slot = drawSlotPool[slotIdx];
  if (!slot) {
    slot = { kind, depth, index, screenX, screenY };
    drawSlotPool[slotIdx] = slot;
  } else {
    slot.kind = kind;
    slot.depth = depth;
    slot.index = index;
    slot.screenX = screenX;
    slot.screenY = screenY;
  }
  activeDrawQueue.push(slot);
}

export function renderEntityLayer(
  ctx: CanvasRenderingContext2D,
  width: number,
  height: number,
  dt: number,
  elapsed: number,
  tick: WorldTickSnapshot,
  state: RenderState,
  settings: GameSettings,
  cam: Vec2Dto,
  halfW: number,
  halfH: number,
  _pal: Palette,
  npcs: readonly NpcDto[],
  npcQuestMarkers: Readonly<Record<string, string>> | undefined,
  w2s: (pt: Vec2Dto, c: Vec2Dto) => Vec2Dto,
  terrain?: MapTerrainSnapshot
): void {
  const theme = getCanvasTheme();
  const zoom = state.smoothZoom ?? settings.cameraZoom;
  const particles = settings.vfxLevel !== "low";
  const biomeProfile = resolveBiomeProfile(terrain?.areaId, terrain?.tileset);
  state.anim.beginFrame(dt);
  const damageColors: Record<string, string> = {
    Fire: theme.telegraphDanger,
    Cold: theme.resEs,
    Lightning: theme.damageLightning,
    Chaos: theme.dotViolet,
    Acid: theme.damageAcid,
  };

  activeDrawQueue.length = 0;
  const props = terrain?.props;
  const breakables = tick.breakables;
  const otherPlayers = tick.otherPlayers;
  const playerPos = state.smoothPlayer ?? tick.player.position;
  const playerDepth = playerPos.x + playerPos.y;
  const pScreen = w2s(playerPos, cam);
  if (breakables) {
    for (let i = 0; i < breakables.length; i++) {
      const b = breakables[i];
      if (!b.isBroken) { state.seenUnbrokenBreakableIds.add(b.id); continue; }
      if (state.seenUnbrokenBreakableIds.has(b.id) && !state.brokenBreakableIds.has(b.id)) {
        state.brokenBreakableIds.add(b.id);
        state.seenUnbrokenBreakableIds.delete(b.id);
        const count = 6 + Math.floor(Math.random() * 3);
        for (let j = 0; j < count; j++) {
          const angle = (Math.PI * 2 * j) / count + Math.random() * 0.25;
          const speed = 1.2 + Math.random() * 2.2;
          state.debrisParticles.push({ x: b.position.x, y: b.position.y, vx: Math.cos(angle) * speed, vy: Math.sin(angle) * speed, life: 0.45 + Math.random() * 0.25, maxLife: 0.7, color: [theme.borderSubtle, theme.interactableGold, theme.flameCrystal][j % 3], size: 2 + Math.random() * 2 });
        }
      }
    }
  }
  if (props) {
    const margin = 128 * zoom;
    for (let i = 0; i < props.length; i++) {
      const prop = props[i];
      const sp = w2s(prop.position, cam);
      if (sp.x < -margin || sp.x > width + margin || sp.y < -margin || sp.y > height + margin) continue;
      enqueueDrawSlot("prop", prop.position.x + prop.position.y, i, sp.x, sp.y);
    }
  }
  if (breakables) {
    for (let i = 0; i < breakables.length; i++) {
      const b = breakables[i];
      if (b.isBroken) continue;
      const sp = w2s(b.position, cam);
      const margin = 160 * zoom;
      if (sp.x < -margin || sp.x > width + margin || sp.y < -margin || sp.y > height + margin) continue;
      enqueueDrawSlot("breakable", b.position.x + b.position.y, i, sp.x, sp.y);
    }
  }

  // Active ground hazards (telegraph warning vs live pulsing zone)
  for (const hz of tick.activeHazards ?? []) {
    const pt = w2s(hz.center, cam);
    const rx = Math.max(12, hz.radiusMeters * halfW);
    const ry = Math.max(6, hz.radiusMeters * halfH);
    const col = damageColors[hz.damageType] ?? theme.telegraphDanger;
    const pulse = 0.72 + Math.sin(elapsed * (hz.isActive ? 11 : 6)) * 0.28;
    ctx.save();
    if (hz.isTelegraphing && !hz.isActive) {
      ctx.beginPath();
      ctx.ellipse(pt.x, pt.y, rx, ry, 0, 0, Math.PI * 2);
      ctx.globalAlpha = 0.16 * pulse;
      ctx.fillStyle = col;
      ctx.fill();
      ctx.globalAlpha = 0.85;
      ctx.setLineDash([7, 5]);
      ctx.strokeStyle = col;
      ctx.lineWidth = 2;
      ctx.stroke();
    } else if (hz.isActive) {
      ctx.beginPath();
      ctx.ellipse(pt.x, pt.y, rx, ry, 0, 0, Math.PI * 2);
      ctx.globalAlpha = 0.34 * pulse;
      ctx.fillStyle = col;
      ctx.fill();
      ctx.globalAlpha = 0.92;
      ctx.strokeStyle = col;
      ctx.lineWidth = 2.6;
      ctx.stroke();
    }
    ctx.restore();
  }

  // Skill visual pings
  if (settings.vfxLevel !== "low") {
    const alphaScale = settings.vfxLevel === "medium" ? 0.6 : 1.0;
    for (const vp of tick.visualPings) {
      if (state.vfx.handles(vp)) continue;
      const fade = Math.max(0, Math.min(1, vp.remainingSeconds / Math.max(0.01, vp.totalSeconds)));
      const pt = w2s(vp.center, cam);
      const col = damageColors[vp.damageType] ?? theme.beneficialTeal;
      ctx.save();
      ctx.globalAlpha = 0.25 * fade * alphaScale;
      ctx.beginPath();
      ctx.ellipse(pt.x, pt.y, vp.radiusMeters * halfW * 0.9, vp.radiusMeters * halfH * 0.9, 0, 0, Math.PI * 2);
      ctx.fillStyle = col;
      ctx.fill();
      ctx.globalAlpha = 0.8 * fade * alphaScale;
      ctx.strokeStyle = col;
      ctx.lineWidth = 2;
      ctx.stroke();
      ctx.restore();
    }
  }

  // Optional skill range indicator ring around player
  const ringMeters = state.hoveredRangeMeters ?? (settings.showSkillRangeRing === "always" ? 11.5 : null);
  if (settings.showSkillRangeRing !== "off" && ringMeters && ringMeters > 0 && state.smoothPlayer) {
    const pCenter = w2s(state.smoothPlayer, cam);
    ctx.save();
    ctx.beginPath();
    ctx.ellipse(pCenter.x, pCenter.y, ringMeters * halfW, ringMeters * halfH, 0, 0, Math.PI * 2);
    ctx.setLineDash([6, 5]);
    ctx.strokeStyle = "rgba(232,195,106,0.48)";
    ctx.lineWidth = 1.5;
    ctx.stroke();
    ctx.restore();
  }

  state.motionFx.update(dt);
  state.motionFx.drawGround(ctx, (pt) => w2s(pt, cam), zoom);
  state.anim.drawCorpses(ctx, (pt) => w2s(pt, cam), zoom);

  // Unified depth sorted entities (pooled slots, zero per-frame closures)
  for (let i = 0; i < tick.monsters.length; i++) {
    const m = tick.monsters[i];
    const mp = state.smoothMonsters.get(m.id) ?? m.position;
    const ms = w2s(mp, cam); const margin = 160 * zoom;
    if (ms.x < -margin || ms.x > width + margin || ms.y < -margin || ms.y > height + margin) continue;
    enqueueDrawSlot("monster", mp.x + mp.y, i);
  }
  if (otherPlayers) {
    for (let i = 0; i < otherPlayers.length; i++) {
      const o = otherPlayers[i];
      const op = state.smoothOthers.get(o.characterId) ?? o.position;
      const os = w2s(op, cam); const margin = 160 * zoom;
      if (os.x < -margin || os.x > width + margin || os.y < -margin || os.y > height + margin) continue;
      enqueueDrawSlot("other", op.x + op.y, i);
    }
  }
  const hoveredNpc = npcs.length > 0 && state.hoverWorld ? findNpcAtWorld(state.hoverWorld, npcs) : null;
  for (let i = 0; i < npcs.length; i++) {
    const npc = npcs[i];
    const ns = w2s({ x: npc.worldX, y: npc.worldY }, cam); const margin = 160 * zoom;
    if (ns.x < -margin || ns.x > width + margin || ns.y < -margin || ns.y > height + margin) continue;
    enqueueDrawSlot("npc", npc.worldX + npc.worldY, i);
  }
  const smoothPlayer = state.smoothPlayer;
  if (smoothPlayer) {
    enqueueDrawSlot("player", smoothPlayer.x + smoothPlayer.y, 0);
  }

  activeDrawQueue.sort((a, b) => a.depth - b.depth);
  try {
    for (let qi = 0; qi < activeDrawQueue.length; qi++) {
      const slot = activeDrawQueue[qi];
      switch (slot.kind) {
        case "prop": {
          const prop = props![slot.index];
          scratchScreen.x = slot.screenX;
          scratchScreen.y = slot.screenY;
          const size = 56 * prop.scale * zoom;
          const x = scratchScreen.x - size * 0.5;
          const y = scratchScreen.y - size * 0.82;
          const w = size;
          const h = size * 0.88;
          const overlaps =
            smoothPlayer !== null &&
            slot.depth > playerDepth &&
            pScreen.x >= x - 14 &&
            pScreen.x <= x + w + 14 &&
            pScreen.y >= y - 14 &&
            pScreen.y <= y + h + 14;
          drawSingleProp(ctx, prop, scratchScreen, elapsed, settings, zoom, overlaps ? 0.45 : 1, biomeProfile);
          break;
        }
        case "breakable": {
          const b = breakables![slot.index];
          scratchScreen.x = slot.screenX;
          scratchScreen.y = slot.screenY;
          drawBreakable(ctx, b, scratchScreen, settings, zoom, biomeProfile);
          break;
        }
        case "monster": {
          const m = tick.monsters[slot.index];
          const mp = state.smoothMonsters.get(m.id) ?? m.position;
          const pos = w2s(mp, cam);
          const isBoss = m.kind === "Boss";
          const isElite = m.kind === "EliteMonster";
          const rarity = m.rarity ?? (isBoss ? "Boss" : isElite ? "Rare" : "Normal");
          const isRare = !isBoss && (rarity === "Rare" || isElite);
          const isMagic = !isBoss && !isRare && rarity === "Magic";
          const isTargeted = m.id === state.hoveredTargetId || m.id === state.selectedTargetId;
          const r = (isBoss ? 25 : isRare ? 16.5 : isMagic ? 13.8 : 12) * zoom;

          const anim = state.anim.observe(m.id, mp, m.health, dt, { aiState: m.aiState, focus: smoothPlayer });
          const pose = computePose(anim, elapsed, zoom, isBoss ? 1.4 : isElite ? 1.15 : 1);
          if (state.anim.takeFootfall(anim)) {
            if (particles) state.motionFx.footstep(mp, anim.facing, isBoss ? 2.2 : isElite ? 1.4 : 0.85, DUST_RGB);
            if (isBoss) playFootstep(true);
            if (isBoss && settings.screenShake > 0) state.shakeTimer = Math.max(state.shakeTimer, 0.05);
          }

          if (settings.showShadows) {
            const sh = shadowScale(pose, zoom);
            drawDirectionalShadow(ctx, pos.x + pose.dx * 0.5, pos.y + r * 0.58, r * 0.9 * sh, r * 0.36 * sh, r * (isBoss ? 2.4 : 1.9), biomeProfile, zoom, 1.0);
          }

          if (isTargeted) {
            ctx.save();
            ctx.beginPath();
            ctx.ellipse(pos.x, pos.y + r * 0.48, r * 1.15, r * 0.55, 0, 0, Math.PI * 2);
            ctx.strokeStyle = isBoss ? theme.textGold : theme.telegraphDanger;
            ctx.lineWidth = 2.2;
            ctx.stroke();
            ctx.restore();
          }

          const spr = getCombatantImage(m.templateId);
          const flash = state.vfx.hitFlash(m.id);
          const isReturning = m.aiState === "Returning";
          if (isReturning) {
            ctx.save();
            ctx.globalAlpha = 0.62;
          }
          if (spr) {
            const sprite: SpriteSource = { img: spr };
            pose.flashWhite = Math.max(pose.flashWhite, 0.85 * flash);
            anim.corpse = { sprite, w: r * 2, h: r * 2, footDy: r, heavy: isBoss };
            drawPosedSprite(ctx, sprite, pos.x, pos.y + r, r * 2, r * 2, anim.facing, pose);
          } else {
            ctx.beginPath();
            ctx.arc(pos.x, pos.y, r, 0, Math.PI * 2);
            ctx.fillStyle = isBoss ? theme.telegraphDanger : isElite ? theme.rarityRare : theme.resHealth;
            ctx.fill();
            if (flash > 0) {
              ctx.save();
              ctx.globalAlpha = 0.85 * flash;
              ctx.fillStyle = theme.hitFlash;
              ctx.fill();
              ctx.restore();
            }
          }
          if (isReturning) {
            ctx.restore();
          }

          ctx.beginPath();
          ctx.arc(pos.x, pos.y, r + 2, 0, Math.PI * 2);
          ctx.strokeStyle = isBoss ? theme.borderGold : isRare ? theme.rarityRare : isMagic ? theme.rarityMagic : isTargeted ? theme.textHighlight : theme.borderSubtle;
          ctx.lineWidth = isTargeted ? 2.4 : 1.8;
          ctx.stroke();

          if (isRare || isMagic) {
            ctx.beginPath();
            ctx.arc(pos.x, pos.y, r + 4, 0, Math.PI * 2);
            ctx.strokeStyle = isRare ? theme.rarityRare : theme.rarityMagic;
            ctx.lineWidth = 2.2;
            ctx.stroke();
          }

          // G1: Rare Affix Pack aura ring
          if (m.rarePackColorHex && /^#[0-9a-fA-F]{6}$/.test(m.rarePackColorHex)) {
            ctx.save();
            ctx.beginPath();
            ctx.arc(pos.x, pos.y, r + 5.5, 0, Math.PI * 2);
            ctx.setLineDash([6, 4]);
            ctx.strokeStyle = m.rarePackColorHex;
            ctx.lineWidth = 2.4;
            ctx.stroke();
            ctx.restore();
          }

          // G2: Boss choreography vulnerable / enraged ring
          if (isBoss && (m.bossIsVulnerable || m.bossIsEnraged)) {
            ctx.save();
            const pulseR = r + 10 + Math.sin(elapsed * 8) * 2;
            ctx.beginPath();
            ctx.arc(pos.x, pos.y, pulseR, 0, Math.PI * 2);
            ctx.strokeStyle = m.bossIsVulnerable ? theme.bossVulnerable : theme.bossEnraged;
            ctx.lineWidth = 3;
            ctx.stroke();
            ctx.restore();
          }

          if (m.isImmuneToDamage && !isReturning) {
            ctx.beginPath();
            ctx.arc(pos.x, pos.y, r + 8, 0, Math.PI * 2);
            ctx.strokeStyle = theme.resEs;
            ctx.lineWidth = 2.5;
            ctx.stroke();
          }

          // Telegraph windup arc & cast bar
          if (m.telegraphSkillName && (m.telegraphRemainingSeconds ?? 0) > 0) {
            const total = Math.max(0.05, m.telegraphTotalSeconds ?? 1);
            const frac = Math.max(0, Math.min(1, 1 - (m.telegraphRemainingSeconds ?? 0) / total));
            ctx.save();
            ctx.beginPath();
            ctx.arc(pos.x, pos.y, r + 6, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * frac);
            ctx.strokeStyle = theme.telegraphDanger;
            ctx.lineWidth = 3;
            ctx.stroke();
            ctx.restore();
          }

          const damaged = m.health < m.maxHealth - 0.5;
          const showHpBar =
            settings.healthBars === "always" ||
            (settings.healthBars === "damaged" && (damaged || isBoss || isRare || isMagic || isTargeted)) ||
            (settings.healthBars === "boss" && (isBoss || isTargeted));
          const barW = isBoss ? 92 : isRare ? 58 : isMagic ? 48 : 38;
          if (showHpBar) {
            const hpPct = m.maxHealth > 0 ? Math.max(0, Math.min(1, m.health / m.maxHealth)) : 0;
            ctx.fillStyle = theme.bgCanvas;
            ctx.fillRect(pos.x - barW / 2, pos.y - r - 14, barW, 6);
            ctx.fillStyle = theme.resHealth;
            ctx.fillRect(pos.x - barW / 2, pos.y - r - 14, barW * hpPct, 6);
            ctx.strokeStyle = theme.borderSubtle;
            ctx.strokeRect(pos.x - barW / 2, pos.y - r - 14, barW, 6);
          }

          if (isBoss || isRare || isMagic) {
            const label = isBoss ? `${m.name} (P${m.bossPhase})` : m.name;
            ctx.font = isBoss ? CANVAS_FONTS.display(12, 700) : CANVAS_FONTS.ui(11, 600);
            ctx.textAlign = "center";
            ctx.fillStyle = isBoss ? theme.textGold : isRare ? theme.rarityRare : theme.rarityMagic;
            ctx.fillText(label, pos.x, pos.y - r - 20);
          }
          if (m.dotCount > 0) {
            ctx.font = CANVAS_FONTS.ui(10, 600);
            ctx.textAlign = "left";
            ctx.fillStyle = theme.dotViolet;
            ctx.fillText(`DoT x${m.dotCount}`, pos.x + barW / 2 + 5, pos.y - r - 8);
          }
          break;
        }
        case "other": {
          const o = otherPlayers![slot.index];
          const op = state.smoothOthers.get(o.characterId) ?? o.position;
          const oScreen = w2s(op, cam);
          const auraFill = !o.isAlive
            ? "rgba(140,130,120,0.22)"
            : o.inCombat
              ? "rgba(232,195,106,0.22)"
              : "rgba(92,196,232,0.24)";
          const auraStroke = !o.isAlive ? theme.deadMuted : o.inCombat ? theme.textGold : theme.allyCyan;
          ctx.beginPath();
          ctx.arc(oScreen.x, oScreen.y, 19 * zoom, 0, Math.PI * 2);
          ctx.fillStyle = auraFill;
          ctx.fill();
          ctx.strokeStyle = auraStroke;
          ctx.lineWidth = 2;
          ctx.stroke();

          const oAnim = state.anim.observe(o.characterId, op, o.health, dt, { isAlive: o.isAlive });
          const oPose = o.isAlive ? computePose(oAnim, elapsed, zoom, 0.7) : deathPose(oAnim.deadSeconds, oAnim.facing, zoom);
          if (particles && o.isAlive && state.anim.takeFootfall(oAnim)) state.motionFx.footstep(op, oAnim.facing, 0.8, DUST_RGB);
          const otherSheet = getHeroSheetImage(o.archetype);
          if (otherSheet) {
            const moving = o.isAlive && oAnim.speed > 0.35;
            const frame = !o.isAlive ? 0 : moving ? Math.floor(oAnim.walkPhase * 2) % 4 : Math.floor(elapsed * 5) % 4;
            const fw = otherSheet.width / 4;
            const fh = otherSheet.height / 4;
            ctx.save();
            ctx.globalAlpha = 0.94;
            drawPosedSprite(ctx, { img: otherSheet, src: [frame * fw, (moving ? 1 : 0) * fh, fw, fh] }, oScreen.x, oScreen.y + 18 * zoom, 44 * zoom, 44 * zoom, oAnim.facing, oPose);
            ctx.restore();
          } else {
            const otherImg = getHeroSpriteImage(o.archetype);
            if (otherImg) {
              ctx.save();
              ctx.globalAlpha = 0.94;
              drawPosedSprite(ctx, { img: otherImg }, oScreen.x, oScreen.y + 16 * zoom, 40 * zoom, 40 * zoom, oAnim.facing, oPose);
              ctx.restore();
            } else {
              ctx.beginPath();
              ctx.arc(oScreen.x, oScreen.y, 11 * zoom, 0, Math.PI * 2);
              ctx.fillStyle = theme.allyCyan;
              ctx.fill();
            }
          }

          const otherHp = o.maxHealth > 0 ? Math.max(0, Math.min(1, o.health / o.maxHealth)) : 0;
          const oBarW = 44 * zoom;
          ctx.fillStyle = theme.bgCanvas;
          ctx.fillRect(oScreen.x - oBarW / 2, oScreen.y - 26 * zoom, oBarW, 5);
          ctx.fillStyle = theme.allyCyan;
          ctx.fillRect(oScreen.x - oBarW / 2, oScreen.y - 26 * zoom, oBarW * otherHp, 5);
          ctx.strokeStyle = theme.borderSubtle;
          ctx.lineWidth = 1;
          ctx.strokeRect(oScreen.x - oBarW / 2, oScreen.y - 26 * zoom, oBarW, 5);

          const oName = `${o.name} Lv.${o.level}`;
          ctx.font = CANVAS_FONTS.ui(11, 600);
          const oBoxW = Math.max(88, Math.ceil(ctx.measureText(oName).width) + 14);
          ctx.fillStyle = "rgba(14,12,11,0.82)";
          ctx.fillRect(oScreen.x - oBoxW / 2, oScreen.y + 18 * zoom, oBoxW, 17);
          ctx.fillStyle = theme.allyLabel;
          ctx.textAlign = "center";
          ctx.fillText(oName, oScreen.x, oScreen.y + 18 * zoom + 12);
          break;
        }
        case "npc": {
          const npc = npcs[slot.index];
          const nScreen = w2s({ x: npc.worldX, y: npc.worldY }, cam);
          const isHovered = hoveredNpc?.id === npc.id;
          const isHostileFaction = npc.faction === "Ashen Choir";
          const ringColor = isHostileFaction ? theme.hostileRing : theme.textGold;

          if (settings.showShadows) {
            drawDirectionalShadow(ctx, nScreen.x, nScreen.y + 12 * zoom, 15 * zoom, 6 * zoom, 32 * zoom, biomeProfile, zoom, 1.0);
          }
          ctx.beginPath();
          ctx.arc(nScreen.x, nScreen.y, (isHovered ? 23 : 19) * zoom, 0, Math.PI * 2);
          ctx.fillStyle = isHovered
            ? (isHostileFaction ? "rgba(224,109,83,0.28)" : "rgba(232,195,106,0.28)")
            : "rgba(232,195,106,0.14)";
          ctx.fill();
          ctx.strokeStyle = ringColor;
          ctx.lineWidth = isHovered ? 2.4 : 1.4;
          ctx.stroke();

          const npcImg = getNpcSpriteImage(npc.spriteId);
          if (npcImg) {
            const size = 46 * zoom;
            ctx.drawImage(npcImg, nScreen.x - size / 2, nScreen.y - size * 0.66, size, size);
          } else {
            ctx.beginPath();
            ctx.arc(nScreen.x, nScreen.y - 6 * zoom, 11 * zoom, 0, Math.PI * 2);
            ctx.fillStyle = isHostileFaction ? theme.hostileNpc : theme.borderGold;
            ctx.fill();
          }

          const markerY = nScreen.y - 35 * zoom + Math.sin(elapsed * 3.5 + npc.worldX) * 2;
          const qMarker = npcQuestMarkers?.[npc.id];
          if (qMarker === "TurnIn" || qMarker === "Available") {
            ctx.font = CANVAS_FONTS.display(17, 700);
            ctx.textAlign = "center";
            ctx.fillStyle = theme.bgCanvas;
            ctx.fillText(qMarker === "TurnIn" ? "?" : "!", nScreen.x + 1, markerY + 5);
            ctx.fillStyle = qMarker === "TurnIn" ? theme.questTurnIn : theme.questAvailable;
            ctx.fillText(qMarker === "TurnIn" ? "?" : "!", nScreen.x, markerY + 4);
          } else {
            ctx.beginPath();
            ctx.moveTo(nScreen.x, markerY - 5);
            ctx.lineTo(nScreen.x + 4, markerY);
            ctx.lineTo(nScreen.x, markerY + 5);
            ctx.lineTo(nScreen.x - 4, markerY);
            ctx.closePath();
            ctx.fillStyle = isHovered ? theme.textHighlight : ringColor;
            ctx.fill();
          }

          ctx.font = isHovered ? CANVAS_FONTS.display(12, 700) : CANVAS_FONTS.display(11, 600);
          const tag = npc.quickActionScreen ? `${npc.name} [${npc.quickActionScreen}]` : npc.name;
          const boxW = Math.max(84, Math.ceil(ctx.measureText(tag).width) + 14);
          ctx.fillStyle = isHovered ? "rgba(28,22,14,0.95)" : "rgba(14,12,11,0.82)";
          ctx.fillRect(nScreen.x - boxW / 2, nScreen.y + 17 * zoom, boxW, 17);
          ctx.strokeStyle = isHovered ? ringColor : "rgba(232,195,106,0.35)";
          ctx.lineWidth = 1;
          ctx.strokeRect(nScreen.x - boxW / 2, nScreen.y + 17 * zoom, boxW, 17);
          ctx.fillStyle = isHovered ? theme.textHighlight : ringColor;
          ctx.textAlign = "center";
          ctx.fillText(tag, nScreen.x, nScreen.y + 17 * zoom + 12);
          break;
        }
        case "player": {
          if (!smoothPlayer) break;
          const alive = tick.player.isAlive;
          const pAnim = state.anim.observe(tick.player.id, smoothPlayer, tick.player.health, dt, { isAlive: alive });
          const castTarget = state.anim.takeNewCastsFrom(tick.visualPings, smoothPlayer);
          if (castTarget && alive) state.anim.startAttack(pAnim, smoothPlayer, castTarget, PLAYER_ATTACK_SECONDS);
          const pPose: Pose = alive ? computePose(pAnim, elapsed, zoom, 0.7) : deathPose(pAnim.deadSeconds, pAnim.facing, zoom);
          const pFacing = pAnim.facing;
          if (alive && state.anim.takeFootfall(pAnim)) {
            if (particles) state.motionFx.footstep(smoothPlayer, pAnim.facing, 1, DUST_RGB);
            playFootstep();
          }

          if (settings.showShadows) {
            const sh = shadowScale(pPose, zoom);
            drawDirectionalShadow(ctx, pScreen.x, pScreen.y + 12 * zoom, 15 * zoom * sh, 6 * zoom * sh, 34 * zoom, biomeProfile, zoom, 1.0);
          }
          ctx.beginPath();
          ctx.arc(pScreen.x, pScreen.y, 20 * zoom, 0, Math.PI * 2);
          ctx.fillStyle = "rgba(46,176,138,0.22)";
          ctx.fill();
          ctx.strokeStyle = theme.beneficialTeal;
          ctx.lineWidth = 2;
          ctx.stroke();

          if (particles) state.motionFx.drawGhosts(ctx, (pt) => w2s(pt, cam));

          const heroSheet = getHeroSheetImage(tick.player.archetype);
          if (heroSheet) {
            let row = 0;
            let frame = Math.floor(elapsed * 5) % 4;
            if (!alive) {
              frame = 0;
            } else if (pAnim.attackT > 0) {
              row = 2;
              frame = Math.min(3, Math.floor((1 - pAnim.attackT) * 4));
            } else if (tick.player.activeCast) {
              row = 3;
              frame = Math.floor(elapsed * 9) % 4;
            } else if (pAnim.speed > 0.35) {
              row = 1;
              frame = Math.floor(pAnim.walkPhase * 2) % 4;
            }
            const fw = heroSheet.width / 4;
            const fh = heroSheet.height / 4;
            const sprite: SpriteSource = { img: heroSheet, src: [frame * fw, row * fh, fw, fh] };
            if (particles && alive) {
              state.motionFx.trail(tick.player.id, dt, pAnim.speed, {
                pos: smoothPlayer, footDy: 18 * zoom, sprite, w: 48 * zoom, h: 48 * zoom, facing: pFacing, pose: pPose,
              });
            }
            drawPosedSprite(ctx, sprite, pScreen.x, pScreen.y + 18 * zoom, 48 * zoom, 48 * zoom, pFacing, pPose);
          } else {
            const heroImg = getHeroSpriteImage(tick.player.archetype);
            if (heroImg) {
              drawPosedSprite(ctx, { img: heroImg }, pScreen.x, pScreen.y + 18 * zoom, 44 * zoom, 44 * zoom, pFacing, pPose);
            } else {
              ctx.beginPath();
              ctx.arc(pScreen.x, pScreen.y, 12 * zoom, 0, Math.PI * 2);
              ctx.fillStyle = theme.heroFallback;
              ctx.fill();
            }
          }

          const grace = tick.player.respawnGraceRemainingSeconds ?? 0;
          if (grace > 0) {
            ctx.save();
            ctx.beginPath();
            ctx.arc(pScreen.x, pScreen.y, 25 + Math.sin(elapsed * 6) * 1.5, 0, Math.PI * 2);
            ctx.fillStyle = "rgba(232,195,106,0.16)";
            ctx.fill();
            ctx.setLineDash([5, 4]);
            ctx.strokeStyle = theme.textGold;
            ctx.lineWidth = 2.2;
            ctx.stroke();
            ctx.restore();

            const graceLabel = `Protected ${Math.ceil(grace)}s`;
            ctx.font = CANVAS_FONTS.ui(11, 600);
            ctx.textAlign = "center";
            ctx.fillStyle = theme.shadowInk;
            ctx.fillText(graceLabel, pScreen.x + 1, pScreen.y - 30 + 1);
            ctx.fillStyle = theme.textGold;
            ctx.fillText(graceLabel, pScreen.x, pScreen.y - 30);
          }

          ctx.fillStyle = "rgba(14,12,11,0.82)";
          ctx.fillRect(pScreen.x - 56, pScreen.y + 18, 112, 17);
          ctx.fillStyle = theme.textPrimary;
          ctx.font = CANVAS_FONTS.ui(11, 600);
          ctx.textAlign = "center";
          ctx.fillText(`${tick.player.name} Lv.${tick.player.level}`, pScreen.x, pScreen.y + 30);
          break;
        }
      }
    }
  } finally {
    activeDrawQueue.length = 0;
  }

  let debrisWrite = 0;
  const debris = state.debrisParticles;
  for (let i = 0; i < debris.length; i++) {
    const d = debris[i];
    d.life -= dt;
    d.x += d.vx * dt;
    d.y += d.vy * dt;
    if (d.life <= 0) continue;
    const sp = w2s({ x: d.x, y: d.y }, cam);
    if (debrisWrite === 0) ctx.save();
    ctx.globalAlpha = Math.max(0, d.life / d.maxLife);
    ctx.fillStyle = d.color;
    ctx.fillRect(sp.x, sp.y, d.size, d.size);
    debris[debrisWrite++] = d;
  }
  if (debrisWrite > 0) ctx.restore();
  debris.length = debrisWrite;
  state.anim.endFrame(pendingImpacts(tick.visualPings));

  // Skill VFX layer (iso pixel space anchored at world origin)
  ctx.save();
  ctx.translate(width * 0.5 - (cam.x - cam.y) * halfW, height * 0.48 - (cam.x + cam.y) * halfH);
  ctx.scale(halfW / ISO_HALF_W, halfH / ISO_HALF_H);
  state.vfx.draw(ctx);
  ctx.restore();

  // Floating damage numbers with smooth float-up and fade (capped at 30)
  if (settings.damageNumbers !== "off") {
    let visibleStart = Math.max(0, tick.floatingNumbers.length - MAX_FLOATING_NUMBERS);
    for (let i = tick.floatingNumbers.length - 1, count = 0; i >= 0 && count < MAX_FLOATING_NUMBERS; i--) if ((tick.floatingNumbers[i].delaySeconds ?? 0) <= 0) count++; else visibleStart = Math.max(visibleStart, i + 1);
    for (let i = visibleStart; i < tick.floatingNumbers.length; i++) {
      const fn = tick.floatingNumbers[i];
      if ((fn.delaySeconds ?? 0) > 0) continue;
      if (settings.damageNumbers === "crits" && !fn.isCritical) continue;
      const total = Math.max(0.05, fn.totalSeconds || 0.8);
      const progress = Math.max(0, Math.min(1, 1 - fn.remainingSeconds / total));
      const floatY = progress * 26;
      const alpha = progress > 0.65 ? Math.max(0, 1 - (progress - 0.65) / 0.35) : 1;
      const pt = w2s(fn.position, cam);
      const col = fn.isImmune ? theme.resEs : fn.isCritical ? theme.textGold : fn.isDot ? theme.dotViolet : theme.textPrimary;
      ctx.save();
      ctx.globalAlpha = alpha;
      const pop = 1 + 0.7 * Math.max(0, 1 - (fn.totalSeconds - fn.remainingSeconds) / 0.15);
      const fnSize = Math.round((fn.isCritical ? 19 : 13) * pop);
      const fontKey = `${fn.isCritical ? 1 : 0}:${fnSize}`;
      let font = floatingNumberFonts.get(fontKey);
      if (!font) { font = fn.isCritical ? CANVAS_FONTS.display(fnSize, 700) : CANVAS_FONTS.ui(fnSize, 600); floatingNumberFonts.set(fontKey, font); }
      ctx.font = font;
      ctx.textAlign = "center";
      ctx.fillStyle = theme.shadowInk;
      ctx.fillText(fn.text, pt.x + 1, pt.y - 29 - floatY);
      ctx.fillStyle = col;
      ctx.fillText(fn.text, pt.x, pt.y - 30 - floatY);
      ctx.restore();
    }
  }

}

import type { NpcDto, Vec2Dto, WorldTickSnapshot } from "../../api/types";
import { getCombatantImage, getHeroSheetImage, getHeroSpriteImage, getNpcSpriteImage } from "../assetLoader";
import type { GameSettings } from "../gameSettings";
import { ISO_HALF_H, ISO_HALF_W, findNpcAtWorld, type RenderState } from "./isoMath";
import type { Palette } from "./terrainLayer";
import { getCanvasTheme } from "./themeTokens";

const MAX_FLOATING_NUMBERS = 30;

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
  pal: Palette,
  npcs: readonly NpcDto[],
  npcQuestMarkers: Readonly<Record<string, string>> | undefined,
  w2s: (pt: Vec2Dto, c: Vec2Dto) => Vec2Dto
): void {
  const theme = getCanvasTheme();
  const zoom = settings.cameraZoom;
  const damageColors: Record<string, string> = {
    Fire: theme.telegraphDanger,
    Cold: theme.resEs,
    Lightning: theme.damageLightning,
    Chaos: theme.dotViolet,
    Acid: theme.damageAcid,
  };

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

  // Monsters & Bosses
  for (const m of tick.monsters) {
    const mp = state.smoothMonsters.get(m.id) ?? m.position;
    const pos = w2s(mp, cam);
    const isBoss = m.kind === "Boss";
    const isElite = m.kind === "EliteMonster";
    const isTargeted = m.id === state.hoveredTargetId || m.id === state.selectedTargetId;
    const r = (isBoss ? 25 : isElite ? 16 : 12) * zoom;

    if (settings.showShadows) {
      ctx.beginPath();
      ctx.ellipse(pos.x, pos.y + r * 0.55, r * 0.85, r * 0.35, 0, 0, Math.PI * 2);
      ctx.fillStyle = "rgba(0,0,0,0.45)";
      ctx.fill();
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
    if (spr) {
      ctx.drawImage(spr, pos.x - r, pos.y - r, r * 2, r * 2);
    } else {
      ctx.beginPath();
      ctx.arc(pos.x, pos.y, r, 0, Math.PI * 2);
      ctx.fillStyle = isBoss ? theme.telegraphDanger : isElite ? theme.rarityRare : theme.resHealth;
      ctx.fill();
    }

    const flash = state.vfx.hitFlash(m.id);
    if (flash > 0) {
      ctx.save();
      ctx.globalAlpha = 0.85 * flash;
      ctx.fillStyle = theme.hitFlash;
      ctx.beginPath();
      ctx.arc(pos.x, pos.y, r + 2, 0, Math.PI * 2);
      ctx.fill();
      ctx.restore();
    }

    ctx.beginPath();
    ctx.arc(pos.x, pos.y, r + 2, 0, Math.PI * 2);
    ctx.strokeStyle = isBoss ? theme.borderGold : isTargeted ? theme.textHighlight : theme.borderSubtle;
    ctx.lineWidth = isTargeted ? 2.4 : 1.8;
    ctx.stroke();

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

    if (m.isImmuneToDamage) {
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
      (settings.healthBars === "damaged" && (damaged || isBoss || isElite || isTargeted)) ||
      (settings.healthBars === "boss" && (isBoss || isTargeted));
    const barW = isBoss ? 92 : isElite ? 58 : 38;
    if (showHpBar) {
      const hpPct = m.maxHealth > 0 ? Math.max(0, Math.min(1, m.health / m.maxHealth)) : 0;
      ctx.fillStyle = theme.bgCanvas;
      ctx.fillRect(pos.x - barW / 2, pos.y - r - 14, barW, 6);
      ctx.fillStyle = theme.resHealth;
      ctx.fillRect(pos.x - barW / 2, pos.y - r - 14, barW * hpPct, 6);
      ctx.strokeStyle = theme.borderSubtle;
      ctx.strokeRect(pos.x - barW / 2, pos.y - r - 14, barW, 6);
    }

    if (isBoss || isElite) {
      const label = isBoss ? `${m.name} (P${m.bossPhase})` : m.name;
      ctx.font = "600 11px Segoe UI, sans-serif";
      ctx.textAlign = "center";
      ctx.fillStyle = isBoss ? theme.textGold : theme.rarityRare;
      ctx.fillText(label, pos.x, pos.y - r - 20);
    }
    if (m.dotCount > 0) {
      ctx.font = "600 10px Segoe UI, sans-serif";
      ctx.textAlign = "left";
      ctx.fillStyle = theme.dotViolet;
      ctx.fillText(`DoT x${m.dotCount}`, pos.x + barW / 2 + 5, pos.y - r - 8);
    }
  }

  // Fellow players
  for (const o of tick.otherPlayers ?? []) {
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

    const otherSheet = getHeroSheetImage(o.archetype);
    if (otherSheet) {
      const frame = Math.floor(elapsed * (o.inCombat ? 9 : 5)) % 4;
      const row = o.inCombat ? 2 : 0;
      const fw = otherSheet.width / 4;
      const fh = otherSheet.height / 4;
      ctx.save();
      ctx.globalAlpha = o.isAlive ? 0.94 : 0.45;
      ctx.drawImage(otherSheet, frame * fw, row * fh, fw, fh, oScreen.x - 22 * zoom, oScreen.y - 26 * zoom, 44 * zoom, 44 * zoom);
      ctx.restore();
    } else {
      const otherImg = getHeroSpriteImage(o.archetype);
      if (otherImg) {
        ctx.save();
        ctx.globalAlpha = o.isAlive ? 0.94 : 0.45;
        ctx.drawImage(otherImg, oScreen.x - 20 * zoom, oScreen.y - 24 * zoom, 40 * zoom, 40 * zoom);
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
    ctx.font = "600 11px Segoe UI, sans-serif";
    const oBoxW = Math.max(88, Math.ceil(ctx.measureText(oName).width) + 14);
    ctx.fillStyle = "rgba(14,12,11,0.82)";
    ctx.fillRect(oScreen.x - oBoxW / 2, oScreen.y + 18 * zoom, oBoxW, 17);
    ctx.fillStyle = theme.allyLabel;
    ctx.textAlign = "center";
    ctx.fillText(oName, oScreen.x, oScreen.y + 18 * zoom + 12);
  }

  // Interactive canonical NPCs
  if (npcs.length > 0) {
    const hoveredNpc = state.hoverWorld ? findNpcAtWorld(state.hoverWorld, npcs) : null;
    for (const npc of npcs) {
      const nScreen = w2s({ x: npc.worldX, y: npc.worldY }, cam);
      const isHovered = hoveredNpc?.id === npc.id;
      const isHostileFaction = npc.faction === "Ashen Choir";
      const ringColor = isHostileFaction ? theme.hostileRing : theme.textGold;

      if (settings.showShadows) {
        ctx.beginPath();
        ctx.ellipse(nScreen.x, nScreen.y + 11 * zoom, 15 * zoom, 6 * zoom, 0, 0, Math.PI * 2);
        ctx.fillStyle = "rgba(0,0,0,0.46)";
        ctx.fill();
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
        ctx.font = "800 16px Segoe UI, sans-serif";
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

      ctx.font = isHovered ? "700 11px Segoe UI, sans-serif" : "600 11px Segoe UI, sans-serif";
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
    }
  }

  // Player Hero
  if (state.smoothPlayer) {
    const pScreen = w2s(state.smoothPlayer, cam);
    if (settings.showShadows) {
      ctx.beginPath();
      ctx.ellipse(pScreen.x, pScreen.y + 11 * zoom, 15 * zoom, 6 * zoom, 0, 0, Math.PI * 2);
      ctx.fillStyle = "rgba(0,0,0,0.48)";
      ctx.fill();
    }
    ctx.beginPath();
    ctx.arc(pScreen.x, pScreen.y, 20 * zoom, 0, Math.PI * 2);
    ctx.fillStyle = "rgba(46,176,138,0.22)";
    ctx.fill();
    ctx.strokeStyle = theme.beneficialTeal;
    ctx.lineWidth = 2;
    ctx.stroke();

    const heroSheet = getHeroSheetImage(tick.player.archetype);
    if (heroSheet) {
      const moving = Math.hypot(state.playerVel.x, state.playerVel.y) > 0.25;
      const recentPing = tick.visualPings.some((vp) => vp.totalSeconds - vp.remainingSeconds < 0.28);
      const animRow = recentPing ? 2 : moving ? 1 : tick.player.inCombat ? 3 : 0;
      const fps = animRow === 2 ? 12 : animRow === 1 ? 10 : animRow === 3 ? 7 : 5;
      const frame = Math.floor(elapsed * fps) % 4;
      const fw = heroSheet.width / 4;
      const fh = heroSheet.height / 4;
      ctx.drawImage(heroSheet, frame * fw, animRow * fh, fw, fh, pScreen.x - 24 * zoom, pScreen.y - 30 * zoom, 48 * zoom, 48 * zoom);
    } else {
      const heroImg = getHeroSpriteImage(tick.player.archetype);
      if (heroImg) {
        ctx.drawImage(heroImg, pScreen.x - 22 * zoom, pScreen.y - 26 * zoom, 44 * zoom, 44 * zoom);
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
      ctx.font = "600 11px Segoe UI, sans-serif";
      ctx.textAlign = "center";
      ctx.fillStyle = theme.shadowInk;
      ctx.fillText(graceLabel, pScreen.x + 1, pScreen.y - 30 + 1);
      ctx.fillStyle = theme.textGold;
      ctx.fillText(graceLabel, pScreen.x, pScreen.y - 30);
    }

    ctx.fillStyle = "rgba(14,12,11,0.82)";
    ctx.fillRect(pScreen.x - 56, pScreen.y + 18, 112, 17);
    ctx.fillStyle = theme.textPrimary;
    ctx.font = "600 11px Segoe UI, sans-serif";
    ctx.textAlign = "center";
    ctx.fillText(`${tick.player.name} Lv.${tick.player.level}`, pScreen.x, pScreen.y + 30);
  }

  // Skill VFX layer (iso pixel space anchored at world origin)
  ctx.save();
  ctx.translate(width * 0.5 - (cam.x - cam.y) * halfW, height * 0.48 - (cam.x + cam.y) * halfH);
  ctx.scale(halfW / ISO_HALF_W, halfH / ISO_HALF_H);
  state.vfx.draw(ctx);
  ctx.restore();

  // Floating damage numbers with smooth float-up and fade (capped at 30)
  if (settings.damageNumbers !== "off") {
    const visibleFns = tick.floatingNumbers.filter((fn) => (fn.delaySeconds ?? 0) <= 0).slice(-MAX_FLOATING_NUMBERS);
    for (const fn of visibleFns) {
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
      ctx.font = `${fn.isCritical ? 700 : 600} ${Math.round((fn.isCritical ? 18 : 13) * pop)}px Segoe UI, sans-serif`;
      ctx.textAlign = "center";
      ctx.fillStyle = theme.shadowInk;
      ctx.fillText(fn.text, pt.x + 1, pt.y - 29 - floatY);
      ctx.fillStyle = col;
      ctx.fillText(fn.text, pt.x, pt.y - 30 - floatY);
      ctx.restore();
    }
  }

  // Ambient ash motes
  const moteLimit = settings.vfxLevel === "low" ? 12 : settings.vfxLevel === "medium" ? 28 : state.motes.length;
  ctx.fillStyle = pal.mote;
  for (let i = 0; i < Math.min(moteLimit, state.motes.length); i++) {
    const mote = state.motes[i];
    mote.x += 16 * dt;
    mote.y += 28 * dt;
    if (mote.x > width) mote.x -= width;
    if (mote.y > height) mote.y -= height;
    ctx.beginPath();
    ctx.arc(mote.x, mote.y, 1.5, 0, Math.PI * 2);
    ctx.fill();
  }
}

import type { Vec2Dto, WorldTickSnapshot } from "../../api/types";
import { getItemImage } from "../assetLoader";
import type { GameSettings } from "../gameSettings";
import { evaluateGroundLoot } from "../lootFilter";
import { hitTestRect, type RenderState } from "./isoMath";
import { getCanvasTheme } from "./themeTokens";

export function renderLootLayer(
  ctx: CanvasRenderingContext2D,
  tick: WorldTickSnapshot,
  state: RenderState,
  settings: GameSettings,
  cam: Vec2Dto,
  w2s: (pt: Vec2Dto, c: Vec2Dto) => Vec2Dto
): void {
  const theme = getCanvasTheme();
  const zoom = settings.cameraZoom;
  const rarityColors: Record<string, string> = {
    Common: theme.interactableGold,
    Magic: theme.rarityMagic,
    Rare: theme.rarityRare,
    Unique: theme.rarityUnique,
  };

  state.lootHitboxes = [];
  const usedLabelBoxes: Array<{ x: number; y: number; w: number }> = [];
  for (const loot of tick.groundLoot) {
    const evalRes = evaluateGroundLoot(loot, settings.lootFilter, settings.autoPickupFilter, state.altHeld);
    if (!evalRes.visible) continue;
    const pt = w2s(loot.position, cam);
    const col = evalRes.beamColor ?? rarityColors[loot.rarity] ?? theme.interactableGold;

    if (evalRes.beamColor && (evalRes.highlight || loot.rarity === "Unique" || loot.rarity === "Rare")) {
      ctx.save();
      ctx.globalAlpha = evalRes.category === "Unique" || evalRes.category === "FlameCrystal" ? 0.45 : 0.25;
      const grad = ctx.createLinearGradient(pt.x, pt.y, pt.x, pt.y - 68 * zoom);
      grad.addColorStop(0, evalRes.beamColor);
      grad.addColorStop(1, "rgba(0,0,0,0)");
      ctx.fillStyle = grad;
      ctx.fillRect(pt.x - 3 * zoom, pt.y - 68 * zoom, 6 * zoom, 68 * zoom);
      ctx.restore();
    }

    ctx.font = "600 10px Segoe UI, sans-serif";
    const textW = Math.ceil(ctx.measureText(loot.displayName).width);
    const boxW = Math.min(240, Math.max(96, textW + 30));
    const boxH = 20;
    let labelY = pt.y - 22;
    for (let guard = 0; guard < 6; guard++) {
      const collides = usedLabelBoxes.some(
        (b) => Math.abs(b.x - pt.x) < (b.w + boxW) * 0.45 && Math.abs(b.y - labelY) < boxH + 2
      );
      if (!collides) break;
      labelY -= boxH + 3;
    }
    usedLabelBoxes.push({ x: pt.x, y: labelY, w: boxW });

    const rect = {
      x: pt.x - boxW / 2,
      y: labelY,
      w: boxW,
      h: boxH,
      itemInstanceId: loot.itemInstanceId,
    };
    state.lootHitboxes.push(rect);
    const isHovered = hitTestRect(state.pointerScreen, rect);

    ctx.fillStyle = isHovered ? "rgba(43,35,22,0.98)" : "rgba(23,20,17,0.94)";
    ctx.strokeStyle = isHovered ? theme.textHighlight : col;
    ctx.lineWidth = isHovered ? 2.4 : evalRes.highlight ? 2 : 1.3;
    ctx.fillRect(rect.x, rect.y, rect.w, rect.h);
    ctx.strokeRect(rect.x, rect.y, rect.w, rect.h);
    const img = getItemImage(loot.baseItemId, loot.uniqueId);
    if (img) ctx.drawImage(img, rect.x + 4, rect.y + 2, 16, 16);
    ctx.fillStyle = isHovered ? theme.textHighlight : col;
    ctx.textAlign = "left";
    ctx.fillText(loot.displayName, rect.x + 23, rect.y + 13);
  }
}

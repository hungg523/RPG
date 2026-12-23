import type { MapPropDto, MapTerrainSnapshot, Vec2Dto } from "../../api/types";
import { getPropImage } from "../assetLoader";
import type { GameSettings } from "../gameSettings";
import { getCanvasTheme } from "./themeTokens";

const LUMINOUS_PROPS = new Set([
  "PROP_EMBER_BRAZIER",
  "PROP_IRON_BRAZIER",
  "PROP_SANCTUARY_LANTERN",
  "PROP_WARD_PYLON",
  "PROP_CRATER_SHARD",
  "PROP_OBSIDIAN_SPIRE",
]);

function drawFallback(ctx: CanvasRenderingContext2D, prop: MapPropDto, x: number, footY: number, size: number): void {
  const theme = getCanvasTheme();
  const type = prop.propType.toLowerCase();
  ctx.save();
  ctx.lineWidth = Math.max(1, size * 0.035);
  ctx.strokeStyle = theme.borderSubtle;
  ctx.fillStyle = theme.bgSurface;
  ctx.beginPath();
  if (type.includes("boulder") || type.includes("rock")) {
    ctx.ellipse(x, footY - size * 0.24, size * 0.34, size * 0.24, 0, Math.PI, Math.PI * 2);
    ctx.lineTo(x + size * 0.3, footY - size * 0.14);
    ctx.lineTo(x + size * 0.16, footY);
    ctx.lineTo(x - size * 0.25, footY);
    ctx.closePath();
    ctx.fill();
    ctx.stroke();
  } else if (type.includes("brazier") || type.includes("lantern") || type.includes("pylon")) {
    ctx.moveTo(x - size * 0.22, footY - size * 0.16);
    ctx.lineTo(x - size * 0.13, footY - size * 0.62);
    ctx.lineTo(x + size * 0.13, footY - size * 0.62);
    ctx.lineTo(x + size * 0.22, footY - size * 0.16);
    ctx.closePath();
    ctx.fill();
    ctx.stroke();
    ctx.fillStyle = theme.flameCrystal;
    ctx.beginPath();
    ctx.arc(x, footY - size * 0.7, size * 0.11, 0, Math.PI * 2);
    ctx.fill();
  } else {
    ctx.moveTo(x - size * 0.25, footY);
    ctx.lineTo(x - size * 0.2, footY - size * 0.62);
    ctx.lineTo(x, footY - size * 0.82);
    ctx.lineTo(x + size * 0.2, footY - size * 0.62);
    ctx.lineTo(x + size * 0.25, footY);
    ctx.closePath();
    ctx.fill();
    ctx.stroke();
  }
  ctx.restore();
}

export function renderPropLayer(
  ctx: CanvasRenderingContext2D,
  width: number,
  height: number,
  elapsed: number,
  terrain: MapTerrainSnapshot,
  settings: GameSettings,
  cam: Vec2Dto,
  zoom: number,
  w2s: (pt: Vec2Dto, c: Vec2Dto) => Vec2Dto
): void {
  if (!terrain.props || terrain.props.length === 0) return;
  const theme = getCanvasTheme();
  const props = [...terrain.props].sort((a, b) =>
    a.position.x + a.position.y - (b.position.x + b.position.y));
  const margin = 128 * zoom;

  for (const prop of props) {
    const sp = w2s(prop.position, cam);
    if (sp.x < -margin || sp.x > width + margin || sp.y < -margin || sp.y > height + margin) continue;
    const size = 56 * prop.scale * zoom;
    if (settings.showShadows) {
      ctx.save();
      ctx.globalAlpha = 0.28;
      ctx.fillStyle = theme.shadowInk;
      ctx.beginPath();
      ctx.ellipse(sp.x, sp.y - size * 0.04, size * 0.38, size * 0.13, 0, 0, Math.PI * 2);
      ctx.fill();
      ctx.restore();
    }

    if (LUMINOUS_PROPS.has(prop.propType)) {
      const pulse = 0.75 + Math.sin(elapsed * 2.4 + prop.position.x + prop.position.y) * 0.12;
      const color = prop.propType.includes("WARD") ? theme.damageLightning
        : prop.propType.includes("SANCTUARY") ? theme.interactableGold
          : prop.propType.includes("CRATER") || prop.propType.includes("OBSIDIAN") ? theme.telegraphDanger
            : theme.flameCrystal;
      const radius = size * 0.72;
      const gradient = ctx.createRadialGradient(sp.x, sp.y - size * 0.3, 0, sp.x, sp.y - size * 0.3, radius);
      gradient.addColorStop(0, color);
      gradient.addColorStop(1, "transparent");
      ctx.save();
      ctx.globalAlpha = 0.18 * pulse;
      ctx.fillStyle = gradient;
      ctx.beginPath();
      ctx.arc(sp.x, sp.y - size * 0.3, radius, 0, Math.PI * 2);
      ctx.fill();
      ctx.restore();
    }

    const image = getPropImage(prop.propType);
    if (image) ctx.drawImage(image, sp.x - size * 0.5, sp.y - size * 0.82, size, size);
    else drawFallback(ctx, prop, sp.x, sp.y, size);
  }
}

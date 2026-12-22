#!/usr/bin/env python3
"""
Slices 5 Nano Banana painted dark-fantasy sprite/icon/tileset sheets into all 100
canonical PNG assets under `assets/`, keeping the 8 synthesized WAV files untouched.

- Combatants (14): 128x128 RGBA circular medallions with transparent exterior (alpha=0)
  and antique-brass / forged-iron bevel rim.
- Skills (10): 128x128 RGBA cropped & framed in forged iron with brass corner rivets.
- Uniques (6): 128x128 RGBA cropped & framed in mythic gilded double borders.
- Base Items (30): 128x128 RGBA mapped by `data/BaseItems/*.json` class with tasteful
  tier tint/contrast variations & forged-iron frame.
- Support Gems (12): 96x96 RGBA derived from the painted white-silver faceted gem
  in 12 distinct jewel-toned hues & bezels.
- Tilesets (24): 256x256 RGB seamlessly wrap-blended from the 9 painted base textures
  with biome tints, secret rune crack, and boss door iron seal variants.
- UI Chrome (4): 256x256 RGBA high-craft forged-iron / aged-brass chrome frames.
"""

from __future__ import annotations

import argparse
import colorsys
import json
import math
import sys
import wave
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

REPO_ROOT = Path(__file__).resolve().parent.parent
ASSETS_DIR = REPO_ROOT / "assets"

SKILL_IDS = [f"SKL{i:03d}" for i in range(1, 11)]
SUPPORT_IDS = [f"SUP{i:03d}" for i in range(1, 13)]
BASE_ITEM_IDS = [f"BASE{i:03d}" for i in range(1, 31)]
UNIQUE_IDS = [f"UNI{i:03d}" for i in range(1, 7)]
COMBATANT_IDS = [
    "HERO_ASHWALKER",
    "MON001", "MON002", "MON003", "MON004", "MON005",
    "B01", "B02", "B03", "B04", "B05", "B06",
    "SB01", "SB02",
]
TILESET_IDS = [f"AR{i:02d}" for i in range(1, 15)] + [
    "TILE_FLOOR_ALT_FIELDS",
    "TILE_FLOOR_ALT_CRYPT",
    "TILE_FLOOR_ALT_KEEP",
    "TILE_WALL_STONE",
    "TILE_WALL_BRICK",
    "TILE_SECRET_WALL",
    "TILE_BRIDGE",
    "TILE_WATER",
    "TILE_BOSS_DOOR",
    "TILE_SHRINE",
]
UI_IDS = ["UI_FRAME_PANEL", "UI_FRAME_ORNATE", "UI_GLOBE_MASK", "UI_PAPERDOLL_BG"]
SFX_IDS = [
    "SFX_HIT_PHYS", "SFX_HIT_CRIT", "SFX_SKILL_CAST", "SFX_LOOT_DROP",
    "SFX_LOOT_PICKUP", "SFX_EQUIP", "SFX_BOSS_PHASE", "SFX_LEVEL_UP",
]


def crop_cell(img: Image.Image, cols: int, rows: int, col: int, row: int, margin: float = 0.04) -> Image.Image:
    w, h = img.size
    cw = w / cols
    ch = h / rows
    mx = cw * margin
    my = ch * margin
    box = (
        int(round(col * cw + mx)),
        int(round(row * ch + my)),
        int(round((col + 1) * cw - mx)),
        int(round((row + 1) * ch - my)),
    )
    return img.crop(box)


def fit_square(img: Image.Image, size: int, bg=(14, 12, 11, 255)) -> Image.Image:
    w, h = img.size
    side = min(w, h)
    left = (w - side) // 2
    top = (h - side) // 2
    sq = img.crop((left, top, left + side, top + side))
    return sq.resize((size, size), Image.Resampling.LANCZOS).convert("RGBA")


def add_forged_frame(img: Image.Image, size: int, ornate: bool = False) -> Image.Image:
    base = img.convert("RGBA").resize((size, size), Image.Resampling.LANCZOS)
    ss = 2
    ov = Image.new("RGBA", (size * ss, size * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    S = size * ss

    if ornate:
        d.rectangle([0, 0, S - 1, S - 1], outline=(18, 14, 10, 255), width=2 * ss)
        d.rectangle([2 * ss, 2 * ss, S - 3 * ss, S - 3 * ss], outline=(214, 168, 76, 255), width=2 * ss)
        d.rectangle([5 * ss, 5 * ss, S - 6 * ss, S - 6 * ss], outline=(120, 88, 36, 220), width=ss)
        for rx, ry in [(4 * ss, 4 * ss), (S - 5 * ss, 4 * ss), (4 * ss, S - 5 * ss), (S - 5 * ss, S - 5 * ss)]:
            d.ellipse([rx - 2 * ss, ry - 2 * ss, rx + 2 * ss, ry + 2 * ss], fill=(246, 206, 116, 255), outline=(66, 44, 16, 255))
    else:
        d.rectangle([0, 0, S - 1, S - 1], outline=(12, 10, 9, 255), width=2 * ss)
        d.rectangle([2 * ss, 2 * ss, S - 3 * ss, S - 3 * ss], outline=(98, 86, 72, 240), width=ss)
        for rx, ry in [(4 * ss, 4 * ss), (S - 5 * ss, 4 * ss), (4 * ss, S - 5 * ss), (S - 5 * ss, S - 5 * ss)]:
            d.ellipse([rx - 1 * ss, ry - 1 * ss, rx + 1 * ss, ry + 1 * ss], fill=(178, 142, 74, 240))

    ov_small = ov.resize((size, size), Image.Resampling.LANCZOS)
    return Image.alpha_composite(base, ov_small)


def crop_medallion_bbox(sheet: Image.Image, cols: int, rows: int, col: int, row: int) -> Image.Image:
    """Slices coarse cell and tightly bounds the circular painted medallion against pure-black background."""
    cell = crop_cell(sheet, cols, rows, col, row, margin=0.0)
    gray = cell.convert("L")
    px = gray.load()
    w, h = cell.size
    min_x, min_y, max_x, max_y = w, h, 0, 0
    for y in range(h):
        for x in range(w):
            if px[x, y] > 14:
                if x < min_x: min_x = x
                if x > max_x: max_x = x
                if y < min_y: min_y = y
                if y > max_y: max_y = y
    if max_x <= min_x or max_y <= min_y:
        return cell
    bw = max_x - min_x + 1
    bh = max_y - min_y + 1
    side = max(bw, bh)
    cx = (min_x + max_x) * 0.5
    cy = (min_y + max_y) * 0.5
    pad = side * 0.02
    x0 = int(round(cx - side * 0.5 - pad))
    y0 = int(round(cy - side * 0.5 - pad))
    x1 = int(round(cx + side * 0.5 + pad))
    y1 = int(round(cy + side * 0.5 + pad))
    out = Image.new("RGBA", (max(1, x1 - x0), max(1, y1 - y0)), (0, 0, 0, 0))
    # Paste clamped region
    sx0, sy0 = max(0, x0), max(0, y0)
    sx1, sy1 = min(w, x1), min(h, y1)
    out.paste(cell.crop((sx0, sy0, sx1, sy1)), (sx0 - x0, sy0 - y0))
    return out


def make_medallion_sprite(cell: Image.Image, size: int = 128, rim_color=(168, 134, 72), glow_color=None) -> Image.Image:
    """Preserves the hand-painted ornate medallion border with crisp circular alpha exterior."""
    ss = 2
    S = size * ss
    art = cell.convert("RGBA").resize((S, S), Image.Resampling.LANCZOS)
    art = ImageEnhance.Contrast(art).enhance(1.06)
    art = ImageEnhance.Sharpness(art).enhance(1.12)

    mask = Image.new("L", (S, S), 0)
    md = ImageDraw.Draw(mask)
    pad = int(S * 0.02)
    md.ellipse([pad, pad, S - pad, S - pad], fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(radius=1.0))

    out = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    out.paste(art, (0, 0), mask)
    return out.resize((size, size), Image.Resampling.LANCZOS)


def tint_image(img: Image.Image, rgb_tint: tuple[int, int, int], strength: float = 0.35, brightness: float = 1.0, contrast: float = 1.0) -> Image.Image:
    rgba = img.convert("RGBA")
    r, g, b, a = rgba.split()
    rgb = Image.merge("RGB", (r, g, b))
    if brightness != 1.0:
        rgb = ImageEnhance.Brightness(rgb).enhance(brightness)
    if contrast != 1.0:
        rgb = ImageEnhance.Contrast(rgb).enhance(contrast)
    overlay = Image.new("RGB", rgb.size, rgb_tint)
    blended = Image.blend(rgb, overlay, max(0.0, min(1.0, strength)))
    br, bg, bb = blended.split()
    return Image.merge("RGBA", (br, bg, bb, a))


def colorize_gem(base_gem: Image.Image, hue_deg: float, sat_boost: float = 0.78, val_boost: float = 1.08, angle: float = 0.0) -> Image.Image:
    rgb = base_gem.convert("RGB")
    if abs(angle) > 0.1:
        rgb = rgb.rotate(angle, resample=Image.Resampling.BICUBIC, expand=False, fillcolor=(14, 12, 11))
    px = rgb.load()
    w, h = rgb.size
    target_h = (hue_deg % 360.0) / 360.0
    for y in range(h):
        for x in range(w):
            r, g, b = px[x, y]
            lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0
            # Tint mid/bright crystal facets strongly; preserve deep charcoal background
            mask = max(0.0, min(1.0, (lum - 0.13) / 0.38))
            if mask <= 0.001:
                continue
            s = sat_boost * (1.0 - max(0.0, lum - 0.78) * 1.8)
            v = min(1.0, lum * val_boost)
            nr, ng, nb = colorsys.hsv_to_rgb(target_h, max(0.0, min(1.0, s)), v)
            px[x, y] = (
                int(r * (1.0 - mask) + nr * 255.0 * mask),
                int(g * (1.0 - mask) + ng * 255.0 * mask),
                int(b * (1.0 - mask) + nb * 255.0 * mask),
            )
    return rgb.convert("RGBA")


def make_seamless(tile: Image.Image, size: int = 256, blend_frac: float = 0.20) -> Image.Image:
    """Wrap-shifts and cross-fades borders with a smooth cosine ramp so edges tile seamlessly."""
    src = tile.convert("RGB").resize((size, size), Image.Resampling.LANCZOS)
    shifted = ImageChops.offset(src, size // 2, size // 2)

    mask = Image.new("L", (size, size), 0)
    px = mask.load()
    margin = int(size * blend_frac)
    for y in range(size):
        dy = min(y, size - 1 - y)
        wy = 1.0 if dy >= margin else 0.5 - 0.5 * math.cos(math.pi * dy / max(1, margin))
        for x in range(size):
            dx = min(x, size - 1 - x)
            wx = 1.0 if dx >= margin else 0.5 - 0.5 * math.cos(math.pi * dx / max(1, margin))
            px[x, y] = int(round(255.0 * wx * wy))

    return Image.composite(src, shifted, mask)


def draw_secret_rune_crack(tile: Image.Image) -> Image.Image:
    out = tile.convert("RGBA")
    d = ImageDraw.Draw(out)
    pts = [(28, 128), (72, 114), (108, 138), (154, 102), (192, 136), (228, 122)]
    d.line(pts, fill=(242, 198, 92, 190), width=4)
    d.line(pts, fill=(255, 240, 180, 230), width=1)
    d.ellipse([104, 104, 152, 152], outline=(232, 182, 74, 170), width=3)
    d.ellipse([118, 118, 138, 138], outline=(255, 224, 140, 200), width=2)
    return out.convert("RGB")


def draw_boss_door_seal(tile: Image.Image) -> Image.Image:
    out = tile.convert("RGBA")
    glow = Image.new("RGBA", out.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([54, 54, 202, 202], fill=(196, 48, 36, 95))
    glow = glow.filter(ImageFilter.GaussianBlur(radius=14))
    out = Image.alpha_composite(out, glow)

    d = ImageDraw.Draw(out)
    # Iron double gate bars
    for bx in range(24, 240, 32):
        d.rectangle([bx - 4, 0, bx + 4, 255], fill=(34, 30, 28, 225), outline=(92, 82, 70, 200))
    d.rectangle([0, 118, 255, 138], fill=(38, 32, 28, 235), outline=(146, 112, 56, 220))
    # Glowing crimson seal
    d.ellipse([86, 86, 170, 170], fill=(78, 18, 16, 235), outline=(236, 88, 62, 255), width=5)
    d.ellipse([102, 102, 154, 154], outline=(248, 184, 96, 235), width=3)
    d.line([(128, 96), (128, 160)], fill=(255, 210, 130, 240), width=3)
    d.line([(96, 128), (160, 128)], fill=(255, 210, 130, 240), width=3)
    return out.convert("RGB")


def generate_ui_chrome(out_dir: Path) -> None:
    out_dir.mkdir(parents=True, exist_ok=True)
    S = 256

    # 1. Forged-iron panel frame
    p = Image.new("RGBA", (S, S), (18, 15, 13, 215))
    d = ImageDraw.Draw(p)
    d.rectangle([0, 0, S - 1, S - 1], outline=(10, 8, 7, 255), width=6)
    d.rectangle([6, 6, S - 7, S - 7], outline=(96, 80, 62, 255), width=4)
    d.rectangle([12, 12, S - 13, S - 13], outline=(48, 39, 31, 255), width=2)
    for rx, ry in [(14, 14), (S - 15, 14), (14, S - 15), (S - 15, S - 15)]:
        d.ellipse([rx - 5, ry - 5, rx + 5, ry + 5], fill=(176, 140, 74, 255), outline=(36, 26, 14, 255), width=2)
    p.save(out_dir / "UI_FRAME_PANEL.png")

    # 2. Ornate aged-brass frame
    o = Image.new("RGBA", (S, S), (22, 18, 15, 210))
    od = ImageDraw.Draw(o)
    od.rectangle([0, 0, S - 1, S - 1], outline=(16, 12, 9, 255), width=6)
    od.rectangle([6, 6, S - 7, S - 7], outline=(204, 162, 78, 255), width=5)
    od.rectangle([14, 14, S - 15, S - 15], outline=(112, 86, 40, 255), width=2)
    for cx, cy, sx, sy in [(10, 10, 1, 1), (S - 11, 10, -1, 1), (10, S - 11, 1, -1), (S - 11, S - 11, -1, -1)]:
        od.line([(cx, cy), (cx + 38 * sx, cy)], fill=(240, 200, 108, 255), width=4)
        od.line([(cx, cy), (cx, cy + 38 * sy)], fill=(240, 200, 108, 255), width=4)
        od.polygon([(cx + 6 * sx, cy + 6 * sy), (cx + 18 * sx, cy + 6 * sy), (cx + 6 * sx, cy + 18 * sy)], fill=(228, 184, 88, 255))
    o.save(out_dir / "UI_FRAME_ORNATE.png")

    # 3. Spherical globe mask
    g = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    gd = ImageDraw.Draw(g)
    gd.ellipse([10, 10, S - 11, S - 11], fill=(255, 255, 255, 255))
    gd.ellipse([10, 10, S - 11, S - 11], outline=(200, 162, 79, 255), width=8)
    gd.arc([28, 26, S - 64, S - 64], start=200, end=275, fill=(255, 255, 255, 190), width=7)
    g.save(out_dir / "UI_GLOBE_MASK.png")

    # 4. Paperdoll backdrop
    pd = Image.new("RGBA", (S, S), (16, 13, 11, 255))
    pdd = ImageDraw.Draw(pd)
    pdd.ellipse([24, 24, S - 25, S - 25], outline=(98, 80, 48, 150), width=3)
    pdd.ellipse([48, 48, S - 49, S - 49], outline=(68, 56, 40, 130), width=2)
    # Subtle heroic silhouette
    sil = (38, 32, 27, 230)
    pdd.ellipse([106, 44, 150, 88], fill=sil)
    pdd.polygon([(84, 96), (172, 96), (160, 162), (96, 162)], fill=sil)
    pdd.polygon([(98, 162), (124, 162), (118, 224), (92, 224)], fill=sil)
    pdd.polygon([(132, 162), (158, 162), (164, 224), (138, 224)], fill=sil)
    pd.save(out_dir / "UI_PAPERDOLL_BG.png")


def load_base_item_classes() -> dict[str, str]:
    classes: dict[str, str] = {}
    items_dir = REPO_ROOT / "data" / "BaseItems"
    if not items_dir.exists():
        return classes
    for p in sorted(items_dir.glob("*.json")):
        try:
            d = json.loads(p.read_text(encoding="utf-8"))
            iid = d.get("id") or d.get("Id")
            cls = d.get("itemClass") or d.get("ItemClass") or ""
            if iid:
                classes[str(iid)] = str(cls)
        except Exception:
            pass
    return classes


def find_sheet(scratch_dir: Path, prefix: str) -> Path:
    exact = scratch_dir / f"{prefix}.png"
    if exact.exists():
        return exact
    matches = sorted(scratch_dir.glob(f"{prefix}*.jpg")) + sorted(scratch_dir.glob(f"{prefix}*.png"))
    if not matches:
        raise FileNotFoundError(f"Could not find sheet matching {prefix} in {scratch_dir}")
    return matches[-1]


def slice_all(scratch_dir: Path) -> None:
    sa = Image.open(find_sheet(scratch_dir, "sheet_combatants_a")).convert("RGBA")
    sb = Image.open(find_sheet(scratch_dir, "sheet_bosses_b")).convert("RGBA")
    sc = Image.open(find_sheet(scratch_dir, "sheet_skills_uniques_c")).convert("RGBA")
    sd = Image.open(find_sheet(scratch_dir, "sheet_equipment_d")).convert("RGBA")
    se = Image.open(find_sheet(scratch_dir, "sheet_tilesets_e")).convert("RGB")

    # 1. Combatants (14 x 128x128 RGBA circular medallions with transparent exterior)
    comb_dir = ASSETS_DIR / "sprites" / "combatants"
    comb_dir.mkdir(parents=True, exist_ok=True)
    comb_specs = [
        (sa, 4, 2, 0, 0, "HERO_ASHWALKER"),
        (sa, 4, 2, 1, 0, "MON001"),
        (sa, 4, 2, 2, 0, "MON002"),
        (sa, 4, 2, 3, 0, "MON003"),
        (sa, 4, 2, 0, 1, "MON004"),
        (sa, 4, 2, 1, 1, "MON005"),
        (sa, 4, 2, 2, 1, "B01"),
        (sa, 4, 2, 3, 1, "B02"),
        (sb, 3, 2, 0, 0, "B03"),
        (sb, 3, 2, 1, 0, "B04"),
        (sb, 3, 2, 2, 0, "B05"),
        (sb, 3, 2, 0, 1, "B06"),
        (sb, 3, 2, 1, 1, "SB01"),
        (sb, 3, 2, 2, 1, "SB02"),
    ]
    for sheet, cols, rows, c, r, cid in comb_specs:
        cell = crop_medallion_bbox(sheet, cols, rows, c, r)
        make_medallion_sprite(cell, 128).save(comb_dir / f"{cid}.png")

    # 2. Skills (10 x 128x128) & Uniques (6 x 128x128)
    skill_dir = ASSETS_DIR / "icons" / "skills"
    uni_dir = ASSETS_DIR / "icons" / "uniques"
    skill_dir.mkdir(parents=True, exist_ok=True)
    uni_dir.mkdir(parents=True, exist_ok=True)

    skill_slots = [
        (0, 0, "SKL001"), (1, 0, "SKL002"), (2, 0, "SKL003"), (3, 0, "SKL004"),
        (0, 1, "SKL005"), (1, 1, "SKL006"), (2, 1, "SKL007"), (3, 1, "SKL008"),
        (0, 2, "SKL009"), (1, 2, "SKL010"),
    ]
    for c, r, sid in skill_slots:
        cell = fit_square(crop_cell(sc, 4, 4, c, r, margin=0.015), 128)
        add_forged_frame(cell, 128, ornate=False).save(skill_dir / f"{sid}.png")

    uni_slots = [
        (2, 2, "UNI001"), (3, 2, "UNI002"),
        (0, 3, "UNI003"), (1, 3, "UNI004"), (2, 3, "UNI005"), (3, 3, "UNI006"),
    ]
    for c, r, uid in uni_slots:
        cell = fit_square(crop_cell(sc, 4, 4, c, r, margin=0.015), 128)
        add_forged_frame(cell, 128, ornate=True).save(uni_dir / f"{uid}.png")

    # 3. Equipment Base Cells from Sheet D
    eq_cells = {
        "Wand": fit_square(crop_cell(sd, 4, 4, 0, 0, 0.015), 128),
        "Staff": fit_square(crop_cell(sd, 4, 4, 1, 0, 0.015), 128),
        "Sword": fit_square(crop_cell(sd, 4, 4, 2, 0, 0.015), 128),
        "Dagger": fit_square(crop_cell(sd, 4, 4, 3, 0, 0.015), 128),
        "Bow": fit_square(crop_cell(sd, 4, 4, 0, 1, 0.015), 128),
        "Shield": fit_square(crop_cell(sd, 4, 4, 1, 1, 0.015), 128),
        "TowerShield": fit_square(crop_cell(sd, 4, 4, 2, 1, 0.015), 128),
        "Focus": fit_square(crop_cell(sd, 4, 4, 3, 1, 0.015), 128),
        "Helm": fit_square(crop_cell(sd, 4, 4, 0, 2, 0.015), 128),
        "Chest": fit_square(crop_cell(sd, 4, 4, 1, 2, 0.015), 128),
        "Gloves": fit_square(crop_cell(sd, 4, 4, 2, 2, 0.015), 128),
        "Boots": fit_square(crop_cell(sd, 4, 4, 3, 2, 0.015), 128),
        "Amulet": fit_square(crop_cell(sd, 4, 4, 0, 3, 0.015), 128),
        "Ring": fit_square(crop_cell(sd, 4, 4, 1, 3, 0.015), 128),
        "Quiver": fit_square(crop_cell(sd, 4, 4, 2, 3, 0.015), 128),
        "SupportGem": fit_square(crop_cell(sd, 4, 4, 3, 3, 0.015), 128),
    }

    item_dir = ASSETS_DIR / "icons" / "items"
    item_dir.mkdir(parents=True, exist_ok=True)
    base_classes = load_base_item_classes()
    tier_tints = [
        ((165, 152, 138), 0.14, 0.96, 1.05),
        ((118, 152, 198), 0.18, 1.04, 1.12),
        ((218, 178, 96), 0.24, 1.08, 1.15),
        ((196, 108, 92), 0.22, 1.00, 1.12),
        ((122, 192, 158), 0.22, 1.04, 1.12),
    ]
    seen_per_class: dict[str, int] = {}
    for bid in BASE_ITEM_IDS:
        if bid == "BASE029":
            key = "TowerShield"
        elif bid == "BASE030":
            key = "Focus"
        else:
            key = base_classes.get(bid, "Sword")
            if key not in eq_cells:
                key = "Sword"
        tier_idx = seen_per_class.get(key, 0)
        seen_per_class[key] = tier_idx + 1
        src_img = eq_cells[key]
        if tier_idx > 0:
            tint, strg, bri, con = tier_tints[(tier_idx - 1) % len(tier_tints)]
            src_img = tint_image(src_img, tint, strg, bri, con)
        add_forged_frame(src_img, 128, ornate=(tier_idx >= 2)).save(item_dir / f"{bid}.png")

    # 4. Support Gems (12 x 96x96)
    sup_dir = ASSETS_DIR / "icons" / "supports"
    sup_dir.mkdir(parents=True, exist_ok=True)
    gem_specs = [
        (16, 0.85, 1.10, 0),    # SUP001 ember orange
        (355, 0.80, 1.08, 15),  # SUP002 ruby crimson
        (202, 0.78, 1.12, -12), # SUP003 frost cyan
        (46, 0.84, 1.12, 8),    # SUP004 amber gold
        (172, 0.72, 1.08, -18), # SUP005 ectoplasm teal
        (278, 0.82, 1.08, 22),  # SUP006 void amethyst
        (128, 0.76, 1.06, -6),  # SUP007 venom emerald
        (220, 0.84, 1.10, 12),  # SUP008 storm sapphire
        (54, 0.86, 1.15, 0),    # SUP009 solar topaz
        (312, 0.75, 1.06, -24), # SUP010 rose quartz
        (192, 0.45, 0.96, 10),  # SUP011 silver steel
        (26, 0.55, 0.95, -10),  # SUP012 bronze plating
    ]
    gem_base = eq_cells["SupportGem"]
    for sid, (hue, sat, val, ang) in zip(SUPPORT_IDS, gem_specs):
        gem = colorize_gem(gem_base, hue, sat, val, ang)
        add_forged_frame(gem, 96, ornate=False).save(sup_dir / f"{sid}.png")

    # 5. Seamless Tilesets (24 x 256x256 RGB)
    tile_dir = ASSETS_DIR / "tilesets"
    tile_dir.mkdir(parents=True, exist_ok=True)
    base_tiles = {
        "AR01": make_seamless(crop_cell(se, 3, 3, 0, 0, 0.01), 256, 0.18),
        "AR02": make_seamless(crop_cell(se, 3, 3, 1, 0, 0.01), 256, 0.18),
        "AR03": make_seamless(crop_cell(se, 3, 3, 2, 0, 0.01), 256, 0.18),
        "AR04": make_seamless(crop_cell(se, 3, 3, 0, 1, 0.01), 256, 0.18),
        "TILE_WALL_STONE": make_seamless(crop_cell(se, 3, 3, 1, 1, 0.01), 256, 0.18),
        "TILE_WALL_BRICK": make_seamless(crop_cell(se, 3, 3, 2, 1, 0.01), 256, 0.18),
        "TILE_WATER": make_seamless(crop_cell(se, 3, 3, 0, 2, 0.01), 256, 0.18),
        "TILE_BRIDGE": make_seamless(crop_cell(se, 3, 3, 1, 2, 0.01), 256, 0.18),
        "TILE_SHRINE": crop_cell(se, 3, 3, 2, 2, 0.01).resize((256, 256), Image.Resampling.LANCZOS).convert("RGB"),
    }

    variants = {
        "AR05": ("AR01", (130, 128, 120), 0.25, 0.94, 1.08),   # Glass March slate
        "AR06": ("AR01", (148, 72, 48), 0.28, 0.92, 1.12),     # Cinderwatch basalt
        "AR07": ("AR02", (62, 108, 122), 0.26, 0.90, 1.10),    # Sunken Ossuary wet
        "AR08": ("TILE_WALL_STONE", (128, 118, 110), 0.22, 0.98, 1.06), # Pass of Spears
        "AR09": ("AR03", (110, 148, 178), 0.28, 1.04, 1.08),   # Frozen Tundra
        "AR10": ("AR01", (168, 76, 36), 0.34, 0.94, 1.16),     # Caldera Obsidian
        "AR11": ("AR02", (68, 122, 74), 0.28, 0.96, 1.10),     # Fungal Cavern
        "AR12": ("AR04", (152, 144, 128), 0.28, 0.92, 1.08),   # Bone Ossuary
        "AR13": ("AR04", (190, 152, 82), 0.26, 1.02, 1.10),    # Gilded Sanctum
        "AR14": ("AR03", (102, 68, 142), 0.34, 0.90, 1.18),    # Void Rift
        "TILE_FLOOR_ALT_FIELDS": ("AR01", (96, 86, 72), 0.20, 0.88, 1.04),
        "TILE_FLOOR_ALT_CRYPT": ("AR02", (54, 72, 92), 0.22, 0.88, 1.05),
        "TILE_FLOOR_ALT_KEEP": ("AR03", (88, 92, 108), 0.20, 0.92, 1.05),
    }

    for tid, img in base_tiles.items():
        img.save(tile_dir / f"tileset_{tid}.png")

    for tid, (src_key, tint, strg, bri, con) in variants.items():
        t_img = tint_image(base_tiles[src_key], tint, strg, bri, con).convert("RGB")
        t_img.save(tile_dir / f"tileset_{tid}.png")

    draw_secret_rune_crack(base_tiles["TILE_WALL_STONE"]).save(tile_dir / "tileset_TILE_SECRET_WALL.png")
    draw_boss_door_seal(base_tiles["TILE_WALL_BRICK"]).save(tile_dir / "tileset_TILE_BOSS_DOOR.png")

    # 6. UI Chrome (4 x 256x256 RGBA)
    generate_ui_chrome(ASSETS_DIR / "ui")


def verify_all() -> None:
    expected: list[tuple[Path, tuple[int, int], bool]] = []
    for sid in SKILL_IDS:
        expected.append((ASSETS_DIR / "icons" / "skills" / f"{sid}.png", (128, 128), False))
    for sid in SUPPORT_IDS:
        expected.append((ASSETS_DIR / "icons" / "supports" / f"{sid}.png", (96, 96), False))
    for bid in BASE_ITEM_IDS:
        expected.append((ASSETS_DIR / "icons" / "items" / f"{bid}.png", (128, 128), False))
    for uid in UNIQUE_IDS:
        expected.append((ASSETS_DIR / "icons" / "uniques" / f"{uid}.png", (128, 128), False))
    for cid in COMBATANT_IDS:
        expected.append((ASSETS_DIR / "sprites" / "combatants" / f"{cid}.png", (128, 128), True))
    for tid in TILESET_IDS:
        expected.append((ASSETS_DIR / "tilesets" / f"tileset_{tid}.png", (256, 256), False))
    for uiid in UI_IDS:
        expected.append((ASSETS_DIR / "ui" / f"{uiid}.png", (256, 256), False))

    for path, exp_size, need_alpha in expected:
        assert path.exists(), f"Missing PNG: {path}"
        with Image.open(path) as im:
            assert im.format == "PNG", f"Invalid PNG format: {path}"
            assert im.size == exp_size, f"Size mismatch {path}: {im.size} != {exp_size}"
            if need_alpha:
                rgba = im.convert("RGBA")
                amin, _ = rgba.getchannel("A").getextrema()
                assert amin == 0, f"Expected transparent exterior alpha==0 on {path}, got {amin}"

    for sfx in SFX_IDS:
        wp = ASSETS_DIR / "audio" / f"{sfx}.wav"
        assert wp.exists(), f"Missing WAV: {wp}"
        with wave.open(str(wp), "rb") as w:
            assert w.getnframes() > 0, f"Empty WAV: {wp}"

    print(f"VERIFIED: {len(expected)} PNGs + {len(SFX_IDS)} WAVs OK.")


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--scratch", type=Path, help="Directory holding generated sheet PNGs")
    parser.add_argument("--verify", action="store_true")
    args = parser.parse_args()

    if args.scratch:
        slice_all(args.scratch)
    if args.verify or not args.scratch:
        verify_all()
    return 0


if __name__ == "__main__":
    sys.exit(main())

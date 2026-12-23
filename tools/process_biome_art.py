"""Deterministic post-processor for Package C biome art assets.

Reads generated painterly hero images from the caller-specified raw directory and
produces optimized runtime assets under assets/:
  - assets/biomes/ground_<biome>.png   (10 x 256x256 seamless RGB)
  - assets/biomes/cliff_<biome>_<0..2>.png (30 x 128x128 RGBA)
  - assets/landmarks/LANDMARK_<Kind>.png (7 x 256x256 RGBA)
  - assets/decors/DECOR_<family>_<0..3>.png (24 x 64x64 RGBA)
  - assets/tilesets/tileset_AR15.png, tileset_AR16.png (2 x 256x256 RGB)
"""

from __future__ import annotations

import argparse
import math
import random
from collections import deque
from pathlib import Path
from typing import Callable

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "assets"
BIOMES_OUT = ASSETS / "biomes"
LANDMARKS_OUT = ASSETS / "landmarks"
DECORS_OUT = ASSETS / "decors"
TILESETS_OUT = ASSETS / "tilesets"

GROUND_FILES = {
    "fields": "ground_fields_raw_1798002052409.jpg",
    "glass_march": "ground_glass_march_raw_1798002052994.jpg",
    "frost": "ground_frost_raw_1798002061911.jpg",
    "fen": "ground_fen_raw_1798002054648.jpg",
    "chasm": "ground_chasm_raw_1798002065092.jpg",
    "keep": "ground_keep_raw_1798002142063.jpg",
    "caldera": "ground_caldera_raw_1798002144708.jpg",
    "crypt": "ground_crypt_raw_1798002065794.jpg",
    "spear_pass": "ground_spear_pass_raw_v2_1798002086091.jpg",
    "hub": "ground_hub_raw_1798002142073.jpg",
}

# Target mean luminance (0..255) & RGB tint multiplier for dark-ARPG readability
GROUND_GRADE: dict[str, tuple[float, tuple[float, float, float], float]] = {
    "fields": (56.0, (1.02, 0.96, 0.90), 1.15),
    "glass_march": (68.0, (1.08, 0.96, 0.82), 1.12),
    "frost": (64.0, (0.86, 0.98, 1.10), 1.18),
    "fen": (54.0, (0.94, 1.04, 0.88), 1.16),
    "chasm": (48.0, (0.98, 0.86, 1.12), 1.22),
    "keep": (58.0, (0.96, 0.98, 1.04), 1.15),
    "caldera": (52.0, (1.12, 0.90, 0.80), 1.20),
    "crypt": (50.0, (0.86, 0.96, 1.08), 1.18),
    "spear_pass": (60.0, (1.00, 0.98, 0.95), 1.15),
    "hub": (70.0, (1.06, 0.98, 0.86), 1.10),
}

LANDMARK_FILES: dict[str, tuple[str, str]] = {
    "AmbushCaravan": ("landmark_ambushcaravan_raw_v3_1798002135198.jpg", "white"),
    "WardenOutpost": ("landmark_wardenoutpost_raw_1798002081805.jpg", "white"),
    "ChoirRitualCircle": ("landmark_choirritualcircle_raw_1798002080613.jpg", "white"),
    "SunkenReliquary": ("landmark_sunkenreliquary_raw_1798002098437.jpg", "white"),
    "FrozenRift": ("landmark_frozenrift_raw_1798002081257.jpg", "magenta"),
    "BlightGrove": ("landmark_blightgrove_raw_clean_1798002100650.jpg", "white"),
    "ChasmAltar": ("landmark_chasmaltar_raw_1798002079729.jpg", "white"),
}

CLIFF_SHEET_FILES: dict[str, tuple[str, str]] = {
    "desert_ash": ("cliffs_desert_ash_raw_1798002230196.jpg", "white"),
    "frost": ("cliffs_frost_raw_1798002231493.jpg", "magenta"),
    "crypt_fen": ("cliffs_crypt_fen_raw_1798002231905.jpg", "white"),
    "chasm": ("cliffs_chasm_raw_1798002231436.jpg", "white"),
    "fortress_hub": ("cliffs_fortress_hub_raw_1798002233411.jpg", "white"),
}

# Maps each of the 10 biomes -> (cliff sheet key, RGB tint, brightness mult)
CLIFF_BIOME_MAP: dict[str, tuple[str, tuple[float, float, float], float]] = {
    "fields": ("desert_ash", (0.82, 0.78, 0.74), 0.78),
    "glass_march": ("desert_ash", (1.06, 0.94, 0.80), 0.90),
    "caldera": ("desert_ash", (1.02, 0.72, 0.62), 0.72),
    "frost": ("frost", (0.94, 1.00, 1.06), 0.92),
    "crypt": ("crypt_fen", (0.82, 0.92, 1.04), 0.80),
    "fen": ("crypt_fen", (0.92, 1.04, 0.86), 0.84),
    "chasm": ("chasm", (1.00, 0.88, 1.12), 0.82),
    "keep": ("fortress_hub", (0.92, 0.96, 1.04), 0.84),
    "spear_pass": ("fortress_hub", (1.00, 0.96, 0.90), 0.88),
    "hub": ("fortress_hub", (1.08, 0.98, 0.86), 0.92),
}


def make_seamless_toroidal(arr: np.ndarray) -> np.ndarray:
    """Blend an image with its half-shifted self using a smooth cosine diamond mask."""
    h, w, _ = arr.shape
    a = arr.astype(np.float32)
    shifted = np.roll(np.roll(a, h // 2, axis=0), w // 2, axis=1)
    y = np.linspace(-1.0, 1.0, h, endpoint=False, dtype=np.float32)[:, None]
    x = np.linspace(-1.0, 1.0, w, endpoint=False, dtype=np.float32)[None, :]
    d = np.clip(np.maximum(np.abs(x), np.abs(y)), 0.0, 1.0)
    # Center keeps original; edges smoothly cross-fade into half-shifted interior
    w_orig = 0.5 * (1.0 + np.cos(np.clip((d - 0.18) / 0.72, 0.0, 1.0) * math.pi))
    w_orig = w_orig[:, :, None]
    blended = a * w_orig + shifted * (1.0 - w_orig)
    return np.clip(blended, 0, 255).astype(np.uint8)


def grade_ground(arr: np.ndarray, target_lum: float, tint: tuple[float, float, float], contrast: float) -> np.ndarray:
    f = arr.astype(np.float32)
    lum = 0.299 * f[:, :, 0] + 0.587 * f[:, :, 1] + 0.114 * f[:, :, 2]
    mean_lum = max(1.0, float(lum.mean()))
    # Apply local contrast around mean before scaling into dark ARPG range
    f = (f - mean_lum) * contrast + target_lum
    f[:, :, 0] *= tint[0]
    f[:, :, 1] *= tint[1]
    f[:, :, 2] *= tint[2]
    return np.clip(f, 8.0, 210.0).astype(np.uint8)


def build_grounds(raw_dir: Path) -> None:
    BIOMES_OUT.mkdir(parents=True, exist_ok=True)
    TILESETS_OUT.mkdir(parents=True, exist_ok=True)
    for biome, filename in GROUND_FILES.items():
        img = Image.open(raw_dir / filename).convert("RGB")
        # Crop single quadrant for fields to break its internal 2x2 repeat
        if biome == "fields":
            iw, ih = img.size
            img = img.crop((0, 0, iw // 2, ih // 2))
        img = img.resize((256, 256), Image.Resampling.LANCZOS)
        arr = np.array(img)
        arr = make_seamless_toroidal(arr)
        target_lum, tint, contrast = GROUND_GRADE[biome]
        arr = grade_ground(arr, target_lum, tint, contrast)
        out = BIOMES_OUT / f"ground_{biome}.png"
        Image.fromarray(arr, mode="RGB").save(out, optimize=True)

    # Dedicated tilesets for Multi-Towns AR15 (Ironwatch Camp) & AR16 (Frosthollow Haven)
    spear = np.array(Image.open(BIOMES_OUT / "ground_spear_pass.png")).astype(np.float32)
    hub = np.array(Image.open(BIOMES_OUT / "ground_hub.png")).astype(np.float32)
    frost = np.array(Image.open(BIOMES_OUT / "ground_frost.png")).astype(np.float32)
    ar15 = np.clip(spear * 0.52 + hub * 0.48, 0, 255).astype(np.uint8)
    ar16 = np.clip(frost * 0.58 + hub * 0.42, 0, 255).astype(np.uint8)
    Image.fromarray(ar15, mode="RGB").save(TILESETS_OUT / "tileset_AR15.png", optimize=True)
    Image.fromarray(ar16, mode="RGB").save(TILESETS_OUT / "tileset_AR16.png", optimize=True)


def remove_background_flood(img: Image.Image, mode: str) -> Image.Image:
    """Edge flood-fill removal for pure white or magenta backgrounds with de-fringing."""
    rgba = np.array(img.convert("RGBA"), dtype=np.int16)
    h, w, _ = rgba.shape
    r, g, b = rgba[:, :, 0], rgba[:, :, 1], rgba[:, :, 2]

    if mode == "magenta":
        # Magenta #FF00FF detector
        is_bg_candidate = (r > 165) & (b > 165) & (g < 115) & ((r - g) > 75) & ((b - g) > 75)
        soft_bg = (r > 130) & (b > 130) & (g < 135) & ((r + b - 2 * g) > 95)
    else:
        # Neutral white/near-white detector (protects warm gold/bone slightly by requiring low chroma)
        mx = np.maximum(np.maximum(r, g), b)
        mn = np.minimum(np.minimum(r, g), b)
        chroma = mx - mn
        is_bg_candidate = (mn > 218) & (chroma < 26)
        soft_bg = (mn > 192) & (chroma < 34)

    bg_mask = np.zeros((h, w), dtype=bool)
    q: deque[tuple[int, int]] = deque()
    for x in range(w):
        for y in (0, h - 1):
            if is_bg_candidate[y, x] and not bg_mask[y, x]:
                bg_mask[y, x] = True
                q.append((y, x))
    for y in range(h):
        for x in (0, w - 1):
            if is_bg_candidate[y, x] and not bg_mask[y, x]:
                bg_mask[y, x] = True
                q.append((y, x))

    while q:
        cy, cx = q.popleft()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not bg_mask[ny, nx]:
                if soft_bg[ny, nx]:
                    bg_mask[ny, nx] = True
                    q.append((ny, nx))

    alpha = np.where(bg_mask, 0, 255).astype(np.uint8)
    alpha_img = Image.fromarray(alpha, mode="L")
    # Remove 1px fringe speckles & softly feather outer boundary
    eroded = alpha_img.filter(ImageFilter.MinFilter(3))
    feathered = eroded.filter(ImageFilter.GaussianBlur(0.8))
    alpha_out = np.array(feathered, dtype=np.float32)

    out = rgba.astype(np.float32)
    # De-fringe translucent edge pixels to kill white/magenta halo
    edge = (alpha_out > 0) & (alpha_out < 245)
    if mode == "magenta":
        # Clamp red/blue spill down to green channel ceiling on semi-transparent edges
        spill = np.maximum(0.0, np.minimum(out[:, :, 0], out[:, :, 2]) - out[:, :, 1])
        out[:, :, 0] = np.where(edge, np.clip(out[:, :, 0] - spill * 0.85, 0, 255), out[:, :, 0])
        out[:, :, 2] = np.where(edge, np.clip(out[:, :, 2] - spill * 0.85, 0, 255), out[:, :, 2])
    else:
        # Un-premultiply bright white edge contamination toward dark stone tone
        a_norm = np.clip(alpha_out / 255.0, 0.25, 1.0)
        for c in range(3):
            unpre = (out[:, :, c] - (1.0 - a_norm) * 235.0) / a_norm
            out[:, :, c] = np.where(edge, np.clip(unpre * 0.72 + out[:, :, c] * 0.28, 0, 255), out[:, :, c])

    out[:, :, 3] = alpha_out
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), mode="RGBA")


def tint_rgba(img: Image.Image, tint: tuple[float, float, float], brightness: float) -> Image.Image:
    arr = np.array(img, dtype=np.float32)
    arr[:, :, 0] *= tint[0] * brightness
    arr[:, :, 1] *= tint[1] * brightness
    arr[:, :, 2] *= tint[2] * brightness
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), mode="RGBA")


def fit_on_canvas(img: Image.Image, canvas_size: int, max_inner: int, bottom_y: int) -> Image.Image:
    bbox = img.getbbox()
    if not bbox:
        return Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    crop = img.crop(bbox)
    cw, ch = crop.size
    scale = min(max_inner / max(1, cw), max_inner / max(1, ch))
    nw = max(1, int(round(cw * scale)))
    nh = max(1, int(round(ch * scale)))
    resized = crop.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    px = (canvas_size - nw) // 2
    py = max(4, min(canvas_size - nh - 2, bottom_y - nh))
    canvas.alpha_composite(resized, (px, py))
    return canvas


def build_landmarks(raw_dir: Path) -> None:
    LANDMARKS_OUT.mkdir(parents=True, exist_ok=True)
    for kind, (filename, bg_mode) in LANDMARK_FILES.items():
        img = Image.open(raw_dir / filename).convert("RGB")
        # Work at max 768px for clean crisp downscale & fast flood fill
        w, h = img.size
        if max(w, h) > 768:
            s = 768 / max(w, h)
            img = img.resize((int(w * s), int(h * s)), Image.Resampling.LANCZOS)
        cutout = remove_background_flood(img, bg_mode)
        fitted = fit_on_canvas(cutout, canvas_size=256, max_inner=236, bottom_y=232)
        fitted.save(LANDMARKS_OUT / f"LANDMARK_{kind}.png", optimize=True)


def split_three_horizontal(img: Image.Image) -> list[Image.Image]:
    """Splits a wide trio sheet along its 2 widest/emptiest vertical valleys."""
    arr = np.array(img, dtype=np.uint8)
    alpha = arr[:, :, 3]
    col_density = (alpha > 20).sum(axis=0).astype(np.float32)
    w = len(col_density)

    def find_valley(lo_frac: float, hi_frac: float) -> int:
        lo = int(w * lo_frac)
        hi = int(w * hi_frac)
        window = col_density[lo:hi]
        min_val = window.min()
        # Pick midpoint of minimal-density span so cuts fall cleanly in the gap
        candidates = np.where(window <= min_val + 2)[0]
        return lo + int(candidates.mean())

    c1 = find_valley(0.22, 0.44)
    c2 = find_valley(0.56, 0.78)
    return [
        img.crop((0, 0, c1, img.height)),
        img.crop((c1, 0, c2, img.height)),
        img.crop((c2, 0, img.width, img.height)),
    ]


def build_cliffs(raw_dir: Path) -> None:
    BIOMES_OUT.mkdir(parents=True, exist_ok=True)
    sheet_parts: dict[str, list[Image.Image]] = {}
    for key, (filename, bg_mode) in CLIFF_SHEET_FILES.items():
        img = Image.open(raw_dir / filename).convert("RGB")
        w, h = img.size
        if w > 1280:
            s = 1280 / w
            img = img.resize((int(w * s), int(h * s)), Image.Resampling.LANCZOS)
        cutout = remove_background_flood(img, bg_mode)
        parts = split_three_horizontal(cutout)
        sheet_parts[key] = [fit_on_canvas(p, 128, 118, 118) for p in parts]

    for biome, (sheet_key, tint, bright) in CLIFF_BIOME_MAP.items():
        for idx, base in enumerate(sheet_parts[sheet_key]):
            graded = tint_rgba(base, tint, bright)
            graded.save(BIOMES_OUT / f"cliff_{biome}_{idx}.png", optimize=True)


def _draw_decor_sprite(family: str, variant: int) -> Image.Image:
    """Renders one 64x64 RGBA micro-decor sprite with 3x supersampling & grounded AO."""
    size = 192
    im = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    rng = random.Random(hash((family, variant, 20261223)) & 0xFFFFFFFF)

    def poly(pts, fill, outline=(18, 16, 15, 220), w=3):
        d.polygon(pts, fill=fill)
        d.line(pts + [pts[0]], fill=outline, width=w, joint="curve")

    if family == "pebble":
        count = 3 + (variant % 3)
        for _ in range(count):
            cx = rng.randint(46, 146)
            cy = rng.randint(86, 146)
            rx = rng.randint(14, 28)
            ry = rng.randint(8, 16)
            d.ellipse((cx - rx - 3, cy - ry + 5, cx + rx + 5, cy + ry + 7), fill=(8, 7, 6, 95))
            pts = [
                (cx - rx, cy + 2),
                (cx - int(rx * 0.65), cy - ry),
                (cx + int(rx * 0.25), cy - int(ry * 1.15)),
                (cx + rx, cy - int(ry * 0.2)),
                (cx + int(rx * 0.6), cy + ry),
                (cx - int(rx * 0.5), cy + ry),
            ]
            base = rng.randint(68, 96)
            poly(pts, (base + 6, base + 2, base - 4, 245))
            d.polygon([pts[0], pts[1], pts[2], (cx, cy)], fill=(base + 30, base + 24, base + 14, 180))

    elif family == "crack":
        cx, cy = 96, 108
        branches = 3 + (variant % 2)
        for b in range(branches):
            ang = (math.tau * b / branches) + rng.uniform(-0.4, 0.4)
            pts = [(cx, cy)]
            x, y = float(cx), float(cy)
            for step in range(4):
                x += math.cos(ang) * rng.uniform(14, 22)
                y += math.sin(ang) * rng.uniform(8, 13)
                ang += rng.uniform(-0.55, 0.55)
                pts.append((x, y))
            d.line(pts, fill=(10, 8, 7, 175), width=max(3, 8 - b))
            d.line([(p[0] + 2, p[1] + 2) for p in pts], fill=(92, 82, 70, 90), width=2)

    elif family == "tuft":
        d.ellipse((62, 128, 130, 154), fill=(10, 12, 8, 90))
        blades = 6 + (variant % 3) * 2
        for i in range(blades):
            bx = 70 + int((i / max(1, blades - 1)) * 52) + rng.randint(-4, 4)
            by = rng.randint(132, 146)
            tx = bx + rng.randint(-26, 26)
            ty = by - rng.randint(44, 86)
            mx = (bx + tx) // 2 + rng.randint(-8, 8)
            my = (by + ty) // 2
            shade = rng.randint(58, 92)
            col = (shade + 12, shade + 20, max(24, shade - 18), 240) if variant % 2 == 0 else (shade + 22, shade + 10, max(20, shade - 22), 240)
            d.line([(bx, by), (mx, my), (tx, ty)], fill=col, width=rng.randint(5, 8), joint="curve")
            d.line([(mx, my), (tx, ty)], fill=(min(255, col[0] + 28), min(255, col[1] + 28), min(255, col[2] + 18), 210), width=3)

    elif family == "bone":
        d.ellipse((54, 124, 140, 150), fill=(10, 8, 8, 55))
        shards = 3 + (variant % 2)
        for i in range(shards):
            x0 = rng.randint(44, 92)
            y0 = rng.randint(96, 134)
            ang = rng.uniform(-0.55, 0.55)
            ln = rng.randint(42, 74)
            x1 = x0 + math.cos(ang) * ln
            y1 = y0 + math.sin(ang) * ln
            midx = (x0 + x1) * 0.5 + math.sin(ang) * rng.uniform(-6, 6)
            midy = (y0 + y1) * 0.5 - math.cos(ang) * rng.uniform(-5, 5)
            bone_col = (146 - i * 8, 134 - i * 8, 110 - i * 6, 232)
            d.line([(x0, y0), (midx, midy), (x1, y1)], fill=(38, 30, 24, 175), width=12, joint="curve")
            d.line([(x0, y0), (midx, midy), (x1, y1)], fill=bone_col, width=7, joint="curve")
            d.ellipse((x0 - 6, y0 - 5, x0 + 6, y0 + 5), fill=(162, 150, 124, 232))
            d.ellipse((x1 - 5, y1 - 4, x1 + 5, y1 + 4), fill=(138, 126, 102, 224))
        if variant in (1, 3):
            # Subtle half-buried curved rib fragments instead of cartoon skull
            for r_off in (-16, 0, 14):
                rx = 88 + r_off
                d.arc((rx - 22, 84, rx + 22, 136), start=210, end=335, fill=(42, 34, 28, 170), width=10)
                d.arc((rx - 22, 84, rx + 22, 136), start=210, end=335, fill=(158, 146, 120, 228), width=5)

    elif family == "frost":
        d.ellipse((52, 118, 142, 152), fill=(12, 22, 30, 95))
        shards = 3 + (variant % 3)
        for i in range(shards):
            bx = 64 + int(i * (64 / max(1, shards - 1))) + rng.randint(-6, 6)
            by = rng.randint(126, 144)
            sh = rng.randint(36, 78)
            sw = rng.randint(10, 18)
            tilt = rng.randint(-18, 18)
            pts = [(bx - sw, by), (bx + tilt, by - sh), (bx + sw, by)]
            poly(pts, (108, 178, 204, 225), outline=(42, 82, 102, 230), w=2)
            d.polygon([(bx - sw + 3, by - 2), (bx + tilt, by - sh + 2), (bx + tilt // 2, by - 4)], fill=(196, 238, 248, 210))

    elif family == "moss":
        patches = 4 + (variant % 3)
        for _ in range(patches):
            cx = rng.randint(48, 144)
            cy = rng.randint(82, 144)
            rx = rng.randint(16, 32)
            ry = rng.randint(9, 18)
            g_val = rng.randint(86, 128)
            d.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(52, g_val, 44, 175))
            d.ellipse((cx - rx // 2, cy - ry // 2, cx + rx // 2, cy + ry // 2), fill=(76, min(255, g_val + 26), 56, 195))

    return im.resize((64, 64), Image.Resampling.LANCZOS)


def build_decors() -> None:
    DECORS_OUT.mkdir(parents=True, exist_ok=True)
    for family in ("pebble", "crack", "tuft", "bone", "frost", "moss"):
        for variant in range(4):
            _draw_decor_sprite(family, variant).save(DECORS_OUT / f"DECOR_{family}_{variant}.png", optimize=True)


def print_summary() -> None:
    groups = {
        "biomes/ground": sorted(BIOMES_OUT.glob("ground_*.png")),
        "biomes/cliff": sorted(BIOMES_OUT.glob("cliff_*.png")),
        "landmarks": sorted(LANDMARKS_OUT.glob("LANDMARK_*.png")),
        "decors": sorted(DECORS_OUT.glob("DECOR_*.png")),
        "tilesets_new": [TILESETS_OUT / "tileset_AR15.png", TILESETS_OUT / "tileset_AR16.png"],
    }
    total_bytes = 0
    for label, paths in groups.items():
        b = sum(p.stat().st_size for p in paths)
        total_bytes += b
        print(f"{label:14s}: {len(paths):2d} files, {b / 1024:.1f} KB")
    print(f"TOTAL         : {total_bytes / (1024 * 1024):.2f} MB")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--raw-dir", type=Path, required=True)
    args = parser.parse_args()
    build_grounds(args.raw_dir)
    build_landmarks(args.raw_dir)
    build_cliffs(args.raw_dir)
    build_decors()
    print_summary()


if __name__ == "__main__":
    main()

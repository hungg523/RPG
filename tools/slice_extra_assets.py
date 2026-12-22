#!/usr/bin/env python3
"""Slice painted extra asset sheets (Sheet F 4x4 + Sheet G 3x3) into 25 game PNGs."""

from __future__ import annotations

import collections
import os
import sys
from pathlib import Path
from PIL import Image

REPO_ROOT = Path(__file__).resolve().parent.parent

SHEET_F_MAP: list[tuple[int, int, str]] = [
    (0, 0, "assets/icons/currencies/Transmutation.png"),
    (0, 1, "assets/icons/currencies/Alteration.png"),
    (0, 2, "assets/icons/currencies/Regal.png"),
    (0, 3, "assets/icons/currencies/Alchemy.png"),
    (1, 0, "assets/icons/currencies/Chaos.png"),
    (1, 1, "assets/icons/currencies/Exalted.png"),
    (1, 2, "assets/icons/ui/FLASK_LIFE.png"),
    (1, 3, "assets/icons/ui/FLASK_MANA.png"),
    (2, 0, "assets/icons/components/CMP001.png"),
    (2, 1, "assets/icons/components/CMP002.png"),
    (2, 2, "assets/icons/components/CMP003.png"),
    (2, 3, "assets/icons/components/CMP004.png"),
    (3, 0, "assets/icons/components/CMP005.png"),
    (3, 1, "assets/icons/components/CMP006.png"),
    (3, 2, "assets/icons/components/CMP007.png"),
    (3, 3, "assets/icons/components/CMP008.png"),
]

SHEET_G_MAP: list[tuple[int, int, str]] = [
    (0, 0, "assets/sprites/combatants/HERO_ASSASSIN.png"),
    (0, 1, "assets/sprites/combatants/HERO_VANGUARD.png"),
    (0, 2, "assets/sprites/combatants/HERO_ARCANIST.png"),
    (1, 0, "assets/sprites/props/PROP_WAYPOINT.png"),
    (1, 1, "assets/sprites/props/PROP_PORTAL_OPEN.png"),
    (1, 2, "assets/sprites/props/PROP_PORTAL_LOCKED.png"),
    (2, 0, "assets/sprites/props/PROP_SHRINE.png"),
    (2, 1, "assets/sprites/props/PROP_WELLSPRING.png"),
    (2, 2, "assets/sprites/props/PROP_TREASURE.png"),
]


def crop_cell(img: Image.Image, row: int, col: int, rows: int, cols: int, trim_frac: float = 0.04) -> Image.Image:
    w, h = img.size
    cw = w / cols
    ch = h / rows
    x0 = col * cw + cw * trim_frac
    y0 = row * ch + ch * trim_frac
    x1 = (col + 1) * cw - cw * trim_frac
    y1 = (row + 1) * ch - ch * trim_frac
    return img.crop((int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))))


def matte_edge_background(cell: Image.Image, hard_dist: float = 22.0, soft_dist: float = 48.0) -> Image.Image:
    """Edge-connected flood-fill alpha matting from corner samples to preserve dark inner details."""
    rgba = cell.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()

    corners = [
        px[0, 0][:3],
        px[w - 1, 0][:3],
        px[0, h - 1][:3],
        px[w - 1, h - 1][:3],
    ]
    bg_r = sum(c[0] for c in corners) / 4.0
    bg_g = sum(c[1] for c in corners) / 4.0
    bg_b = sum(c[2] for c in corners) / 4.0

    def color_dist(r: int, g: int, b: int) -> float:
        dr = r - bg_r
        dg = g - bg_g
        db = b - bg_b
        return (dr * dr + dg * dg + db * db) ** 0.5

    visited = bytearray(w * h)
    queue: collections.deque[tuple[int, int]] = collections.deque()

    for x in range(w):
        for y in (0, h - 1):
            idx = y * w + x
            if not visited[idx]:
                visited[idx] = 1
                queue.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            idx = y * w + x
            if not visited[idx]:
                visited[idx] = 1
                queue.append((x, y))

    while queue:
        x, y = queue.popleft()
        r, g, b, _a = px[x, y]
        d = color_dist(r, g, b)
        if d <= hard_dist:
            px[x, y] = (r, g, b, 0)
            for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                if 0 <= nx < w and 0 <= ny < h:
                    nidx = ny * w + nx
                    if not visited[nidx]:
                        visited[nidx] = 1
                        queue.append((nx, ny))
        elif d < soft_dist:
            alpha = int(round(255.0 * (d - hard_dist) / (soft_dist - hard_dist)))
            px[x, y] = (r, g, b, max(0, min(255, alpha)))

    return rgba


def fit_centered_square(img: Image.Image, target_size: int) -> Image.Image:
    bbox = img.getbbox()
    if bbox:
        cropped = img.crop(bbox)
    else:
        cropped = img
    cw, ch = cropped.size
    pad = max(2, int(round(target_size * 0.04)))
    avail = max(1, target_size - pad * 2)
    scale = min(avail / max(1, cw), avail / max(1, ch))
    nw = max(1, int(round(cw * scale)))
    nh = max(1, int(round(ch * scale)))
    resized = cropped.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
    ox = (target_size - nw) // 2
    oy = (target_size - nh) // 2
    canvas.paste(resized, (ox, oy), resized)
    return canvas


def main() -> int:
    if len(sys.argv) != 3:
        print("Usage: slice_extra_assets.py <sheet_f_path> <sheet_g_path>", file=sys.stderr)
        return 2

    sheet_f = Image.open(sys.argv[1]).convert("RGB")
    sheet_g = Image.open(sys.argv[2]).convert("RGB")

    written: list[Path] = []
    for row, col, rel in SHEET_F_MAP:
        cell = crop_cell(sheet_f, row, col, 4, 4, trim_frac=0.04)
        matted = matte_edge_background(cell, hard_dist=20.0, soft_dist=44.0)
        out = fit_centered_square(matted, 64)
        dst = REPO_ROOT / rel
        os.makedirs(dst.parent, exist_ok=True)
        out.save(dst, "PNG", optimize=True)
        written.append(dst)

    for row, col, rel in SHEET_G_MAP:
        cell = crop_cell(sheet_g, row, col, 3, 3, trim_frac=0.03)
        matted = matte_edge_background(cell, hard_dist=10.0, soft_dist=26.0)
        out = fit_centered_square(matted, 128)
        dst = REPO_ROOT / rel
        os.makedirs(dst.parent, exist_ok=True)
        out.save(dst, "PNG", optimize=True)
        written.append(dst)

    missing = [p for p in written if not p.exists() or p.stat().st_size == 0]
    if missing:
        print(f"ERROR: missing/empty outputs: {missing}", file=sys.stderr)
        return 1

    print(f"VERIFIED: {len(written)} extra PNGs OK")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

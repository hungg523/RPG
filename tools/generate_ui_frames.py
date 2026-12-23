#!/usr/bin/env python3
"""Procedural forged-iron & aged-brass 9-slice UI frame generator for Ashwalker Chronicles.

Replaces minimal 1.3 KB placeholder stubs (`UI_FRAME_ORNATE.png`, `UI_FRAME_PANEL.png`)
with crisp, symmetric 256x256 RGBA 9-slice frames suitable for CSS border-image or Canvas UI.
100% original artwork.
"""
from __future__ import annotations

from pathlib import Path
from PIL import Image, ImageDraw

REPO_ROOT = Path(__file__).resolve().parent.parent
UI_DIR = REPO_ROOT / "assets" / "ui"


def _draw_rivet(draw: ImageDraw.ImageDraw, cx: int, cy: int, r: int, brass: bool) -> None:
    ring = (36, 28, 22, 255)
    body = (196, 156, 78, 255) if brass else (112, 102, 92, 255)
    hi = (242, 214, 138, 255) if brass else (164, 152, 138, 255)
    draw.ellipse((cx - r - 1, cy - r - 1, cx + r + 1, cy + r + 1), fill=ring)
    draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=body)
    draw.ellipse((cx - max(1, r // 2), cy - max(1, r // 2), cx, cy), fill=hi)


def build_frame(size: int, ornate: bool) -> Image.Image:
    im = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(im)

    border = 22 if ornate else 16
    # Outer iron shadow rim
    draw.rectangle((0, 0, size - 1, size - 1), outline=(14, 11, 9, 255), width=2)
    # Main forged iron band
    for i in range(2, border):
        t = (i - 2) / max(1, border - 3)
        # Beveled metallic curve: bright outer ridge -> dark forged trough -> inner brass trim
        if t < 0.28:
            c = (92, 82, 72, 255)
        elif t < 0.72:
            c = (44, 38, 33, 255)
        elif t < 0.88:
            c = (158, 126, 66, 255) if ornate else (86, 74, 62, 255)
        else:
            c = (22, 18, 15, 255)
        draw.rectangle((i, i, size - 1 - i, size - 1 - i), outline=c, width=1)

    # Subtle weathered grain lines along the iron rails
    for offset in range(border + 8, size - border - 8, 10):
        grain = (60, 52, 46, 175)
        draw.line((offset, 5, offset + 4, 5), fill=grain, width=1)
        draw.line((offset, size - 6, offset + 4, size - 6), fill=grain, width=1)
        draw.line((5, offset, 5, offset + 4), fill=grain, width=1)
        draw.line((size - 6, offset, size - 6, offset + 4), fill=grain, width=1)

    # Corner clasps (symmetric 4 corners for clean 9-slicing)
    clasp = 34 if ornate else 24
    brass_outer = (196, 156, 78, 255) if ornate else (114, 98, 78, 255)
    brass_hi = (236, 204, 124, 255) if ornate else (152, 134, 108, 255)
    dark_inlay = (28, 22, 18, 255)

    corners = [
        (0, 0, 1, 1),
        (size - 1, 0, -1, 1),
        (0, size - 1, 1, -1),
        (size - 1, size - 1, -1, -1),
    ]
    for ox, oy, sx, sy in corners:
        # L-shaped corner plate
        pts = [
            (ox + sx * 2, oy + sy * 2),
            (ox + sx * clasp, oy + sy * 2),
            (ox + sx * clasp, oy + sy * (border - 2)),
            (ox + sx * (border - 2), oy + sy * (border - 2)),
            (ox + sx * (border - 2), oy + sy * clasp),
            (ox + sx * 2, oy + sy * clasp),
        ]
        draw.polygon(pts, fill=dark_inlay, outline=brass_outer)
        # Inner highlight miter
        draw.line(
            [
                (ox + sx * 5, oy + sy * (clasp - 4)),
                (ox + sx * 5, oy + sy * 5),
                (ox + sx * (clasp - 4), oy + sy * 5),
            ],
            fill=brass_hi,
            width=2 if ornate else 1,
        )
        # Corner rivet + flank rivets
        _draw_rivet(draw, ox + sx * 10, oy + sy * 10, 4 if ornate else 3, brass=ornate)
        if ornate:
            _draw_rivet(draw, ox + sx * (clasp - 7), oy + sy * 10, 3, brass=True)
            _draw_rivet(draw, ox + sx * 10, oy + sy * (clasp - 7), 3, brass=True)
            # Decorative inner corner diamond finial
            fx = ox + sx * (border + 3)
            fy = oy + sy * (border + 3)
            draw.polygon(
                [(fx, fy - 4), (fx + 4, fy), (fx, fy + 4), (fx - 4, fy)],
                fill=brass_outer,
                outline=dark_inlay,
            )

    # Clear transparent center interior for clean 9-slice stretching
    inner = border + (10 if ornate else 2)
    draw.rectangle((inner, inner, size - 1 - inner, size - 1 - inner), fill=(0, 0, 0, 0))
    return im


def main() -> None:
    UI_DIR.mkdir(parents=True, exist_ok=True)
    ornate = build_frame(256, ornate=True)
    ornate_path = UI_DIR / "UI_FRAME_ORNATE.png"
    ornate.save(ornate_path, format="PNG", optimize=True)

    panel = build_frame(256, ornate=False)
    panel_path = UI_DIR / "UI_FRAME_PANEL.png"
    panel.save(panel_path, format="PNG", optimize=True)

    print(
        f"[ui-frames] Saved {ornate_path.name} ({ornate_path.stat().st_size} B) "
        f"and {panel_path.name} ({panel_path.stat().st_size} B)"
    )


if __name__ == "__main__":
    main()

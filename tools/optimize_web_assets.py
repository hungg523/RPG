#!/usr/bin/env python3
"""Offline web asset optimizer for Ashwalker Chronicles.

1. Fixes opaque RGB currency icons into RGBA via edge-connected flood-fill matting.
2. Generates WebP companions alongside original PNG assets (never deleting PNGs)
   so web-client transfers dramatically fewer bytes while desktop/test fallbacks stay intact.
"""
from __future__ import annotations

import argparse
from collections import deque
import math
from pathlib import Path
from PIL import Image

REPO_ROOT = Path(__file__).resolve().parent.parent
ASSETS_ROOT = REPO_ROOT / "assets"
CURRENCY_DIR = ASSETS_ROOT / "icons" / "currencies"
WEBP_DIRS = (
    "ui",
    "sprites",
    "biomes",
    "tilesets",
    "landmarks",
    "icons",
    "decors",
)


def _rgb_dist(a: tuple[int, int, int], b: tuple[int, int, int]) -> float:
    return math.sqrt((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2 + (a[2] - b[2]) ** 2)


def fix_currency_alpha(hard_dist: float = 10.0, soft_dist: float = 26.0) -> int:
    """Convert opaque RGB currency PNGs to RGBA via edge-connected flood-fill matting."""
    fixed = 0
    for png_path in sorted(CURRENCY_DIR.glob("*.png")):
        with Image.open(png_path) as im:
            if im.mode == "RGBA":
                continue
            rgb = im.convert("RGB")
            w, h = rgb.size
            px = rgb.load()

            corners = [px[0, 0], px[w - 1, 0], px[0, h - 1], px[w - 1, h - 1]]
            bg = tuple(round(sum(c[ch] for c in corners) / len(corners)) for ch in range(3))

            visited = [[False] * w for _ in range(h)]
            alpha = [[255] * w for _ in range(h)]
            q: deque[tuple[int, int]] = deque()

            for x in range(w):
                for y in (0, h - 1):
                    if not visited[y][x]:
                        visited[y][x] = True
                        q.append((x, y))
            for y in range(h):
                for x in (0, w - 1):
                    if not visited[y][x]:
                        visited[y][x] = True
                        q.append((x, y))

            while q:
                cx, cy = q.popleft()
                d = _rgb_dist(px[cx, cy], bg)
                if d > soft_dist:
                    continue
                if d <= hard_dist:
                    alpha[cy][cx] = 0
                else:
                    t = (d - hard_dist) / max(1e-6, soft_dist - hard_dist)
                    alpha[cy][cx] = int(round(255 * t))

                for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
                    if 0 <= nx < w and 0 <= ny < h and not visited[ny][nx]:
                        visited[ny][nx] = True
                        q.append((nx, ny))

            rgba = rgb.convert("RGBA")
            out_px = rgba.load()
            transparent_count = 0
            for y in range(h):
                for x in range(w):
                    r, g, b, _ = out_px[x, y]
                    a = alpha[y][x]
                    if a == 0:
                        transparent_count += 1
                    out_px[x, y] = (r, g, b, a)

            rgba.save(png_path, format="PNG", optimize=True)
            pct = 100.0 * transparent_count / (w * h)
            print(f"[alpha] {png_path.name}: RGB -> RGBA ({pct:.1f}% transparent)")
            fixed += 1
    return fixed


def build_webp_companions(force: bool = False) -> tuple[int, int, int]:
    """Generate .webp companions alongside PNGs when smaller than the source PNG."""
    created = 0
    src_bytes_total = 0
    webp_bytes_total = 0

    for rel_dir in WEBP_DIRS:
        base = ASSETS_ROOT / rel_dir
        if not base.exists():
            continue
        for png_path in sorted(base.rglob("*.png")):
            webp_path = png_path.with_suffix(".webp")
            png_size = png_path.stat().st_size
            if webp_path.exists() and not force and webp_path.stat().st_mtime >= png_path.stat().st_mtime:
                src_bytes_total += png_size
                webp_bytes_total += webp_path.stat().st_size
                continue

            with Image.open(png_path) as im:
                has_alpha = "A" in im.getbands()
                save_kwargs = (
                    {"format": "WEBP", "quality": 90, "alpha_quality": 95, "method": 6}
                    if has_alpha
                    else {"format": "WEBP", "quality": 88, "method": 6}
                )
                im.save(webp_path, **save_kwargs)

            webp_size = webp_path.stat().st_size
            if webp_size >= png_size:
                webp_path.unlink()
                continue

            created += 1
            src_bytes_total += png_size
            webp_bytes_total += webp_size

    return created, src_bytes_total, webp_bytes_total


def main() -> None:
    parser = argparse.ArgumentParser(description="Optimize Ashwalker web assets.")
    parser.add_argument("--fix-currency-alpha", action="store_true", help="Convert RGB currency icons to RGBA.")
    parser.add_argument("--build-webp", action="store_true", help="Generate smaller WebP companions alongside PNGs.")
    parser.add_argument("--force", action="store_true", help="Regenerate WebP files even if up to date.")
    args = parser.parse_args()

    run_all = not args.fix_currency_alpha and not args.build_webp
    if args.fix_currency_alpha or run_all:
        fixed = fix_currency_alpha()
        print(f"[alpha] Fixed {fixed} currency icon(s).")

    if args.build_webp or run_all:
        created, png_bytes, webp_bytes = build_webp_companions(force=args.force)
        saved_mb = (png_bytes - webp_bytes) / (1024 * 1024)
        ratio = (1.0 - (webp_bytes / max(1, png_bytes))) * 100.0 if png_bytes else 0.0
        print(
            f"[webp] Generated/verified {created} companion(s): "
            f"{png_bytes / (1024 * 1024):.2f} MB PNG -> {webp_bytes / (1024 * 1024):.2f} MB WebP "
            f"(saved {saved_mb:.2f} MB, -{ratio:.1f}%)."
        )


if __name__ == "__main__":
    main()

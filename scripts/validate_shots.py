#!/usr/bin/env python3
"""Checks the frames capture.sh took and prints the names of the rejected ones, one per line."""
import sys
from pathlib import Path

from PIL import Image, ImageStat

NAMES = ["arena-fight", "beacon", "menu", "active-boss", "search", "config"]
# The fights are staged at night, so they are darker than the daytime shots.
MIN_MEAN = {"arena-fight": 12.0, "active-boss": 25.0}
MIN_BAND = 3.0


def rejection(path: Path, name: str) -> str | None:
    if not path.is_file() or path.stat().st_size == 0:
        return "missing"
    im = Image.open(path).convert("RGB")
    w, h = im.size
    if (w, h) != (1600, 900):
        return f"expected 1600x900, got {w}x{h}"
    stat = ImageStat.Stat(im)
    mean = sum(stat.mean) / 3.0
    if mean < MIN_MEAN.get(name, 45.0) or max(stat.stddev) < 15.0:
        return f"dark or blank (mean {mean:.1f})"
    # A frame still being drawn leaves a black band across the bottom or top.
    for i in range(3):
        band = im.crop((0, i * h // 3, w, (i + 1) * h // 3))
        band_mean = sum(ImageStat.Stat(band).mean) / 3.0
        if band_mean < MIN_BAND:
            return f"black band {i + 1} (mean {band_mean:.1f})"
    return None


def main() -> None:
    out = Path(sys.argv[1])
    names = sys.argv[2].split(",") if len(sys.argv) > 2 and sys.argv[2] else NAMES
    for name in names:
        reason = rejection(out / f"{name}.png", name)
        if reason:
            print(f"{name}: rejected, {reason}", file=sys.stderr)
            print(name)


main()

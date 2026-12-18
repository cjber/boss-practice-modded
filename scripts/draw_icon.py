#!/usr/bin/env python3
"""Draws the Boss Practice Modded icon as a 32x32 pixel grid and writes the three store sizes.

The art is a character grid mapped through a palette, scaled up by whole numbers only so every
pixel stays a hard square. Run: python3 scripts/draw_icon.py
"""
from pathlib import Path

from PIL import Image

PALETTE = {
    ".": (38, 34, 58),      # flat night-blue background
    "o": (14, 10, 18),      # outline
    "w": (240, 236, 220),   # eye white
    "g": (190, 184, 170),   # eye shade
    "r": (200, 40, 44),     # red
    "d": (120, 20, 32),     # dark red
    "b": (60, 120, 220),    # iris blue
    "k": (16, 16, 40),      # pupil
    "y": (250, 200, 60),    # gold
    "e": (190, 130, 30),    # gold shade
    "s": (60, 56, 84),      # background stripe
}

GRID = [
    "................................",
    "................................",
    "................................",
    "................................",
    "..........oooooooooooo..........",
    "........ooddddddddddddoo........",
    ".......oddrrrrrrrrrrrrddo.......",
    "......odrrrrrrrrrrrrrrrrdo......",
    ".....odrrroooooooooooorrrdo.....",
    "....odrrroowwwwwwwwwwwoorrdo....",
    "....odrroowwwwwwwwwwwwwwoorro...",
    "...odrrowwwwwwbbbbbwwwwwworro...",
    "...odrowwwwwwbbbbbbbwwwwwworo...",
    "...odrowwwwwbbkkkkkbbwwwwworo...",
    "...odrowwwwwbbkkkkkbbwwwwworo...",
    "...odrowwwwwbbkkkkkbbwwwwworo...",
    "...odrowwwwwwbbkkkkbbwwwwworo...",
    "...odrrowwwwwwbbbbbbwwwwworro...",
    "....odrroowwwwwwwwwwwwwoorro....",
    "....odrrrooowwwwwwwwwwooorro....",
    ".....odrrrrrooooooooooorrrdo....",
    "......oddrrrrrrrrrrrrrrrddo.....",
    ".......oodddrrrrrrrrrdddoo......",
    ".........oooddddddddooo.........",
    "...........ooooooooooo..........",
    "................................",
    "................................",
    "................................",
    "................................",
    "................................",
    "................................",
    "................................",
]


def main() -> None:
    size = len(GRID)
    assert all(len(row) == size for row in GRID), "grid must be square"
    image = Image.new("RGB", (size, size))
    for y, row in enumerate(GRID):
        for x, ch in enumerate(row):
            image.putpixel((x, y), PALETTE[ch])
    root = Path(__file__).resolve().parent.parent
    # 32 px scales by 2.5 to 80 and 12.5 to 400, which is not a whole number, so draw on 40 px.
    canvas = Image.new("RGB", (40, 40), PALETTE["."])
    canvas.paste(image, (4, 6))
    outputs = {
        root / "BossPracticeModded" / "icon.png": 80,
        root / "media" / "icon-400.png": 400,
    }
    for path, target in outputs.items():
        path.parent.mkdir(parents=True, exist_ok=True)
        canvas.resize((target, target), Image.NEAREST).save(path)
    # 30 px is not a whole multiple of the native grid, so the small icon is its own nearest-neighbour reduction.
    canvas.resize((30, 30), Image.NEAREST).save(root / "BossPracticeModded" / "icon_small.png")


if __name__ == "__main__":
    main()

#!/usr/bin/env python3
"""Draws the Practice Beacon art as hand-placed pixel grids at native Terraria size.

Each row below is the left half of a sprite row, mirrored by the script, so the art is symmetric by
construction. Pixels are never scaled, blurred or filtered, except that the store icon is the item sprite
enlarged by a whole number so every pixel stays a hard square.
Writes the item sprite, the placed tile sheet and the three icon sizes.
Run: python3 scripts/draw_beacon.py
"""
from pathlib import Path

from PIL import Image

PALETTE = {
    ".": (0, 0, 0, 0),
    "o": (18, 14, 22, 255),     # outline
    "w": (240, 236, 220, 255),  # eye white
    "r": (200, 40, 44, 255),    # red
    "d": (120, 20, 32, 255),    # dark red
    "b": (60, 120, 220, 255),   # iris blue
    "k": (16, 16, 40, 255),     # pupil
    "y": (250, 200, 60, 255),   # gold
    "e": (190, 130, 30, 255),   # gold shade
    "S": (158, 158, 172, 255),  # stone light
    "s": (112, 112, 128, 255),  # stone mid
    "t": (72, 70, 88, 255),     # stone dark
}
BACKGROUND = (38, 34, 58, 255)

# The placed tile: 32 x 48 pixels, 2 x 3 tiles of 16. Left halves, 16 characters each.
TILE_HALF = [
    "...............o",
    "..............oy",
    ".............oye",
    ".............ooy",
    "......oooooooooo",
    "....ooddrrrrrrrr",
    "...oddrrrrrrrrrr",
    "..oddrrroooooooo",
    "..odrrroowwwwwww",
    ".odrrowwwwwwwwww",
    ".odrrowwwwwwbbbb",
    ".odrrowwwwwbbbbb",
    ".odrrowwwwwbbkkk",
    ".odrrowwwwwbbkkk",
    ".odrrowwwwwwbbbb",
    ".odrrowwwwwwwwww",
    "..odrrroowwwwwww",
    "...oddrrrooooooo",
    "....oodddrrrrrrr",
    "......oooddddddd",
    ".......ooooooooo",
    ".......oStsssSSS",
    ".......ottttttts",
    "..........otssSS",
    "..........otssSS",
    "..........otssSS",
    "..........otssSS",
    "..........otssSS",
    "..........otssye",
    "..........otssyy",
    "..........otssye",
    "..........otssSS",
    "..........otssSS",
    "..........otssSS",
    "..........otssSS",
    ".......ooooooooo",
    "......oSSSSSSSSS",
    "......ottttttttt",
    "..oooooooooooooo",
    "..oSSSSSSSSSSSSS",
    "..oSsssssssSSSSS",
    "..osssssssssssss",
    "..ottttttttttttt",
    "..oSSSSSSSSSSSSS",
    "..osssssssSSSSss",
    "..ottttttttttttt",
    "..ottttttttttttt",
    "..oooooooooooooo",
]

# The inventory item: 24 x 26 pixels. Left halves, 12 characters each.
ITEM_HALF = [
    "...........o",
    "..........oy",
    "...........o",
    "....oooooooo",
    "..ooddrrrrrr",
    ".oddrrrooooo",
    ".odrrooowwww",
    ".odrowwwwbbb",
    ".odrowwwbkkk",
    ".odrowwwbkkk",
    ".odrowwwwbbb",
    ".odrrooowwww",
    ".oddrrrooooo",
    "..ooddrrrrrr",
    "....oodddddd",
    "......oooooo",
    "........otsS",
    "........otsS",
    "........otyy",
    "........otyy",
    "........otsS",
    "......oooooo",
    ".....oSSSSSS",
    "....osssssss",
    "....ottttttt",
    "....oooooooo",
]

ICON_SIZES = {
    "BossPracticeModded/icon.png": 80,
    "media/icon-400.png": 400,
    "BossPracticeModded/icon_small.png": 30,
}


def render(half: list[str]) -> Image.Image:
    width = len(half[0]) * 2
    assert all(len(row) == len(half[0]) for row in half), "rows must share one width"
    image = Image.new("RGBA", (width, len(half)))
    for y, row in enumerate(half):
        full = row + row[::-1]
        for x, ch in enumerate(full):
            image.putpixel((x, y), PALETTE[ch])
    return image


def tile_sheet(art: Image.Image) -> Image.Image:
    """Splits the 32 x 48 art into 16 px cells with the 2 px padding tModLoader's 2 x 3 tile data expects."""
    assert art.size == (32, 48)
    sheet = Image.new("RGBA", (34, 52))
    for row in range(3):
        for col in range(2):
            cell = art.crop((col * 16, row * 16, col * 16 + 16, row * 16 + 16))
            sheet.paste(cell, (col * 18, row * 18))
    return sheet


def icon(item: Image.Image, size: int) -> Image.Image:
    """The item sprite centred on a flat 40 px canvas, enlarged by whole numbers; 30 px is a nearest reduction."""
    canvas = Image.new("RGBA", (40, 40), BACKGROUND)
    canvas.alpha_composite(item, ((40 - item.width) // 2, (40 - item.height) // 2))
    return canvas.convert("RGB").resize((size, size), Image.NEAREST)


def main() -> None:
    root = Path(__file__).resolve().parent.parent
    tile = render(TILE_HALF)
    item = render(ITEM_HALF)
    content = root / "BossPracticeModded" / "Content"
    (content / "Tiles").mkdir(parents=True, exist_ok=True)
    (content / "Items").mkdir(parents=True, exist_ok=True)
    tile_sheet(tile).save(content / "Tiles" / "PracticeBeaconTile.png")
    item.save(content / "Items" / "PracticeBeacon.png")
    for name, size in ICON_SIZES.items():
        path = root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        icon(item, size).save(path)


if __name__ == "__main__":
    main()

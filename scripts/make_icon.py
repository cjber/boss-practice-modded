#!/usr/bin/env python3
"""Draws the Boss Practice Modded icon and its tModLoader sizes from code."""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

S = 1200  # supersampled canvas
out = Image.new("RGBA", (S, S), (0, 0, 0, 0))

# Deep navy rounded-square background with a soft top glow.
bg = Image.new("RGBA", (S, S), (0, 0, 0, 0))
px = bg.load()
for y in range(S):
    for x in range(S):
        dx = (x - S / 2) / (S / 2)
        dy = (y - S / 2) / (S / 2)
        d = min(1.0, math.sqrt(dx * dx + dy * dy))
        r = int(10 + 16 * (1 - d))
        g = int(17 + 28 * (1 - d))
        b = int(36 + 52 * (1 - d))
        px[x, y] = (r, g, b, 255)

mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle([24, 24, S - 24, S - 24], radius=220, fill=255)
bg.putalpha(mask)
out = Image.alpha_composite(out, bg)

# Faint star field inside the badge.
stars = Image.new("RGBA", (S, S), (0, 0, 0, 0))
sd = ImageDraw.Draw(stars)
random.seed(115)
for _ in range(90):
    x = random.randint(90, S - 90)
    y = random.randint(90, S - 90)
    r = random.choice([2, 2, 3, 4])
    a = random.randint(50, 150)
    sd.ellipse([x - r, y - r, x + r, y + r], fill=(190, 220, 255, a))
stars.putalpha(Image.composite(stars.getchannel("A"), Image.new("L", (S, S), 0), mask))
out = Image.alpha_composite(out, stars)

cx, cy = S / 2, 560

def polar(r, angle_deg):
    a = math.radians(angle_deg)
    return (cx + r * math.cos(a), cy + r * math.sin(a))

# Four phase-ring arcs: three cyan, the active second phase gold.
ring_glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
gd = ImageDraw.Draw(ring_glow)
ring = Image.new("RGBA", (S, S), (0, 0, 0, 0))
rd = ImageDraw.Draw(ring)
colors = [(95, 212, 255), (255, 209, 102), (95, 212, 255), (95, 212, 255)]
for i, color in enumerate(colors):
    start = -90 + i * 90 + 11
    end = -90 + (i + 1) * 90 - 11
    radius = 370
    width = 40 if i == 1 else 30
    for target in (gd, rd):
        target.arc([cx - radius, cy - radius, cx + radius, cy + radius], start, end, fill=color + (255,), width=width)
ring_glow = ring_glow.filter(ImageFilter.GaussianBlur(26))
out = Image.alpha_composite(out, ring_glow)
out = Image.alpha_composite(out, ring)

# Small notch ticks between the phase arcs.
tick = Image.new("RGBA", (S, S), (0, 0, 0, 0))
td = ImageDraw.Draw(tick)
for angle in (-90, 0, 90, 180):
    x1, y1 = polar(338, angle)
    x2, y2 = polar(402, angle)
    td.line([x1, y1, x2, y2], fill=(140, 180, 235, 210), width=10)
out = Image.alpha_composite(out, tick)

# Boss eye: cream almond sclera, crimson rim, amber iris, dark slit pupil.
eye = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ed = ImageDraw.Draw(eye)
half_w, half_h = 230, 148
upper = []
lower = []
for i in range(-100, 101):
    t = i / 100.0
    x = cx + t * half_w
    curve = (1 - abs(t) ** 1.7) ** 0.62
    upper.append((x, cy - half_h * curve))
    lower.append((x, cy + half_h * curve))
almond = upper + lower[::-1]
eye_glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(eye_glow).polygon(almond, fill=(255, 96, 104, 190))
eye_glow = eye_glow.filter(ImageFilter.GaussianBlur(34))
out = Image.alpha_composite(out, eye_glow)
ed.polygon(almond, fill=(250, 244, 228, 255))
ed.line(almond + [almond[0]], fill=(248, 86, 96, 255), width=26, joint="curve")

# Iris rings and slit pupil.
ed.ellipse([cx - 108, cy - 108, cx + 108, cy + 108], fill=(214, 88, 32, 255))
ed.ellipse([cx - 92, cy - 92, cx + 92, cy + 92], fill=(255, 154, 40, 255))
ed.ellipse([cx - 70, cy - 70, cx + 70, cy + 70], fill=(255, 205, 92, 255))
ed.ellipse([cx - 30, cy - 112, cx + 30, cy + 112], fill=(18, 16, 28, 255))
ed.ellipse([cx - 46, cy - 76, cx - 8, cy - 24], fill=(255, 255, 255, 200))
out = Image.alpha_composite(out, eye)

# Four phase pips under the eye, first one lit.
pips = Image.new("RGBA", (S, S), (0, 0, 0, 0))
pd = ImageDraw.Draw(pips)
pip_colors = [(255, 209, 102), (95, 212, 255), (95, 212, 255), (95, 212, 255)]
pip_fill = [(255, 209, 102, 255), (36, 70, 108, 255), (36, 70, 108, 255), (36, 70, 108, 255)]
for i in range(4):
    x = cx + (i - 1.5) * 92
    y = 1030
    pd.ellipse([x - 28, y - 28, x + 28, y + 28], fill=pip_fill[i], outline=pip_colors[i] + (255,), width=9)
out = Image.alpha_composite(out, pips)

# Subtle inner border for a finished badge edge.
border = Image.new("RGBA", (S, S), (0, 0, 0, 0))
bd = ImageDraw.Draw(border)
bd.rounded_rectangle([24, 24, S - 24, S - 24], radius=220, outline=(120, 160, 230, 90), width=10)
out = Image.alpha_composite(out, border)

os.makedirs("media", exist_ok=True)
os.makedirs("BossPracticeModded", exist_ok=True)
out.resize((400, 400), Image.LANCZOS).save("media/icon-400.png")
out.resize((80, 80), Image.LANCZOS).save("BossPracticeModded/icon.png")
out.resize((30, 30), Image.LANCZOS).save("BossPracticeModded/icon_small.png")
print("wrote media/icon-400.png, BossPracticeModded/icon.png, BossPracticeModded/icon_small.png")

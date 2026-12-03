#!/usr/bin/env python3
"""Builds Assets/Resources/CardArt/<id>.png (512x768) from the clean
illustrations in tools/card_src and the texts in cards.json."""
import json, os
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont, ImageOps

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "tools/card_src")
OUT = os.path.join(ROOT, "Assets/Resources/CardArt")
S = 2  # supersampling for smooth edges

# kind -> (frame light, frame dark, label)
KINDS = {
    "Unit":     ((92, 190, 255), (36, 92, 190), "БОЕЦ"),
    "Building": ((255, 184, 82), (190, 100, 30), "ЗДАНИЕ"),
    "Spell":    ((206, 130, 255), (108, 52, 176), "ЗАКЛИНАНИЕ"),
}

def font(size):
    for p in ("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", "DejaVuSans-Bold.ttf", "arialbd.ttf"):
        try:
            return ImageFont.truetype(p, size * S)
        except OSError:
            pass
    raise SystemExit("No bold font with Cyrillic found")

def box(*v):
    return tuple(x * S for x in v)

def gradient(size, top, bottom):
    col = Image.new("RGB", (1, size[1]))
    for y in range(size[1]):
        t = y / max(1, size[1] - 1)
        col.putpixel((0, y), tuple(int(a + (b - a) * t) for a, b in zip(top, bottom)))
    return col.resize(size)

def mask(size, rect, radius):
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).rounded_rectangle(rect, radius, fill=255)
    return m

def drop(d, cx, cy, r, fill):
    """Elixir drop: a circle with a pointed top."""
    d.polygon([box(cx, cy - r * 1.45), box(cx - r * 0.86, cy - r * 0.5), box(cx + r * 0.86, cy - r * 0.5)], fill=fill)
    d.ellipse(box(cx - r, cy - r, cx + r, cy + r), fill=fill)

def make(card):
    light, dark, _ = KINDS.get(card.get("kind"), KINDS["Unit"])
    size = box(512, 768)
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    # bevelled frame: dark rim, gold edge, coloured band, inner shadow
    layers = [
        (0,  52, (20, 16, 30),    (20, 16, 30)),
        (8,  46, (255, 232, 150), (170, 112, 36)),
        (20, 38, light,           dark),
        (34, 28, (20, 16, 30),    (20, 16, 30)),
    ]
    for inset, radius, top, bottom in layers:
        m = mask(size, box(inset, inset, 511 - inset, 767 - inset), radius * S)
        img.paste(gradient(size, top, bottom), (0, 0), m)

    art = Image.open(os.path.join(SRC, card["id"] + ".png")).convert("RGB")
    # blurred copy fills the tall window, the sharp picture sits on top almost uncropped
    back = ImageOps.fit(art, box(432, 688), Image.LANCZOS).filter(ImageFilter.GaussianBlur(28 * S))
    k = max(480 / art.width, 560 / art.height) if art.width < art.height else 480 / art.width
    front = art.resize((round(art.width * k) * S, round(art.height * k) * S), Image.LANCZOS)
    feather = Image.new("L", front.size, 255)
    fd = ImageDraw.Draw(feather)
    edge = 90 * S
    for i in range(edge):
        y = front.height - edge + i
        fd.line([(0, y), (front.width, y)], fill=int(255 * (1 - i / edge)))
    back.paste(front, ((back.width - front.width) // 2, 24 * S), feather)
    layer = Image.new("RGB", size)
    layer.paste(back, box(40, 40))
    if art.width / art.height < 0.7:  # picture already drawn for the card shape
        layer.paste(ImageOps.fit(art, box(432, 688), Image.LANCZOS), box(40, 40))
    window = mask(size, box(40, 40, 471, 727), 22 * S)
    img.paste(layer, (0, 0), window)

    # darken the bottom of the art so the name stays readable
    alpha = Image.new("L", size, 0)
    ad = ImageDraw.Draw(alpha)
    for y in range(540 * S, 728 * S):
        ad.line([(0, y), (size[0], y)], fill=int(235 * min(1.0, (y / S - 540) / 130)))
    shade = Image.new("RGBA", size, (10, 8, 20, 255))
    img.paste(shade, (0, 0), ImageChops.multiply(alpha, window))

    d = ImageDraw.Draw(img)
    fs = 56
    while d.textlength(card["displayName"], font=font(fs)) > 400 * S and fs > 24:
        fs -= 2
    d.text(box(256, 676), card["displayName"], font=font(fs), fill="white", anchor="mm",
           stroke_width=5 * S, stroke_fill=(0, 0, 0))
    drop(d, 72, 96, 64, (255, 255, 255))
    drop(d, 72, 96, 55, (205, 52, 214))
    d.text(box(72, 98), str(card["elixirCost"]), font=font(70), fill="white", anchor="mm",
           stroke_width=5 * S, stroke_fill=(60, 0, 70))
    img.resize((512, 768), Image.LANCZOS).save(os.path.join(OUT, card["id"] + ".png"))

if __name__ == "__main__":
    with open(os.path.join(ROOT, "Assets/Resources/Cards/cards.json"), encoding="utf-8-sig") as f:
        for c in json.load(f)["cards"]:
            make(c)
            print("ok", c["id"])

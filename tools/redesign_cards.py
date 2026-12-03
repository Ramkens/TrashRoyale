#!/usr/bin/env python3
"""Builds Assets/Resources/CardArt/<id>.png (512x768) from the clean
illustrations in tools/card_src and the texts in cards.json."""
import json, os
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont, ImageOps

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "tools/card_src")
OUT = os.path.join(ROOT, "Assets/Resources/CardArt")
S = 2  # supersampling for smooth edges
# photos that should fill the card: id -> horizontal point to keep (0 left .. 1 right)
FOCUS = {"pig": 0.3, "totem": 0.5, "knight": 0.5, "pocoyo": 0.5, "amongus": 0.5, "cheems": 0.5, "shrek": 0.5, "gigachad": 0.5, "nyancat": 0.5, "bomber": 0.5, "doge_mage": 0.5, "cannon": 0.5, "tesla": 0.5, "imposter_hut": 0.5}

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
    # thin bevelled frame: dark rim, coloured metal, dark inner line
    for inset, radius, top, bottom in [(0, 56, (22, 18, 32), (22, 18, 32)), (8, 50, light, dark),
                                       (26, 36, (22, 18, 32), (22, 18, 32))]:
        m = mask(size, box(inset, inset, 511 - inset, 767 - inset), radius * S)
        img.paste(gradient(size, top, bottom), (0, 0), m)

    art = Image.open(os.path.join(SRC, card["id"] + ".png")).convert("RGB")
    w, h = 448, 704  # art window: the picture fills the whole card, no captions or shading
    if card["id"] in FOCUS or art.width / art.height < 0.7:
        pic = ImageOps.fit(art, box(w, h), Image.LANCZOS, centering=(FOCUS.get(card["id"], 0.5), 0.5))
    else:
        # square renders: blurred copy behind, sharp picture in the middle
        pic = ImageOps.fit(art, box(w, h), Image.LANCZOS).filter(ImageFilter.GaussianBlur(28 * S))
        k = 520 / art.width
        front = art.resize((520 * S, round(art.height * k) * S), Image.LANCZOS)
        feather = Image.new("L", front.size, 255)
        fd = ImageDraw.Draw(feather)
        edge = 70 * S
        for i in range(edge):
            a = int(255 * i / edge)
            fd.line([(0, i), (front.width, i)], fill=a)
            fd.line([(0, front.height - 1 - i), (front.width, front.height - 1 - i)], fill=a)
        pic.paste(front, ((pic.width - front.width) // 2, (pic.height - front.height) // 2), feather)
    layer = Image.new("RGB", size)
    layer.paste(pic, box(32, 32))
    img.paste(layer, (0, 0), mask(size, box(32, 32, 479, 735), 30 * S))

    d = ImageDraw.Draw(img)
    drop(d, 76, 100, 66, (255, 255, 255))
    drop(d, 76, 100, 57, (205, 52, 214))
    d.text(box(76, 102), str(card["elixirCost"]), font=font(74), fill="white", anchor="mm",
           stroke_width=5 * S, stroke_fill=(60, 0, 70))
    img.resize((512, 768), Image.LANCZOS).save(os.path.join(OUT, card["id"] + ".png"))

if __name__ == "__main__":
    with open(os.path.join(ROOT, "Assets/Resources/Cards/cards.json"), encoding="utf-8-sig") as f:
        for c in json.load(f)["cards"]:
            make(c)
            print("ok", c["id"])

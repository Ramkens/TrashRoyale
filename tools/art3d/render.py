#!/usr/bin/env python3
"""Renders card pictures from the game's 3D models and arena thumbnails from
ArenaTheme colours. Needs: pip install playwright pillow; npm i three@0.146.0
Usage: render.py <folder that contains node_modules>"""
import base64, functools, http.server, io, os, re, sys, threading
from PIL import Image, ImageDraw
from playwright.sync_api import sync_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
NPM = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else ""
MODELS = {"pig": (-55, (84, 150, 96)), "bomber": (0, (128, 82, 44)),
          "doge_mage": (-30, (96, 60, 150)), "imposter_hut": (35, (150, 60, 66))}

class Handler(http.server.SimpleHTTPRequestHandler):
    def translate_path(self, path):
        p = path.split("?")[0].lstrip("/")
        if p.startswith("node_modules/"): return os.path.join(NPM, p)
        if p.startswith("models/"): return os.path.join(ROOT, "Assets/Resources/UnitGltf", p[7:])
        return os.path.join(HERE, p)
    def log_message(self, *a): pass

def png(url): return Image.open(io.BytesIO(base64.b64decode(url.split(",")[1]))).convert("RGBA")

def backdrop(colour, size=(864, 1376)):
    w, h = size
    img = Image.new("RGBA", size)
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / h
        d.line([(0, y), (w, y)], fill=tuple(int(c * (1.35 - t)) for c in colour) + (255,))
    rays = Image.new("RGBA", size)
    r = ImageDraw.Draw(rays)
    for a in range(0, 360, 30):
        r.pieslice([-w, h * 0.45 - 2 * w, 2 * w, h * 0.45 + w], a, a + 13, fill=(255, 255, 255, 18))
    img.alpha_composite(rays)
    return img

def themes():
    src = open(os.path.join(ROOT, "Assets/Scripts/Match/ArenaTheme.cs"), encoding="utf-8").read()
    out = []
    for block in src.split("new ArenaTheme {")[1:]:
        th = {k: [float(x) for x in re.findall(r"([\d.]+)f", v)]
              for k, v in re.findall(r"(\w+) = new Color\(([^)]*)\)", block)}
        out.append((re.search(r'ThumbnailKey = "(\w+)"', block).group(1), th))
    return out

def main():
    server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    with sync_playwright() as p:
        browser = p.chromium.launch(args=["--use-gl=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"])
        page = browser.new_page()
        page.on("pageerror", lambda e: print("page error:", e))
        page.goto(f"http://127.0.0.1:{server.server_port}/page.html")
        page.wait_for_function("window.ready", timeout=60000)
        for name, (yaw, colour) in MODELS.items():
            img = backdrop(colour)
            img.alpha_composite(png(page.evaluate("([n,y])=>window.model(n,y)", [name, yaw])))
            img.convert("RGB").save(os.path.join(ROOT, "tools/card_src", name + ".png"))
            print("card", name)
        for i, (key, th) in enumerate(themes()):
            png(page.evaluate("([i,t])=>window.arena(i,t)", [i, th])).convert("RGB").save(
                os.path.join(ROOT, "Assets/Resources/ArenaThumbs", key + ".png"))
            print("arena", key)
        browser.close()
    server.shutdown()

if __name__ == "__main__":
    main()

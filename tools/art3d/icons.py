#!/usr/bin/env python3
"""Card pictures and menu icons from the hand-drawn game-icons.net set (CC BY 3.0).
Usage: icons.py <folder that contains node_modules>"""
import base64, io, json, os, sys
from PIL import Image
from playwright.sync_api import sync_playwright
from render import backdrop

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ICONS = json.load(open(os.path.join(sys.argv[1], "node_modules/@iconify-json/game-icons/icons.json")))["icons"]
# card id -> (icon, background, light colour, dark colour)
CARDS = {
    "cannon": ("cannon", (80, 96, 122), "#f4f6ff", "#8d97b5"),
    "tesla": ("tesla-coil", (48, 60, 130), "#d8f6ff", "#36b6ff"),
    "totem": ("totem-head", (40, 110, 74), "#fff0b8", "#d08a2c"),
    "fireball": ("burning-meteor", (140, 46, 30), "#fff27a", "#ff6a00"),
    "shawarma_poison": ("poison-cloud", (60, 70, 40), "#e6ff8a", "#46b520"),
    "freeze_spell": ("snowflake-1", (30, 84, 150), "#ffffff", "#7fd4ff"),
    "lightning_spell": ("lightning-storm", (58, 46, 110), "#fffbd0", "#ffc400"),
    "rage_spell": ("enrage", (120, 30, 60), "#ffd0d0", "#ff3355"),
}
TABS = {  # menu tab -> (icon, light, dark)
    "tab_rewards": ("laurels-trophy", "#fff3a6", "#f2a30f"),
    "tab_cards": ("card-pick", "#d9f0ff", "#3d9bff"),
    "tab_battle": ("crossed-swords", "#ffffff", "#ff8a3d"),
    "tab_arenas": ("castle", "#f0e9dc", "#b48a5a"),
    "tab_profile": ("knight-banner", "#e9d5ff", "#a45cff"),
}

def svg(name, light, dark, size):
    body = ICONS[name]["body"].replace("currentColor", "url(#g)")
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{size}" height="{size}" viewBox="-24 -24 560 560">'
            f'<defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="512" gradientUnits="userSpaceOnUse">'
            f'<stop offset="0" stop-color="{light}"/><stop offset="1" stop-color="{dark}"/></linearGradient></defs>'
            f'<g stroke="#12101c" stroke-width="34" stroke-linejoin="round" fill="#12101c" transform="translate(0 12)">'
            f'{ICONS[name]["body"].replace("currentColor", "#12101c")}</g>{body}</svg>')

with sync_playwright() as p:
    browser = p.chromium.launch()
    page = browser.new_page()
    def raster(markup, size):
        page.set_viewport_size({"width": size, "height": size})
        page.set_content(f'<body style="margin:0">{markup}</body>')
        return Image.open(io.BytesIO(page.screenshot(omit_background=True))).convert("RGBA")
    for card, (icon, bg, light, dark) in CARDS.items():
        img = backdrop(bg)
        img.alpha_composite(raster(svg(icon, light, dark, 780), 780), (42, 230))
        img.convert("RGB").save(os.path.join(ROOT, "tools/card_src", card + ".png"))
        print("card", card)
    for name, (icon, light, dark) in TABS.items():
        raster(svg(icon, light, dark, 256), 256).save(os.path.join(ROOT, "Assets/Resources/Icons", name + ".png"))
        print("icon", name)
    browser.close()

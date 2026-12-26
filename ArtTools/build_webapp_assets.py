r"""
Convert all BotHome2.0 HD pixel scenes, sky cutouts, blinks, portraits, FX & full-bleed cozy wallpaper
into ultra-compact, retina-crisp WebP assets for the Pure Web App (WebApp/assets).
"""
import os
from PIL import Image

PROJ_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PIXEL_DIR = os.path.join(PROJ_ROOT, "Assets", "PixelArt")
OUT_ROOT = os.path.join(PROJ_ROOT, "WebApp", "assets")

SCENES_OUT = os.path.join(OUT_ROOT, "scenes")
BLINKS_OUT = os.path.join(OUT_ROOT, "blinks")
FX_OUT = os.path.join(OUT_ROOT, "fx")
for d in (SCENES_OUT, BLINKS_OUT, FX_OUT):
    os.makedirs(d, exist_ok=True)

total_in = 0
total_out = 0

# 1. All 960x720 Scenes & Skies & Portraits -> high-quality WebP (preserves exact RGBA window holes!)
scenes_dir = os.path.join(PIXEL_DIR, "Scenes")
for fn in sorted(os.listdir(scenes_dir)):
    if not fn.endswith(".png"):
        continue
    src = os.path.join(scenes_dir, fn)
    dst = os.path.join(SCENES_OUT, fn[:-4] + ".webp")
    total_in += os.path.getsize(src)
    im = Image.open(src).convert("RGBA")
    # quality=88 + exact=True preserves pixel art crispness and clean alpha cutout edges at ~1/15th size!
    im.save(dst, "WEBP", quality=88, method=6, exact=True)
    total_out += os.path.getsize(dst)

# 2. All Blink overlays -> lossless WebP (tiny ~0.5-1 KB, pixel-locked!)
blinks_dir = os.path.join(PIXEL_DIR, "Blinks")
for fn in sorted(os.listdir(blinks_dir)):
    if not fn.endswith(".png"):
        continue
    src = os.path.join(blinks_dir, fn)
    dst = os.path.join(BLINKS_OUT, fn[:-4] + ".webp")
    total_in += os.path.getsize(src)
    im = Image.open(src).convert("RGBA")
    im.save(dst, "WEBP", lossless=True, quality=100, method=6)
    total_out += os.path.getsize(dst)

# 3. FX sprites -> lossless WebP
fx_files = [
    ("pixel_plane.png", "plane.webp"),
    ("pixel_heart.png", "heart.webp"),
    ("pixel_heart_bubble.png", "heart_bubble.webp"),
    ("FX/fx_cloud.png", "cloud.webp"),
    ("FX/fx_glow_soft.png", "glow.webp"),
    ("FX/fx_heart_gold.png", "heart_gold.webp"),
    ("FX/fx_mote.png", "mote.webp"),
    ("FX/fx_sparkle_0.png", "sparkle.webp"),
    ("FX/fx_steam.png", "steam.webp"),
    ("FX/fx_zzz.png", "zzz.webp"),
]
for rel, out_name in fx_files:
    src = os.path.join(PIXEL_DIR, rel)
    if not os.path.exists(src):
        continue
    dst = os.path.join(FX_OUT, out_name)
    total_in += os.path.getsize(src)
    im = Image.open(src).convert("RGBA")
    im.save(dst, "WEBP", lossless=True, quality=100, method=6)
    total_out += os.path.getsize(dst)

# 4. Convert cozy full-bleed 9:16 wallpaper to crisp mobile WebP (900x1600, ~100 KB!)
wall_src = r"C:\Users\gaobowen01\.gemini\antigravity\brain\adbc5ae4-f00f-4b07-9c63-45bad99d74df\bg_cozy_wall_1798272992996.jpg"
if os.path.exists(wall_src):
    wim = Image.open(wall_src).convert("RGB")
    wim.thumbnail((1080, 1920), Image.Resampling.LANCZOS)
    wall_dst = os.path.join(OUT_ROOT, "bg_cozy_wall.webp")
    wim.save(wall_dst, "WEBP", quality=86, method=6)
    print(f"Saved cozy wallpaper: {wall_dst} ({os.path.getsize(wall_dst)/1024:.1f} KB)")

# 5. Copy app icon cleanly
icon_src = os.path.join(PROJ_ROOT, "Assets", "WebGLTemplates", "iPhonePWA", "icon.png")
if os.path.exists(icon_src):
    Image.open(icon_src).save(os.path.join(PROJ_ROOT, "WebApp", "icon.png"))

print(f"Converted WebApp assets: {total_in/1024/1024:.2f} MB PNG -> {total_out/1024/1024:.2f} MB WebP ({100*(1-total_out/total_in):.1f}% smaller!)")
for sub, d in [("scenes", SCENES_OUT), ("blinks", BLINKS_OUT), ("fx", FX_OUT)]:
    cnt = len(os.listdir(d))
    kb = sum(os.path.getsize(os.path.join(d, f)) for f in os.listdir(d)) / 1024
    print(f"  {sub}: {cnt} files, {kb:.1f} KB")

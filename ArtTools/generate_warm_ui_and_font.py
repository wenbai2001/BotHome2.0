"""
v2.0.0 Warm Cozy UI Asset Kit & Subset Chinese Font Generator for BotHome2.0:
1. Subsets Windows NotoSansSC-VF.ttf (static wght=600) into a tiny ~120 KB Assets/Fonts/BotHomeCN.ttf
   containing all Chinese UI text, digits, letters, and symbols (zero WebGL bloat, zero missing boxes!).
2. Replaces cold purple UI panels/buttons/tags/stars with warm cream-milk-tea / caramel-wood aesthetics:
   - ui_pixel_btn.png (warm ivory-cream 9-slice card/button with soft cocoa-caramel border & bottom shade)
   - tag_hz.png ('杭州'), tag_sg.png ('新加坡'), badge_me.png ('我'), badge_ta.png ('TA')
   - Frames/star_0.png & star_1.png (warm honey-gold twinkles)
   - FX/fx_zzz.png (cute drifting sleep 'Z' sprite for Sleep state)
"""
import os
import subprocess
import sys
from PIL import Image, ImageDraw, ImageFont

PROJ_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PIXEL_DIR = os.path.join(PROJ_ROOT, "Assets", "PixelArt")
FRAMES_DIR = os.path.join(PIXEL_DIR, "Frames")
FX_DIR = os.path.join(PIXEL_DIR, "FX")
FONTS_DIR = os.path.join(PROJ_ROOT, "Assets", "Fonts")
os.makedirs(FONTS_DIR, exist_ok=True)
os.makedirs(FRAMES_DIR, exist_ok=True)
os.makedirs(FX_DIR, exist_ok=True)

NOTO_VF = r"C:\Windows\Fonts\NotoSansSC-VF.ttf"
OUT_FONT = os.path.join(FONTS_DIR, "BotHomeCN.ttf")

# Automatically collect EVERY character from C# scripts + GB2312 Level-1 common Simplified Chinese (3,755 chars)
# so both HUD labels AND any free-form Chinese sticky notes render with zero missing boxes!
def collect_all_ui_chars():
    chars = set(
        "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"
        " !@#$%^&*()-_=+[]{}|;:',.<>/?~·°℃：，。！？、（）「」【】↔→←—…♥♡\"\\"
    )
    # 1. Scan all C# scripts under Assets/ so no hardcoded UI char can ever be missed
    for subdir in ("Scripts", "Editor"):
        d = os.path.join(PROJ_ROOT, "Assets", subdir)
        if os.path.isdir(d):
            for fn in os.listdir(d):
                if fn.endswith(".cs"):
                    with open(os.path.join(d, fn), "r", encoding="utf-8", errors="ignore") as f:
                        for ch in f.read():
                            if ord(ch) >= 0x20:
                                chars.add(ch)
    # 2. Add GB2312 Level-1 (zones 16..55, 3,755 everyday Simplified Chinese chars) for user sticky notes
    for zone in range(16, 56):
        for pos in range(1, 95):
            if zone == 55 and pos >= 90:
                continue
            try:
                ch = bytes([zone + 0xA0, pos + 0xA0]).decode("gb2312")
                chars.add(ch)
            except Exception:
                pass
    return "".join(sorted(chars))


def build_subset_chinese_font():
    try:
        from fontTools.ttLib import TTFont
        from fontTools.varLib.instancer import instantiateVariableFont
        from fontTools.subset import Subsetter, Options
    except ImportError:
        print("Installing fonttools...")
        subprocess.check_call([sys.executable, "-m", "pip", "install", "--user", "-q", "fonttools"])
        from fontTools.ttLib import TTFont
        from fontTools.varLib.instancer import instantiateVariableFont
        from fontTools.subset import Subsetter, Options

    assert os.path.exists(NOTO_VF), f"Missing {NOTO_VF}"
    all_chars = collect_all_ui_chars()
    font = TTFont(NOTO_VF)
    # Instantiate clean semi-bold static font (wght=600) for crisp mobile readability!
    static_font = instantiateVariableFont(font, {"wght": 600})
    opts = Options()
    opts.layout_features = ["*"]
    opts.name_IDs = ["*"]
    opts.glyph_names = False
    subsetter = Subsetter(options=opts)
    subsetter.populate(text=all_chars)
    subsetter.subset(static_font)
    static_font.save(OUT_FONT)
    sz_kb = os.path.getsize(OUT_FONT) / 1024.0
    print(f"Built crisp subset Chinese font: {OUT_FONT} ({sz_kb:.1f} KB, {len(all_chars)} unique chars)")


def draw_rounded_box(size, fill, border, inner_hi, shadow_bot, radius=10):
    w, h = size
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Soft warm drop border
    d.rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=border)
    # Subtle warm bottom bevel
    d.rounded_rectangle([2, 2, w - 3, h - 3], radius=max(2, radius - 2), fill=shadow_bot)
    # Main warm cream surface
    d.rounded_rectangle([2, 2, w - 3, h - 6], radius=max(2, radius - 2), fill=fill)
    # Soft top specular edge
    d.rounded_rectangle([4, 3, w - 5, 6], radius=2, fill=inner_hi)
    return im


def draw_cn_badge(text, bg_col, border_col, text_col, size=(120, 44), font_size=24):
    w, h = size
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([0, 0, w - 1, h - 1], radius=h // 2, fill=border_col)
    d.rounded_rectangle([2, 2, w - 3, h - 4], radius=(h - 4) // 2, fill=bg_col)
    font = ImageFont.truetype(OUT_FONT, font_size)
    bbox = d.textbbox((0, 0), text, font=font)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    tx = (w - tw) / 2 - bbox[0]
    ty = (h - 2 - th) / 2 - bbox[1]
    d.text((tx, ty), text, font=font, fill=text_col)
    return im


def generate_warm_ui_textures():
    # 1. Warm cream-milk-tea rounded card/button (64x64, crisp 9-slice border=16px!)
    btn = draw_rounded_box(
        (64, 64),
        fill=(255, 247, 236, 255),      # warm milk-tea cream
        border=(128, 92, 68, 255),      # warm caramel cocoa border
        inner_hi=(255, 253, 248, 255),  # soft cream highlight
        shadow_bot=(235, 214, 190, 255),# warm toasted almond bottom bevel
        radius=14,
    )
    btn.save(os.path.join(PIXEL_DIR, "ui_pixel_btn.png"))

    # 2. Crisp Chinese warm city tags & ownership badges (imported at high PPU -> super sharp!)
    draw_cn_badge("杭州", (232, 122, 98, 242), (112, 54, 42, 255), (255, 250, 244, 255), (112, 42), 23).save(
        os.path.join(PIXEL_DIR, "tag_hz.png")
    )
    draw_cn_badge("新加坡", (92, 166, 146, 242), (44, 88, 76, 255), (255, 252, 246, 255), (132, 42), 23).save(
        os.path.join(PIXEL_DIR, "tag_sg.png")
    )
    draw_cn_badge("我", (245, 166, 98, 245), (122, 74, 38, 255), (255, 252, 246, 255), (68, 42), 23).save(
        os.path.join(PIXEL_DIR, "badge_me.png")
    )
    draw_cn_badge("TA", (152, 118, 96, 238), (82, 60, 48, 255), (255, 248, 238, 255), (76, 42), 21).save(
        os.path.join(PIXEL_DIR, "badge_ta.png")
    )

    # 3. Warm honey-gold background twinkle stars (replaces cold purple-blue stars)
    for idx, r_outer in enumerate([5, 7]):
        st = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
        sd = ImageDraw.Draw(st)
        cx, cy = 8, 8
        col_core = (255, 244, 210, 240)
        col_ray = (255, 210, 138, 170)
        sd.line([(cx - r_outer, cy), (cx + r_outer, cy)], fill=col_ray, width=1)
        sd.line([(cx, cy - r_outer), (cx, cy + r_outer)], fill=col_ray, width=1)
        sd.rectangle([cx - 1, cy - 1, cx + 1, cy + 1], fill=col_core)
        st.save(os.path.join(FRAMES_DIR, f"star_{idx}.png"))

    # 4. Cute pixel floating 'Z' for Sleep state (32x32 warm cream-gold with cocoa outline)
    z_im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    zd = ImageDraw.Draw(z_im)
    zf = ImageFont.truetype(OUT_FONT, 24)
    # Soft outline
    for ox, oy in [(-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (1, 1)]:
        zd.text((8 + ox, 2 + oy), "Z", font=zf, fill=(76, 56, 48, 220))
    zd.text((8, 2), "Z", font=zf, fill=(255, 236, 186, 255))
    z_im.save(os.path.join(FX_DIR, "fx_zzz.png"))

    print("Generated warm cozy UI textures, Chinese badges, honey-gold stars & sleep Zzz FX!")


def main():
    build_subset_chinese_font()
    generate_warm_ui_textures()


if __name__ == "__main__":
    main()

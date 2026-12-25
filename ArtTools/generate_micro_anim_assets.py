"""
v1.0.0 Delicate 2D Micro-Animation Asset Generator for DualCityHome:
1. Pixel-locked eye-blink overlay patches (Lit + Dark) for all 11 base scenes — strictly covers
   ONLY the eye ellipse with skin-matched vertical shading & crisp eyelash curve (zero eyebrow/hair distortion!).
2. Ambient living-room FX sprites: soft radial glow (screen/phone/lamp pulse), coffee steam wisp,
   floating light mote, exterior drifting window cloud, and golden 13:14 celebration heart.
3. Crisp 32x32 pixel dock icons: icon_daily.png & icon_alarm.png.
"""
import json
import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

PROJ_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCENES_DIR = os.path.join(PROJ_ROOT, "Assets", "PixelArt", "Scenes")
BLINKS_DIR = os.path.join(PROJ_ROOT, "Assets", "PixelArt", "Blinks")
FX_DIR = os.path.join(PROJ_ROOT, "Assets", "PixelArt", "FX")
PIXEL_DIR = os.path.join(PROJ_ROOT, "Assets", "PixelArt")
QA_BLINK = os.path.join(PROJ_ROOT, "ArtTools", "preview_v10_blinks_qa.png")

os.makedirs(BLINKS_DIR, exist_ok=True)
os.makedirs(FX_DIR, exist_ok=True)

# Verified exact eye bounding boxes at 960x720 from _tmp_eye_grid.png
# Format: key -> (is_female, [(x0, y0, x1, y1), ...])
EYE_SPECS = {
    "hz_home_idle":      (False, [(611, 236, 631, 248), (648, 236, 668, 248)]),
    "hz_home_bed":       (False, [(136, 376, 155, 388), (167, 376, 177, 387)]),
    "hz_home_pc":        (False, [(585, 305, 595, 315)]),
    "hz_office_work":    (False, [(642, 254, 656, 269), (672, 250, 703, 268)]),
    "hz_office_gym":     (False, [(460, 225, 483, 238), (497, 227, 517, 239)]),
    "hz_outdoor":        (False, [(571, 213, 584, 228), (599, 211, 624, 228)]),
    "sg_home_idle":      (True,  [(323, 224, 338, 237), (349, 225, 364, 238)]),
    "sg_home_bed":       (True,  [(824, 354, 838, 366), (846, 354, 862, 366)]),
    "sg_school_work":    (True,  [(543, 258, 567, 282), (591, 255, 629, 279)]),
    "sg_outdoor_park":   (True,  [(452, 272, 486, 293), (505, 274, 529, 294)]),
    "sg_outdoor_street": (True,  [(618, 385, 642, 401), (656, 386, 677, 401)]),
}


def sample_skin_and_lash(rgb_arr, x0, y0, x1, y1):
    """Sample exact warm cheek skin right below the eye & dark eyelash color inside the eye."""
    h, w, _ = rgb_arr.shape
    below = rgb_arr[min(h - 1, y1 + 2):min(h, y1 + 6), max(0, x0 + 2):min(w, x1 - 1)]
    if below.size == 0:
        skin = np.array([220, 178, 150], dtype=np.float32)
    else:
        flat = below.reshape(-1, 3).astype(np.float32)
        lum = 0.299 * flat[:, 0] + 0.587 * flat[:, 1] + 0.114 * flat[:, 2]
        # Exclude stray dark hair pixels if any; take brighter skin quartile
        hi = flat[lum >= np.percentile(lum, 35)]
        skin = np.median(hi if len(hi) else flat, axis=0)

    inside = rgb_arr[y0:y1 + 1, x0:x1 + 1].reshape(-1, 3).astype(np.float32)
    ilum = 0.299 * inside[:, 0] + 0.587 * inside[:, 1] + 0.114 * inside[:, 2]
    darks = inside[ilum <= np.percentile(ilum, 18)]
    lash = np.median(darks if len(darks) else inside, axis=0) * 0.88
    return skin, np.clip(lash, 10, 95)


def make_blink_patch(scene_path, is_female, boxes):
    im_rgba = Image.open(scene_path).convert("RGBA")
    arr_rgba = np.array(im_rgba)
    arr = arr_rgba[:, :, :3]

    bx0 = min(b[0] for b in boxes) - 6
    by0 = min(b[1] for b in boxes) - 6
    bx1 = max(b[2] for b in boxes) + 6
    by1 = max(b[3] for b in boxes) + 6
    if (bx1 - bx0) % 2 != 0:
        bx1 += 1
    if (by1 - by0) % 2 != 0:
        by1 += 1

    pw, ph = bx1 - bx0, by1 - by0
    src_alpha = arr_rgba[by0:by1, bx0:bx1, 3] > 128
    patch = Image.new("RGBA", (pw, ph), (0, 0, 0, 0))
    p_arr = np.array(patch, dtype=np.float32)

    for (x0, y0, x1, y1) in boxes:
        skin, lash = sample_skin_and_lash(arr, x0, y0, x1, y1)
        upper_lid = skin * np.array([0.96, 0.92, 0.90], dtype=np.float32)
        crease = skin * np.array([0.87, 0.81, 0.79], dtype=np.float32)

        lx0, ly0, lx1, ly1 = x0 - bx0, y0 - by0, x1 - bx0, y1 - by0
        ecx = (lx0 + lx1) * 0.5
        ecy = (ly0 + ly1) * 0.5
        erx = max(3.6, (lx1 - lx0) * 0.5 + 0.6)
        ery = max(3.4, (ly1 - ly0) * 0.5 + 0.8)

        yy, xx = np.mgrid[0:ph, 0:pw]
        dist = np.sqrt(((xx - ecx) / erx) ** 2 + ((yy - ecy) / ery) ** 2)
        alpha = np.clip((1.04 - dist) / 0.28, 0.0, 1.0) * src_alpha.astype(np.float32)
        v_grad = np.clip((yy - ly0) / max(1.0, (ly1 - ly0)), 0.0, 1.0)

        for c in range(3):
            lid_col = upper_lid[c] * (1.0 - v_grad) + skin[c] * v_grad
            p_arr[:, :, c] = np.where(alpha > p_arr[:, :, 3] / 255.0, lid_col, p_arr[:, :, c])
        p_arr[:, :, 3] = np.maximum(p_arr[:, :, 3], alpha * 255.0)

        lash_img = Image.new("RGBA", (pw, ph), (0, 0, 0, 0))
        ld = ImageDraw.Draw(lash_img)
        eye_w = lx1 - lx0
        eye_h = ly1 - ly0
        curve_pts = []
        fold_pts = []
        steps = max(8, eye_w)
        lash_y_base = ly0 + eye_h * (0.58 if is_female else 0.55)
        dip = max(1.1, eye_h * (0.20 if is_female else 0.12))
        for i in range(steps + 1):
            t = i / steps
            px = lx0 + 1.0 + t * max(2.0, eye_w - 2.0)
            arc = math.sin(t * math.pi)
            py = lash_y_base + dip * arc
            curve_pts.append((px, py))
            fold_pts.append((px, ly0 + eye_h * 0.25 - 0.5 * arc))

        crease_rgba = (int(crease[0]), int(crease[1]), int(crease[2]), 115)
        lash_rgba = (int(lash[0]), int(lash[1]), int(lash[2]), 245)
        ld.line(fold_pts, fill=crease_rgba, width=1)
        thick = 2 if eye_w >= 16 else 1
        ld.line(curve_pts, fill=lash_rgba, width=thick)
        if is_female and eye_w >= 15:
            ex, ey = curve_pts[-1]
            ld.line([(ex, ey), (ex + 1.6, ey - 1.0)], fill=lash_rgba, width=1)

        # Clip lash strictly to opaque face pixels (never protrude into transparent window!)
        l_arr = np.array(lash_img)
        l_arr[~src_alpha, 3] = 0
        base_im = Image.fromarray(np.clip(p_arr, 0, 255).astype(np.uint8), mode="RGBA")
        base_im.alpha_composite(Image.fromarray(l_arr, mode="RGBA"))
        p_arr = np.array(base_im, dtype=np.float32)

    out_im = Image.fromarray(np.clip(p_arr, 0, 255).astype(np.uint8), mode="RGBA")
    cx_norm = ((bx0 + bx1) * 0.5) / 960.0
    cy_norm = ((by0 + by1) * 0.5) / 720.0
    return out_im, (bx0, by0), (round(cx_norm, 5), round(cy_norm, 5))


def generate_ambient_fx_and_icons():
    # 1. Soft radial glow (64x64) for monitor, smartphone & warm lamp breathing pulse
    g = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    yy, xx = np.mgrid[0:64, 0:64]
    r = np.sqrt(((xx - 31.5) / 31.5) ** 2 + ((yy - 31.5) / 31.5) ** 2)
    a = np.clip(1.0 - r, 0.0, 1.0) ** 2.2
    arr = np.zeros((64, 64, 4), dtype=np.uint8)
    arr[:, :, 0] = 255
    arr[:, :, 1] = 255
    arr[:, :, 2] = 255
    arr[:, :, 3] = (a * 255).astype(np.uint8)
    Image.fromarray(arr, mode="RGBA").save(os.path.join(FX_DIR, "fx_glow_soft.png"))

    # 2. Delicate curling pixel coffee steam wisp (32x32)
    st = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    sd = ImageDraw.Draw(st)
    pts = [(16, 29), (14, 24), (17, 19), (19, 14), (15, 9), (14, 4)]
    sd.line(pts, fill=(255, 250, 244, 175), width=2)
    st = st.filter(ImageFilter.GaussianBlur(radius=0.8))
    st.save(os.path.join(FX_DIR, "fx_steam.png"))

    # 3. Soft golden floating dust mote / firefly (16x16)
    mt = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    yy, xx = np.mgrid[0:16, 0:16]
    r = np.sqrt(((xx - 7.5) / 7.5) ** 2 + ((yy - 7.5) / 7.5) ** 2)
    a = np.clip(1.0 - r, 0.0, 1.0) ** 1.8
    marr = np.zeros((16, 16, 4), dtype=np.uint8)
    marr[:, :, 0] = 255
    marr[:, :, 1] = 242
    marr[:, :, 2] = 200
    marr[:, :, 3] = (a * 255).astype(np.uint8)
    Image.fromarray(marr, mode="RGBA").save(os.path.join(FX_DIR, "fx_mote.png"))

    # 4. Soft exterior drifting window cloud (96x32)
    cl = Image.new("RGBA", (96, 32), (0, 0, 0, 0))
    cd = ImageDraw.Draw(cl)
    cd.ellipse([8, 13, 42, 27], fill=(242, 248, 255, 135))
    cd.ellipse([26, 6, 66, 27], fill=(248, 252, 255, 155))
    cd.ellipse([52, 12, 88, 27], fill=(240, 246, 255, 130))
    cl = cl.filter(ImageFilter.GaussianBlur(radius=2.2))
    cl.save(os.path.join(FX_DIR, "fx_cloud.png"))

    # 5. Gleaming Golden 13:14 Pixel Heart (16x16)
    gh = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    shape = [
        "................",
        "..OOOO....OOOO..",
        ".OYYYYO..OYYYYO.",
        "OYWWWWYOOYYYYYYO",
        "OYWWYYYYYYYYYYGO",
        "OYYYYYYYYYYYYGGO",
        "OYYYYYYYYYYYGGGO",
        ".OYYYYYYYYYGGGO.",
        "..OYYYYYYYGGGO..",
        "...OYYYYYGGGO...",
        "....OYYYGGGO....",
        ".....OYGGGO.....",
        "......OGGO......",
        ".......OO.......",
        "................",
        "................",
    ]
    pal = {
        "O": (132, 76, 18, 255),
        "Y": (255, 214, 88, 255),
        "W": (255, 252, 224, 255),
        "G": (240, 158, 44, 255),
    }
    for y, row in enumerate(shape):
        for x, ch in enumerate(row):
            if ch in pal:
                gh.putpixel((x, y), pal[ch])
    gh.save(os.path.join(FX_DIR, "fx_heart_gold.png"))

    # 6. Crisp 32x32 Dock Icon: icon_daily.png (Love envelope with little heart seal)
    ic_d = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    dd = ImageDraw.Draw(ic_d)
    dd.rectangle([3, 7, 28, 25], fill=(255, 244, 232, 255), outline=(44, 30, 62, 255), width=2)
    dd.line([(5, 9), (16, 18), (26, 9)], fill=(190, 152, 138, 255), width=2)
    dd.line([(5, 23), (12, 16)], fill=(214, 182, 168, 255), width=1)
    dd.line([(26, 23), (19, 16)], fill=(214, 182, 168, 255), width=1)
    # Cute pink pixel heart seal in center
    dd.polygon([(16, 21), (12, 17), (12, 15), (14, 14), (16, 16), (18, 14), (20, 15), (20, 17)], fill=(255, 102, 138, 255))
    ic_d.save(os.path.join(PIXEL_DIR, "icon_daily.png"))

    # 7. Crisp 32x32 Dock Icon: icon_alarm.png (Cute pixel twin-bell alarm clock)
    ic_a = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    ad = ImageDraw.Draw(ic_a)
    # Twin bells
    ad.ellipse([4, 4, 12, 12], fill=(255, 198, 92, 255), outline=(44, 30, 62, 255), width=2)
    ad.ellipse([19, 4, 27, 12], fill=(255, 198, 92, 255), outline=(44, 30, 62, 255), width=2)
    # Feet
    ad.line([(9, 25), (6, 29)], fill=(44, 30, 62, 255), width=2)
    ad.line([(22, 25), (25, 29)], fill=(44, 30, 62, 255), width=2)
    # Clock body & face
    ad.ellipse([5, 7, 26, 28], fill=(255, 122, 136, 255), outline=(44, 30, 62, 255), width=2)
    ad.ellipse([8, 10, 23, 25], fill=(255, 248, 238, 255), outline=(170, 82, 102, 255), width=1)
    # Hands set to ~1:14!
    ad.line([(16, 18), (16, 12)], fill=(44, 30, 62, 255), width=2)
    ad.line([(16, 18), (21, 18)], fill=(224, 72, 98, 255), width=2)
    ic_a.save(os.path.join(PIXEL_DIR, "icon_alarm.png"))


def main():
    meta = {}
    qa_tiles = []

    for key, (is_female, boxes) in EYE_SPECS.items():
        lit_src = os.path.join(SCENES_DIR, f"{key}.png")
        dark_src = os.path.join(SCENES_DIR, f"{key}_dark.png")
        patch_lit, (bx0, by0), norm_pos = make_blink_patch(lit_src, is_female, boxes)
        patch_dark, _, _ = make_blink_patch(dark_src, is_female, boxes)

        patch_lit.save(os.path.join(BLINKS_DIR, f"blink_{key}.png"), optimize=True)
        patch_dark.save(os.path.join(BLINKS_DIR, f"blink_{key}_dark.png"), optimize=True)
        meta[key] = {"u": norm_pos[0], "v": norm_pos[1], "w": patch_lit.width, "h": patch_lit.height}

        # Composite onto original face for zoomed QA verification
        face_im = Image.open(lit_src).convert("RGBA")
        face_im.alpha_composite(patch_lit, (bx0, by0))
        cx = int(norm_pos[0] * 960)
        cy = int(norm_pos[1] * 720)
        crop = face_im.crop((max(0, cx - 64), max(0, cy - 48), min(960, cx + 64), min(720, cy + 48)))
        qa_tiles.append((key, crop.resize((256, 192), Image.NEAREST)))

    # Save blink QA grid
    cols = 4
    rows = (len(qa_tiles) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * 264 + 8, rows * 214 + 8), (22, 18, 36, 255))
    sd = ImageDraw.Draw(sheet)
    for idx, (key, tile) in enumerate(qa_tiles):
        r, c = divmod(idx, cols)
        px = 8 + c * 264
        py = 8 + r * 214
        sd.text((px + 4, py + 2), key, fill=(255, 232, 200, 255))
        sheet.alpha_composite(tile, (px, py + 18))
    sheet.save(QA_BLINK)

    generate_ambient_fx_and_icons()

    old_grid = os.path.join(PROJ_ROOT, "ArtTools", "_tmp_eye_grid.png")
    if os.path.exists(old_grid):
        os.remove(old_grid)

    print("BLINK_COORDS_JSON=" + json.dumps(meta))
    print("Saved 22 blink patches + 5 ambient FX + 2 dock icons + QA:", QA_BLINK)


if __name__ == "__main__":
    main()

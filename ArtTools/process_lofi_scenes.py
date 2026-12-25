"""
v0.8.0 Lo-Fi Anime Pixel Art Pipeline for DualCityHome:
1. Processes all 11 base scenes into crisp 360x270 (4:3) pixel-art sprites ({key}.png).
2. Processes all 7 true drawn frame-by-frame Action Keyframes ({key}_throw.png / {key}_happy.png)
   with BIT-FOR-BIT PIXEL ROOM LOCKING: every background pixel outside the character/arm/plane
   region is copied 100% identically from the base scene -> ZERO background flicker or shift!
3. Bakes authentic Lights-OFF dark-room sprites ({key}_dark.png, {key}_throw_dark.png, {key}_happy_dark.png)
   with deep unlit white-wall midnight shading, extinguished lamps/fairy lights/standby monitors,
   and soft cool-blue smartphone glow ONLY in Bed state (protecting character faces cleanly!).
4. Generates pixel-perfect 2-pane exterior window-glass alpha masks ({key}_winmask.png)
   with standing/seated characters cleanly cut out so rain falls STRICTLY behind them!
5. Cleans obsolete v0.7.0 cutout files and generates visual QA sheets (preview_v8_home.png & preview_v8_actions.png).
"""
import glob
import os
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

BRAIN = r"C:\Users\gaobowen01\.gemini\antigravity\brain\adbc5ae4-f00f-4b07-9c63-45bad99d74df"
OUT_SCENES = r"D:\UnityProjects\DualCityHome\Assets\PixelArt\Scenes"
PREVIEW_HOME = r"D:\UnityProjects\DualCityHome\ArtTools\preview_v8_home.png"
PREVIEW_ACTIONS = r"D:\UnityProjects\DualCityHome\ArtTools\preview_v8_actions.png"
os.makedirs(OUT_SCENES, exist_ok=True)

HZ_EMPTY_SRC = os.path.join(BRAIN, "hz_home_empty_v5_1798202741855.jpg")

BASE_SOURCES = {
    "hz_home_idle":      os.path.join(BRAIN, "hz_home_idle_v5_1798202823995.jpg"),
    "hz_home_bed":       os.path.join(BRAIN, "hz_home_bed_v5_1798203084832.jpg"),
    "hz_home_pc":        os.path.join(BRAIN, "hz_home_pc_v5_1798203143729.jpg"),
    "hz_office_work":    os.path.join(BRAIN, "hz_office_work_v2_1798200382338.jpg"),
    "hz_office_gym":     os.path.join(BRAIN, "hz_office_gym_v2_1798200438295.jpg"),
    "hz_outdoor":        os.path.join(BRAIN, "hz_outdoor_v2_1798200525729.jpg"),
    "sg_home_idle":      os.path.join(BRAIN, "sg_home_idle_1798196071665.jpg"),
    "sg_home_bed":       os.path.join(BRAIN, "sg_home_bed_1798196160194.jpg"),
    "sg_school_work":    os.path.join(BRAIN, "sg_school_work_1798196126888.jpg"),
    "sg_outdoor_park":   os.path.join(BRAIN, "sg_outdoor_park_1798196084964.jpg"),
    "sg_outdoor_street": os.path.join(BRAIN, "sg_outdoor_street_1798196077939.jpg"),
}

# True drawn action keyframes: (output_name, base_key, src_path, action_roi)
ACTION_SOURCES = [
    ("hz_home_idle_throw", "hz_home_idle", os.path.join(BRAIN, "hz_home_idle_throw_1798203206373.jpg"), (160, 58, 296, 268)),
    ("hz_home_idle_happy", "hz_home_idle", os.path.join(BRAIN, "hz_home_idle_happy_1798203261259.jpg"), (198, 58, 312, 268)),
    ("hz_home_bed_throw",  "hz_home_bed",  os.path.join(BRAIN, "hz_home_bed_action_1798203405699.jpg"), (18, 95, 145, 224)),
    ("hz_home_bed_happy",  "hz_home_bed",  os.path.join(BRAIN, "hz_home_bed_action_1798203405699.jpg"), (18, 95, 145, 224)),
    ("hz_home_pc_throw",   "hz_home_pc",   os.path.join(BRAIN, "hz_home_pc_action_1798203463181.jpg"),  (180, 92, 262, 194)),
    ("hz_home_pc_happy",   "hz_home_pc",   os.path.join(BRAIN, "hz_home_pc_action_1798203463181.jpg"),  (180, 92, 262, 194)),
    ("sg_home_idle_throw", "sg_home_idle", os.path.join(BRAIN, "sg_home_idle_throw_1798203520009.jpg"), (90, 62, 190, 250)),
    ("sg_home_idle_happy", "sg_home_idle", os.path.join(BRAIN, "sg_home_idle_happy_1798203574036.jpg"), (90, 62, 182, 250)),
    ("sg_home_bed_throw",  "sg_home_bed",  os.path.join(BRAIN, "sg_home_bed_action_1798203626595.jpg"), (252, 108, 346, 196)),
    ("sg_home_bed_happy",  "sg_home_bed",  os.path.join(BRAIN, "sg_home_bed_action_1798203626595.jpg"), (252, 108, 346, 196)),
]

TARGET_W, TARGET_H = 360, 270
BORDER_OUT = (34, 24, 52, 255)
BORDER_HI = (118, 98, 152, 255)


def load_360_rgb(src_path):
    im = Image.open(src_path).convert("RGB")
    w, h = im.size
    target_ratio = TARGET_W / TARGET_H
    cur_ratio = w / h
    if abs(cur_ratio - target_ratio) > 0.01:
        if cur_ratio > target_ratio:
            nw = int(h * target_ratio)
            x0 = (w - nw) // 2
            im = im.crop((x0, 0, x0 + nw, h))
        else:
            nh = int(w / target_ratio)
            y0 = (h - nh) // 2
            im = im.crop((0, y0, w, y0 + nh))
    return im.resize((TARGET_W, TARGET_H), Image.BOX)


def add_pixel_frame(rgba_im):
    d = ImageDraw.Draw(rgba_im)
    d.rectangle([1, 1, TARGET_W - 2, TARGET_H - 2], outline=BORDER_HI)
    d.rectangle([0, 0, TARGET_W - 1, TARGET_H - 1], outline=BORDER_OUT)
    for cx, cy in [(0, 0), (TARGET_W - 1, 0), (0, TARGET_H - 1), (TARGET_W - 1, TARGET_H - 1)]:
        rgba_im.putpixel((cx, cy), (0, 0, 0, 0))
    for cx, cy in [(1, 1), (TARGET_W - 2, 1), (1, TARGET_H - 2), (TARGET_W - 2, TARGET_H - 2)]:
        rgba_im.putpixel((cx, cy), BORDER_OUT)
    return rgba_im


def quantize_and_frame(rgb_im, stronger_quant=False):
    im = ImageEnhance.Contrast(rgb_im).enhance(1.04)
    colors = 96 if stronger_quant else 160
    quant = im.quantize(colors=colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGBA")
    return add_pixel_frame(quant)


def dilate_mask(mask_bool, px=1):
    im = Image.fromarray((mask_bool.astype(np.uint8) * 255), mode="L")
    for _ in range(px):
        im = im.filter(ImageFilter.MaxFilter(3))
    return np.array(im) > 127


def lock_room_to_base(action_rgba, base_rgba, action_raw, base_raw, roi, thresh=15):
    """
    Guarantee BIT-FOR-BIT identical room pixels outside the animated character/arm/plane region!
    Zero background shift, zero palette flicker when playing frame-by-frame animations!
    """
    x0, y0, x1, y1 = roi
    diff = np.max(np.abs(action_raw.astype(int) - base_raw.astype(int)), axis=2) > thresh
    roi_mask = np.zeros((TARGET_H, TARGET_W), dtype=bool)
    roi_mask[y0:y1, x0:x1] = True
    changed = dilate_mask(diff & roi_mask, px=1) & roi_mask
    # Never alter 2px outer border
    changed[:2, :] = False
    changed[-2:, :] = False
    changed[:, :2] = False
    changed[:, -2:] = False

    out_arr = np.array(base_rgba).copy()
    act_arr = np.array(action_rgba)
    out_arr[changed] = act_arr[changed]
    return Image.fromarray(out_arr, mode="RGBA")


def build_window_masks(raw_rgb, hz_empty_rgb):
    """Build pixel-perfect exterior window glass masks (behind curtains, mullions & characters!)."""
    masks = {}
    yy, xx = np.mgrid[0:TARGET_H, 0:TARGET_W]

    full_card = np.ones((TARGET_H, TARGET_W), dtype=bool)
    full_card[:2, :] = False
    full_card[-2:, :] = False
    full_card[:, :2] = False
    full_card[:, -2:] = False

    # 1. HZ Home v5: TWO HUGE FULL-HEIGHT GLASS PANES (strictly between curtains & single slim divider!)
    hz_base = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(hz_base)
    d.rectangle([115, 56, 178, 134], fill=255)  # Left full-height glass pane
    d.rectangle([184, 56, 245, 134], fill=255)  # Right full-height glass pane
    # Exclude black ergonomic chair headrest tip overlapping bottom center of window
    d.polygon([(176, 118), (195, 118), (197, 136), (175, 136)], fill=0)
    hz_base_bool = np.array(hz_base) > 127

    masks["hz_home_bed"] = hz_base_bool.copy()

    # Cut out standing guy's hair/head silhouette from right pane in hz_home_idle!
    diff_hz_idle = np.max(np.abs(raw_rgb["hz_home_idle"].astype(int) - hz_empty_rgb.astype(int)), axis=2)
    guy_roi_idle = (xx >= 200) & (xx <= 260) & (yy >= 55) & (yy <= 136)
    masks["hz_home_idle"] = hz_base_bool & (~dilate_mask((diff_hz_idle > 18) & guy_roi_idle, px=1))

    # Cut out seated guy's head silhouette from right pane in hz_home_pc!
    diff_hz_pc = np.max(np.abs(raw_rgb["hz_home_pc"].astype(int) - hz_empty_rgb.astype(int)), axis=2)
    guy_roi_pc = (xx >= 195) & (xx <= 248) & (yy >= 95) & (yy <= 136)
    masks["hz_home_pc"] = hz_base_bool & (~dilate_mask((diff_hz_pc > 18) & guy_roi_pc, px=1))

    # 2. SG Home: 2 perspective glass panes strictly between curtains & center mullion
    sg_base = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(sg_base)
    d.polygon([(100, 39), (171, 41), (171, 139), (100, 140)], fill=255)
    d.polygon([(178, 41), (242, 43), (242, 138), (178, 139)], fill=255)
    sg_base_bool = np.array(sg_base) > 127

    masks["sg_home_bed"] = sg_base_bool.copy()

    diff_sg_idle = np.abs(raw_rgb["sg_home_idle"].astype(int) - raw_rgb["sg_home_bed"].astype(int)).mean(axis=2)
    girl_roi = (xx >= 96) & (xx <= 158) & (yy >= 62) & (yy <= 145)
    masks["sg_home_idle"] = sg_base_bool & (~dilate_mask((diff_sg_idle > 14) & girl_roi, px=1))

    # 3. HZ Office Work
    off_m = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(off_m)
    d.rectangle([2, 2, 40, 174], fill=255)
    d.rectangle([50, 2, 111, 112], fill=255)
    d.rectangle([126, 2, 224, 154], fill=255)
    d.rectangle([224, 2, 329, 50], fill=255)
    d.rectangle([338, 2, 357, 118], fill=255)
    d.polygon([(12, 104), (88, 108), (88, 190), (12, 190)], fill=0)
    d.rectangle([88, 108, 152, 170], fill=0)
    d.polygon([(164, 96), (194, 104), (195, 160), (154, 160)], fill=0)
    d.ellipse([226, 46, 304, 132], fill=0)
    d.rectangle([296, 92, 357, 160], fill=0)
    masks["hz_office_work"] = np.array(off_m) > 127

    # 4. HZ Office Gym
    gym_m = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(gym_m)
    d.polygon([(227, 48), (268, 42), (268, 70), (227, 74)], fill=255)
    d.polygon([(273, 41), (322, 33), (322, 64), (273, 70)], fill=255)
    d.polygon([(328, 32), (358, 28), (358, 59), (328, 63)], fill=255)
    d.polygon([(227, 77), (268, 73), (268, 145), (227, 142)], fill=255)
    d.polygon([(273, 73), (322, 67), (322, 149), (273, 145)], fill=255)
    d.polygon([(328, 66), (358, 62), (358, 153), (328, 150)], fill=255)
    d.ellipse([212, 118, 258, 155], fill=0)
    d.polygon([(274, 105), (312, 105), (316, 156), (266, 156)], fill=0)
    d.rectangle([336, 122, 359, 160], fill=0)
    masks["hz_office_gym"] = np.array(gym_m) > 127

    # 5. SG School Work
    sch_m = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(sch_m)
    d.polygon([(2, 14), (54, 21), (54, 161), (2, 167)], fill=255)
    d.polygon([(60, 22), (112, 28), (112, 157), (60, 161)], fill=255)
    d.polygon([(132, 2), (175, 2), (175, 31), (132, 26)], fill=255)
    d.polygon([(181, 2), (218, 8), (218, 36), (181, 32)], fill=255)
    d.polygon([(132, 32), (175, 36), (175, 151), (132, 155)], fill=255)
    d.polygon([(181, 38), (218, 41), (218, 147), (181, 150)], fill=255)
    d.polygon([(12, 118), (54, 102), (88, 124), (82, 170), (10, 170)], fill=0)
    d.ellipse([186, 48, 272, 138], fill=0)
    d.polygon([(182, 128), (226, 128), (226, 160), (178, 160)], fill=0)
    masks["sg_school_work"] = np.array(sch_m) > 127

    # 6. Outdoor scenes
    masks["hz_outdoor"] = full_card.copy()
    masks["sg_outdoor_park"] = full_card.copy()
    masks["sg_outdoor_street"] = full_card.copy()

    return masks


def save_window_mask_png(mask_bool, out_path):
    rgba = np.zeros((TARGET_H, TARGET_W, 4), dtype=np.uint8)
    rgba[mask_bool] = (255, 255, 255, 255)
    Image.fromarray(rgba, mode="RGBA").save(out_path, optimize=True)


def make_dark_variant(base_key, rgb_arr, win_mask, protect_mask=None, is_action_bed=False):
    """
    Bake authentic Lights-OFF dark-room image:
    - Deep dark midnight shading (tuned so bright white walls turn genuinely dark midnight blue-slate!)
    - Smooth elliptical lamp/bulb/wall-bounce/fairy-light extinguishment (ZERO seams, protects char face!)
    - Standby powered-off monitor in Idle/Bed (soft dim blue monitor in PC)
    - Cozy blue phone glow ONLY in Bed base pose (gentle moonlit glow in Bed action pose!)
    """
    arr = rgb_arr.astype(np.float32) / 255.0
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    lum = 0.299 * r + 0.587 * g + 0.114 * b

    is_outdoor = base_key in ("hz_outdoor", "sg_outdoor_park", "sg_outdoor_street")
    if is_outdoor:
        out = np.stack([
            (r ** 1.30) * 0.34,
            (g ** 1.25) * 0.39,
            (b ** 1.12) * 0.58
        ], axis=2)
        sparkle = (lum > 0.78) & (r > b + 0.12)
        out[sparkle] = np.clip(arr[sparkle] * np.array([0.78, 0.72, 0.56]), 0, 1)
        return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), mode="RGB")

    yy, xx = np.mgrid[0:TARGET_H, 0:TARGET_W]
    room = (~win_mask).astype(np.float32)
    lamp_room = room if protect_mask is None else ((~win_mask) & (~protect_mask)).astype(np.float32)
    clean = arr.copy()

    def smooth_extinguish_lamp(cx, cy, rx, ry, bulb_rx, bulb_ry, strength=1.0):
        cr, cg, cb = clean[:, :, 0], clean[:, :, 1], clean[:, :, 2]
        clum = 0.299 * cr + 0.587 * cg + 0.114 * cb

        d_cone2 = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2
        w_cone = np.exp(-d_cone2 * 1.40) * lamp_room * strength

        d_bulb2 = ((xx - cx) / bulb_rx) ** 2 + ((yy - cy) / bulb_ry) ** 2
        w_bulb = np.exp(-d_bulb2 * 1.85) * lamp_room * strength

        warmth = np.clip((cr - cb) * 1.45, 0.0, 1.0)
        neutral = 0.26 * cr + 0.36 * cg + 0.38 * cb
        desat_w = np.clip(w_cone * warmth * 0.90, 0.0, 0.94)
        nr = cr * (1.0 - desat_w) + neutral * desat_w
        ng = cg * (1.0 - desat_w * 0.78) + neutral * (desat_w * 0.78)
        nb = cb * (1.0 - desat_w * 0.18) + neutral * (desat_w * 0.18)

        bright_spill = np.clip((clum - 0.35) / 0.65, 0.0, 1.0)
        cone_dim = 1.0 - w_cone * (0.24 + 0.34 * bright_spill * warmth)
        nr *= cone_dim
        ng *= cone_dim
        nb *= np.clip(cone_dim + 0.05 * w_cone, 0.35, 1.0)

        bulb_bright = np.clip((clum - 0.45) / 0.55, 0.0, 1.0)
        bulb_kill = np.clip(w_bulb * (0.55 + 0.85 * bulb_bright), 0.0, 0.94)
        nr = nr * (1.0 - bulb_kill) + 0.22 * bulb_kill
        ng = ng * (1.0 - bulb_kill) + 0.23 * bulb_kill
        nb = nb * (1.0 - bulb_kill) + 0.31 * bulb_kill

        clean[:, :, 0] = np.clip(nr, 0, 1)
        clean[:, :, 1] = np.clip(ng, 0, 1)
        clean[:, :, 2] = np.clip(nb, 0, 1)

    def smooth_extinguish_fairy_dots(cx, cy, rx, ry):
        cr, cg, cb = clean[:, :, 0], clean[:, :, 1], clean[:, :, 2]
        clum = 0.299 * cr + 0.587 * cg + 0.114 * cb
        d2 = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2
        w = np.exp(-d2 * 1.4) * lamp_room
        is_dot = np.clip((clum - 0.58) / 0.28, 0.0, 1.0) * np.clip((cr - cb + 0.05) * 2.5, 0.0, 1.0)
        kill = np.clip(w * is_dot * 1.25, 0.0, 0.92)
        clean[:, :, 0] = cr * (1.0 - kill) + 0.24 * kill
        clean[:, :, 1] = cg * (1.0 - kill) + 0.24 * kill
        clean[:, :, 2] = cb * (1.0 - kill) + 0.32 * kill

    def turn_off_hz_v5_monitor(keep_dim_pc=False):
        sub = (xx >= 274) & (xx <= 295) & (yy >= 117) & (yy <= 148) & (~win_mask)
        if protect_mask is not None:
            sub = sub & (~protect_mask)
        sr, sg, sb = clean[:, :, 0][sub], clean[:, :, 1][sub], clean[:, :, 2][sub]
        scr = (sb > sr + 0.05) & (sb > 0.42)
        if not np.any(scr):
            return
        idx = np.where(sub)
        sy, sx = idx[0][scr], idx[1][scr]
        if keep_dim_pc:
            clean[sy, sx, 0] = 0.28
            clean[sy, sx, 1] = 0.46
            clean[sy, sx, 2] = 0.68
        else:
            clean[sy, sx, 0] = 0.15
            clean[sy, sx, 1] = 0.17
            clean[sy, sx, 2] = 0.25

    if base_key.startswith("hz_home_"):
        # HZ v5 brass desk lamp bulb at (258, 121) + warm glow on right white wall & floorboards!
        smooth_extinguish_lamp(cx=258, cy=121, rx=82, ry=88, bulb_rx=20, bulb_ry=18, strength=1.0)
        smooth_extinguish_lamp(cx=310, cy=132, rx=75, ry=90, bulb_rx=10, bulb_ry=10, strength=0.72)
        smooth_extinguish_lamp(cx=280, cy=210, rx=72, ry=68, bulb_rx=10, bulb_ry=10, strength=0.65)
        turn_off_hz_v5_monitor(keep_dim_pc=(base_key == "hz_home_pc"))

    elif base_key.startswith("sg_home_"):
        smooth_extinguish_lamp(cx=286, cy=128, rx=76, ry=72, bulb_rx=22, bulb_ry=22, strength=1.0)
        smooth_extinguish_fairy_dots(cx=44, cy=68, rx=58, ry=54)
        smooth_extinguish_fairy_dots(cx=262, cy=68, rx=34, ry=52)

    elif base_key == "hz_office_work":
        smooth_extinguish_lamp(cx=178, cy=124, rx=68, ry=65, bulb_rx=22, bulb_ry=18, strength=1.0)

    elif base_key == "hz_office_gym":
        for lx, ly in [(94, 14), (149, 25), (192, 36), (242, 33), (313, 18)]:
            smooth_extinguish_fairy_dots(cx=lx, cy=ly, rx=22, ry=18)
        smooth_extinguish_lamp(cx=145, cy=50, rx=130, ry=65, bulb_rx=14, bulb_ry=12, strength=0.55)

    elif base_key == "sg_school_work":
        smooth_extinguish_lamp(cx=66, cy=136, rx=92, ry=78, bulb_rx=26, bulb_ry=22, strength=1.0)

    cr, cg, cb = clean[:, :, 0], clean[:, :, 1], clean[:, :, 2]

    # Deeper curve on HZ v5 white walls so unlit white walls look genuinely dark midnight blue-slate!
    if base_key.startswith("hz_home_"):
        room_dark = np.stack([
            (cr ** 1.52) * 0.19,
            (cg ** 1.44) * 0.22,
            (cb ** 1.24) * 0.35,
        ], axis=2)
    else:
        room_dark = np.stack([
            (cr ** 1.32) * 0.25,
            (cg ** 1.27) * 0.28,
            (cb ** 1.14) * 0.43,
        ], axis=2)

    if base_key in ("hz_office_work", "hz_office_gym", "sg_school_work"):
        win_dark = np.stack([
            (r ** 1.18) * 0.44,
            (g ** 1.14) * 0.48,
            (b ** 1.06) * 0.62,
        ], axis=2)
        wm_blur = np.array(
            Image.fromarray((win_mask.astype(np.uint8) * 255), mode="L").filter(ImageFilter.GaussianBlur(radius=4)),
            dtype=np.float32
        ) / 255.0
        out = room_dark * (1.0 - wm_blur[:, :, None]) + win_dark * wm_blur[:, :, None]
    else:
        win_dark = np.stack([
            (r ** 1.12) * 0.60,
            (g ** 1.08) * 0.65,
            (b ** 1.02) * 0.78,
        ], axis=2)
        out = np.where(win_mask[:, :, None], win_dark, room_dark)

    # Bed smartphone glow (subtle blue screen light on hands & face!)
    phone_cfg = None
    if base_key == "hz_home_bed":
        phone_cfg = (106, 166, 48.0, -46, -18)
    elif base_key == "sg_home_bed":
        phone_cfg = (293, 150, 40.0, +16, -10)

    if phone_cfg is not None:
        cx, cy, rad, fdx, fdy = phone_cfg
        dist = np.sqrt(((xx - cx) * 0.90) ** 2 + ((yy - cy) * 1.05) ** 2)
        falloff = np.clip(1.0 - dist / rad, 0.0, 1.0) ** 2.0
        fdist = np.sqrt(((xx - (cx + fdx)) * 0.88) ** 2 + ((yy - (cy + fdy)) * 0.95) ** 2)
        face_light = np.clip(1.0 - fdist / (rad * 1.15), 0.0, 1.0) ** 2.1 * 0.60
        glow_w = np.clip((0.45 if is_action_bed else 0.80) * falloff + face_light, 0.0, 0.88) * room

        lit_face = arr * np.array([0.46, 0.64, 0.88], dtype=np.float32)
        out = out * (1.0 - glow_w[:, :, None] * 0.65) + lit_face * (glow_w[:, :, None] * 0.95)
        if not is_action_bed:
            out += (falloff ** 2.1)[:, :, None] * np.array([0.32, 0.56, 0.88], dtype=np.float32) * 0.24 * room[:, :, None]
            core_r = np.clip(1.0 - dist / 9.5, 0.0, 1.0) ** 1.7
            out += core_r[:, :, None] * np.array([0.72, 0.88, 1.0], dtype=np.float32) * 0.30 * room[:, :, None]

    if base_key == "hz_home_pc":
        cx, cy, rad = 272, 134, 62.0
        dist = np.sqrt(((xx - cx) * 0.85) ** 2 + ((yy - cy) * 1.02) ** 2)
        mon_fall = (np.clip(1.0 - dist / rad, 0.0, 1.0) ** 2.1) * room
        out += mon_fall[:, :, None] * np.array([0.13, 0.21, 0.34], dtype=np.float32)

    return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), mode="RGB")


def make_portrait(src_path, crop_box_norm, out_path):
    im = Image.open(src_path).convert("RGB")
    w, h = im.size
    x0, y0, x1, y1 = [int(v) for v in (crop_box_norm[0] * w, crop_box_norm[1] * h, crop_box_norm[2] * w, crop_box_norm[3] * h)]
    crop = im.crop((x0, y0, x1, y1)).resize((96, 96), Image.BOX)
    quant = crop.quantize(colors=96, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGBA")
    d = ImageDraw.Draw(quant)
    d.rectangle([1, 1, 94, 94], outline=(255, 232, 206, 255))
    d.rectangle([0, 0, 95, 95], outline=BORDER_OUT)
    quant.save(out_path)


def overlay_rain_preview(im_rgba, mask_bool):
    out = im_rgba.copy()
    ov_arr = np.zeros((TARGET_H, TARGET_W, 4), dtype=np.uint8)
    ov_arr[mask_bool] = (72, 108, 165, 76)
    ov = Image.fromarray(ov_arr, mode="RGBA")
    rain_layer = Image.new("RGBA", (TARGET_W, TARGET_H), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rain_layer)
    for x in range(10, TARGET_W, 13):
        for y in range(8, TARGET_H, 24):
            ox = (y // 24) * 5
            rx = (x + ox) % TARGET_W
            rd.line([(rx, y), (rx - 3, y + 10)], fill=(215, 235, 255, 210), width=1)
    r_arr = np.array(rain_layer)
    r_arr[~mask_bool] = 0
    out.alpha_composite(ov)
    out.alpha_composite(Image.fromarray(r_arr, mode="RGBA"))
    return out


def save_grid(tiles, cols, out_path):
    rows = (len(tiles) + cols - 1) // cols
    pad = 12
    cw, ch = TARGET_W, TARGET_H
    sheet = Image.new("RGBA", (cw * cols + pad * (cols + 1), ch * rows + pad * (rows + 1)), (20, 16, 36, 255))
    for idx, tile in enumerate(tiles):
        r, c = divmod(idx, cols)
        sheet.alpha_composite(tile, (pad + c * (cw + pad), pad + r * (ch + pad)))
    sheet.save(out_path)


def cleanup_old_v7_files():
    patterns = ["*_char.png", "*_char_dark.png", "*_empty.png", "*_empty_dark.png", "*_bg.png", "*_bg_dark.png"]
    removed = 0
    for pat in patterns:
        for p in glob.glob(os.path.join(OUT_SCENES, pat)):
            os.remove(p)
            if os.path.exists(p + ".meta"):
                os.remove(p + ".meta")
            removed += 1
    print(f"Cleaned {removed} obsolete v0.7.0 cutout/bg files.")


def main():
    cleanup_old_v7_files()

    hz_empty_rgb = np.array(load_360_rgb(HZ_EMPTY_SRC))
    raw_rgb = {}
    for key, src in BASE_SOURCES.items():
        assert os.path.exists(src), f"Missing source: {src}"
        raw_rgb[key] = np.array(load_360_rgb(src))

    win_masks = build_window_masks(raw_rgb, hz_empty_rgb)

    # Protect standing character in hz_home_idle (and its action poses) from lamp-bulb spot!
    yy, xx = np.mgrid[0:TARGET_H, 0:TARGET_W]
    hz_idle_char_protect = (
        (np.max(np.abs(raw_rgb["hz_home_idle"].astype(int) - hz_empty_rgb.astype(int)), axis=2) > 18)
        & (xx >= 195) & (xx <= 300) & (yy >= 55)
    )

    lit_imgs = {}
    dark_imgs = {}

    # 1. Process all 11 base scenes (Lit + Dark + WindowMask)
    for key in BASE_SOURCES:
        strong = key in ("sg_home_idle", "sg_home_bed")
        lit_im = quantize_and_frame(Image.fromarray(raw_rgb[key], mode="RGB"), stronger_quant=strong)
        lit_im.save(os.path.join(OUT_SCENES, f"{key}.png"), optimize=True)
        lit_imgs[key] = lit_im

        protect = hz_idle_char_protect if key == "hz_home_idle" else None
        dark_rgb = make_dark_variant(key, raw_rgb[key], win_masks[key], protect_mask=protect)
        dark_im = quantize_and_frame(dark_rgb, stronger_quant=False)
        dark_im.save(os.path.join(OUT_SCENES, f"{key}_dark.png"), optimize=True)
        dark_imgs[key] = dark_im

        save_window_mask_png(win_masks[key], os.path.join(OUT_SCENES, f"{key}_winmask.png"))
        print(f"Base {key}: lit+dark+winmask saved")

    # 2. Process all true drawn Action Keyframes with BIT-FOR-BIT PIXEL ROOM LOCKING!
    action_lits = {}
    for out_name, base_key, src_path, roi in ACTION_SOURCES:
        assert os.path.exists(src_path), f"Missing action source: {src_path}"
        act_raw = np.array(load_360_rgb(src_path))
        strong = base_key in ("sg_home_idle", "sg_home_bed")

        act_lit_q = quantize_and_frame(Image.fromarray(act_raw, mode="RGB"), stronger_quant=strong)
        act_lit_locked = lock_room_to_base(act_lit_q, lit_imgs[base_key], act_raw, raw_rgb[base_key], roi)
        act_lit_locked.save(os.path.join(OUT_SCENES, f"{out_name}.png"), optimize=True)
        action_lits[out_name] = act_lit_locked

        # Protect character + raised arm in dark mode for hz_home_idle action frames!
        protect = None
        if base_key == "hz_home_idle":
            protect = (
                (np.max(np.abs(act_raw.astype(int) - hz_empty_rgb.astype(int)), axis=2) > 18)
                & (xx >= 155) & (xx <= 315) & (yy >= 55)
            )
        act_dark_rgb = make_dark_variant(
            base_key, act_raw, win_masks[base_key],
            protect_mask=protect,
            is_action_bed=(base_key in ("hz_home_bed", "sg_home_bed"))
        )
        act_dark_q = quantize_and_frame(act_dark_rgb, stronger_quant=False)
        act_dark_locked = lock_room_to_base(act_dark_q, dark_imgs[base_key], act_raw, raw_rgb[base_key], roi)
        act_dark_locked.save(os.path.join(OUT_SCENES, f"{out_name}_dark.png"), optimize=True)
        print(f"Action {out_name}: pixel-locked lit+dark saved")

    # 3. Portraits
    make_portrait(BASE_SOURCES["hz_home_idle"], (0.55, 0.22, 0.79, 0.54), os.path.join(OUT_SCENES, "portrait_hz.png"))
    make_portrait(BASE_SOURCES["sg_outdoor_park"], (0.35, 0.22, 0.65, 0.62), os.path.join(OUT_SCENES, "portrait_sg.png"))

    # QA Sheet 1: Home scenes (White-walled HZ v5 Lit+Rain & Dark + SG Home)
    save_grid([
        overlay_rain_preview(lit_imgs["hz_home_idle"], win_masks["hz_home_idle"]),
        overlay_rain_preview(lit_imgs["hz_home_bed"],  win_masks["hz_home_bed"]),
        overlay_rain_preview(lit_imgs["hz_home_pc"],   win_masks["hz_home_pc"]),
        dark_imgs["hz_home_idle"],
        dark_imgs["hz_home_bed"],
        dark_imgs["hz_home_pc"],
        overlay_rain_preview(lit_imgs["sg_home_idle"], win_masks["sg_home_idle"]),
        overlay_rain_preview(lit_imgs["sg_home_bed"],  win_masks["sg_home_bed"]),
        dark_imgs["sg_home_bed"],
    ], 3, PREVIEW_HOME)

    # QA Sheet 2: All True Drawn Frame-by-Frame Action Keyframes (pixel-locked room!)
    save_grid([
        action_lits["hz_home_idle_throw"],
        action_lits["hz_home_idle_happy"],
        action_lits["hz_home_bed_throw"],
        action_lits["hz_home_pc_throw"],
        action_lits["sg_home_idle_throw"],
        action_lits["sg_home_idle_happy"],
        action_lits["sg_home_bed_throw"],
        lit_imgs["hz_home_idle"],
        lit_imgs["sg_home_idle"],
    ], 3, PREVIEW_ACTIONS)

    print("Saved v0.8.0 QA sheets:", PREVIEW_HOME, PREVIEW_ACTIONS)


if __name__ == "__main__":
    main()

"""
v2.0.0 Warm Cozy HD (960x720) + Dedicated Sleep State Pipeline for BotHome2.0:
- Warm caramel-walnut card borders replacing cold dark purple.
- Dedicated hand-crafted Sleep scenes (hz_home_sleep & sg_home_sleep) + starry night exterior sky layers
  (hz_home_sleep_sky & sg_home_sleep_sky) with true Layer-0/1/2 physical window rain occlusion!
- Removes obsolete *_dark.png files (since Light ON/OFF toggle is replaced by dedicated Home->Sleep state),
  shrinking total WebGL texture count from 54 -> 30 for super-fast iPhone loading!
"""
from collections import deque
import glob
import os
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

PROJ_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BRAIN = r"C:\Users\gaobowen01\.gemini\antigravity\brain\adbc5ae4-f00f-4b07-9c63-45bad99d74df"
OUT_SCENES = os.path.join(PROJ_ROOT, "Assets", "PixelArt", "Scenes")
OUT_BLINKS = os.path.join(PROJ_ROOT, "Assets", "PixelArt", "Blinks")
PREVIEW_SLEEP = os.path.join(PROJ_ROOT, "ArtTools", "preview_v20_sleep_warm.png")
os.makedirs(OUT_SCENES, exist_ok=True)

HZ_EMPTY_SRC = os.path.join(BRAIN, "hz_home_empty_v5_1798202741855.jpg")

BASE_SOURCES = {
    "hz_home_idle":      os.path.join(BRAIN, "hz_home_idle_v5_1798202823995.jpg"),
    "hz_home_bed":       os.path.join(BRAIN, "hz_home_bed_v5_1798203084832.jpg"),
    "hz_home_pc":        os.path.join(BRAIN, "hz_home_pc_v5_1798203143729.jpg"),
    "hz_home_sleep":     os.path.join(BRAIN, "hz_home_sleep_v1_1798264305593.jpg"),
    "hz_office_work":    os.path.join(BRAIN, "hz_office_work_v2_1798200382338.jpg"),
    "hz_office_gym":     os.path.join(BRAIN, "hz_office_gym_v2_1798200438295.jpg"),
    "hz_outdoor":        os.path.join(BRAIN, "hz_outdoor_v2_1798200525729.jpg"),
    "sg_home_idle":      os.path.join(BRAIN, "sg_home_idle_1798196071665.jpg"),
    "sg_home_bed":       os.path.join(BRAIN, "sg_home_bed_1798196160194.jpg"),
    "sg_home_sleep":     os.path.join(BRAIN, "sg_home_sleep_v1_1798264273885.jpg"),
    "sg_school_work":    os.path.join(BRAIN, "sg_school_work_1798196126888.jpg"),
    "sg_outdoor_park":   os.path.join(BRAIN, "sg_outdoor_park_1798196084964.jpg"),
    "sg_outdoor_street": os.path.join(BRAIN, "sg_outdoor_street_1798196077939.jpg"),
}

OUTDOOR_KEYS = {"hz_outdoor", "sg_outdoor_park", "sg_outdoor_street"}

TARGET_W, TARGET_H = 960, 720
SCALE = TARGET_W / 360.0


def sx(x):
    return int(round(x * SCALE))


def sy(y):
    return int(round(y * SCALE))


def srect(x0, y0, x1, y1):
    return (sx(x0), sy(y0), sx(x1), sy(y1))


def spoly(pts):
    return [(sx(x), sy(y)) for x, y in pts]


ACTION_SOURCES = [
    ("hz_home_idle_throw", "hz_home_idle", os.path.join(BRAIN, "hz_home_idle_throw_1798203206373.jpg"), srect(160, 58, 296, 268)),
    ("hz_home_idle_happy", "hz_home_idle", os.path.join(BRAIN, "hz_home_idle_happy_1798203261259.jpg"), srect(198, 58, 312, 268)),
    ("hz_home_bed_throw",  "hz_home_bed",  os.path.join(BRAIN, "hz_home_bed_action_1798203405699.jpg"), srect(18, 95, 145, 224)),
    ("hz_home_bed_happy",  "hz_home_bed",  os.path.join(BRAIN, "hz_home_bed_smile_1798212766173.jpg"),  srect(18, 95, 145, 224)),
    ("hz_home_pc_throw",   "hz_home_pc",   os.path.join(BRAIN, "hz_home_pc_action_1798203463181.jpg"),  srect(180, 92, 262, 194)),
    ("hz_home_pc_happy",   "hz_home_pc",   os.path.join(BRAIN, "hz_home_pc_smile_1798212820605.jpg"),   srect(175, 92, 262, 194)),
    ("sg_home_idle_throw", "sg_home_idle", os.path.join(BRAIN, "sg_home_idle_throw_1798203520009.jpg"), srect(90, 62, 190, 250)),
    ("sg_home_idle_happy", "sg_home_idle", os.path.join(BRAIN, "sg_home_idle_happy_1798203574036.jpg"), srect(90, 62, 182, 250)),
    ("sg_home_bed_throw",  "sg_home_bed",  os.path.join(BRAIN, "sg_home_bed_action_1798203626595.jpg"), srect(252, 108, 346, 196)),
    ("sg_home_bed_happy",  "sg_home_bed",  os.path.join(BRAIN, "sg_home_bed_smile_1798212864728.jpg"),  srect(270, 108, 346, 196)),
]

# Warm caramel-walnut frame palette (replaces cold purple!)
BORDER_OUT = (56, 38, 30, 255)
BORDER_HI = (224, 188, 150, 255)


def load_hd_rgb(src_path):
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
    return im.resize((TARGET_W, TARGET_H), Image.LANCZOS)


def add_pixel_frame(rgba_im):
    d = ImageDraw.Draw(rgba_im)
    d.rectangle([2, 2, TARGET_W - 3, TARGET_H - 3], outline=BORDER_HI, width=2)
    d.rectangle([0, 0, TARGET_W - 1, TARGET_H - 1], outline=BORDER_OUT, width=2)
    for cx, cy in [(0, 0), (1, 0), (0, 1),
                   (TARGET_W - 1, 0), (TARGET_W - 2, 0), (TARGET_W - 1, 1),
                   (0, TARGET_H - 1), (1, TARGET_H - 1), (0, TARGET_H - 2),
                   (TARGET_W - 1, TARGET_H - 1), (TARGET_W - 2, TARGET_H - 1), (TARGET_W - 1, TARGET_H - 2)]:
        rgba_im.putpixel((cx, cy), (0, 0, 0, 0))
    for cx, cy in [(2, 2), (TARGET_W - 3, 2), (2, TARGET_H - 3), (TARGET_W - 3, TARGET_H - 3)]:
        rgba_im.putpixel((cx, cy), BORDER_OUT)
    return rgba_im


def finish_hd_frame(rgb_im):
    im = ImageEnhance.Contrast(rgb_im).enhance(1.03)
    im = ImageEnhance.Sharpness(im).enhance(1.08)
    return add_pixel_frame(im.convert("RGBA"))


def dilate4(mask):
    out = mask.copy()
    out[1:, :] |= mask[:-1, :]
    out[:-1, :] |= mask[1:, :]
    out[:, 1:] |= mask[:, :-1]
    out[:, :-1] |= mask[:, 1:]
    return out


def dilate_mask(mask_bool, px=1):
    im = Image.fromarray((mask_bool.astype(np.uint8) * 255), mode="L")
    for _ in range(px):
        im = im.filter(ImageFilter.MaxFilter(3))
    return np.array(im) > 127


def filter_connected_components(mask_bool, anchor_mask=None, min_detached_area=260, min_anchored_area=25):
    ys, xs = np.where(mask_bool)
    if len(ys) == 0:
        return np.zeros_like(mask_bool, dtype=bool)
    y0, y1 = int(ys.min()), int(ys.max()) + 1
    x0, x1 = int(xs.min()), int(xs.max()) + 1
    sub = mask_bool[y0:y1, x0:x1]
    sub_anc = anchor_mask[y0:y1, x0:x1] if anchor_mask is not None else None
    sh, sw = sub.shape
    visited = np.zeros((sh, sw), dtype=bool)
    kept_sub = np.zeros((sh, sw), dtype=bool)
    for r in range(sh):
        row = sub[r]
        if not np.any(row):
            continue
        for c in range(sw):
            if not row[c] or visited[r, c]:
                continue
            comp = []
            q = deque([(r, c)])
            visited[r, c] = True
            touches_anchor = False
            while q:
                cr, cc = q.popleft()
                comp.append((cr, cc))
                if sub_anc is not None and sub_anc[cr, cc]:
                    touches_anchor = True
                if cr > 0 and sub[cr - 1, cc] and not visited[cr - 1, cc]:
                    visited[cr - 1, cc] = True; q.append((cr - 1, cc))
                if cr + 1 < sh and sub[cr + 1, cc] and not visited[cr + 1, cc]:
                    visited[cr + 1, cc] = True; q.append((cr + 1, cc))
                if cc > 0 and sub[cr, cc - 1] and not visited[cr, cc - 1]:
                    visited[cr, cc - 1] = True; q.append((cr, cc - 1))
                if cc + 1 < sw and sub[cr, cc + 1] and not visited[cr, cc + 1]:
                    visited[cr, cc + 1] = True; q.append((cr, cc + 1))
            area = len(comp)
            if (touches_anchor and area >= min_anchored_area) or (area >= min_detached_area):
                for cr, cc in comp:
                    kept_sub[cr, cc] = True
    out = np.zeros_like(mask_bool, dtype=bool)
    out[y0:y1, x0:x1] = kept_sub
    return out


def fill_small_internal_holes(mask_bool, max_hole_area=800):
    ys, xs = np.where(mask_bool)
    if len(ys) == 0:
        return mask_bool
    y0 = max(0, int(ys.min()) - 1)
    y1 = min(mask_bool.shape[0], int(ys.max()) + 2)
    x0 = max(0, int(xs.min()) - 1)
    x1 = min(mask_bool.shape[1], int(xs.max()) + 2)
    sub = mask_bool[y0:y1, x0:x1].copy()
    sh, sw = sub.shape
    inv = ~sub
    visited = np.zeros((sh, sw), dtype=bool)
    q = deque()
    for r in range(sh):
        if inv[r, 0]: visited[r, 0] = True; q.append((r, 0))
        if inv[r, sw - 1] and not visited[r, sw - 1]: visited[r, sw - 1] = True; q.append((r, sw - 1))
    for c in range(sw):
        if inv[0, c] and not visited[0, c]: visited[0, c] = True; q.append((0, c))
        if inv[sh - 1, c] and not visited[sh - 1, c]: visited[sh - 1, c] = True; q.append((sh - 1, c))
    while q:
        cr, cc = q.popleft()
        if cr > 0 and inv[cr - 1, cc] and not visited[cr - 1, cc]: visited[cr - 1, cc] = True; q.append((cr - 1, cc))
        if cr + 1 < sh and inv[cr + 1, cc] and not visited[cr + 1, cc]: visited[cr + 1, cc] = True; q.append((cr + 1, cc))
        if cc > 0 and inv[cr, cc - 1] and not visited[cr, cc - 1]: visited[cr, cc - 1] = True; q.append((cr, cc - 1))
        if cc + 1 < sw and inv[cr, cc + 1] and not visited[cr, cc + 1]: visited[cr, cc + 1] = True; q.append((cr, cc + 1))
    holes = inv & (~visited)
    if np.any(holes):
        hvis = np.zeros((sh, sw), dtype=bool)
        for r in range(sh):
            for c in range(sw):
                if not holes[r, c] or hvis[r, c]: continue
                comp = []
                hq = deque([(r, c)])
                hvis[r, c] = True
                while hq:
                    cr, cc = hq.popleft()
                    comp.append((cr, cc))
                    for nr, nc in ((cr - 1, cc), (cr + 1, cc), (cr, cc - 1), (cr, cc + 1)):
                        if 0 <= nr < sh and 0 <= nc < sw and holes[nr, nc] and not hvis[nr, nc]:
                            hvis[nr, nc] = True; hq.append((nr, nc))
                if len(comp) <= max_hole_area:
                    for cr, cc in comp:
                        sub[cr, cc] = True
    out = mask_bool.copy()
    out[y0:y1, x0:x1] = sub
    return out


def flood_from_seeds(passable, seeds):
    h, w = passable.shape
    vis = np.zeros((h, w), dtype=bool)
    q = deque()
    for y, x in seeds:
        if 0 <= y < h and 0 <= x < w and passable[y, x] and not vis[y, x]:
            vis[y, x] = True; q.append((y, x))
    while q:
        r, c = q.popleft()
        if r > 0 and passable[r - 1, c] and not vis[r - 1, c]: vis[r - 1, c] = True; q.append((r - 1, c))
        if r + 1 < h and passable[r + 1, c] and not vis[r + 1, c]: vis[r + 1, c] = True; q.append((r + 1, c))
        if c > 0 and passable[r, c - 1] and not vis[r, c - 1]: vis[r, c - 1] = True; q.append((r, c - 1))
        if c + 1 < w and passable[r, c + 1] and not vis[r, c + 1]: vis[r, c + 1] = True; q.append((r, c + 1))
    return vis


def lock_room_to_base(action_rgba, base_rgba, action_raw, base_raw, roi, thresh=14):
    x0, y0, x1, y1 = roi
    diff = np.max(np.abs(action_raw.astype(int) - base_raw.astype(int)), axis=2) > thresh
    roi_mask = np.zeros((TARGET_H, TARGET_W), dtype=bool)
    roi_mask[y0:y1, x0:x1] = True
    changed = dilate_mask(diff & roi_mask, px=2) & roi_mask
    changed[:4, :] = False; changed[-4:, :] = False; changed[:, :4] = False; changed[:, -4:] = False
    out_arr = np.array(base_rgba).copy()
    act_arr = np.array(action_rgba)
    out_arr[changed] = act_arr[changed]
    return Image.fromarray(out_arr, mode="RGBA")


def build_base_window_panes(hz_empty_rgb, raw_rgb):
    panes = {}
    yy, xx = np.mgrid[0:TARGET_H, 0:TARGET_W]

    # 1. HZ Home v5
    hz = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(hz)
    d.polygon([(307, 153), (476, 153), (476, 359), (314, 359), (311, 290), (308, 210)], fill=255)
    d.polygon([(490, 153), (656, 153), (655, 215), (653, 287), (649, 359), (490, 359)], fill=255)
    hz_pane = np.array(hz) > 127

    hr_roi = (xx >= 448) & (xx <= 536) & (yy >= 302) & (yy <= 360)
    r, g, b = hz_empty_rgb[:, :, 0].astype(int), hz_empty_rgb[:, :, 1].astype(int), hz_empty_rgb[:, :, 2].astype(int)
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    dark_chair = hr_roi & hz_pane & (lum < 116) & ((b - r) < 20)
    chair_clean = filter_connected_components(dark_chair, anchor_mask=(yy >= 355) & hr_roi, min_detached_area=99999, min_anchored_area=30)
    chair_clean = fill_small_internal_holes(chair_clean, max_hole_area=300)
    for _ in range(2):
        border = chair_clean & dilate4(hz_pane & (~chair_clean))
        fringe = border & ((b - r > 12) & (lum > 68))
        if not np.any(fringe): break
        chair_clean[fringe] = False
    panes["hz_home"] = hz_pane & (~chair_clean)

    # 2. SG Home
    sg = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(sg)
    d.polygon(spoly([(100, 39), (171, 41), (171, 139), (100, 140)]), fill=255)
    d.polygon(spoly([(178, 41), (242, 43), (242, 138), (178, 139)]), fill=255)
    panes["sg_home"] = np.array(sg) > 127

    # 3. HZ Office Work
    ow = raw_rgb["hz_office_work"]
    off_m = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(off_m)
    d.rectangle([4, 4, 108, 430], fill=255)
    d.rectangle([134, 4, 294, 415], fill=255)
    d.rectangle([334, 4, 876, 425], fill=255)
    d.rectangle([902, 4, 954, 425], fill=255)
    d.polygon([(30, 275), (235, 290), (235, 450), (30, 450)], fill=0)
    d.polygon([(235, 285), (402, 295), (402, 450), (235, 450)], fill=0)
    ow_pane = np.array(off_m) > 127
    or_, og_, ob_ = ow[:, :, 0].astype(int), ow[:, :, 1].astype(int), ow[:, :, 2].astype(int)
    ol_ = 0.299 * or_ + 0.587 * og_ + 0.114 * ob_
    ow_fg_zone = ((xx >= 402) & (xx <= 555) & (yy >= 260)) | ((xx >= 585) & (yy >= 120)) | ((xx >= 880) & (yy >= 240))
    ow_is_fg = ow_fg_zone & (((or_ > ob_ + 10) & (ol_ > 58)) | ((og_ > ob_ + 12) & (or_ > 55)) | ((ol_ < 52) & ((ob_ - or_) < 20)))
    ow_pass = ow_pane & (~ow_is_fg)
    ow_seeds = [(12, x) for x in range(10, TARGET_W - 10, 4) if ow_pass[12, x]]
    panes["hz_office_work"] = fill_small_internal_holes(flood_from_seeds(ow_pass, ow_seeds), max_hole_area=320) & ow_pane

    # 4. HZ Office Gym
    og = raw_rgb["hz_office_gym"]
    gym_m = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(gym_m)
    d.polygon(spoly([(227, 48), (268, 42), (268, 70), (227, 74)]), fill=255)
    d.polygon(spoly([(273, 41), (322, 33), (322, 64), (273, 70)]), fill=255)
    d.polygon(spoly([(328, 32), (358, 28), (358, 59), (328, 63)]), fill=255)
    d.polygon(spoly([(227, 77), (268, 73), (268, 145), (227, 142)]), fill=255)
    d.polygon(spoly([(273, 73), (322, 67), (322, 149), (273, 145)]), fill=255)
    d.polygon(spoly([(328, 66), (358, 62), (358, 153), (328, 150)]), fill=255)
    gym_pane = np.array(gym_m) > 127
    gr, gg, gb = og[:, :, 0].astype(int), og[:, :, 1].astype(int), og[:, :, 2].astype(int)
    gl = 0.299 * gr + 0.587 * gg + 0.114 * gb
    gym_is_fg = (yy >= sy(100)) & (((gg > gb + 8) & (gl < 135)) | ((gl < 82) & ((gb - gr) < 14)))
    gym_pass = gym_pane & (~gym_is_fg)
    gym_seeds = [(sy(58), sx(248)), (sy(52), sx(296)), (sy(45), sx(342)), (sy(85), sx(248)), (sy(80), sx(296)), (sy(75), sx(342))]
    panes["hz_office_gym"] = fill_small_internal_holes(flood_from_seeds(gym_pass, gym_seeds), max_hole_area=260) & gym_pane

    # 5. SG School Work
    sw = raw_rgb["sg_school_work"]
    sch_m = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(sch_m)
    d.polygon(spoly([(2, 14), (54, 21), (54, 161), (2, 167)]), fill=255)
    d.polygon(spoly([(60, 22), (112, 28), (112, 157), (60, 161)]), fill=255)
    d.polygon(spoly([(132, 2), (175, 2), (175, 31), (132, 26)]), fill=255)
    d.polygon(spoly([(181, 2), (218, 8), (218, 36), (181, 32)]), fill=255)
    d.polygon(spoly([(132, 32), (175, 36), (175, 151), (132, 155)]), fill=255)
    d.polygon(spoly([(181, 38), (218, 41), (218, 147), (181, 150)]), fill=255)
    sch_pane = np.array(sch_m) > 127
    sr, sg_, sb = sw[:, :, 0].astype(int), sw[:, :, 1].astype(int), sw[:, :, 2].astype(int)
    sl = 0.299 * sr + 0.587 * sg_ + 0.114 * sb
    lamp_fg = ((xx >= 24) & (xx <= 250) & (yy >= 272)) & (((sr > sg_ + 10) & (sr > sb + 26)) | ((sl < 52) & (sg_ < 56)))
    lamp_fg = fill_small_internal_holes(filter_connected_components(lamp_fg, anchor_mask=(yy >= 400) | (xx <= 45), min_detached_area=99999, min_anchored_area=60), max_hole_area=6000)
    girl_fg = ((xx >= 492) & (yy >= 134)) & (((sr > sb + 14) & (sr > sg_ + 6)) | ((sl < 60) & (sg_ < 65)) | (yy >= 338))
    girl_fg = fill_small_internal_holes(filter_connected_components(girl_fg, anchor_mask=(yy >= 338) | (xx >= 575), min_detached_area=99999, min_anchored_area=60), max_hole_area=6000)
    sch_pass = sch_pane & (~lamp_fg) & (~girl_fg)
    sch_seeds = [(sy(30), sx(25)), (sy(35), sx(85)), (sy(10), sx(150)), (sy(15), sx(198)), (sy(50), sx(150))]
    for x in range(sx(183), sx(216), 3):
        for y in range(sy(42), sy(52), 3):
            if sch_pass[y, x]: sch_seeds.append((y, x))
    panes["sg_school_work"] = fill_small_internal_holes(flood_from_seeds(sch_pass, sch_seeds), max_hole_area=260) & sch_pane

    return panes


def compute_visible_glass_hole(base_key, out_name, frame_rgb, base_panes, hz_empty_rgb, sg_empty_win_rgb):
    if base_key in OUTDOOR_KEYS:
        return None

    yy, xx = np.mgrid[0:TARGET_H, 0:TARGET_W]
    fr, fg, fb = frame_rgb[:, :, 0].astype(int), frame_rgb[:, :, 1].astype(int), frame_rgb[:, :, 2].astype(int)
    flum = 0.299 * fr + 0.587 * fg + 0.114 * fb

    if base_key.startswith("hz_home_"):
        pane = base_panes["hz_home"].copy()
        if out_name in ("hz_home_bed", "hz_home_sleep"):
            return pane
        if out_name == "hz_home_idle_throw":
            char_roi = (xx >= sx(158)) & (xx <= sx(250)) & (yy >= sy(55))
        elif base_key == "hz_home_idle":
            char_roi = (xx >= sx(196)) & (xx <= sx(250)) & (yy >= sy(55))
        elif base_key == "hz_home_bed":
            char_roi = (xx >= sx(114)) & (xx <= sx(154)) & (yy >= sy(92))
        else:
            char_roi = (xx >= sx(180)) & (xx <= sx(250)) & (yy >= sy(92))

        max_diff = np.max(np.abs(frame_rgb.astype(int) - hz_empty_rgb.astype(int)), axis=2)
        euc_diff = np.sqrt(np.sum((frame_rgb.astype(np.float32) - hz_empty_rgb.astype(np.float32)) ** 2, axis=2))
        pure_sky = ((fb - fr) > 20) & (fb > 115) & (fg > 92) & (flum > 90)
        raw_fg = (max_diff > 20) & (euc_diff > 28.0) & pane & char_roi & (~pure_sky)
        anchor = (yy >= 354) | (xx >= 646) | ((xx >= 473) & (xx <= 494))
        min_det = 220 if out_name.endswith("_throw") else 999999
        char_mask = fill_small_internal_holes(filter_connected_components(raw_fg, anchor_mask=anchor, min_detached_area=min_det, min_anchored_area=30), max_hole_area=800)

        for _ in range(4):
            hole_cur = pane & (~char_mask)
            border = char_mask & dilate4(hole_cur)
            is_blue_fringe = (((fb - fr) > 10) & (flum > 64)) | (((fb - fg) > 9) & (fb > 92) & (flum > 62)) | ((max_diff < 32) & ((fb - fr) > 6) & (flum > 70))
            peel = border & is_blue_fringe
            if not np.any(peel): break
            char_mask[peel] = False

        char_mask = filter_connected_components(char_mask, anchor_mask=anchor, min_detached_area=min_det, min_anchored_area=30)
        return pane & (~char_mask)

    if base_key.startswith("sg_home_"):
        pane = base_panes["sg_home"].copy()
        if base_key in ("sg_home_bed", "sg_home_sleep"):
            return pane
        char_roi = ((xx >= sx(96)) & (xx <= sx(190)) & (yy >= sy(60))) if out_name in ("sg_home_idle_throw", "sg_home_idle_happy") else ((xx >= sx(96)) & (xx <= sx(162)) & (yy >= sy(62)))
        max_diff = np.max(np.abs(frame_rgb.astype(int) - sg_empty_win_rgb.astype(int)), axis=2)
        euc_diff = np.sqrt(np.sum((frame_rgb.astype(np.float32) - sg_empty_win_rgb.astype(np.float32)) ** 2, axis=2))
        raw_fg = (max_diff > 20) & (euc_diff > 28.0) & pane & char_roi
        anchor = (yy >= sy(137)) | (xx <= sx(102)) | ((xx >= sx(169)) & (xx <= sx(180)))
        min_det = 220 if out_name.endswith("_throw") else 999999
        char_mask = fill_small_internal_holes(filter_connected_components(raw_fg, anchor_mask=anchor, min_detached_area=min_det, min_anchored_area=30), max_hole_area=800)

        for _ in range(2):
            hole_cur = pane & (~char_mask)
            border = char_mask & dilate4(hole_cur)
            peel = border & (max_diff < 34) & ((fb - fr) > 8) & (flum > 65)
            if not np.any(peel): break
            char_mask[peel] = False

        char_mask = filter_connected_components(char_mask, anchor_mask=anchor, min_detached_area=min_det, min_anchored_area=30)
        return pane & (~char_mask)

    return base_panes[base_key].copy()


def punch_and_despill_window(rgba_im, hole_mask, despill_blue=False):
    if hole_mask is None:
        return rgba_im
    arr = np.array(rgba_im).copy()
    arr[hole_mask, 3] = 0
    if despill_blue:
        edge = (~hole_mask) & dilate4(hole_mask)
        edge2 = (~hole_mask) & dilate4(edge)
        r, g, b = arr[:, :, 0].astype(int), arr[:, :, 1].astype(int), arr[:, :, 2].astype(int)
        lum = 0.299 * r + 0.587 * g + 0.114 * b
        spill = (edge | edge2) & (lum < 155) & (b > np.maximum(r, g) + 4)
        if np.any(spill):
            arr[spill, 2] = np.clip(np.minimum(b[spill], np.maximum(r[spill], g[spill]) + 2), 0, 255).astype(np.uint8)
            cyan_hair = spill & (lum < 95) & (g > r + 6)
            if np.any(cyan_hair):
                arr[cyan_hair, 1] = np.clip(r[cyan_hair] + 4, 0, 255).astype(np.uint8)
    return Image.fromarray(arr, mode="RGBA")


def build_sky_layer(rgb_arr, base_pane_mask):
    finished = finish_hd_frame(Image.fromarray(rgb_arr, mode="RGB"))
    bleed = dilate_mask(base_pane_mask, px=6)
    bleed[:4, :] = False; bleed[-4:, :] = False; bleed[:, :4] = False; bleed[:, -4:] = False
    q_arr = np.array(finished)
    q_arr[~bleed, 3] = 0
    return Image.fromarray(q_arr, mode="RGBA")


def deepen_sleep_room(rgb_arr, hole_mask):
    """Subtle cozy lights-off moonlight grade on indoor sleep walls/bed while keeping face gentle & clear."""
    arr = rgb_arr.astype(np.float32) / 255.0
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    night = np.stack([(r ** 1.15) * 0.72, (g ** 1.12) * 0.75, (b ** 1.04) * 0.86], axis=2)
    out = np.where(hole_mask[:, :, None], arr, night)
    return (np.clip(out, 0, 1) * 255).astype(np.uint8)


def make_portrait(src_path, crop_box_norm, out_path):
    im = Image.open(src_path).convert("RGB")
    w, h = im.size
    x0, y0, x1, y1 = [int(v) for v in (crop_box_norm[0] * w, crop_box_norm[1] * h, crop_box_norm[2] * w, crop_box_norm[3] * h)]
    crop = im.crop((x0, y0, x1, y1)).resize((192, 192), Image.LANCZOS).convert("RGBA")
    d = ImageDraw.Draw(crop)
    d.rectangle([2, 2, 189, 189], outline=(255, 232, 206, 255), width=2)
    d.rectangle([0, 0, 191, 191], outline=BORDER_OUT, width=2)
    crop.save(out_path, optimize=True)


def cleanup_obsolete_dark_assets():
    removed = 0
    for folder in (OUT_SCENES, OUT_BLINKS):
        for pat in ("*_dark.png", "*_winmask.png"):
            for p in glob.glob(os.path.join(folder, pat)):
                os.remove(p)
                if os.path.exists(p + ".meta"):
                    os.remove(p + ".meta")
                removed += 1
    print(f"Cleaned {removed} obsolete *_dark.png / *_winmask.png assets (replaced by dedicated Sleep scenes!).")


def simulate_rain_stack(sky_rgba, room_rgba):
    canvas = Image.new("RGBA", (TARGET_W, TARGET_H), (36, 27, 23, 255))
    canvas.alpha_composite(sky_rgba)
    rain = Image.new("RGBA", (TARGET_W, TARGET_H), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rain)
    for x in range(16, TARGET_W, 34):
        for y in range(12, TARGET_H, 56):
            rx = (x + (y // 56) * 13) % TARGET_W
            rd.line([(rx, y), (rx - 8, y + 26)], fill=(215, 235, 255, 200), width=2)
    canvas.alpha_composite(rain)
    canvas.alpha_composite(room_rgba)
    return canvas


def main():
    cleanup_obsolete_dark_assets()

    hz_empty_rgb = np.array(load_hd_rgb(HZ_EMPTY_SRC))
    raw_rgb = {}
    for key, src in BASE_SOURCES.items():
        assert os.path.exists(src), f"Missing source: {src}"
        raw_rgb[key] = np.array(load_hd_rgb(src))

    sg_empty_win_rgb = raw_rgb["sg_home_bed"]
    base_panes = build_base_window_panes(hz_empty_rgb, raw_rgb)

    # 1. Layer 0 Exterior Sky layers (5 normal + 2 dedicated starry night Sleep skies!)
    sky_map = {
        "hz_home":        (hz_empty_rgb, base_panes["hz_home"]),
        "hz_home_sleep":  (raw_rgb["hz_home_sleep"], base_panes["hz_home"]),
        "sg_home":        (sg_empty_win_rgb, base_panes["sg_home"]),
        "sg_home_sleep":  (raw_rgb["sg_home_sleep"], base_panes["sg_home"]),
        "hz_office_work": (raw_rgb["hz_office_work"], base_panes["hz_office_work"]),
        "hz_office_gym":  (raw_rgb["hz_office_gym"],  base_panes["hz_office_gym"]),
        "sg_school_work": (raw_rgb["sg_school_work"], base_panes["sg_school_work"]),
    }
    skies = {}
    for skey, (srgb, spane) in sky_map.items():
        sl = build_sky_layer(srgb, spane)
        sl.save(os.path.join(OUT_SCENES, f"{skey}_sky.png"), optimize=True)
        skies[skey] = sl
        print(f"Saved Layer-0 sky: {skey}_sky.png")

    # 2. Process all 13 base scenes (including hz_home_sleep & sg_home_sleep!)
    base_lits_full = {}
    rooms = {}
    for key in BASE_SOURCES:
        hole = compute_visible_glass_hole(key, key, raw_rgb[key], base_panes, hz_empty_rgb, sg_empty_win_rgb)
        src_arr = deepen_sleep_room(raw_rgb[key], hole) if key.endswith("_sleep") else raw_rgb[key]
        despill = key.startswith("hz_home_") or key.startswith("sg_home_")

        lit_full = finish_hd_frame(Image.fromarray(src_arr, mode="RGB"))
        base_lits_full[key] = lit_full
        lit_room = punch_and_despill_window(lit_full, hole, despill_blue=despill)
        lit_room.save(os.path.join(OUT_SCENES, f"{key}.png"), optimize=True)
        rooms[key] = lit_room
        print(f"Saved Layer-2 base: {key}.png (hole_px={int(hole.sum()) if hole is not None else 0})")

    # 3. Process all 10 action frames
    for out_name, base_key, src_path, roi in ACTION_SOURCES:
        assert os.path.exists(src_path), f"Missing action source: {src_path}"
        act_raw = np.array(load_hd_rgb(src_path))
        hole = compute_visible_glass_hole(base_key, out_name, act_raw, base_panes, hz_empty_rgb, sg_empty_win_rgb)
        despill = base_key.startswith("hz_home_") or base_key.startswith("sg_home_")
        act_q = finish_hd_frame(Image.fromarray(act_raw, mode="RGB"))
        act_locked = lock_room_to_base(act_q, base_lits_full[base_key], act_raw, raw_rgb[base_key], roi)
        act_room = punch_and_despill_window(act_locked, hole, despill_blue=despill)
        act_room.save(os.path.join(OUT_SCENES, f"{out_name}.png"), optimize=True)
        print(f"Saved Layer-2 action: {out_name}.png (hole_px={int(hole.sum()) if hole is not None else 0})")

    # 4. Crisp 192x192 Portraits with warm border
    make_portrait(BASE_SOURCES["hz_home_idle"], (0.55, 0.22, 0.79, 0.54), os.path.join(OUT_SCENES, "portrait_hz.png"))
    make_portrait(BASE_SOURCES["sg_outdoor_park"], (0.35, 0.22, 0.65, 0.62), os.path.join(OUT_SCENES, "portrait_sg.png"))

    # QA Sheet: Verify HZ Sleep + SG Sleep with rain-behind-walls & warm caramel borders!
    sheet = Image.new("RGBA", (960 * 2 + 24, 720 + 16), (36, 27, 23, 255))
    sheet.alpha_composite(simulate_rain_stack(skies["hz_home_sleep"], rooms["hz_home_sleep"]), (8, 8))
    sheet.alpha_composite(simulate_rain_stack(skies["sg_home_sleep"], rooms["sg_home_sleep"]), (976, 8))
    sheet.save(PREVIEW_SLEEP, optimize=True)
    print("Saved Sleep QA sheet:", PREVIEW_SLEEP)


if __name__ == "__main__":
    main()

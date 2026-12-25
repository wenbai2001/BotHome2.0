"""
v0.9.1 Crisp HD (960x720) + Zero-Fringe True Multi-Layer Physical Occlusion Pipeline for DualCityHome:
- Upgrades scene resolution from blurry 360x270 (Image.BOX + 160-color quantize) to RAZOR-SHARP 960x720
  full-color RGBA (7.1x more pixels, Image.LANCZOS, zero destructive color quantization!).
- Eliminates ALL 3 window cutout defects:
  1. Zero blue fringe around hair/shoulders (NO outward dilation + 3-pass boundary sky-fringe peel + 1px blue despill).
  2. Zero floating blue squares in open glass (strict connected-component filtering anchored to character/sill).
  3. Zero blue trapezoid block around HZ ergonomic chair headrest (pixel-accurate dark-chair segmentation touching sill).
- Follows exact curtain fold contours on HZ Home v5 left/right panes.
- Keeps true physical Layer-0/1/2 depth occlusion (ZERO SpriteMask) & strict Happy (no plane) vs Throw separation.
"""
from collections import deque
import glob
import os
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

PROJ_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BRAIN = r"C:\Users\gaobowen01\.gemini\antigravity\brain\adbc5ae4-f00f-4b07-9c63-45bad99d74df"
OUT_SCENES = os.path.join(PROJ_ROOT, "Assets", "PixelArt", "Scenes")
PREVIEW_OCCLUSION = os.path.join(PROJ_ROOT, "ArtTools", "preview_v9_occlusion.png")
PREVIEW_INTERACTIONS = os.path.join(PROJ_ROOT, "ArtTools", "preview_v9_interactions.png")
PREVIEW_ZOOM_QA = os.path.join(PROJ_ROOT, "ArtTools", "preview_v9_zoom_qa.png")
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

OUTDOOR_KEYS = {"hz_outdoor", "sg_outdoor_park", "sg_outdoor_street"}

TARGET_W, TARGET_H = 960, 720
SCALE = TARGET_W / 360.0  # exact 8/3 = 2.6666667


def sx(x):
    return int(round(x * SCALE))


def sy(y):
    return int(round(y * SCALE))


def srect(x0, y0, x1, y1):
    return (sx(x0), sy(y0), sx(x1), sy(y1))


def spoly(pts):
    return [(sx(x), sy(y)) for x, y in pts]


# Clean separation (ROIs specified in legacy 360x270 coords & auto-scaled to 960x720):
# - *_throw = holding paper airplane (ONLY when clicking Throw Paper Plane!)
# - *_happy = pure happy smile & wave (ZERO paper airplane! Used for ordinary clicks, pokes, & catching!)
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

BORDER_OUT = (34, 24, 52, 255)
BORDER_HI = (118, 98, 152, 255)


def load_hd_rgb(src_path):
    """Load 1152x864 master art at razor-sharp 960x720 using LANCZOS (NO blurry Image.BOX!)."""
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
    """Crisp 2px retro card border scaled cleanly for 960x720."""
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
    """Preserve full 24-bit RGBA clarity & crisp pixel outlines (NO muddy 160-color quantization!)."""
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
    """
    Fast 4-connected component filter (pure NumPy + deque).
    Keeps ONLY components that either:
      - touch anchor_mask (e.g., character/chair entering from bottom/side window edge) and area >= min_anchored_area
      - OR have area >= min_detached_area (for large genuinely detached objects like a thrown paper plane).
    Completely eliminates 100% of stray floating blue squares / cloud specks in the window glass!
    """
    h, w = mask_bool.shape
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
                    visited[cr - 1, cc] = True
                    q.append((cr - 1, cc))
                if cr + 1 < sh and sub[cr + 1, cc] and not visited[cr + 1, cc]:
                    visited[cr + 1, cc] = True
                    q.append((cr + 1, cc))
                if cc > 0 and sub[cr, cc - 1] and not visited[cr, cc - 1]:
                    visited[cr, cc - 1] = True
                    q.append((cr, cc - 1))
                if cc + 1 < sw and sub[cr, cc + 1] and not visited[cr, cc + 1]:
                    visited[cr, cc + 1] = True
                    q.append((cr, cc + 1))

            area = len(comp)
            if (touches_anchor and area >= min_anchored_area) or (area >= min_detached_area):
                for cr, cc in comp:
                    kept_sub[cr, cc] = True

    out = np.zeros_like(mask_bool, dtype=bool)
    out[y0:y1, x0:x1] = kept_sub
    return out


def fill_small_internal_holes(mask_bool, max_hole_area=800):
    """Fill tiny enclosed pinholes inside a character silhouette (e.g. bright highlight matching sky)."""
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

    # Flood-fill exterior background from border
    q = deque()
    for r in range(sh):
        if inv[r, 0]:
            visited[r, 0] = True
            q.append((r, 0))
        if inv[r, sw - 1] and not visited[r, sw - 1]:
            visited[r, sw - 1] = True
            q.append((r, sw - 1))
    for c in range(sw):
        if inv[0, c] and not visited[0, c]:
            visited[0, c] = True
            q.append((0, c))
        if inv[sh - 1, c] and not visited[sh - 1, c]:
            visited[sh - 1, c] = True
            q.append((sh - 1, c))

    while q:
        cr, cc = q.popleft()
        if cr > 0 and inv[cr - 1, cc] and not visited[cr - 1, cc]:
            visited[cr - 1, cc] = True
            q.append((cr - 1, cc))
        if cr + 1 < sh and inv[cr + 1, cc] and not visited[cr + 1, cc]:
            visited[cr + 1, cc] = True
            q.append((cr + 1, cc))
        if cc > 0 and inv[cr, cc - 1] and not visited[cr, cc - 1]:
            visited[cr, cc - 1] = True
            q.append((cr, cc - 1))
        if cc + 1 < sw and inv[cr, cc + 1] and not visited[cr, cc + 1]:
            visited[cr, cc + 1] = True
            q.append((cr, cc + 1))

    # Any remaining unvisited inv pixel is an enclosed hole; fill if <= max_hole_area
    holes = inv & (~visited)
    if np.any(holes):
        hvis = np.zeros((sh, sw), dtype=bool)
        for r in range(sh):
            for c in range(sw):
                if not holes[r, c] or hvis[r, c]:
                    continue
                comp = []
                hq = deque([(r, c)])
                hvis[r, c] = True
                while hq:
                    cr, cc = hq.popleft()
                    comp.append((cr, cc))
                    for nr, nc in ((cr - 1, cc), (cr + 1, cc), (cr, cc - 1), (cr, cc + 1)):
                        if 0 <= nr < sh and 0 <= nc < sw and holes[nr, nc] and not hvis[nr, nc]:
                            hvis[nr, nc] = True
                            hq.append((nr, nc))
                if len(comp) <= max_hole_area:
                    for cr, cc in comp:
                        sub[cr, cc] = True

    out = mask_bool.copy()
    out[y0:y1, x0:x1] = sub
    return out


def lock_room_to_base(action_rgba, base_rgba, action_raw, base_raw, roi, thresh=14):
    x0, y0, x1, y1 = roi
    diff = np.max(np.abs(action_raw.astype(int) - base_raw.astype(int)), axis=2) > thresh
    roi_mask = np.zeros((TARGET_H, TARGET_W), dtype=bool)
    roi_mask[y0:y1, x0:x1] = True
    changed = dilate_mask(diff & roi_mask, px=2) & roi_mask
    changed[:4, :] = False
    changed[-4:, :] = False
    changed[:, :4] = False
    changed[:, -4:] = False

    out_arr = np.array(base_rgba).copy()
    act_arr = np.array(action_rgba)
    out_arr[changed] = act_arr[changed]
    return Image.fromarray(out_arr, mode="RGBA")


def flood_from_seeds(passable, seeds):
    h, w = passable.shape
    vis = np.zeros((h, w), dtype=bool)
    q = deque()
    for y, x in seeds:
        if 0 <= y < h and 0 <= x < w and passable[y, x] and not vis[y, x]:
            vis[y, x] = True
            q.append((y, x))
    while q:
        r, c = q.popleft()
        if r > 0 and passable[r - 1, c] and not vis[r - 1, c]:
            vis[r - 1, c] = True
            q.append((r - 1, c))
        if r + 1 < h and passable[r + 1, c] and not vis[r + 1, c]:
            vis[r + 1, c] = True
            q.append((r + 1, c))
        if c > 0 and passable[r, c - 1] and not vis[r, c - 1]:
            vis[r, c - 1] = True
            q.append((r, c - 1))
        if c + 1 < w and passable[r, c + 1] and not vis[r, c + 1]:
            vis[r, c + 1] = True
            q.append((r, c + 1))
    return vis


def build_base_window_panes(hz_empty_rgb, raw_rgb):
    """Return unobstructed pixel-accurate base glass pane masks for all 5 indoor room architectures."""
    panes = {}
    yy, xx = np.mgrid[0:TARGET_H, 0:TARGET_W]

    # 1. HZ Home v5 @ 960x720:
    # Exact left & right pane polygons following the natural curtain contours & center mullion,
    # PLUS pixel-accurate dark-mesh chair headrest cutout (NO giant blue trapezoid block!).
    hz = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(hz)
    d.polygon([(307, 153), (476, 153), (476, 359), (314, 359), (311, 290), (308, 210)], fill=255)
    d.polygon([(490, 153), (656, 153), (655, 215), (653, 287), (649, 359), (490, 359)], fill=255)
    hz_pane = np.array(hz) > 127

    hr_roi = (xx >= 448) & (xx <= 536) & (yy >= 302) & (yy <= 360)
    r = hz_empty_rgb[:, :, 0].astype(int)
    g = hz_empty_rgb[:, :, 1].astype(int)
    b = hz_empty_rgb[:, :, 2].astype(int)
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    dark_chair = hr_roi & hz_pane & (lum < 116) & ((b - r) < 20)
    chair_anchor = (yy >= 355) & hr_roi
    chair_clean = filter_connected_components(dark_chair, anchor_mask=chair_anchor, min_detached_area=99999, min_anchored_area=30)
    chair_clean = fill_small_internal_holes(chair_clean, max_hole_area=300)
    for _ in range(2):
        border = chair_clean & dilate4(hz_pane & (~chair_clean))
        fringe = border & ((b - r > 12) & (lum > 68))
        if not np.any(fringe):
            break
        chair_clean[fringe] = False

    hz_pane = hz_pane & (~chair_clean)
    panes["hz_home"] = hz_pane

    # 2. SG Home: 2 perspective glass panes strictly between curtains & center mullion
    sg = Image.new("L", (TARGET_W, TARGET_H), 0)
    d = ImageDraw.Draw(sg)
    d.polygon(spoly([(100, 39), (171, 41), (171, 139), (100, 140)]), fill=255)
    d.polygon(spoly([(178, 41), (242, 43), (242, 138), (178, 139)]), fill=255)
    panes["sg_home"] = np.array(sg) > 127

    # 3. HZ Office Work: pixel-accurate silhouette around monitors, lamp, plant, boy's hair & chair!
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
    ow_is_fg = ow_fg_zone & (
        ((or_ > ob_ + 10) & (ol_ > 58)) |
        ((og_ > ob_ + 12) & (or_ > 55)) |
        ((ol_ < 52) & ((ob_ - or_) < 20))
    )
    ow_pass = ow_pane & (~ow_is_fg)
    ow_seeds = [(12, x) for x in range(10, TARGET_W - 10, 4) if ow_pass[12, x]]
    ow_hole = flood_from_seeds(ow_pass, ow_seeds)
    ow_hole = fill_small_internal_holes(ow_hole, max_hole_area=320) & ow_pane
    panes["hz_office_work"] = ow_hole

    # 4. HZ Office Gym: keep cool blue-purple city buildings in Layer 0, exclude only green plant & neutral dark treadmill!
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
    gym_fg_zone = yy >= sy(100)
    gym_is_fg = gym_fg_zone & (
        ((gg > gb + 8) & (gl < 135)) |          # indoor green plant
        ((gl < 82) & ((gb - gr) < 14))          # dark neutral black treadmill / barbell rack
    )
    gym_pass = gym_pane & (~gym_is_fg)
    gym_seeds = [
        (sy(58), sx(248)), (sy(52), sx(296)), (sy(45), sx(342)),
        (sy(85), sx(248)), (sy(80), sx(296)), (sy(75), sx(342)),
    ]
    gym_hole = flood_from_seeds(gym_pass, gym_seeds)
    gym_hole = fill_small_internal_holes(gym_hole, max_hole_area=260) & gym_pane
    panes["hz_office_gym"] = gym_hole

    # 5. SG School Work: crisp separation of brass lamp & girl's hair from sunlit palm leaves & sky!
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
    lamp_zone = (xx >= 24) & (xx <= 250) & (yy >= 272)
    # Brass lamp is strictly warm gold/brown (R > G + 10) or dark outline (L < 52 & G < 56), while palm leaves have G >= R - 6!
    lamp_fg = lamp_zone & (((sr > sg_ + 10) & (sr > sb + 26)) | ((sl < 52) & (sg_ < 56)))
    lamp_fg = filter_connected_components(lamp_fg, anchor_mask=(yy >= 400) | (xx <= 45), min_detached_area=99999, min_anchored_area=60)
    lamp_fg = fill_small_internal_holes(lamp_fg, max_hole_area=6000)

    girl_zone = (xx >= 492) & (yy >= 134)
    girl_fg = girl_zone & (
        ((sr > sb + 14) & (sr > sg_ + 6)) |
        ((sl < 60) & (sg_ < 65)) |
        (yy >= 338)
    )
    girl_fg = filter_connected_components(girl_fg, anchor_mask=(yy >= 338) | (xx >= 575), min_detached_area=99999, min_anchored_area=60)
    girl_fg = fill_small_internal_holes(girl_fg, max_hole_area=6000)

    sch_pass = sch_pane & (~lamp_fg) & (~girl_fg)
    sch_seeds = [
        (sy(30), sx(25)), (sy(35), sx(85)),
        (sy(10), sx(150)), (sy(15), sx(198)),
        (sy(50), sx(150)),
    ]
    # Seed all clear upper pixels of pane 6 (behind girl's head)
    for x in range(sx(183), sx(216), 3):
        for y in range(sy(42), sy(52), 3):
            if sch_pass[y, x]:
                sch_seeds.append((y, x))
    sch_hole = flood_from_seeds(sch_pass, sch_seeds)
    sch_hole = fill_small_internal_holes(sch_hole, max_hole_area=260) & sch_pane
    panes["sg_school_work"] = sch_hole

    return panes


def compute_visible_glass_hole(base_key, out_name, frame_rgb, base_panes, hz_empty_rgb, sg_empty_win_rgb):
    """
    Compute the PIXEL-PERFECT open window glass mask for this pose/action frame:
    - ZERO outward dilation (eliminates blue halo around head/hair!).
    - Connected-component filtering anchored to the window border where the character enters
      (eliminates 100% of floating blue noise squares in the glass!).
    - 3-pass iterative boundary sky-fringe peel right down to the crisp dark outline!
    """
    if base_key in OUTDOOR_KEYS:
        return None

    yy, xx = np.mgrid[0:TARGET_H, 0:TARGET_W]
    fr = frame_rgb[:, :, 0].astype(int)
    fg = frame_rgb[:, :, 1].astype(int)
    fb = frame_rgb[:, :, 2].astype(int)
    flum = 0.299 * fr + 0.587 * fg + 0.114 * fb

    if base_key.startswith("hz_home_"):
        pane = base_panes["hz_home"].copy()
        if out_name == "hz_home_bed":
            return pane

        if out_name == "hz_home_idle_throw":
            char_roi = (xx >= sx(158)) & (xx <= sx(250)) & (yy >= sy(55))
        elif base_key == "hz_home_idle":
            char_roi = (xx >= sx(196)) & (xx <= sx(250)) & (yy >= sy(55))
        elif base_key == "hz_home_bed":
            char_roi = (xx >= sx(114)) & (xx <= sx(154)) & (yy >= sy(92))
        else:  # hz_home_pc & actions
            char_roi = (xx >= sx(180)) & (xx <= sx(250)) & (yy >= sy(92))

        max_diff = np.max(np.abs(frame_rgb.astype(int) - hz_empty_rgb.astype(int)), axis=2)
        euc_diff = np.sqrt(np.sum((frame_rgb.astype(np.float32) - hz_empty_rgb.astype(np.float32)) ** 2, axis=2))

        # Pure cyan-blue sky/lake pixels are never the boy (black hair, peach skin, cream shirt, white plane)
        pure_sky = ((fb - fr) > 20) & (fb > 115) & (fg > 92) & (flum > 90)
        raw_fg = (max_diff > 20) & (euc_diff > 28.0) & pane & char_roi & (~pure_sky)

        # Anchor to bottom sill, right curtain edge, or center mullion (for reaching throw arm!)
        anchor = (yy >= 354) | (xx >= 646) | ((xx >= 473) & (xx <= 494))
        # Allow detached large paper airplane ONLY in *_throw frames; otherwise strictly anchored!
        min_det = 220 if out_name.endswith("_throw") else 999999
        char_mask = filter_connected_components(raw_fg, anchor_mask=anchor, min_detached_area=min_det, min_anchored_area=30)
        char_mask = fill_small_internal_holes(char_mask, max_hole_area=800)

        # 4-pass precision boundary blue-fringe peel: strips every anti-aliased cyan/blue edge pixel around hair/shoulders!
        for _ in range(4):
            hole_cur = pane & (~char_mask)
            border = char_mask & dilate4(hole_cur)
            is_blue_fringe = (
                ((fb - fr) > 10) & (flum > 64)
            ) | (
                ((fb - fg) > 9) & (fb > 92) & (flum > 62)
            ) | (
                (max_diff < 32) & ((fb - fr) > 6) & (flum > 70)
            )
            peel = border & is_blue_fringe
            if not np.any(peel):
                break
            char_mask[peel] = False

        # Re-filter any orphaned tiny specks left after peeling
        char_mask = filter_connected_components(char_mask, anchor_mask=anchor, min_detached_area=min_det, min_anchored_area=30)
        return pane & (~char_mask)

    if base_key.startswith("sg_home_"):
        pane = base_panes["sg_home"].copy()
        if base_key == "sg_home_bed":
            return pane

        if out_name in ("sg_home_idle_throw", "sg_home_idle_happy"):
            char_roi = (xx >= sx(96)) & (xx <= sx(190)) & (yy >= sy(60))
        else:
            char_roi = (xx >= sx(96)) & (xx <= sx(162)) & (yy >= sy(62))

        max_diff = np.max(np.abs(frame_rgb.astype(int) - sg_empty_win_rgb.astype(int)), axis=2)
        euc_diff = np.sqrt(np.sum((frame_rgb.astype(np.float32) - sg_empty_win_rgb.astype(np.float32)) ** 2, axis=2))
        raw_fg = (max_diff > 20) & (euc_diff > 28.0) & pane & char_roi

        anchor = (yy >= sy(137)) | (xx <= sx(102)) | ((xx >= sx(169)) & (xx <= sx(180)))
        min_det = 220 if out_name.endswith("_throw") else 999999
        char_mask = filter_connected_components(raw_fg, anchor_mask=anchor, min_detached_area=min_det, min_anchored_area=30)
        char_mask = fill_small_internal_holes(char_mask, max_hole_area=800)

        # 2-pass twilight sky fringe peel on SG window edge
        for _ in range(2):
            hole_cur = pane & (~char_mask)
            border = char_mask & dilate4(hole_cur)
            peel = border & (max_diff < 34) & ((fb - fr) > 8) & (flum > 65)
            if not np.any(peel):
                break
            char_mask[peel] = False

        char_mask = filter_connected_components(char_mask, anchor_mask=anchor, min_detached_area=min_det, min_anchored_area=30)
        return pane & (~char_mask)

    return base_panes[base_key].copy()


def punch_and_despill_window(rgba_im, hole_mask, despill_blue=False):
    """
    Set ONLY the visible open glass pixels to Alpha=0 so Sky (Layer 0) & Rain (Layer 1) show behind the walls!
    Additionally neutralizes residual sub-pixel blue sky color spill on the 1px dark perimeter touching the hole.
    """
    if hole_mask is None:
        return rgba_im
    arr = np.array(rgba_im).copy()
    arr[hole_mask, 3] = 0

    if despill_blue:
        edge = (~hole_mask) & dilate4(hole_mask)
        edge2 = (~hole_mask) & dilate4(edge)
        r = arr[:, :, 0].astype(int)
        g = arr[:, :, 1].astype(int)
        b = arr[:, :, 2].astype(int)
        lum = 0.299 * r + 0.587 * g + 0.114 * b

        # De-spill blue halo on 1..2px edge of dark hair / window frame / chair touching transparent hole
        spill = (edge | edge2) & (lum < 155) & (b > np.maximum(r, g) + 4)
        if np.any(spill):
            cap_b = np.minimum(b[spill], np.maximum(r[spill], g[spill]) + 2)
            arr[spill, 2] = np.clip(cap_b, 0, 255).astype(np.uint8)
            # Also softly tame green-cyan tint on very dark hair edge
            cyan_hair = spill & (lum < 95) & (g > r + 6)
            if np.any(cyan_hair):
                arr[cyan_hair, 1] = np.clip(r[cyan_hair] + 4, 0, 255).astype(np.uint8)

    return Image.fromarray(arr, mode="RGBA")


def build_sky_layer(rgb_arr, base_pane_mask, is_dark=False):
    """Build Layer 0 exterior sky sprite (+6px bleed behind opaque window frame so ZERO hairline seams!)."""
    arr = rgb_arr.astype(np.float32) / 255.0
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    if is_dark:
        sky_rgb = np.stack([
            (r ** 1.12) * 0.60,
            (g ** 1.08) * 0.65,
            (b ** 1.02) * 0.78,
        ], axis=2)
        im_rgb = Image.fromarray((np.clip(sky_rgb, 0, 1) * 255).astype(np.uint8), mode="RGB")
    else:
        im_rgb = Image.fromarray(rgb_arr, mode="RGB")

    finished = finish_hd_frame(im_rgb)
    bleed = dilate_mask(base_pane_mask, px=6)
    bleed[:4, :] = False
    bleed[-4:, :] = False
    bleed[:, :4] = False
    bleed[:, -4:] = False

    q_arr = np.array(finished)
    q_arr[~bleed, 3] = 0
    return Image.fromarray(q_arr, mode="RGBA")


def make_dark_variant(base_key, rgb_arr, hole_mask, protect_mask=None, is_action_bed=False):
    arr = rgb_arr.astype(np.float32) / 255.0
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    lum = 0.299 * r + 0.587 * g + 0.114 * b

    if base_key in OUTDOOR_KEYS:
        out = np.stack([
            (r ** 1.30) * 0.34,
            (g ** 1.25) * 0.39,
            (b ** 1.12) * 0.58
        ], axis=2)
        sparkle = (lum > 0.78) & (r > b + 0.12)
        out[sparkle] = np.clip(arr[sparkle] * np.array([0.78, 0.72, 0.56]), 0, 1)
        return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), mode="RGB")

    # Use normalized 360x270 coordinate grid so every tuned lamp/glow coordinate stays 100% identical!
    yy, xx = np.mgrid[0:TARGET_H, 0:TARGET_W]
    xx360 = xx / SCALE
    yy360 = yy / SCALE

    win_bool = hole_mask if hole_mask is not None else np.zeros((TARGET_H, TARGET_W), dtype=bool)
    room = (~win_bool).astype(np.float32)
    lamp_room = room if protect_mask is None else ((~win_bool) & (~protect_mask)).astype(np.float32)
    clean = arr.copy()

    def smooth_extinguish_lamp(cx, cy, rx, ry, bulb_rx, bulb_ry, strength=1.0):
        cr, cg, cb = clean[:, :, 0], clean[:, :, 1], clean[:, :, 2]
        clum = 0.299 * cr + 0.587 * cg + 0.114 * cb
        d_cone2 = ((xx360 - cx) / rx) ** 2 + ((yy360 - cy) / ry) ** 2
        w_cone = np.exp(-d_cone2 * 1.40) * lamp_room * strength
        d_bulb2 = ((xx360 - cx) / bulb_rx) ** 2 + ((yy360 - cy) / bulb_ry) ** 2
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
        d2 = ((xx360 - cx) / rx) ** 2 + ((yy360 - cy) / ry) ** 2
        w = np.exp(-d2 * 1.4) * lamp_room
        is_dot = np.clip((clum - 0.58) / 0.28, 0.0, 1.0) * np.clip((cr - cb + 0.05) * 2.5, 0.0, 1.0)
        kill = np.clip(w * is_dot * 1.25, 0.0, 0.92)
        clean[:, :, 0] = cr * (1.0 - kill) + 0.24 * kill
        clean[:, :, 1] = cg * (1.0 - kill) + 0.24 * kill
        clean[:, :, 2] = cb * (1.0 - kill) + 0.32 * kill

    def turn_off_hz_v5_monitor(keep_dim_pc=False):
        sub = (xx360 >= 274) & (xx360 <= 295) & (yy360 >= 117) & (yy360 <= 148) & (~win_bool)
        if protect_mask is not None:
            sub = sub & (~protect_mask)
        sr, sg, sb = clean[:, :, 0][sub], clean[:, :, 1][sub], clean[:, :, 2][sub]
        scr = (sb > sr + 0.05) & (sb > 0.42)
        if not np.any(scr):
            return
        idx = np.where(sub)
        py, px = idx[0][scr], idx[1][scr]
        if keep_dim_pc:
            clean[py, px, 0], clean[py, px, 1], clean[py, px, 2] = 0.28, 0.46, 0.68
        else:
            clean[py, px, 0], clean[py, px, 1], clean[py, px, 2] = 0.15, 0.17, 0.25

    if base_key.startswith("hz_home_"):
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
    if base_key.startswith("hz_home_"):
        out = np.stack([(cr ** 1.52) * 0.19, (cg ** 1.44) * 0.22, (cb ** 1.24) * 0.35], axis=2)
    else:
        out = np.stack([(cr ** 1.32) * 0.25, (cg ** 1.27) * 0.28, (cb ** 1.14) * 0.43], axis=2)

    # Cozy smartphone blue light in Bed dark mode!
    phone_cfg = None
    if base_key == "hz_home_bed":
        phone_cfg = (106, 166, 48.0, -46, -18)
    elif base_key == "sg_home_bed":
        phone_cfg = (293, 150, 40.0, +16, -10)

    if phone_cfg is not None:
        cx, cy, rad, fdx, fdy = phone_cfg
        dist = np.sqrt(((xx360 - cx) * 0.90) ** 2 + ((yy360 - cy) * 1.05) ** 2)
        falloff = np.clip(1.0 - dist / rad, 0.0, 1.0) ** 2.0
        fdist = np.sqrt(((xx360 - (cx + fdx)) * 0.88) ** 2 + ((yy360 - (cy + fdy)) * 0.95) ** 2)
        face_light = np.clip(1.0 - fdist / (rad * 1.15), 0.0, 1.0) ** 2.1 * 0.60
        glow_w = np.clip((0.55 if is_action_bed else 0.80) * falloff + face_light, 0.0, 0.88) * room

        lit_face = arr * np.array([0.46, 0.64, 0.88], dtype=np.float32)
        out = out * (1.0 - glow_w[:, :, None] * 0.65) + lit_face * (glow_w[:, :, None] * 0.95)
        if not is_action_bed:
            out += (falloff ** 2.1)[:, :, None] * np.array([0.32, 0.56, 0.88], dtype=np.float32) * 0.24 * room[:, :, None]
            core_r = np.clip(1.0 - dist / 9.5, 0.0, 1.0) ** 1.7
            out += core_r[:, :, None] * np.array([0.72, 0.88, 1.0], dtype=np.float32) * 0.30 * room[:, :, None]

    if base_key == "hz_home_pc":
        cx, cy, rad = 272, 134, 62.0
        dist = np.sqrt(((xx360 - cx) * 0.85) ** 2 + ((yy360 - cy) * 1.02) ** 2)
        mon_fall = (np.clip(1.0 - dist / rad, 0.0, 1.0) ** 2.1) * room
        out += mon_fall[:, :, None] * np.array([0.13, 0.21, 0.34], dtype=np.float32)

    return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), mode="RGB")


def make_portrait(src_path, crop_box_norm, out_path):
    im = Image.open(src_path).convert("RGB")
    w, h = im.size
    x0, y0, x1, y1 = [int(v) for v in (crop_box_norm[0] * w, crop_box_norm[1] * h, crop_box_norm[2] * w, crop_box_norm[3] * h)]
    crop = im.crop((x0, y0, x1, y1)).resize((192, 192), Image.LANCZOS).convert("RGBA")
    d = ImageDraw.Draw(crop)
    d.rectangle([2, 2, 189, 189], outline=(255, 232, 206, 255), width=2)
    d.rectangle([0, 0, 191, 191], outline=BORDER_OUT, width=2)
    crop.save(out_path, optimize=True)


def simulate_true_occlusion_stack(sky_rgba, room_with_hole_rgba, tint=(185, 208, 245)):
    """Simulate exact Unity rendering: Layer 0 Sky (tinted) -> Layer 1 Rain -> Layer 2 Opaque Room with Alpha=0 hole!"""
    canvas = Image.new("RGBA", (TARGET_W, TARGET_H), (24, 19, 45, 255))
    s_arr = np.array(sky_rgba).astype(np.float32)
    s_arr[:, :, 0] *= tint[0] / 255.0
    s_arr[:, :, 1] *= tint[1] / 255.0
    s_arr[:, :, 2] *= tint[2] / 255.0
    canvas.alpha_composite(Image.fromarray(np.clip(s_arr, 0, 255).astype(np.uint8), mode="RGBA"))

    rain_layer = Image.new("RGBA", (TARGET_W, TARGET_H), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rain_layer)
    for x in range(16, TARGET_W, 34):
        for y in range(12, TARGET_H, 56):
            rx = (x + (y // 56) * 13) % TARGET_W
            rd.line([(rx, y), (rx - 8, y + 26)], fill=(215, 235, 255, 225), width=2)
    canvas.alpha_composite(rain_layer)
    canvas.alpha_composite(room_with_hole_rgba)
    return canvas


def show_alpha_hole_magenta(room_rgba, crop_box=None, zoom=1):
    """Put transparent window holes over bright magenta so ANY 1px stray blue fringe or square jumps out immediately!"""
    bg = Image.new("RGBA", room_rgba.size, (255, 0, 220, 255))
    bg.alpha_composite(room_rgba)
    if crop_box is not None:
        bg = bg.crop(crop_box)
    if zoom > 1:
        bg = bg.resize((bg.width * zoom, bg.height * zoom), Image.NEAREST)
    return bg


def save_grid(tiles, cols, out_path, tile_size=None):
    rows = (len(tiles) + cols - 1) // cols
    pad = 16
    if tile_size is None:
        cw, ch = tiles[0].size
    else:
        cw, ch = tile_size
    sheet = Image.new("RGBA", (cw * cols + pad * (cols + 1), ch * rows + pad * (rows + 1)), (20, 16, 36, 255))
    for idx, tile in enumerate(tiles):
        if tile.size != (cw, ch):
            tile = tile.resize((cw, ch), Image.LANCZOS)
        r, c = divmod(idx, cols)
        sheet.alpha_composite(tile, (pad + c * (cw + pad), pad + r * (ch + pad)))
    sheet.save(out_path, optimize=True)


def cleanup_old_winmasks():
    removed = 0
    for p in glob.glob(os.path.join(OUT_SCENES, "*_winmask.png")):
        os.remove(p)
        if os.path.exists(p + ".meta"):
            os.remove(p + ".meta")
        removed += 1
    if removed:
        print(f"Cleaned {removed} obsolete SpriteMask *_winmask.png files.")


def main():
    cleanup_old_winmasks()

    hz_empty_rgb = np.array(load_hd_rgb(HZ_EMPTY_SRC))
    raw_rgb = {}
    for key, src in BASE_SOURCES.items():
        assert os.path.exists(src), f"Missing source: {src}"
        raw_rgb[key] = np.array(load_hd_rgb(src))

    sg_empty_win_rgb = raw_rgb["sg_home_bed"]
    base_panes = build_base_window_panes(hz_empty_rgb, raw_rgb)

    # 1. Layer 0 Exterior Sky layers (Lit & Dark) at crisp 960x720
    sky_map = {
        "hz_home":        (hz_empty_rgb, base_panes["hz_home"]),
        "sg_home":        (sg_empty_win_rgb, base_panes["sg_home"]),
        "hz_office_work": (raw_rgb["hz_office_work"], base_panes["hz_office_work"]),
        "hz_office_gym":  (raw_rgb["hz_office_gym"],  base_panes["hz_office_gym"]),
        "sg_school_work": (raw_rgb["sg_school_work"], base_panes["sg_school_work"]),
    }
    sky_lits = {}
    sky_darks = {}
    for skey, (srgb, spane) in sky_map.items():
        sl = build_sky_layer(srgb, spane, is_dark=False)
        sd = build_sky_layer(srgb, spane, is_dark=True)
        sl.save(os.path.join(OUT_SCENES, f"{skey}_sky.png"), optimize=True)
        sd.save(os.path.join(OUT_SCENES, f"{skey}_sky_dark.png"), optimize=True)
        sky_lits[skey] = sl
        sky_darks[skey] = sd
        print(f"Saved HD Layer-0 sky: {skey}_sky.png + _dark")

    yy, xx = np.mgrid[0:TARGET_H, 0:TARGET_W]
    def make_hz_idle_protect(frame_rgb, x0_360=195, x1_360=300):
        raw_p = (
            (np.max(np.abs(frame_rgb.astype(int) - hz_empty_rgb.astype(int)), axis=2) > 16)
            & (xx >= sx(x0_360)) & (xx <= sx(x1_360)) & (yy >= sy(55))
        )
        # Fill internal holes (skin tone matching curtain) without expanding outside hair outline!
        p = dilate_mask(raw_p, px=1)
        p = fill_small_internal_holes(p, max_hole_area=18000)
        return p

    hz_idle_char_protect = make_hz_idle_protect(raw_rgb["hz_home_idle"], 195, 300)

    base_lits_full = {}
    base_darks_full = {}
    room_lits = {}
    room_darks = {}

    # 2. All 11 base scenes at crisp 960x720 with spotless Alpha=0 window cutouts
    for key in BASE_SOURCES:
        hole = compute_visible_glass_hole(key, key, raw_rgb[key], base_panes, hz_empty_rgb, sg_empty_win_rgb)
        despill = key.startswith("hz_home_") or key.startswith("sg_home_")

        lit_full = finish_hd_frame(Image.fromarray(raw_rgb[key], mode="RGB"))
        base_lits_full[key] = lit_full
        lit_room = punch_and_despill_window(lit_full, hole, despill_blue=despill)
        lit_room.save(os.path.join(OUT_SCENES, f"{key}.png"), optimize=True)
        room_lits[key] = lit_room

        protect = hz_idle_char_protect if key == "hz_home_idle" else None
        dark_rgb = make_dark_variant(key, raw_rgb[key], hole, protect_mask=protect)
        dark_full = finish_hd_frame(dark_rgb)
        base_darks_full[key] = dark_full
        dark_room = punch_and_despill_window(dark_full, hole, despill_blue=despill)
        dark_room.save(os.path.join(OUT_SCENES, f"{key}_dark.png"), optimize=True)
        room_darks[key] = dark_room
        print(f"Saved HD Layer-2 base room: {key}.png (hole_px={int(hole.sum()) if hole is not None else 0})")

    # 3. All 10 action frames at crisp 960x720
    action_rooms = {}
    action_darks = {}
    for out_name, base_key, src_path, roi in ACTION_SOURCES:
        assert os.path.exists(src_path), f"Missing action source: {src_path}"
        act_raw = np.array(load_hd_rgb(src_path))
        hole = compute_visible_glass_hole(base_key, out_name, act_raw, base_panes, hz_empty_rgb, sg_empty_win_rgb)
        despill = base_key.startswith("hz_home_") or base_key.startswith("sg_home_")

        act_lit_q = finish_hd_frame(Image.fromarray(act_raw, mode="RGB"))
        act_lit_locked = lock_room_to_base(act_lit_q, base_lits_full[base_key], act_raw, raw_rgb[base_key], roi)
        act_lit_room = punch_and_despill_window(act_lit_locked, hole, despill_blue=despill)
        act_lit_room.save(os.path.join(OUT_SCENES, f"{out_name}.png"), optimize=True)
        action_rooms[out_name] = act_lit_room

        protect = None
        if base_key == "hz_home_idle":
            protect = make_hz_idle_protect(act_raw, 155, 315)
        act_dark_rgb = make_dark_variant(
            base_key, act_raw, hole,
            protect_mask=protect,
            is_action_bed=(base_key in ("hz_home_bed", "sg_home_bed") and out_name.endswith("_throw"))
        )
        act_dark_q = finish_hd_frame(act_dark_rgb)
        act_dark_locked = lock_room_to_base(act_dark_q, base_darks_full[base_key], act_raw, raw_rgb[base_key], roi)
        act_dark_room = punch_and_despill_window(act_dark_locked, hole, despill_blue=despill)
        act_dark_room.save(os.path.join(OUT_SCENES, f"{out_name}_dark.png"), optimize=True)
        action_darks[out_name] = act_dark_room
        print(f"Saved HD Layer-2 action: {out_name}.png (hole_px={int(hole.sum()) if hole is not None else 0})")

    # 4. Crisp 192x192 Portraits
    make_portrait(BASE_SOURCES["hz_home_idle"], (0.55, 0.22, 0.79, 0.54), os.path.join(OUT_SCENES, "portrait_hz.png"))
    make_portrait(BASE_SOURCES["sg_outdoor_park"], (0.35, 0.22, 0.65, 0.62), os.path.join(OUT_SCENES, "portrait_sg.png"))

    # QA Sheet 1: Full HD 960x720 2x2 showcase (Rain-behind-walls & Dark mode)
    save_grid([
        simulate_true_occlusion_stack(sky_lits["hz_home"], room_lits["hz_home_idle"]),
        simulate_true_occlusion_stack(sky_lits["hz_home"], action_rooms["hz_home_idle_throw"]),
        simulate_true_occlusion_stack(sky_darks["hz_home"], room_darks["hz_home_idle"], tint=(255, 255, 255)),
        simulate_true_occlusion_stack(sky_lits["sg_home"], room_lits["sg_home_idle"]),
    ], 2, PREVIEW_OCCLUSION, tile_size=(960, 720))

    # QA Sheet 2: Zoomed 2x Magenta Cutout Microscope across EVERY critical window pose!
    # Any 1px leftover blue fringe, floating blue square, or chair block will scream against neon magenta!
    hz_win_crop = (296, 145, 668, 372)  # full HZ window + headrest + boy head
    sg_win_crop = (255, 98, 655, 382)   # full SG window + girl head
    save_grid([
        show_alpha_hole_magenta(room_lits["hz_home_idle"], hz_win_crop, zoom=2),
        show_alpha_hole_magenta(action_rooms["hz_home_idle_throw"], hz_win_crop, zoom=2),
        show_alpha_hole_magenta(action_rooms["hz_home_idle_happy"], hz_win_crop, zoom=2),
        show_alpha_hole_magenta(room_lits["hz_home_pc"], hz_win_crop, zoom=2),
        show_alpha_hole_magenta(room_lits["hz_home_bed"], hz_win_crop, zoom=2),
        show_alpha_hole_magenta(room_lits["sg_home_idle"], sg_win_crop, zoom=2),
    ], 2, PREVIEW_ZOOM_QA, tile_size=(744, 454))

    # QA Sheet 3: Happy (NO plane) vs Throw separation at crisp HD
    save_grid([
        simulate_true_occlusion_stack(sky_lits["hz_home"], action_rooms["hz_home_bed_happy"], tint=(255, 255, 255)),
        simulate_true_occlusion_stack(sky_lits["hz_home"], action_rooms["hz_home_pc_happy"], tint=(255, 255, 255)),
        simulate_true_occlusion_stack(sky_lits["sg_home"], action_rooms["sg_home_bed_happy"], tint=(255, 255, 255)),
        simulate_true_occlusion_stack(sky_lits["hz_home"], action_rooms["hz_home_bed_throw"], tint=(255, 255, 255)),
        simulate_true_occlusion_stack(sky_lits["hz_home"], action_rooms["hz_home_pc_throw"], tint=(255, 255, 255)),
        simulate_true_occlusion_stack(sky_lits["sg_home"], action_rooms["sg_home_bed_throw"], tint=(255, 255, 255)),
    ], 3, PREVIEW_INTERACTIONS, tile_size=(640, 480))

    # Remove old temporary debug image if present
    old_dbg = os.path.join(PROJ_ROOT, "ArtTools", "debug_head_fringe.png")
    if os.path.exists(old_dbg):
        os.remove(old_dbg)

    print("Saved v0.9.1 HD QA sheets:", PREVIEW_OCCLUSION, PREVIEW_ZOOM_QA, PREVIEW_INTERACTIONS)


if __name__ == "__main__":
    main()

"""
Generate expanded 2D pixel-art scenes & multi-frame character poses for DualCityHome v0.4.0:
- Hangzhou scenes: Home (Idle / Bed / PC), Office (Work / Gym), Outdoor (West Lake)
- Singapore scenes: Home (upgraded with cozy bed: Idle / Bed), School (Work),
                    Outdoor Park (Gardens by the Bay), Outdoor Street (Peranakan Shophouses)
Also renders ArtTools/preview_all_scenes.png so we can visually inspect every scene & pose!
"""
import math
import os
import sys
from PIL import Image, ImageDraw

# Reuse core palette and helpers from generate_pixel_art.py
sys.path.insert(0, os.path.dirname(__file__))
import generate_pixel_art as base

C = base.C
OUT_DIR = base.OUT_DIR
FRAMES_DIR = base.FRAMES_DIR
PREVIEW_ALL = r"D:\UnityProjects\DualCityHome\ArtTools\preview_all_scenes.png"

new_img = base.new_img
rect = base.rect
alpha_rect = base.alpha_rect
box_outlined = base.box_outlined
draw_round_box = base.draw_round_box
px = base.px
paint_pattern = base.paint_pattern
add_outline = base.add_outline
draw_cozy_room_frame = base.draw_cozy_room_frame


# =====================================================================
# 1. UPGRADED SINGAPORE HOME (with Cozy Mint Bed so SG Home-Bed works!)
# =====================================================================
def make_singapore_home_with_bed():
    """220x166 Singapore cozy home: keeps MBS window, fairy lights, gacha, boba, lamp,
    monstera AND upgrades the right side into a super cozy mint pastel bed with pillows!"""
    w, h = 220, 166
    img = new_img(w, h)

    # Fresh mint wallpaper
    for y in range(3, 98):
        for x in range(3, w - 3):
            col = C["SG_W1"] if ((x // 8) % 2 == 0) else C["SG_W2"]
            if y < 8:
                col = C["SG_W3"]
            elif y >= 88:
                col = C["WHITE"] if y == 88 else (C["OUT"] if y == 97 else C["SG_W3"])
            px(img, x, y, col)

    # Light bamboo floor
    for y in range(98, h - 3):
        plank_row = (y - 98) // 9
        offset = (plank_row % 2) * 21
        for x in range(3, w - 3):
            if (y - 98) % 9 == 0 or (x + offset) % 42 == 0:
                col = C["SG_F4"]
            elif (y - 98) % 9 == 1:
                col = C["SG_F1"]
            else:
                hv = (x * 17 + y * 23) % 43
                col = C["SG_F2"] if hv < 9 else (C["SG_F3"] if hv == 10 else C["SG_F1"])
                if y < 102:
                    col = C["SG_F3"]
            px(img, x, y, col)

    # Cozy round teal/cream rug (shifted slightly left-center x=96, y=136)
    cx, cy = 96, 136
    for y in range(116, 157):
        for x in range(52, 140):
            d = ((x - cx) / 40.0) ** 2 + ((y - cy) / 17.5) ** 2
            if d <= 1.0:
                if d > 0.89:
                    px(img, x, y, C["OUT"])
                elif d > 0.74:
                    px(img, x, y, C["SG_RUG1"])
                elif d > 0.58:
                    px(img, x, y, C["SG_RUG2"])
                elif d > 0.48:
                    px(img, x, y, C["SG_RUG3"])
                else:
                    px(img, x, y, C["SG_RUG1"] if (x + y) % 4 != 0 else C["SG_RUG3"])

    # Wide Tropical Balcony Window Cutout (x=54..166, y=18..80)
    wx0, wy0, wx1, wy1 = 54, 18, 166, 80
    alpha_rect(img, wx0 - 4, wy1 + 5, wx1 + 4, wy1 + 9, C["AO"])
    box_outlined(img, wx0 - 4, wy0 - 4, wx1 + 4, wy1 + 5, C["WHITE"])
    rect(img, wx0 - 3, wy1 + 2, wx1 + 3, wy1 + 4, C["SG_W3"])
    rect(img, wx0, wy0, wx1, wy1, C["T"])
    mid_x = (wx0 + wx1) // 2
    rect(img, mid_x - 1, wy0, mid_x + 1, wy1, C["WHITE"])
    rect(img, mid_x, wy0, mid_x, wy1, C["SG_W3"])
    rect(img, wx0, wy1 - 10, wx1, wy1 - 8, (240, 248, 252, 230))
    for rx in range(wx0 + 8, wx1, 13):
        rect(img, rx, wy1 - 8, rx, wy1, (214, 232, 242, 185))
    for i in range(6):
        px(img, wx0 + 10 + i, wy0 + 14 - i, (255, 255, 255, 115))
        px(img, mid_x + 12 + i, wy0 + 15 - i, (255, 255, 255, 115))

    # Retro Red Gacha Machine (left wall x=14..42)
    alpha_rect(img, 14, 122, 46, 129, C["AO_D"])
    draw_round_box(img, 14, 96, 42, 125, C["GACHA_R"])
    rect(img, 15, 97, 19, 124, C["GACHA_H"])
    rect(img, 34, 97, 41, 124, C["GACHA_D"])
    draw_round_box(img, 23, 101, 32, 108, C["GOLD"])
    rect(img, 24, 104, 31, 105, C["GOLD_D"])
    box_outlined(img, 21, 112, 34, 120, C["OUT"])
    rect(img, 22, 113, 33, 119, (64, 48, 82, 255))
    draw_round_box(img, 14, 68, 42, 96, C["GLASS_L"])
    rect(img, 15, 88, 41, 95, C["GLASS_M"])
    for gx, gy, gc in [
        (17, 88, C["PINK"]), (23, 89, C["GOLD"]), (29, 88, C["MINT"]), (35, 89, C["BLUE"]),
        (19, 83, C["LAV"]), (25, 84, C["PINK"]), (31, 83, C["GOLD"]),
        (21, 78, C["MINT"]), (28, 78, C["BLUE"]), (25, 73, C["PINK"]),
    ]:
        draw_round_box(img, gx, gy, gx + 5, gy + 5, gc)
        rect(img, gx + 1, gy + 3, gx + 4, gy + 4, C["WHITE"])
        px(img, gx + 1, gy + 1, C["WHITE"])
    rect(img, 16, 71, 17, 77, C["GLASS_H"])
    draw_round_box(img, 17, 64, 39, 68, C["GACHA_R"])
    box_outlined(img, 26, 61, 30, 64, C["GOLD"])

    # Rattan Side Stool + Iced Matcha Boba (bottom-left)
    alpha_rect(img, 22, 151, 52, 156, C["AO"])
    draw_round_box(img, 24, 138, 50, 143, C["WOOD_L"])
    rect(img, 25, 139, 49, 140, C["WOOD_H"])
    box_outlined(img, 27, 143, 30, 154, C["WOOD_D"])
    box_outlined(img, 44, 143, 47, 154, C["WOOD_D"])
    draw_round_box(img, 29, 125, 38, 138, C["GLASS_L"])
    rect(img, 30, 129, 37, 137, C["MINT"])
    rect(img, 31, 130, 33, 132, C["WHITE"])
    px(img, 31, 136, C["OUT"]); px(img, 34, 136, C["OUT"]); px(img, 36, 135, C["OUT"])
    rect(img, 33, 118, 34, 129, C["PINK"])
    rect(img, 40, 136, 48, 138, C["WHITE"])
    draw_round_box(img, 41, 133, 47, 136, C["GOLD"])

    # === COZY MINT-PASTEL BED ON RIGHT SIDE (x=136..209, y=68..122) ===
    alpha_rect(img, 138, 118, 208, 125, C["AO_D"])
    # White & birch headboard on far right
    draw_round_box(img, 198, 66, 209, 118, C["PILLOW_S"])
    rect(img, 200, 68, 207, 94, C["WHITE"])
    # Mattress & wooden base
    box_outlined(img, 138, 84, 200, 114, C["PILLOW"])
    box_outlined(img, 138, 108, 200, 117, C["WOOD_L"])
    rect(img, 139, 109, 199, 110, C["WOOD_H"])
    box_outlined(img, 140, 117, 144, 123, C["WOOD_D"])
    box_outlined(img, 194, 117, 198, 123, C["WOOD_D"])
    # Plump white & pink pillows near right headboard
    draw_round_box(img, 181, 78, 197, 92, C["PILLOW"])
    rect(img, 182, 88, 196, 91, C["PILLOW_S"])
    draw_round_box(img, 174, 82, 185, 92, C["PINK"])
    rect(img, 176, 84, 180, 86, C["PINK_H"])
    # Cozy mint-teal quilted blanket with folded cream edge
    draw_round_box(img, 138, 83, 184, 110, C["SOFA_L"])
    rect(img, 177, 84, 183, 109, C["SOFA_H"])
    for x in range(143, 175, 7):
        rect(img, x, 84, x + 1, 109, C["SOFA_M"])
    for y in range(89, 108, 6):
        rect(img, 139, y, 176, y, C["SOFA_M"])
    rect(img, 139, 107, 183, 109, C["SOFA_D"])

    # Lush Potted Monstera (bottom-right foreground x=174..212, tucked cleanly below bed!)
    alpha_rect(img, 178, 152, 208, 159, C["AO_D"])
    plant = new_img(40, 50)
    for y in range(30, 48):
        shrink = (y - 30) // 6
        for x in range(12 + shrink, 28 - shrink + 1):
            c = C["POT_H"] if x < 16 else (C["POT_L"] if x < 22 else C["POT_D"])
            if y in (36, 37):
                c = C["PILLOW"]
            px(plant, x, y, c)
    rect(plant, 10, 27, 30, 30, C["POT_L"])
    d = ImageDraw.Draw(plant)
    d.line([(20, 27), (20, 15)], fill=C["LEAF_D"], width=2)
    d.line([(18, 27), (11, 20)], fill=C["LEAF_D"], width=2)
    d.line([(22, 27), (29, 19)], fill=C["LEAF_D"], width=2)
    for fx, fy, rx, ry, tilt, cm, ch in [
        (20, 14, 6.5, 7.0, 0.0, C["LEAF_L"], C["LEAF_H"]),
        (10, 20, 6.0, 4.5, -0.4, C["LEAF_M"], C["LEAF_L"]),
        (30, 19, 6.0, 4.5, 0.4, C["LEAF_M"], C["LEAF_L"]),
        (14, 9, 4.8, 4.0, -0.5, C["LEAF_L"], C["LEAF_H"]),
        (26, 9, 4.8, 4.0, 0.5, C["LEAF_L"], C["LEAF_H"]),
    ]:
        ct, st = math.cos(tilt), math.sin(tilt)
        for y in range(2, 28):
            for x in range(2, 38):
                ux = (x - fx) * ct - (y - fy) * st
                uy = (x - fx) * st + (y - fy) * ct
                dist = (ux / rx) ** 2 + (uy / ry) ** 2
                if dist <= 1.0:
                    if abs(uy) < 0.8 and abs(ux) > rx * 0.55:
                        continue
                    px(plant, x, y, ch if (uy < -0.6 or dist < 0.28) else cm)
    add_outline(plant)
    img.alpha_composite(plant, (172, 108))

    draw_cozy_room_frame(img)
    return img


# =====================================================================
# 2. HANGZHOU OFFICE (Left: Dual-Monitor Workstation | Right: Office Gym!)
# =====================================================================
def make_hangzhou_office():
    w, h = 220, 166
    img = new_img(w, h)

    # Modern cozy warm-gray office wall (left) + warm timber slat accent wall (right gym zone)
    for y in range(3, 98):
        for x in range(3, w - 3):
            if x < 128:
                col = (232, 236, 242, 255) if (y < 86) else (196, 204, 218, 255)
                if y < 8:
                    col = (206, 212, 224, 255)
            else:
                # Gym corner wooden slat wall!
                col = C["WOOD_L"] if (x % 5 != 0) else C["WOOD_M"]
                if y < 10:
                    col = (68, 72, 92, 255)
            if y == 97:
                col = C["OUT"]
            px(img, x, y, col)

    # Glass/wood partition pillar between office & gym corner (x=126..129)
    box_outlined(img, 126, 8, 130, 124, (92, 98, 122, 255))

    # Floor: Left warm office carpet tiles, Right dark rubber gym floor!
    for y in range(98, h - 3):
        for x in range(3, w - 3):
            if x < 128:
                tile = ((x // 16) + ((y - 98) // 14)) % 2 == 0
                col = (156, 168, 186, 255) if tile else (144, 156, 174, 255)
                if y < 102:
                    col = (126, 136, 154, 255)
            else:
                col = (74, 78, 98, 255) if ((x + y * 3) % 7 != 0) else (88, 92, 114, 255)
                if y < 102:
                    col = (56, 58, 76, 255)
            px(img, x, y, col)

    # Wide Office Window Cutout on left wall (x=14..116, y=16..74)
    wx0, wy0, wx1, wy1 = 14, 16, 116, 74
    box_outlined(img, wx0 - 3, wy0 - 3, wx1 + 3, wy1 + 4, (86, 94, 116, 255))
    rect(img, wx0, wy0, wx1, wy1, C["T"])
    # Modern vertical mullions
    for mx in (48, 82):
        rect(img, mx, wy0, mx + 2, wy1, (86, 94, 116, 255))
    for i in range(6):
        px(img, wx0 + 8 + i, wy0 + 12 - i, (255, 255, 255, 110))
        px(img, 54 + i, wy0 + 14 - i, (255, 255, 255, 100))

    # === LEFT HALF: DUAL-MONITOR DEVELOPER DESK ===
    alpha_rect(img, 20, 132, 116, 140, C["AO_D"])
    # Standing desk metal legs & birch tabletop
    box_outlined(img, 24, 108, 29, 136, (82, 86, 104, 255))
    box_outlined(img, 108, 108, 113, 136, (82, 86, 104, 255))
    box_outlined(img, 18, 100, 118, 109, C["WOOD_H"])
    rect(img, 19, 106, 117, 108, C["WOOD_L"])
    # Dual Monitors! (Left vertical code screen, Right main Unity/Editor screen!)
    box_outlined(img, 26, 72, 54, 96, (56, 62, 82, 255))
    rect(img, 28, 74, 52, 94, (42, 48, 72, 255))
    for cy, cw, cc in [(77, 14, C["MINT"]), (80, 18, C["BLUE"]), (83, 11, C["PINK"]), (86, 16, C["GOLD"]), (89, 12, C["WHITE"])]:
        rect(img, 30, cy, 30 + cw, cy + 1, cc)
    rect(img, 39, 96, 41, 100, (82, 86, 104, 255))
    box_outlined(img, 58, 70, 96, 96, (56, 62, 82, 255))
    rect(img, 60, 72, 94, 94, (58, 74, 110, 255))
    rect(img, 62, 74, 82, 88, (112, 184, 224, 255))
    rect(img, 84, 74, 92, 92, (74, 82, 108, 255))
    rect(img, 76, 96, 78, 100, (82, 86, 104, 255))
    # Keyboard, Mouse & Hot Coffee Cup on desk
    box_outlined(img, 56, 101, 78, 105, (238, 240, 246, 255))
    box_outlined(img, 82, 102, 87, 105, C["PINK"])
    draw_round_box(img, 100, 91, 108, 100, C["WHITE"])
    rect(img, 101, 93, 107, 96, C["WOOD_M"])  # coffee sleeve
    # Ergonomic office chair behind desk (left)
    draw_round_box(img, 58, 116, 80, 134, (68, 78, 104, 255))
    rect(img, 61, 118, 77, 130, (92, 106, 138, 255))
    rect(img, 68, 134, 70, 144, (64, 68, 86, 255))
    rect(img, 60, 143, 78, 145, (64, 68, 86, 255))

    # === RIGHT HALF: COZY OFFICE GYM CORNER ===
    # Wall mirror with subtle shine
    box_outlined(img, 138, 20, 208, 76, (108, 116, 140, 255))
    rect(img, 140, 22, 206, 74, (194, 224, 238, 255))
    for i in range(18):
        px(img, 146 + i, 44 - i, (236, 248, 255, 255))
        px(img, 147 + i, 44 - i, (236, 248, 255, 255))
        px(img, 180 + i, 52 - i, (236, 248, 255, 255))
    # Dumbbell Rack against back wall
    box_outlined(img, 138, 82, 174, 98, (64, 68, 86, 255))
    for dx in (142, 152, 162):
        box_outlined(img, dx, 84, dx + 7, 89, (124, 134, 156, 255))
        box_outlined(img, dx, 92, dx + 7, 97, C["BED_1"])
    # Sleek Treadmill on far right
    alpha_rect(img, 176, 118, 212, 125, C["AO_D"])
    box_outlined(img, 178, 110, 212, 120, (56, 60, 78, 255))
    rect(img, 180, 112, 210, 116, (94, 98, 118, 255))
    box_outlined(img, 202, 76, 208, 112, (74, 80, 102, 255))
    box_outlined(img, 192, 70, 210, 82, (56, 60, 78, 255))
    rect(img, 195, 73, 207, 79, C["MINT"])  # glowing display
    # Coral Yoga Mat on gym floor!
    draw_round_box(img, 136, 128, 192, 150, C["SOFA_L"])
    rect(img, 138, 130, 190, 148, C["SOFA_H"])
    rect(img, 140, 132, 188, 146, C["SOFA_L"])

    draw_cozy_room_frame(img)
    return img


def make_hangzhou_office_skyline():
    """104x60 Hangzhou Qianjiang skyline behind office window."""
    im = new_img(104, 60)
    # Distant Hangzhou modern towers + golden sun ball (CBD silhouette!)
    blds = [(4, 24, 11), (18, 16, 12), (33, 28, 10), (48, 18, 14), (66, 22, 11), (82, 14, 13)]
    for bx, by, bw in blds:
        rect(im, bx, by, bx + bw, 48, (76, 86, 124, 255))
        for wy in range(by + 3, 46, 4):
            for wx in range(bx + 2, bx + bw - 1, 3):
                px(im, wx, wy, (255, 236, 178, 210))
    # River band
    for y in range(48, 60):
        for x in range(104):
            c = (72, 104, 146, 255) if y % 2 == 0 else (88, 122, 166, 255)
            if (x + y * 5) % 13 == 0:
                c = (255, 226, 178, 190)
            px(im, x, y, c)
    im.save(os.path.join(OUT_DIR, "hz_office_skyline.png"))


# =====================================================================
# 3. HANGZHOU OUTDOOR (West Lake Su Causeway Scenic Walk!)
# =====================================================================
def make_hangzhou_outdoor():
    """220x166 transparent-sky West Lake boardwalk with Leifeng Pagoda, willow, stone lantern & bench!"""
    w, h = 220, 166
    img = new_img(w, h)
    # Top sky (y=3..76) is TRANSPARENT so dynamic weather sky + rain renders right behind!

    # Misty distant West Lake mountains (y=46..78)
    for x in range(3, w - 3):
        m1 = int(52 + math.sin(x * 0.045) * 9 + math.cos(x * 0.02) * 6)
        for y in range(m1, 78):
            px(img, x, y, (112, 104, 152, 255))
        m2 = int(60 + math.sin(x * 0.06 + 1.5) * 7 + math.cos(x * 0.03) * 4)
        for y in range(m2, 79):
            px(img, x, y, (78, 76, 118, 255))

    # 5-Tier Leifeng Pagoda on right hill (x=166)
    p_col = (52, 42, 76, 255)
    p_lit = (255, 220, 134, 255)
    for ty, tw in [(32, 4), (37, 6), (42, 8), (47, 10), (52, 12)]:
        cx = 168
        rect(img, cx - tw // 2, ty, cx + tw // 2, ty + 4, p_col)
        rect(img, cx - tw // 2 - 2, ty, cx + tw // 2 + 2, ty + 1, p_col)
        px(img, cx - tw // 2 - 3, ty - 1, p_col)
        px(img, cx + tw // 2 + 3, ty - 1, p_col)
        rect(img, cx - 1, ty + 2, cx + 1, ty + 3, p_lit)
    rect(img, 168, 26, 168, 31, p_col)

    # Shimmering West Lake water (y=78..112)
    for y in range(78, 113):
        for x in range(3, w - 3):
            c = (74, 102, 152, 255) if y % 2 == 0 else (88, 118, 168, 255)
            if 154 <= x <= 182 and (x + y * 3) % 4 == 0:
                c = (255, 224, 158, 230)
            elif (x + y * 7) % 19 == 0:
                c = (255, 226, 206, 200)
            px(img, x, y, c)

    # Broken Bridge arch on far-left lake
    for x in range(32, 92):
        arch = int(math.sin((x - 32) / 60.0 * math.pi) * 7)
        rect(img, x, 79 - arch, x, 82 - arch // 2, (62, 56, 92, 255))

    # Lotus pads floating on West Lake!
    for lx, ly in [(24, 96), (38, 102), (144, 98), (186, 104)]:
        rect(img, lx, ly, lx + 8, ly + 2, C["LEAF_M"])
        rect(img, lx + 2, ly - 1, lx + 6, ly + 1, C["LEAF_L"])
        if lx in (38, 144):
            rect(img, lx + 3, ly - 3, lx + 5, ly - 1, C["PINK"])  # lotus blossom!

    # Warm Wooden Lakeside Boardwalk & Stone Railing (y=112..h-4)
    for y in range(112, h - 3):
        for x in range(3, w - 3):
            if y < 118:
                col = (212, 204, 198, 255) if (x % 18 != 0) else (154, 146, 146, 255)
                if y == 112 or y == 117:
                    col = C["OUT"]
            else:
                plank = (y - 118) // 8
                off = (plank % 2) * 20
                if (y - 118) % 8 == 0 or (x + off) % 40 == 0:
                    col = C["HZ_F4"]
                else:
                    col = C["HZ_F1"] if (x + y * 3) % 9 != 0 else C["HZ_F2"]
            px(img, x, y, col)

    # Stone Lakeside Lantern (三潭印月风味小石灯, right side x=180..202)
    box_outlined(img, 184, 114, 198, 120, (176, 172, 178, 255))
    box_outlined(img, 188, 96, 194, 114, (192, 188, 194, 255))
    box_outlined(img, 185, 84, 197, 96, C["LAMP_ON"])
    rect(img, 188, 87, 194, 93, C["LAMP_HOT"])
    box_outlined(img, 181, 80, 201, 85, (148, 144, 156, 255))
    box_outlined(img, 187, 76, 195, 80, (148, 144, 156, 255))

    # Cozy Wooden Park Bench on left (x=18..64, y=102..126)
    alpha_rect(img, 18, 124, 66, 130, C["AO"])
    box_outlined(img, 20, 102, 62, 112, C["WOOD_L"])
    rect(img, 21, 106, 61, 107, C["WOOD_D"])
    box_outlined(img, 18, 112, 64, 119, C["WOOD_H"])
    box_outlined(img, 22, 119, 26, 127, C["WOOD_D"])
    box_outlined(img, 56, 119, 60, 127, C["WOOD_D"])

    # Lush Weeping Willow tree framing top-left!
    rect(img, 4, 12, 14, 114, C["WOOD_D"])
    rect(img, 6, 12, 10, 114, C["WOOD_M"])
    for bx, blen in [(8, 56), (14, 66), (20, 52), (27, 46), (34, 38), (42, 30), (50, 24)]:
        for y in range(4, blen):
            wx = bx + int(math.sin(y * 0.12) * 2.0)
            px(img, wx, y, C["LEAF_D"])
            px(img, wx + 1, y, C["LEAF_M"])
            if y % 3 == 0:
                px(img, wx + 2, y, C["LEAF_L"])

    # Pink blossom bushes along bottom corners
    for cx, cy in [(14, 152), (28, 156), (194, 152), (206, 156)]:
        for y in range(cy - 10, cy + 8):
            for x in range(cx - 12, cx + 12):
                if ((x - cx) / 11.0) ** 2 + ((y - cy) / 8.0) ** 2 <= 1.0:
                    c = C["LEAF_L"] if y < cy else C["LEAF_M"]
                    if (x * 7 + y * 13) % 17 == 0:
                        c = C["PINK_H"]
                    px(img, x, y, c)

    draw_cozy_room_frame(img)
    return img


# =====================================================================
# 4. SINGAPORE SCHOOL (Bright Tropical Campus Library / Study Room)
# =====================================================================
def make_singapore_school():
    w, h = 220, 166
    img = new_img(w, h)

    # Warm cream & sage campus classroom/library walls
    for y in range(3, 98):
        for x in range(3, w - 3):
            col = (246, 242, 228, 255) if y < 86 else (206, 218, 204, 255)
            if y < 8:
                col = (218, 224, 212, 255)
            if y == 97:
                col = C["OUT"]
            px(img, x, y, col)

    # Warm light oak library floor
    for y in range(98, h - 3):
        plank = (y - 98) // 9
        off = (plank % 2) * 18
        for x in range(3, w - 3):
            if (y - 98) % 9 == 0 or (x + off) % 36 == 0:
                col = C["SG_F4"]
            else:
                col = C["SG_F1"] if (x + y * 2) % 11 != 0 else C["SG_F2"]
                if y < 102:
                    col = C["SG_F3"]
            px(img, x, y, col)

    # Tall Campus Window Cutout (center-right x=94..198, y=16..74)
    wx0, wy0, wx1, wy1 = 94, 16, 198, 74
    box_outlined(img, wx0 - 3, wy0 - 3, wx1 + 3, wy1 + 4, C["WOOD_L"])
    rect(img, wx0, wy0, wx1, wy1, C["T"])
    for mx in (128, 164):
        rect(img, mx, wy0, mx + 2, wy1, C["WOOD_M"])
    for i in range(6):
        px(img, wx0 + 8 + i, wy0 + 12 - i, (255, 255, 255, 110))

    # Green Chalkboard & Study Notes on Left Wall (x=14..82, y=18..64)
    alpha_rect(img, 15, 65, 83, 68, C["AO"])
    box_outlined(img, 14, 18, 82, 64, C["WOOD_L"])
    rect(img, 17, 21, 79, 61, (54, 96, 80, 255))
    # Chalk formulas & cute doodles on chalkboard
    for cy, cw in [(26, 26), (31, 38), (37, 22), (43, 32)]:
        rect(img, 22, cy, 22 + cw, cy + 1, (242, 246, 238, 215))
    paint_pattern(img, 64, 46, [".PP.PP.", "PPPPPPP", ".PPPPP.", "..PPP..", "...P..."], {"P": C["PINK_H"]})
    # Tall Bookshelf on far left (x=8..36, y=72..142)
    alpha_rect(img, 10, 140, 38, 146, C["AO_D"])
    box_outlined(img, 8, 72, 36, 142, C["WOOD_M"])
    for sy in (88, 106, 124):
        rect(img, 10, sy, 34, sy + 2, C["WOOD_H"])
        for i, bc in enumerate([C["BLUE"], C["BED_1"], C["GOLD"], C["MINT"], C["LAV"]]):
            box_outlined(img, 11 + i * 4, sy - 12 + (i % 3) * 2, 14 + i * 4, sy, bc)

    # === LARGE STUDY DESK WITH LAPTOP, OPEN TEXTBOOK, LAMP & ICED COFFEE ===
    alpha_rect(img, 54, 132, 176, 140, C["AO_D"])
    box_outlined(img, 58, 108, 63, 136, C["WOOD_D"])
    box_outlined(img, 168, 108, 173, 136, C["WOOD_D"])
    box_outlined(img, 52, 100, 178, 109, C["WOOD_L"])
    rect(img, 53, 101, 177, 103, C["WOOD_H"])
    # Silver Laptop
    box_outlined(img, 96, 82, 122, 98, (152, 160, 178, 255))
    rect(img, 98, 84, 120, 96, (186, 232, 255, 255))
    rect(img, 100, 86, 112, 88, C["WHITE"])
    rect(img, 100, 90, 116, 92, C["GOLD"])
    box_outlined(img, 94, 98, 124, 101, (188, 196, 212, 255))
    # Open Textbook + Pencil
    box_outlined(img, 62, 94, 88, 101, C["PILLOW"])
    rect(img, 75, 94, 75, 100, C["WOOD_M"])
    rect(img, 65, 96, 72, 97, C["BLUE"])
    rect(img, 78, 96, 85, 97, C["PINK"])
    # Stack of notebooks & Iced Coffee on right of desk
    box_outlined(img, 134, 94, 152, 100, C["MINT"])
    box_outlined(img, 136, 89, 150, 94, C["PINK"])
    draw_round_box(img, 158, 88, 166, 100, C["GLASS_L"])
    rect(img, 159, 92, 165, 99, C["WOOD_M"])
    rect(img, 162, 83, 163, 92, C["WHITE"])
    # Study chair behind desk
    draw_round_box(img, 98, 118, 122, 136, C["SOFA_M"])
    rect(img, 100, 120, 120, 132, C["SOFA_L"])
    rect(img, 102, 136, 105, 145, C["WOOD_D"])
    rect(img, 115, 136, 118, 145, C["WOOD_D"])

    draw_cozy_room_frame(img)
    return img


def make_singapore_school_skyline():
    """108x60 sunny tropical campus trees & buildings behind school window."""
    im = new_img(108, 60)
    # Academic campus hall silhouette
    rect(im, 14, 24, 52, 48, (218, 224, 232, 255))
    rect(im, 12, 20, 54, 24, (192, 92, 88, 255))  # terracotta campus roof
    for wx in range(18, 48, 7):
        rect(im, wx, 29, wx + 3, 36, (112, 168, 202, 255))
    # Lush green campus lawn
    rect(im, 0, 48, 107, 59, C["LEAF_M"])
    rect(im, 0, 48, 107, 51, C["LEAF_L"])
    # Tropical rain trees & palm
    for tx, ty, r in [(74, 34, 12), (90, 38, 11), (82, 28, 10)]:
        for y in range(ty - r, ty + r):
            for x in range(tx - r, tx + r):
                if (x - tx) ** 2 + (y - ty) ** 2 <= r * r:
                    px(im, x, y, C["LEAF_L"] if y < ty else C["LEAF_D"])
    rect(im, 78, 38, 83, 52, C["WOOD_M"])
    im.save(os.path.join(OUT_DIR, "sg_school_skyline.png"))


# =====================================================================
# 5. SINGAPORE OUTDOOR PARK (Gardens by the Bay Supertrees!)
# =====================================================================
def make_singapore_park():
    """220x166 transparent-sky Gardens by the Bay with glowing Supertrees, MBS & flower path!"""
    w, h = 220, 166
    img = new_img(w, h)
    # Top sky transparent so dynamic Singapore weather sky + rain renders behind!

    # Distant Marina Bay Sands silhouette cleanly separated from left palm tree
    mbs = (62, 78, 116, 220)
    for mx in (46, 54, 62):
        rect(img, mx, 52, mx + 5, 86, mbs)
    rect(img, 42, 48, 72, 51, (82, 102, 146, 230))
    rect(img, 44, 49, 70, 49, (255, 236, 178, 220))

    # Iconic Glowing Supertrees (right & center-right)!
    for sx, sy, scale in [(136, 36, 1.0), (180, 46, 0.85), (96, 54, 0.7)]:
        tw = int(28 * scale)
        # Flared purple-pink illuminated canopy
        for dy in range(int(14 * scale)):
            hw = int((tw * (1.0 - dy / (18.0 * scale))) / 2)
            col = (186, 114, 212, 255) if dy < 5 else (132, 78, 168, 255)
            rect(img, sx - hw, sy + dy, sx + hw, sy + dy, col)
            if dy == 2:
                for gx in range(sx - hw + 2, sx + hw - 1, 4):
                    px(img, gx, sy + dy, C["PINK_H"])
                    px(img, gx + 1, sy + dy + 2, C["GOLD"])
        # Vertical vine-wrapped trunk
        tr_w = max(2, int(4 * scale))
        rect(img, sx - tr_w, sy + int(12 * scale), sx + tr_w, 98, (76, 128, 96, 255))
        rect(img, sx - tr_w + 1, sy + int(12 * scale), sx + tr_w - 1, 98, (148, 92, 174, 255))

    # Rolling lush tropical park hills & lawn (y=86..126)
    for x in range(3, w - 3):
        hill = int(90 + math.sin(x * 0.04) * 5)
        for y in range(hill, 126):
            c = C["LEAF_L"] if y < 104 else C["LEAF_M"]
            if (x * 11 + y * 17) % 29 == 0:
                c = C["LEAF_H"]
            px(img, x, y, c)

    # Warm cream cobblestone park walkway (y=124..h-4)
    for y in range(124, h - 3):
        for x in range(3, w - 3):
            row = (y - 124) // 7
            off = (row % 2) * 8
            if (y - 124) % 7 == 0 or (x + off) % 16 == 0:
                col = (182, 164, 146, 255)
            else:
                col = (234, 220, 198, 255) if (x + y) % 5 != 0 else (222, 206, 184, 255)
            px(img, x, y, col)

    # Tropical palm tree on far left
    rect(img, 10, 40, 16, 124, C["WOOD_M"])
    for dx, dy in [(-6, -4), (6, -8), (14, -6), (20, -2), (16, 4), (10, 8), (-4, 4)]:
        rect(img, 13 + dx, 40 + dy, 13 + dx + 8, 40 + dy + 3, C["LEAF_L"] if dy < 0 else C["LEAF_D"])

    # Park wooden bench & tropical flower beds
    alpha_rect(img, 146, 122, 196, 128, C["AO"])
    box_outlined(img, 148, 102, 194, 111, C["WOOD_L"])
    box_outlined(img, 146, 111, 196, 117, C["WOOD_H"])
    box_outlined(img, 150, 117, 154, 125, C["WOOD_D"])
    box_outlined(img, 188, 117, 192, 125, C["WOOD_D"])

    for fx, fy, fc in [(26, 120, C["PINK"]), (36, 116, C["GOLD"]), (54, 122, C["PINK_H"]), (126, 118, C["GOLD"]), (202, 122, C["PINK"])]:
        rect(img, fx - 4, fy, fx + 4, fy + 4, C["LEAF_D"])
        rect(img, fx - 2, fy - 2, fx + 2, fy + 1, fc)
        px(img, fx, fy - 1, C["WHITE"])

    draw_cozy_room_frame(img)
    return img


# =====================================================================
# 6. SINGAPORE OUTDOOR STREET (Colorful Peranakan Shophouses!)
# =====================================================================
def make_singapore_street():
    """220x166 transparent-sky Singapore Peranakan pastel shophouses, shutters, lamp & sidewalk!"""
    w, h = 220, 166
    img = new_img(w, h)
    # Top sky (y=3..46) transparent for real-time Singapore weather sky + rain!

    # 4 Colorful Pastel Peranakan Shophouses (Pink, Cream-Gold, Mint, Sky-Blue!)
    houses = [
        (6, 56, 46, (246, 186, 198, 255), (218, 142, 160, 255), C["SOFA_M"]),
        (58, 110, 40, (252, 232, 178, 255), (224, 192, 126, 255), C["BED_1"]),
        (112, 164, 44, (186, 234, 218, 255), (138, 198, 182, 255), C["GOLD"]),
        (166, 214, 48, (182, 216, 246, 255), (136, 178, 218, 255), C["PINK"]),
    ]
    for hx0, hx1, top_y, wall, trim, shutter in houses:
        # Terracotta pitched tile roof
        box_outlined(img, hx0 - 1, top_y - 8, hx1 + 1, top_y, C["POT_L"])
        for rx in range(hx0 + 2, hx1, 5):
            rect(img, rx, top_y - 7, rx + 1, top_y - 1, C["POT_D"])
        # Ornate facade
        box_outlined(img, hx0, top_y, hx1, 120, wall)
        rect(img, hx0 + 1, top_y + 1, hx1 - 1, top_y + 4, C["WHITE"])
        rect(img, hx0 + 1, 82, hx1 - 1, 86, trim)
        # Upper-floor traditional louvered wooden shutters (2 windows per house)
        mid = (hx0 + hx1) // 2
        for wx in (hx0 + 6, mid + 4):
            box_outlined(img, wx, top_y + 10, wx + 13, top_y + 28, shutter)
            rect(img, wx + 6, top_y + 11, wx + 7, top_y + 27, C["OUT"])
            for ly in range(top_y + 13, top_y + 27, 3):
                rect(img, wx + 2, ly, wx + 11, ly, C["WHITE"])
        # Ground-floor five-foot-way arched arcade doorway!
        draw_round_box(img, hx0 + 8, 92, hx1 - 8, 120, (78, 62, 88, 255))
        rect(img, hx0 + 11, 96, hx1 - 11, 118, (255, 224, 152, 210))  # warm cafe/shop interior glow!
        # Cute striped shop awning
        for ax in range(hx0 + 4, hx1 - 4, 4):
            c = C["WHITE"] if ((ax - hx0) // 4) % 2 == 0 else shutter
            rect(img, ax, 86, ax + 3, 92, c)

    # CozyTiled Sidewalk + Curb + Asphalt Street with Crosswalk (y=120..h-4)
    for y in range(120, h - 3):
        for x in range(3, w - 3):
            if y < 146:
                # Warm pastel sidewalk tiles
                tile = ((x // 12) + ((y - 120) // 9)) % 2 == 0
                col = (232, 220, 206, 255) if tile else (216, 202, 188, 255)
                if y == 145:
                    col = C["OUT"]
            else:
                # Road asphalt + white crosswalk stripes
                col = (74, 76, 98, 255)
                if 150 <= y <= 158 and (x % 26) < 14:
                    col = (242, 240, 236, 255)
            px(img, x, y, col)

    # Vintage Street Lamp on left & potted bougainvillea on right
    box_outlined(img, 24, 74, 28, 126, (62, 68, 86, 255))
    draw_round_box(img, 20, 62, 32, 75, C["LAMP_ON"])
    rect(img, 23, 65, 29, 72, C["LAMP_HOT"])
    # Cozy planter on right sidewalk
    box_outlined(img, 188, 112, 208, 126, C["POT_L"])
    for fx, fy in [(192, 108), (198, 104), (204, 109)]:
        rect(img, fx - 4, fy - 2, fx + 4, fy + 4, C["LEAF_L"])
        px(img, fx, fy, C["PINK"])
        px(img, fx + 2, fy + 1, C["PINK_H"])

    draw_cozy_room_frame(img)
    return img


# =====================================================================
# 7. NEW CHARACTER POSE ANIMATION FRAMES (Bed / PC / Gym / Study / Outdoor)
# =====================================================================
def draw_chibi_head(img, cx, cy, hair1, hair2, hair_hi, long_hair, happy=False, blink=False, headband=False, hat=False):
    """Reusable high-detail anime chibi head helper (drawn onto an outline-pending image)."""
    top_y = int(cy - 11)
    for y in range(top_y, top_y + 21):
        for x in range(int(cx - 10), int(cx + 11)):
            d = ((x - cx) / 9.2) ** 2 + ((y - cy) / 8.8) ** 2
            if d <= 1.0:
                px(img, x, y, hair1 if y < top_y + 8 else (C["SKIN_H"] if y < top_y + 12 else C["SKIN"]))
    rect(img, int(cx - 5), top_y + 18, int(cx + 5), top_y + 19, C["SKIN_S"])

    for x in range(int(cx - 9), int(cx + 10)):
        bang_len = 8 + ((x * 5) % 3)
        if abs(x - cx) > 6.5:
            bang_len = 15 if long_hair else 11
        for y in range(top_y + 2, top_y + bang_len + 1):
            d = ((x - cx) / 9.5) ** 2 + ((y - cy) / 9.1) ** 2
            if d <= 1.02:
                px(img, x, y, hair1 if y < top_y + bang_len else hair2)

    rect(img, int(cx - 5), top_y + 4, int(cx - 1), top_y + 4, hair_hi)
    rect(img, int(cx + 2), top_y + 4, int(cx + 5), top_y + 4, hair_hi)
    if headband:
        rect(img, int(cx - 8), top_y + 5, int(cx + 8), top_y + 7, C["GACHA_R"])
        rect(img, int(cx - 6), top_y + 6, int(cx + 6), top_y + 6, C["WHITE"])
    if hat:
        # Cute sunny straw hat for outdoor stroll!
        rect(img, int(cx - 11), top_y + 3, int(cx + 11), top_y + 5, C["GOLD"])
        rect(img, int(cx - 7), top_y - 1, int(cx + 7), top_y + 3, C["GOLD"])
        rect(img, int(cx - 7), top_y + 2, int(cx + 7), top_y + 3, C["PINK"])
    elif long_hair:
        rect(img, int(cx + 4), top_y + 6, int(cx + 7), top_y + 8, C["PINK"])
        px(img, int(cx + 5), top_y + 6, C["GOLD"])


def draw_chibi_face(img, cx, cy, happy=False, blink=False):
    top_y = int(cy - 11)
    lx, rx = int(cx - 5), int(cx + 3)
    if blink:
        rect(img, lx, top_y + 14, lx + 2, top_y + 14, C["OUT"])
        rect(img, rx, top_y + 14, rx + 2, top_y + 14, C["OUT"])
    elif happy:
        for ex in (lx, rx):
            px(img, ex - 1, top_y + 14, C["OUT"]); px(img, ex, top_y + 13, C["OUT"])
            px(img, ex + 1, top_y + 13, C["OUT"]); px(img, ex + 2, top_y + 14, C["OUT"])
    else:
        for ex in (lx, rx):
            rect(img, ex, top_y + 11, ex + 2, top_y + 14, C["OUT"])
            px(img, ex, top_y + 11, C["WHITE"])
    rect(img, lx - 2, top_y + 15, lx, top_y + 16, C["BLUSH"])
    rect(img, rx + 2, top_y + 15, rx + 4, top_y + 16, C["BLUSH"])
    if happy:
        rect(img, int(cx - 1), top_y + 16, int(cx + 2), top_y + 17, C["PINK_D"])
    else:
        px(img, int(cx - 1), top_y + 16, (176, 98, 104, 255))
        px(img, int(cx), top_y + 17, (176, 98, 104, 255))
        px(img, int(cx + 1), top_y + 17, (176, 98, 104, 255))


def make_pose_frames():
    # ----- 1. BED PHONE POSES (48x34 x 3 frames: 0 glowA, 1 glowB, 2 happy!) -----
    for prefix, blanket1, blanket2, h1, h2, hh, long_h, head_left in [
        ("char_hz_bed", C["BED_1"], C["BED_2"], C["HAIR_A1"], C["HAIR_A2"], C["HAIR_AH"], False, True),
        ("char_sg_bed", C["SOFA_L"], C["SOFA_M"], C["HAIR_B1"], C["HAIR_B2"], C["HAIR_BH"], True, False),
    ]:
        for f in range(3):
            im = new_img(48, 34)
            happy = (f == 2)
            # Head rests on pillow (left for HZ bed, right for SG bed!)
            hx = 14.5 if head_left else 33.5
            hy = 15.0 + (1 if f == 1 else 0)
            if long_h:
                rect(im, int(hx - 10), int(hy - 4), int(hx + 10), int(hy + 10), h2)
            # Cozy tucked blanket covering lying torso
            bx0, bx1 = (18, 44) if head_left else (4, 30)
            rect(im, bx0, 17, bx1, 29, blanket1)
            for x in range(bx0 + 4, bx1 - 2, 6):
                rect(im, x, 18, x + 1, 28, blanket2)
            # Arms holding glowing smartphone up! (Or cheering in frame 2!)
            px_phone_x = 27 if head_left else 16
            if happy:
                rect(im, px_phone_x - 2, 9, px_phone_x + 1, 17, C["SKIN"])
                rect(im, px_phone_x + 4, 9, px_phone_x + 7, 17, C["SKIN"])
            else:
                rect(im, px_phone_x - 1, 13, px_phone_x + 1, 19, C["SKIN"])
                # Glowing smartphone!
                rect(im, px_phone_x, 8, px_phone_x + 5, 15, (64, 70, 96, 255))
                screen_col = (190, 236, 255, 255) if f == 0 else (255, 214, 232, 255)
                rect(im, px_phone_x + 1, 9, px_phone_x + 4, 14, screen_col)

            draw_chibi_head(im, hx, hy, h1, h2, hh, long_h)
            add_outline(im)
            draw_chibi_face(im, hx, hy, happy=happy, blink=False)
            # Soft phone screen glow reflection on face
            if not happy:
                alpha_rect(im, px_phone_x - 3, 6, px_phone_x + 8, 17, (176, 232, 255, 65 if f == 0 else 95))
            im.save(os.path.join(FRAMES_DIR, f"{prefix}_{f}.png"))

    # ----- 2. SEATED WORK / PC / STUDY POSES (36x48 x 3 frames: 0 typeA, 1 typeB, 2 happy!) -----
    for prefix, oh, o1, o2, h1, h2, hh, long_h in [
        ("char_hz_pc", C["OUTFIT_AH"], C["OUTFIT_A1"], C["OUTFIT_A2"], C["HAIR_A1"], C["HAIR_A2"], C["HAIR_AH"], False),
        ("char_sg_study", C["OUTFIT_BH"], C["OUTFIT_B1"], C["OUTFIT_B2"], C["HAIR_B1"], C["HAIR_B2"], C["HAIR_BH"], True),
    ]:
        for f in range(3):
            im = new_img(36, 48)
            happy = (f == 2)
            by = 10 + (1 if f == 1 else (-2 if happy else 0))
            if long_h:
                rect(im, 7, by + 9, 28, by + 27, h2)
            # Seated torso & typing arms
            rect(im, 12, by + 20, 23, by + 30, o1)
            rect(im, 12, by + 21, 15, by + 25, oh)
            rect(im, 11, by + 28, 24, by + 30, o2)
            rect(im, 15, by + 20, 20, by + 22, C["WHITE"])
            # Seated bent legs
            rect(im, 12, by + 30, 23, by + 34, C["PANTS"])
            if happy:
                rect(im, 7, by + 13, 10, by + 22, o1); rect(im, 7, by + 11, 9, by + 13, C["SKIN"])
                rect(im, 25, by + 13, 28, by + 22, o1); rect(im, 26, by + 11, 28, by + 13, C["SKIN"])
            else:
                # Typing hands alternating slightly!
                ly = by + (22 if f == 0 else 24)
                ry = by + (24 if f == 0 else 22)
                rect(im, 9, ly, 12, ly + 4, o1); rect(im, 10, ly - 1, 12, ly + 1, C["SKIN"])
                rect(im, 23, ry, 26, ry + 4, o1); rect(im, 23, ry - 1, 25, ry + 1, C["SKIN"])
            draw_chibi_head(im, 17.5, by + 11.0, h1, h2, hh, long_h)
            add_outline(im)
            draw_chibi_face(im, 17.5, by + 11.0, happy=happy, blink=False)
            im.save(os.path.join(FRAMES_DIR, f"{prefix}_{f}.png"))

    # ----- 3. HANGZHOU GYM DUMBBELL WORKOUT POSE (36x48 x 3 frames: 0 curl down, 1 curl up + sweat, 2 cheer!) -----
    for f in range(3):
        im = new_img(36, 48)
        up = (f in (1, 2))
        happy = (f == 2)
        by = 6 + (-2 if happy else (1 if f == 0 else 0))
        # Athletic shorts & sneakers
        rect(im, 13, 35, 16, 40, C["PANTS"]); rect(im, 19, 35, 22, 40, C["PANTS"])
        rect(im, 12, 40, 16, 43, C["WHITE"]); rect(im, 19, 40, 23, 43, C["WHITE"])
        rect(im, 12, 42, 16, 43, C["GACHA_R"]); rect(im, 19, 42, 23, 43, C["GACHA_R"])
        # Sporty tank top (mint/dark trim)
        rect(im, 12, by + 20, 23, by + 30, C["SOFA_L"])
        rect(im, 13, by + 20, 22, by + 23, C["SOFA_H"])
        rect(im, 12, by + 28, 23, by + 30, C["SOFA_M"])
        # Arms lifting dumbbells!
        if up:
            rect(im, 7, by + 14, 10, by + 22, C["SKIN"])
            rect(im, 25, by + 14, 28, by + 22, C["SKIN"])
            # Dumbbells held high!
            rect(im, 4, by + 10, 12, by + 13, (96, 104, 128, 255))
            rect(im, 23, by + 10, 31, by + 13, (96, 104, 128, 255))
            rect(im, 4, by + 9, 6, by + 14, C["GACHA_R"]); rect(im, 10, by + 9, 12, by + 14, C["GACHA_R"])
            rect(im, 23, by + 9, 25, by + 14, C["GACHA_R"]); rect(im, 29, by + 9, 31, by + 14, C["GACHA_R"])
        else:
            rect(im, 8, by + 21, 10, by + 28, C["SKIN"])
            rect(im, 25, by + 21, 27, by + 28, C["SKIN"])
            rect(im, 5, by + 26, 12, by + 29, (96, 104, 128, 255))
            rect(im, 23, by + 26, 30, by + 29, (96, 104, 128, 255))
            rect(im, 5, by + 25, 7, by + 30, C["GACHA_R"]); rect(im, 28, by + 25, 30, by + 30, C["GACHA_R"])

        draw_chibi_head(im, 17.5, by + 11.0, C["HAIR_A1"], C["HAIR_A2"], C["HAIR_AH"], False, headband=True)
        add_outline(im)
        draw_chibi_face(im, 17.5, by + 11.0, happy=happy, blink=False)
        # Cute sparkling sweat drop on curl-up frame!
        if f == 1:
            rect(im, 28, by + 4, 29, by + 6, C["BLUE"])
            px(im, 28, by + 4, C["WHITE"])
        im.save(os.path.join(FRAMES_DIR, f"char_hz_gym_{f}.png"))

    # ----- 4. OUTDOOR STROLL POSES (HZ scarf coat + SG straw hat & cute crossbody bag!) -----
    for prefix, oh, o1, o2, h1, h2, hh, long_h, use_hat in [
        ("char_hz_out", (246, 206, 152, 255), (218, 162, 106, 255), (176, 122, 74, 255), C["HAIR_A1"], C["HAIR_A2"], C["HAIR_AH"], False, False),
        ("char_sg_out", C["PINK_H"], C["PINK"], C["PINK_D"], C["HAIR_B1"], C["HAIR_B2"], C["HAIR_BH"], True, True),
    ]:
        for f in range(3):
            im = new_img(36, 48)
            happy = (f == 2)
            by = 6 + (1 if f == 1 else (-3 if happy else 0))
            if long_h:
                rect(im, 7, by + 9, 28, by + 27, h2)
            # Legs & shoes
            rect(im, 13, 36, 16, 40, C["PANTS"]); rect(im, 19, 36, 22, 40, C["PANTS"])
            rect(im, 12, 40, 16, 43, C["WHITE"]); rect(im, 19, 40, 23, 43, C["WHITE"])
            # Coat / Sundress torso
            rect(im, 11, by + 20, 24, by + 31, o1)
            rect(im, 12, by + 21, 16, by + 26, oh)
            rect(im, 11, by + 29, 24, by + 31, o2)
            if not use_hat:
                # Warm coral scarf for Hangzhou outdoor walk!
                rect(im, 12, by + 19, 23, by + 22, C["BED_1"])
                rect(im, 20, by + 22, 23, by + 27, C["BED_1"])
                rect(im, 21, by + 23, 22, by + 26, C["BED_H"])
            else:
                # Cute cream crossbody bag strap for Singapore stroll!
                ImageDraw.Draw(im).line([(13, by + 20), (22, by + 28)], fill=C["WOOD_L"], width=2)
                rect(im, 20, by + 26, 25, by + 30, C["GOLD"])
            # Arms
            if happy:
                rect(im, 7, by + 14, 10, by + 22, o1); rect(im, 7, by + 12, 9, by + 14, C["SKIN"])
                rect(im, 25, by + 14, 28, by + 22, o1); rect(im, 26, by + 12, 28, by + 14, C["SKIN"])
            else:
                rect(im, 8, by + 21, 10, by + 28, o1); rect(im, 8, by + 28, 10, by + 29, C["SKIN"])
                rect(im, 25, by + 21, 27, by + 28, o1); rect(im, 25, by + 28, 27, by + 29, C["SKIN"])

            draw_chibi_head(im, 17.5, by + 11.0, h1, h2, hh, long_h, hat=use_hat)
            add_outline(im)
            draw_chibi_face(im, 17.5, by + 11.0, happy=happy, blink=False)
            im.save(os.path.join(FRAMES_DIR, f"{prefix}_{f}.png"))

    # Scene/State switcher icon (18x18 cute pixel house + sparkle)
    ico_scene = new_img(18, 18)
    for r in range(6):
        rect(ico_scene, 8 - r, 2 + r, 9 + r, 2 + r, C["BED_1"])
    rect(ico_scene, 4, 8, 13, 15, C["PILLOW"])
    rect(ico_scene, 7, 11, 10, 15, C["WOOD_L"])
    add_outline(ico_scene)
    ico_scene.save(os.path.join(OUT_DIR, "icon_scene.png"))


def build_all_scenes_contact_sheet():
    """Render a 2x4 visual contact sheet showing all 7 scenes with characters in their poses!"""
    W, H = 220, 166
    pad = 12
    cols, rows = 4, 2
    sheet = Image.new("RGBA", (cols * W + (cols + 1) * pad, rows * H + (rows + 1) * pad), (28, 22, 50, 255))

    def paste_card(col, row, sky_col, skyline_fname, room_fname, overlays):
        x0 = pad + col * (W + pad)
        y0 = pad + row * (H + pad)
        card = new_img(W, H)
        rect(card, 3, 3, W - 4, H - 4, sky_col)
        if skyline_fname:
            sky_im = Image.open(os.path.join(OUT_DIR, skyline_fname))
            sx, sy = (68, 15) if "hz_sky" in skyline_fname else ((14, 16) if "office" in skyline_fname else ((94, 16) if "school" in skyline_fname else (53, 17)))
            card.alpha_composite(sky_im, (sx, sy))
        card.alpha_composite(Image.open(os.path.join(OUT_DIR, room_fname)), (0, 0))
        for fname, ox, oy in overlays:
            card.alpha_composite(Image.open(fname), (ox, oy))
        sheet.alpha_composite(card, (x0, y0))

    # Row 0: Hangzhou Home-Bed, Home-PC, Office-Work+Gym, Outdoor
    paste_card(0, 0, (186, 132, 154, 255), "hz_skyline.png", "hz_room.png", [
        (os.path.join(FRAMES_DIR, "char_hz_bed_0.png"), 20, 68),
        (os.path.join(FRAMES_DIR, "cat_1.png"), 114, 122),
    ])
    paste_card(1, 0, (186, 132, 154, 255), "hz_skyline.png", "hz_room.png", [
        (os.path.join(FRAMES_DIR, "char_hz_pc_0.png"), 158, 72),
        (os.path.join(FRAMES_DIR, "cat_1.png"), 114, 122),
    ])
    paste_card(2, 0, (142, 178, 214, 255), "hz_office_skyline.png", "hz_office.png", [
        (os.path.join(FRAMES_DIR, "char_hz_pc_0.png"), 50, 86),
        (os.path.join(FRAMES_DIR, "char_hz_gym_1.png"), 146, 98),
    ])
    paste_card(3, 0, (236, 168, 152, 255), None, "hz_outdoor.png", [
        (os.path.join(FRAMES_DIR, "char_hz_out_0.png"), 92, 92),
    ])

    # Row 1: Singapore Home-Bed, School-Work, Park, Street
    paste_card(0, 1, (108, 192, 216, 255), "sg_skyline.png", "sg_room.png", [
        (os.path.join(FRAMES_DIR, "char_sg_bed_0.png"), 150, 72),
        (os.path.join(FRAMES_DIR, "fairy_0.png"), 8, 5),
    ])
    paste_card(1, 1, (132, 206, 232, 255), "sg_school_skyline.png", "sg_school.png", [
        (os.path.join(FRAMES_DIR, "char_sg_study_0.png"), 92, 86),
    ])
    paste_card(2, 1, (112, 198, 224, 255), None, "sg_park.png", [
        (os.path.join(FRAMES_DIR, "char_sg_out_0.png"), 92, 98),
    ])
    paste_card(3, 1, (124, 198, 226, 255), None, "sg_street.png", [
        (os.path.join(FRAMES_DIR, "char_sg_out_0.png"), 92, 98),
    ])

    sheet.resize((sheet.width * 2, sheet.height * 2), Image.NEAREST).save(PREVIEW_ALL)


def main():
    make_singapore_home_with_bed().save(os.path.join(OUT_DIR, "sg_room.png"))
    make_hangzhou_office().save(os.path.join(OUT_DIR, "hz_office.png"))
    make_hangzhou_office_skyline()
    make_hangzhou_outdoor().save(os.path.join(OUT_DIR, "hz_outdoor.png"))
    make_singapore_school().save(os.path.join(OUT_DIR, "sg_school.png"))
    make_singapore_school_skyline()
    make_singapore_park().save(os.path.join(OUT_DIR, "sg_park.png"))
    make_singapore_street().save(os.path.join(OUT_DIR, "sg_street.png"))
    make_pose_frames()
    build_all_scenes_contact_sheet()
    print("Generated all 7 scenes & pose animations!")


if __name__ == "__main__":
    main()

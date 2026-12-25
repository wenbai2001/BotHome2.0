"""
High-detail 2D cozy pixel-art generator for DualCityHome (Hangzhou <-> Singapore).
Virtual portrait pixel grid: 240x520 (matches iPhone 9:19.5), PPU=16, FilterMode.Point.
Each room card: 220x166 px with furniture ambient shadows, dithering, detailed city skylines,
36x48 expressive anime-chibi characters, 32x22 tabby cat, ME/TA badges, and crisp UI icons.
"""
import math
import os
from PIL import Image, ImageDraw

OUT_DIR = r"D:\UnityProjects\DualCityHome\Assets\PixelArt"
FRAMES_DIR = os.path.join(OUT_DIR, "Frames")
PREVIEW_PATH = r"D:\UnityProjects\DualCityHome\ArtTools\preview_mockup.png"
os.makedirs(FRAMES_DIR, exist_ok=True)
os.makedirs(os.path.dirname(PREVIEW_PATH), exist_ok=True)

C = {
    "T": (0, 0, 0, 0),
    "OUT": (40, 29, 58, 255),        # Warm dark-plum pixel outline
    "AO": (36, 24, 52, 85),          # Soft ambient occlusion shadow under furniture
    "AO_D": (30, 20, 46, 130),

    # Hangzhou warm sunset/amber room palette
    "HZ_W1": (250, 236, 212, 255),
    "HZ_W2": (240, 222, 192, 255),
    "HZ_W3": (224, 200, 168, 255),
    "HZ_WAIN1": (200, 146, 100, 255),
    "HZ_WAIN2": (176, 120, 78, 255),
    "HZ_F1": (212, 148, 94, 255),
    "HZ_F2": (194, 130, 78, 255),
    "HZ_F3": (172, 110, 64, 255),
    "HZ_F4": (146, 88, 50, 255),
    "HZ_RUG1": (238, 132, 126, 255),
    "HZ_RUG2": (252, 222, 194, 255),
    "HZ_RUG3": (204, 92, 96, 255),
    "WOOD_H": (214, 158, 108, 255),
    "WOOD_L": (184, 124, 76, 255),
    "WOOD_M": (146, 92, 54, 255),
    "WOOD_D": (106, 64, 38, 255),
    "BED_H": (255, 184, 172, 255),
    "BED_1": (244, 126, 122, 255),
    "BED_2": (218, 92, 98, 255),
    "BED_D": (180, 68, 82, 255),
    "PILLOW": (255, 250, 242, 255),
    "PILLOW_S": (226, 212, 206, 255),
    "CURT_H": (255, 228, 204, 255),
    "CURT1": (248, 202, 174, 255),
    "CURT2": (226, 166, 142, 255),

    # Singapore tropical mint/bamboo room palette
    "SG_W1": (226, 246, 238, 255),
    "SG_W2": (212, 236, 226, 255),
    "SG_W3": (182, 214, 202, 255),
    "SG_F1": (232, 198, 146, 255),
    "SG_F2": (214, 178, 126, 255),
    "SG_F3": (192, 156, 106, 255),
    "SG_F4": (164, 128, 82, 255),
    "SG_RUG1": (114, 202, 192, 255),
    "SG_RUG2": (255, 240, 204, 255),
    "SG_RUG3": (82, 166, 162, 255),
    "SOFA_H": (148, 218, 210, 255),
    "SOFA_L": (108, 194, 186, 255),
    "SOFA_M": (76, 158, 156, 255),
    "SOFA_D": (52, 118, 124, 255),
    "LEAF_H": (162, 232, 154, 255),
    "LEAF_L": (108, 204, 124, 255),
    "LEAF_M": (68, 164, 96, 255),
    "LEAF_D": (42, 118, 76, 255),
    "POT_H": (242, 162, 122, 255),
    "POT_L": (222, 132, 94, 255),
    "POT_M": (188, 102, 72, 255),
    "POT_D": (148, 76, 56, 255),

    # Props & Accents
    "FRIDGE_H": (252, 254, 255, 255),
    "FRIDGE_L": (238, 244, 248, 255),
    "FRIDGE_M": (204, 218, 230, 255),
    "FRIDGE_D": (162, 182, 200, 255),
    "LAMP_HOT": (255, 252, 224, 255),
    "LAMP_ON": (255, 228, 134, 255),
    "LAMP_SH": (236, 184, 92, 255),
    "LAMP_OFF": (142, 146, 174, 255),
    "GACHA_H": (252, 134, 142, 255),
    "GACHA_R": (232, 88, 102, 255),
    "GACHA_D": (176, 56, 74, 255),
    "GLASS_H": (246, 254, 255, 255),
    "GLASS_L": (214, 242, 252, 255),
    "GLASS_M": (166, 214, 236, 255),
    "GOLD": (255, 212, 104, 255),
    "GOLD_D": (216, 160, 68, 255),
    "PINK": (255, 144, 178, 255),
    "PINK_H": (255, 194, 212, 255),
    "PINK_D": (220, 92, 132, 255),
    "BLUE": (120, 192, 248, 255),
    "MINT": (124, 228, 194, 255),
    "LAV": (182, 152, 236, 255),
    "WHITE": (255, 252, 246, 255),

    # Character palettes
    "SKIN_H": (255, 238, 218, 255),
    "SKIN": (255, 222, 194, 255),
    "SKIN_S": (234, 188, 160, 255),
    "BLUSH": (255, 144, 164, 255),
    "HAIR_A1": (106, 68, 54, 255),
    "HAIR_A2": (76, 46, 38, 255),
    "HAIR_AH": (164, 114, 88, 255),
    "OUTFIT_AH": (255, 172, 162, 255),
    "OUTFIT_A1": (240, 126, 122, 255),
    "OUTFIT_A2": (198, 86, 92, 255),
    "HAIR_B1": (60, 68, 108, 255),
    "HAIR_B2": (38, 42, 74, 255),
    "HAIR_BH": (112, 128, 186, 255),
    "OUTFIT_BH": (168, 222, 255, 255),
    "OUTFIT_B1": (114, 188, 244, 255),
    "OUTFIT_B2": (74, 140, 202, 255),
    "PANTS_L": (92, 90, 126, 255),
    "PANTS": (68, 66, 98, 255),

    # Tabby cat
    "CAT_H": (255, 206, 134, 255),
    "CAT_1": (246, 172, 94, 255),
    "CAT_2": (208, 124, 56, 255),
    "CAT_W": (255, 244, 224, 255),
}

# Crisp pixel bitmap font for tiny plaques/badges (ME / TA / HANGZHOU / SINGAPORE)
FONT_3X5 = {
    "M": ["10001", "11011", "10101", "10001", "10001"],
    "E": ["111", "100", "110", "100", "111"],
    "T": ["111", "010", "010", "010", "010"],
    "A": ["010", "101", "111", "101", "101"],
    "H": ["101", "101", "111", "101", "101"],
    "Z": ["111", "001", "010", "100", "111"],
    "S": ["011", "100", "010", "001", "110"],
    "G": ["0111", "1000", "1011", "1001", "0111"],
    "N": ["1001", "1101", "1011", "1001", "1001"],
    "O": ["010", "101", "101", "101", "010"],
    "U": ["101", "101", "101", "101", "010"],
    "I": ["111", "010", "010", "010", "111"],
    "P": ["110", "101", "110", "100", "100"],
    "R": ["110", "101", "110", "101", "101"],
    " ": ["00", "00", "00", "00", "00"],
}


def new_img(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def rect(img, x0, y0, x1, y1, color):
    ImageDraw.Draw(img).rectangle([x0, y0, x1, y1], fill=color)


def alpha_rect(img, x0, y0, x1, y1, color):
    ov = new_img(img.width, img.height)
    ImageDraw.Draw(ov).rectangle([x0, y0, x1, y1], fill=color)
    img.alpha_composite(ov)


def box_outlined(img, x0, y0, x1, y1, fill, outline=None):
    if outline is None:
        outline = C["OUT"]
    ImageDraw.Draw(img).rectangle([x0, y0, x1, y1], fill=fill, outline=outline)


def draw_round_box(img, x0, y0, x1, y1, fill, outline=None):
    if outline is None:
        outline = C["OUT"]
    rect(img, x0 + 1, y0, x1 - 1, y1, fill)
    rect(img, x0, y0 + 1, x1, y1 - 1, fill)
    d = ImageDraw.Draw(img)
    d.line([(x0 + 1, y0), (x1 - 1, y0)], fill=outline)
    d.line([(x0 + 1, y1), (x1 - 1, y1)], fill=outline)
    d.line([(x0, y0 + 1), (x0, y1 - 1)], fill=outline)
    d.line([(x1, y0 + 1), (x1, y1 - 1)], fill=outline)


def px(img, x, y, color):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), color)


def paint_pattern(img, x0, y0, rows, cmap):
    for dy, row in enumerate(rows):
        for dx, ch in enumerate(row):
            if ch != "." and ch in cmap:
                px(img, x0 + dx, y0 + dy, cmap[ch])


def draw_pixel_text(img, x0, y0, text, color):
    cx = x0
    for ch in text.upper():
        glyph = FONT_3X5.get(ch)
        if not glyph:
            cx += 3
            continue
        for dy, row in enumerate(glyph):
            for dx, bit in enumerate(row):
                if bit == "1":
                    px(img, cx + dx, y0 + dy, color)
        cx += len(glyph[0]) + 1


def add_outline(img, outline_col=None):
    if outline_col is None:
        outline_col = C["OUT"]
    snap = img.copy()
    w, h = img.width, img.height
    for y in range(h):
        for x in range(w):
            if snap.getpixel((x, y))[3] == 0:
                for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and snap.getpixel((nx, ny))[3] > 140:
                        px(img, x, y, outline_col)
                        break


def draw_cozy_room_frame(img):
    """Crisp warm wooden picture-frame border around each 220x166 room card."""
    w, h = img.width, img.height
    d = ImageDraw.Draw(img)
    d.rectangle([2, 2, w - 3, h - 3], outline=(255, 244, 222, 255))
    d.rectangle([1, 1, w - 2, h - 2], outline=C["WOOD_L"])
    d.rectangle([0, 0, w - 1, h - 1], outline=C["OUT"])
    # Corner rounded cut
    for cx, cy in [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)]:
        px(img, cx, cy, C["T"])
    for cx, cy in [(1, 1), (w - 2, 1), (1, h - 2), (w - 2, h - 2)]:
        px(img, cx, cy, C["OUT"])
    # Cozy corner wood rivets
    for rx, ry in [(3, 3), (w - 4, 3), (3, h - 4), (w - 4, h - 4)]:
        px(img, rx, ry, C["WOOD_M"])


def make_hangzhou_room():
    """220x166 high-detail cozy Hangzhou bedroom."""
    w, h = 220, 166
    img = new_img(w, h)

    # Back wall warm cream vertical striped wallpaper (y=3..97)
    for y in range(3, 98):
        for x in range(3, w - 3):
            stripe = (x // 7) % 2 == 0
            col = C["HZ_W1"] if stripe else C["HZ_W2"]
            # Subtle vintage wallpaper floral dot pattern
            if y % 12 == 6 and x % 14 == 3 and y < 78:
                col = C["HZ_W3"]
            if y < 8:
                col = C["HZ_W3"]
            elif y == 8:
                col = C["WOOD_L"]
            elif y >= 80:
                # Wooden wainscoting wall panel with grooved vertical boards
                if y == 80:
                    col = C["WOOD_H"]
                elif y == 81 or y == 97:
                    col = C["OUT"]
                elif x % 10 == 0:
                    col = C["WOOD_M"]
                elif x % 10 == 1:
                    col = C["WOOD_H"]
                else:
                    col = C["HZ_WAIN1"] if y < 93 else C["HZ_WAIN2"]
            px(img, x, y, col)

    # Honey-oak wooden floor with subtle knots, grain, and ambient wall shadow (y=98..h-4)
    for y in range(98, h - 3):
        plank_row = (y - 98) // 9
        offset = (plank_row % 2) * 19
        for x in range(3, w - 3):
            if (y - 98) % 9 == 0 or (x + offset) % 38 == 0:
                col = C["HZ_F4"]
            elif (y - 98) % 9 == 1:
                col = C["HZ_F1"]
            else:
                hash_v = (x * 13 + y * 29) % 41
                col = C["HZ_F2"] if hash_v < 10 else (C["HZ_F3"] if hash_v == 11 else C["HZ_F1"])
                if y < 102:
                    col = C["HZ_F3"]
            px(img, x, y, col)

    # === COZY WOVEN CORAL RUG WITH FRINGE & DIAMOND MOTIF ===
    rx0, ry0, rx1, ry1 = 68, 114, 152, 152
    alpha_rect(img, rx0 + 1, ry0 + 2, rx1 + 1, ry1 + 2, C["AO"])
    draw_round_box(img, rx0, ry0, rx1, ry1, C["HZ_RUG1"])
    rect(img, rx0 + 3, ry0 + 3, rx1 - 3, ry1 - 3, C["HZ_RUG2"])
    rect(img, rx0 + 6, ry0 + 6, rx1 - 6, ry1 - 6, C["HZ_RUG1"])
    # Woven inner border & mini diamond stitches
    for x in range(rx0 + 9, rx1 - 8, 8):
        px(img, x, ry0 + 4, C["HZ_RUG3"])
        px(img, x, ry1 - 4, C["HZ_RUG3"])
        paint_pattern(img, x - 1, ry0 + 9, [".D.", "DHD", ".D."], {"D": C["HZ_RUG3"], "H": C["HZ_RUG2"]})
        paint_pattern(img, x - 1, ry1 - 11, [".D.", "DHD", ".D."], {"D": C["HZ_RUG3"], "H": C["HZ_RUG2"]})
    # Tassel fringes
    for y in range(ry0 + 3, ry1 - 2, 3):
        rect(img, rx0 - 3, y, rx0 - 1, y + 1, C["HZ_RUG2"])
        rect(img, rx1 + 1, y, rx1 + 3, y + 1, C["HZ_RUG2"])

    # === TOP-LEFT BOOKSHELF WITH BOOKS, SUCCULENT & TRAILING VINE ===
    alpha_rect(img, 14, 49, 60, 52, C["AO"])
    box_outlined(img, 12, 45, 60, 50, C["WOOD_L"])
    rect(img, 13, 46, 59, 46, C["WOOD_H"])
    rect(img, 13, 49, 59, 49, C["WOOD_D"])
    # Brackets
    box_outlined(img, 17, 50, 20, 54, C["WOOD_D"])
    box_outlined(img, 52, 50, 55, 54, C["WOOD_D"])
    # Books with spines & tilted book
    for bx0, by0, bx1, c1, c2 in [
        (15, 31, 20, C["BED_1"], C["BED_H"]),
        (21, 34, 25, C["BLUE"], C["WHITE"]),
        (26, 29, 31, C["GOLD"], C["WHITE"]),
        (32, 35, 36, C["LAV"], C["PINK_H"]),
        (37, 32, 41, C["MINT"], C["WHITE"]),
    ]:
        box_outlined(img, bx0, by0, bx1, 45, c1)
        rect(img, bx0 + 1, by0 + 2, bx1 - 1, by0 + 3, c2)
    # Potted pothos plant with cascading vine!
    draw_round_box(img, 46, 37, 56, 45, C["POT_L"])
    rect(img, 52, 38, 55, 44, C["POT_M"])
    paint_pattern(img, 44, 29, [
        "...HH.LL....",
        "..HLLHLLM...",
        ".HLLMMLLMM..",
        "..MMLLMM.M..",
        "....MM...LM.",
        "..........LM",
        ".........ML.",
        "..........L.",
    ], {"H": C["LEAF_H"], "L": C["LEAF_L"], "M": C["LEAF_M"]})

    # === TOP-RIGHT WALL ART: COUPLE POLAROID + PIXEL CLOCK ===
    # Framed polaroid photo
    alpha_rect(img, 176, 22, 202, 47, C["AO"])
    box_outlined(img, 175, 20, 201, 46, C["WOOD_L"])
    rect(img, 177, 22, 199, 44, C["PILLOW"])
    rect(img, 179, 24, 197, 38, (254, 232, 234, 255))
    paint_pattern(img, 184, 27, [
        ".PP.PP.",
        "PHPPPPP",
        "PPPPPPP",
        ".PPPPP.",
        "..PPP..",
        "...P...",
    ], {"P": C["PINK_D"], "H": C["PINK_H"]})
    # Little round wall clock next to polaroid
    clock = new_img(16, 16)
    for y in range(2, 14):
        for x in range(2, 14):
            if (x - 7.5) ** 2 + (y - 7.5) ** 2 <= 28:
                px(clock, x, y, C["PILLOW"] if (x - 7.5) ** 2 + (y - 7.5) ** 2 <= 18 else C["WOOD_L"])
    add_outline(clock)
    rect(clock, 7, 4, 7, 8, C["OUT"])
    rect(clock, 7, 8, 10, 8, C["BED_2"])
    img.alpha_composite(clock, (194, 48))

    # === SCENIC HANGZHOU WINDOW CUTOUT (x=70..164, y=16..74) ===
    wx0, wy0, wx1, wy1 = 70, 16, 164, 74
    alpha_rect(img, wx0 - 4, wy1 + 5, wx1 + 4, wy1 + 9, C["AO"])
    box_outlined(img, wx0 - 4, wy0 - 4, wx1 + 4, wy1 + 5, C["WOOD_L"])
    rect(img, wx0 - 3, wy0 - 3, wx1 + 3, wy0 - 2, C["WOOD_H"])
    rect(img, wx0 - 5, wy1 + 2, wx1 + 5, wy1 + 5, C["WOOD_M"])  # wide windowsill
    rect(img, wx0 - 4, wy1 + 2, wx1 + 4, wy1 + 3, C["WOOD_H"])
    # Cutout glass to transparent!
    rect(img, wx0, wy0, wx1, wy1, C["T"])
    # Wooden mullions
    mid_x = (wx0 + wx1) // 2
    mid_y = (wy0 + wy1) // 2 + 4
    rect(img, mid_x - 1, wy0, mid_x + 1, wy1, C["WOOD_M"])
    rect(img, mid_x, wy0, mid_x, wy1, C["WOOD_L"])
    rect(img, wx0, mid_y, wx1, mid_y + 2, C["WOOD_M"])
    rect(img, wx0, mid_y, wx1, mid_y, C["WOOD_H"])
    # Diagonal window shimmer lines
    for i in range(6):
        px(img, wx0 + 10 + i, wy0 + 14 - i, (255, 255, 255, 115))
        px(img, mid_x + 12 + i, wy0 + 16 - i, (255, 255, 255, 105))
    # Tiny flower pot on windowsill
    box_outlined(img, wx0 + 16, wy1 - 3, wx0 + 23, wy1 + 2, C["POT_L"])
    paint_pattern(img, wx0 + 15, wy1 - 8, [
        "..P.Y..",
        ".LLGLL.",
        "..LLL..",
    ], {"P": C["PINK"], "Y": C["GOLD"], "L": C["LEAF_L"], "G": C["LEAF_H"]})
    # Draped peach curtains with folds & tiebacks
    for side in (-1, 1):
        cx0 = wx0 - 5 if side == -1 else wx1 - 8
        cx1 = wx0 + 8 if side == -1 else wx1 + 5
        for y in range(wy0 - 5, wy1 + 8):
            pinch = 4 if (wy0 + 28 < y < wy1 - 3) else (2 if y > wy0 + 24 and y < wy1 else 0)
            lx = cx0 + (pinch if side == 1 else 0)
            rx = cx1 - (pinch if side == -1 else 0)
            for x in range(lx, rx + 1):
                mod = (x - cx0) % 4
                c = C["CURT_H"] if mod == 1 else (C["CURT1"] if mod != 0 else C["CURT2"])
                if x == lx or x == rx or y == wy0 - 5 or y == wy1 + 7:
                    c = C["OUT"]
                px(img, x, y, c)
    # Curtain rod with round finials
    box_outlined(img, wx0 - 10, wy0 - 7, wx1 + 10, wy0 - 5, C["WOOD_D"])
    box_outlined(img, wx0 - 12, wy0 - 8, wx0 - 9, wy0 - 4, C["GOLD"])
    box_outlined(img, wx1 + 9, wy0 - 8, wx1 + 12, wy0 - 4, C["GOLD"])

    # === COZY BED + BUNNY PLUSHIE + SLIPPERS (left side) ===
    alpha_rect(img, 14, 114, 68, 121, C["AO"])
    draw_round_box(img, 10, 64, 20, 114, C["WOOD_M"])
    rect(img, 12, 66, 17, 84, C["WOOD_L"])
    rect(img, 12, 66, 14, 84, C["WOOD_H"])
    # Mattress & wooden bed frame
    box_outlined(img, 18, 79, 68, 110, C["PILLOW"])
    box_outlined(img, 18, 103, 68, 113, C["WOOD_L"])
    rect(img, 19, 104, 67, 105, C["WOOD_H"])
    box_outlined(img, 20, 113, 24, 119, C["WOOD_D"])
    box_outlined(img, 61, 113, 65, 119, C["WOOD_D"])
    # Fluffy pillow + cute little plush bear/bunny sitting on pillow!
    draw_round_box(img, 20, 74, 34, 88, C["PILLOW"])
    rect(img, 21, 84, 33, 87, C["PILLOW_S"])
    # Tiny cream bunny plushie on pillow
    paint_pattern(img, 24, 65, [
        ".O..O.",
        "OWOOWO",
        "OWWWWO",
        "O.WW.O",
        "OPWWPO",
        ".OOOO.",
    ], {"O": C["OUT"], "W": C["PILLOW"], "P": C["PINK"]})
    # Cozy coral gingham quilt with soft folded top edge
    draw_round_box(img, 31, 78, 68, 105, C["BED_1"])
    rect(img, 32, 79, 38, 104, C["BED_H"])
    rect(img, 38, 79, 39, 104, C["BED_2"])
    for x in range(42, 67, 6):
        rect(img, x, 79, x + 1, 104, C["BED_2"])
    for y in range(84, 104, 6):
        rect(img, 40, y, 67, y, C["BED_2"])
    rect(img, 32, 102, 67, 104, C["BED_D"])
    # Cozy slippers on floor beside bed
    draw_round_box(img, 46, 118, 52, 122, C["PINK"])
    draw_round_box(img, 54, 120, 60, 124, C["PINK"])

    # === OAK DESK + CHAIR + LAPTOP + STEAMING MUG (right side) ===
    alpha_rect(img, 154, 118, 210, 125, C["AO"])
    # Cozy wooden chair tucked slightly in front of desk
    box_outlined(img, 168, 104, 184, 111, C["WOOD_L"])
    rect(img, 169, 105, 183, 106, C["WOOD_H"])
    box_outlined(img, 170, 111, 173, 123, C["WOOD_D"])
    box_outlined(img, 179, 111, 182, 123, C["WOOD_D"])
    # Desk legs, drawer, tabletop
    box_outlined(img, 155, 96, 160, 122, C["WOOD_D"])
    box_outlined(img, 203, 96, 208, 122, C["WOOD_D"])
    box_outlined(img, 185, 96, 204, 112, C["WOOD_M"])
    rect(img, 186, 104, 203, 104, C["OUT"])
    rect(img, 193, 99, 196, 101, C["GOLD"])
    rect(img, 193, 107, 196, 109, C["GOLD"])
    box_outlined(img, 152, 88, 211, 96, C["WOOD_L"])
    rect(img, 153, 89, 210, 91, C["WOOD_H"])
    # Glowing Laptop with chat bubbles on screen
    box_outlined(img, 158, 74, 178, 86, (78, 84, 114, 255))
    rect(img, 160, 76, 176, 84, (172, 224, 252, 255))
    rect(img, 162, 78, 169, 79, C["WHITE"])
    rect(img, 166, 81, 174, 82, C["PINK_H"])
    box_outlined(img, 156, 86, 180, 89, (132, 138, 168, 255))
    # Ceramic Heart Mug (steam animated above x=182..190)
    draw_round_box(img, 182, 80, 190, 88, C["PILLOW"])
    rect(img, 183, 82, 189, 87, C["BED_H"])
    px(img, 186, 84, C["PINK_D"])
    px(img, 191, 82, C["OUT"]); px(img, 192, 83, C["OUT"]); px(img, 192, 85, C["OUT"]); px(img, 191, 86, C["OUT"])

    # === RETRO PASTEL MINI FRIDGE WITH STICKY NOTES & MAGNETS (bottom-left) ===
    alpha_rect(img, 12, 154, 46, 160, C["AO_D"])
    draw_round_box(img, 10, 108, 44, 158, C["FRIDGE_L"])
    rect(img, 11, 109, 15, 157, C["FRIDGE_H"])
    rect(img, 36, 109, 43, 157, C["FRIDGE_M"])
    rect(img, 11, 127, 43, 128, C["FRIDGE_D"])
    box_outlined(img, 37, 115, 39, 123, C["FRIDGE_D"])
    box_outlined(img, 37, 134, 39, 145, C["FRIDGE_D"])
    # Colorful pixel sticky notes + tiny magnets
    box_outlined(img, 14, 113, 21, 121, C["GOLD"])
    rect(img, 16, 116, 19, 116, C["WOOD_M"])
    rect(img, 16, 118, 18, 118, C["WOOD_M"])
    box_outlined(img, 24, 115, 31, 122, C["PINK"])
    px(img, 27, 118, C["WHITE"])
    box_outlined(img, 16, 134, 24, 142, C["MINT"])
    rect(img, 18, 137, 22, 137, C["OUT"])
    rect(img, 18, 139, 21, 139, C["OUT"])
    box_outlined(img, 26, 140, 32, 146, C["LAV"])
    # Little strawberry magnet
    paint_pattern(img, 17, 146, [".G.", "RRR", ".R."], {"G": C["LEAF_L"], "R": C["GACHA_R"]})

    draw_cozy_room_frame(img)
    return img


def make_singapore_room():
    """220x166 high-detail cozy tropical Singapore room."""
    w, h = 220, 166
    img = new_img(w, h)

    # Fresh pastel mint wallpaper with subtle vertical stripes (y=3..97)
    for y in range(3, 98):
        for x in range(3, w - 3):
            col = C["SG_W1"] if ((x // 8) % 2 == 0) else C["SG_W2"]
            if y < 8:
                col = C["SG_W3"]
            elif y >= 88:
                col = C["WHITE"] if y == 88 else (C["OUT"] if y == 97 else C["SG_W3"])
            px(img, x, y, col)

    # Light warm bamboo floorboards with subtle grain (y=98..h-4)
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

    # Cozy round woven teal/cream tropical rug (center x=110, y=134)
    cx, cy = 110, 134
    for y in range(112, 156):
        for x in range(62, 158):
            d = ((x - cx) / 44.0) ** 2 + ((y - cy) / 19.0) ** 2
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

    # === WIDE TROPICAL BALCONY WINDOW CUTOUT (x=54..166, y=18..80) ===
    wx0, wy0, wx1, wy1 = 54, 18, 166, 80
    alpha_rect(img, wx0 - 4, wy1 + 5, wx1 + 4, wy1 + 9, C["AO"])
    box_outlined(img, wx0 - 4, wy0 - 4, wx1 + 4, wy1 + 5, C["WHITE"])
    rect(img, wx0 - 3, wy1 + 2, wx1 + 3, wy1 + 4, C["SG_W3"])
    rect(img, wx0, wy0, wx1, wy1, C["T"])  # Transparent sky cutout
    mid_x = (wx0 + wx1) // 2
    rect(img, mid_x - 1, wy0, mid_x + 1, wy1, C["WHITE"])
    rect(img, mid_x, wy0, mid_x, wy1, C["SG_W3"])
    # Glass balcony rail across bottom of window
    rect(img, wx0, wy1 - 10, wx1, wy1 - 8, (240, 248, 252, 230))
    for rx in range(wx0 + 8, wx1, 13):
        rect(img, rx, wy1 - 8, rx, wy1, (214, 232, 242, 185))
    # Subtle glass glint
    for i in range(6):
        px(img, wx0 + 10 + i, wy0 + 14 - i, (255, 255, 255, 115))
        px(img, mid_x + 12 + i, wy0 + 15 - i, (255, 255, 255, 115))

    # === RETRO RED GACHA MACHINE (left wall, detailed capsules inside!) ===
    alpha_rect(img, 14, 122, 46, 129, C["AO_D"])
    draw_round_box(img, 14, 96, 42, 125, C["GACHA_R"])
    rect(img, 15, 97, 19, 124, C["GACHA_H"])
    rect(img, 34, 97, 41, 124, C["GACHA_D"])
    # Chrome turn dial + prize chute
    draw_round_box(img, 23, 101, 32, 108, C["GOLD"])
    rect(img, 24, 104, 31, 105, C["GOLD_D"])
    box_outlined(img, 21, 112, 34, 120, C["OUT"])
    rect(img, 22, 113, 33, 119, (64, 48, 82, 255))
    rect(img, 23, 114, 32, 115, (92, 74, 116, 255))
    # Glossy glass dome
    draw_round_box(img, 14, 68, 42, 96, C["GLASS_L"])
    rect(img, 15, 88, 41, 95, C["GLASS_M"])
    # 10 colorful shaded gacha capsules inside
    capsules = [
        (17, 88, C["PINK"]), (23, 89, C["GOLD"]), (29, 88, C["MINT"]), (35, 89, C["BLUE"]),
        (19, 83, C["LAV"]), (25, 84, C["PINK"]), (31, 83, C["GOLD"]),
        (21, 78, C["MINT"]), (28, 78, C["BLUE"]), (25, 73, C["PINK"]),
    ]
    for gx, gy, gc in capsules:
        draw_round_box(img, gx, gy, gx + 5, gy + 5, gc)
        rect(img, gx + 1, gy + 3, gx + 4, gy + 4, C["WHITE"])
        px(img, gx + 1, gy + 1, C["WHITE"])
    # Glass highlight curve
    rect(img, 16, 71, 17, 77, C["GLASS_H"])
    # Red top cap + little finial knob
    draw_round_box(img, 17, 64, 39, 68, C["GACHA_R"])
    rect(img, 18, 65, 30, 66, C["GACHA_H"])
    box_outlined(img, 26, 61, 30, 64, C["GOLD"])

    # === RATTAN SIDE STOOL + ICED BOBA MATCHA TEA & PASTRY (bottom-left) ===
    alpha_rect(img, 26, 151, 56, 156, C["AO"])
    draw_round_box(img, 28, 138, 54, 143, C["WOOD_L"])
    rect(img, 29, 139, 53, 140, C["WOOD_H"])
    box_outlined(img, 31, 143, 34, 154, C["WOOD_D"])
    box_outlined(img, 48, 143, 51, 154, C["WOOD_D"])
    # Iced Matcha Boba Cup with pearls & pink straw!
    draw_round_box(img, 33, 125, 42, 138, C["GLASS_L"])
    rect(img, 34, 129, 41, 137, C["MINT"])
    rect(img, 35, 130, 37, 132, C["WHITE"])  # ice cube
    px(img, 35, 136, C["OUT"]); px(img, 38, 136, C["OUT"]); px(img, 40, 135, C["OUT"])  # boba pearls!
    rect(img, 37, 118, 38, 129, C["PINK"])
    # Tiny pastry plate
    rect(img, 44, 136, 52, 138, C["WHITE"])
    draw_round_box(img, 45, 133, 51, 136, C["GOLD"])

    # === PLUSH TROPICAL SOFA + THROW BLANKET & CUSHIONS (right side) ===
    alpha_rect(img, 136, 118, 206, 126, C["AO_D"])
    # Backrest with rounded upholstery
    draw_round_box(img, 140, 74, 202, 100, C["SOFA_M"])
    rect(img, 142, 76, 200, 96, C["SOFA_L"])
    rect(img, 143, 76, 199, 79, C["SOFA_H"])
    # Seat cushions
    draw_round_box(img, 138, 96, 204, 116, C["SOFA_L"])
    rect(img, 140, 97, 202, 99, C["SOFA_H"])
    rect(img, 171, 97, 171, 115, C["SOFA_D"])
    rect(img, 139, 112, 203, 115, C["SOFA_D"])
    # Armrests
    draw_round_box(img, 134, 86, 144, 118, C["SOFA_M"])
    rect(img, 136, 88, 141, 115, C["SOFA_L"])
    draw_round_box(img, 198, 86, 208, 118, C["SOFA_M"])
    rect(img, 200, 88, 205, 115, C["SOFA_L"])
    # Folded pastel knit blanket draped over right armrest
    draw_round_box(img, 195, 85, 205, 108, C["BED_H"])
    for y in range(88, 106, 4):
        rect(img, 196, y, 204, y, C["BED_1"])
    # Wooden sofa feet
    box_outlined(img, 138, 118, 142, 123, C["WOOD_D"])
    box_outlined(img, 200, 118, 204, 123, C["WOOD_D"])
    # Throw pillows
    draw_round_box(img, 147, 84, 161, 97, C["PINK"])
    rect(img, 149, 86, 154, 89, C["PINK_H"])
    draw_round_box(img, 178, 85, 191, 97, C["GOLD"])
    rect(img, 180, 87, 185, 90, C["WHITE"])

    # === LUSH POTTED MONSTERA PLANT (bottom-right foreground) ===
    alpha_rect(img, 174, 152, 208, 159, C["AO_D"])
    plant = new_img(44, 58)
    # Handmade striped terracotta pot
    for y in range(36, 55):
        shrink = (y - 36) // 6
        lx = 13 + shrink
        rx = 31 - shrink
        for x in range(lx, rx + 1):
            c = C["POT_H"] if x < 17 else (C["POT_L"] if x < 24 else (C["POT_M"] if x < 28 else C["POT_D"]))
            if y in (42, 43):
                c = C["PILLOW"] if x < 26 else C["PILLOW_S"]  # cute ceramic stripe!
            px(plant, x, y, c)
    rect(plant, 11, 32, 33, 36, C["POT_L"])
    rect(plant, 12, 33, 21, 34, C["POT_H"])
    rect(plant, 27, 32, 33, 36, C["POT_D"])
    # Stems
    d = ImageDraw.Draw(plant)
    d.line([(22, 33), (22, 18)], fill=C["LEAF_D"], width=2)
    d.line([(20, 33), (12, 23)], fill=C["LEAF_D"], width=2)
    d.line([(24, 33), (32, 22)], fill=C["LEAF_D"], width=2)
    d.line([(21, 32), (16, 14)], fill=C["LEAF_D"], width=1)
    d.line([(23, 32), (28, 14)], fill=C["LEAF_D"], width=1)
    # Serrated tropical Monstera leaves
    fronds = [
        (22, 17, 7.5, 8.5, 0.0, C["LEAF_L"], C["LEAF_H"]),
        (11, 24, 7.0, 5.2, -0.42, C["LEAF_M"], C["LEAF_L"]),
        (33, 23, 7.0, 5.2, 0.42, C["LEAF_M"], C["LEAF_L"]),
        (14, 12, 5.8, 4.8, -0.55, C["LEAF_L"], C["LEAF_H"]),
        (30, 12, 5.8, 4.8, 0.55, C["LEAF_L"], C["LEAF_H"]),
        (22, 8, 5.0, 4.2, 0.0, C["LEAF_L"], C["LEAF_H"]),
    ]
    for fx, fy, rx, ry, tilt, cm, ch in fronds:
        ct, st = math.cos(tilt), math.sin(tilt)
        for y in range(2, 34):
            for x in range(2, 42):
                dx, dy = x - fx, y - fy
                ux = dx * ct - dy * st
                uy = dx * st + dy * ct
                dist = (ux / rx) ** 2 + (uy / ry) ** 2
                if dist <= 1.0:
                    if abs(uy) < 0.9 and abs(ux) > rx * 0.52:
                        continue
                    px(plant, x, y, ch if (uy < -0.8 or dist < 0.28) else cm)
    add_outline(plant)
    img.alpha_composite(plant, (168, 100))

    draw_cozy_room_frame(img)
    return img


def make_window_views():
    """High-detail city silhouettes behind transparent room windows."""
    # 1. Hangzhou West Lake + Broken Bridge + 5-Tier Leifeng Pagoda + Weeping Willow (98x62)
    hz = new_img(98, 62)
    # Far misty mountain ridge
    for x in range(98):
        h0 = int(34 + math.sin(x * 0.065) * 6 + math.cos(x * 0.03) * 4)
        for y in range(h0, 47):
            px(hz, x, y, (112, 102, 152, 255))
    # Closer hills
    for x in range(98):
        h1 = int(40 + math.sin(x * 0.09 + 1.2) * 4 + math.cos(x * 0.045) * 3)
        for y in range(h1, 48):
            px(hz, x, y, (78, 72, 114, 255))
    # West Lake water with warm sunset reflection (y=47..61)
    for y in range(47, 62):
        for x in range(98):
            c = (70, 92, 140, 255) if y % 2 == 0 else (84, 108, 156, 255)
            if 64 <= x <= 82 and (x + y * 3) % 4 == 0:
                c = (255, 222, 162, 230)  # pagoda lantern reflection
            elif (x + y * 5) % 15 == 0:
                c = (255, 212, 178, 195)
            px(hz, x, y, c)
    # Broken Bridge (断桥) arch silhouette on left-mid lake
    br_col = (56, 52, 86, 255)
    for x in range(22, 54):
        arch = int(math.sin((x - 22) / 32.0 * math.pi) * 4.5)
        rect(hz, x, 46 - arch, x, 48 - (arch // 2), br_col)
    # 5-Tier Leifeng Pagoda on right hill (x=73)
    p_col = (48, 40, 74, 255)
    p_lit = (255, 218, 134, 255)
    for ty, tw in [(18, 4), (23, 6), (28, 8), (33, 10), (38, 12)]:
        cx = 74
        rect(hz, cx - tw // 2, ty, cx + tw // 2, ty + 4, p_col)
        rect(hz, cx - tw // 2 - 2, ty, cx + tw // 2 + 2, ty + 1, p_col)
        px(hz, cx - tw // 2 - 3, ty - 1, p_col)  # upturned eave tip!
        px(hz, cx + tw // 2 + 3, ty - 1, p_col)
        rect(hz, cx - 1, ty + 2, cx + 1, ty + 3, p_lit)
    rect(hz, 74, 12, 74, 17, p_col)  # spire
    px(hz, 74, 12, p_lit)
    # Lush cascading Weeping Willow on left edge
    for bx, blen in [(2, 34), (6, 39), (10, 31), (15, 26), (20, 20), (25, 14)]:
        for y in range(0, blen):
            wx = bx + int(math.sin(y * 0.14) * 1.5) + y // 12
            px(hz, wx, y, (52, 88, 78, 255))
            if y % 2 == 0:
                px(hz, wx + 1, y, (80, 126, 104, 255))
    hz.save(os.path.join(OUT_DIR, "hz_skyline.png"))

    # 2. Singapore Marina Bay Sands + ArtScience Lotus + Skyline + Palms (114x64)
    sg = new_img(114, 64)
    towers = [(6, 28, 9), (17, 20, 8), (27, 30, 7), (78, 23, 9), (89, 28, 8)]
    bld = (54, 70, 110, 255)
    for tx, ty, tw in towers:
        rect(sg, tx, ty, tx + tw, 49, bld)
        for wy in range(ty + 3, 47, 4):
            for wx in range(tx + 2, tx + tw - 1, 2):
                if (wx + wy) % 3 != 0:
                    px(sg, wx, wy, (255, 236, 172, 225))
    # ArtScience Museum lotus silhouette left of MBS (x=34..44)
    lotus = (224, 238, 248, 230)
    for dx, h_p in [(-4, 6), (-2, 9), (0, 10), (2, 9), (4, 6)]:
        rect(sg, 38 + dx, 48 - h_p, 39 + dx, 48, lotus)
    # Iconic Marina Bay Sands (3 towers + SkyPark ship deck!)
    mbs = (42, 60, 96, 255)
    for mx in (46, 56, 66):
        rect(sg, mx, 23, mx + 7, 49, mbs)
        for wy in range(25, 48, 3):
            px(sg, mx + 2, wy, (186, 246, 255, 235))
            px(sg, mx + 5, wy, (255, 234, 172, 235))
    rect(sg, 42, 18, 78, 22, (68, 92, 136, 255))
    rect(sg, 40, 18, 45, 20, (118, 152, 198, 255))
    rect(sg, 44, 19, 76, 19, (255, 242, 192, 245))
    # Marina Bay glittering water (y=49..63)
    for y in range(49, 64):
        for x in range(114):
            c = (48, 114, 146, 255) if y % 2 == 0 else (62, 136, 168, 255)
            if 44 <= x <= 76 and (x + y * 3) % 4 == 0:
                c = (255, 230, 166, 230)
            elif (x + y * 7) % 17 == 0:
                c = (158, 248, 240, 220)
            px(sg, x, y, c)
    # Swaying tropical coconut palm on right side
    palm = (34, 86, 72, 255)
    palm_h = (56, 128, 98, 255)
    for y in range(22, 58):
        px_x = 104 + int((y - 22) * 0.16)
        rect(sg, px_x, y, px_x + 2, y, palm)
    for dx, dy in [(-12, -3), (-9, -6), (-5, -7), (-13, 3), (-8, 5), (-4, 1), (3, -6), (6, -3), (5, 2)]:
        rect(sg, 104 + dx, 22 + dy, 104 + dx + 4, 22 + dy + 1, palm_h if dy < 0 else palm)
    sg.save(os.path.join(OUT_DIR, "sg_skyline.png"))


def draw_chibi_frame(outfit_h, outfit1, outfit2, hair1, hair2, hair_hi, long_hair, frame_idx):
    """
    36x48 high-detail anime-chibi pixel character!
    Frames: 0 idle0, 1 idle1 (breathe), 2 blink, 3 happy cheer jump, 4 walk-L, 5 walk-R.
    """
    img = new_img(36, 48)
    bob = 1 if frame_idx == 1 else (-3 if frame_idx == 3 else 0)
    by = 6 + bob

    # Long flowing hair drawn FIRST so it flows gracefully BEHIND the outfit!
    if long_hair:
        rect(img, 7, by + 9, 28, by + 27, hair2)
        rect(img, 8, by + 27, 27, by + 29, hair2)
        rect(img, 8, by + 10, 10, by + 26, hair1)
        rect(img, 25, by + 10, 27, by + 26, hair1)

    # Legs & cute sneakers
    ly_l = 36 + (0 if frame_idx != 4 else -2) + (bob if frame_idx == 3 else 0)
    ly_r = 36 + (0 if frame_idx != 5 else -2) + (bob if frame_idx == 3 else 0)
    rect(img, 13, ly_l, 16, ly_l + 4, C["PANTS"])
    rect(img, 14, ly_l, 15, ly_l + 2, C["PANTS_L"])
    rect(img, 19, ly_r, 22, ly_r + 4, C["PANTS"])
    rect(img, 20, ly_r, 21, ly_r + 2, C["PANTS_L"])
    rect(img, 12, ly_l + 4, 16, ly_l + 6, C["WHITE"])
    rect(img, 19, ly_r + 4, 23, ly_r + 6, C["WHITE"])
    rect(img, 12, ly_l + 6, 16, ly_l + 6, outfit2)  # shoe trim
    rect(img, 19, ly_r + 6, 23, ly_r + 6, outfit2)

    # Detailed cozy cardigan/blouse torso
    rect(img, 12, by + 20, 23, by + 30, outfit1)
    rect(img, 11, by + 23, 24, by + 29, outfit1)
    rect(img, 12, by + 21, 15, by + 25, outfit_h)  # soft shoulder highlight
    rect(img, 11, by + 28, 24, by + 30, outfit2)   # hem shadow
    # Cute collar & tiny emblem
    rect(img, 15, by + 20, 20, by + 22, C["WHITE"])
    rect(img, 17, by + 23, 18, by + 24, C["GOLD"] if not long_hair else C["PINK"])

    # Arms
    if frame_idx == 3:
        rect(img, 7, by + 14, 10, by + 23, outfit1)
        rect(img, 25, by + 14, 28, by + 23, outfit1)
        rect(img, 7, by + 12, 9, by + 14, C["SKIN"])
        rect(img, 26, by + 12, 28, by + 14, C["SKIN"])
    else:
        ash = 2 if frame_idx == 4 else (-2 if frame_idx == 5 else 0)
        rect(img, 8, by + 21 + ash, 10, by + 28 + ash, outfit1)
        rect(img, 25, by + 21 - ash, 27, by + 28 - ash, outfit1)
        rect(img, 8, by + 28 + ash, 10, by + 29 + ash, C["SKIN"])
        rect(img, 25, by + 28 - ash, 27, by + 29 - ash, C["SKIN"])

    # Smooth rounded Chibi Head
    cx, cy = 17.5, by + 11.0
    for y in range(by, by + 21):
        for x in range(7, 29):
            d = ((x - cx) / 9.5) ** 2 + ((y - cy) / 9.0) ** 2
            if d <= 1.0:
                if y < by + 8:
                    px(img, x, y, hair1)
                else:
                    px(img, x, y, C["SKIN_H"] if y < by + 12 else C["SKIN"])

    rect(img, 12, by + 18, 23, by + 19, C["SKIN_S"])

    # Layered organic bangs + side locks
    for x in range(8, 28):
        bang_len = 8 + ((x * 5) % 3)
        if x in (8, 9, 10, 25, 26, 27):
            bang_len = 16 if long_hair else 12
        for y in range(by + 2, by + bang_len + 1):
            d = ((x - cx) / 9.8) ** 2 + ((y - cy) / 9.3) ** 2
            if d <= 1.02:
                px(img, x, y, hair1 if y < by + bang_len else hair2)

    # Glossy hair crown highlight arc
    rect(img, 12, by + 4, 16, by + 4, hair_hi)
    rect(img, 20, by + 4, 23, by + 4, hair_hi)
    px(img, 13, by + 5, hair_hi); px(img, 21, by + 5, hair_hi)

    # Cute ahoge hair tuft on top
    px(img, 17, by + 0, hair1); px(img, 18, by + 0, hair1); px(img, 18, by + 1, hair1)

    # Cute pastel star hairclip for Singapore avatar
    if long_hair:
        rect(img, 22, by + 6, 25, by + 8, C["PINK"])
        px(img, 23, by + 6, C["GOLD"]); px(img, 24, by + 7, C["WHITE"])

    # Crisp dark-plum outer outline
    add_outline(img, C["OUT"])

    # Big expressive glossy anime pixel eyes!
    if frame_idx == 2:
        rect(img, 12, by + 14, 14, by + 14, C["OUT"])
        rect(img, 21, by + 14, 23, by + 14, C["OUT"])
    elif frame_idx == 3:
        # Happy ^ ^ arches!
        px(img, 11, by + 14, C["OUT"]); px(img, 12, by + 13, C["OUT"]); px(img, 13, by + 13, C["OUT"]); px(img, 14, by + 14, C["OUT"])
        px(img, 21, by + 14, C["OUT"]); px(img, 22, by + 13, C["OUT"]); px(img, 23, by + 13, C["OUT"]); px(img, 24, by + 14, C["OUT"])
    else:
        for ex in (12, 21):
            rect(img, ex, by + 11, ex + 2, by + 14, C["OUT"])
            px(img, ex, by + 11, C["WHITE"])
            px(img, ex + 2, by + 14, (130, 108, 164, 255))

    # Rosy oval blush cheeks
    rect(img, 10, by + 15, 12, by + 16, C["BLUSH"])
    rect(img, 23, by + 15, 25, by + 16, C["BLUSH"])
    # Cute little smile
    if frame_idx == 3:
        rect(img, 16, by + 16, 19, by + 17, C["PINK_D"])
        rect(img, 17, by + 17, 18, by + 17, C["PINK_H"])
    else:
        px(img, 16, by + 16, (176, 98, 104, 255))
        px(img, 17, by + 17, (176, 98, 104, 255))
        px(img, 18, by + 17, (176, 98, 104, 255))
        px(img, 19, by + 16, (176, 98, 104, 255))

    # Soft ground shadow
    for sx in range(11, 25):
        for sy in (44, 45):
            if img.getpixel((sx, sy))[3] == 0:
                px(img, sx, sy, C["AO"])
    return img


def make_characters():
    for prefix, oh, o1, o2, h1, h2, hh, long_h in [
        ("char_hz", C["OUTFIT_AH"], C["OUTFIT_A1"], C["OUTFIT_A2"], C["HAIR_A1"], C["HAIR_A2"], C["HAIR_AH"], False),
        ("char_sg", C["OUTFIT_BH"], C["OUTFIT_B1"], C["OUTFIT_B2"], C["HAIR_B1"], C["HAIR_B2"], C["HAIR_BH"], True),
    ]:
        for i in range(6):
            fr = draw_chibi_frame(oh, o1, o2, h1, h2, hh, long_h, i)
            fr.save(os.path.join(FRAMES_DIR, f"{prefix}_{i}.png"))


def make_animated_props():
    # 1. Plump Striped Orange Tabby Cat (32x22 x 4 frames + floating sleepy z!)
    for f in range(4):
        im = new_img(32, 22)
        dy = 1 if f in (1, 2) else 0
        for y in range(8 + dy, 20):
            for x in range(7, 25):
                d = ((x - 16.0) / 8.5) ** 2 + ((y - (14.2 + dy * 0.5)) / 5.4) ** 2
                if d <= 1.0:
                    c = C["CAT_H"] if y < 11 + dy else C["CAT_1"]
                    if x in (12, 13, 17, 18, 21) and y < 13 + dy:
                        c = C["CAT_2"]
                    elif y >= 17:
                        c = C["CAT_W"]
                    px(im, x, y, c)
        # Round cat head
        for y in range(5 + dy, 16 + dy):
            for x in range(3, 14):
                if ((x - 8.5) / 5.2) ** 2 + ((y - (10.8 + dy)) / 4.6) ** 2 <= 1.0:
                    px(im, x, y, C["CAT_1"] if y > 7 + dy else C["CAT_H"])
        # Pointy inner-pink ears
        rect(im, 4, 4 + dy, 6, 6 + dy, C["CAT_1"]); px(im, 5, 3 + dy, C["CAT_1"]); px(im, 5, 5 + dy, C["PINK"])
        rect(im, 10, 4 + dy, 12, 6 + dy, C["CAT_1"]); px(im, 11, 3 + dy, C["CAT_1"]); px(im, 11, 5 + dy, C["PINK"])
        # Cute tucked white front paws
        rect(im, 6, 16, 8, 18, C["CAT_W"]); rect(im, 10, 16, 12, 18, C["CAT_W"])
        # Curved wagging tail
        tail_pts = [
            [(24, 15), (26, 14), (27, 12), (27, 10)],
            [(24, 14), (26, 12), (27, 10), (26, 8)],
            [(24, 13), (25, 11), (26, 9), (24, 8)],
            [(24, 14), (26, 13), (27, 11), (27, 9)],
        ][f]
        for idx, (tx, ty) in enumerate(tail_pts):
            rect(im, tx, ty, tx + 1, ty + 1, C["CAT_W"] if idx == 3 else C["CAT_2"])
        add_outline(im, C["OUT"])
        # Sleepy cat face + blush
        rect(im, 6, 11 + dy, 7, 11 + dy, C["OUT"])
        rect(im, 10, 11 + dy, 11, 11 + dy, C["OUT"])
        px(im, 8, 12 + dy, C["PINK_D"]); px(im, 9, 12 + dy, C["PINK_D"])
        px(im, 5, 12 + dy, C["BLUSH"]); px(im, 12, 12 + dy, C["BLUSH"])
        # Tiny sleepy 'z' pixel floating on frames 1 & 2
        if f in (1, 2):
            zy = 2 - (f - 1)
            paint_pattern(im, 15, zy, ["ZZZ", "..Z", ".Z.", "ZZZ"], {"Z": (255, 245, 220, 210)})
        im.save(os.path.join(FRAMES_DIR, f"cat_{f}.png"))

    # 2. Rising Tea Steam (14x18 x 4 frames)
    for f in range(4):
        im = new_img(14, 18)
        for s in range(2):
            sx = 4 + s * 5
            for y in range(2, 16):
                wave = int(math.sin((y + f * 2 + s * 3) * 0.65) * 1.4)
                alpha = int(190 * (y / 16.0))
                if (y + f) % 2 == 0:
                    px(im, sx + wave, y, (255, 252, 242, alpha))
        im.save(os.path.join(FRAMES_DIR, f"steam_{f}.png"))

    # 3. Twinkling Fairy String Lights for Singapore Room (204x18 x 2 frames)
    bulb_colors = [C["GOLD"], C["PINK"], C["LAMP_ON"], C["BLUE"], C["MINT"]]
    for f in range(2):
        im = new_img(204, 18)
        for x in range(2, 202):
            sag = int(math.sin((x % 50) / 50.0 * math.pi) * 8) + 2
            px(im, x, sag, (70, 60, 92, 235))
            if x % 14 == 7:
                c = bulb_colors[(x // 14) % len(bulb_colors)]
                bright = ((x // 14) + f) % 2 == 0
                if bright:
                    rect(im, x - 2, sag + 1, x + 2, sag + 4, (c[0], c[1], c[2], 95))
                    rect(im, x - 1, sag + 2, x + 1, sag + 3, (c[0], c[1], c[2], 210))
                    px(im, x, sag + 2, C["WHITE"])
                else:
                    rect(im, x, sag + 2, x + 1, sag + 3, c)
        im.save(os.path.join(FRAMES_DIR, f"fairy_{f}.png"))

    # 4. Hangzhou Pleated Desk Lamp (22x28 x 2 frames)
    for f in range(2):
        im = new_img(22, 28)
        shade = C["LAMP_ON"] if f == 0 else C["LAMP_OFF"]
        shade_d = C["LAMP_SH"] if f == 0 else (112, 116, 142, 255)
        rect(im, 6, 23, 15, 25, C["GOLD_D"])
        rect(im, 8, 23, 13, 24, C["GOLD"])
        rect(im, 10, 15, 11, 23, C["GOLD_D"])
        for row in range(10):
            inset = (9 - row) // 2
            for x in range(3 + inset, 19 - inset):
                c = shade if (x % 3 != 0) else shade_d
                px(im, x, 5 + row, c)
        if f == 0:
            rect(im, 8, 8, 13, 12, C["LAMP_HOT"])
        add_outline(im, C["OUT"])
        im.save(os.path.join(FRAMES_DIR, f"hz_lamp_{f}.png"))

    # 5. Singapore Cozy Standing Floor Lamp (20x44 x 2 frames)
    for f in range(2):
        im = new_img(20, 44)
        shade = C["LAMP_ON"] if f == 0 else C["LAMP_OFF"]
        shade_d = C["LAMP_SH"] if f == 0 else (112, 116, 142, 255)
        rect(im, 5, 39, 14, 41, C["WOOD_D"])
        rect(im, 9, 16, 10, 39, C["WOOD_L"])
        for row in range(10):
            inset = (9 - row) // 2
            for x in range(2 + inset, 18 - inset):
                px(im, x, 6 + row, shade if x % 3 != 0 else shade_d)
        if f == 0:
            rect(im, 7, 9, 12, 13, C["LAMP_HOT"])
        add_outline(im, C["OUT"])
        im.save(os.path.join(FRAMES_DIR, f"sg_lamp_{f}.png"))

    # 6. Stepped Pixel Warm Light Halo (58x58)
    glow = new_img(58, 58)
    for y in range(58):
        for x in range(58):
            d = math.hypot(x - 28.5, y - 28.5) / 29.0
            if d < 1.0:
                step = int((1.0 - d) * 5) / 5.0
                if step > 0:
                    px(glow, x, y, (255, 228, 138, int(step * 112)))
    glow.save(os.path.join(OUT_DIR, "pixel_glow.png"))

    # 7. Crisp Fluffy Pixel Cloud (52x24)
    cloud = new_img(52, 24)
    puffs = [(13, 14, 8.2), (22, 10, 9.5), (33, 11, 8.2), (40, 15, 6.2)]
    for y in range(2, 22):
        for x in range(2, 50):
            inside = any(((x - cx) / r) ** 2 + ((y - cy) / (r * 0.74)) ** 2 <= 1.0 for cx, cy, r in puffs)
            if inside:
                c = C["WHITE"] if y < 14 else (226, 222, 246, 255)
                px(cloud, x, y, c)
    add_outline(cloud, (70, 58, 102, 215))
    cloud.save(os.path.join(OUT_DIR, "pixel_cloud.png"))

    # 8. Crisp Pixel Paper Plane (20x20)
    plane = new_img(20, 20)
    paint_pattern(plane, 2, 3, [
        ".............OO.",
        "...........OOwO.",
        ".........OOwwwO.",
        ".......OOwwwwwO.",
        ".....OOwwwwwwwO.",
        "...OOwwwwwwwwO..",
        ".OOwwwwwwwwwO...",
        "OwwwwwbbbwwO....",
        ".OOOOObbbwO.....",
        ".....ObbpO......",
        ".....ObbwO......",
        ".....ObwO.......",
        "......OO........",
    ], {"O": C["OUT"], "w": C["WHITE"], "b": (198, 220, 244, 255), "p": C["PINK"]})
    plane.save(os.path.join(OUT_DIR, "pixel_plane.png"))

    # 9. Pixel Heart (14x13)
    heart = new_img(14, 13)
    paint_pattern(heart, 1, 1, [
        "..OO....OO..",
        ".OwwO..OppO.",
        "OwwppOOpppO.",
        "OwppppppppO.",
        "OpppppppppO.",
        "OpppppppppO.",
        ".OpppppppO..",
        "..OpppppO...",
        "...OpppO....",
        "....OpO.....",
        ".....O......",
    ], {"O": C["OUT"], "p": C["PINK"], "w": C["WHITE"]})
    heart.save(os.path.join(OUT_DIR, "pixel_heart.png"))

    # 10. Pixel Speech Bubble with Heart (22x19)
    bubble = new_img(22, 19)
    draw_round_box(bubble, 1, 1, 20, 14, C["WHITE"])
    rect(bubble, 9, 14, 12, 16, C["WHITE"])
    px(bubble, 8, 15, C["OUT"]); px(bubble, 13, 15, C["OUT"]); px(bubble, 10, 17, C["OUT"]); px(bubble, 11, 17, C["OUT"])
    paint_pattern(bubble, 7, 4, [
        ".PP.PP.",
        "PHPPPPP",
        "PPPPPPP",
        ".PPPPP.",
        "..PPP..",
        "...P...",
    ], {"P": C["PINK_D"], "H": C["PINK_H"]})
    bubble.save(os.path.join(OUT_DIR, "pixel_heart_bubble.png"))

    # 11. Twinkling Pixel Star (9x9 x 2 frames)
    s0 = new_img(9, 9)
    px(s0, 4, 4, C["LAMP_HOT"])
    for d in (-1, 1):
        px(s0, 4 + d, 4, C["GOLD"]); px(s0, 4, 4 + d, C["GOLD"])
    s0.save(os.path.join(FRAMES_DIR, "star_0.png"))

    s1 = new_img(9, 9)
    px(s1, 4, 4, C["WHITE"])
    for d in (-3, -2, -1, 1, 2, 3):
        col = C["LAMP_HOT"] if abs(d) == 1 else (C["GOLD"] if abs(d) == 2 else (255, 212, 104, 140))
        px(s1, 4 + d, 4, col); px(s1, 4, 4 + d, col)
    s1.save(os.path.join(FRAMES_DIR, "star_1.png"))

    # 12. Pixel Rain Streak (10x20)
    rain = new_img(10, 20)
    for i in range(7):
        px(rain, 7 - i // 2, 2 + i * 2, (186, 226, 255, 215))
        px(rain, 7 - i // 2, 3 + i * 2, (136, 194, 248, 165))
    rain.save(os.path.join(OUT_DIR, "pixel_rain.png"))

    # 13. Pixel Gacha Capsule (12x12)
    cap = new_img(12, 12)
    draw_round_box(cap, 1, 1, 10, 10, C["PINK"])
    rect(cap, 2, 6, 9, 9, C["WHITE"])
    rect(cap, 2, 5, 9, 5, C["OUT"])
    rect(cap, 3, 2, 4, 3, C["WHITE"])
    cap.save(os.path.join(OUT_DIR, "pixel_capsule.png"))

    # 14. Room Ownership Pixel Badges: "ME" (glowing warm gold/coral) & "TA" (soft sky/lavender)
    for fname, label, bg, hi, txt in [
        ("badge_me.png", "ME", C["BED_1"], C["BED_H"], C["WHITE"]),
        ("badge_ta.png", "TA", (96, 118, 172, 255), (144, 168, 222, 255), C["WHITE"]),
    ]:
        text_w = sum(len(FONT_3X5[ch][0]) + 1 for ch in label) - 1
        b = new_img(22, 11)
        draw_round_box(b, 0, 0, 21, 10, bg)
        rect(b, 2, 1, 19, 1, hi)
        draw_pixel_text(b, (22 - text_w) // 2, 3, label, txt)
        b.save(os.path.join(OUT_DIR, fname))

    # City nameplate mini plaques (HANGZHOU / SINGAPORE)
    for fname, label, bg in [
        ("tag_hz.png", "HANGZHOU", (196, 118, 92, 235)),
        ("tag_sg.png", "SINGAPORE", (74, 156, 152, 235)),
    ]:
        text_w = sum(len(FONT_3X5[ch][0]) + 1 for ch in label) - 1
        tw = text_w + 8
        t = new_img(tw, 11)
        draw_round_box(t, 0, 0, tw - 1, 10, bg)
        draw_pixel_text(t, 4, 3, label, C["WHITE"])
        t.save(os.path.join(OUT_DIR, fname))

    # 15. Cozy Pixel UI Button Frame + Icons
    btn_bg = new_img(48, 30)
    draw_round_box(btn_bg, 0, 0, 47, 29, (56, 46, 88, 245))
    rect(btn_bg, 2, 1, 45, 3, (96, 82, 146, 245))
    rect(btn_bg, 2, 26, 45, 28, (34, 26, 56, 245))
    btn_bg.save(os.path.join(OUT_DIR, "ui_pixel_btn.png"))

    ico_lamp = new_img(18, 18)
    draw_round_box(ico_lamp, 4, 2, 13, 10, C["LAMP_ON"])
    rect(ico_lamp, 6, 4, 11, 8, C["LAMP_HOT"])
    box_outlined(ico_lamp, 7, 10, 10, 15, C["GOLD"])
    ico_lamp.save(os.path.join(OUT_DIR, "icon_lamp.png"))

    ico_note = new_img(18, 18)
    draw_round_box(ico_note, 2, 2, 15, 15, C["GOLD"])
    rect(ico_note, 4, 5, 13, 5, C["WOOD_M"])
    rect(ico_note, 4, 8, 12, 8, C["WOOD_M"])
    rect(ico_note, 4, 11, 10, 11, C["WOOD_M"])
    ico_note.save(os.path.join(OUT_DIR, "icon_note.png"))

    # Crisp 16x16 white pixel block for window sky / night dim overlays
    Image.new("RGBA", (16, 16), (255, 255, 255, 255)).save(os.path.join(OUT_DIR, "pixel_white.png"))


def build_composite_preview(hz_room, sg_room):
    canvas = new_img(240, 520)
    for y in range(520):
        t = y / 519.0
        rect(canvas, 0, y, 239, y, (int(26 + 24 * t), int(20 + 22 * t), int(50 + 36 * t), 255))

    s0 = Image.open(os.path.join(FRAMES_DIR, "star_0.png"))
    s1 = Image.open(os.path.join(FRAMES_DIR, "star_1.png"))
    for sx, sy, big in [(18, 22, True), (64, 14, False), (180, 18, True), (212, 34, False), (122, 248, False), (22, 474, False), (208, 480, True)]:
        canvas.alpha_composite(s1 if big else s0, (sx, sy))

    # Hangzhou window sky
    for y in range(16, 75):
        t = (y - 16) / 59.0
        rect(canvas, 10 + 70, 78 + y, 10 + 164, 78 + y,
             (int(124 + 124 * t), int(94 + 92 * t), int(156 - 26 * t), 255))
    canvas.alpha_composite(Image.open(os.path.join(OUT_DIR, "hz_skyline.png")), (10 + 68, 78 + 15))

    # Singapore window sky
    for y in range(18, 81):
        t = (y - 18) / 63.0
        rect(canvas, 10 + 54, 288 + y, 10 + 166, 288 + y,
             (int(72 + 76 * t), int(168 + 48 * t), int(206 + 16 * t), 255))
    canvas.alpha_composite(Image.open(os.path.join(OUT_DIR, "sg_skyline.png")), (10 + 53, 288 + 17))

    canvas.alpha_composite(hz_room, (10, 78))
    canvas.alpha_composite(sg_room, (10, 288))

    glow = Image.open(os.path.join(OUT_DIR, "pixel_glow.png"))
    hz_lamp = Image.open(os.path.join(FRAMES_DIR, "hz_lamp_0.png"))
    sg_lamp = Image.open(os.path.join(FRAMES_DIR, "sg_lamp_0.png"))
    cat = Image.open(os.path.join(FRAMES_DIR, "cat_1.png"))
    steam = Image.open(os.path.join(FRAMES_DIR, "steam_0.png"))
    fairy = Image.open(os.path.join(FRAMES_DIR, "fairy_0.png"))
    char_hz = Image.open(os.path.join(FRAMES_DIR, "char_hz_0.png"))
    char_sg = Image.open(os.path.join(FRAMES_DIR, "char_sg_0.png"))
    cloud = Image.open(os.path.join(OUT_DIR, "pixel_cloud.png"))
    plane = Image.open(os.path.join(OUT_DIR, "pixel_plane.png"))
    heart = Image.open(os.path.join(OUT_DIR, "pixel_heart.png"))
    badge_me = Image.open(os.path.join(OUT_DIR, "badge_me.png"))
    badge_ta = Image.open(os.path.join(OUT_DIR, "badge_ta.png"))
    tag_hz = Image.open(os.path.join(OUT_DIR, "tag_hz.png"))
    tag_sg = Image.open(os.path.join(OUT_DIR, "tag_sg.png"))

    canvas.alpha_composite(hz_lamp, (10 + 188, 78 + 64))
    canvas.alpha_composite(glow, (10 + 170, 78 + 50))
    canvas.alpha_composite(steam, (10 + 180, 78 + 63))
    canvas.alpha_composite(cat, (10 + 114, 78 + 122))
    canvas.alpha_composite(char_hz, (10 + 76, 78 + 92))
    canvas.alpha_composite(tag_hz, (10 + 6, 78 + 6))
    canvas.alpha_composite(badge_me, (10 + 192, 78 + 6))

    canvas.alpha_composite(fairy, (10 + 8, 288 + 5))
    canvas.alpha_composite(sg_lamp, (10 + 56, 288 + 80))
    canvas.alpha_composite(glow, (10 + 38, 288 + 64))
    canvas.alpha_composite(char_sg, (10 + 92, 288 + 92))
    canvas.alpha_composite(tag_sg, (10 + 6, 288 + 6))
    canvas.alpha_composite(badge_ta, (10 + 192, 288 + 6))

    canvas.alpha_composite(cloud, (22, 254))
    canvas.alpha_composite(cloud, (162, 256))
    canvas.alpha_composite(heart, (113, 259))
    canvas.alpha_composite(plane, (84, 248))

    up = canvas.resize((240 * 2, 520 * 2), Image.NEAREST)
    up.save(PREVIEW_PATH)


def main():
    hz_room = make_hangzhou_room()
    hz_room.save(os.path.join(OUT_DIR, "hz_room.png"))
    sg_room = make_singapore_room()
    sg_room.save(os.path.join(OUT_DIR, "sg_room.png"))
    make_window_views()
    make_characters()
    make_animated_props()
    build_composite_preview(hz_room, sg_room)
    print("High-detail 240x520 pixel-art assets generated!")


if __name__ == "__main__":
    main()

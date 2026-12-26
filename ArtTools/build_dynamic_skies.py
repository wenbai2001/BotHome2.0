r"""
Aligns all generated Day/Dusk/Night window skyline artworks into exact 960x720
window-masked WebP layers for WebApp/assets/scenes/ and outputs a QA sheet
composited behind the actual indoor rooms so alignment is 100% verified.
"""
import os
from PIL import Image, ImageDraw

PROJ_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCENES_SRC = os.path.join(PROJ_ROOT, "Assets", "PixelArt", "Scenes")
WEB_SCENES = os.path.join(PROJ_ROOT, "WebApp", "assets", "scenes")
BRAIN = r"C:\Users\gaobowen01\.gemini\antigravity\brain\adbc5ae4-f00f-4b07-9c63-45bad99d74df"

# (ref_sky_png, generated_jpg_path_or_None, output_webp_name, crop_mode)
# crop_mode: "fit" = resize to exact bbox, "top" = scale by width and crop bottom to bbox height
JOBS = [
    ("hz_home_sky",        os.path.join(BRAIN, "hz_home_sky_daytime_1798280734097.jpg"),              "hz_home_sky_day.webp",         "fit"),
    ("hz_home_sky",        os.path.join(BRAIN, "hz_home_sunset_dusk_1798280792384.jpg"),              "hz_home_sky_dusk.webp",        "fit"),
    ("hz_home_sleep_sky",  None,                                                                      "hz_home_sky_night.webp",       "direct"),
    ("sg_home_sky",        os.path.join(BRAIN, "sg_home_sky_daytime_v2_1798280755080.jpg"),           "sg_home_sky_day.webp",         "fit"),
    ("sg_home_sky",        None,                                                                      "sg_home_sky_dusk.webp",        "direct"),
    ("sg_home_sleep_sky",  None,                                                                      "sg_home_sky_night.webp",       "direct"),
    ("hz_office_work_sky", os.path.join(BRAIN, "hz_office_work_sky_daytime_v3_1798280790083.jpg"),    "hz_office_work_sky_day.webp",  "top"),
    ("hz_office_gym_sky",  os.path.join(BRAIN, "hz_office_gym_sky_daytime_1798280721193.jpg"),        "hz_office_gym_sky_day.webp",   "fit"),
    ("sg_school_work_sky", os.path.join(BRAIN, "sg_school_work_sunny_daytime_1798280739595.jpg"),     "sg_school_work_sky_day.webp",  "fit"),
    ("sg_school_work_sky", os.path.join(BRAIN, "sg_school_work_night_sky_crop_v2_1798280741851.jpg"), "sg_school_work_sky_night.webp","fit"),
]

os.makedirs(WEB_SCENES, exist_ok=True)
saved = {}

for ref_name, gen_path, out_name, mode in JOBS:
    ref = Image.open(os.path.join(SCENES_SRC, ref_name + ".png")).convert("RGBA")
    if mode == "direct":
        out_im = ref
    else:
        assert os.path.exists(gen_path), f"Missing {gen_path}"
        bbox = ref.getbbox()
        bw, bh = bbox[2] - bbox[0], bbox[3] - bbox[1]
        gen = Image.open(gen_path).convert("RGBA")
        if mode == "top":
            # Scale width to match bbox width, crop from top so bridge & skyline lock cleanly
            new_h = max(bh, int(round(gen.height * (bw / gen.width))))
            scaled = gen.resize((bw, new_h), Image.Resampling.LANCZOS)
            fitted = scaled.crop((0, 0, bw, bh))
        else:
            fitted = gen.resize((bw, bh), Image.Resampling.LANCZOS)

        # Paste onto 960x720 canvas & apply exact alpha mask from ref_sky so window cutouts match 100%
        canvas = Image.new("RGBA", ref.size, (0, 0, 0, 0))
        canvas.paste(fitted, (bbox[0], bbox[1]))
        r, g, b, _ = canvas.split()
        _, _, _, ref_a = ref.split()
        out_im = Image.merge("RGBA", (r, g, b, ref_a))

    dst = os.path.join(WEB_SCENES, out_name)
    out_im.save(dst, "WEBP", quality=88, method=6, exact=True)
    saved[out_name] = out_im
    print(f"Built {out_name} ({os.path.getsize(dst)/1024:.1f} KB)")

# Build visual QA sheet: HZ Home (Day / Dusk / Night) + SG Home (Day / Dusk / Night) behind real rooms!
qa_rows = [
    ("hz_home_idle", ["hz_home_sky_day.webp", "hz_home_sky_dusk.webp", "hz_home_sky_night.webp"]),
    ("sg_home_idle", ["sg_home_sky_day.webp", "sg_home_sky_dusk.webp", "sg_home_sky_night.webp"]),
]
cw, ch = 480, 360
sheet = Image.new("RGB", (cw * 3, ch * 2), (38, 28, 22))
for r_idx, (room_name, sky_list) in enumerate(qa_rows):
    room = Image.open(os.path.join(SCENES_SRC, room_name + ".png")).convert("RGBA")
    for c_idx, sky_name in enumerate(sky_list):
        comp = Image.new("RGBA", room.size, (0, 0, 0, 255))
        comp.alpha_composite(saved[sky_name])
        comp.alpha_composite(room)
        thumb = comp.convert("RGB").resize((cw, ch), Image.Resampling.LANCZOS)
        sheet.paste(thumb, (c_idx * cw, r_idx * ch))

qa_path = os.path.join(PROJ_ROOT, "ArtTools", "preview_dynamic_skies.png")
sheet.save(qa_path)
print("Saved QA sheet:", qa_path)

#!/usr/bin/env python3
"""
Custom Indie Pixel/Sticker-Craft Sprite Pipeline (inspired by the reference video's iconic aesthetic!):
  1. Converts & chroma-keys all custom Nano Banana UI props (title logo, clipboard,
     torn receipt paytable, comic starburst, sticker-bombed lime pager, open Almanac book,
     wooden cash register, crimson acrylic ticket binder) with crisp transparent cutouts.
  2. Slices the 16 hand-illustrated cartoon scratch card symbols from sheet_symbols_1 & 2
     into individual crisp transparent icon PNGs (`sym_*.png`)!
  3. Adds chunky dark-ink outlines + crisp WHITE die-cut sticker rims + hard offset drop shadows
     to ALL tabletop props (Blender Coins, 3-Stage Bobble-Coyote, Tip Jar, Auto-Scratcher, Magnet)
     so they sit directly on the emerald felt desk like tactile hand-crafted game pieces!
  4. Synthesizes bespoke pixel-craft UI sprites:
     - `prop_scissors.png` (chunky pink & chrome retro scissors resting on the desk!)
     - `ui_ticket_strip_bg.png` (chunky notched/perforated lottery ticket strip!)
     - `ui_wood_plank.png` (chunky pixel-beveled wood cash counter block!)
     - `ui_speech_bubble.png` (chunky emerald retro speech bubble like the reference!)
     - `ui_big_prize_text.png` & `ui_mega_prize_text.png` (3D-extruded chunky pixel-arcade block titles!)
"""
import glob
import os
import re
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

BRAIN_DIR = "/Users/nearby/.t3/userdata/providers/antigravity/ac0a3dfd6dddb20962cecff6ee5fe65e19d3923be20e52c5ab52ff877f7e4c32/antigravity-acp/brain/c40b0207-7a81-4621-8882-f5743e3b84ac"
ART_DIR = "/Users/nearby/.t3/projects/scratch/MidnightScratch/Assets/Resources/Art"
FONTS_DIR = "/Users/nearby/.t3/projects/scratch/MidnightScratch/Assets/Resources/Fonts"
DOCS_DIR = "/Users/nearby/.t3/projects/scratch/docs/assets"
os.makedirs(ART_DIR, exist_ok=True)


def flood_remove_bg(im, thresh=36.0, mode="corners"):
    """Removes solid outer background cleanly via border flood-fill while keeping interior art 100% opaque."""
    im = im.convert("RGBA")
    arr = np.asarray(im, dtype=np.float32)
    h, w = arr.shape[:2]

    if mode == "black":
        bg = np.array([0.0, 0.0, 0.0], dtype=np.float32)
    else:
        corners = np.concatenate([
            arr[:10, :10, :3].reshape(-1, 3),
            arr[:10, -10:, :3].reshape(-1, 3),
            arr[-10:, :10, :3].reshape(-1, 3),
            arr[-10:, -10:, :3].reshape(-1, 3),
        ], axis=0)
        bg = np.median(corners, axis=0)

    dist = np.linalg.norm(arr[:, :, :3] - bg, axis=2)
    bg_mask = np.zeros((h, w), dtype=bool)
    stack = []
    for x in range(w):
        if dist[0, x] < thresh:
            stack.append((0, x)); bg_mask[0, x] = True
        if dist[h - 1, x] < thresh:
            stack.append((h - 1, x)); bg_mask[h - 1, x] = True
    for y in range(h):
        if dist[y, 0] < thresh:
            stack.append((y, 0)); bg_mask[y, 0] = True
        if dist[y, w - 1] < thresh:
            stack.append((y, w - 1)); bg_mask[y, w - 1] = True

    while stack:
        cy, cx = stack.pop()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not bg_mask[ny, nx] and dist[ny, nx] < thresh:
                bg_mask[ny, nx] = True
                stack.append((ny, nx))

    alpha = np.where(bg_mask, 0, 255).astype(np.uint8)
    alpha_img = Image.fromarray(alpha).filter(ImageFilter.GaussianBlur(radius=0.6))
    out = im.copy()
    out.putalpha(alpha_img)
    return out


def add_sticker_outline(im, ink_px=4, white_px=5, shadow_off=(6, 8), pad=22):
    """Wraps a transparent RGBA sprite with a chunky dark comic outline, crisp white die-cut sticker rim, and hard offset drop shadow!"""
    im = im.convert("RGBA")
    w, h = im.size
    cw, ch = w + pad * 2, h + pad * 2
    base = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    base.paste(im, (pad, pad), im)
    a = base.split()[3]

    # Dilate helper via MaxFilter
    def dilate(mask_img, radius):
        k = radius * 2 + 1
        return mask_img.filter(ImageFilter.MaxFilter(size=k))

    ink_mask = dilate(a, ink_px)
    white_mask = dilate(ink_mask, white_px)
    outer_ink = dilate(white_mask, 2)

    canvas = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))

    # 1. Hard dark cast shadow
    sh = Image.new("RGBA", (cw, ch), (8, 16, 12, 165))
    sh_mask = outer_ink.transform((cw, ch), Image.Transform.AFFINE, (1, 0, -shadow_off[0], 0, 1, -shadow_off[1]))
    canvas.paste(sh, (0, 0), sh_mask)

    # 2. Thin outer black crisp edge
    oi = Image.new("RGBA", (cw, ch), (18, 14, 24, 255))
    canvas.paste(oi, (0, 0), outer_ink)

    # 3. Crisp white die-cut sticker border
    wh = Image.new("RGBA", (cw, ch), (248, 246, 238, 255))
    canvas.paste(wh, (0, 0), white_mask)

    # 4. Chunky dark comic ink outline around sprite
    ik = Image.new("RGBA", (cw, ch), (24, 18, 30, 255))
    canvas.paste(ik, (0, 0), ink_mask)

    # 5. Original sprite on top
    canvas.paste(base, (0, 0), base)
    return canvas


def process_generated_ui_props():
    """Finds latest Nano Banana generated ui_*.jpg & sheet_symbols_*.jpg in BRAIN_DIR and converts cleanly."""
    targets = {
        "ui_title_logo": ("black", 42.0, (1280, 720)),
        "ui_clipboard_upgrades": ("corners", 42.0, (620, 820)),
        "ui_paytable_receipt": ("corners", 42.0, (620, 820)),
        "ui_starburst_win": ("black", 44.0, (1280, 720)),
        "ui_pager_device": ("corners", 38.0, (1280, 720)),
        "ui_almanac_book": ("corners", 38.0, (1280, 720)),
        "ui_wood_register": ("corners", 38.0, (760, 420)),
        "ui_acrylic_dispenser": ("corners", 38.0, (640, 880)),
    }
    for key, (mode, thresh, max_sz) in targets.items():
        matches = sorted(glob.glob(os.path.join(BRAIN_DIR, f"{key}_*.jpg")))
        if not matches:
            print(f"MISSING (not generated yet?): {key}")
            continue
        src = matches[-1]
        im = Image.open(src).convert("RGBA")
        im.thumbnail(max_sz, Image.Resampling.LANCZOS)
        cut = flood_remove_bg(im, thresh=thresh, mode=mode)
        # Trim transparent excess tightly on logos/starbursts/clipboards
        bbox = cut.getbbox()
        if bbox:
            cut = cut.crop(bbox)
        dst = os.path.join(ART_DIR, f"{key}.png")
        cut.save(dst, "PNG", optimize=True)
        print(f"PROCESSED UI PROP: {key}.png -> {cut.size}")


def slice_symbol_sheets():
    """Slices the 16 custom illustrated cartoon icons from sheet_symbols_1 & 2 into sym_*.png!"""
    sheet1_names = [
        "sym_penny", "sym_clover", "sym_horseshoe", "sym_coffee",
        "sym_pancake", "sym_pie", "sym_jukebox", "sym_nozzle",
    ]
    sheet2_names = [
        "sym_mystery_dog", "sym_taquito", "sym_golden_glizzy", "sym_joystick",
        "sym_wild_star", "sym_diamond", "sym_big_rig", "sym_crown",
    ]
    for sheet_idx, names in ((1, sheet1_names), (2, sheet2_names)):
        matches = sorted(glob.glob(os.path.join(BRAIN_DIR, f"sheet_symbols_{sheet_idx}_*.jpg")))
        if not matches:
            print(f"MISSING sheet_symbols_{sheet_idx}")
            continue
        im = Image.open(matches[-1]).convert("RGBA")
        cw = im.width // 4
        ch = im.height // 2
        for i, sym_name in enumerate(names):
            r, c = divmod(i, 4)
            cell = im.crop((c * cw + 8, r * ch + 8, (c + 1) * cw - 8, (r + 1) * ch - 8))
            cut = flood_remove_bg(cell, thresh=38.0, mode="black")
            bbox = cut.getbbox()
            if bbox:
                cut = cut.crop(bbox)
            # Fit inside clean square with tiny white sticker highlight
            cut.thumbnail((196, 196), Image.Resampling.LANCZOS)
            sq = Image.new("RGBA", (224, 224), (0, 0, 0, 0))
            sq.paste(cut, ((224 - cut.width) // 2, (224 - cut.height) // 2), cut)
            dst = os.path.join(ART_DIR, f"{sym_name}.png")
            sq.save(dst, "PNG", optimize=True)
            print(f"SLICED SYMBOL: {sym_name}.png")


def stylize_tabletop_props():
    """Creates sticker-outlined tabletop versions (*_sticker.png) of all Blender 3D-to-2D desk props!"""
    props = [
        "bobble_stage1", "bobble_stage2", "bobble_stage3",
        "prop_auto_scratcher", "prop_magnet", "prop_tip_jar",
        "coin_copper", "coin_silver", "coin_gold", "coin_platinum", "coin_diamond", "coin_laser",
    ]
    for name in props:
        src = os.path.join(ART_DIR, f"{name}.png")
        if not os.path.exists(src):
            continue
        im = Image.open(src).convert("RGBA")
        bbox = im.getbbox()
        if bbox:
            im = im.crop(bbox)
        is_coin = name.startswith("coin_")
        im.thumbnail((200, 200) if is_coin else (300, 300), Image.Resampling.LANCZOS)
        styled = add_sticker_outline(im, ink_px=3 if is_coin else 4, white_px=4 if is_coin else 6, shadow_off=(4, 6) if is_coin else (7, 9))
        dst = os.path.join(ART_DIR, f"{name}_sticker.png")
        styled.save(dst, "PNG", optimize=True)
        print(f"STICKERIZED: {name}_sticker.png -> {styled.size}")


def create_handcrafted_pixel_assets():
    """Creates bespoke chunky pixel-craft scissors, perforated ticket strips, wood planks, speech bubble, and 3D pixel BIG/MEGA PRIZE headers!"""
    # 1. Chunky retro pink/teal Scissors resting on the desk (inspired by ref!)
    sc = Image.new("RGBA", (260, 180), (0, 0, 0, 0))
    d = ImageDraw.Draw(sc)
    # Blades (steel blue with dark outline)
    d.polygon([(115, 75), (242, 46), (236, 76), (118, 98)], fill=(125, 178, 210, 255), outline=(24, 18, 30, 255))
    d.polygon([(115, 98), (242, 128), (236, 98), (118, 76)], fill=(158, 208, 232, 255), outline=(24, 18, 30, 255))
    # Pink handles
    d.ellipse([18, 16, 118, 96], fill=(224, 62, 138, 255), outline=(24, 18, 30, 255), width=6)
    d.ellipse([42, 34, 94, 78], fill=(0, 0, 0, 0), outline=(24, 18, 30, 255), width=5)
    d.ellipse([18, 86, 118, 166], fill=(224, 62, 138, 255), outline=(24, 18, 30, 255), width=6)
    d.ellipse([42, 104, 94, 148], fill=(0, 0, 0, 0), outline=(24, 18, 30, 255), width=5)
    # Center brass pivot bolt
    d.ellipse([116, 76, 140, 100], fill=(255, 209, 51, 255), outline=(24, 18, 30, 255), width=4)
    sc_s = add_sticker_outline(sc, ink_px=3, white_px=5, shadow_off=(6, 8))
    sc_s.save(os.path.join(ART_DIR, "prop_scissors.png"), "PNG", optimize=True)

    # 2. Chunky Perforated Lottery Ticket Strip Row (notched sides like ref!)
    tw, th = 420, 96
    tk = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    d = ImageDraw.Draw(tk)
    d.rounded_rectangle([6, 6, tw - 6, th - 6], radius=10, fill=(242, 236, 220, 255), outline=(30, 22, 36, 255), width=5)
    # Side semicircular ticket notches
    for ny in (th // 2,):
        d.ellipse([-10, ny - 14, 18, ny + 14], fill=(0, 0, 0, 0))
        d.arc([-10, ny - 14, 18, ny + 14], start=-90, end=90, fill=(30, 22, 36, 255), width=4)
        d.ellipse([tw - 18, ny - 14, tw + 10, ny + 14], fill=(0, 0, 0, 0))
        d.arc([tw - 18, ny - 14, tw + 10, ny + 14], start=90, end=270, fill=(30, 22, 36, 255), width=4)
    # Dotted tear line
    for y in range(14, th - 14, 10):
        d.rectangle([tw - 108, y, tw - 104, y + 5], fill=(160, 148, 130, 180))
    tk.save(os.path.join(ART_DIR, "ui_ticket_strip_bg.png"), "PNG", optimize=True)

    # 3. Chunky Wooden Counter Plank (for Cash & Lucky Stamps blocks like ref!)
    pw, ph = 360, 92
    pl = Image.new("RGBA", (pw, ph), (0, 0, 0, 0))
    d = ImageDraw.Draw(pl)
    d.rounded_rectangle([4, 4, pw - 4, ph - 4], radius=12, fill=(148, 86, 44, 255), outline=(34, 18, 12, 255), width=6)
    d.rounded_rectangle([14, 14, pw - 14, ph - 14], radius=8, fill=(84, 46, 26, 255), outline=(196, 128, 72, 255), width=3)
    # Corner brass nails
    for nx, ny in ((18, 18), (pw - 26, 18), (18, ph - 26), (pw - 26, ph - 26)):
        d.ellipse([nx, ny, nx + 8, ny + 8], fill=(240, 198, 78, 255), outline=(34, 18, 12, 255))
    pl.save(os.path.join(ART_DIR, "ui_wood_plank.png"), "PNG", optimize=True)

    # 4. Chunky Emerald Retro Speech Bubble (for Sal & Coyote remarks like ref #105 / #305!)
    bw, bh = 740, 128
    sb = Image.new("RGBA", (bw, bh), (0, 0, 0, 0))
    d = ImageDraw.Draw(sb)
    d.rounded_rectangle([26, 8, bw - 8, bh - 12], radius=16, fill=(16, 102, 74, 250), outline=(8, 34, 24, 255), width=6)
    d.rounded_rectangle([34, 16, bw - 16, bh - 20], radius=12, fill=(22, 132, 94, 250), outline=(92, 246, 168, 255), width=3)
    # Left speech pointer triangle
    d.polygon([(30, 50), (6, 68), (30, 82)], fill=(22, 132, 94, 255), outline=(8, 34, 24, 255))
    sb.save(os.path.join(ART_DIR, "ui_speech_bubble.png"), "PNG", optimize=True)

    # 5. 3D-Extruded Chunky Pixel-Art "BIG PRIZE!" & "MEGA PRIZE!" Splash Banners (just like video #204 & #727!)
    font_path = os.path.join(FONTS_DIR, "PressStart2P-Regular.ttf")
    for fname, line1, line2, top_c, bot_c, extrude_c in [
        ("ui_big_prize_text.png", "BIG", "PRIZE!", (255, 224, 72), (255, 132, 48), (220, 54, 148)),
        ("ui_mega_prize_text.png", "MEGA", "PRIZE!!", (112, 255, 118), (56, 232, 250), (218, 52, 255)),
    ]:
        img = Image.new("RGBA", (920, 320), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        f = ImageFont.truetype(font_path, 96)
        for text, y_pos in ((line1, 24), (line2, 152)):
            bb = d.textbbox((0, 0), text, font=f)
            tw_t = bb[2] - bb[0]
            tx = (920 - tw_t) // 2
            # Thick black pixel outline + deep 3D neon extrusion
            for depth in range(18, 0, -2):
                col = (24, 12, 32, 255) if depth >= 14 else (*extrude_c, 255)
                d.text((tx + depth // 2, y_pos + depth), text, font=f, fill=col)
            for ox in (-5, 0, 5):
                for oy in (-5, 0, 5):
                    d.text((tx + ox, y_pos + oy), text, font=f, fill=(24, 12, 32, 255))
            d.text((tx, y_pos + 3), text, font=f, fill=(*bot_c, 255))
            d.text((tx, y_pos - 2), text, font=f, fill=(*top_c, 255))
        img.save(os.path.join(ART_DIR, fname), "PNG", optimize=True)
        print("CREATED ARCADE SPLASH:", fname)


def main():
    process_generated_ui_props()
    slice_symbol_sheets()
    stylize_tabletop_props()
    create_handcrafted_pixel_assets()
    print("RETRO STICKER/PIXEL CRAFT PIPELINE COMPLETE!")


if __name__ == "__main__":
    main()

"""
pixlib — the single source of truth for Midnight Scratch's pixel art.

Every in-game image is drawn here at NATIVE resolution (1 art pixel = 4 UI units
on the 1920x1080 reference canvas) using ONLY the palette below. No anti-aliasing,
no soft gradients (use dithered bands), no baked drop shadows on props (the engine
adds hard offset shadows), 1px INK outline around silhouettes.

Usage:
    from pixlib import *
    img = canvas(16, 16)
    disc(img, 8, 8, 6, C.gold2)
    outline(img)
    save_art(img, "sym_penny")
"""
from __future__ import annotations

import json
import math
import os
import random
from typing import Dict, Iterable, List, Optional, Sequence, Tuple

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
ART_DIR = os.path.join(ROOT, "MidnightScratch", "Assets", "Resources", "Art")
DATA_DIR = os.path.join(ROOT, "MidnightScratch", "Assets", "Resources", "Data")
PREVIEW_DIR = os.path.join(HERE, "preview")
FONT_DIR = os.path.join(HERE, "fonts")

RGBA = Tuple[int, int, int, int]


def _hex(h: str) -> RGBA:
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


class C:
    """The Midnight Scratch palette. Ramps go dark(0) -> light(n)."""
    clear = (0, 0, 0, 0)
    # ink / neutrals (cool purple-greys: it's midnight)
    ink = _hex("140f1e")      # outlines, darkest
    ink1 = _hex("2a2238")
    ink2 = _hex("463a56")
    ink3 = _hex("6c5f7d")
    grey4 = _hex("9d93a8")
    grey5 = _hex("cfc6d2")
    white = _hex("fbf7ef")
    # paper / receipts / card stock
    paper0 = _hex("f3e9d2")
    paper1 = _hex("e2cfa6")
    paper2 = _hex("bfa47a")
    paper3 = _hex("8a7152")
    # wood / cardboard
    wood0 = _hex("4a2618")
    wood1 = _hex("7e4528")
    wood2 = _hex("b8703a")
    wood3 = _hex("e3a35f")
    # counter mat (deep midnight green)
    felt0 = _hex("0b1d16")
    felt1 = _hex("12301f")
    felt2 = _hex("1a422c")
    felt3 = _hex("25583b")
    felt4 = _hex("33704a")
    # lime (wins, money)
    lime0 = _hex("2f6b26")
    lime1 = _hex("5aae35")
    lime2 = _hex("9fe05a")
    lime3 = _hex("dbff9a")
    # gold
    gold0 = _hex("7c4010")
    gold1 = _hex("c97c1c")
    gold2 = _hex("ffc23a")
    gold3 = _hex("fff0a0")
    # orange
    orng0 = _hex("8f3414")
    orng1 = _hex("e0642a")
    orng2 = _hex("ff9d4d")
    # red
    red0 = _hex("5e1424")
    red1 = _hex("b52a3a")
    red2 = _hex("f2554d")
    red3 = _hex("ff9a8a")
    # pink / magenta (neon)
    pink0 = _hex("6a1650")
    pink1 = _hex("c92f86")
    pink2 = _hex("ff69b8")
    pink3 = _hex("ffb3dc")
    # purple
    purp0 = _hex("2e1a55")
    purp1 = _hex("5b36a3")
    purp2 = _hex("9a6cf0")
    purp3 = _hex("cdb2ff")
    # blue (night sky, denim)
    blue0 = _hex("16224f")
    blue1 = _hex("2c48a8")
    blue2 = _hex("4f80ee")
    blue3 = _hex("9fd0ff")
    # teal / cyan (neon, chrome reflections)
    teal0 = _hex("0e4a52")
    teal1 = _hex("1f9a94")
    teal2 = _hex("55e0cc")
    teal3 = _hex("c2fff0")
    # skin
    skin0 = _hex("6e3a26")
    skin1 = _hex("b9754a")
    skin2 = _hex("eaa87a")
    skin3 = _hex("ffd8b4")


RAMPS: Dict[str, List[RGBA]] = {
    "ink": [C.ink, C.ink1, C.ink2, C.ink3, C.grey4, C.grey5, C.white],
    "paper": [C.paper3, C.paper2, C.paper1, C.paper0, C.white],
    "wood": [C.wood0, C.wood1, C.wood2, C.wood3],
    "felt": [C.felt0, C.felt1, C.felt2, C.felt3, C.felt4],
    "lime": [C.lime0, C.lime1, C.lime2, C.lime3],
    "gold": [C.gold0, C.gold1, C.gold2, C.gold3],
    "orng": [C.orng0, C.orng1, C.orng2, C.gold3],
    "red": [C.red0, C.red1, C.red2, C.red3],
    "pink": [C.pink0, C.pink1, C.pink2, C.pink3],
    "purp": [C.purp0, C.purp1, C.purp2, C.purp3],
    "blue": [C.blue0, C.blue1, C.blue2, C.blue3],
    "teal": [C.teal0, C.teal1, C.teal2, C.teal3],
    "skin": [C.skin0, C.skin1, C.skin2, C.skin3],
}

_RAMP_INDEX: Dict[RGBA, Tuple[str, int]] = {}
for _name, _ramp in RAMPS.items():
    for _i, _c in enumerate(_ramp):
        _RAMP_INDEX.setdefault(_c, (_name, _i))

PALETTE: List[RGBA] = sorted({v for k, v in vars(C).items() if not k.startswith("_") and isinstance(v, tuple) and v[3] == 255})


def lighter(c: RGBA, n: int = 1) -> RGBA:
    if c not in _RAMP_INDEX:
        return c
    name, i = _RAMP_INDEX[c]
    r = RAMPS[name]
    return r[min(len(r) - 1, i + n)]


def darker(c: RGBA, n: int = 1) -> RGBA:
    if c not in _RAMP_INDEX:
        return c
    name, i = _RAMP_INDEX[c]
    r = RAMPS[name]
    return r[max(0, i - n)]


# ---------------------------------------------------------------- canvas basics

def canvas(w: int, h: int, fill: RGBA = C.clear) -> Image.Image:
    return Image.new("RGBA", (w, h), fill)


def px(img: Image.Image, x: int, y: int, c: RGBA) -> None:
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((int(x), int(y)), c)


def get(img: Image.Image, x: int, y: int) -> RGBA:
    if 0 <= x < img.width and 0 <= y < img.height:
        return img.getpixel((x, y))
    return C.clear


def rect(img: Image.Image, x: int, y: int, w: int, h: int, c: RGBA) -> None:
    """Filled rect, x/y = top-left, inclusive size w x h."""
    if w <= 0 or h <= 0:
        return
    ImageDraw.Draw(img).rectangle([x, y, x + w - 1, y + h - 1], fill=c)


def box(img: Image.Image, x: int, y: int, w: int, h: int, c: RGBA) -> None:
    """1px rectangle outline."""
    if w <= 0 or h <= 0:
        return
    ImageDraw.Draw(img).rectangle([x, y, x + w - 1, y + h - 1], outline=c)


def rrect(img: Image.Image, x: int, y: int, w: int, h: int, c: RGBA, r: int = 1) -> None:
    """Filled rect with chamfered pixel corners (r = 1..3)."""
    rect(img, x, y, w, h, c)
    for i in range(r):
        cut = r - i
        for (cx, cy, dx) in ((x, y + i, 1), (x + w - 1, y + i, -1), (x, y + h - 1 - i, 1), (x + w - 1, y + h - 1 - i, -1)):
            for k in range(cut):
                px(img, cx + dx * k, cy, C.clear)


def rbox(img: Image.Image, x: int, y: int, w: int, h: int, c: RGBA, r: int = 1) -> None:
    """Outline of a chamfered rect."""
    d = ImageDraw.Draw(img)
    d.line([x + r, y, x + w - 1 - r, y], fill=c)
    d.line([x + r, y + h - 1, x + w - 1 - r, y + h - 1], fill=c)
    d.line([x, y + r, x, y + h - 1 - r], fill=c)
    d.line([x + w - 1, y + r, x + w - 1, y + h - 1 - r], fill=c)
    for i in range(1, r):
        px(img, x + i, y + r - i, c)
        px(img, x + w - 1 - i, y + r - i, c)
        px(img, x + i, y + h - 1 - r + i, c)
        px(img, x + w - 1 - i, y + h - 1 - r + i, c)


def panel(img: Image.Image, x: int, y: int, w: int, h: int, fill: RGBA, edge: RGBA = C.ink, r: int = 1,
          hi: Optional[RGBA] = None, lo: Optional[RGBA] = None) -> None:
    """Standard bevelled panel: ink edge, fill, optional 1px highlight top/left and lowlight bottom/right."""
    rrect(img, x, y, w, h, edge, r)
    rrect(img, x + 1, y + 1, w - 2, h - 2, fill, max(0, r - 1))
    if hi:
        hline(img, x + 1 + max(0, r - 1), y + 1, w - 2 - 2 * max(0, r - 1), hi)
    if lo:
        hline(img, x + 1 + max(0, r - 1), y + h - 2, w - 2 - 2 * max(0, r - 1), lo)


def hline(img: Image.Image, x: int, y: int, w: int, c: RGBA) -> None:
    rect(img, x, y, w, 1, c)


def vline(img: Image.Image, x: int, y: int, h: int, c: RGBA) -> None:
    rect(img, x, y, 1, h, c)


def line(img: Image.Image, x0: int, y0: int, x1: int, y1: int, c: RGBA) -> None:
    """Bresenham line (clean 1px pixel-art line)."""
    x0, y0, x1, y1 = int(x0), int(y0), int(x1), int(y1)
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx + dy
    while True:
        px(img, x0, y0, c)
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x0 += sx
        if e2 <= dx:
            err += dx
            y0 += sy


def thick_line(img, x0, y0, x1, y1, c, t=2):
    for ox in range(t):
        for oy in range(t):
            line(img, x0 + ox, y0 + oy, x1 + ox, y1 + oy, c)


def poly(img: Image.Image, pts: Sequence[Tuple[int, int]], c: RGBA) -> None:
    ImageDraw.Draw(img).polygon([tuple(p) for p in pts], fill=c)


def ellipse(img: Image.Image, cx: float, cy: float, rx: float, ry: float, c: RGBA) -> None:
    """Filled pixel ellipse centred on (cx, cy). Uses a distance test so small circles stay round."""
    x0, x1 = int(math.floor(cx - rx)), int(math.ceil(cx + rx))
    y0, y1 = int(math.floor(cy - ry)), int(math.ceil(cy + ry))
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            ddx = (x + 0.5 - cx) / max(rx, 0.5)
            ddy = (y + 0.5 - cy) / max(ry, 0.5)
            if ddx * ddx + ddy * ddy <= 1.0:
                px(img, x, y, c)


def disc(img: Image.Image, cx: float, cy: float, r: float, c: RGBA) -> None:
    ellipse(img, cx, cy, r, r, c)


def ring(img: Image.Image, cx: float, cy: float, r: float, c: RGBA, thickness: float = 1.0) -> None:
    x0, x1 = int(math.floor(cx - r - 1)), int(math.ceil(cx + r + 1))
    y0, y1 = int(math.floor(cy - r - 1)), int(math.ceil(cy + r + 1))
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            if r - thickness < d <= r:
                px(img, x, y, c)


def fill_where(img: Image.Image, pred, c: RGBA) -> None:
    """Set every pixel where pred(x, y, current_rgba) is True."""
    w, h = img.size
    pix = img.load()
    for y in range(h):
        for x in range(w):
            if pred(x, y, pix[x, y]):
                pix[x, y] = c


def replace(img: Image.Image, src: RGBA, dst: RGBA) -> None:
    fill_where(img, lambda x, y, p: p == src, dst)


def dither(img: Image.Image, x: int, y: int, w: int, h: int, c: RGBA, density: float = 0.5,
           only_on: Optional[RGBA] = None) -> None:
    """Ordered (Bayer 4x4) dither of colour c over a rect. density 0..1."""
    bayer = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if bayer[yy % 4][xx % 4] < density * 16:
                if only_on is None or get(img, xx, yy) == only_on:
                    px(img, xx, yy, c)


def dither_mask(img: Image.Image, mask_fn, c: RGBA, density_fn) -> None:
    """Dither colour c wherever mask_fn(x,y) with density_fn(x,y) in 0..1."""
    bayer = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
    w, h = img.size
    for yy in range(h):
        for xx in range(w):
            if mask_fn(xx, yy) and bayer[yy % 4][xx % 4] < density_fn(xx, yy) * 16:
                px(img, xx, yy, c)


def outline(img: Image.Image, c: RGBA = C.ink, diagonal: bool = False) -> Image.Image:
    """Adds a 1px outline OUTSIDE every opaque silhouette. Grows the image by 0 (draws into transparent
    neighbours), so leave a 1px transparent margin around your drawing."""
    w, h = img.size
    src = img.copy().load()
    pix = img.load()
    nbrs = [(1, 0), (-1, 0), (0, 1), (0, -1)]
    if diagonal:
        nbrs += [(1, 1), (-1, -1), (1, -1), (-1, 1)]
    for y in range(h):
        for x in range(w):
            if src[x, y][3] == 0:
                for dx, dy in nbrs:
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] > 0:
                        pix[x, y] = c
                        break
    return img


def inner_edge(img: Image.Image, c: RGBA, side: str = "br") -> None:
    """Paint the inside border pixels of the silhouette on given sides (t,l,b,r) — handy for rim light/shade."""
    w, h = img.size
    src = img.copy().load()
    pix = img.load()
    dirs = {"t": (0, -1), "b": (0, 1), "l": (-1, 0), "r": (1, 0)}
    for y in range(h):
        for x in range(w):
            if src[x, y][3] == 0 or src[x, y] == C.ink:
                continue
            for s in side:
                dx, dy = dirs[s]
                nx, ny = x + dx, y + dy
                if not (0 <= nx < w and 0 <= ny < h) or src[nx, ny][3] == 0 or src[nx, ny] == C.ink:
                    pix[x, y] = c
                    break


def blit(dst: Image.Image, src: Image.Image, x: int, y: int) -> None:
    dst.alpha_composite(src, (int(x), int(y)))


def flip_h(img: Image.Image) -> Image.Image:
    return img.transpose(Image.FLIP_LEFT_RIGHT)


def sprite(rows: Sequence[str], palette: Dict[str, RGBA]) -> Image.Image:
    """Build a sprite from ASCII rows. '.' or ' ' = transparent. Every other char must be in palette."""
    h = len(rows)
    w = max(len(r) for r in rows)
    img = canvas(w, h)
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in ". ":
                continue
            px(img, x, y, palette[ch])
    return img


def scale(img: Image.Image, k: int) -> Image.Image:
    return img.resize((img.width * k, img.height * k), Image.NEAREST)


def trim(img: Image.Image, pad: int = 1) -> Image.Image:
    bb = img.getbbox()
    if not bb:
        return img
    x0, y0, x1, y1 = bb
    out = canvas(x1 - x0 + pad * 2, y1 - y0 + pad * 2)
    out.alpha_composite(img.crop(bb), (pad, pad))
    return out


def noise_speckle(img: Image.Image, x: int, y: int, w: int, h: int, c: RGBA, n: int, seed: int = 1,
                  only_on: Optional[RGBA] = None) -> None:
    rng = random.Random(seed)
    for _ in range(n):
        xx, yy = x + rng.randrange(w), y + rng.randrange(h)
        if only_on is None or get(img, xx, yy) == only_on:
            px(img, xx, yy, c)


# ---------------------------------------------------------------- pixel text

_FONTS: Dict[Tuple[str, int], ImageFont.FreeTypeFont] = {}
FONT_FILES = {
    "jersey": "Jersey10-Regular.ttf",   # main display/body font, native size 10 (cap height 7)
    "micro": "Micro5-Regular.ttf",      # tiny labels, native size 10 (cap height 5)
}


# Jersey 10 is drawn on a 75-unit grid (1400 upm): pass size=JERSEY_PX for its true 1:1 pixel grid (cap 10).
JERSEY_PX = 1400 / 75


def font(name: str = "jersey", size: float = 10) -> ImageFont.FreeTypeFont:
    key = (name, size)
    if key not in _FONTS:
        _FONTS[key] = ImageFont.truetype(os.path.join(FONT_DIR, FONT_FILES[name]), size)
    return _FONTS[key]


def text_size(s: str, name: str = "jersey", size: int = 10) -> Tuple[int, int]:
    f = font(name, size)
    bb = f.getbbox(s)
    return bb[2] - bb[0], bb[3] - bb[1]


def text(img: Image.Image, x: int, y: int, s: str, c: RGBA, name: str = "jersey", size: int = 10,
         anchor: str = "la", outline_c: Optional[RGBA] = None, shadow_c: Optional[RGBA] = None,
         k: int = 1) -> Tuple[int, int, int, int]:
    """Crisp 1-bit pixel text. anchor uses PIL anchors (la, ma, mm, ...). k = integer upscale for chunky
    display lettering (2 = each font pixel becomes 2x2). Returns bbox actually drawn."""
    f = font(name, size)
    tw, th = text_size(s, name, size)
    pad = tw + th + 32  # room for any anchor (centred/right anchors draw to the left/up of the origin)
    tmp = canvas(tw + pad * 2, th + pad * 2)
    d = ImageDraw.Draw(tmp)
    d.fontmode = "1"
    ox, oy = pad, pad
    d.text((ox, oy), s, font=f, fill=(255, 255, 255, 255), anchor=anchor)
    bb = tmp.getbbox()
    if not bb:
        return (x, y, x, y)
    glyph = tmp.crop(bb)
    gx, gy = bb[0] - ox, bb[1] - oy
    if k > 1:
        glyph = scale(glyph, k)
        gx, gy = gx * k, gy * k
    # colourise
    mask = glyph.split()[3]

    def stamp(col, dx, dy):
        layer = Image.new("RGBA", glyph.size, col)
        img.paste(layer, (x + gx + dx, y + gy + dy), mask)

    if shadow_c:
        stamp(shadow_c, k, k)
    if outline_c:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            stamp(outline_c, dx, dy)
    stamp(c, 0, 0)
    return (x + gx, y + gy, x + gx + glyph.width, y + gy + glyph.height)


# ---------------------------------------------------------------- export

_MANIFEST_PATH = os.path.join(DATA_DIR, "art_manifest.json")


def _load_manifest() -> dict:
    if os.path.exists(_MANIFEST_PATH):
        with open(_MANIFEST_PATH) as f:
            return json.load(f)
    return {}


def save_art(img: Image.Image, key: str, slice_border: Optional[Tuple[int, int, int, int]] = None,
             meta: Optional[dict] = None, preview_scale: int = 4) -> str:
    """Save native-resolution PNG to Resources/Art/<key>.png and a nearest-neighbour preview.
    slice_border = (left, bottom, right, top) in NATIVE pixels for 9-slice sprites.
    meta = any extra per-asset data (e.g. play-window rects for cards) recorded in art_manifest.json."""
    os.makedirs(ART_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    path = os.path.join(ART_DIR, f"{key}.png")
    img.save(path)
    scale(img, preview_scale).save(os.path.join(PREVIEW_DIR, f"{key}.png"))
    if slice_border is not None or meta:
        m = _load_manifest()
        entry = m.get(key, {})
        entry["size"] = [img.width, img.height]
        if slice_border is not None:
            entry["border"] = list(slice_border)
        if meta:
            entry.update(meta)
        m[key] = entry
        with open(_MANIFEST_PATH, "w") as f:
            json.dump(m, f, indent=1, sort_keys=True)
    return path


def palette_check(img: Image.Image, key: str = "") -> List[RGBA]:
    """Returns off-palette opaque colours (should be empty)."""
    bad = set()
    allowed = set(PALETTE)
    for p in img.getdata():
        if p[3] == 0:
            continue
        if p[3] != 255 or p not in allowed:
            bad.add(p)
    if bad:
        print(f"[palette] {key}: {len(bad)} off-palette colours, e.g. {list(bad)[:4]}")
    return list(bad)


def contact_sheet(keys: Iterable[str], out_path: str, cell: int = 160, cols: int = 8,
                  bg: RGBA = C.felt2, label: bool = True) -> str:
    keys = list(keys)
    rows = (len(keys) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell, rows * (cell + (14 if label else 0))), bg)
    d = ImageDraw.Draw(sheet)
    for i, k in enumerate(keys):
        p = os.path.join(ART_DIR, f"{k}.png")
        if not os.path.exists(p):
            continue
        im = Image.open(p).convert("RGBA")
        kk = max(1, min((cell - 8) // max(1, im.width), (cell - 8) // max(1, im.height)))
        im = scale(im, kk) if kk >= 1 else im
        if im.width > cell or im.height > cell:
            im.thumbnail((cell - 4, cell - 4), Image.NEAREST)
        r, c = divmod(i, cols)
        ch = cell + (14 if label else 0)
        sheet.alpha_composite(im, (c * cell + (cell - im.width) // 2, r * ch + (cell - im.height) // 2))
        if label:
            d.text((c * cell + 3, r * ch + cell), k[:26], fill=(255, 255, 255, 255))
    sheet.save(out_path)
    return out_path

"""Scratch-off tickets: card_<id> (100x140), cardmini_<id> (24x32), cardback, cardmini_back.

Each full card records meta {"play": [x, y, w, h]} — the framed play window (top-left origin, native px)
where the engine lays out its spot cells (3 -> 3x1, 5/6 -> 3x2, 7/9 -> 3x3, 8 -> 4x2).
Run:  python3 tools/pixel/packs/cards.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from pixlib import *

W, H = 100, 140
MW, MH = 24, 32

# ------------------------------------------------------------------ helpers

def base(stock, edge=C.ink, w=W, h=H):
    img = canvas(w, h)
    rrect(img, 0, 0, w, h, edge, 2)
    rect(img, 1, 1, w - 2, h - 2, stock)
    for (x, y) in ((1, 1), (w - 2, 1), (1, h - 2), (w - 2, h - 2)):
        px(img, x, y, edge)
    return img


JERSEY = ImageFont.truetype(os.path.join(FONT_DIR, FONT_FILES["jersey"]), 1400 / 75)   # true pixel grid: cap 10
MICRO = ImageFont.truetype(os.path.join(FONT_DIR, FONT_FILES["micro"]), 11)            # true pixel grid: cap 5
CAP = {"jersey": 10, "micro": 5}


def glyph_mask(s, name="jersey", sp=0):
    """1-bit mask of s on the font's own pixel grid; top row = cap top. sp = extra px between letters."""
    f = JERSEY if name == "jersey" else MICRO
    base_y = 40
    tmp = Image.new("L", (16 + int(f.getlength(s)) + sp * len(s) + 16, 64), 0)
    d = ImageDraw.Draw(tmp)
    d.fontmode = "1"
    x = 8
    for ch in s:
        d.text((x, base_y), ch, font=f, fill=255, anchor="ls")
        x += int(round(f.getlength(ch))) + sp
    bb = tmp.getbbox()
    if not bb:
        return Image.new("L", (1, 1), 0)
    top = base_y - CAP[name]
    return tmp.crop((bb[0], min(top, bb[1]), bb[2], max(bb[3], base_y)))


def render_text(s, c, name="jersey", k=1, outline_c=None, shadow_c=None, sp=0, lo=None, hi=None, diag=True):
    m = glyph_mask(s, name, sp)
    if k > 1:
        m = m.resize((m.width * k, m.height * k), Image.NEAREST)
    pad = 2
    out = canvas(m.width + pad * 2, m.height + pad * 2)
    g = canvas(m.width, m.height)
    g.paste(c, (0, 0), m)
    if lo or hi:
        pix = g.load(); mp = m.load()
        for yy in range(m.height):
            for xx in range(m.width):
                if mp[xx, yy]:
                    if lo and yy >= (m.height * 6) // 10:
                        pix[xx, yy] = lo
                    if hi and (yy == 0 or not mp[xx, yy - 1]) and yy < m.height // 2:
                        pix[xx, yy] = hi
    out.alpha_composite(g, (pad, pad))
    if outline_c:
        outline(out, outline_c, diagonal=diag)
    if shadow_c:
        sh = canvas(out.width, out.height + 1)
        mask = out.split()[3]
        sh.paste(shadow_c, (0, 1), mask)
        sh.alpha_composite(out, (0, 0))
        out = sh
    return out.crop(out.getbbox())


def tt(img, x, y, s, c, name="jersey", k=1, outline_c=None, shadow_c=None, align="l", shear=0, sp=0,
       lo=None, hi=None, diag=True):
    """Place text; (x, y) = top-left (or top-centre / top-right) of the drawn block incl. outline."""
    g = render_text(s, c, name, k, outline_c, shadow_c, sp, lo, hi, diag)
    if shear:
        gw, gh = g.size
        extra = (gh - 1) // shear
        shd = canvas(gw + extra, gh)
        for row in range(gh):
            off = (gh - 1 - row) // shear
            shd.alpha_composite(g.crop((0, row, gw, row + 1)), (off, row))
        g = shd
    if align == "c":
        x = x - g.width // 2
    elif align == "r":
        x = x - g.width + 1
    img.alpha_composite(g, (int(x), int(y)))
    return g.width, g.height


def text_w(s, name="jersey", k=1, sp=0, outline=False):
    return render_text(s, C.white, name, k, C.ink if outline else None, sp=sp).width


def barcode(img, x, y, w, h, c, seed=7):
    import random
    rng = random.Random(seed)
    xx = x
    while xx < x + w:
        bw = rng.choice((1, 1, 1, 2))
        if xx + bw > x + w:
            break
        rect(img, xx, y, bw, h, c)
        xx += bw + rng.choice((1, 1, 2))


def sparkle(img, x, y, c, core=None, r=2):
    for i in range(1, r + 1):
        px(img, x + i, y, c); px(img, x - i, y, c); px(img, x, y + i, c); px(img, x, y - i, c)
    px(img, x, y, core or c)


def star5(img, cx, cy, c, hi=None):
    s = sprite([
        "...X...",
        "...X...",
        "..XXX..",
        "XXXXXXX",
        ".XXXXX.",
        "..XXX..",
        ".XX.XX.",
        ".X...X.",
    ], {"X": c})
    if hi:
        px(s, 3, 1, hi); px(s, 2, 3, hi)
    blit(img, s, cx - 3, cy - 4)


def relief(img, mask_pts, fill, hi, lo):
    """Raised relief: fill set of points, light top-left edge, shade bottom-right edge."""
    S = set(mask_pts)
    for (x, y) in S:
        c = fill
        if (x + 1, y) not in S or (x, y + 1) not in S:
            c = lo
        elif (x - 1, y) not in S or (x, y - 1) not in S:
            c = hi
        px(img, x, y, c)


def ascii_pts(rows, ox, oy, ch="X"):
    pts = []
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c == ch:
                pts.append((ox + x, oy + y))
    return pts


def window_frame(img, x, y, w, h, field, rims=(C.ink,)):
    """Field fills [x,y,w,h]; rims are drawn outward (rims[0] touches the field)."""
    for i, c in enumerate(rims):
        box(img, x - 1 - i, y - 1 - i, w + 2 + 2 * i, h + 2 + 2 * i, c)
    rect(img, x, y, w, h, field)


def checker(img, x, y, w, h, c, step=2, only_on=None):
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if ((xx - x) // step + (yy - y) // step) % 2 == 0:
                if only_on is None or get(img, xx, yy) == only_on:
                    px(img, xx, yy, c)


def diag_stripes(img, x, y, w, h, c, period=6, width=2):
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if (xx + yy) % period < width:
                px(img, xx, yy, c)


def corner_ticks(img, x, y, w, h, c, n=3):
    for (cx, cy, dx, dy) in ((x, y, 1, 1), (x + w - 1, y, -1, 1), (x, y + h - 1, 1, -1), (x + w - 1, y + h - 1, -1, -1)):
        for i in range(n):
            px(img, cx + dx * i, cy, c); px(img, cx, cy + dy * i, c)


def mini_base(stock, edge=C.ink):
    img = canvas(MW, MH)
    rrect(img, 0, 0, MW, MH, edge, 1)
    rect(img, 1, 1, MW - 2, MH - 2, stock)
    return img


def mini_cells(img, x, y, cols, rows, field, cell=4, gap=1, cc=C.blue0):
    """Tiny suggestion of scratch cells."""
    for r in range(rows):
        for c in range(cols):
            rect(img, x + c * (cell + gap), y + r * (cell + gap), cell, cell, cc)


PLAY = {}
OUT = []


def save(img, key, play=None):
    assert palette_check(img, key) == []
    save_art(img, key, meta={"play": list(play)} if play else None)
    if play:
        PLAY[key] = play
    OUT.append(key)


# ================================================================== shared bits

def mask_points(draw_fn, w=W, h=H):
    t = canvas(w, h)
    draw_fn(t)
    pts = set()
    pix = t.load()
    for y in range(h):
        for x in range(w):
            if pix[x, y][3]:
                pts.add((x, y))
    return pts


def footer_print(img, y, left, right=None, col=C.ink2, centre=None):
    if left:
        tt(img, 8, y, left, col, name="micro")
    if centre:
        tt(img, 50, y, centre, col, name="micro", align="c")
    if right:
        tt(img, 92, y, right, col, name="micro", align="r")


def price_sticker(img, cx, cy, label, fill=C.gold2, ink=C.ink, txt=C.ink, r=7):
    """Round starburst price sticker."""
    for a in range(0, 360, 30):
        x = cx + (r + 1) * math.cos(math.radians(a)); y = cy + (r + 1) * math.sin(math.radians(a))
        px(img, int(round(x)), int(round(y)), ink)
    disc(img, cx + 0.5, cy + 0.5, r + 0.6, ink)
    disc(img, cx + 0.5, cy + 0.5, r - 0.4, fill)
    px(img, cx - r + 3, cy - r + 3, C.white)
    tt(img, cx + 1, cy - 2, label, txt, name="micro", align="c")


# ================================================================== 1. LUCKY PENNY (cheap copper, 2 inks)

def sal_profile(img, cx, cy, face=C.orng2, line_c=C.orng0):
    def shape(t):
        ellipse(t, cx, cy + 1, 7, 8, face)
        rect(t, cx + 6, cy - 1, 2, 4, face); px(t, cx + 8, cy + 1, face); px(t, cx + 8, cy, face)
        rect(t, cx - 4, cy + 7, 7, 5, face)
        ellipse(t, cx - 1, cy - 4, 8, 5, face)
        rect(t, cx + 3, cy - 4, 8, 2, face)
    pts = mask_points(shape)
    pts = {p for p in pts if p[1] <= cy - 4 or p[1] > cy - 4}
    relief(img, pts, face, C.gold3, line_c)
    hline(img, cx - 8, cy - 2, 12, line_c)          # cap band / brim edge
    hline(img, cx + 4, cy - 3, 7, line_c)
    px(img, cx - 1, cy - 9, line_c)                 # cap button
    px(img, cx + 4, cy, line_c)                     # eye
    rect(img, cx + 3, cy + 3, 6, 1, line_c)         # mustache
    rect(img, cx + 3, cy + 4, 4, 1, line_c)
    px(img, cx + 5, cy - 1, line_c)                 # brow
    box(img, cx - 3, cy, 3, 4, line_c)              # ear
    px(img, cx - 6, cy + 1, line_c); px(img, cx - 6, cy + 3, line_c)  # hair tufts


def coin(img, cx, cy, r, face=True):
    disc(img, cx, cy, r + 1, C.ink)
    disc(img, cx, cy, r, C.orng0)
    disc(img, cx - 0.5, cy - 0.5, r - 1, C.orng1)
    for y in range(int(cy - r), int(cy + r) + 1):
        for x in range(int(cx - r), int(cx + r) + 1):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            if r - 2.2 < d <= r - 1 and (x + 0.5 - cx) + (y + 0.5 - cy) < -r * 0.45:
                px(img, x, y, C.orng2)
    # beaded rim
    for a in range(0, 360, 12):
        x = cx + (r - 3.2) * math.cos(math.radians(a)); y = cy + (r - 3.2) * math.sin(math.radians(a))
        px(img, int(x), int(y), C.orng0)
    if face:
        sal_profile(img, int(cx) - 1, int(cy) - 1)
    gx, gy = int(cx - r * 0.6), int(cy - r * 0.55)
    px(img, gx, gy, C.gold3); px(img, gx + 1, gy - 1, C.gold3); px(img, gx - 1, gy + 1, C.orng2)


def clover_sprig(img, x, y):
    for (cx, cy) in ((x + 3, y + 3), (x + 8, y + 3), (x + 3, y + 8), (x + 8, y + 8)):
        disc(img, cx, cy, 3.2, C.ink)
    for (cx, cy) in ((x + 3, y + 3), (x + 8, y + 3), (x + 3, y + 8), (x + 8, y + 8)):
        disc(img, cx, cy, 2.4, C.lime1)
    for (cx, cy) in ((x + 2, y + 2), (x + 7, y + 2), (x + 2, y + 7)):
        px(img, cx, cy, C.lime2)
    vline(img, x + 5, y + 2, 7, C.lime0); hline(img, x + 1, y + 5, 9, C.lime0)
    line(img, x + 6, y + 10, x + 8, y + 15, C.ink)
    line(img, x + 7, y + 10, x + 9, y + 15, C.lime0)


def card_lucky_penny():
    img = base(C.paper0)
    box(img, 3, 3, 94, 134, C.orng1)
    box(img, 5, 5, 90, 130, C.orng1)
    cx, cy = 50, 50
    # one-ink copper sunburst hatch (cheap press)
    for y in range(6, 82):
        for x in range(6, 94):
            a = math.degrees(math.atan2(y - cy, x - cx)) % 360
            d = math.hypot(x - cx, y - cy)
            if d > 22 and int(a // 15) % 2 == 0 and (x + y) % 2 == 0:
                px(img, x, y, C.paper1)
    clover_sprig(img, 13, 54)
    coin(img, cx, cy, 21)
    tt(img, 50, 6, "LUCKY", C.orng1, k=2, sp=1, outline_c=C.ink, lo=C.orng0, hi=C.orng2, align="c")
    # ribbon banner
    for side in (-1, 1):
        x0 = 50 + side * 30
        tail = [(x0, 68), (x0 + side * 12, 68), (x0 + side * 8, 75), (x0 + side * 12, 82), (x0, 82)]
        poly(img, tail, C.orng0)
        for i in range(len(tail)):
            line(img, *tail[i], *tail[(i + 1) % len(tail)], C.ink)
    rect(img, 20, 65, 61, 15, C.ink)
    rect(img, 21, 66, 59, 13, C.orng1)
    hline(img, 21, 66, 59, C.orng2)
    hline(img, 21, 78, 59, C.orng0)
    tt(img, 50, 67, "PENNY", C.paper0, sp=1, outline_c=C.orng0, align="c")
    price_sticker(img, 84, 44, "$5", fill=C.paper0, txt=C.orng0)
    play = (10, 89, 80, 30)
    window_frame(img, *play, C.orng0, rims=(C.ink, C.paper0, C.orng1))
    dither(img, play[0], play[1], play[2], play[3], C.wood0, 0.5)
    for i, (sx, sy) in enumerate(((16, 93), (46, 111), (75, 95), (32, 100), (62, 104), (84, 113))):
        px(img, sx, sy, C.orng1)
    tt(img, 8, 122, "MATCH 2 TO WIN", C.orng0, name="micro")
    tt(img, 8, 128, "ODDS: YES", C.orng0, name="micro")
    barcode(img, 70, 121, 22, 7, C.ink, seed=3)
    tt(img, 92, 129, "0004-P4", C.orng1, name="micro", align="r")
    return img, play


def mini_lucky_penny():
    img = mini_base(C.paper0)
    box(img, 2, 2, 20, 28, C.orng1)
    disc(img, 12, 11, 7, C.ink)
    disc(img, 12, 11, 6, C.orng0)
    disc(img, 11.5, 10.5, 5, C.orng1)
    px(img, 8, 7, C.gold3); px(img, 9, 6, C.orng2); px(img, 8, 8, C.orng2)
    rect(img, 10, 8, 4, 2, C.orng2); hline(img, 13, 9, 3, C.orng2)
    rect(img, 10, 10, 4, 4, C.orng2); px(img, 14, 12, C.orng0)
    rect(img, 4, 19, 16, 7, C.orng0)
    for i in range(3):
        rect(img, 5 + i * 5, 20, 4, 5, C.wood0)
    hline(img, 4, 28, 9, C.orng1)
    for bx in (15, 16, 18, 20):
        vline(img, bx, 27, 3, C.ink)
    return img


# ================================================================== 2. ROADSIDE DINER (menu, red check)

def card_roadside_diner():
    img = base(C.white)
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            if (x < 5 or x > 94 or y < 5 or y > 134) and ((x - 1) // 2 + (y - 1) // 2) % 2 == 0:
                px(img, x, y, C.red1)
    box(img, 5, 5, 90, 130, C.ink)
    rect(img, 6, 6, 88, 128, C.paper0)
    # sign
    rrect(img, 9, 8, 82, 30, C.ink, 2)
    rrect(img, 10, 9, 80, 28, C.red1, 1)
    hline(img, 11, 9, 78, C.red2)
    hline(img, 11, 36, 78, C.red0)
    for i in range(11):
        px(img, 13 + i * 7, 11, C.gold3 if i % 2 else C.gold2)
        px(img, 13 + i * 7, 35, C.gold2 if i % 2 else C.gold3)
    tt(img, 50, 11, "ROADSIDE", C.gold3, sp=1, outline_c=C.red0, lo=C.gold2, align="c")
    tt(img, 50, 22, "DINER", C.white, sp=2, outline_c=C.red0, align="c")
    hline(img, 15, 27, 16, C.gold2); hline(img, 69, 27, 16, C.gold2)
    # counter
    rect(img, 6, 58, 88, 3, C.grey5)
    hline(img, 6, 58, 88, C.white); hline(img, 6, 61, 88, C.ink3)
    # plate + pancakes
    ellipse(img, 30, 57, 16, 3, C.ink)
    ellipse(img, 30, 57, 15, 2, C.white)
    for yy in (53, 49, 45):
        ellipse(img, 30, yy + 1, 12, 3, C.ink)
        ellipse(img, 30, yy, 11, 2.5, C.wood3)
        hline(img, 20, yy + 2, 20, C.wood2)
        hline(img, 22, yy - 2, 5, C.paper1)
    ellipse(img, 30, 43, 8, 2, C.wood1)
    px(img, 22, 44, C.wood1); vline(img, 22, 45, 3, C.wood1)
    vline(img, 37, 44, 8, C.wood1); px(img, 37, 52, C.wood0)
    rect(img, 27, 39, 7, 4, C.ink); rect(img, 28, 40, 5, 2, C.gold3); hline(img, 28, 41, 5, C.gold2)
    # fork
    vline(img, 49, 46, 10, C.grey4); px(img, 48, 45, C.grey4); px(img, 50, 45, C.grey4); px(img, 48, 44, C.grey4); px(img, 50, 44, C.grey4)
    # coffee mug
    rect(img, 58, 43, 16, 15, C.ink)
    rect(img, 59, 44, 14, 13, C.white)
    vline(img, 71, 45, 11, C.grey5); vline(img, 72, 45, 11, C.grey5)
    hline(img, 59, 44, 14, C.wood0)
    hline(img, 59, 45, 14, C.wood1)
    rect(img, 59, 49, 14, 3, C.red1)
    tt(img, 66, 49, "JOE", C.white, name="micro", align="c") if False else None
    rect(img, 74, 46, 4, 8, C.ink); rect(img, 74, 48, 2, 4, C.paper0)
    for (sx, sy) in ((62, 35), (67, 33)):
        for i in range(7):
            px(img, sx + (1 if (i // 2) % 2 else 0), sy + i, C.grey4)
    # pie slice + a coffee ring stain
    poly(img, [(80, 57), (91, 57), (91, 49)], C.ink)
    poly(img, [(83, 56), (90, 56), (90, 51)], C.wood3)
    hline(img, 84, 55, 6, C.red1)
    ring(img, 86, 69, 4, C.paper1)
    tt(img, 50, 62, "TODAY'S SPECIALS", C.red1, name="micro", align="c")
    play = (10, 71, 80, 52)
    window_frame(img, *play, C.ink1, rims=(C.ink, C.grey5, C.ink3))
    hline(img, play[0] - 2, play[1] - 2, play[2] + 4, C.white)
    for yy in range(play[1], play[1] + play[3]):
        for xx in range(play[0], play[0] + play[2]):
            if ((xx - play[0]) // 4 + (yy - play[1]) // 4) % 2 == 0:
                px(img, xx, yy, C.ink2 if (xx + yy) % 2 == 0 else C.ink1)
    tt(img, 9, 127, "$25", C.red1, name="micro")
    tt(img, 91, 127, "BOTTOMLESS JOE*", C.ink2, name="micro", align="r")
    return img, play


def mini_roadside_diner():
    img = mini_base(C.white)
    for y in range(1, MH - 1):
        for x in range(1, MW - 1):
            if (x < 3 or x > 20 or y < 3 or y > 28) and (x + y) % 2 == 0:
                px(img, x, y, C.red1)
    rect(img, 3, 3, 18, 26, C.paper0)
    rect(img, 4, 4, 16, 7, C.red1)
    hline(img, 6, 6, 12, C.gold2); hline(img, 8, 8, 8, C.white)
    hline(img, 5, 12, 8, C.wood2); hline(img, 5, 13, 8, C.wood3); hline(img, 5, 14, 8, C.wood2)
    rect(img, 8, 11, 2, 1, C.gold3)
    rect(img, 15, 11, 4, 4, C.white); box(img, 15, 11, 4, 4, C.ink); hline(img, 16, 11, 2, C.wood1); px(img, 19, 12, C.ink)
    hline(img, 3, 16, 18, C.grey5)
    rect(img, 4, 18, 16, 10, C.ink1)
    for r in range(2):
        for c in range(3):
            rect(img, 5 + c * 5, 19 + r * 4, 4, 3, C.ink2)
    return img


# ================================================================== 3. DIESEL DASH (chrome truck)

def truck_front(img, x, y):
    """Chrome cab-over front, 46 wide x 42 tall, top-left at (x,y)."""
    for sx in (x, x + 42):
        rect(img, sx, y + 2, 4, 30, C.ink)
        rect(img, sx + 1, y + 3, 2, 28, C.grey5)
        vline(img, sx + 1, y + 3, 28, C.white)
        rect(img, sx, y, 4, 3, C.ink)
        hline(img, sx + 1, y + 1, 2, C.ink2)
    rrect(img, x + 4, y + 4, 38, 37, C.ink, 2)
    rect(img, x + 5, y + 5, 36, 35, C.blue1)
    vline(img, x + 5, y + 6, 33, C.blue2)
    vline(img, x + 40, y + 6, 33, C.blue0)
    hline(img, x + 6, y + 6, 34, C.blue0)
    for i in range(5):
        px(img, x + 15 + i * 4, y + 6, C.orng2)
    rect(img, x + 6, y + 8, 34, 11, C.ink)
    rect(img, x + 7, y + 9, 15, 9, C.teal1)
    rect(img, x + 24, y + 9, 15, 9, C.teal1)
    dither(img, x + 7, y + 14, 15, 4, C.teal0, 0.5)
    dither(img, x + 24, y + 14, 15, 4, C.teal0, 0.5)
    line(img, x + 9, y + 16, x + 15, y + 10, C.teal3); line(img, x + 11, y + 16, x + 17, y + 10, C.teal2)
    line(img, x + 26, y + 16, x + 32, y + 10, C.teal3)
    # fuzzy dice in the windshield
    rect(img, x + 33, y + 10, 2, 2, C.white); px(img, x + 34, y + 9, C.ink2); rect(img, x + 35, y + 12, 2, 2, C.pink2)
    rect(img, x + 11, y + 21, 24, 14, C.ink)
    rect(img, x + 12, y + 22, 22, 12, C.grey4)
    for i in range(0, 22, 3):
        vline(img, x + 12 + i, y + 22, 12, C.white)
        vline(img, x + 13 + i, y + 22, 12, C.grey5)
    hline(img, x + 12, y + 22, 22, C.white)
    hline(img, x + 12, y + 33, 22, C.ink3)
    for hx in (x + 6, x + 36):
        rect(img, hx, y + 22, 4, 7, C.ink)
        rect(img, hx + 1, y + 23, 2, 5, C.gold3)
        px(img, hx + 1, y + 23, C.white)
    rect(img, x + 3, y + 35, 40, 6, C.ink)
    rect(img, x + 4, y + 36, 38, 4, C.grey5)
    hline(img, x + 4, y + 36, 38, C.white)
    hline(img, x + 4, y + 39, 38, C.grey4)
    rect(img, x + 18, y + 37, 10, 3, C.gold2)
    tt(img, x + 23, y + 37, "DASH", C.ink, name="micro", align="c") if False else None
    px(img, x + 22, y + 19, C.gold3); px(img, x + 23, y + 19, C.gold2); px(img, x + 23, y + 20, C.gold1)


def card_diesel_dash():
    img = base(C.blue0)
    dither(img, 1, 1, 98, 30, C.ink1, 0.5)
    dither(img, 1, 31, 98, 10, C.ink1, 0.25)
    for (sx, sy) in ((12, 22), (86, 26), (20, 38), (90, 12)):
        px(img, sx, sy, C.blue3)
    # road with headlight glow
    poly(img, [(38, 60), (62, 60), (98, 74), (1, 74)], C.ink1)
    for i, (sy, ln) in enumerate(((28, 16), (36, 22), (44, 12), (52, 18), (64, 10))):
        hline(img, 4, sy, ln, C.teal1 if i % 2 else C.teal2)
        hline(img, 96 - ln, sy + 3, ln, C.teal2 if i % 2 else C.teal1)
    dither(img, 26, 58, 48, 12, C.gold1, 0.125)
    truck_front(img, 27, 20)
    box(img, 2, 2, 96, 136, C.teal1)
    tt(img, 50, 5, "DIESEL DASH", C.teal3, sp=1, outline_c=C.ink, lo=C.teal2, shadow_c=C.teal0, align="c", shear=3)
    tt(img, 50, 65, "18 WHEELS. 0 BRAKES.", C.teal2, name="micro", align="c")
    play = (10, 76, 80, 52)
    window_frame(img, *play, C.blue0, rims=(C.ink, C.grey5, C.white, C.ink))
    diag_stripes(img, play[0], play[1], play[2], play[3], C.ink1, period=8, width=4)
    tt(img, 7, 131, "$150", C.gold2, name="micro")
    tt(img, 92, 131, "NO. 18-WHL", C.teal1, name="micro", align="r")
    return img, play


def mini_diesel_dash():
    img = mini_base(C.blue0)
    box(img, 1, 1, 22, 30, C.teal1)
    vline(img, 4, 3, 10, C.ink); vline(img, 19, 3, 10, C.ink)
    vline(img, 5, 3, 10, C.grey5); vline(img, 18, 3, 10, C.grey5)
    rect(img, 6, 3, 12, 13, C.ink)
    rect(img, 7, 4, 10, 11, C.blue1)
    rect(img, 7, 5, 10, 3, C.teal2); px(img, 8, 5, C.teal3); px(img, 9, 5, C.teal3)
    rect(img, 9, 9, 6, 4, C.grey5); vline(img, 10, 9, 4, C.white); vline(img, 13, 9, 4, C.white)
    px(img, 7, 10, C.gold3); px(img, 16, 10, C.gold3)
    hline(img, 5, 14, 14, C.grey5)
    hline(img, 2, 9, 2, C.teal2); hline(img, 20, 11, 2, C.teal2)
    rect(img, 3, 18, 18, 11, C.ink)
    for r in range(2):
        for c in range(3):
            rect(img, 4 + c * 6, 19 + r * 5, 4, 4, C.ink1)
    return img


# ================================================================== 4. ROLLER GRILL RICHES (sunburst, hot dogs)

def hotdog(img, x, y, w, col, fly=False):
    rect(img, x, y, w, 5, C.ink)
    px(img, x, y, C.clear) if False else None
    rect(img, x + 1, y + 1, w - 2, 3, col)
    hline(img, x + 2, y + 1, w - 4, lighter(col))
    hline(img, x + 1, y + 3, w - 2, darker(col))
    for gx in range(x + 4, x + w - 2, 5):
        px(img, gx, y + 2, darker(col))


def card_roller_grill():
    img = base(C.orng1)
    cx, cy = 50, 60
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            a = math.degrees(math.atan2(y - cy, x - cx)) % 360
            if int(a // 12) % 2 == 0:
                px(img, x, y, C.orng2)
    box(img, 2, 2, 96, 136, C.gold2)
    box(img, 3, 3, 94, 134, C.ink)
    # grill machine: header sign + rollers
    gx, gy = 8, 6
    rect(img, gx, gy, 84, 37, C.ink)
    rect(img, gx + 1, gy + 1, 82, 13, C.red1)
    hline(img, gx + 1, gy + 1, 82, C.red2)
    hline(img, gx + 1, gy + 13, 82, C.red0)
    tt(img, 50, gy + 2, "ROLLER GRILL", C.gold3, sp=0, outline_c=C.red0, lo=C.gold2, align="c")
    rect(img, gx + 1, gy + 15, 82, 21, C.grey4)
    hline(img, gx + 1, gy + 15, 82, C.white)
    vline(img, gx + 1, gy + 15, 21, C.grey5)
    rect(img, gx + 4, gy + 17, 76, 17, C.ink1)
    for i in range(5):
        yy = gy + 18 + i * 3
        hline(img, gx + 5, yy, 74, C.ink3)
        hline(img, gx + 5, yy + 1, 74, C.grey4)
    hotdog(img, gx + 6, gy + 18, 20, C.red1)
    hotdog(img, gx + 30, gy + 19, 22, C.orng1)
    hotdog(img, gx + 56, gy + 18, 18, C.red1)
    hotdog(img, gx + 12, gy + 26, 22, C.wood1)
    hotdog(img, gx + 40, gy + 27, 20, C.red1)
    # the fly on the 2003 dog
    px(img, gx + 20, gy + 25, C.ink); px(img, gx + 19, gy + 24, C.white); px(img, gx + 21, gy + 24, C.white)
    # heat lamp glow strip
    dither(img, gx + 4, gy + 17, 76, 2, C.orng1, 0.5)
    # 2003 sticker
    rrect(img, gx + 62, gy + 29, 21, 9, C.ink, 1)
    rect(img, gx + 63, gy + 30, 19, 7, C.gold2)
    tt(img, gx + 73, gy + 31, "2003", C.red0, name="micro", align="c")
    # RICHES
    tt(img, 50, 46, "RICHES", C.gold3, k=2, sp=0, outline_c=C.ink, lo=C.gold2, shadow_c=C.orng0, align="c")
    for (sx, sy) in ((9, 47), (91, 66)):
        sparkle(img, sx, sy, C.white, C.gold3)
    play = (10, 74, 80, 52)
    window_frame(img, *play, C.ink1, rims=(C.ink, C.grey5, C.ink3, C.ink))
    for yy in range(play[1] + 2, play[1] + play[3], 4):
        hline(img, play[0], yy, play[2], C.ink2)
    rect(img, 20, 129, 60, 7, C.ink)
    tt(img, 50, 130, "+ OR - EACH ICON", C.gold3, name="micro", align="c")
    return img, play


def mini_roller_grill():
    img = mini_base(C.orng1)
    for y in range(1, MH - 1):
        for x in range(1, MW - 1):
            a = math.degrees(math.atan2(y - 9, x - 12)) % 360
            if int(a // 20) % 2 == 0:
                px(img, x, y, C.orng2)
    rect(img, 2, 3, 20, 13, C.ink)
    rect(img, 3, 4, 18, 3, C.red1); hline(img, 5, 5, 14, C.gold3)
    rect(img, 3, 7, 18, 8, C.grey4)
    rect(img, 4, 8, 16, 6, C.ink1)
    hline(img, 5, 9, 7, C.red1); hline(img, 5, 10, 7, C.red0)
    hline(img, 11, 12, 8, C.wood2); hline(img, 11, 13, 8, C.wood1)
    hline(img, 4, 18, 16, C.gold3); hline(img, 4, 19, 16, C.gold1)
    rect(img, 3, 21, 18, 9, C.ink)
    for c in range(3):
        rect(img, 4 + c * 6, 22, 4, 3, C.ink1); rect(img, 4 + c * 6, 26, 4, 3, C.ink1)
    return img


# ================================================================== 5. NEON ARCADE (cabinet)

def card_neon_arcade():
    img = base(C.ink1)
    dither(img, 1, 1, 98, 30, C.purp0, 0.5)
    for i in range(-7, 8):
        line(img, 50 + i * 3, 122, 50 + i * 14, 139, C.pink0)
    for yy in (124, 127, 131, 136):
        hline(img, 1, yy, 98, C.pink0)
    # cabinet
    rect(img, 5, 36, 90, 86, C.ink)
    rect(img, 6, 37, 88, 84, C.purp1)
    vline(img, 6, 37, 84, C.purp2)
    vline(img, 93, 37, 84, C.purp0)
    for yy in range(40, 120, 6):
        px(img, 7, yy, C.pink2); px(img, 92, yy + 3, C.teal2)
    # marquee
    rect(img, 3, 3, 94, 33, C.ink)
    rect(img, 4, 4, 92, 31, C.purp0)
    box(img, 5, 5, 90, 29, C.pink1)
    box(img, 6, 6, 88, 27, C.purp0)
    tt(img, 50, 7, "NEON", C.pink3, k=2, sp=2, outline_c=C.pink1, lo=C.pink2, align="c")
    tt(img, 50, 27, "A R C A D E", C.teal3, name="micro", outline_c=C.teal0, align="c")
    for (sx, sy) in ((12, 14), (88, 22), (15, 26), (84, 11)):
        sparkle(img, sx, sy, C.teal2, C.white, 1)
    play = (11, 41, 78, 78)
    window_frame(img, *play, C.ink, rims=(C.ink, C.teal1, C.ink))
    # dim attract-mode screen: skyline + scanlines
    for i, (bx, bw, bh) in enumerate(((11, 8, 14), (19, 6, 22), (25, 10, 10), (35, 7, 26), (42, 9, 16), (51, 6, 30),
                                      (57, 10, 12), (67, 7, 20), (74, 9, 15), (83, 6, 24))):
        rect(img, bx, play[1] + play[3] - bh, bw, bh, C.purp0)
        if i % 2 == 0:
            px(img, bx + 2, play[1] + play[3] - bh + 3, C.purp1)
    disc(img, 30, 54, 5, C.purp0)
    for yy in range(play[1], play[1] + play[3], 2):
        hline(img, play[0], yy, play[2], C.ink1) if False else None
    for yy in range(play[1] + 1, play[1] + play[3], 3):
        for xx in range(play[0], play[0] + play[2]):
            if get(img, xx, yy) == C.ink:
                px(img, xx, yy, C.ink1)
    # control panel (sits on top of the cabinet bottom)
    rect(img, 3, 121, 94, 12, C.ink)
    rect(img, 4, 122, 92, 10, C.purp0)
    hline(img, 4, 122, 92, C.purp2)
    vline(img, 18, 123, 5, C.grey5)
    disc(img, 18.5, 123, 2.6, C.red2)
    px(img, 17, 122, C.red3)
    ellipse(img, 18.5, 129, 4, 1.4, C.ink)
    for i, col in enumerate((C.pink2, C.teal2, C.gold2, C.lime2)):
        rect(img, 44 + i * 8, 125, 4, 4, C.ink)
        rect(img, 45 + i * 8, 125, 2, 2, col)
        hline(img, 45 + i * 8, 127, 2, darker(col))
    tt(img, 92, 124, "1UP", C.teal2, name="micro", align="r") if False else None
    tt(img, 50, 134, "INSERT COIN", C.teal2, name="micro", align="c")
    return img, play


def mini_neon_arcade():
    img = mini_base(C.ink1)
    rect(img, 2, 2, 20, 7, C.purp0)
    box(img, 2, 2, 20, 7, C.pink1)
    hline(img, 5, 4, 14, C.pink3); hline(img, 5, 5, 14, C.pink2)
    hline(img, 8, 7, 8, C.teal2)
    rect(img, 2, 9, 20, 16, C.purp1)
    rect(img, 4, 10, 16, 14, C.teal1)
    rect(img, 5, 11, 14, 12, C.ink)
    for r in range(3):
        for c in range(3):
            rect(img, 6 + c * 4, 12 + r * 4, 3, 3, C.purp0)
    rect(img, 2, 25, 20, 5, C.purp0)
    hline(img, 2, 25, 20, C.purp2)
    px(img, 6, 26, C.red2); px(img, 6, 27, C.grey5)
    px(img, 12, 27, C.pink2); px(img, 15, 27, C.teal2); px(img, 18, 27, C.gold2)
    return img


# ================================================================== 6. COYOTE VAULT (desert dusk, 3 safes)

COYOTE = [
    "............X..X..",
    "...........XXXXX..",
    "..........XXXXXXX.",
    "..........XXXXXXXX",
    ".........XXXXX....",
    ".....XXXXXXXXX....",
    "...XXXXXXXXXXX....",
    "..XXXXXXXXXXXX....",
    ".XXXXXXXXXXXX.....",
    "XXX.XXXXXXXXX.....",
    "XX..XX.XX..XX.....",
    "X...X..X....X.....",
    "....X..X....X.....",
]


def card_coyote_vault():
    img = base(C.purp0)
    bands = [(1, C.purp0), (22, C.purp1), (38, C.pink1), (50, C.orng1), (60, C.orng2)]
    for i, (yy, col) in enumerate(bands):
        rect(img, 1, yy, 98, 139 - yy, col)
        if i + 1 < len(bands):
            dither(img, 1, bands[i + 1][0] - 4, 98, 4, bands[i + 1][1], 0.5)
    for (sx, sy) in ((14, 30), (80, 24), (90, 34), (8, 40), (64, 30), (40, 26)):
        px(img, sx, sy, C.purp3)
    disc(img, 10, 30, 6, C.gold3)
    disc(img, 12, 28, 5, C.purp1)
    # mesas
    poly(img, [(1, 70), (5, 58), (32, 58), (38, 70)], C.purp0)
    poly(img, [(52, 70), (58, 56), (82, 56), (90, 70)], C.purp0)
    hline(img, 5, 58, 28, C.pink1); hline(img, 58, 56, 25, C.pink1)
    s = sprite(COYOTE, {"X": C.ink})
    blit(img, s, 61, 43)
    # saguaro
    rect(img, 22, 60, 4, 12, C.ink)
    rect(img, 18, 62, 3, 6, C.ink); rect(img, 18, 66, 6, 2, C.ink)
    rect(img, 27, 63, 3, 5, C.ink); rect(img, 25, 66, 5, 2, C.ink)
    rect(img, 1, 70, 98, 69, C.wood1)
    dither(img, 1, 70, 98, 3, C.orng0, 0.5)
    # ranch sign + big VAULT
    rect(img, 18, 4, 64, 15, C.ink)
    rect(img, 19, 5, 62, 13, C.wood2)
    hline(img, 19, 5, 62, C.wood3); hline(img, 19, 11, 62, C.wood1); hline(img, 19, 17, 62, C.wood0)
    vline(img, 22, 19, 4, C.ink); vline(img, 77, 19, 4, C.ink)
    tt(img, 50, 6, "COYOTE", C.paper0, sp=2, outline_c=C.wood0, align="c")
    tt(img, 50, 22, "VAULT", C.lime2, k=2, sp=1, outline_c=C.ink, lo=C.lime1, hi=C.lime3, shadow_c=C.purp0, align="c")
    # steel wall
    rect(img, 4, 76, 92, 46, C.ink)
    rect(img, 5, 77, 90, 44, C.grey4)
    hline(img, 5, 77, 90, C.grey5); hline(img, 5, 120, 90, C.ink3)
    vline(img, 5, 77, 44, C.grey5); vline(img, 94, 77, 44, C.ink3)
    for (rx, ry) in ((8, 80), (90, 80), (8, 117), (90, 117)):
        px(img, rx, ry, C.white); px(img, rx + 1, ry + 1, C.ink3)
    play = (10, 85, 80, 30)
    window_frame(img, *play, C.ink1, rims=(C.ink, C.ink3))
    dither(img, play[0], play[1], play[2], play[3], C.teal0, 0.25)
    tt(img, 50, 79, "CRACK 1 OF 3", C.ink2, name="micro", align="c")
    tt(img, 50, 125, "NO COYOTES WERE PAID", C.gold3, name="micro", align="c")
    tt(img, 50, 131, "$85,000", C.lime2, name="micro", align="c")
    return img, play


def mini_coyote_vault():
    img = mini_base(C.purp0)
    rect(img, 1, 6, 22, 3, C.purp1)
    rect(img, 1, 9, 22, 3, C.pink1)
    rect(img, 1, 12, 22, 3, C.orng1)
    poly(img, [(12, 14), (14, 9), (21, 9), (22, 14)], C.purp0)
    blit(img, sprite(["....X.X", "....XXX", "...XXXX", "XXXXXX.", "XXXXX..", "X.X.X..", ], {"X": C.ink}), 14, 3)
    disc(img, 5, 4, 2, C.gold3)
    rect(img, 1, 15, 22, 16, C.wood1)
    rect(img, 2, 17, 20, 9, C.ink)
    rect(img, 3, 18, 18, 7, C.grey4)
    for i in range(3):
        rect(img, 4 + i * 6, 19, 4, 5, C.ink1)
        px(img, 5 + i * 6, 21, C.lime2)
    hline(img, 6, 28, 12, C.gold3)
    return img


# ================================================================== 7. MIDNIGHT EXPRESS (railway ticket)

def card_midnight_express():
    img = base(C.paper0)
    # guilloche security print
    for yy in range(38, 138, 6):
        for xx in range(2, 98):
            y2 = yy + int(round(1.5 * math.sin(xx / 4.0 + yy * 0.7)))
            if 2 <= y2 < 138:
                px(img, xx, y2, C.paper1)
    # navy header
    rect(img, 1, 1, 98, 34, C.blue0)
    px(img, 1, 1, C.ink); px(img, 98, 1, C.ink)
    dither(img, 1, 30, 98, 5, C.blue1, 0.5)
    for (sx, sy) in ((40, 4), (66, 8), (50, 30), (8, 31), (60, 26)):
        px(img, sx, sy, C.blue3)
    # locomotive front, headlight blazing
    lx, ly = 76, 6
    poly(img, [(lx - 8, ly + 8), (lx + 9, ly + 6), (lx + 9, ly + 10)], C.gold1)
    dither(img, lx - 9, ly + 4, 9, 9, C.gold3, 0.25)
    rect(img, lx + 7, ly - 3, 6, 4, C.ink)
    rect(img, lx, ly, 20, 24, C.ink)
    rect(img, lx + 1, ly + 1, 18, 22, C.ink2)
    vline(img, lx + 1, ly + 1, 22, C.ink3)
    disc(img, lx + 10, ly + 7, 4.5, C.ink)
    disc(img, lx + 10, ly + 7, 3.4, C.gold3)
    px(img, lx + 9, ly + 5, C.white); px(img, lx + 8, ly + 6, C.white)
    rect(img, lx + 3, ly + 13, 14, 3, C.blue1); hline(img, lx + 3, ly + 13, 14, C.blue2)
    poly(img, [(lx - 1, ly + 25), (lx + 20, ly + 25), (lx + 16, ly + 19), (lx + 3, ly + 19)], C.red1)
    for i in range(4):
        vline(img, lx + 5 + i * 3, ly + 20, 5, C.red0)
    hline(img, lx - 1, ly + 25, 22, C.ink)
    tt(img, 6, 5, "MIDNIGHT", C.white, sp=0, outline_c=C.ink, lo=C.grey5, align="l")
    tt(img, 6, 18, "EXPRESS", C.blue3, sp=1, outline_c=C.ink, lo=C.blue2, align="l")
    # perforation + punched notches
    for xx in range(4, 96, 3):
        px(img, xx, 37, C.blue1)
    for nx in (1, 98):
        disc(img, nx + 0.5, 37.5, 2.6, C.ink)
        disc(img, nx + 0.5, 37.5, 1.6, C.ink1)
    tt(img, 50, 40, "ADMIT ONE  -  NO REFUNDS", C.blue1, name="micro", align="c")
    play = (11, 49, 78, 78)
    window_frame(img, *play, C.blue0, rims=(C.ink, C.blue2, C.paper0, C.blue1))
    for yy in range(play[1], play[1] + play[3]):
        for xx in range(play[0], play[0] + play[2]):
            if (xx - play[0]) % 8 == 3 and (yy - play[1]) % 8 == 3:
                px(img, xx, yy, C.blue1)
    rect(img, 2, 128, 96, 10, C.paper0)
    tt(img, 8, 129, "CAR 9 SEAT 66", C.blue1, name="micro")
    barcode(img, 58, 130, 20, 5, C.blue0, seed=21)
    disc(img, 88.5, 132.5, 3, C.ink)
    disc(img, 88.5, 132.5, 2, C.ink1)
    tt(img, 50, 33, "", C.ink)
    return img, play


def mini_midnight_express():
    img = mini_base(C.paper0)
    rect(img, 1, 1, 22, 8, C.blue0)
    hline(img, 3, 3, 9, C.white); hline(img, 3, 5, 7, C.blue3)
    rect(img, 15, 2, 6, 7, C.ink2); disc(img, 18, 4, 1.6, C.gold3); hline(img, 15, 8, 6, C.red1)
    for x in range(2, 22, 2):
        px(img, x, 10, C.blue1)
    rect(img, 3, 12, 18, 17, C.ink)
    rect(img, 4, 13, 16, 15, C.blue0)
    for r in range(3):
        for c in range(3):
            rect(img, 5 + c * 5, 14 + r * 5, 4, 4, C.blue1)
    return img


# ================================================================== 8. TORNADO ALLEY (storm)

COW = [
    "..XX..............",
    ".XWWX.XX..........",
    ".XWWXXBBXXXXXXXX..",
    "XKWWWBBWWWWBBBWWX.",
    "XWWWWWWWWWWBBBWWWX",
    ".XPPXWBBWWWWWWWWWX",
    ".XPPXBBBWWWWBBWWX.",
    "..XX.XWWWWWWBBWX..",
    ".....XXXXXXXXXXX..",
    ".....XW.XW..XW.XW.",
    ".....X..X...X..X..",
]


def card_tornado_alley():
    img = base(C.felt1)
    rect(img, 1, 1, 98, 138, C.felt2)
    dither(img, 1, 1, 98, 22, C.felt1, 0.75)
    dither(img, 1, 23, 98, 16, C.felt1, 0.25)
    dither(img, 1, 52, 98, 26, C.felt3, 0.25)
    for (cx, cy, r) in ((8, 24, 9), (24, 21, 10), (42, 25, 9), (60, 20, 11), (80, 24, 10), (96, 21, 8)):
        disc(img, cx, cy, r, C.ink2)
    for (cx, cy, r) in ((8, 22, 7), (24, 19, 8), (42, 23, 7), (60, 18, 9), (80, 22, 8)):
        disc(img, cx - 1, cy - 2, r - 3, C.ink3)
    rect(img, 1, 1, 98, 12, C.felt0) if False else None
    # funnel
    for yy in range(30, 78):
        t = (yy - 30) / 48.0
        cx = 52 + int(5 * math.sin(yy / 5.0)) - int(t * 10)
        half = int(17 * (1 - t) ** 1.4) + 2
        hline(img, cx - half, yy, half * 2, C.grey4)
        if yy % 4 == 0:
            hline(img, cx - half + 1, yy, half, C.grey5)
        if yy % 4 == 2:
            hline(img, cx + 1, yy, half - 2, C.ink3)
        px(img, cx - half - 1, yy, C.ink); px(img, cx + half, yy, C.ink)
    # debris swirl
    s = sprite(COW, {"X": C.ink, "W": C.white, "B": C.ink1, "K": C.ink, "P": C.pink2})
    blit(img, s.rotate(15, expand=True, resample=Image.NEAREST), 72, 34)
    px(img, 76, 38, C.pink2) if False else None
    rect(img, 12, 50, 9, 7, C.ink); rect(img, 13, 51, 7, 5, C.red1); line(img, 13, 51, 19, 55, C.white); line(img, 13, 55, 19, 51, C.white)
    rect(img, 84, 64, 5, 3, C.ink); rect(img, 85, 65, 3, 1, C.red1)
    px(img, 28, 66, C.wood2); px(img, 29, 65, C.wood2); px(img, 70, 30, C.wood2)
    # bolt
    bolt = [(30, 28), (25, 39), (30, 39), (23, 52), (35, 35), (30, 35), (35, 28)]
    poly(img, [(x + 1, y) for x, y in bolt], C.ink)
    poly(img, bolt, C.lime3)
    line(img, 30, 28, 25, 39, C.white)
    tt(img, 50, 4, "TORNADO", C.lime2, sp=2, outline_c=C.ink, lo=C.lime1, align="c")
    tt(img, 50, 55, "ALLEY", C.lime3, k=2, sp=1, outline_c=C.ink, lo=C.lime2, shadow_c=C.felt0, align="c")
    rect(img, 1, 79, 98, 59, C.ink)
    hline(img, 1, 79, 98, C.lime1)
    play = (2, 81, 96, 50)
    rect(img, *play, C.felt0)
    diag_stripes(img, *play, C.felt1, period=10, width=5)
    tt(img, 50, 133, "DODGE TWISTERS   $6,500,000", C.lime2, name="micro", align="c")
    return img, play


def mini_tornado_alley():
    img = mini_base(C.felt2)
    rect(img, 1, 1, 22, 5, C.ink2)
    hline(img, 2, 3, 6, C.ink3); hline(img, 12, 2, 7, C.ink3)
    for yy in range(5, 16):
        t = (yy - 5) / 11.0
        half = int(6 * (1 - t)) + 1
        cx = 13 + (1 if yy % 4 < 2 else 0)
        hline(img, cx - half, yy, half * 2, C.grey4)
        px(img, cx - half - 1, yy, C.ink); px(img, cx + half, yy, C.ink)
    poly(img, [(5, 5), (3, 9), (5, 9), (3, 13), (7, 8), (5, 8), (6, 5)], C.lime3)
    rect(img, 18, 7, 3, 2, C.white); px(img, 18, 7, C.ink)
    rect(img, 1, 17, 22, 14, C.ink)
    hline(img, 1, 17, 22, C.lime1)
    for r in range(2):
        for c in range(4):
            rect(img, 2 + c * 5, 19 + r * 5, 4, 4, C.felt1)
    return img


# ================================================================== 9. HIGHWAY HEIST (blueprint)

def card_highway_heist():
    img = base(C.red0)
    rect(img, 3, 3, 94, 77, C.ink)
    rect(img, 4, 4, 92, 75, C.blue1)
    for xx in range(4, 96, 6):
        vline(img, xx, 4, 75, C.blue2 if (xx - 4) % 18 == 0 else C.blue0)
    for yy in range(4, 78, 6):
        hline(img, 4, yy, 92, C.blue2 if (yy - 4) % 18 == 0 else C.blue0)
    tt(img, 50, 6, "HIGHWAY", C.white, sp=2, outline_c=C.blue0, align="c")
    tt(img, 50, 18, "HEIST", C.red2, k=2, sp=1, outline_c=C.ink, lo=C.red1, hi=C.red3, align="c")
    # armored truck elevation in white line
    T = C.white
    tx, ty = 12, 47
    box(img, tx, ty, 46, 20, T)
    box(img, tx + 46, ty + 7, 14, 13, T)
    line(img, tx + 46, ty + 7, tx + 50, ty + 1, T); line(img, tx + 50, ty + 1, tx + 56, ty + 1, T); line(img, tx + 56, ty + 1, tx + 60, ty + 7, T)
    box(img, tx + 49, ty + 3, 7, 5, C.blue3)
    for wx in (tx + 9, tx + 35, tx + 53):
        ring(img, wx, ty + 21, 4.5, T)
        px(img, wx, ty + 21, T)
    box(img, tx + 16, ty + 4, 12, 12, T)
    ring(img, tx + 22, ty + 10, 3.6, T)
    px(img, tx + 22, ty + 10, T)
    hline(img, tx, ty - 3, 61, C.blue3); vline(img, tx, ty - 5, 5, C.blue3); vline(img, tx + 60, ty - 5, 5, C.blue3)
    # red marker route to the vault door
    line(img, 88, 52, 82, 57, C.red2); line(img, 82, 57, 40, 57, C.red2)
    px(img, 41, 56, C.red2); px(img, 41, 58, C.red2); px(img, 42, 55, C.red2); px(img, 42, 59, C.red2)
    ring(img, tx + 22, ty + 10, 6, C.red2)
    tt(img, 89, 45, "X", C.red2, name="micro", align="c")
    tt(img, 7, 73, "PLAN B: ALSO PLAN A", C.blue3, name="micro")
    # TOP SECRET stamp (blocky, slightly worn)
    box(img, 70, 62, 25, 9, C.red2)
    tt(img, 83, 64, "SECRET", C.red2, name="micro", align="c")
    px(img, 73, 62, C.blue1); px(img, 90, 70, C.blue1); px(img, 94, 65, C.blue1)
    hline(img, 1, 80, 98, C.red2)
    play = (2, 82, 96, 50)
    rect(img, 1, 81, 98, 52, C.ink)
    rect(img, *play, C.blue0)
    for xx in range(2, 98, 4):
        vline(img, xx, 82, 50, C.ink1)
    hline(img, 1, 132, 98, C.red2)
    tt(img, 50, 134, "LOOT RESPONSIBLY  $55M", C.red3, name="micro", align="c")
    return img, play


def mini_highway_heist():
    img = mini_base(C.red0)
    rect(img, 2, 2, 20, 14, C.blue1)
    for xx in range(2, 22, 3):
        vline(img, xx, 2, 14, C.blue0)
    for yy in range(2, 16, 3):
        hline(img, 2, yy, 20, C.blue0)
    hline(img, 4, 3, 16, C.white)
    box(img, 3, 7, 11, 6, C.white); box(img, 13, 9, 6, 4, C.white)
    px(img, 6, 13, C.white); px(img, 16, 13, C.white)
    rect(img, 6, 9, 4, 1, C.red2)
    hline(img, 1, 17, 22, C.red2)
    rect(img, 1, 18, 22, 12, C.ink)
    for r in range(2):
        for c in range(4):
            rect(img, 2 + c * 5, 19 + r * 5, 4, 4, C.blue0)
    return img


# ================================================================== 10. GOLDEN RIG (gold semi)

def card_golden_rig():
    img = base(C.gold1)
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            a = math.degrees(math.atan2(y - 36, x - 50)) % 360
            if int(a // 10) % 2 == 0 and (x + y) % 2 == 0:
                px(img, x, y, C.gold2)
    box(img, 2, 2, 96, 136, C.gold3)
    box(img, 3, 3, 94, 134, C.gold0)
    box(img, 5, 5, 90, 130, C.gold0)
    for (cx, cy) in ((5, 5), (94, 5), (5, 134), (94, 134)):
        disc(img, cx + 0.5, cy + 0.5, 2.6, C.ink); disc(img, cx + 0.5, cy + 0.5, 1.6, C.gold3); px(img, cx, cy, C.white)
    tt(img, 50, 6, "GOLDEN", C.gold3, k=2, sp=0, outline_c=C.gold0, lo=C.gold2, shadow_c=C.ink, align="c")
    # gold semi
    sx, sy = 8, 32
    rect(img, sx, sy, 54, 14, C.ink)
    rect(img, sx + 1, sy + 1, 52, 12, C.gold2)
    hline(img, sx + 1, sy + 1, 52, C.gold3)
    hline(img, sx + 1, sy + 12, 52, C.gold1)
    vline(img, sx + 1, sy + 1, 12, C.gold3)
    tt(img, sx + 27, sy + 2, "RIG", C.gold0, sp=1, align="c")
    for xx in (sx + 7, sx + 46):
        sparkle(img, xx, sy + 6, C.white, C.white, 1)
    cx0 = sx + 56
    poly(img, [(cx0, sy - 2), (cx0 + 12, sy - 2), (cx0 + 21, sy + 6), (cx0 + 22, sy + 15), (cx0, sy + 15)], C.ink)
    poly(img, [(cx0 + 1, sy - 1), (cx0 + 11, sy - 1), (cx0 + 20, sy + 7), (cx0 + 21, sy + 14), (cx0 + 1, sy + 14)], C.gold2)
    poly(img, [(cx0 + 10, sy + 1), (cx0 + 12, sy + 1), (cx0 + 17, sy + 6), (cx0 + 10, sy + 6)], C.teal2)
    px(img, cx0 + 11, sy + 2, C.white); px(img, cx0 + 12, sy + 3, C.teal3)
    vline(img, cx0 + 1, sy - 1, 15, C.gold3)
    hline(img, cx0 + 1, sy + 9, 20, C.gold1)
    vline(img, cx0 + 2, sy - 5, 4, C.ink); vline(img, cx0 + 3, sy - 5, 4, C.white); vline(img, cx0 + 4, sy - 5, 4, C.ink)
    hline(img, cx0 + 2, sy - 6, 3, C.ink)
    px(img, cx0 + 20, sy + 11, C.gold3); px(img, cx0 + 21, sy + 11, C.white)
    rect(img, sx, sy + 14, 80, 2, C.ink)
    for wx in (sx + 6, sx + 13, sx + 44, sx + 64, sx + 73):
        disc(img, wx + 0.5, sy + 17, 3.3, C.ink)
        disc(img, wx + 0.5, sy + 17, 1.5, C.gold3)
        px(img, wx, sy + 16, C.white)
    for (spx, spy) in ((12, 29), (91, 31), (6, 47)):
        sparkle(img, spx, spy, C.white, C.white)
    play = (11, 56, 78, 78)
    window_frame(img, *play, C.wood0, rims=(C.ink, C.gold3, C.gold1))
    for yy in range(play[1], play[1] + play[3]):
        for xx in range(play[0], play[0] + play[2]):
            rx, ry = (xx - play[0]) % 6, (yy - play[1]) % 6
            if ((xx - play[0]) // 6 + (yy - play[1]) // 6) % 2 == 0:
                if (rx, ry) in ((1, 1), (2, 2), (3, 3)):
                    px(img, xx, yy, C.gold0)
            else:
                if (rx, ry) in ((3, 1), (2, 2), (1, 3)):
                    px(img, xx, yy, C.gold0)
    return img, play


def mini_golden_rig():
    img = mini_base(C.gold1)
    box(img, 1, 1, 22, 30, C.gold3)
    hline(img, 4, 3, 16, C.gold3); hline(img, 4, 4, 16, C.gold2)
    rect(img, 2, 6, 13, 7, C.ink); rect(img, 3, 7, 11, 5, C.gold2); hline(img, 3, 7, 11, C.gold3)
    poly(img, [(15, 6), (18, 6), (21, 9), (21, 12), (15, 12)], C.ink)
    rect(img, 16, 7, 3, 5, C.gold2); px(img, 18, 8, C.teal2); px(img, 19, 9, C.teal2)
    hline(img, 2, 13, 20, C.ink)
    for wx in (4, 11, 18):
        rect(img, wx, 13, 2, 2, C.ink)
    rect(img, 3, 16, 18, 14, C.ink)
    for r in range(3):
        for c in range(3):
            rect(img, 4 + c * 6, 17 + r * 4, 4, 3, C.wood0)
    sparkle(img, 20, 3, C.white, r=1)
    return img


# ================================================================== 11. SYNDICATE BLACK (VIP black foil)

def card_syndicate_black():
    img = base(C.ink)
    for a in range(196, 345, 8):
        for rr in range(34, 100):
            x = 50 + rr * math.cos(math.radians(a)); y = 82 + rr * math.sin(math.radians(a))
            if 6 <= x <= 93 and 6 <= y <= 80:
                px(img, int(x), int(y), C.ink1)
    box(img, 3, 3, 94, 134, C.purp1)
    box(img, 5, 5, 90, 130, C.purp0)
    for (cx, cy, dx, dy) in ((3, 3, 1, 1), (96, 3, -1, 1), (3, 136, 1, -1), (96, 136, -1, -1)):
        for i in range(7):
            px(img, cx + dx * i, cy + dy * (7 - i), C.purp2)
        px(img, cx + dx * 2, cy + dy * 2, C.purp3)
    tt(img, 50, 9, "SYNDICATE", C.purp3, sp=2, outline_c=C.ink, lo=C.purp2, shadow_c=C.purp0, align="c")
    # the fedora man in shadow, eyes lit
    poly(img, [(24, 80), (34, 60), (66, 60), (76, 80)], C.ink1)
    line(img, 34, 60, 24, 80, C.ink2)
    line(img, 66, 60, 76, 80, C.purp0)
    line(img, 65, 60, 75, 80, C.purp1)
    disc(img, 50, 50, 10, C.ink1)
    ellipse(img, 50, 41, 21, 3.4, C.ink2)
    rect(img, 39, 28, 22, 12, C.ink2)
    hline(img, 40, 27, 20, C.ink2)
    px(img, 50, 27, C.ink1); px(img, 49, 28, C.ink1); px(img, 51, 28, C.ink1)
    hline(img, 39, 36, 22, C.purp1); hline(img, 39, 37, 22, C.purp0)
    hline(img, 30, 40, 40, C.ink3)
    vline(img, 39, 29, 7, C.ink3)
    for ex in (45, 54):
        px(img, ex, 49, C.purp3); px(img, ex + 1, 49, C.purp2)
    poly(img, [(48, 61), (52, 61), (53, 74), (50, 77), (47, 74)], C.purp1)
    px(img, 49, 62, C.purp2); hline(img, 48, 61, 5, C.purp2)
    # lapel rose
    px(img, 39, 65, C.red2); px(img, 40, 65, C.red1); px(img, 39, 66, C.red1)
    tt(img, 50, 79, "B  L  A  C  K", C.purp2, name="micro", align="c")
    play = (10, 88, 80, 30)
    window_frame(img, *play, C.ink1, rims=(C.purp1, C.ink, C.purp0))
    dither(img, *play, C.purp0, 0.125)
    tt(img, 8, 121, "CLAIMS", C.ink3, name="micro")
    rect(img, 33, 122, 22, 3, C.ink2)
    tt(img, 59, 121, "NO", C.ink3, name="micro")
    rect(img, 69, 122, 23, 3, C.ink2)
    tt(img, 50, 127, "MEMBERS ONLY  NO.0000", C.purp1, name="micro", align="c")
    return img, play


def mini_syndicate_black():
    img = mini_base(C.ink)
    box(img, 1, 1, 22, 30, C.purp1)
    hline(img, 5, 3, 14, C.purp3)
    rect(img, 8, 6, 8, 4, C.ink2); hline(img, 5, 10, 14, C.ink3); hline(img, 8, 9, 8, C.purp1)
    rect(img, 9, 11, 6, 4, C.ink1); px(img, 10, 12, C.purp3); px(img, 13, 12, C.purp3)
    poly(img, [(6, 19), (8, 15), (16, 15), (18, 19)], C.ink1)
    px(img, 12, 16, C.purp1); px(img, 12, 17, C.purp1)
    rect(img, 3, 21, 18, 7, C.purp1)
    rect(img, 4, 22, 16, 5, C.ink1)
    for i in range(3):
        rect(img, 5 + i * 5, 23, 4, 3, C.purp0)
    return img


# ================================================================== 12. ROUTE 66 CROWN JEWEL (mythic)

def crown(img, x, y):
    """Gold crown 57 wide x 27 tall, top-left at (x,y)."""
    pts = [(x, y + 8), (x + 10, y + 16), (x + 17, y + 2), (x + 28, y + 13), (x + 39, y + 2), (x + 46, y + 16), (x + 56, y + 8),
           (x + 51, y + 26), (x + 5, y + 26)]
    t = canvas(W, H)
    poly(t, pts, C.gold2)
    outline(t, C.ink)
    blit(img, t, 0, 0)
    poly(img, [(x + 39, y + 2), (x + 46, y + 16), (x + 56, y + 8), (x + 51, y + 26), (x + 44, y + 26)], C.gold1)
    line(img, x + 1, y + 9, x + 10, y + 16, C.gold3)
    line(img, x + 17, y + 3, x + 11, y + 15, C.gold3)
    line(img, x + 28, y + 14, x + 21, y + 7, C.gold3)
    rect(img, x + 5, y + 19, 47, 7, C.gold1)
    hline(img, x + 5, y + 19, 47, C.gold3)
    hline(img, x + 5, y + 25, 47, C.gold0)
    for (jx, col) in ((x + 13, C.red2), (x + 28, C.teal2), (x + 43, C.pink2)):
        disc(img, jx + 0.5, y + 22.5, 2.8, C.ink)
        disc(img, jx + 0.5, y + 22.5, 1.9, col)
        px(img, jx, y + 21, C.white)
    for (bx, by) in ((x, y + 8), (x + 17, y + 2), (x + 39, y + 2), (x + 56, y + 8)):
        disc(img, bx + 0.5, by - 0.5, 2.4, C.ink)
        disc(img, bx + 0.5, by - 0.5, 1.4, C.gold3)
        px(img, bx, by - 1, C.white)


def shield66(img, cx, y):
    """Route-shield badge (generic US-highway shape), 15 wide x 15 tall."""
    t = canvas(W, H)
    pts = [(cx - 7, y + 1), (cx - 4, y), (cx, y + 2), (cx + 4, y), (cx + 7, y + 1), (cx + 7, y + 8), (cx, y + 14), (cx - 7, y + 8)]
    poly(t, pts, C.white)
    outline(t, C.ink)
    blit(img, t, 0, 0)
    tt(img, cx + 1, y + 4, "66", C.ink, name="micro", align="c")


def card_crown_jewel():
    img = base(C.purp0)
    bands = [(1, C.purp0), (22, C.pink0), (40, C.pink1)]
    for i, (yy, col) in enumerate(bands):
        rect(img, 1, yy, 98, 138 - yy, col)
        if i + 1 < len(bands):
            dither(img, 1, bands[i + 1][0] - 6, 98, 6, bands[i + 1][1], 0.5)
    import random
    rng = random.Random(66)
    for _ in range(22):
        sx, sy = rng.randrange(7, 93), rng.randrange(7, 30)
        px(img, sx, sy, C.pink3 if rng.random() < 0.5 else C.purp3)
    # halo rays
    for a in range(195, 346, 15):
        for rr in range(31, 38):
            px(img, int(50 + rr * math.cos(math.radians(a))), int(30 + rr * math.sin(math.radians(a))), C.gold2)
    crown(img, 21, 3)
    shield66(img, 50, 9)
    # gold leaf frame with gem studs
    box(img, 1, 1, 98, 138, C.gold2)
    box(img, 2, 2, 96, 136, C.gold3)
    box(img, 3, 3, 94, 134, C.gold1)
    box(img, 4, 4, 92, 132, C.ink)
    for (gx, gy) in ((3, 3), (96, 3), (3, 136), (96, 136)):
        disc(img, gx + 0.5, gy + 0.5, 3.2, C.ink); disc(img, gx + 0.5, gy + 0.5, 2.2, C.pink2); px(img, gx, gy, C.white)
    for (sx, sy) in ((11, 12), (89, 14), (14, 30), (86, 31), (50, 33)):
        sparkle(img, sx, sy, C.gold3, C.white)
    tt(img, 50, 33, "CROWN JEWEL", C.gold3, sp=1, outline_c=C.ink, lo=C.gold2, shadow_c=C.pink0, align="c")
    play = (11, 50, 78, 78)
    window_frame(img, *play, C.purp0, rims=(C.ink, C.gold3, C.gold1, C.ink))
    for yy in range(play[1], play[1] + play[3]):
        for xx in range(play[0], play[0] + play[2]):
            if (xx * 7 + yy * 13) % 61 == 0:
                px(img, xx, yy, C.purp1)
            if (xx * 11 + yy * 5) % 173 == 0:
                px(img, xx, yy, C.purp2)
    for (sx, sy) in ((8, 64), (92, 100), (8, 118), (92, 56)):
        sparkle(img, sx, sy, C.gold3, C.white, 1)
    rect(img, 18, 131, 64, 6, C.ink)
    tt(img, 50, 132, "1 IN 1,000,000,000", C.gold3, name="micro", align="c")
    return img, play


def mini_crown_jewel():
    img = mini_base(C.purp0)
    rect(img, 1, 7, 22, 6, C.pink0)
    box(img, 1, 1, 22, 30, C.gold2)
    poly(img, [(5, 4), (8, 8), (12, 3), (16, 8), (19, 4), (18, 11), (6, 11)], C.gold2)
    line(img, 5, 4, 6, 10, C.gold3)
    hline(img, 6, 10, 13, C.gold1)
    px(img, 12, 9, C.teal2); px(img, 8, 9, C.red2); px(img, 16, 9, C.pink2)
    px(img, 5, 4, C.gold3); px(img, 12, 3, C.white); px(img, 19, 4, C.gold3)
    sparkle(img, 3, 3, C.white, r=1) if False else None
    px(img, 21, 6, C.white); px(img, 3, 9, C.gold3)
    rect(img, 3, 14, 18, 16, C.gold3)
    rect(img, 4, 15, 16, 14, C.purp0)
    for r in range(3):
        for c in range(3):
            rect(img, 5 + c * 5, 16 + r * 4, 4, 3, C.purp1)
    return img


# ================================================================== CARD BACK

def card_back():
    img = base(C.blue0)
    for y in range(8, 134, 8):
        for x in range(8 + (4 if (y // 8) % 2 else 0), 94, 8):
            px(img, x, y, C.blue1)
    box(img, 3, 3, 94, 134, C.gold1)
    box(img, 5, 5, 90, 130, C.gold1)
    for (cx, cy) in ((5, 5), (94, 5), (5, 134), (94, 134)):
        disc(img, cx + 0.5, cy + 0.5, 2.4, C.gold1); px(img, cx, cy, C.gold3)
    tt(img, 50, 9, "PLAY RESPONSIBLY-ISH", C.blue2, name="micro", align="c")
    # badge
    bcx, bcy = 50, 52
    ellipse(img, bcx, bcy, 30, 34, C.ink)
    ellipse(img, bcx, bcy, 29, 33, C.gold2)
    ellipse(img, bcx, bcy, 27, 31, C.paper0)
    ellipse(img, bcx, bcy, 25, 29, C.ink)
    ellipse(img, bcx, bcy, 24, 28, C.ink1)
    dither_mask(img, lambda x, y: y > 64 and get(img, x, y) == C.ink1, C.blue0, lambda x, y: 0.5)
    # desert horizon inside badge
    for x in range(26, 75):
        if get(img, x, 66) == C.ink1 or get(img, x, 66) == C.blue0:
            px(img, x, 66, C.blue1)
    disc(img, 50, 32, 7, C.gold3); disc(img, 54, 29, 6, C.ink1)
    for (sx, sy) in ((36, 30), (64, 38), (63, 25)):
        sparkle(img, sx, sy, C.gold2, C.white, 1)
    # gas pump
    rect(img, 42, 42, 15, 25, C.ink)
    rect(img, 43, 43, 13, 23, C.red1)
    vline(img, 43, 43, 23, C.red2)
    vline(img, 55, 43, 23, C.red0)
    rect(img, 45, 46, 9, 7, C.ink); rect(img, 46, 47, 7, 5, C.lime2)
    tt(img, 50, 47, "66", C.lime0, name="micro", align="c")
    rect(img, 45, 56, 9, 7, C.red0); hline(img, 45, 56, 9, C.ink)
    rect(img, 40, 66, 19, 3, C.ink)
    vline(img, 57, 47, 2, C.ink); hline(img, 57, 46, 4, C.ink); vline(img, 60, 46, 14, C.ink); rect(img, 59, 59, 3, 4, C.grey5)
    tt(img, 50, 86, "SAL'S", C.gold3, k=2, sp=1, outline_c=C.ink, lo=C.gold2, shadow_c=C.ink, align="c")
    tt(img, 50, 110, "MIDNIGHT FUEL & MART", C.paper0, name="micro", align="c")
    rect(img, 13, 116, 74, 11, C.ink)
    rect(img, 14, 117, 72, 9, C.red1)
    hline(img, 14, 117, 72, C.red2)
    hline(img, 14, 125, 72, C.red0)
    tt(img, 50, 119, "INSTANT LOTTERY", C.gold3, name="micro", align="c")
    tt(img, 50, 128, "NOT VALID IN NEVADA", C.blue2, name="micro", align="c")
    return img


def mini_back():
    img = mini_base(C.blue0)
    box(img, 1, 1, 22, 30, C.gold1)
    ellipse(img, 12, 14, 8.5, 11, C.gold2)
    ellipse(img, 12, 14, 7.5, 10, C.ink1)
    disc(img, 12, 7, 2, C.gold3); px(img, 13, 6, C.ink1)
    rect(img, 9, 10, 6, 9, C.red1); rect(img, 10, 11, 4, 2, C.lime2); vline(img, 15, 11, 5, C.ink)
    hline(img, 8, 19, 8, C.ink)
    rect(img, 4, 26, 16, 3, C.red1); hline(img, 6, 27, 12, C.gold3)
    return img


# ================================================================== run

CARDS = [
    ("lucky_penny", card_lucky_penny, mini_lucky_penny),
    ("roadside_diner", card_roadside_diner, mini_roadside_diner),
    ("diesel_dash", card_diesel_dash, mini_diesel_dash),
    ("roller_grill", card_roller_grill, mini_roller_grill),
    ("neon_arcade", card_neon_arcade, mini_neon_arcade),
    ("coyote_vault", card_coyote_vault, mini_coyote_vault),
    ("midnight_express", card_midnight_express, mini_midnight_express),
    ("tornado_alley", card_tornado_alley, mini_tornado_alley),
    ("highway_heist", card_highway_heist, mini_highway_heist),
    ("golden_rig", card_golden_rig, mini_golden_rig),
    ("syndicate_black", card_syndicate_black, mini_syndicate_black),
    ("crown_jewel", card_crown_jewel, mini_crown_jewel),
]

GRID = {3: (3, 1), 5: (3, 2), 6: (3, 2), 7: (3, 3), 9: (3, 3), 8: (4, 2)}
SPOTS = {"lucky_penny": 3, "roadside_diner": 5, "diesel_dash": 6, "roller_grill": 6, "neon_arcade": 7,
         "coyote_vault": 3, "midnight_express": 9, "tornado_alley": 8, "highway_heist": 8, "golden_rig": 9,
         "syndicate_black": 3, "crown_jewel": 9}


def mock(img, play, n, gap=3):
    """Preview-only: dark navy spot cells laid into the play window."""
    m = img.copy()
    cols, rows = GRID[n]
    x, y, w, h = play
    cell = min((w - (cols - 1) * gap) // cols, (h - (rows - 1) * gap) // rows)
    gw, gh = cols * cell + (cols - 1) * gap, rows * cell + (rows - 1) * gap
    ox, oy = x + (w - gw) // 2, y + (h - gh) // 2
    for r in range(rows):
        for c in range(cols):
            cx, cy = ox + c * (cell + gap), oy + r * (cell + gap)
            rect(m, cx, cy, cell, cell, C.ink)
            rect(m, cx + 1, cy + 1, cell - 2, cell - 2, C.blue0)
            hline(m, cx + 1, cy + 1, cell - 2, C.blue1)
    return m, cell


def sheet(images, path, cols=6, k=3, pad=8, bg=C.felt2):
    rows = (len(images) + cols - 1) // cols
    cw = max(i.width for i in images) * k + pad * 2
    ch = max(i.height for i in images) * k + pad * 2
    s = Image.new("RGBA", (cols * cw, rows * ch), bg)
    for i, im in enumerate(images):
        r, c = divmod(i, cols)
        sc = scale(im, k)
        s.alpha_composite(sc, (c * cw + (cw - sc.width) // 2, r * ch + (ch - sc.height) // 2))
    s.save(path)
    return path


if __name__ == "__main__":
    fulls, mocks, minis = [], [], []
    for cid, fn, mfn in CARDS:
        img, play = fn()
        assert img.size == (W, H), cid
        save(img, f"card_{cid}", play)
        fulls.append(img)
        mk, cell = mock(img, play, SPOTS[cid])
        mocks.append(mk)
        mi = mfn()
        assert mi.size == (MW, MH), cid
        save(mi, f"cardmini_{cid}")
        minis.append(mi)
        print(f"card_{cid}: play={list(play)} cell~{cell}")
    back = card_back(); save(back, "cardback")
    mb = mini_back(); save(mb, "cardmini_back")
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    sheet(fulls[:6] + [back], os.path.join(PREVIEW_DIR, "sheet_cards_a.png"), cols=7, k=3)
    sheet(fulls[6:], os.path.join(PREVIEW_DIR, "sheet_cards_b.png"), cols=6, k=3)
    sheet(mocks, os.path.join(PREVIEW_DIR, "sheet_cards_mock.png"), cols=6, k=2)
    sheet(minis + [mb], os.path.join(PREVIEW_DIR, "sheet_cards_mini.png"), cols=13, k=4)
    # in-context: minis at 1x on the felt, shown at 3x
    ctx = canvas(13 * 30 + 10, 44, C.felt2)
    for i, m in enumerate(minis + [mb]):
        blit(ctx, m, 6 + i * 30, 6)
    scale(ctx, 3).save(os.path.join(PREVIEW_DIR, "sheet_cards_mini_ctx.png"))

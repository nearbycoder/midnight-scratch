#!/usr/bin/env python3
"""Exporter: game pixel art -> docs/assets/img (nearest-neighbour integer upscales, PNG only)."""
import os, shutil, sys, glob
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tools", "pixel"))
from pixlib import *  # noqa

ART = os.path.join(ROOT, "MidnightScratch", "Assets", "Resources", "Art")
OUT = os.path.join(ROOT, "docs", "assets", "img")
FONTS_OUT = os.path.join(ROOT, "docs", "assets", "fonts")
SHOTS_SRC = os.environ.get("SHOTS_SRC", "")  # dir of in-engine showcase captures; empty = skip
SHOTS_OUT = os.path.join(ROOT, "docs", "assets", "screenshots")
os.makedirs(OUT, exist_ok=True)
os.makedirs(FONTS_OUT, exist_ok=True)
os.makedirs(SHOTS_OUT, exist_ok=True)


def load(k):
    return Image.open(os.path.join(ART, k + ".png")).convert("RGBA")


def save(img, name, k):
    scale(img, k).save(os.path.join(OUT, f"{name}@{k}x.png"), optimize=True)


# --- hero: title scene with the logo set into the billboard (as in-game) at 1..4x
hero = load("bg_title")
hero.alpha_composite(load("ui_title_logo"), (120, 12))
for k in (1, 2, 3, 4):
    save(hero, "hero", k)
# a hero copy without the logo for the trailer / sections
save(load("ui_title_logo"), "logo", 2)
save(load("ui_title_logo"), "logo", 1)

# --- cards: 2x for the gallery (1x exact via nearest downscale on mobile isn't needed: gallery keeps 2x)
CARDS = ["lucky_penny", "roadside_diner", "diesel_dash", "roller_grill", "neon_arcade", "coyote_vault",
         "midnight_express", "tornado_alley", "highway_heist", "golden_rig", "syndicate_black", "crown_jewel"]
for c in CARDS:
    save(load("card_" + c), "card_" + c, 2)
save(load("card_lucky_penny"), "card_lucky_penny", 3)
save(load("card_lucky_penny"), "card_lucky_penny", 1)   # demo foil source (native)

# --- portraits 3x (+2x for mobile)
for p in ["sal", "sal_happy", "sal_worried", "player", "brenda", "vinnie", "sterling", "coyote"]:
    save(load("portrait_" + p), "portrait_" + p, 3)
    save(load("portrait_" + p), "portrait_" + p, 2)

# --- props / symbols / icons
for k_, f in [("ui_gamepad", 3), ("ui_gamepad", 2), ("ui_starburst", 2), ("ui_big_prize_text", 2),
              ("prop_tip_jar", 3), ("prop_lamp", 3), ("bobble_1", 3), ("prop_magnet", 3), ("prop_scissors", 3),
              ("prop_coffee", 3), ("prop_auto_scratcher", 3),
              ("ui_tape", 3), ("ui_tape", 2), ("ui_pin_red", 3), ("ui_pin_teal", 3), ("ui_speech_tail", 2),
              ("ico_keyboard", 4), ("ico_gamepad", 4), ("ico_touch", 4), ("ico_star", 2), ("ico_ticket", 4),
              ("ico_cash", 3), ("ico_book", 4), ("ico_stamp", 4), ("ico_coin", 3),
              ("stk_hotdog", 3), ("stk_alien", 3), ("stk_dice", 3), ("stk_slushie", 3), ("stk_pump66", 3),
              ("stk_crown", 3), ("stk_coyote", 3), ("sym_crown_jackpot", 3)]:
    save(load(k_), k_, f)
for c in ["copper", "silver", "gold", "platinum", "diamond", "laser"]:
    save(load("coin_" + c), "coin_" + c, 3)
for s in ["penny", "clover", "horseshoe", "gold_penny"]:
    save(load("sym_" + s), "sym_" + s, 3)

# --- player walk cycle sprite strip (4 frames, 32x56) at 2x and 3x (and 1x for the k=1 hero)
strip = canvas(32 * 4, 56)
for i in range(4):
    strip.alpha_composite(load(f"player_walk_{i}"), (32 * i, 0))
for k in (1, 2, 3, 4):
    save(strip, "player_walk", k)

# --- 9-slice panels at exactly 2x (CSS border-image slices = native border * 2)
for k_ in ["ui_btn_gold", "ui_btn_gold_p", "ui_btn_pink", "ui_btn_pink_p", "ui_btn_lime", "ui_btn_lime_p",
           "ui_btn_teal", "ui_btn_teal_p", "ui_btn_paper", "ui_btn_paper_p", "ui_btn_ink", "ui_btn_ink_p",
           "ui_btn_red", "ui_btn_red_p", "ui_btn_blue", "ui_btn_blue_p", "ui_btn_purp", "ui_btn_purp_p",
           "ui_paper", "ui_paper_aged", "ui_speech", "ui_case", "ui_crate", "ui_inset_paper", "ui_inset",
           "ui_row_gold", "ui_row_teal", "ui_row_pink", "ui_row_lime", "ui_row_purp", "ui_row_paper",
           "ui_row_ink", "ui_row_red", "ui_row_orng", "ui_row_blue", "ui_tab_on", "ui_spot_win"]:
    save(load(k_), k_, 2)

# --- generated page textures (palette only)
# night sky star tile
t = canvas(64, 64, C.ink1)
import random
rng = random.Random(66)
for _ in range(9):
    px(t, rng.randrange(64), rng.randrange(64), C.ink2)
for _ in range(4):
    px(t, rng.randrange(64), rng.randrange(64), C.ink3)
x, y = 41, 13
for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
    px(t, x + dx, y + dy, C.grey4)
px(t, x, y, C.white)
px(t, 12, 47, C.grey5)
save(t, "tile_night", 2)

# felt tile (counter mat): felt2 with Bayer stipple, like bg_counter_mat
t = canvas(16, 16, C.felt2)
dither(t, 0, 0, 16, 16, C.felt3, density=0.06)
px(t, 3, 5, C.felt1); px(t, 11, 13, C.felt1)
save(t, "tile_felt", 2)

# station floor checker (muted, big squares so headings stay readable)
t = canvas(32, 32, C.ink1)
rect(t, 0, 0, 16, 16, C.ink2); rect(t, 16, 16, 16, 16, C.ink2)
dither(t, 0, 0, 16, 16, C.ink1, density=0.25, only_on=C.ink2)
dither(t, 16, 16, 16, 16, C.ink1, density=0.25, only_on=C.ink2)
save(t, "tile_floor", 2)

# wood planks: long boards, staggered seams, sparse grain
t = canvas(96, 24, C.wood1)
for row, seam in ((0, 30), (12, 78)):
    hline(t, 0, row, 96, C.wood0)          # board gap
    hline(t, 0, row + 1, 96, C.wood2)      # top-lit edge
    vline(t, seam, row + 1, 11, C.wood0)
    vline(t, seam + 1, row + 1, 11, C.wood2)
for (xx, yy, ww) in ((6, 5, 14), (44, 8, 20), (60, 4, 9), (12, 17, 18), (40, 20, 12), (86, 16, 7)):
    hline(t, xx, yy, ww, C.wood0)
save(t, "tile_wood", 2)

# receipt zig-zag edges (paper0 teeth on transparent), 8px repeat
t = canvas(8, 4)
for yy in range(4):
    for xx in range(8):
        if abs(xx - 3.5) <= (yy + 0.5) * 1.0:
            px(t, xx, yy, C.paper0)
save(t, "edge_receipt_top", 2)
save(t.transpose(Image.FLIP_TOP_BOTTOM), "edge_receipt_bottom", 2)

# favicon (gold coin), 16 -> 64
save(load("coin_gold"), "favicon", 2)

# =====================================================================================================
# SITE-ONLY ART (docs/ only, never shipped in the game). Everything below is derived from the game's
# own 1x art or drawn here with the same palette; the page scales it by integer factors in CSS.
# =====================================================================================================
from collections import Counter, deque
import json


def out1(img, name):
    """Save a native (1x) site image; the page upscales it with image-rendering: pixelated."""
    img.save(os.path.join(OUT, name + ".png"), optimize=True)


# ---------- hero: split bg_title into a sky plate (parallax) and a front plate, widened to 960 ----------
EXT = 240                      # art px added on each side so the scene can bleed to any width
SKY_Y = 137                    # last sky row (138 starts the horizon band)
SKY_PAD = 72                   # extra sky rows above the scene for the parallax drift
bg = load("bg_title")
W, H = bg.size
P = bg.load()
EDGE = list(range(0, 28)) + list(range(452, 480))


def row_pattern(y, xs):
    return [Counter(P[x, y] for x in xs if x % 4 == ph).most_common(1)[0][0] for ph in range(4)]


sky_rows = {y: row_pattern(y, EDGE) for y in range(SKY_Y + 1)}
reds = [(x, y) for y in range(125) for x in range(W) if P[x, y] == C.red0]
BB = (min(x for x, _ in reds), min(y for _, y in reds), max(x for x, _ in reds), max(y for _, y in reds))
MOON = (414, 21, 439, 47)
STARC = {C.white, C.grey4, C.grey5, C.blue3}


def in_box(x, y, b, pad=0):
    return b[0] - pad <= x <= b[2] + pad and b[1] - pad <= y <= b[3] + pad


sky = set()
dq = deque()
for x in range(W):
    sky.add((x, 0)); dq.append((x, 0))
while dq:
    x, y = dq.popleft()
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        nx, ny = x + dx, y + dy
        if 0 <= nx < W and 0 <= ny <= SKY_Y and (nx, ny) not in sky and not in_box(nx, ny, BB, 1):
            c = P[nx, ny]
            if c == sky_rows[ny][nx % 4] or c in STARC or (in_box(nx, ny, MOON) and c != C.ink):
                sky.add((nx, ny)); dq.append((nx, ny))

# star components inside the sky (moon excluded)
odd = {(x, y) for (x, y) in sky if P[x, y] != sky_rows[y][x % 4] and not in_box(x, y, MOON)}
stars, seen = [], set()
for p in sorted(odd):
    if p in seen:
        continue
    st, cc = [p], []
    seen.add(p)
    while st:
        q = st.pop(); cc.append(q)
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                r = (q[0] + dx, q[1] + dy)
                if r in odd and r not in seen:
                    seen.add(r); st.append(r)
    xs = [q[0] for q in cc]; ys = [q[1] for q in cc]
    cx, cy = (min(xs) + max(xs)) // 2, (min(ys) + max(ys)) // 2
    stars.append((cx, cy, "plus" if len(cc) > 1 else "dot", P[cx, cy]))

rng = random.Random(4966)
SW, SH = W + 2 * EXT, H + SKY_PAD


def sky_px(x, y):
    """Sky colour at plate coords (x in 0..SW, y in scene rows, may be negative)."""
    if y < 0:
        return C.ink
    if y > SKY_Y:
        return C.blue0
    return sky_rows[y][x % 4]


sky_plate = canvas(SW, SH)
sp = sky_plate.load()
for y in range(SH):
    for x in range(SW):
        sp[x, y] = sky_px(x, y - SKY_PAD)
# the moon rides on the sky plate
for y in range(MOON[1], MOON[3] + 1):
    for x in range(MOON[0], MOON[2] + 1):
        if (x, y) in sky:
            sp[x + EXT, y + SKY_PAD] = P[x, y]

# twinkling stars become DOM sprites; ~1/3 of the dots stay baked (static) for depth
tw = []   # (x, y, row) in plate coords
DOT_ROW = {C.white: 1, C.grey5: 2, C.grey4: 3, C.blue3: 4}
for (x, y, kind, c) in stars:
    if kind == "plus":
        tw.append((x + EXT, y + SKY_PAD, 0))
    elif rng.random() < 0.55:
        tw.append((x + EXT, y + SKY_PAD, DOT_ROW.get(c, 2)))
    else:
        sp[x + EXT, y + SKY_PAD] = c
# new stars for the widened sides and the pad above (same density/mix as the original sky)
def scatter(x0, x1, y0, y1, n_dot, n_plus):
    for _ in range(n_dot):
        x, y = rng.randrange(x0, x1), rng.randrange(y0, y1)
        if y - SKY_PAD > 118:
            continue
        c = rng.choice([C.white, C.grey5, C.grey4, C.grey4, C.blue3, C.blue3])
        if rng.random() < 0.5:
            tw.append((x, y, DOT_ROW[c]))
        else:
            sp[x, y] = c
    for _ in range(n_plus):
        tw.append((rng.randrange(x0 + 3, x1 - 3), rng.randrange(y0 + 3, min(y1, SKY_PAD + 110)), 0))


scatter(0, EXT - 4, 0, SKY_PAD + 120, 38, 2)
scatter(EXT + W + 4, SW, 0, SKY_PAD + 120, 38, 2)
scatter(EXT, EXT + W, 0, SKY_PAD, 22, 1)
out1(sky_plate, "hero_sky")

# front plate: original scene minus sky, sides continued with the scene's own row patterns
front = canvas(SW, H)
fp = front.load()
for y in range(H):
    for x in range(W):
        if (x, y) not in sky:
            fp[x + EXT, y] = P[x, y]
ROAD_Y = 232
for y in range(SKY_Y + 1, H):
    if y >= ROAD_Y:   # road: dashes repeat every 28 px; keep the phase continuous across both seams
        for x in range(EXT):
            fp[x, y] = P[(x - EXT) % 28, y]
            fp[EXT + W + x, y] = P[452 + x % 28, y]
    else:             # everything else continues the edge's own 4-px Bayer row pattern
        lp = row_pattern(y, range(0, 12))
        rp = row_pattern(y, range(476, 480))
        for x in range(EXT):
            fp[x, y] = lp[(x - EXT) % 4]
            fp[EXT + W + x, y] = rp[(W + x) % 4]
MESA_TOP = C.purp1


def mesa_shape(cx, top_w, top_y, base_y):
    """Flat-topped mesa with stair-stepped flanks: ink1 body, purp1 rim, on the purple horizon band."""
    for y in range(top_y, base_y):
        spread = top_w // 2 + ((y - top_y) // 2) * 2
        for x in range(max(0, cx - spread), min(EXT, cx + spread)):
            if fp[x, y] in (C.purp0, C.blue0, C.ink1, C.ink2):
                fp[x, y] = C.purp1 if y == top_y else C.ink1


for y in range(SKY_Y + 1):   # the diner roof (above the horizon line) also continues to the right
    if (478, y) not in sky:
        rp = row_pattern(y, range(476, 480))
        for x in range(EXT):
            fp[EXT + W + x, y] = rp[(W + x) % 4]
for (cx, tw_, ty) in ((44, 26, 141), (148, 40, 142), (214, 14, 145)):
    mesa_shape(cx, tw_, ty, 151)
cactus = bg.crop((11, 138, 38, 213))
cm = canvas(*cactus.size)
for y in range(cactus.height):
    for x in range(cactus.width):
        c = cactus.getpixel((x, y))
        if c in (C.ink, C.felt0, C.felt1, C.felt2, C.felt3, C.felt4, C.lime0, C.lime1):
            cm.putpixel((x, y), c)
front.alpha_composite(cm, (EXT - 110, 140))
front.alpha_composite(flip_h(cm), (EXT - 196, 143))
# right side: the diner keeps going, with its end window repeated along the wall
win = bg.crop((438, 148, 474, 188))
for wx in range(EXT + 438 + 74, SW - 30, 74):
    front.alpha_composite(win, (wx, 148))
out1(front, "hero_front")

# billboard logo (lit) + unlit tubes for the flicker
logo = load("ui_title_logo")
out1(logo, "hero_logo")
off = canvas(*logo.size)
for y in range(logo.height):
    for x in range(logo.width):
        c = logo.getpixel((x, y))
        if c[3]:
            off.putpixel((x, y), c if c == C.ink else darker(c, 2))
out1(off, "hero_logo_off")

# chasing marquee bulbs: 3 frames stacked vertically, billboard bbox sized
bx0, by0, bx1, by1 = BB
bw, bh = bx1 - bx0 + 1, by1 - by0 + 1
gold = [(x, y) for y in range(by0, by1 + 1) for x in range(bx0, bx1 + 1) if P[x, y] in (C.gold2, C.gold3)
        and (x < bx0 + 4 or x > bx1 - 4 or y < by0 + 4 or y > by1 - 4)]
bulbs, seen = [], set()
for p in gold:
    if p in seen:
        continue
    st, cc = [p], []
    seen.add(p)
    while st:
        q = st.pop(); cc.append(q)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            r = (q[0] + dx, q[1] + dy)
            if r in gold and r not in seen:
                seen.add(r); st.append(r)
    bulbs.append(cc)


def perim_t(cc):
    x = sum(p[0] for p in cc) / len(cc); y = sum(p[1] for p in cc) / len(cc)
    if y <= by0 + 4: return x - bx0
    if x >= bx1 - 4: return bw + (y - by0)
    if y >= by1 - 4: return 2 * bw + bh - (x - bx0)
    return 2 * bw + 2 * bh - (y - by0)


bulbs.sort(key=perim_t)
marq = canvas(bw, bh * 3)
LIT = {C.gold2: C.gold3, C.gold3: C.white}
DIM = {C.gold2: C.gold1, C.gold3: C.gold2}
for f in range(3):
    for i, cc in enumerate(bulbs):
        m = (i + f) % 3
        for (x, y) in cc:
            c = P[x, y]
            c = LIT[c] if m == 0 else DIM[c] if m == 2 else c
            marq.putpixel((x - bx0, y - by0 + f * bh), c)
out1(marq, "hero_bulbs")

# roof star sign: lit / unlit (2 frames side by side)
STAR = (394, 99, 419, 123)
sw_, sh_ = STAR[2] - STAR[0] + 1, STAR[3] - STAR[1] + 1
rs = canvas(sw_ * 2, sh_)
for y in range(sh_):
    for x in range(sw_):
        c = P[STAR[0] + x, STAR[1] + y]
        if c == C.gold3:
            rs.putpixel((x, y), C.gold3)
            rs.putpixel((x + sw_, y), C.gold0)
out1(rs, "hero_star")

# twinkle atlas: 8 frames x 7px per row; row 0 = plus star, rows 1..4 = dots (white, grey5, grey4, blue3)
twk = canvas(56, 35)
def plus(img, ox, oy, arms):   # arms: list of colours from centre outward (index 0 = centre)
    for i, c in enumerate(arms):
        if c is None:
            continue
        for (dx, dy) in ((0, 0),) if i == 0 else ((i, 0), (-i, 0), (0, i), (0, -i)):
            px(img, ox + 3 + dx, oy + 3 + dy, c)
N_ = [C.white, C.grey5, C.grey4]
B_ = [C.white, C.white, C.grey5, C.grey4]
D_ = [C.grey5, C.grey4]
for f, a in enumerate([N_, N_, N_, B_, N_, D_, N_, N_]):
    plus(twk, f * 7, 0, a)
for r, c in enumerate([C.white, C.grey5, C.grey4, C.blue3]):
    seq = [[c], [c], [c], [C.white, c], [c], [], [darker(c)], [c]]
    for f, a in enumerate(seq):
        plus(twk, f * 7, 7 * (r + 1), a)
out1(twk, "hero_twinkle")

# exhaust puff: 6 frames of 12x12, grows then dissolves through a Bayer dither
puff = canvas(72, 12)
for f, (r, dens) in enumerate([(1.6, 1), (2.6, 1), (3.4, 1), (4.2, 1), (4.2, .5), (4.2, .25)]):
    fr = canvas(12, 12)
    disc(fr, 6, 6, r, C.grey5)
    if r > 2:
        for y in range(12):
            for x in range(12):
                if fr.getpixel((x, y))[3] and (x - 6) + (y - 6) > r * 0.6:
                    px(fr, x, y, C.grey4)
        px(fr, 5, 4, C.white)
    if dens < 1:
        bay = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
        for y in range(12):
            for x in range(12):
                if bay[y % 4][x % 4] >= dens * 16:
                    fr.putpixel((x, y), C.clear)
    puff.alpha_composite(fr, (f * 12, 0))
out1(puff, "hero_puff")

# passing car (drives right -> left) with a dithered headlight beam on the asphalt
car = canvas(64, 12)
body = sprite([
    "..........kkkkkkkkkk..............",
    ".........kbbbkbbbbbbk.............",
    "........kbbbbkbbbbbbbk............",
    "..kkkkkkkhhhhhhhhhhhhhkkkkkkk.....",
    ".kyhhhhhhhhhhhhhhhhhhhhhhhhhhk....",
    ".kyssssssssssssssssssssssssssrk...",
    ".kssssssssssssssssssssssssssssk...",
    "..kkkwwkkkkkkkkkkkkkkkkwwkkkkk....",
    "....kwgwk.............kwgwk.......",
    ".....kwk...............kwk........",
], {"k": C.ink, "b": C.blue1, "h": C.ink3, "s": C.ink2, "y": C.gold3, "r": C.red2, "w": C.ink1, "g": C.grey4})
car.alpha_composite(body, (30, 1))
bay = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
for x in range(0, 31):
    spread = (30 - x) // 7
    for y in range(6 - spread, 8 + spread):
        dens = 0.2 + 0.6 * (x / 30) ** 1.5
        if 0 <= y < 12 and bay[y % 4][x % 4] < dens * 16:
            px(car, x, y, C.gold3 if x > 18 else C.paper0 if x > 8 else C.paper1)
out1(car, "hero_car")

# ---------- win FX ----------
def burst_frames(c_out, c_mid, c_core, c_core2):
    """Chunky triangular rays like the game's ui_starburst: f0/f1 grow in, f2/f3 alternate (rays shift
    half a step) for a discrete flicker. 160x160 each."""
    R, Z = 99, 200
    strip = canvas(Z * 4, Z)
    n = 14
    for f, (sc, rot) in enumerate([(0.42, 0), (0.72, 0.5), (1, 0), (1, 0.5)]):
        fr = canvas(Z, Z)
        o = Z // 2
        for i in range(n):
            a = (i + rot) / n * 2 * math.pi
            r = (R if i % 2 == 0 else R * 0.68) * sc
            hw = math.pi / n * 0.85
            b0, b1, tip = (a - hw, 24 * sc), (a + hw, 24 * sc), (a, r)
            P_ = lambda an, rr: (round(o + math.cos(an) * rr), round(o + math.sin(an) * rr))
            poly(fr, [P_(*b0), P_(*tip), P_(*b1)], c_out)
            poly(fr, [(o, o), P_(*tip), P_(*b1)], c_mid)
        disc(fr, o, o, 30 * sc, c_core2)
        disc(fr, o, o, 23 * sc, c_core)
        if sc == 1:
            disc(fr, o - 8, o - 8, 6, C.white)
        strip.alpha_composite(fr, (f * Z, 0))
    return strip


out1(burst_frames(C.gold2, C.orng1, C.gold3, C.gold2), "fx_burst")
out1(burst_frames(C.pink2, C.purp1, C.pink3, C.pink2), "fx_burst_mega")

# "WINNER!" lettering in the style of the game's BIG PRIZE text (two-tone fill, ink + teal outline)
ww, wh = text_size("WINNER!", "jersey", JERSEY_PX)
win_t = canvas(ww * 2 + 12, 40)
text(win_t, 6, 4, "WINNER!", C.lime2, name="jersey", size=JERSEY_PX, k=2)
bb = win_t.getbbox()
for y in range(win_t.height):
    for x in range(win_t.width):
        if win_t.getpixel((x, y))[3] and y < (bb[1] + bb[3]) // 2 - 1:
            win_t.putpixel((x, y), C.lime3)
outline(win_t, C.ink)
outline(win_t, C.teal2)
outline(win_t, C.ink)
win_t = trim(win_t, 1)
out1(win_t, "fx_winner")

# coin spin (gold), 4 frames of 16x16
spin = canvas(64, 16)
spin.alpha_composite(load("coin_gold"), (0, 0))
for f, rx in ((1, 4.6), (2, 2.2)):
    fr = canvas(16, 16)
    ellipse(fr, 8, 8, rx, 6.5, C.gold2)
    for y in range(16):
        for x in range(16):
            if fr.getpixel((x, y))[3]:
                if x >= 8 + rx - 1.6: px(fr, x, y, C.gold1)
                elif x <= 8 - rx + 1.2 and rx > 3: px(fr, x, y, C.gold3)
    outline(fr)
    spin.alpha_composite(fr, (f * 16, 0))
fr = canvas(16, 16)
rect(fr, 7, 2, 2, 12, C.gold1); px(fr, 7, 3, C.gold3); px(fr, 7, 4, C.gold2)
outline(fr)
spin.alpha_composite(fr, (48, 0))
out1(spin, "fx_coin_spin")

# ---------- scratch demo: 1x atlas of the symbols + FX the canvas draws (16x16 cells, order matters) ----------
ATLAS = ["sym_penny", "sym_clover", "sym_horseshoe", "sym_gold_penny",
         "sym_coffee", "sym_pancake", "sym_pie", "sym_jukebox", "sym_golden_mug",
         "sym_token", "sym_joystick", "sym_cassette", "sym_wild_star", "sym_trophy",
         "sym_ticket", "sym_lantern", "sym_bell", "sym_golden_loco",
         "sym_highway_shield", "sym_neon_coyote", "sym_starlight_pump", "sym_crown_jackpot",
         "fx_confetti_0", "fx_confetti_1", "fx_confetti_2", "fx_confetti_3", "fx_spark", "fx_coin_bit"]
atlas = canvas(16 * 8, 16 * ((len(ATLAS) + 7) // 8))
for i, k_ in enumerate(ATLAS):
    s = load(k_)
    atlas.alpha_composite(s, ((i % 8) * 16, (i // 8) * 16))
out1(atlas, "scratch_atlas")
DEMO = ["lucky_penny", "roadside_diner", "neon_arcade", "midnight_express", "crown_jewel"]
for c in DEMO:
    out1(load("card_" + c), "card_" + c + "@1x")
    out1(load("cardmini_" + c), "cardmini_" + c)
for c in ["copper", "silver", "gold", "platinum", "diamond", "laser"]:
    save(load("coin_" + c), "coin_" + c, 2)

# native copies the page scales itself (1x source + integer CSS upscale)
for k_ in ("prop_lamp", "ico_sound", "ico_music", "ico_ticket", "stk_pump66", "ico_star", "ico_coin", "ui_big_prize_text",
           "ui_mega_prize_text", "ui_jackpot_text", "sym_crown_jackpot"):
    out1(load(k_), k_ + "@1x")
t = canvas(16, 16, C.felt2)
dither(t, 0, 0, 16, 16, C.felt3, density=0.06)
px(t, 3, 5, C.felt1); px(t, 11, 13, C.felt1)
out1(t, "tile_felt@1x")
t = canvas(32, 32, C.ink1)   # station floor checker, native (the cast booths scale it 3x like the sprites)
rect(t, 0, 0, 16, 16, C.ink2); rect(t, 16, 16, 16, 16, C.ink2)
dither(t, 0, 0, 16, 16, C.ink1, density=0.25, only_on=C.ink2)
dither(t, 16, 16, 16, 16, C.ink1, density=0.25, only_on=C.ink2)
out1(t, "tile_floor@1x")

# ---------- cast: 2-frame idle strips at 1x ----------
for name_, a, b in [("sal", "npc_sal", "npc_sal_1"), ("brenda", "npc_brenda", "npc_brenda_1"),
                    ("vinnie", "npc_vinnie", "npc_vinnie_1"), ("sterling", "npc_sterling", "npc_sterling_1"),
                    ("player", "player_idle_0", "player_idle_1"), ("coyote", "bobble_1", "bobble_1_b")]:
    A_, B_ = load(a), load(b)
    s = canvas(A_.width * 2, A_.height)
    s.alpha_composite(A_, (0, 0)); s.alpha_composite(B_, (A_.width, 0))
    out1(s, "idle_" + name_)

# ---------- platform icons (generic devices; no trademarks), 16x16 ----------
PI = {"k": C.ink, "g": C.grey5, "G": C.grey4, "d": C.ink3, "b": C.blue2, "B": C.blue3, "t": C.teal2,
      "T": C.teal1, "l": C.lime2, "L": C.lime1, "p": C.pink2, "w": C.white, "y": C.gold2, "s": C.ink2}
ICONS = {
    "laptop": [
        "................",
        "..kkkkkkkkkkkk..",
        "..kggggggggggk..",
        "..kgbbbbbbbbgk..",
        "..kgbBBbbbbbgk..",
        "..kgbBbbbbbbgk..",
        "..kgbbbbbbbbgk..",
        "..kgbbbbbbbbgk..",
        "..kggggggggggk..",
        "..kkkkkkkkkkkk..",
        "kkggggggggggggkk",
        "kgggggGGGgggggGk",
        "kGGGGGGGGGGGGGGk",
        ".kkkkkkkkkkkkkk.",
        "................",
        "................"],
    "desktop": [
        "................",
        ".kkkkkkkkkkkkkk.",
        ".kggggggggggggk.",
        ".kgttttttttttgk.",
        ".kgtwwtttttttgk.",
        ".kgtwtttTTtttgk.",
        ".kgtttttTTtttgk.",
        ".kgtttttttttTgk.",
        ".kgTTTTTTTTTTgk.",
        ".kggggggggggggk.",
        ".kkkkkkkkkkkkkk.",
        "......kGGk......",
        "......kGGk......",
        "....kkkkkkkk....",
        "....kGGGGGGk....",
        "....kkkkkkkk...."],
    "terminal": [
        "................",
        "kkkkkkkkkkkkkkkk",
        "kdpdydlddddddGGk",
        "kkkkkkkkkkkkkkkk",
        "kssssssssssssssk",
        "kslssssssssssssk",
        "ksslsssssssssssk",
        "kssslssssssssssk",
        "ksslsssssssssssk",
        "kslssllllssssssk",
        "kssssssssssssssk",
        "kkkkkkkkkkkkkkkk",
        "................",
        "................",
        "................",
        "................"],
    "phone": [
        "....kkkkkkkk....",
        "...kGGGGGGGGk...",
        "...kGkkkkkkGk...",
        "...kGklllllGk...",
        "...kGklwlllGk...",
        "...kGklLlllGk...",
        "...kGkllLllGk...",
        "...kGklllllGk...",
        "...kGkLLLLlGk...",
        "...kGkllLllGk...",
        "...kGklllllGk...",
        "...kGkkkkkkGk...",
        "...kGGGddGGGk...",
        "...kGGGGGGGGk...",
        "....kkkkkkkk....",
        "................"],
    "tablet": [
        "..kkkkkkkkkkkk..",
        ".kggggggggggggk.",
        ".kgkkkkkkkkkkgk.",
        ".kgkbbbbbbbbkgk.",
        ".kgkbwbbbbbbkgk.",
        ".kgkbbbbbbbbkgk.",
        ".kgkbbyybbbbkgk.",
        ".kgkbbyybbbbkgk.",
        ".kgkbbbbbbbbkgk.",
        ".kgkbbbbbbBbkgk.",
        ".kgkbbbbbbbbkgk.",
        ".kgkkkkkkkkkkgk.",
        ".kgggggddgggggk.",
        ".kggggggggggggk.",
        "..kkkkkkkkkkkk..",
        "................"],
}
for n_, rows in ICONS.items():
    s = sprite(rows, PI)
    save(s, "plat_" + n_, 3)

# ---------- page chrome tiles ----------
# dithered section edge: colour fades out downward (Bayer), 4x8 tile, scaled 4x in CSS
for nm, c in (("ink", C.ink), ("ink1", C.ink1), ("ink2", C.ink2), ("felt2", C.felt2), ("wood1", C.wood1)):
    t = canvas(4, 8)
    for y in range(8):
        dither(t, 0, y, 4, 1, c, density=(8 - y) / 9)
    out1(t, "dz_" + nm)
# road divider: shoulder line, asphalt, gold dash (28 px repeat like the hero road)
t = canvas(28, 12, C.ink)
hline(t, 0, 0, 28, C.ink2); hline(t, 0, 11, 28, C.ink2)
rect(t, 4, 5, 8, 2, C.gold1)
dither(t, 0, 1, 28, 1, C.ink1, density=0.5)
out1(t, "road_tile")
# fuel gauge cell (3 lit px + 1 gap)
t = canvas(4, 3)
rect(t, 0, 0, 3, 3, C.lime2); px(t, 0, 0, C.lime3)
out1(t, "gauge_cell")

# ---------- favicons + social card ----------
coin = load("coin_gold")
out1(coin, "favicon-16")
save(coin, "favicon", 2)
t = canvas(180, 180, C.ink1)
t.alpha_composite(scale(coin, 10), (10, 10))
out1(t, "apple-touch-icon")
# og: 600x315 art window of the widened scene (+ logo), with stars above, shown at 2x = 1200x630
og = canvas(600, 315, C.ink)
ox = (SW - 600) // 2
og.alpha_composite(sky_plate.crop((ox, SKY_PAD - 45, ox + 600, SKY_PAD - 45 + 315)), (0, 0))
for (x, y, r) in tw:
    if ox <= x < ox + 600:
        cell = twk.crop((7 if r else 0, r * 7, 7 + (7 if r else 0), r * 7 + 7))
        og.alpha_composite(cell, (x - ox - 3, y - (SKY_PAD - 45) - 3)) if 0 <= y - (SKY_PAD - 45) - 3 < 308 else None
og.alpha_composite(front.crop((ox, 0, ox + 600, H)), (0, 45))
og.alpha_composite(logo, (EXT + 120 - ox, 45 + 12))
scale(og, 2).save(os.path.join(OUT, "og.png"), optimize=True)

# star/twinkle positions for the page (plate coords): printed so docs/index.html can embed them
TW_OUT = [[x, y, r] for (x, y, r) in sorted(tw)]
# ...and inject them into docs/index.html between the /*TW*/ markers so page and art never drift apart
import re
_idx = os.path.join(ROOT, "docs", "index.html")
if os.path.exists(_idx):
    _h = open(_idx, encoding="utf-8").read()
    _h2 = re.sub(r"/\*TW\*/.*?/\*TW\*/", lambda m: "/*TW*/" + json.dumps(TW_OUT, separators=(",", ":")) + "/*TW*/", _h,
                 flags=re.S)
    if _h2 != _h:
        open(_idx, "w", encoding="utf-8").write(_h2)
print("hero: billboard", BB, "twinkles", len(TW_OUT), "bulbs", len(bulbs))


# --- screenshots (final in-engine captures), replace old ones
for f in (glob.glob(os.path.join(SHOTS_OUT, "*.png")) if SHOTS_SRC else []):
    os.remove(f)
for f in (sorted(glob.glob(os.path.join(SHOTS_SRC, "*.png"))) if SHOTS_SRC else []):
    shutil.copy(f, SHOTS_OUT)

# --- fonts
for f in ("Jersey10-Regular.ttf", "Micro5-Regular.ttf"):
    shutil.copy(os.path.join(ROOT, "tools", "pixel", "fonts", f), FONTS_OUT)

# palette audit of everything we wrote
bad = 0
for f in sorted(glob.glob(os.path.join(OUT, "*.png"))):
    if palette_check(Image.open(f).convert("RGBA"), os.path.basename(f)):
        bad += 1
print("exported", len(os.listdir(OUT)), "images; off-palette files:", bad)

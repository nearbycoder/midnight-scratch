"""
icons pack — every small icon in Midnight Scratch.

  sym_<id>       56 scratch-card symbols          16x16
  coin_<tier>    6 scratching coins (tilted)      16x16
  stk_<id>       12 holo die-cut stickers         16x16
  alm_<id>       16 almanac skill-tree icons      16x16
  ico_<name>     20 UI glyphs                     12x12

Drawing convention: ASCII grids with a per-icon legend. Fill art inside a 1px
transparent margin, then outline() adds the 1px ink silhouette.

Legend (per sprite):  a b c d  = primary ramp  (dark -> light)
                      A B C D  = secondary ramp
                      e f g h  = tertiary ramp
                      E F G H  = quaternary ramp
  fixed: k ink  1 ink1  2 ink2  3 ink3  4 grey4  5 grey5  w white
Run:  python3 tools/pixel/packs/icons.py
"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from pixlib import *

R = {
    "gold": [C.gold0, C.gold1, C.gold2, C.gold3],
    "orng": [C.orng0, C.orng1, C.orng2, C.gold3],
    "red": [C.red0, C.red1, C.red2, C.red3],
    "pink": [C.pink0, C.pink1, C.pink2, C.pink3],
    "purp": [C.purp0, C.purp1, C.purp2, C.purp3],
    "blue": [C.blue0, C.blue1, C.blue2, C.blue3],
    "teal": [C.teal0, C.teal1, C.teal2, C.teal3],
    "lime": [C.lime0, C.lime1, C.lime2, C.lime3],
    "skin": [C.skin0, C.skin1, C.skin2, C.skin3],
    "wood": [C.wood0, C.wood1, C.wood2, C.wood3],
    "cake": [C.wood1, C.wood2, C.wood3, C.paper1],
    "paper": [C.paper3, C.paper2, C.paper1, C.paper0],
    "cream": [C.paper2, C.paper1, C.paper0, C.white],
    "chrome": [C.ink3, C.grey4, C.grey5, C.white],
    "steel": [C.ink2, C.ink3, C.grey4, C.grey5],
    "ink": [C.ink1, C.ink2, C.ink3, C.grey4],
    "felt": [C.felt1, C.felt2, C.felt3, C.felt4],
    "dog": [C.red0, C.orng0, C.orng1, C.orng2],
}
BASE = {"k": C.ink, "1": C.ink1, "2": C.ink2, "3": C.ink3, "4": C.grey4, "5": C.grey5, "w": C.white}


def pal(p="gold", s=None, t=None, q=None, **extra):
    d = dict(BASE)
    for ramp, keys in ((p, "abcd"), (s, "ABCD"), (t, "efgh"), (q, "EFGH")):
        if ramp is None:
            continue
        cols = R[ramp] if isinstance(ramp, str) else ramp
        for k, c in zip(keys, cols):
            d[k] = c
    d.update(extra)
    return d


def S(rows, palette, ol=True, size=16):
    assert len(rows) == size, f"{len(rows)} rows"
    for i, r in enumerate(rows):
        assert len(r) == size, f"row {i} len {len(r)}: {r!r}"
    img = sprite(rows, palette)
    if ol:
        outline(img)
    return img


def sparkle(img, x, y, big=False, c=C.white, arm=C.gold3):
    """4-point twinkle; draw BEFORE outline so it gets inked."""
    px(img, x, y, c)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        px(img, x + dx, y + dy, arm)
    if big:
        for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)):
            px(img, x + dx, y + dy, arm)


# ------------------------------------------------------------------ coins (front)

def coin_front(ramp, emblem=None, r=7.4, cx=8.0, cy=8.0, img=None, glint=True):
    """Front-facing coin: raised rim, recessed face, engraved emblem in the dark ramp step."""
    a, b, c, d = R[ramp] if isinstance(ramp, str) else ramp
    img = img or canvas(16, 16)
    ri = r - 1.6
    for y in range(16):
        for x in range(16):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            dd = math.hypot(dx, dy)
            if dd > r:
                continue
            tl = (dx + dy) < -0.5
            br = (dx + dy) > 0.5
            if dd > r - 1.0:            # outer edge of rim
                col = c if tl else (a if br else b)
            elif dd > ri:                # rim top
                col = d if tl and dd > r - 1.0 else b
                col = c if tl else b
            elif dd > ri - 1.0:          # recess wall
                col = a if tl else (c if br else b)
            else:
                col = c                  # face
            px(img, x, y, col)
    if emblem:
        h = len(emblem); w = len(emblem[0])
        ox = int(round(cx - w / 2)); oy = int(round(cy - h / 2))
        for j, row in enumerate(emblem):
            for i, ch in enumerate(row):
                if ch == "x":
                    px(img, ox + i, oy + j, a)
                elif ch == "o":
                    px(img, ox + i, oy + j, d)
                elif ch == "b":
                    px(img, ox + i, oy + j, b)
    if glint:
        ix, iy = int(cx - r * 0.55), int(cy - r * 0.55)
        px(img, ix, iy + 1, d); px(img, ix + 1, iy, d); px(img, ix, iy, C.white)
    return img


EMB_CENT = ["..x..", ".xxx.", "x.x..", "x.x..", ".xxx.", "..x.."]
EMB_STAR = ["..x..", "..x..", "xxxxx", ".xxx.", ".x.x."]
EMB_STAR3 = [".x.", "xxx", ".x."]


# ================================================================== SYMBOLS

ICONS = {}


def icon(key):
    def deco(fn):
        ICONS[key] = fn
        return fn
    return deco


# --- Lucky Penny -----------------------------------------------------------
@icon("sym_penny")
def sym_penny():
    img = coin_front("orng", EMB_CENT)
    outline(img)
    return img


@icon("sym_clover")
def sym_clover():
    return S([
        "................",
        "...cdc...cdc....",
        "..cddcc.cddcc...",
        "..cdcccbccccb...",
        "..ccccbabcccb...",
        "...ccbbabbbb....",
        "....baaaaab.....",
        "..cdccbabccdc...",
        ".cddcccabcddcc..",
        ".cdcccbbbcdcccb.",
        ".ccccbb.bbcccbb.",
        "..cbbb...bbbbaa.",
        "...bb.....a.....",
        "...........a....",
        "............aa..",
        "................",
    ], pal("lime"))


@icon("sym_horseshoe")
def sym_horseshoe():
    return S([
        "................",
        "..dcb......dcb..",
        "..dcb......dcb..",
        ".dc1bb....dc1ba.",
        ".dcbbb....dcbba.",
        ".dcfgb....cfgba.",
        ".dc1fb....cf1ba.",
        ".dccbb....cbbba.",
        ".dcbbb....bbbba.",
        ".dc1bbb..bb1bba.",
        "..dcbbfgbbbbba..",
        "..dccbbffbbbaa..",
        "...dccb1bb1aa...",
        "....bbbbbbaa....",
        "......aaaa......",
        "................",
    ], pal("chrome", t="orng"))


@icon("sym_gold_penny")
def sym_gold_penny():
    img = coin_front("gold", EMB_CENT, r=6.5, cx=7.5, cy=8.5)
    sparkle(img, 13, 3, big=True)
    sparkle(img, 2, 13)
    outline(img)
    return img


# --- Roadside Diner ----------------------------------------------------------
MUG = [
    "................",
    "....3...3.......",
    "...3...3........",
    "....3...3.......",
    "..dddddddddc....",
    "..dfeeeeeeeb....",
    "..cddddddddbbb..",
    "..dcccccccbbaab.",
    "..dcccccccbb..b.",
    "..dcccccccbb..b.",
    "..dcccccccbbbba.",
    "..dcccccccbba...",
    "..cbbbbbbbba....",
    "...aaaaaaaa.....",
    "................",
    "................",
]


@icon("sym_coffee")
def sym_coffee():
    rows = [r.replace("3", "2") for r in MUG]
    rows[1] = "....22..22......"
    rows[2] = "...2...2........"
    rows[3] = "....22..22......"
    rows = rows[:]
    # one row down so it sits centred
    rows = ["................"] + rows[:-1]
    return S(rows, pal("blue", t="wood"))


@icon("sym_pancake")
def sym_pancake():
    return S([
        "................",
        "................",
        "......hhg.......",
        ".....hhhgg......",
        "...cccfffcccc...",
        "..cddfeefdcccb..",
        "..bbbfbbbebbba..",
        "..aaafaaaaaaaa..",
        "..cccecccccccb..",
        "..bbbbbbbbbbba..",
        "..aaaaaaaaaaaa..",
        "..cccccccccccb..",
        "..bbbbbbbbbbba..",
        ".5wwwwwwwwwwww5.",
        "..444444444444..",
        "................",
    ], pal("cake", t="gold"))


@icon("sym_pie")
def sym_pie():
    return S([
        "................",
        "................",
        "......jj........",
        "....DDCiCCCC....",
        "..DDcCCccCCcCC..",
        ".DccdCCcdCCcbbB.",
        ".DCCCCCCCCCCCCB.",
        ".DbbbCCbbCCbbbB.",
        ".DcdcCCcdCCcbbB.",
        "..BccCCccCCbbB..",
        "...ABBBBBBBBA...",
        "..554545454533..",
        "...4444444433...",
        "....33333333....",
        "................",
        "................",
    ], pal("red", s="cake", j=C.red2, i=C.lime0))


@icon("sym_jukebox")
def sym_jukebox():
    return S([
        "................",
        ".....dccccc.....",
        "...dcCCCCCCcb...",
        "..dcCDDDDDDCcb..",
        "..dCDhhgggfDCb..",
        ".dcCDggfffeDCcb.",
        ".dcCBBBBBBBBCcb.",
        ".dcC2GFGFGF2Ccb.",
        ".dcC2GFGFGF2Ccb.",
        ".dcC2EEEEEE2Ccb.",
        ".dcCBBBBBBBBCcb.",
        ".dcCBhBhBhBBCcb.",
        ".dbbAAAAAAAAbba.",
        ".aaaAAAAAAAAaaa.",
        "..aa........aa..",
        "................",
    ], pal("pink", s="purp", t="gold", q="teal"))


@icon("sym_golden_mug")
def sym_golden_mug():
    rows = ["................"] + MUG[:-1]
    rows = [r.replace("3", ".") for r in rows]
    img = S(rows, pal("gold", t="wood"), ol=False)
    sparkle(img, 3, 2, big=True)
    sparkle(img, 10, 2)
    outline(img)
    return img


# --- Diesel Dash -------------------------------------------------------------
@icon("sym_tire")
def sym_tire():
    img = canvas(16, 16)
    cx = cy = 8.0
    for y in range(16):
        for x in range(16):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            dd = math.hypot(dx, dy)
            if dd > 7.4:
                continue
            ang = math.atan2(dy, dx)
            tl = dx + dy < -0.5
            if dd > 6.0:
                tread = int((ang + math.pi) / (2 * math.pi) * 14) % 2 == 0
                col = C.ink3 if (tread and tl) else C.ink2
            elif dd > 4.8:
                col = C.ink2 if tl else C.ink1
            elif dd > 3.8:
                col = C.grey5 if tl else C.grey4      # whitewall
            elif dd > 1.6:
                col = C.grey4 if tl else C.ink3        # hub
            else:
                col = C.ink1
            px(img, x, y, col)
    px(img, 6, 6, C.white)
    px(img, 4, 3, C.grey4); px(img, 3, 4, C.grey4)
    outline(img)
    return img


@icon("sym_nozzle")
def sym_nozzle():
    return S([
        "................",
        "................",
        "....dddcccb.....",
        "...dcccccccbb...",
        ".ddddcCDcccbba..",
        ".cccbbbbbbbbaa..",
        "..bba.f1.bbba22.",
        "..aa..f1..2bb32.",
        "..a..ff1..2..32.",
        ".....f11222..32.",
        "......1111...32.",
        ".............32.",
        ".............32.",
        "............332.",
        "............32..",
        "................",
    ], pal("chrome", s="teal", t="red"))


@icon("sym_flame")
def sym_flame():
    return S([
        "................",
        "........c.......",
        ".......cc.......",
        "......ccb..c....",
        ".....cdcb..cc...",
        "....cddcbbccb...",
        "...cddhcbcccb...",
        "..cddhhccbbcbb..",
        "..cdhhggcccbbb..",
        ".cdchhgghcccbba.",
        ".cdchggghhccbba.",
        ".cbchgggghcbbaa.",
        "..cbhhgghhcbaa..",
        "...bbchhcbbaa...",
        ".....bbbbaa.....",
        "................",
    ], pal("orng", t="gold", h=C.gold3, g=C.white))


@icon("sym_horn")
def sym_horn():
    return S([
        "................",
        "................",
        "..........dc....",
        "........ddccb...",
        "......ddcccbb...",
        "dddd.dccccbbb...",
        "dccccccccbbbb.4.",
        "cbbbbbbbbbbbb.5.",
        "abbbbbbbbbbbb.4.",
        "aaaa.bbbbbbaa...",
        "......abbbaa....",
        "........aaa.....",
        "........1.......",
        ".......121......",
        "................",
        "................",
    ], pal("red"))


@icon("sym_chrome_rig")
def sym_chrome_rig():
    img = S(TRUCK, pal("chrome", q="teal", h=C.gold3, S=C.red1), ol=False)
    for x, y in ((6, 8), (8, 8), (10, 8)):
        px(img, x, y, C.grey4)
    outline(img)
    return img


# --- Roller Grill ------------------------------------------------------------
@icon("sym_mystery_meat")
def sym_mystery_meat():
    # 2003 hot dog: grey-green sausage with mould spots in a stale bun, stink lines and a fly
    return S([
        "................",
        "...........w.w..",
        "..e..e......1...",
        "...e..e.........",
        "..e..e..........",
        "................",
        "..EFFGFFFFGFFE..",
        ".EFGHGFFGHFFGFE.",
        ".EFFFFFGFFFFFFE.",
        "..dcEEFFEEFFEc..",
        "..dccccccccccb..",
        "..bbbbbbbbbbba..",
        "...aaaaaaaaaa...",
        "................",
        "................",
        "................",
    ], pal("paper", t="lime", q=[C.felt2, C.wood1, C.skin1, C.lime1], e=C.lime1, w=C.white))


@icon("sym_napkin")
def sym_napkin():
    # a diner napkin, folded on the diagonal, lower half soaked through and dripping
    return S([
        "................",
        ".......dc.......",
        "......dccc......",
        ".....dcbccc.....",
        "....dccbcccc....",
        "...dcccbccccb...",
        "..dccccbcccccb..",
        "..DDDDDBDDDDDB..",
        "...DDDDBDDDDB...",
        "....DDDBDDDB....",
        ".....DDBDDB.....",
        "......DBBB......",
        ".......E........",
        ".....E.E........",
        "....EFE.........",
        "................",
    ], pal("cream", D=C.blue3, B=C.blue2, E=C.blue2, F=C.blue3))


@icon("sym_taquito")
def sym_taquito():
    return S([
        "................",
        "................",
        "................",
        "............dc..",
        "..........ddcbB.",
        "........ddccbCB.",
        "......ddccbbcBA.",
        "....ddccbbbcbAA.",
        "..ddccbbbccbAA..",
        ".dCcbbbbcbbAA...",
        ".cCDbbcbbaAA....",
        ".cBCbbbaaA......",
        "..bBCbaaa.......",
        "...aAaa.........",
        "................",
        "................",
    ], pal("cake", s="dog"))


@icon("sym_corn_dog")
def sym_corn_dog():
    return S([
        "................",
        "........dcc.....",
        ".......dcccb....",
        "......dccccbb...",
        ".....dcdcccbb...",
        ".....dccccbbb...",
        ".....dcccdcbb...",
        ".....dcccccbb...",
        ".....cccccbba...",
        "......cbbbbba...",
        ".......aaaaa....",
        ".........ED.....",
        ".........ED.....",
        ".........ED.....",
        ".........EE.....",
        "................",
    ], pal("gold", q="wood", D=C.wood3, E=C.wood2))


@icon("sym_chili_dog")
def sym_chili_dog():
    return S([
        "................",
        "................",
        "................",
        "....gh..hg..gh..",
        "..fefgfeffgefe..",
        ".efFEFFEFEFFEFe.",
        ".EGGHGGGGGGGGGE.",
        ".EGHHGGGGGGGGGE.",
        "..dcFFFFFFFFFc..",
        "..dccccccccccb..",
        "..bbbbbbbbbbba..",
        "...aaaaaaaaaa...",
        "................",
        "................",
        "................",
        "................",
    ], pal("cake", t="gold", q="dog", e=C.red1, f=C.wood1, E=C.red0, F=C.red1))


@icon("sym_golden_glizzy")
def sym_golden_glizzy():
    img = S([
        "................",
        "................",
        "................",
        "................",
        "................",
        "..BCCDDDDDCCCB..",
        ".BCDDddddDDCCCB.",
        ".BCCCCCCCCCCCBB.",
        "..dcBBBBBBBBBc..",
        "..dccccccccccb..",
        "..bbbbbbbbbbba..",
        "...aaaaaaaaaa...",
        "................",
        "................",
        "................",
        "................",
    ], pal("gold", s="orng"), ol=False)
    sparkle(img, 3, 2, big=True)
    sparkle(img, 12, 13, big=True)
    sparkle(img, 12, 2)
    outline(img)
    return img


# --- Neon Arcade -------------------------------------------------------------
@icon("sym_token")
def sym_token():
    img = coin_front("purp", EMB_STAR)
    outline(img)
    return img


@icon("sym_joystick")
def sym_joystick():
    return S([
        "................",
        "......ccb.......",
        ".....cddcb......",
        ".....cdccb......",
        ".....bccbb......",
        "......aba.......",
        "......545.......",
        "......545.......",
        "..ddDDD434DDDC..",
        "..dCCCCC4CCBCC..",
        ".dCCHGCCCCCBBBA.",
        ".dCCGGCCCcbCBBA.",
        ".CBBBBBBBBBBBBA.",
        ".AAAAAAAAAAAAAA.",
        "................",
        "................",
    ], pal("red", s="purp", q="teal", G=C.teal1, H=C.teal2))


@icon("sym_cassette")
def sym_cassette():
    return S([
        "................",
        "................",
        ".dddddddddddddc.",
        ".dccccccccccccb.",
        ".dcEEEEEEEEEEcb.",
        ".dcEFFFFFFFFEcb.",
        ".dcE1w1112w1Ecb.",
        ".dcE111111111cb.",
        ".dcEEEEEEEEEEcb.",
        ".dccccccccccccb.",
        ".dcccbbbbbbcccb.",
        ".cccb2b22b2bcbb.",
        ".bbbaaaaaaaabba.",
        "................",
        "................",
        "................",
    ], pal("teal", q="pink"))


@icon("sym_wild_star")
def sym_wild_star():
    img = S([
        "................",
        ".......dc.......",
        "......dccb......",
        "......dccb......",
        ".....dcccbb.....",
        ".dddddcccbbbbbb.",
        "..dccccccccccba.",
        "...dccccccccba..",
        "....dcccccccb...",
        "....dcccccccb...",
        "...dccccbcccbb..",
        "...dccba.abcbb..",
        "..dcba.....abba.",
        "..cba.......aab.",
        "................",
        "................",
    ], pal("pink"), ol=False)
    two_x = ["www.w.w", "..w.w.w", "www..w.", "w...w.w", "www.w.w"]
    for j, row in enumerate(two_x):
        for i, ch in enumerate(row):
            if ch == "w":
                px(img, 4 + i, 6 + j, C.gold3)
    for (x, y) in ((4, 6), (5, 6), (6, 6), (8, 6), (10, 6)):
        px(img, x, y, C.white)
    sparkle(img, 2, 2)
    sparkle(img, 13, 10)
    outline(img)
    return img


@icon("sym_trophy")
def sym_trophy():
    img = S([
        "................",
        "................",
        "...dddddddddc...",
        ".dddccccccccbbb.",
        ".d..dcccccccb..b",
        ".d..dccccccbb..b",
        "..d.dccccccbb.b.",
        "...ddcccccbbbb..",
        ".....dccccbb....",
        "......dcbba.....",
        ".......cba......",
        ".......cba......",
        ".....dccbbba....",
        ".....AAAAAAA....",
        ".....BBBBBBB....",
        "................",
    ], pal("gold", s="purp"), ol=False)
    sparkle(img, 7, 5)
    outline(img)
    return img


# --- Coyote Vault ------------------------------------------------------------
@icon("sym_cactus_alarm")
def sym_cactus_alarm():
    return S([
        "................",
        "................",
        ".dddddddddddc...",
        ".dcccccccccbbb..",
        ".dc111111111bb..",
        ".dc1.......1bb..",
        ".dc1..eE...1bbd.",
        ".dc1.......1bba.",
        ".dc1.....E.1bb..",
        ".dc1..E....1bb..",
        ".dc111111111bb..",
        ".dcccccccccbbb..",
        ".bbbbbbbbbbbbb..",
        "..aa......aa....",
        "................",
        "................",
    ], pal("steel", q="paper", E=C.paper2, e=C.paper3))


@icon("sym_silver_stash")
def sym_silver_stash():
    img = S([
        "................",
        "................",
        "..ddccb.........",
        ".dcccccb........",
        ".bbbbbba........",
        ".dcccccb........",
        ".bbbbbba..ddcb..",
        ".dcccccbdcccccb.",
        ".bbbbbbabbbbbba.",
        ".dcccccbdcccccb.",
        ".bbbbbbabbbbbba.",
        ".dcccccbdcccccb.",
        ".bbbbbbabbbbbba.",
        "..aaaaa..aaaaa..",
        "................",
        "................",
    ], pal("chrome"), ol=False)
    px(img, 3, 2, C.white); px(img, 10, 6, C.white)
    outline(img)
    return img


@icon("sym_gold_bullion")
def sym_gold_bullion():
    return S([
        "................",
        "................",
        "................",
        "......dddddc....",
        ".....dccccbb....",
        "....dcccccbba...",
        "...ddddddcbbaa..",
        "..dcccccbbaaa...",
        ".dcccccbbbba....",
        ".dddddcbbaa.....",
        "dccccbbaaa......",
        "dccccbbbba......",
        "cbbbbbbba.......",
        ".aaaaaaa........",
        "................",
        "................",
    ], pal("gold"))


@icon("sym_coyote_diamond")
def sym_coyote_diamond():
    img = S([
        "................",
        "................",
        "................",
        "....dddcccbb....",
        "...dddcccbbba...",
        "..ddwdccccbbaa..",
        ".dddddcccbbbaaa.",
        ".cccccbbbbbaaaa.",
        "..ccccbbbbaaaa..",
        "...cccbbbbaaa...",
        "....ccbbbaaa....",
        ".....cbbbaa.....",
        "......cbaa......",
        ".......ba.......",
        "................",
        "................",
    ], pal("teal"), ol=False)
    sparkle(img, 13, 2, big=True)
    sparkle(img, 2, 12)
    outline(img)
    return img


# --- Midnight Express --------------------------------------------------------
@icon("sym_ticket")
def sym_ticket():
    return S([
        "................",
        "................",
        "................",
        "................",
        ".DDDDDDDDDDDDDC.",
        ".CCCCCCCCCCCCCB.",
        ".dccccccccccccb.",
        ".dcaaaaacc..ccb.",
        "..ccccccc..cc...",
        ".dcaaaccccccccb.",
        ".dccccccccccccb.",
        ".bbbbbbbbbbbbba.",
        "................",
        "................",
        "................",
        "................",
    ], pal("cream", s="red"))


@icon("sym_lantern")
def sym_lantern():
    return S([
        "................",
        "......2222......",
        ".....2....2.....",
        "......3333......",
        ".....344443.....",
        "....32222223....",
        "....3dhhhgd3....",
        "....3hhwhgg3....",
        "....3hhhggf3....",
        "....3ghgggf3....",
        "....3dggffd3....",
        "....32222223....",
        ".....344443.....",
        "......3333......",
        "................",
        "................",
    ], pal("red", t="gold", d=C.red1, f=C.gold1))


@icon("sym_bell")
def sym_bell():
    return S([
        "................",
        ".......ba.......",
        "......dcba......",
        ".....dccbba.....",
        ".....dcccba.....",
        "....dccccbba....",
        "....dcdccbba....",
        "....dcdcccba....",
        "...dccdcccbba...",
        "..dcccccccbbba..",
        ".dcccccccbbbbba.",
        ".bbbbbbbbbbbbaa.",
        "......waa.......",
        "......aa........",
        "................",
        "................",
    ], pal("gold"))


@icon("sym_golden_loco")
def sym_golden_loco():
    img = S([
        "................",
        "...EF...........",
        "..EFFE..........",
        "..dccb....ddddc.",
        "...cb.....dEEcb.",
        "...cb.dc..dEEcb.",
        ".dddddddddccccb.",
        ".dccccccccccccb.",
        ".cbbabbbbbcccbb.",
        ".dbbbbbbbbbbbba.",
        "..2dc2.2dc2.22..",
        "..2cb2.2cb2.22..",
        "...22...22......",
        "................",
        "................",
        "................",
    ], pal("gold", q="teal"), ol=False)
    out = canvas(16, 16); blit(out, img, 0, 1)
    sparkle(out, 13, 1)
    outline(out)
    return out


# --- Tornado Alley -----------------------------------------------------------
@icon("sym_twister")
def sym_twister():
    return S([
        "................",
        ".dddddcccccbbb..",
        ".cccbbbbbbbbaaa.",
        "..dddccccbbbb...",
        "...bbbbbbbaaa...",
        "....dccccbbb....",
        ".....bbbbaa.....",
        "......dcbbb.....",
        "......bbaa......",
        ".......cbb......",
        "......bba.......",
        ".....cba........",
        ".....ba..w......",
        "......a.........",
        "................",
        "................",
    ], pal("steel", w=C.red2))


@icon("sym_barn")
def sym_barn():
    img = S([
        "................",
        "................",
        "......ddc.......",
        ".....dcccb......",
        "....dccccbb.....",
        "...dcDDDDcbb....",
        "..dccDDDDccbb...",
        ".dbbbbbbbbbbba..",
        "..dcDDDDDDccb...",
        "..dcDbDDbDccb...",
        "..dcDDbbDDccb...",
        "..dcDbDDbDccb...",
        "..dcDDDDDDccb...",
        "..bbbbbbbbbba...",
        "................",
        "................",
    ], pal("red", s="cream"), ol=False)
    # tilted & airborne: rotate image a bit by shearing rows
    out = canvas(16, 16)
    for y in range(16):
        sh = (y - 8) // 4
        for x in range(16):
            p = get(img, x, y)
            if p[3]:
                px(out, x - sh, y, p)
    # motion lines
    hline(out, 13, 6, 2, C.grey5); hline(out, 13, 10, 2, C.grey5); hline(out, 1, 3, 2, C.grey5)
    outline(out)
    return out


@icon("sym_cow")
def sym_cow():
    return S([
        "................",
        "................",
        ".5.......5......",
        ".45wwwww54......",
        "..wwkwwwkw......",
        "..wwwwwwww......",
        "..5Bccccc5......",
        "..ccCccCcc.ccc..",
        "..cccc5555kww5..",
        "...ccw5kkk5ww5w.",
        "....5wwkk5ww555.",
        "....5w5.5w.5w5..",
        "....kk..kk..kk..",
        "................",
        "................",
        "................",
    ], pal("pink", c=C.pink3, C=C.pink0, B=C.pink1))


@icon("sym_lightning")
def sym_lightning():
    return S([
        "................",
        "........dddc....",
        ".......dccb.....",
        "......dccb......",
        ".....dccb.......",
        "....dccb........",
        "...dcccdddddc...",
        "...ccccccccb....",
        "......dccbb.....",
        ".....dccb.......",
        "....dcbb........",
        "...dcb..........",
        "..dbb...........",
        "..ba............",
        "................",
        "................",
    ], pal("gold"))


@icon("sym_gold_vane")
def sym_gold_vane():
    img = S([
        "................",
        "................",
        ".d.d.......d....",
        "..dcd......dc...",
        ".dccccccccccccb.",
        "..bab..b...bb...",
        ".a.a...b...b....",
        "......dcb.......",
        "......cba.......",
        ".......b........",
        "...dccccbbbb....",
        ".......b........",
        ".......b........",
        "......bba.......",
        "................",
        "................",
    ], pal("gold"), ol=False)
    sparkle(img, 13, 9)
    outline(img)
    return img


@icon("sym_eye_storm")
def sym_eye_storm():
    img = S([
        "................",
        "................",
        "....DDCCCCBB....",
        "..DDCCBBBBCCBB..",
        ".DCBBdddcccBCCB.",
        "DCBddcccccccBCBA",
        "CBdcc2EEE2ccbBBA",
        "CBdc2EFHFE2cbBBA",
        "CBdc2EHwHE2cbBA.",
        "BBdc2EFHFE2cbBA.",
        ".BBdc2EEE2cbBAA.",
        ".ABBbcccccbbAAA.",
        "..AABBbbbBBAA...",
        "....AAAAAAA.....",
        "................",
        "................",
    ], pal("gold", s="purp", q="teal"), ol=False)
    sparkle(img, 14, 2)
    outline(img)
    return img


# --- Highway Heist -----------------------------------------------------------
@icon("sym_crowbar")
def sym_crowbar():
    return S([
        "................",
        "...ddc..........",
        "..dccbb.........",
        ".dcb.dcb........",
        ".cb...dcb.......",
        ".a.....dcb......",
        ".......dccb.....",
        "........dccb....",
        ".........dccb...",
        "..........eeff..",
        "...........eeff.",
        "............eef.",
        ".............ef.",
        "..............f.",
        "................",
        "................",
    ], pal("chrome", t="red", e=C.red2, f=C.red1))


@icon("sym_blueprint")
def sym_blueprint():
    return S([
        "................",
        "................",
        "..cdddddddddc...",
        ".dbccccccccccb..",
        ".cbcddddddddcb..",
        ".cbcdcccccdccb..",
        ".cbcdcbbbcdccb..",
        ".cbcdcbwbcdccb..",
        ".cbcdcbbbcdccb..",
        ".cbcdddddddccb..",
        ".cbccccccccccba.",
        ".cbcccccccccccba",
        ".bbbbbbbbbbbbbba",
        "..aaaaaaaaaaaaa.",
        "................",
        "................",
    ], pal("blue"))


@icon("sym_duffel")
def sym_duffel():
    return S([
        "................",
        "................",
        ".....2222.......",
        "....2....2......",
        "...FGGFHGFGF....",
        "..EFFGFFEFFGE...",
        ".dddddddddddddc.",
        ".dcccccGGGccccb.",
        ".dc4ccGcccccc4b.",
        ".dccccGGGGcccbb.",
        ".dccccccccGccbb.",
        ".dc4ccGGGGcc4bb.",
        ".cbbbbbbGbbbbba.",
        "..aaaaaaaaaaaa..",
        "................",
        "................",
    ], pal("felt", q="lime", d=C.lime0, G=C.lime2, H=C.lime3))


@icon("sym_wild_key")
def sym_wild_key():
    return S([
        "................",
        "..dddc..........",
        ".dcccbb.........",
        ".dc..bbdddddddc.",
        ".dc..bbcccccccb.",
        ".dcbbbbbbbbbbba.",
        "..bbba....dc.cb.",
        "...4......ba.ba.",
        ".DDDDDDDDDC.....",
        ".DCwwwCwCwB.....",
        ".DCCCwCwCwB.....",
        ".DCwwwCCwCB.....",
        ".DCwCCCwCwB.....",
        ".DCwwwCwCwB.....",
        ".BBBBBBBBBA.....",
        "................",
    ], pal("gold", s="pink"))


@icon("sym_syndicate_gold")
def sym_syndicate_gold():
    img = S([
        "................",
        "................",
        "................",
        ".....dddddc.....",
        "....dccccccb....",
        "....cbbddbba....",
        "....cbbbbbba....",
        "....aaaaaaaa....",
        "..ddddb..ddddb..",
        ".dccccbbdccccbb.",
        ".cbbbbbacbbbbba.",
        ".cbbbbbacbbbbba.",
        ".aaaaaaaaaaaaaa.",
        "................",
        "................",
        "................",
    ], pal("gold"), ol=False)
    sparkle(img, 13, 3, big=True)
    sparkle(img, 2, 4)
    outline(img)
    return img


TRUCK = [
    "................",
    "................",
    "...........dc...",
    "...........cb...",
    ".....dddddccb...",
    ".....dEEFcccb...",
    ".....dEFFcccb...",
    ".dddddccccccbbb.",
    ".dhcccccccccccb.",
    ".dccSSSSSSSSccb.",
    ".bbb22bbbbb22bb.",
    ".aa2dc2aaa2dc2a.",
    "...2cb2...2cb2..",
    "....22.....22...",
    "................",
    "................",
]


# --- Golden Rig --------------------------------------------------------------
@icon("sym_chrome_hub")
def sym_chrome_hub():
    img = coin_front("gold", None)
    for x, y in ((8, 3), (8, 12), (3, 8), (12, 8)):
        pass
    # spokes
    for t in range(5):
        a = t * 2 * math.pi / 5 - math.pi / 2
        for rr in (2.5, 3.5, 4.5):
            px(img, int(8 + rr * math.cos(a)), int(8 + rr * math.sin(a)), C.gold1)
    disc(img, 8, 8, 2.0, C.gold3)
    px(img, 7, 7, C.white); px(img, 8, 8, C.gold1); px(img, 8, 7, C.gold2); px(img, 7, 8, C.gold2)
    outline(img)
    return img


@icon("sym_exhaust")
def sym_exhaust():
    return S([
        "...2.....2......",
        "..22.2..22.2....",
        "...2.....2......",
        "..ddc....ddc....",
        "..dcb....dcb....",
        "..dcb....dcb....",
        "..dcb....dcb....",
        "..dcb....dcb....",
        "..dcb....dcb....",
        "..dcb....dcb....",
        "..dcb....dcb....",
        ".DDDDDDDDDDDDDC.",
        ".DCCCCCCCCCCCCB.",
        ".BBBBBBBBBBBBBA.",
        "................",
        "................",
    ], pal("chrome", s="red"))


@icon("sym_bullbar")
def sym_bullbar():
    img = S([
        "................",
        "................",
        "...dddddddddc...",
        "..dcbbbbbbbbcb..",
        ".dcbdbdbdbdbbcb.",
        ".dbdbdbdbdbdbbb.",
        ".dcbdbdbdbdbbcb.",
        ".dbdbdbdbdbdbbb.",
        ".dcbdbdbdbdbbcb.",
        ".hhcccccccccchh.",
        ".hgcbbbbbbbbcgg.",
        "..aaaaaaaaaaaa..",
        "................",
        "................",
        "................",
        "................",
    ], pal("chrome", t="gold"), ol=False)
    # diamond inlay
    for (x, y, c) in ((7, 5, C.teal3), (8, 5, C.teal2), (6, 6, C.teal3), (7, 6, C.teal2), (8, 6, C.teal1), (9, 6, C.teal1), (7, 7, C.teal1), (8, 7, C.teal0)):
        px(img, x, y, c)
    sparkle(img, 13, 2)
    outline(img)
    return img


@icon("sym_platinum_cab")
def sym_platinum_cab():
    img = S(TRUCK, pal([C.purp1, C.purp2, C.purp3, C.white], q="teal", h=C.gold3, S=C.gold2), ol=False)
    sparkle(img, 2, 2, big=True)
    sparkle(img, 14, 4)
    outline(img)
    return img


# --- Syndicate Black ---------------------------------------------------------
@icon("sym_audit_seal")
def sym_audit_seal():
    return S([
        "................",
        "................",
        "..dddddddc......",
        "..dccccccbb.....",
        "..dc1111cbbb....",
        "..dcccccccbb....",
        "..dc111111cb....",
        "..dc11111ccb....",
        "..dcccccccjjj...",
        "..dc11111jjccj..",
        "..dc1111jcjjcj..",
        "..dccccccjccjj..",
        "..bbbbbbbbjjj...",
        "................",
        "................",
        "................",
    ], pal("cream", j=C.red1, c=C.paper0))


@icon("sym_black_chip")
def sym_black_chip():
    img = coin_front("ink", None)
    for y in range(16):
        for x in range(16):
            dx, dy = x + 0.5 - 8, y + 0.5 - 8
            dd = math.hypot(dx, dy)
            if 5.8 < dd <= 7.4:
                seg = int((math.atan2(dy, dx) + math.pi) / (2 * math.pi) * 12)
                if seg % 2 == 0:
                    px(img, x, y, C.purp2 if dx + dy < 0 else C.purp1)
    ring(img, 8, 8, 4.2, C.purp1)
    disc(img, 8, 8, 3.2, C.ink2)
    for (x, y) in ((7, 6), (8, 6), (6, 7), (7, 7), (8, 7), (9, 7), (7, 8), (8, 8), (7, 9), (8, 9)):
        pass
    # tiny diamond pip
    for (x, y, c) in ((7, 6, C.purp3), (6, 7, C.purp3), (7, 7, C.purp2), (8, 7, C.purp2), (7, 8, C.purp2), (8, 8, C.purp1), (8, 9, C.purp1), (9, 8, C.purp1)):
        px(img, x, y, c)
    px(img, 4, 3, C.white)
    outline(img)
    return img


@icon("sym_velvet_case")
def sym_velvet_case():
    return S([
        "................",
        "................",
        "......2222......",
        ".....2....2.....",
        "..dddddddddddc..",
        ".dccccccccccccb.",
        ".dcccccchcccccb.",
        ".dddddddgdddddb.",
        ".dcccccchcccccb.",
        ".dccccccccccccb.",
        ".dccccccccccccb.",
        ".bbbbbbbbbbbbba.",
        "..aaaaaaaaaaaa..",
        "................",
        "................",
        "................",
    ], pal("red", t="gold", d=C.red2, c=C.red1, b=C.red0, a=C.red0))


@icon("sym_syndicate_stamp")
def sym_syndicate_stamp():
    img = S([
        "................",
        "......dddc......",
        "....dddcccbb....",
        "...ddcccccccb...",
        "..ddc.ccbbc.bb..",
        "..dc.aaaaaa.cb..",
        ".ddcaaAAAAaacbb.",
        ".dccaABBBBaacba.",
        ".dccaABBBBaacba.",
        ".dccaaBBBaaacba.",
        "..dcbaaaaaacba..",
        "..cbb.bbbb.bba..",
        "...cbbbbbbbba...",
        "....bbbbbbaa....",
        "......aaaa......",
        "................",
    ], pal("gold", s="red", A=C.red1, B=C.red2), ol=False)
    sparkle(img, 14, 2)
    outline(img)
    return img


# --- Crown Jewel -------------------------------------------------------------
@icon("sym_highway_shield")
def sym_highway_shield():
    img = S([
        "................",
        ".dc..dcccc..cb..",
        ".dccdccccccdcb..",
        ".dcccccccccccb..",
        ".1111111111111..",
        ".dcccccccccccb..",
        ".dcccccccccccb..",
        ".dcccccccccccb..",
        ".dcccccccccccb..",
        "..dccccccccbb...",
        "..dccccccccbb...",
        "...dcccccccb....",
        "....dccccbb.....",
        "......cbb.......",
        "................",
        "................",
    ], pal("cream"), ol=False)
    # bigger: shift right 1 for centring
    out = canvas(16, 16)
    blit(out, img, 1, 0)
    for j, row in enumerate(["11.111", "1..1..", "111111", "1.11.1", "1111111"[:6]]):
        pass
    six = ["111.111", "1...1..", "111.111", "1.1.1.1", "111.111"]
    for j, row in enumerate(six):
        for i, ch in enumerate(row):
            if ch == "1":
                px(out, 4 + i, 7 + j, C.ink1)
    outline(out)
    return out


@icon("sym_neon_coyote")
def sym_neon_coyote():
    img = S([
        "................",
        "....d...........",
        "...dc...........",
        "...dcc..........",
        "..dccc.d........",
        "..dwcccc........",
        ".ddcccccc.......",
        "dcccccbcc.......",
        "..bb.dccbc......",
        ".....dccbbc.....",
        ".....dcccbbc..c.",
        "....dccccbbbcbc.",
        "....dcbccbbbbb..",
        "....db.cb.bb....",
        "....bb.bb.bb....",
        "................",
    ], pal("purp", d=C.purp3, c=C.purp2, b=C.purp1, a=C.purp0, w=C.teal3), ol=False)
    sparkle(img, 12, 3, big=True, c=C.white, arm=C.teal2)
    px(img, 14, 7, C.teal2)
    outline(img)
    return img


@icon("sym_starlight_pump")
def sym_starlight_pump():
    img = S([
        "................",
        "...EEEEEEEE.....",
        "..EFFFFFFFFE....",
        "..dddddddddc....",
        "..dc22222cbb....",
        "..dc2HHH2cbb22..",
        "..dc2GGG2cbb..2.",
        "..dc22222cbb..2.",
        "..dcccccccbb..2.",
        "..dccgghccbbb.2.",
        "..dccgghccbb.22.",
        "..dcccccccbb....",
        "..dcccccccbb....",
        ".2222222222222..",
        "................",
        "................",
    ], pal("teal", t="gold", q="pink", G=C.lime2, H=C.lime3), ol=False)
    sparkle(img, 13, 2, big=True, c=C.white, arm=C.pink3)
    outline(img)
    return img


@icon("sym_crown_jackpot")
def sym_crown_jackpot():
    img = S([
        "................",
        "................",
        ".......E........",
        "..d...dcb...d...",
        ".dcb...b...dcb..",
        "..b...ccb...b...",
        "..cb.dccbb.cbb..",
        "..ccdccccbbcbb..",
        "..ccccccccccbb..",
        "..dcGccHccGcba..",
        "..dcccccccccba..",
        "..aaaaaaaaaaaa..",
        "..dddddddddcca..",
        "..bbbbbbbbbbba..",
        "................",
        "................",
    ], pal("gold", q="pink", E=C.white, G=C.red2, H=C.teal2), ol=False)
    sparkle(img, 2, 1)
    sparkle(img, 14, 1)
    outline(img)
    return img


# ================================================================== COINS (tools)

@icon("coin_copper")
def coin_copper():
    return coin_tier(dict(R=C.orng2, r=C.orng1, S=C.orng0, F=C.orng1, L=C.orng2, E=C.orng0, e=C.wood0, x=C.orng0),
                     [".x.", "xxx", ".x."])


TOOL_COIN = [
    "................",
    "................",
    "................",
    "....RRRRRRRr....",
    "..RRRSSSSSSrrr..",
    ".RRSSFFFFFFFLrr.",
    ".RSFFFFFFFFFFLr.",
    ".RSFFFFFFFFFFLr.",
    ".rrLFFFFFFFLLrr.",
    ".ErrLLLLLLLLrre.",
    ".EEErrrrrrrreee.",
    "..EEEEEEeeeeee..",
    "....eeeeeeee....",
    "................",
    "................",
    "................",
]


def coin_tier(cols, emblem=None, reed=None, extra=None):
    img = sprite(TOOL_COIN, dict(cols))
    if reed:
        for y in (10, 11):
            for x in range(2, 14, 2):
                if get(img, x, y)[3] and get(img, x, y) in (cols["E"], cols["e"]):
                    px(img, x, y, reed)
    if emblem:
        h = len(emblem); w = len(emblem[0])
        ox = 8 - (w + 1) // 2 + (0 if w % 2 else 0); oy = 7 - h // 2
        ox = int(7.5 - w / 2 + 0.5)
        for j, row in enumerate(emblem):
            for i, ch in enumerate(row):
                if ch != ".":
                    px(img, ox + i, oy + j, cols.get(ch, {"w": C.white, "t": C.teal2, "T": C.teal3}.get(ch)))
    px(img, 3, 4, C.white); px(img, 4, 3, cols["R"])
    if extra:
        extra(img)
    outline(img)
    return img


@icon("coin_silver")
def coin_silver():
    return coin_tier(dict(R=C.white, r=C.grey4, S=C.ink3, F=C.grey5, L=C.white, E=C.grey4, e=C.ink3, x=C.ink3),
                     ["..x..", ".xxx.", "xxxxx", ".x.x."], reed=C.grey5)


@icon("coin_gold")
def coin_gold():
    return coin_tier(dict(R=C.gold3, r=C.gold1, S=C.gold0, F=C.gold2, L=C.gold3, E=C.gold1, e=C.gold0, x=C.gold0),
                     ["x.x.x", "xxxxx", "xxxxx"], reed=C.gold2,
                     extra=lambda im: sparkle(im, 13, 2))


@icon("coin_platinum")
def coin_platinum():
    return coin_tier(dict(R=C.white, r=C.teal1, S=C.teal0, F=C.teal2, L=C.teal3, E=C.teal1, e=C.teal0, x=C.teal0, o=C.white),
                     ["..x..", ".x.x.", "x.o.x", ".x.x.", "..x.."], reed=C.teal2,
                     extra=lambda im: sparkle(im, 13, 2, arm=C.teal3))


@icon("coin_diamond")
def coin_diamond():
    def ex(im):
        sparkle(im, 13, 1, big=True, arm=C.pink3)
        sparkle(im, 2, 12, arm=C.pink3)
    return coin_tier(dict(R=C.pink3, r=C.pink1, S=C.pink0, F=C.pink2, L=C.pink3, E=C.purp1, e=C.purp0, x=C.teal1),
                     [".TTt.", "TwTtt", ".ttx.", "..x.."], reed=C.purp2, extra=ex)


@icon("coin_laser")
def coin_laser():
    def ex(im):
        sparkle(im, 13, 1, big=True, c=C.lime3, arm=C.lime2)
        px(im, 3, 4, C.lime3)
    return coin_tier(dict(R=C.lime3, r=C.lime2, S=C.ink1, F=C.ink2, L=C.ink3, E=C.lime1, e=C.lime0, x=C.lime2, o=C.lime3),
                     ["...o.", "..oo.", ".xxx.", ".xx..", ".x..."], reed=C.lime3, extra=ex)


# ================================================================== STICKERS

def sticker(inner_rows, palette, holo=((3, 3), (12, 12))):
    """Die-cut sticker: art -> white 1px border -> ink outline. inner art must leave 2px margin."""
    img = sprite(inner_rows, palette) if isinstance(inner_rows, list) else inner_rows
    outline(img, C.white, diagonal=True)
    outline(img)
    for i, (x, y) in enumerate(holo):
        px(img, x, y, C.pink3 if i % 2 == 0 else C.teal3)
    return img


def check16(rows):
    assert len(rows) == 16 and all(len(r) == 16 for r in rows), [len(r) for r in rows]
    return rows


@icon("stk_airfreshener")
def stk_airfreshener():
    rows = check16([
        "................",
        "................",
        "........4.......",
        ".......cdb......",
        "......cdcbb.....",
        ".....cccbbbb....",
        "......cdcbb.....",
        ".....cdccbbb....",
        "....cdcccbbbb...",
        ".....dccbbbb....",
        "....cdcccbbbb...",
        "...ccccccbbbba..",
        ".....aaABaa.....",
        ".......AB.......",
        "................",
        "................",
    ])
    return sticker(rows, pal("lime", s="wood"), holo=((6, 6), (8, 10)))


@icon("stk_hotdog")
def stk_hotdog():
    rows = check16([
        "................",
        "................",
        "....hhhhhh......",
        "...h......h.....",
        "....hhhhhh......",
        "................",
        "..........dc....",
        "........ddcbB...",
        "......ddccbCB...",
        "....ddccbbcBA...",
        "...dccbbbcbAA...",
        "...cCbbcbaAA....",
        "...BCbaaAA......",
        "....aAa.........",
        "................",
        "................",
    ])
    return sticker(rows, pal("cake", s="dog", h=C.gold2), holo=((5, 9), (9, 7)))


@icon("stk_mudflap")
def stk_mudflap():
    rows = check16([
        "................",
        "................",
        "....5wwwww54....",
        "....4444444.....",
        "....2333332.....",
        "....23335w2.....",
        "....2335w52.....",
        "....235w532.....",
        "....25w5332.....",
        "....2333332.....",
        "....2333332.....",
        "....2.2.2.2.....",
        "....1.1.1.1.....",
        "................",
        "................",
        "................",
    ])
    return sticker(rows, pal("chrome"), holo=((6, 9), (9, 4)))


@icon("stk_coyote")
def stk_coyote():
    rows = check16([
        "................",
        "................",
        "................",
        "...d.......d....",
        "...dc.....dcb...",
        "...dcc...dccb...",
        "...dcccccccbb...",
        "..dcwcccccwcbb..",
        "..dccccccccbb...",
        "...dcccccccb....",
        "....dccccbb.....",
        ".....dc1cb......",
        "......cbb.......",
        "................",
        "................",
        "................",
    ])
    return sticker(rows, pal("pink", w=C.lime3), holo=((6, 8), (9, 10)))


@icon("stk_slushie")
def stk_slushie():
    rows = check16([
        "................",
        "..........1.....",
        ".........1......",
        "......dddcc.....",
        ".....dcccccb....",
        "....dcdccccbb...",
        "....EEEEEEEEE...",
        "....GdccccbbE...",
        ".....GcccbbE....",
        ".....GccccbE....",
        ".....GccbbbE....",
        "......GcbbE.....",
        "......GbbbE.....",
        "......EEEEE.....",
        "................",
        "................",
    ])
    return sticker(rows, pal("blue", q="paper", G=C.white, E=C.paper2), holo=((6, 5), (9, 9)))


@icon("stk_dice")
def stk_dice():
    rows = check16([
        "................",
        "................",
        "......4444......",
        ".....4....4.....",
        "....4......4....",
        "..ddddc....4....",
        "..dwccb..ddddc..",
        "..dcwcb..dwcwb..",
        "..dccwb..dcccb..",
        "..bbbba..dwcwb..",
        ".........bbbba..",
        "................",
        "................",
        "................",
        "................",
        "................",
    ])
    out = canvas(16, 16); blit(out, sprite(rows, pal("pink")), 0, 1)
    return sticker(out, {}, holo=((3, 8), (12, 10)))


@icon("stk_pump66")
def stk_pump66():
    rows = check16([
        "................",
        "................",
        "...dc.dcc.cb....",
        "...dcdccccdcb...",
        "...111111111b...",
        "...dcccccccbb...",
        "...dcccccccbb...",
        "...dcccccccbb...",
        "...dcccccccbb...",
        "....dcccccbb....",
        "....dcccccbb....",
        ".....dccccb.....",
        "......dcbb......",
        "................",
        "................",
        "................",
    ])
    img = sprite(rows, pal("cream"))
    six = ["111", "1..", "111", "1.1", "111"]
    for ox in (4, 8):
        for j, row in enumerate(six):
            for i, ch in enumerate(row):
                if ch == "1":
                    px(img, ox + i, 6 + j, C.ink1)
    return sticker(img, {}, holo=((4, 3), (11, 9)))


@icon("stk_vinnie")
def stk_vinnie():
    img = coin_front("chrome", ["x.x", "xx.", "x.x"], r=5.5, cx=8, cy=8)
    sparkle(img, 12, 4)
    return sticker(img, {}, holo=((5, 10), (10, 6)))


@icon("stk_brenda")
def stk_brenda():
    rows = check16([
        "................",
        "................",
        ".......dc.......",
        "......dccb......",
        "......dccb......",
        ".....dccccb.....",
        ".....dDDDCb.....",
        ".....dDBBCb.....",
        ".....dDDDCb.....",
        ".....dccccb.....",
        ".....dccccb.....",
        ".....bbbbba.....",
        "......EEE.......",
        "................",
        "................",
        "................",
    ])
    img = sprite(rows, pal("pink", s="cream", q="purp"))
    # dauber dots
    for (x, y) in ((2, 11), (11, 13), (12, 3)):
        px(img, x, y, C.purp2); px(img, x + 1, y, C.purp2); px(img, x, y + 1, C.purp1); px(img, x + 1, y + 1, C.purp1)
    return sticker(img, {}, holo=((7, 4), (8, 9)))


@icon("stk_sterling")
def stk_sterling():
    rows = check16([
        "................",
        "................",
        "....dddddddc....",
        "....dc333ccb....",
        "....dcccccbb....",
        "....dc3333cb....",
        "....dc33cccb....",
        "....dccccccb....",
        "....dc333ccb....",
        "....dccccccb....",
        "....dc33cccb....",
        "....dccccccb....",
        "....bbbbbbba....",
        "................",
        "................",
        "................",
    ])
    img = sprite(rows, pal("cream"))
    ring(img, 9.0, 8.5, 4.2, C.red1, 1.3)
    line(img, 6, 11, 12, 6, C.red1)
    px(img, 8, 5, C.red2); px(img, 6, 6, C.red2)
    return sticker(img, {}, holo=((3, 3), (12, 12)))


@icon("stk_alien")
def stk_alien():
    rows = check16([
        "................",
        "................",
        "......dddc......",
        "....dddcccbb....",
        "...ddcccccbbb...",
        "...dc11cc11bb...",
        "...dc1w1c1wbb...",
        "....dc11c11b....",
        ".....dccccb.....",
        "......dcbb......",
        "......dccb......",
        "....dccccbbb....",
        "...dcccccbbbb...",
        "................",
        "................",
        "................",
    ])
    return sticker(rows, pal("lime"), holo=((4, 4), (11, 11)))


@icon("stk_crown")
def stk_crown():
    rows = check16([
        "................",
        "................",
        "................",
        "...d...d...d....",
        "...dc.dcb.dcb...",
        "...dcbdcbbdcb...",
        "...dccccccccb...",
        "...dcGccHccGb...",
        "...dccccccccb...",
        "...aaaaaaaaaa...",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
    ])
    img = sprite(rows, pal("gold", G=C.pink2, H=C.teal2))
    out = canvas(16, 16); blit(out, img, 0, 2)
    return sticker(out, {}, holo=((5, 6), (10, 9)))


# ================================================================== ALMANAC

@icon("alm_good_eye")
def alm_good_eye():
    return S([
        "................",
        "................",
        "................",
        ".....dddddc.....",
        "...ddcccccccb...",
        "..dcc2EEE2ccbb..",
        ".dcc2EFFFE2ccbb.",
        "dcc2EFwhFE2ccbba",
        ".dc2EFhhFE2cbba.",
        "..cc2EEEE2ccba..",
        "...bbcccccbbb...",
        ".....bbbbba.....",
        "................",
        "................",
        "................",
        "................",
    ], pal("cream", q="lime", h=C.ink1))


@icon("alm_no_dud")
def alm_no_dud():
    img = S([
        "................",
        "................",
        "................",
        "....DDDDC.......",
        "...DCCCCCB.DDC..",
        "..DDCCCCCCDCCCB.",
        ".DCCCCCCCCCCCCBB",
        ".DCCCCCCCCCCCBBA",
        ".dddddddddddddc.",
        "..bbbbbbbbbbbba.",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
    ], pal("chrome", s="blue", D=C.grey5, C=C.blue3, B=C.blue2, A=C.blue1), ol=False)
    for (x, y) in ((4, 11), (8, 12), (12, 11)):
        px(img, x, y, C.blue2)
    outline(img)
    return img


@icon("alm_jackpot_magnet")
def alm_jackpot_magnet():
    img = S([
        "................",
        "...dcccbbbbb....",
        "..dcbbbbbbbba...",
        "..dcba....bba...",
        "..dcba....bba...",
        "..5ww......54...",
        "..554......44...",
        "................",
        "....F..E..F.....",
        "................",
        "......hhg.......",
        ".....hggfe......",
        ".....hgfge......",
        ".....gffee......",
        "......eee.......",
        "................",
    ], pal("red", t="gold", E=C.teal2, F=C.teal3))
    return img


@icon("alm_golden_foil")
def alm_golden_foil():
    img = S([
        "................",
        "................",
        "...dddddddddc...",
        "..dccccccccccb..",
        "..dcgchccccccb..",
        "..dchcccccFcbb..",
        "..dccccccFHFbb..",
        "..dcccccccFcbb..",
        "..dccEcccccccb..",
        "..dcEHEccccccb..",
        "..dccEcccchcbb..",
        "..dccccccccgcb..",
        "..cbbbbbbbbbba..",
        "................",
        "................",
        "................",
    ], pal("gold", t="pink", q="teal", h=C.pink3, g=C.pink2, H=C.white), ol=False)
    outline(img)
    return img


@icon("alm_night_crew")
def alm_night_crew():
    img = S([
        "................",
        "....ddc.........",
        "...dcb..........",
        "..dcb...........",
        "..dcb...........",
        "..dcb.....c.....",
        "..dccb...cdc....",
        "...dccbbbbc.....",
        "....dcbbba......",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
    ], pal("gold"), ol=False)
    out = canvas(16, 16)
    blit(out, img, 0, 0)
    # tiny cog bottom right (auto)
    cog = [".a.a.", "aBBBa", ".BkB.", "aBBBa", ".a.a."]
    for j, row in enumerate(cog):
        for i, ch in enumerate(row):
            if ch != ".":
                px(out, 9 + i, 9 + j, {"a": C.grey4, "B": C.grey5, "k": C.ink2}[ch])
    outline(out)
    return out


@icon("alm_turbo_rollers")
def alm_turbo_rollers():
    return S([
        "................",
        "................",
        "................",
        "....ddddddddc...",
        "...dcbcbcbcbcb..",
        "...cbbbbbbbbba..",
        "................",
        "4444..ddddddddc.",
        ".....dcbcbcbcbcb",
        "44...cbbbbbbbbba",
        "................",
        "...ddddddddc....",
        "..dcbcbcbcbcb...",
        "..cbbbbbbbbba...",
        "................",
        "................",
    ], pal("red"))


@icon("alm_jumbo_hopper")
def alm_jumbo_hopper():
    return S([
        "................",
        "....AAAAAAA.....",
        "...ABBBBBBBA....",
        ".dddddddddddc...",
        ".dcccccccccccb..",
        "..dccccccccbb...",
        "..dcccccccccb...",
        "...dcccccccb....",
        "....dcccccb.....",
        ".....dcccb......",
        "......dcb.......",
        "......dcb.......",
        "......bba.......",
        "................",
        "................",
        "................",
    ], pal("orng", s="cream"))


@icon("alm_auto_magnet")
def alm_auto_magnet():
    img = S([
        "................",
        "................",
        "................",
        "....ddcccbb.....",
        "...dcbbbbbba....",
        "..dcba....bba...",
        "..dcb......ba...",
        "..55.......44...",
        "..55.......44...",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
    ], pal("red"), ol=False)
    # pulse arcs below
    for (x, y) in ((4, 11), (5, 12), (6, 12), (7, 12), (8, 12), (9, 12), (10, 11)):
        px(img, x, y, C.teal2)
    for (x, y) in ((6, 10), (7, 10), (8, 10)):
        px(img, x, y, C.teal3)
    outline(img)
    return img


@icon("alm_heirloom_coin")
def alm_heirloom_coin():
    img = coin_front("chrome", ["x.x", "xxx", ".x."], r=6.0, cx=7.0, cy=7.0)
    # ribbon tag
    for (x, y, c) in ((11, 10, C.red2), (12, 11, C.red2), (13, 12, C.red1), (12, 13, C.red1), (13, 14, C.red0), (14, 13, C.red0), (11, 12, C.red1)):
        px(img, x, y, c)
    outline(img)
    return img


@icon("alm_wide_swipe")
def alm_wide_swipe():
    # coin with "expand" corner brackets: bigger scratch radius
    img = coin_front("orng", [".x.", "xxx", ".x."], r=3.9, cx=8.0, cy=8.0, glint=False)
    px(img, 6, 6, C.gold3)
    for (sx, sy) in ((1, 1), (14, 1), (1, 14), (14, 14)):
        dx = 1 if sx == 1 else -1
        dy = 1 if sy == 1 else -1
        for i in range(3):
            px(img, sx + dx * i, sy, C.lime2)
            px(img, sx, sy + dy * i, C.lime2)
        px(img, sx, sy, C.lime3)
    outline(img)
    return img


@icon("alm_laser_edge")
def alm_laser_edge():
    return S([
        "................",
        "................",
        "...d.d.d.d.d....",
        "..dcdcdcdcdcd...",
        "..dccccccccccb..",
        "..dcccccccccbb..",
        "..dccccccccbbb..",
        "..ccbbbbbbbbba..",
        "..baaaaaaaaaaa..",
        "................",
        "....EFGGGGFE....",
        "................",
        "................",
        "................",
        "................",
        "................",
    ], pal("chrome", q="lime"))


@icon("alm_strip_master")
def alm_strip_master():
    return S([
        "................",
        "..cdc......dc...",
        ".c..cb....dcb...",
        ".c..cb...dcb....",
        "..cbbcb.dcb.....",
        "......cdcb......",
        ".......4b.......",
        "......dcbcb.....",
        "..cbbcb..dcb....",
        ".c..cb....dcb...",
        ".c..cb.....db...",
        "..cbb.......b...",
        "................",
        "................",
        "................",
        "................",
    ], pal("pink", d=C.grey5, b=C.grey4)  # handles pink c, blades chrome
               | {"c": C.pink2, "b": C.grey4, "d": C.white})


@icon("alm_sal_discount")
def alm_sal_discount():
    return S([
        "................",
        "................",
        "................",
        "......ddddddddc.",
        ".....dccccccccb.",
        "....dcccAAccAcb.",
        "...dc..cAAcAccb.",
        "..dcc..cccAcccb.",
        "...dcccccAcAAcb.",
        "....dcccAccAAcb.",
        ".....bbbbbbbbba.",
        "................",
        "................",
        "................",
        "................",
        "................",
    ], pal("lime", A=C.lime0))


@icon("alm_fast_mastery")
def alm_fast_mastery():
    img = S([
        "................",
        "................",
        "..dddddddddc....",
        ".dccccccccccb...",
        ".dcAAAAAAAAcb...",
        ".dcccccccccbb...",
        ".dcAAAAAAcccb...",
        ".dccccccccccb...",
        ".dcAAAAAccccb...",
        ".dcccccccccbb...",
        ".bbbbbbbbbbba...",
        "................",
        "................",
        "................",
        "................",
        "................",
    ], pal("cream", s="blue"), ol=False)
    # lightning bolt top right
    for (x, y, c) in ((12, 3, C.gold3), (11, 4, C.gold2), (12, 4, C.gold2), (10, 5, C.gold2), (11, 5, C.gold2), (12, 5, C.gold2), (13, 5, C.gold2),
                      (12, 6, C.gold2), (11, 7, C.gold1), (13, 4, C.gold2), (14, 3, C.gold3), (13, 3, C.gold3)):
        px(img, x, y, c)
    outline(img)
    return img


@icon("alm_bobble_blessing")
def alm_bobble_blessing():
    # Coyote Shrine: a haloed bobble-coyote head on its spring
    return S([
        "................",
        "....hhhhhhh.....",
        "...h.......h....",
        "...dhhhhhhhd....",
        "...dc.....dcb...",
        "...dcc...dccb...",
        "...dcccccccbb...",
        "..dc1cccc1cbb...",
        "..dccccccccbb...",
        "...dcccccccb....",
        "....dcc1cbb.....",
        "......cbb.......",
        ".......4........",
        "......545.......",
        "....AAAAAAA.....",
        "................",
    ], pal("wood", s="purp", d=C.paper1, c=C.wood3, b=C.wood2, a=C.wood1, h=C.gold2, A=C.purp2))


@icon("alm_syndicate_override")
def alm_syndicate_override():
    img = S([
        "................",
        "................",
        "......dddc......",
        ".....dcccb......",
        ".....dcccb......",
        "......dcb.......",
        "......dcb.......",
        "...dddddddcc....",
        "..dccccccccbb...",
        "..cbbbbbbbbba...",
        "..AAAAAAAAAAA...",
        "..ABBBBBBBBBA...",
        "................",
        "................",
        "................",
        "................",
    ], pal("ink", s="red", d=C.ink3, c=C.ink2, b=C.ink2, a=C.ink1), ol=False)
    sparkle(img, 13, 3, big=True)
    outline(img)
    return img


# ================================================================== UI GLYPHS 12x12

def G(rows, palette):
    return S(rows, palette, size=12)


@icon("ico_lock")
def ico_lock():
    return G([
        "............",
        "....dcb.....",
        "...dc.cb....",
        "...c...b....",
        "..dddddcc...",
        "..dccccbb...",
        "..dcc1cbb...",
        "..dcc1cbb...",
        "..cbbbbba...",
        "...aaaaa....",
        "............",
        "............",
    ], pal("gold"))


@icon("ico_gear")
def ico_gear():
    return G([
        "............",
        ".....dc.....",
        "..dc.dc.cb..",
        "..ddcccccb..",
        "...dcbbcb...",
        ".ddcb..bcbb.",
        ".ccbb..bbaa.",
        "...cbbbba...",
        "..cbbbbbaa..",
        "..ba.ba.aa..",
        ".....ba.....",
        "............",
    ], pal("chrome"))


@icon("ico_cash")
def ico_cash():
    return G([
        "............",
        "............",
        "............",
        ".dddddddddc.",
        ".dccbbbbccb.",
        ".dcbcdccbcb.",
        ".dcbcccbbcb.",
        ".dccbbbbccb.",
        ".bbbbbbbbba.",
        "............",
        "............",
        "............",
    ], pal("lime"))


@icon("ico_stamp")
def ico_stamp():
    # prestige "lucky stamp": perforated postage stamp with a gold star
    return G([
        "............",
        ".d.d.d.d.d..",
        "..ccccccccc.",
        ".dccccgcccb.",
        "..cccgggccc.",
        ".dcgggggggb.",
        "..ccgggggcc.",
        ".dccggcggcb.",
        "..ccccccccc.",
        ".bbbbbbbbbb.",
        "..b.b.b.b.b.",
        "............",
    ], pal("purp", g=C.gold2))


@icon("ico_ticket")
def ico_ticket():
    return G([
        "............",
        "............",
        "............",
        ".dddddcddcd.",
        ".dcccccbccb.",
        "..ccccccccb.",
        "..ccccccccb.",
        ".dcccccbccb.",
        ".bbbbbbabba.",
        "............",
        "............",
        "............",
    ], pal("pink"))


@icon("ico_scissors")
def ico_scissors():
    return G([
        "............",
        ".dc......dc.",
        ".ddc....dcb.",
        "..ddc..dcb..",
        "...ddcdcb...",
        "....d4cb....",
        "...ccb.bc...",
        "..cbcb.bcbc.",
        ".cb.cb.bc.cb",
        ".cbcb...bcbc",
        "..bb.....bb.",
        "............",
    ], pal("chrome") | {"c": C.pink2, "b": C.pink1})


@icon("ico_magnet")
def ico_magnet():
    return G([
        "............",
        "...dcccbb...",
        "..dcbbbbba..",
        ".dcb....bba.",
        ".dcb....bba.",
        ".dcb....bba.",
        ".55w....554.",
        ".455....444.",
        "............",
        "............",
        "............",
        "............",
    ], pal("red"))


@icon("ico_coin")
def ico_coin():
    img = coin_front("gold", EMB_STAR3, r=5.4, cx=6.0, cy=6.0, img=canvas(12, 12))
    outline(img)
    return img


@icon("ico_arrow_right")
def ico_arrow_right():
    return G([
        "............",
        "............",
        "......dc....",
        "......dcc...",
        ".ddddddccc..",
        ".dccccccccb.",
        ".bbbbbbbbba.",
        "......bba...",
        "......ba....",
        "............",
        "............",
        "............",
    ], pal("chrome", c=C.white, b=C.grey5, a=C.grey4, d=C.white))


@icon("ico_arrow_left")
def ico_arrow_left():
    img = ico_arrow_right()
    return flip_h(img)


@icon("ico_check")
def ico_check():
    return G([
        "............",
        "............",
        ".........dc.",
        "........dcb.",
        ".dc....dcb..",
        ".dcc..dcb...",
        "..dccdcb....",
        "...dccb.....",
        "....cb......",
        "............",
        "............",
        "............",
    ], pal("lime"))


@icon("ico_cross")
def ico_cross():
    return G([
        "............",
        "............",
        ".dc.....dc..",
        ".dcc...dcb..",
        "..dcc.dcb...",
        "...dccbb....",
        "...dcbcb....",
        "..dcb.bcb...",
        ".dcb...bcb..",
        ".cb.....ba..",
        "............",
        "............",
    ], pal("red"))


@icon("ico_star")
def ico_star():
    return G([
        "............",
        ".....dc.....",
        ".....dc.....",
        "....dccb....",
        ".dddcccbbbb.",
        "..dcccccbb..",
        "...dcccbb...",
        "...dccbbb...",
        "..dcb..bba..",
        "..ba....aa..",
        "............",
        "............",
    ], pal("gold"))


@icon("ico_sound")
def ico_sound():
    return G([
        "............",
        "......c.....",
        ".....dc..c..",
        "....dcc...c.",
        ".dddccc.c.c.",
        ".dcccbc.c.c.",
        ".cbbbbc.c.c.",
        "....cbc...c.",
        ".....bc..c..",
        "......a.....",
        "............",
        "............",
    ], pal("chrome", c=C.grey5, b=C.grey4, a=C.ink3, d=C.white))


@icon("ico_music")
def ico_music():
    return G([
        "............",
        ".....ddddc..",
        ".....dbbbc..",
        ".....d...c..",
        ".....d...c..",
        ".....d...c..",
        "..dcbd.dcbc.",
        ".dccbb.dccb.",
        ".cbbba.cbba.",
        "..aaa...aa..",
        "............",
        "............",
    ], pal("pink"))


@icon("ico_gamepad")
def ico_gamepad():
    return G([
        "............",
        "............",
        "............",
        "..ddddddcc..",
        ".dccccccccb.",
        "dc5cccccjcbb",
        "d555cccjcjbb",
        "dc5cccccjcbb",
        "dcccbbbbccba",
        ".bbba..abba.",
        "............",
        "............",
    ], pal("purp", j=C.pink2))


@icon("ico_touch")
def ico_touch():
    return G([
        "............",
        "...dc.......",
        "..dccb......",
        "..dccbcc....",
        "..dccdccbc..",
        "..dccdccdcb.",
        ".ddccccccbb.",
        ".dccccccccb.",
        "..dcccccccb.",
        "...dccccbb..",
        "....cbbba...",
        "............",
    ], pal("skin"))


@icon("ico_keyboard")
def ico_keyboard():
    return G([
        "............",
        "............",
        "............",
        ".dddddddddc.",
        ".d5d5d5d5bb.",
        ".dcccccccbb.",
        ".d5d5d5d5bb.",
        ".dc55555cbb.",
        ".bbbbbbbbba.",
        "............",
        "............",
        "............",
    ], pal("ink", d=C.ink3, c=C.ink2, b=C.ink2, a=C.ink1))


@icon("ico_eye")
def ico_eye():
    return G([
        "............",
        "............",
        "............",
        "....dddc....",
        "..ddcEEcbb..",
        ".dcEEFwFEbb.",
        ".dcEEF1FEcba",
        "..bccEEcbb..",
        "....bbba....",
        "............",
        "............",
        "............",
    ], pal("cream", q="teal"))


@icon("ico_book")
def ico_book():
    return G([
        "............",
        "............",
        ".ddddcddddc.",
        ".dDDDcdDDDc.",
        ".dcccccDccb.",
        ".dDDDcdDDDb.",
        ".dcccccccbb.",
        ".dDDDcdDDDb.",
        ".bbbbcbbbbb.",
        ".AAAAAAAAAA.",
        "............",
        "............",
    ], pal("cream", s="red", D=C.paper2))


# ================================================================== run

GROUPS = {
    "symbols": [k for k in ICONS if k.startswith("sym_")],
    "coins": [k for k in ICONS if k.startswith("coin_")],
    "stickers": [k for k in ICONS if k.startswith("stk_")],
    "almanac": [k for k in ICONS if k.startswith("alm_")],
    "ui": [k for k in ICONS if k.startswith("ico_")],
}


def sheet_on(keys, path, bg, cell=96, cols=10):
    contact_sheet(keys, path, cell=cell, cols=cols, bg=bg)


def onex_sheet(keys, path, bgs=(C.ink1, C.paper0, C.felt2)):
    """1x and 2x strip on several backgrounds — the honest readability test."""
    n = len(keys)
    cols = 14
    rows = (n + cols - 1) // cols
    W = cols * 20
    H = rows * 20
    out = Image.new("RGBA", (W * 3, H * len(bgs)), C.clear)
    for bi, bg in enumerate(bgs):
        strip = Image.new("RGBA", (W, H), bg)
        for i, k in enumerate(keys):
            im = Image.open(os.path.join(ART_DIR, f"{k}.png")).convert("RGBA")
            r, c = divmod(i, cols)
            strip.alpha_composite(im, (c * 20 + 2, r * 20 + 2))
        out.alpha_composite(scale(strip, 3), (0, bi * H * 3))
    out.save(path)


def main(only=None):
    for k, fn in ICONS.items():
        if only and not any(k.startswith(o) for o in only):
            continue
        img = fn()
        size = 12 if k.startswith("ico_") else 16
        assert img.size == (size, size), (k, img.size)
        # hard alpha & palette
        bad = palette_check(img, k)
        assert not bad, k
        save_art(img, k)
    prev = os.path.join(HERE, "preview")
    for g, keys in GROUPS.items():
        if only and not any(keys and keys[0].startswith(o) for o in only):
            continue
        sheet_on(keys, os.path.join(prev, f"sheet_icons_{g}.png"), C.felt2)
        sheet_on(keys, os.path.join(prev, f"sheet_icons_{g}_cream.png"), C.paper0)
        onex_sheet(keys, os.path.join(prev, f"sheet_icons_{g}_1x.png"))
    print(f"icons: {len(ICONS)} assets")


if __name__ == "__main__":
    main(sys.argv[1:] or None)

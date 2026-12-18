"""Station pack: gas-station interior + title exterior backgrounds, the floor cast (Sal, Brenda,
Vinnie, Sterling, Player walk cycle) and the dialogue portraits.

Run:  python3 tools/pixel/packs/station.py
Deterministic; re-runnable.
"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from pixlib import *  # noqa

PREV = os.path.join(PREVIEW_DIR)

# =====================================================================================
# helpers
# =====================================================================================

def G(rows, pal):
    """ASCII grid -> sprite (rows padded to equal width). Palette letters per call."""
    w = max(len(r) for r in rows)
    base = {".": C.clear}
    base.update(pal)
    img = canvas(w, len(rows))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in ". ":
                continue
            px(img, x, y, base[ch])
    return img


def shade(L, lo=None, hi=None, lo_w=1, hi_w=1, lo_bottom=True):
    """Directional form shading on a single-part layer: light from top-left.
    lo on right (+bottom) edge band, hi on left/top 1px band."""
    w, h = L.size
    src = L.copy().load()
    pix = L.load()

    def on(x, y):
        return 0 <= x < w and 0 <= y < h and src[x, y][3] > 0

    for y in range(h):
        for x in range(w):
            if not on(x, y):
                continue
            if lo is not None:
                edge_r = any(not on(x + d, y) for d in range(1, lo_w + 1))
                edge_b = lo_bottom and not on(x, y + 1)
                if edge_r or edge_b:
                    pix[x, y] = lo
                    continue
            if hi is not None:
                if any(not on(x - d, y) for d in range(1, hi_w + 1)) or not on(x, y - 1):
                    pix[x, y] = hi


class Fig:
    """Layered figure builder. Parts are painted back-to-front; each part may get form shading and an
    inner edge line (darker ramp, not ink). Final silhouette gets the ink outline."""

    def __init__(self, w=32, h=56):
        self.w, self.h = w, h
        self.img = canvas(w, h)

    def part(self, fn, base, lo=None, hi=None, edge=None, lo_w=1, hi_w=1, lo_bottom=True):
        L = canvas(self.w, self.h)
        fn(L, base)
        shade(L, lo, hi, lo_w, hi_w, lo_bottom)
        if edge is not None:
            # edge only where it lands on something already painted (separates overlapping parts)
            E = L.copy()
            outline(E, edge)
            mask = E.load()
            under = self.img.load()
            for y in range(self.h):
                for x in range(self.w):
                    if mask[x, y] == edge and L.getpixel((x, y))[3] == 0 and under[x, y][3] == 0:
                        mask[x, y] = C.clear
            L = E
        self.img.alpha_composite(L)
        return L

    def stamp(self, spr, x, y):
        self.img.alpha_composite(spr, (x, y))

    def p(self, x, y, c):
        px(self.img, x, y, c)

    def done(self, ink=True):
        if ink:
            outline(self.img)
        return self.img


def shift(img, dx, dy, rows=None):
    """Move pixels; if rows=(y0,y1) only that band moves (for breathing)."""
    out = canvas(img.width, img.height)
    if rows is None:
        out.alpha_composite(img, (dx, dy))
        return out
    y0, y1 = rows
    top = img.crop((0, y0, img.width, y1))
    rest = img.copy()
    ImageDraw.Draw(rest).rectangle([0, y0, img.width, y1 - 1], fill=C.clear)
    out.alpha_composite(rest)
    out.alpha_composite(top, (dx, y0 + dy))
    return out


def recolor(img, mapping):
    pix = img.load()
    for y in range(img.height):
        for x in range(img.width):
            c = pix[x, y]
            if c in mapping:
                pix[x, y] = mapping[c]
    return img


def poly_(L, pts, c):
    poly(L, pts, c)


def stripe_on(L, base, color, ys, x0=0, x1=None):
    x1 = L.width if x1 is None else x1
    for y in ys:
        for x in range(x0, x1):
            if get(L, x, y)[3] > 0:
                px(L, x, y, color)


# skin palette letters shared by head grids
SK = {"s": C.skin2, "S": C.skin3, "t": C.skin1, "n": C.skin0, "k": C.ink, "K": C.ink1, "e": C.white}


# =====================================================================================
# SAL — weary, kind, walrus mustache, green visor, striped polo, coffee mug
# =====================================================================================

SAL_HEAD = [
    "......tssst.........",
    "....tsSSsssst.......",
    "...tsSSsssssst......",
    "...tsSsssssssss.....",
    "..wvvvvvvvvvvVVVVVV.",
    "..wwwwwwwwwwwvvvvvvv",
    ".hhgtttttttHHHHt....",
    ".hHgsssssssnHHns....",
    ".hHgstnssssekss.....",
    ".hhgsttssssekSSs....",
    "..hgsssssssttSSSs...",
    "..hgssssssssmmsRsn..",
    "..gtssrssmmmmmmmmn..",
    "...tsssmmmMMMMMmmm..",
    "...ttssMMMMMMMMMMMm.",
    "....tttMMtnnnttMM...",
    ".....tttttttttttt...",
    "......tnnnnnnn......",
]
SAL_PAL = dict(SK, w=C.lime0, v=C.lime1, V=C.lime2, h=C.grey4, H=C.grey5, g=C.ink3, r=C.red3, R=C.red3,
               m=C.grey5, M=C.grey4)


def sal_fig(frame=0):
    F = Fig()
    blink = frame == 1
    # back arm sliver
    F.part(lambda L, c: rect(L, 7, 22, 3, 9, c), C.gold1, lo=C.gold0)
    # legs
    F.part(lambda L, c: rect(L, 11, 38, 5, 14, c), C.wood0)
    F.part(lambda L, c: rect(L, 16, 38, 5, 14, c), C.wood1, lo=C.wood0, hi=C.wood2, edge=C.wood0)
    # shoes
    F.part(lambda L, c: (rect(L, 10, 51, 6, 4, c)), C.ink1, hi=C.ink2)
    F.part(lambda L, c: (rect(L, 16, 51, 7, 4, c), px(L, 22, 51, C.clear)), C.ink1, hi=C.ink2, edge=C.ink)
    # torso / pot belly polo
    def torso(L, c):
        poly(L, [(9, 19), (20, 19), (22, 22), (24, 26), (25, 30), (25, 34), (23, 38), (10, 38), (8, 31), (8, 22)], c)
    T = canvas(32, 56)
    torso(T, C.gold2)
    stripe_on(T, C.gold2, C.wood1, [23, 27, 31, 35])
    shade(T, lo=None, hi=None)
    # shading: right band darker
    pix = T.load()
    for y in range(56):
        for x in range(32):
            if pix[x, y][3] == 0:
                continue
            r_edge = get(T, x + 1, y)[3] == 0 or get(T, x + 2, y)[3] == 0
            if r_edge:
                pix[x, y] = C.gold1 if pix[x, y] == C.gold2 else C.wood0
            elif get(T, x - 1, y)[3] == 0 and pix[x, y] == C.gold2:
                pix[x, y] = C.gold3
    F.img.alpha_composite(T)
    # belt
    F.part(lambda L, c: rect(L, 10, 37, 14, 2, c), C.ink1)
    F.p(21, 37, C.gold2); F.p(22, 37, C.gold3); F.p(21, 38, C.gold1); F.p(22, 38, C.gold2)
    # collar
    F.part(lambda L, c: (poly(L, [(12, 18), (15, 21), (18, 18), (19, 20), (16, 23), (14, 23), (11, 20)], c)),
           C.paper0, lo=C.paper2)
    F.p(15, 24, C.paper2); F.p(15, 26, C.paper2)
    # front arm: sleeve + forearm forward holding mug
    F.part(lambda L, c: poly(L, [(15, 20), (19, 20), (20, 26), (16, 27)], c), C.gold2, lo=C.gold1, hi=C.gold3, edge=C.gold0)
    F.p(16, 23, C.wood1); F.p(17, 23, C.wood1); F.p(18, 23, C.wood1); F.p(19, 23, C.wood0)
    F.part(lambda L, c: (rect(L, 16, 27, 4, 3, c), rect(L, 19, 28, 4, 3, c)), C.skin2, lo=C.skin1, hi=C.skin3, edge=C.skin0)
    # mug
    def mug(L, c):
        rect(L, 22, 24, 5, 7, c)
    F.part(mug, C.red1, lo=C.red0, hi=C.red2, edge=C.red0)
    F.p(23, 24, C.wood0); F.p(24, 24, C.wood0); F.p(25, 24, C.wood0)  # coffee
    for (x, y) in ((23, 26), (25, 26), (23, 27), (24, 27), (25, 27), (24, 28)):
        F.p(x, y, C.white)  # heart logo
    # fingers over mug
    F.p(22, 28, C.skin2); F.p(22, 29, C.skin1)
    # head
    hd = G(SAL_HEAD, SAL_PAL)
    if blink:
        for (x, y) in ((11, 8), (12, 8), (13, 8)):
            px(hd, x, y, C.skin2)
        for (x, y) in ((11, 9), (12, 9), (13, 9)):
            px(hd, x, y, C.skin0)
    F.stamp(hd, 5, 1)
    img = F.done()
    if frame == 1:
        # steam curl above the mug
        for (x, y) in ((24, 21), (25, 20), (25, 19), (24, 18)):
            px(img, x, y, C.grey5)
    return img


# =====================================================================================
# PLAYER — broke road-tripper, beanie, denim jacket, sherpa collar
# =====================================================================================

PLAYER_HEAD = [
    "........rrrrr.......",
    "......rRRrrrrr......",
    ".....rRrrrrrrrrr....",
    "....rRrrrrrrrrrrr...",
    "....rrrrrrrrrrrrr...",
    "...XxXxXxXxXxXxXxX..",
    "...XxXxXxXxXxXxXxX..",
    "..hhhtsssssshhhhhh..",
    "..hhhssssssssshbhh..",
    "...hhsttssssbbsshh..",
    "...hhsntsssseksss...",
    "....hsttsssseksSs...",
    ".....ssssssssssssn..",
    ".....tssssccsssss...",
    ".....tsssssssnnks...",
    "......tssssssssst...",
    ".......ttttttttt....",
    "........nnnnnn......",
]
PLAYER_PAL = dict(SK, c=C.red3, r=C.red1, R=C.red2, X=C.red0, x=C.red1, h=C.wood1, b=C.wood0)


def player_upper(F, arm_phase=0, breathe=0):
    """Torso, arms, head of the player. arm_phase: -1 front arm back, 0 neutral, 1 front arm forward."""
    dy = breathe
    # bedroll on top of the backpack
    F.part(lambda L, c: rrect(L, 3, 16 + dy, 8, 5, c, 2), C.lime1, lo=C.lime0, hi=C.lime2)
    F.p(6, 17 + dy, C.wood1); F.p(6, 18 + dy, C.wood1); F.p(6, 19 + dy, C.wood1)
    # backpack
    F.part(lambda L, c: rrect(L, 4, 20 + dy, 7, 13, c, 1), C.orng1, lo=C.orng0, hi=C.orng2, edge=C.orng0)
    F.part(lambda L, c: rect(L, 4, 26 + dy, 4, 5, c), C.orng1, lo=C.orng0, edge=C.orng0)
    F.p(5, 27 + dy, C.gold2)
    # back arm
    ax = {-1: 2, 0: 0, 1: -2}[arm_phase]
    F.part(lambda L, c: poly(L, [(10, 21 + dy), (13, 21 + dy), (13 - ax, 33 + dy), (10 - ax, 33 + dy)], c), C.blue1, lo=C.blue0)
    F.part(lambda L, c: rect(L, 10 - ax, 33 + dy, 3, 2, c), C.skin1)
    # torso jacket
    def jacket(L, c):
        poly(L, [(10, 19 + dy), (20, 19 + dy), (22, 23 + dy), (22, 35), (10, 35), (10, 23 + dy)], c)
    F.part(jacket, C.blue2, lo=C.blue1, hi=C.blue3, lo_w=2)
    # tee showing in the open front
    F.part(lambda L, c: poly(L, [(19, 21 + dy), (21, 21 + dy), (21, 34), (20, 34)], c), C.gold2, lo=C.gold1)
    # jacket hem band
    for x in range(10, 23):
        if get(F.img, x, 34) in (C.blue1, C.blue2, C.blue3):
            F.p(x, 34, C.blue1)
    # backpack strap over shoulder
    F.part(lambda L, c: poly(L, [(12, 19 + dy), (14, 19 + dy), (14, 30 + dy), (12, 30 + dy)], c), C.orng0)
    # sherpa collar
    F.part(lambda L, c: poly(L, [(11, 18 + dy), (17, 18 + dy), (20, 20 + dy), (17, 21 + dy), (11, 20 + dy)], c),
           C.paper1, lo=C.paper2, hi=C.paper0)
    # front arm
    fx = {-1: -3, 0: 0, 1: 3}[arm_phase]
    F.part(lambda L, c: poly(L, [(14, 21 + dy), (18, 21 + dy), (18 + fx, 32 + dy), (15 + fx, 32 + dy)], c),
           C.blue2, lo=C.blue1, hi=C.blue3, edge=C.blue0)
    F.part(lambda L, c: hline(L, 15 + fx, 31 + dy, 4, c), C.blue1)
    F.part(lambda L, c: rect(L, 15 + fx, 32 + dy, 3, 3, c), C.skin2, lo=C.skin1, edge=C.skin0)
    # head
    F.stamp(G(PLAYER_HEAD, PLAYER_PAL), 4, 1 + dy)


def player_legs(F, pose):
    """pose: 'stand', 'c1' (contact, front leg forward), 'p1' (passing), 'c2', 'p2'."""
    jeans, jlo, jhi = C.blue1, C.blue0, C.blue2
    def leg(L, c, x0, y0, x1, y1, w=4):
        poly(L, [(x0, y0), (x0 + w - 1, y0), (x1 + w - 1, y1), (x1, y1)], c)
    def shoe(L, c, x, y, flip=False):
        rect(L, x, y, 6, 3, c)
    # (back hip x, back foot x, front hip x, front foot x, lift_back, lift_front)
    cfg = {
        "stand": (11, 11, 16, 16, 0, 0),
        "c1": (12, 8, 15, 20, 0, 0),
        "p1": (12, 13, 15, 14, 2, 0),
        "c2": (12, 19, 15, 9, 0, 0),
        "p2": (12, 14, 15, 13, 0, 2),
    }[pose]
    bh, bf, fh, ff, lb, lf = cfg
    F.part(lambda L, c: leg(L, c, bh, 35, bf, 51 - lb), C.blue0)
    F.part(lambda L, c: (rect(L, bf, 51 - lb, 6, 3, c), hline(L, bf, 53 - lb, 6, C.white)), C.red0)
    F.part(lambda L, c: leg(L, c, fh, 35, ff, 51 - lf), jeans, lo=jlo, hi=jhi, edge=C.blue0)
    def fshoe(L, c):
        rect(L, ff, 51 - lf, 6, 3, c)
        px(L, ff + 5, 51 - lf, C.clear)
        hline(L, ff, 53 - lf, 6, C.white)
        px(L, ff + 5, 53 - lf, C.grey5)
    F.part(fshoe, C.red1, hi=C.red2, edge=C.ink)


def player_fig(kind="idle", n=0):
    F = Fig()
    if kind == "idle":
        player_legs(F, "stand")
        player_upper(F, 0, breathe=n)
    else:
        pose = ["c1", "p1", "c2", "p2"][n]
        arm = [-1, 0, 1, 0][n]
        low = [1, 0, 1, 0][n]  # contact frames: hips drop 1px
        player_legs(F, pose)
        player_upper(F, arm, low)
        return F.done()
    return F.done()


# =====================================================================================
# BRENDA — bingo queen: towering pink beehive, cat-eye glasses, leopard blouse, dauber
# =====================================================================================

BRENDA_HEAD = [
    "........................",
    ".......pPPPPpppppp......",
    "......pPPPPPpppppppp....",
    ".....pPPPpppppppppppq...",
    ".....pPPpppqqqppppppqq..",
    "....pPPppppppqpppppppq..",
    "....pPpppppppqpppppppqq.",
    "....pPppqqqpppppqqqpppq.",
    "....ppppppqpppppppqppqq.",
    "....pppppqppppppppqppqq.",
    "....ppppppppqqqppppppqq.",
    "....qpppppppppqpppppqq..",
    "....qqppppppppqppppqqq..",
    "....pppqpppsssssssppp...",
    "....ppppqsssssssssqp....",
    "....pppppssssssssssssb..",
    "....ppppttssbbbbbbbbb...",
    "....ppptttssbeeekeb.....",
    "....ppyttsssbeeekeb.....",
    "....ppyYtssssbbbbbsSs...",
    ".....pyttsccssssssssn...",
    ".....yYtssccssssssss....",
    "......yttssssssrrrs.....",
    ".......ttsssssssRs......",
    "........tttssssss.......",
    ".........ttttttt........",
]
BRENDA_PAL = dict(SK, p=C.pink2, P=C.pink3, q=C.pink1, b=C.purp1, y=C.gold2, Y=C.gold1,
                  c=C.red3, r=C.red1, R=C.red0)


def brenda_fig(frame=0):
    F = Fig()
    up = 1 if frame == 1 else 0
    # legs: purple capris, bare shins, pink fuzzy slippers
    F.part(lambda L, c: rect(L, 12, 41, 4, 8, c), C.purp0)
    F.part(lambda L, c: rect(L, 16, 41, 4, 8, c), C.purp1, lo=C.purp0, hi=C.purp2, edge=C.purp0)
    F.part(lambda L, c: rect(L, 12, 48, 4, 4, c), C.skin1)
    F.part(lambda L, c: rect(L, 16, 48, 4, 4, c), C.skin2, lo=C.skin1, edge=C.skin0)
    F.part(lambda L, c: rect(L, 11, 51, 6, 4, c), C.pink1)
    F.part(lambda L, c: (rect(L, 16, 51, 7, 4, c), hline(L, 16, 51, 6, C.pink3)), C.pink2, lo=C.pink1, edge=C.pink0)
    # back arm: fist on hip (akimbo)
    F.part(lambda L, c: poly(L, [(9, 27), (12, 27), (8, 32), (11, 37), (9, 38), (5, 32)], c), C.gold1, lo=C.gold0)
    F.part(lambda L, c: rect(L, 9, 36, 3, 3, c), C.skin1)
    # leopard blouse torso (round, matronly)
    def blouse(L, c):
        poly(L, [(11, 25), (19, 25), (22, 28), (23, 34), (22, 41), (10, 41), (9, 34), (9, 28)], c)
    F.part(blouse, C.gold2, lo=C.gold1, hi=C.gold3, lo_w=2)
    # leopard rosettes: little open C clusters in dark wood
    for (x, y) in ((11, 29), (15, 28), (19, 30), (13, 33), (17, 34), (11, 37), (15, 38), (20, 37)):
        for dx, dy in ((0, 0), (1, 0), (0, 1)):
            if get(F.img, x + dx, y + dy) in (C.gold2, C.gold3, C.gold1):
                F.p(x + dx, y + dy, C.wood1)
        if get(F.img, x + 1, y + 1) in (C.gold2, C.gold1):
            F.p(x + 1, y + 1, C.orng1)
    # waist sash
    F.part(lambda L, c: rect(L, 10, 40, 13, 2, c), C.pink1)
    # pearls
    for x, y in ((13, 26), (14, 27), (15, 27), (16, 27), (17, 27), (18, 26)):
        F.p(x, y, C.white)
    F.p(15, 28, C.grey5)
    # front arm: forearm forward, dauber held out like a royal sceptre
    F.part(lambda L, c: poly(L, [(15, 27), (19, 27), (20, 33), (16, 33)], c), C.gold2, lo=C.gold1, hi=C.gold3, edge=C.gold0)
    F.part(lambda L, c: poly(L, [(17, 31), (24, 30 - up), (25, 33 - up), (18, 34)], c), C.skin2, lo=C.skin1, hi=C.skin3, edge=C.skin0)
    def dauber(L, c):
        rect(L, 25, 21 - up, 4, 10, c)
    F.part(dauber, C.purp2, lo=C.purp1, hi=C.purp3, edge=C.purp0)
    F.part(lambda L, c: rrect(L, 25, 17 - up, 4, 4, c), C.pink2, lo=C.pink1, hi=C.pink3, edge=C.pink0)
    F.p(26, 24 - up, C.paper0); F.p(27, 24 - up, C.paper0); F.p(26, 25 - up, C.paper0); F.p(27, 25 - up, C.pink2)
    # fingers wrapped
    for y in (29, 30):
        F.p(25, y - up, C.skin2); F.p(26, y - up, C.skin1)
    # bangle
    F.p(22, 31 - up, C.gold2); F.p(23, 31 - up, C.gold3)
    hd = G(BRENDA_HEAD, BRENDA_PAL)
    # re-shade the beehive cleanly: mask -> base, top-left highlight, right shade, 2 scalloped tiers
    HAIR = (C.pink1, C.pink2, C.pink3)
    hp = hd.load()
    mask = {(x, y) for y in range(hd.height) for x in range(hd.width) if hp[x, y] in HAIR}
    for (x, y) in mask:
        hp[x, y] = C.pink2
    for (x, y) in mask:
        if (x + 1, y) not in mask or (x + 2, y) not in mask:
            hp[x, y] = C.pink1
        elif ((x - 1, y) not in mask or (x, y - 1) not in mask) and y < 9:
            hp[x, y] = C.pink3
    scal = [0, 1, 1, 0]
    for ty in (4, 8):
        for x in range(hd.width):
            y = ty + scal[x % 4]
            if (x, y) in mask and (x, y - 2) in mask and (x + 2, y) in mask and (x - 1, y) in mask:
                hp[x, y] = C.pink1
                if scal[x % 4] == 1 and (x, y + 1) in mask and x % 8 < 4:
                    hp[x, y + 1] = C.pink3
    for (x, y) in ((8, 2), (9, 2), (7, 3)):
        hp[x, y] = C.pink3
    if frame == 1:
        # cheeky wink
        for x in (13, 14, 15, 16, 17):
            px(hd, x, 17, C.purp1 if x in (12,) else hd.getpixel((x, 16)))
        for (x, y) in ((13, 17), (14, 17), (15, 17), (16, 17), (17, 17)):
            px(hd, x, y, C.skin2)
        for (x, y) in ((13, 18), (14, 18), (15, 18), (16, 18), (17, 18)):
            px(hd, x, y, C.skin2)
        px(hd, 13, 18, C.ink); px(hd, 14, 17, C.ink); px(hd, 15, 17, C.ink); px(hd, 16, 18, C.ink)
    F.stamp(hd, 2, 0)
    return F.done()


# =====================================================================================
# VINNIE TWO-COINS — slick, purple jacket, shades, pompadour, flips coins
# =====================================================================================

VINNIE_HEAD = [
    "........KKKKKK......",
    "......KKiiiiKKKK....",
    ".....KiiKKKKKKKKKK..",
    "....KiKKKKKKKKKKKKKK",
    "...KKKKKKKKKKKKKKKK.",
    "...KKKKKKKKsssKK....",
    "...KKKKKssssssss....",
    "...KKKtssssssssss...",
    "...KKKtsssoOoooooo..",
    "...KKKtnsssooooooo..",
    "....KKttssssssssSs..",
    ".....Ktssssssssssssn",
    ".....ttssssKKKKKs.y.",
    "......tssssssnnnsy..",
    "......ttsssssssssy..",
    ".......ttttttttts...",
    "........nnnnnnn.....",
]
VINNIE_PAL = dict(SK, i=C.purp1, o=C.ink, O=C.teal2, y=C.paper1)


def coin(L, x, y, edge_on=False):
    if edge_on:
        rect(L, x, y, 1, 3, C.gold1); px(L, x, y, C.gold2)
    else:
        rect(L, x, y, 3, 3, C.gold2); px(L, x, y, C.gold3); px(L, x + 2, y + 2, C.gold1)


def vinnie_fig(frame=0):
    F = Fig()
    # legs: black slacks, lean back (hips forward)
    F.part(lambda L, c: poly(L, [(12, 37), (15, 37), (13, 51), (10, 51)], c), C.ink1)
    F.part(lambda L, c: poly(L, [(15, 37), (19, 37), (19, 51), (16, 51)], c), C.ink2, lo=C.ink1, hi=C.ink3, edge=C.ink1)
    # pointy shoes
    F.part(lambda L, c: (rect(L, 8, 51, 6, 3, c)), C.wood0)
    F.part(lambda L, c: (poly(L, [(16, 51), (21, 51), (24, 53), (16, 53)], c)), C.wood1, hi=C.wood2, edge=C.wood0)
    F.p(18, 51, C.wood3)
    # back arm: hand in pocket
    F.part(lambda L, c: poly(L, [(9, 21), (12, 21), (12, 33), (9, 32)], c), C.purp1, lo=C.purp0)
    # shirt + jacket
    F.part(lambda L, c: poly(L, [(11, 19), (20, 19), (21, 37), (11, 37)], c), C.ink1)
    def jacket(L, c):
        poly(L, [(10, 19), (15, 19), (16, 28), (16, 38), (10, 38), (9, 25)], c)
        poly(L, [(19, 19), (21, 20), (22, 26), (21, 37), (20, 37), (20, 27)], c)
    F.part(jacket, C.purp2, lo=C.purp1, hi=C.purp3)
    # lapel lines
    F.part(lambda L, c: line(L, 15, 20, 17, 27, c), C.purp1)
    # gold chain
    for x, y in ((16, 20), (17, 21), (18, 22), (19, 21), (19, 20)):
        F.p(x, y, C.gold2)
    F.p(18, 23, C.gold3)
    # front arm: raised forearm, thumb ready to flick
    F.part(lambda L, c: poly(L, [(14, 21), (18, 21), (19, 29), (15, 29)], c), C.purp2, lo=C.purp1, hi=C.purp3, edge=C.purp0)
    F.part(lambda L, c: poly(L, [(17, 26), (21, 26), (25, 25), (25, 28), (21, 29), (17, 29)], c), C.purp2, lo=C.purp1, edge=C.purp0)
    F.part(lambda L, c: rect(L, 26, 24, 3, 3, c), C.skin2, lo=C.skin1, edge=C.skin0)
    F.p(27, 23, C.skin2)  # flicking thumb
    # head
    hd = G(VINNIE_HEAD, VINNIE_PAL)
    F.stamp(hd, 6, 2)
    img = F.done()
    # coins (outlined separately so they float)
    Cn = canvas(32, 56)
    if frame == 0:
        coin(Cn, 26, 18)
    else:
        coin(Cn, 27, 11, edge_on=True)
        for (x, y) in ((26, 16), (28, 18)):
            px(Cn, x, y, C.gold3)  # sparkle trail
    outline(Cn)
    img.alpha_composite(Cn)
    return img


# =====================================================================================
# INSPECTOR STERLING — stiff auditor: grey suit, clipboard, monocle, side part
# =====================================================================================

STERLING_HEAD = [
    "......hhhhhhhh......",
    "....hhHHHHHHhhh.....",
    "...hhhhhhhhhhhhh....",
    "...hhhhhhhhhhhhhh...",
    "...hhhhhhssssssss...",
    "...hhhtsssssbbbbs...",
    "...hhtnssssbsssssss.",
    "....htssssmmmmsss...",
    "....ttssssmekmssss..",
    "....tsssssmmmmsSsss.",
    ".....tssssYsssssssssn",
    ".....ttssYssssssss.",
    "......tsYsssssnnnn..",
    "......ttssssssssss..",
    ".......tttssssssst..",
    "........tttttttt....",
]
STERLING_PAL = dict(SK, h=C.ink2, H=C.ink3, b=C.skin0, m=C.gold2, Y=C.gold1)


def sterling_fig(frame=0):
    F = Fig()
    # long legs
    F.part(lambda L, c: rect(L, 12, 36, 4, 16, c), C.ink2)
    F.part(lambda L, c: rect(L, 16, 36, 4, 16, c), C.ink3, lo=C.ink2, hi=C.grey4, edge=C.ink2)
    F.part(lambda L, c: rect(L, 11, 51, 6, 3, c), C.ink)
    F.part(lambda L, c: (rect(L, 16, 51, 7, 3, c)), C.ink1, hi=C.ink2, edge=C.ink)
    # back arm straight
    F.part(lambda L, c: rect(L, 9, 20, 3, 14, c), C.ink2, lo=C.ink1)
    # suit torso (narrow, rigid)
    F.part(lambda L, c: poly(L, [(10, 18), (21, 18), (21, 37), (10, 37)], c), C.ink3, lo=C.ink2, hi=C.grey4, lo_w=2)
    # shirt V + tie
    F.part(lambda L, c: poly(L, [(15, 18), (20, 18), (18, 25)], c), C.white, lo=C.grey5)
    F.part(lambda L, c: poly(L, [(17, 19), (18, 19), (19, 26), (17, 26)], c), C.red1, lo=C.red0)
    # clipboard held at chest, front arm
    F.part(lambda L, c: rect(L, 19, 22, 7, 10, c), C.wood2, lo=C.wood1, hi=C.wood3, edge=C.wood0)
    F.part(lambda L, c: rect(L, 20, 24, 5, 7, c), C.paper0)
    for y in (25, 27, 29):
        hline(F.img, 21, y, 3, C.paper2)
    F.part(lambda L, c: rect(L, 21, 21, 3, 2, c), C.grey4, hi=C.grey5)
    F.part(lambda L, c: poly(L, [(13, 20), (17, 20), (18, 31), (14, 31)], c), C.ink3, lo=C.ink2, hi=C.grey4, edge=C.ink2)
    F.part(lambda L, c: rect(L, 17, 29, 4, 3, c), C.skin2, lo=C.skin1, edge=C.skin0)
    if frame == 1:
        # pen tick
        F.p(22, 28, C.lime1); F.p(23, 29, C.lime1)
    hd = G(STERLING_HEAD, STERLING_PAL)
    if frame == 1:
        px(hd, 14, 8, C.gold3)  # monocle glint
    F.stamp(hd, 5, 1)
    return F.done()


# =====================================================================================
# PORTRAITS 48x48 (head & shoulders, facing right)
# =====================================================================================

def S(img, rows, pal, x, y):
    """Stamp an ASCII feature directly onto img ('.' = leave)."""
    base = dict(SK)
    base.update(pal)
    for j, r in enumerate(rows):
        for i, ch in enumerate(r):
            if ch not in ". ":
                px(img, x + i, y + j, base[ch])


def mug_stamp(F, x, y, steam=True):
    F.part(lambda L, c: rect(L, x, y, 8, 10, c), C.red1, lo=C.red0, hi=C.red2, edge=C.red0)
    F.part(lambda L, c: (rect(L, x - 3, y + 2, 3, 5, c), rect(L, x - 2, y + 3, 1, 3, C.clear)), C.red1, lo=C.red0, edge=C.red0)
    hline(F.img, x + 1, y, 6, C.wood0)
    # heart logo
    S(F.img, ["w.w", "www", ".w."], {"w": C.white}, x + 3, y + 3)
    if steam:
        for (sx, sy) in ((x + 2, y - 2), (x + 3, y - 3), (x + 3, y - 4), (x + 2, y - 5), (x + 5, y - 3), (x + 6, y - 4), (x + 6, y - 6)):
            px(F.img, sx, sy, C.grey5)


def portrait_sal(mood="neutral"):
    F = Fig(48, 48)
    # shoulders: striped polo
    def body(L, c):
        poly(L, [(4, 47), (7, 40), (14, 36), (34, 36), (41, 40), (44, 47)], c)
    B = F.part(body, C.gold2, lo=C.gold1, hi=C.gold3, lo_w=2, lo_bottom=False)
    for y in (40, 44):
        for x in range(48):
            c = get(F.img, x, y)
            if c in (C.gold2, C.gold3):
                F.p(x, y, C.wood1)
            elif c == C.gold1:
                F.p(x, y, C.wood0)
    # neck
    F.part(lambda L, c: rect(L, 18, 30, 12, 7, c), C.skin1, lo=C.skin0)
    # collar
    F.part(lambda L, c: (poly(L, [(16, 35), (24, 39), (21, 42), (14, 37)], c), poly(L, [(32, 35), (24, 39), (27, 42), (34, 37)], c)),
           C.paper0, lo=C.paper2, edge=C.paper2)
    F.p(24, 42, C.paper2); F.p(24, 45, C.paper2)
    # back hair tufts
    def hair(L, c):
        poly(L, [(10, 13), (16, 12), (17, 27), (12, 28), (8, 24), (8, 16)], c)
    F.part(hair, C.grey4, lo=C.ink3, hi=C.grey5)
    # head
    def head(L, c):
        ellipse(L, 24.5, 19, 13, 13.5, c)
        ellipse(L, 26, 26, 12, 7, c)  # jowls
    F.part(head, C.skin2, lo=C.skin1, hi=C.skin3, lo_w=2)
    # dome shine
    S(F.img, [".SS", "SSS", "SS."], {}, 16, 7)
    px(F.img, 15, 9, C.white) if False else None
    # tufts over ear
    S(F.img, ["hHh.", "hhHh", ".hhh", "hhh.", ".hh."], {"h": C.grey4, "H": C.grey5}, 10, 14)
    # ear
    S(F.img, [".sst", "sttn", "stnt", "sttt", ".st."], {}, 13, 19)
    # visor band + brim (translucent green)
    F.part(lambda L, c: rect(L, 10, 11, 27, 3, c), C.lime1, lo=C.lime0)
    F.part(lambda L, c: poly(L, [(29, 11), (46, 12), (46, 15), (30, 15)], c), C.lime1, lo=C.lime0, hi=C.lime2)
    hline(F.img, 30, 11, 15, C.lime2)
    hline(F.img, 11, 11, 18, C.lime2)
    # green-tinted shade under brim on forehead
    for x in range(26, 38):
        if get(F.img, x, 14) in (C.skin2, C.skin3):
            F.p(x, 14, C.skin1)
    # eyes / brows by mood
    E = {"e": C.white, "k": C.ink, "n": C.skin0, "t": C.skin1, "b": C.grey5, "B": C.grey4, "w": C.blue3, "W": C.white, "r": C.red3}
    if mood == "neutral":
        S(F.img, ["bbbbB", ".BBBB"], E, 23, 15)
        S(F.img, ["bbbB", "BBB."], E, 31, 15)
        S(F.img, ["nnnn", "ekkn", "ekk.", ".tt."], E, 24, 17)
        S(F.img, ["nnn", "kkn", "kk.", "tt."], E, 32, 17)
    elif mood == "happy":
        S(F.img, ["..bbb", "bbbBB"], E, 23, 14)
        S(F.img, [".bbb", "bbB."], E, 31, 14)
        S(F.img, [".nnn.", "n...n", "....."], E, 23, 18)
        S(F.img, [".nn.", "n..n"], E, 31, 18)
        S(F.img, ["rr", "rr"], E, 23, 22)
    elif mood == "worried":
        S(F.img, ["...bb", ".bbB.", "bB..."], E, 22, 13)
        S(F.img, ["bb..", ".Bbb"], E, 31, 13)
        S(F.img, ["eee", "eke", "eke", ".t."], E, 24, 17)
        S(F.img, ["ee", "ke", "ke"], E, 32, 17)
        # sweat drop
        S(F.img, [".w.", "wWw", "www", ".w."], E, 40, 17)
    # nose: big, bulbous, rosy
    F.part(lambda L, c: ellipse(L, 37.5, 23, 4, 3.5, c), C.skin2, lo=C.skin1, hi=C.skin3, edge=C.skin1)
    S(F.img, ["rr", "r."], {"r": C.red3}, 37, 21)
    px(F.img, 38, 25, C.skin0)
    # walrus mustache
    def stache(L, c):
        poly(L, [(25, 27), (30, 25), (36, 25), (40, 26), (42, 29), (42, 33), (40, 34), (38, 31), (33, 30),
                 (28, 31), (25, 34), (23, 33), (23, 29)], c)
    F.part(stache, C.grey5, lo=C.grey4, hi=C.white, edge=C.ink3)
    # strand lines (darker ramp, combed downward)
    for (x, y) in ((28, 28), (28, 29), (31, 27), (31, 28), (35, 27), (35, 28), (38, 28), (38, 29), (25, 31), (41, 31)):
        px(F.img, x, y, C.grey4)
    if mood == "happy":
        S(F.img, ["kwwwk", ".kkk."], {"w": C.white, "k": C.skin0}, 30, 31)
    elif mood == "worried":
        S(F.img, ["n.n.n", ".n.n."], {"n": C.skin0}, 29, 32)
    if mood != "worried":
        mug_stamp(F, 38, 37, steam=(mood != "happy"))
    img = F.done()
    # clean the bottom edge (bust crop): no outline on the last row
    for x in range(48):
        if get(img, x, 47) == C.ink and get(img, x, 46)[3] and get(img, x, 46) != C.ink:
            px(img, x, 47, get(img, x, 46))
    return img


def portrait_player():
    F = Fig(48, 48)
    # backpack strap + jacket shoulders
    def body(L, c):
        poly(L, [(3, 47), (6, 39), (14, 35), (34, 35), (42, 39), (45, 47)], c)
    F.part(body, C.blue2, lo=C.blue1, hi=C.blue3, lo_w=2, lo_bottom=False)
    # seams
    line(F.img, 12, 40, 14, 47, C.blue1); line(F.img, 36, 40, 34, 47, C.blue1)
    # tee
    F.part(lambda L, c: poly(L, [(20, 36), (30, 36), (28, 47), (22, 47)], c), C.gold2, lo=C.gold1, hi=C.gold3)
    # sherpa collar
    F.part(lambda L, c: (poly(L, [(13, 35), (21, 35), (24, 42), (18, 43), (12, 38)], c),
                         poly(L, [(35, 35), (29, 35), (26, 42), (31, 43), (37, 38)], c)), C.paper1, lo=C.paper2, hi=C.paper0, edge=C.paper2)
    # strap
    F.part(lambda L, c: poly(L, [(9, 38), (13, 37), (15, 47), (11, 47)], c), C.orng1, lo=C.orng0, hi=C.orng2, edge=C.orng0)
    px(F.img, 12, 42, C.gold2); px(F.img, 13, 42, C.gold2)
    # neck
    F.part(lambda L, c: rect(L, 19, 30, 10, 6, c), C.skin1, lo=C.skin0)
    # back hair
    F.part(lambda L, c: poly(L, [(9, 14), (18, 12), (18, 30), (12, 30), (8, 24)], c), C.wood1, lo=C.wood0, hi=C.wood2)
    # head
    def head(L, c):
        ellipse(L, 25, 20, 12, 13, c)
        poly(L, [(16, 26), (35, 24), (34, 31), (28, 34), (20, 32)], c)
    F.part(head, C.skin2, lo=C.skin1, hi=C.skin3, lo_w=2)
    # ear
    S(F.img, [".sst", "sttn", "stnt", ".st."], {}, 14, 21)
    # beanie
    def beanie(L, c):
        ellipse(L, 24, 11, 14, 10, c)
    Bn = canvas(48, 48)
    beanie(Bn, C.red1)
    for y in range(13, 48):
        for x in range(48):
            px(Bn, x, y, C.clear)
    shade(Bn, lo=C.red0, hi=C.red2, lo_w=2)
    # rib texture
    for x in range(12, 37, 3):
        for y in range(3, 13):
            if get(Bn, x, y) == C.red1:
                px(Bn, x, y, C.red0)
    F.img.alpha_composite(Bn)
    # cuff
    F.part(lambda L, c: rect(L, 9, 12, 31, 5, c), C.red1, lo=C.red0, hi=C.red2)
    for x in range(10, 39, 2):
        vline(F.img, x, 13, 3, C.red0)
    # fringe poking out
    S(F.img, ["hhHhh.hh", ".hhhh.h.", "..h.h..."], {"h": C.wood1, "H": C.wood2}, 28, 17)
    S(F.img, ["hh", "hh", "h."], {"h": C.wood1}, 14, 17)
    # brows + eyes (hopeful, a little tired)
    E = {"e": C.white, "k": C.ink, "b": C.wood0, "n": C.skin0, "t": C.skin1, "c": C.red3}
    S(F.img, ["bbb.", "...b"], E, 23, 19)
    S(F.img, [".bb", "b.."], E, 32, 19)
    S(F.img, ["eekk", "eekk", "ekkk", ".tt."], E, 23, 21)
    S(F.img, ["ekk", "kkk", "tt."], E, 32, 21)
    px(F.img, 25, 21, C.white)  # catchlight
    # nose
    S(F.img, ["..s", ".ss", "sss", "tnn"], {}, 34, 24)
    # cheek
    S(F.img, ["cc"], E, 22, 27)
    # lopsided grin
    S(F.img, ["n...n", ".nnn."], E, 27, 29)
    # stubble hint on jaw
    for (x, y) in ((23, 31), (26, 32), (30, 32), (33, 30)):
        px(F.img, x, y, C.skin1)
    img = F.done()
    for x in range(48):
        if get(img, x, 47) == C.ink and get(img, x, 46)[3] and get(img, x, 46) != C.ink:
            px(img, x, 47, get(img, x, 46))
    return img


def portrait_brenda():
    F = Fig(48, 48)
    # leopard shoulders
    F.part(lambda L, c: poly(L, [(4, 47), (8, 40), (16, 37), (32, 37), (40, 40), (44, 47)], c), C.gold2, lo=C.gold1, hi=C.gold3, lo_w=2, lo_bottom=False)
    for (x, y) in ((9, 43), (14, 40), (19, 44), (26, 41), (31, 45), (35, 40), (39, 44), (12, 46)):
        S(F.img, ["ww.", "w.o", ".ww"], {"w": C.wood1, "o": C.orng1}, x, y)
    # neck
    F.part(lambda L, c: rect(L, 20, 32, 9, 6, c), C.skin1, lo=C.skin0)
    # pearls
    for i, x in enumerate(range(17, 33, 2)):
        y = 37 + (1 if 19 < x < 31 else 0) + (1 if 21 < x < 29 else 0)
        px(F.img, x, y, C.white); px(F.img, x + 1, y, C.grey5)
    # beehive (huge)
    def hive(L, c):
        ellipse(L, 23, 13, 17, 13, c)
        ellipse(L, 22, 22, 15, 8, c)
    F.part(hive, C.pink2, lo=C.pink1, hi=C.pink3, lo_w=2)
    # curl hooks (clean, deliberate)
    # stacked beehive tiers: scalloped roll lines in the darker pink
    scal = [0, 1, 1, 1, 0, 0]
    for ty in (8, 14, 20):
        for x in range(4, 42):
            y = ty + scal[(x + ty) % 6] - (1 if x > 30 and ty < 20 else 0)
            if get(F.img, x, y) in (C.pink2, C.pink3) and get(F.img, x, y - 2) in (C.pink2, C.pink3, C.pink1):
                F.p(x, y, C.pink1)
                if scal[(x + ty) % 6] == 1 and x % 6 == 2:
                    F.p(x, y - 1, C.pink3)
    S(F.img, ["PPPP", "PPP.", "P..."], {"P": C.pink3}, 12, 3)
    # face
    def face(L, c):
        ellipse(L, 27, 25, 10, 10, c)
    F.part(face, C.skin2, lo=C.skin1, hi=C.skin3, lo_w=1)
    # side curl over cheek
    S(F.img, ["pp", "pq", "qp", "pp"], {"p": C.pink2, "q": C.pink1}, 17, 20)
    # gold hoop earring
    ring(F.img, 18.5, 30, 2.6, C.gold2)
    px(F.img, 17, 28, C.gold3)
    # cat-eye glasses + eyes (wink-ready lashes)
    G_ = {"b": C.purp1, "B": C.purp2, "e": C.white, "k": C.ink, "g": C.gold3, "l": C.ink, "c": C.red3, "n": C.skin0}
    S(F.img, ["b.......b...", "bbbbbbbbbbbb", "beekkbbekkb.", "beekkbbekkb.", ".bbbbb.bbbb.", "............"], G_, 22, 20)
    px(F.img, 21, 19, C.purp1); px(F.img, 22, 20, C.purp2)  # flared tip
    px(F.img, 24, 22, C.white)
    px(F.img, 32, 21, C.gold3)  # rhinestone
    # lashes
    px(F.img, 22, 22, C.ink); px(F.img, 21, 21, C.ink)
    # nose
    S(F.img, [".s", "ss", "tn"], {}, 35, 25)
    # rosy cheek + beauty mark
    S(F.img, ["cc", "cc"], G_, 25, 27)
    px(F.img, 33, 29, C.wood0)
    # big red lips, mid-laugh
    S(F.img, [".rrrr.", "rWWWWr", ".RrrR."], {"r": C.red1, "R": C.red0, "W": C.white}, 28, 30)
    img = F.done()
    for x in range(48):
        if get(img, x, 47) == C.ink and get(img, x, 46)[3] and get(img, x, 46) != C.ink:
            px(img, x, 47, get(img, x, 46))
    return img


def portrait_vinnie():
    F = Fig(48, 48)
    # black shirt + purple jacket with wide lapels
    F.part(lambda L, c: poly(L, [(4, 47), (8, 39), (16, 35), (32, 35), (40, 39), (44, 47)], c), C.purp2, lo=C.purp1, hi=C.purp3, lo_w=2, lo_bottom=False)
    F.part(lambda L, c: poly(L, [(19, 35), (30, 35), (28, 47), (21, 47)], c), C.ink1, hi=C.ink2)
    F.part(lambda L, c: (poly(L, [(15, 36), (20, 36), (23, 47), (18, 47), (12, 40)], c),
                         poly(L, [(33, 36), (29, 36), (27, 47), (31, 47), (37, 40)], c)), C.purp2, lo=C.purp1, hi=C.purp3, edge=C.purp0)
    # gold chain
    for (x, y) in ((21, 37), (22, 39), (23, 40), (24, 41), (25, 41), (26, 40), (27, 39), (28, 37)):
        px(F.img, x, y, C.gold2)
    S(F.img, ["gG", "Gg"], {"g": C.gold2, "G": C.gold3}, 24, 42)
    # neck
    F.part(lambda L, c: rect(L, 20, 30, 9, 6, c), C.skin1, lo=C.skin0)
    # head
    def head(L, c):
        ellipse(L, 25, 21, 11.5, 12.5, c)
        poly(L, [(17, 27), (35, 26), (33, 32), (27, 34), (20, 32)], c)
    F.part(head, C.skin2, lo=C.skin1, hi=C.skin3, lo_w=2)
    # sideburn + ear
    S(F.img, ["KK", "KK", "KK", "K."], {"K": C.ink1}, 16, 18)
    S(F.img, [".sst", "sttn", "stnt", ".st."], {}, 15, 22)
    # pompadour: big glossy wave
    def pomp(L, c):
        ellipse(L, 23, 10, 13, 7, c)
        poly(L, [(24, 4), (40, 6), (42, 10), (36, 13), (26, 12)], c)
        rect(L, 13, 10, 5, 10, c)
    F.part(pomp, C.ink1, lo=C.ink, hi=C.ink2)
    # gloss streaks (purple sheen)
    S(F.img, ["..iiii....", ".iiPPii...", "ii....iii."], {"i": C.purp1, "P": C.purp2}, 18, 5)
    S(F.img, ["iii", "..i"], {"i": C.purp1}, 33, 7)
    # shades: wraparound, teal reflection
    S(F.img, ["kkkkkkkkkkkkkk", "kKoOoKKkKoOok.", "kKKoKKkkKKoKk.", ".kkkkk..kkkkk."],
      {"K": C.ink1, "o": C.teal1, "O": C.teal3}, 22, 18)
    # eyebrow arched above shades (one cocked)
    S(F.img, ["...KK", "KKK.."], {"K": C.ink1}, 32, 15)
    # nose
    S(F.img, [".s", "ss", "sS", "tn"], {}, 35, 22)
    # pencil mustache + smirk + toothpick
    S(F.img, ["KKKKKK."], {"K": C.ink1}, 28, 27)
    S(F.img, [".....n", "nnnnn."], {}, 28, 29)
    for (x, y) in ((34, 29), (35, 28), (36, 28), (37, 27), (38, 27)):
        px(F.img, x, y, C.paper1)
    px(F.img, 38, 27, C.paper2)
    # coin between knuckles, raised hand in corner
    F.part(lambda L, c: poly(L, [(37, 47), (38, 41), (44, 40), (46, 47)], c), C.purp2, lo=C.purp1, hi=C.purp3, edge=C.purp0)
    F.part(lambda L, c: rrect(L, 39, 36, 6, 5, c), C.skin2, lo=C.skin1, hi=C.skin3, edge=C.skin0)
    F.part(lambda L, c: rrect(L, 40, 31, 5, 5, c), C.gold2, lo=C.gold1, hi=C.gold3, edge=C.gold0)
    px(F.img, 41, 32, C.white)
    img = F.done()
    for x in range(48):
        if get(img, x, 47) == C.ink and get(img, x, 46)[3] and get(img, x, 46) != C.ink:
            px(img, x, 47, get(img, x, 46))
    return img


def portrait_sterling():
    F = Fig(48, 48)
    # grey suit, white shirt, red tie
    F.part(lambda L, c: poly(L, [(5, 47), (8, 39), (16, 35), (32, 35), (40, 39), (43, 47)], c), C.ink3, lo=C.ink2, hi=C.grey4, lo_w=2, lo_bottom=False)
    F.part(lambda L, c: poly(L, [(19, 35), (30, 35), (27, 47), (22, 47)], c), C.white, lo=C.grey5)
    F.part(lambda L, c: poly(L, [(23, 36), (26, 36), (27, 47), (22, 47)], c), C.red1, lo=C.red0, hi=C.red2)
    hline(F.img, 23, 38, 4, C.red0)
    F.part(lambda L, c: (poly(L, [(15, 36), (20, 36), (23, 47), (18, 47), (12, 40)], c),
                         poly(L, [(33, 36), (29, 36), (27, 47), (31, 47), (37, 40)], c)), C.ink3, lo=C.ink2, hi=C.grey4, edge=C.ink2)
    # clipboard edge bottom right
    F.part(lambda L, c: poly(L, [(34, 47), (36, 38), (46, 40), (45, 47)], c), C.wood2, lo=C.wood1, hi=C.wood3, edge=C.wood0)
    F.part(lambda L, c: poly(L, [(36, 47), (37, 41), (44, 42), (44, 47)], c), C.paper0)
    hline(F.img, 38, 43, 5, C.paper2); hline(F.img, 38, 45, 4, C.paper2)
    rect(F.img, 39, 38, 4, 2, C.grey5)
    # neck (long, stiff)
    F.part(lambda L, c: rect(L, 20, 29, 9, 7, c), C.skin1, lo=C.skin0)
    # head: long face
    def head(L, c):
        ellipse(L, 25, 19, 11, 13, c)
        poly(L, [(16, 24), (35, 23), (33, 31), (27, 34), (20, 31)], c)
    F.part(head, C.skin2, lo=C.skin1, hi=C.skin3, lo_w=2)
    S(F.img, [".sst", "sttn", "stnt", ".st."], {}, 14, 20)
    # side-parted helmet hair
    def hair(L, c):
        ellipse(L, 23, 11, 13, 7, c)
        rect(L, 12, 11, 6, 9, c)
    F.part(hair, C.ink2, lo=C.ink1, hi=C.ink3)
    hline(F.img, 16, 7, 8, C.ink3)
    line(F.img, 24, 6, 34, 9, C.grey4)  # razor-straight part line
    # combed lines
    for x in range(26, 36, 3):
        px(F.img, x, 11, C.ink1)
    # brows: one raised in judgement
    E = {"e": C.white, "k": C.ink, "b": C.ink2, "n": C.skin0, "t": C.skin1, "m": C.gold2, "M": C.gold3, "y": C.gold1}
    S(F.img, [".bbbb", "b...."], E, 21, 16)
    S(F.img, ["..bb", "bb..", ".....", "....."], E, 31, 14)
    # near eye: narrowed
    S(F.img, ["nnnn", "ekkk", ".tt."], E, 22, 19)
    # far eye behind the monocle (magnified!)
    S(F.img, [".mmmm.", "mMeeem", "meekkm", "meekkm", ".mmmm."], E, 30, 17)
    # monocle chain dropping to the collar
    for (x, y) in ((30, 22), (29, 24), (29, 26), (28, 28), (28, 30)):
        px(F.img, x, y, C.gold1)
    # long pointy nose
    S(F.img, ["s...", "ss..", "sss.", "sssS", "tnnt"], {}, 35, 21)
    # tight disapproving mouth
    S(F.img, ["nnnn", "...."], E, 28, 29)
    px(F.img, 27, 30, C.skin0)
    img = F.done()
    for x in range(48):
        if get(img, x, 47) == C.ink and get(img, x, 46)[3] and get(img, x, 46) != C.ink:
            px(img, x, 47, get(img, x, 46))
    return img


def portrait_coyote():
    F = Fig(48, 48)
    # bobblehead base + little body
    F.part(lambda L, c: rrect(L, 10, 41, 28, 6, c, 2), C.ink3, lo=C.ink2, hi=C.grey4)
    hline(F.img, 13, 43, 22, C.gold2)  # gold plaque
    F.part(lambda L, c: rrect(L, 17, 33, 14, 9, c, 2), C.wood2, lo=C.wood1, hi=C.wood3)
    # red bandana
    F.part(lambda L, c: poly(L, [(17, 33), (31, 33), (26, 39), (22, 39)], c), C.red1, lo=C.red0, hi=C.red2)
    px(F.img, 21, 34, C.white); px(F.img, 26, 35, C.white); px(F.img, 24, 37, C.white)
    # spring neck
    for i, y in enumerate(range(28, 34)):
        hline(F.img, 21 + (i % 2), y, 5, C.grey4 if i % 2 else C.grey5)
    # ears (one floppy)
    F.part(lambda L, c: poly(L, [(12, 11), (14, 0), (21, 8)], c), C.wood2, lo=C.wood1, hi=C.wood3)
    F.part(lambda L, c: poly(L, [(27, 7), (36, 3), (41, 7), (34, 11)], c), C.wood2, lo=C.wood1, hi=C.wood3)
    S(F.img, [".p", "pp", "pp"], {"p": C.pink2}, 14, 4)
    # giant head
    def head(L, c):
        ellipse(L, 22, 17, 13, 11, c)
    F.part(head, C.wood2, lo=C.wood1, hi=C.wood3, lo_w=2)
    # long snout pointing right
    F.part(lambda L, c: (poly(L, [(28, 16), (42, 18), (44, 22), (40, 25), (28, 25)], c)), C.paper1, lo=C.paper2, hi=C.paper0, edge=C.wood1)
    S(F.img, ["kk", "kK"], {"K": C.ink2}, 43, 18)
    # glossy toy shine
    S(F.img, ["ww.", "w.."], {"w": C.white}, 13, 9)
    # derpy googly eyes (pupils looking different ways)
    S(F.img, [".eee.", "eeeee", "ekkee", "ekkee", ".eee."], {}, 18, 10)
    S(F.img, [".eee.", "eeeee", "eeekk", "eeekk", ".eee."], {}, 25, 9)
    hline(F.img, 18, 9, 4, C.wood0)
    # goofy grin + tongue
    line(F.img, 29, 25, 40, 24, C.ink1)
    S(F.img, ["ttt", "TtT", ".T."], {"t": C.pink2, "T": C.pink1}, 33, 25)
    px(F.img, 37, 25, C.white); px(F.img, 30, 25, C.white)
    # four-leaf clover tucked behind the ear
    S(F.img, ["g.g", ".l.", "g.g"], {"g": C.lime1, "l": C.lime0}, 32, 6)
    img = F.done()
    return img


# =====================================================================================
# BACKGROUND HELPERS
# =====================================================================================

BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def bay(x, y, d):
    return BAYER[y % 4][x % 4] < d * 16


def lift(img, x0, y0, x1, y1, dens_fn, steps=1, mask=None):
    """Brighten existing pixels one ramp step where the ordered-dither test passes (light pools)."""
    pix = img.load()
    for y in range(max(0, y0), min(img.height, y1)):
        for x in range(max(0, x0), min(img.width, x1)):
            if mask is not None and not mask(x, y):
                continue
            d = dens_fn(x, y)
            if d > 0 and bay(x, y, d):
                pix[x, y] = lighter(pix[x, y], steps)


def pool(img, x0, y0, x1, y1, fn, t_solid=0.30, t_dith=0.14, steps=1, only=None, col=None):
    """Banded light pool: solid one-step-lighter core, single checker rim. No noisy gradients."""
    pix = img.load()
    for y in range(max(0, y0), min(img.height, y1)):
        for x in range(max(0, x0), min(img.width, x1)):
            if only is not None and pix[x, y] not in only:
                continue
            v = fn(x, y)
            if v >= t_solid or (v >= t_dith and (x + y) % 2 == 0):
                pix[x, y] = col if col is not None else lighter(pix[x, y], steps)


def tint(img, x0, y0, x1, y1, dens_fn, col, only=None):
    pix = img.load()
    for y in range(max(0, y0), min(img.height, y1)):
        for x in range(max(0, x0), min(img.width, x1)):
            if only is not None and pix[x, y] not in only:
                continue
            d = dens_fn(x, y)
            if d > 0 and bay(x, y, d):
                pix[x, y] = col


def cone(cx, top, half_top, half_bot, bottom, peak=0.6):
    """Density fn for a light cone (trapezoid) fading downward."""
    def f(x, y):
        if y < top or y > bottom:
            return 0
        t = (y - top) / max(1, bottom - top)
        half = half_top + (half_bot - half_top) * t
        dx = abs(x - cx)
        if dx > half:
            return 0
        edge = 1 - (dx / half) ** 2
        return peak * (1 - t * 0.75) * edge
    return f


def oval(cx, cy, rx, ry, peak=0.5):
    def f(x, y):
        d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
        return 0 if d >= 1 else peak * (1 - d)
    return f


def bevel_box(img, x, y, w, h, base, hi=None, lo=None, edge=C.ink):
    rect(img, x, y, w, h, edge)
    rect(img, x + 1, y + 1, w - 2, h - 2, base)
    if hi:
        hline(img, x + 1, y + 1, w - 2, hi); vline(img, x + 1, y + 1, h - 2, hi)
    if lo:
        hline(img, x + 1, y + h - 2, w - 2, lo); vline(img, x + w - 2, y + 1, h - 2, lo)


def neon_text(img, x, y, s, core, tube, glow, k=2, name="jersey"):
    # glow first (dithered halo), then tube outline, then core
    w, h = text_size(s, name, 10)
    gx0, gy0, gx1, gy1 = x - 6, y - 6, x + w * k + 8, y + 10 * k + 6
    tmp = canvas(img.width, img.height)
    text(tmp, x, y, s, core, name=name, size=10, k=k)
    bb = tmp.getbbox()
    if bb:
        cx, cy = (bb[0] + bb[2]) / 2, (bb[1] + bb[3]) / 2
        rx, ry = (bb[2] - bb[0]) / 2 + 7, (bb[3] - bb[1]) / 2 + 6
        tint(img, int(cx - rx), int(cy - ry), int(cx + rx) + 1, int(cy + ry) + 1, oval(cx, cy, rx, ry, 0.55), glow)
    text(img, x, y, s, core, name=name, size=10, k=k, outline_c=tube)
    return bb


# ---------------------------------------------------------------- props

def hot_dog(img, x, y, c=C.orng1, hi=C.orng2, lo=C.orng0):
    rect(img, x, y, 8, 3, c)
    hline(img, x + 1, y, 6, hi)
    hline(img, x + 1, y + 2, 6, lo)
    px(img, x, y, C.clear if False else lo); px(img, x + 7, y, lo)
    px(img, x, y + 2, C.ink1); px(img, x + 7, y + 2, C.ink1)


def bottle(img, x, y, body, cap, h=9):
    rect(img, x + 1, y, 1, 2, cap)
    rect(img, x, y + 2, 3, h - 2, body)
    px(img, x, y + 3, lighter(body))
    px(img, x + 2, y + h - 1, darker(body))


def can(img, x, y, body):
    rect(img, x, y, 3, 5, body)
    hline(img, x, y, 3, C.grey5)
    px(img, x, y + 2, lighter(body))
    px(img, x + 2, y + 4, darker(body))


def chip_bag(img, x, y, body, w=7, h=9, stripe=None):
    # crimped top strip, pillowy body, logo blob
    for i in range(w):
        px(img, x + i, y, darker(body) if i % 2 else body)
    hline(img, x, y + 1, w, darker(body))
    rect(img, x, y + 2, w, h - 3, body)
    hline(img, x + 1, y + h - 1, w - 2, darker(body))
    vline(img, x + w - 1, y + 2, h - 3, darker(body))
    vline(img, x, y + 3, h - 5, lighter(body))
    if stripe:
        rect(img, x + 2, y + 4, w - 4, 3, stripe)
        px(img, x + 3, y + 5, darker(body))


def ticket(img, x, y, c, w=6, h=9):
    rect(img, x, y, w, h, c)
    vline(img, x + w - 1, y, h, darker(c))
    rect(img, x + 1, y + 2, w - 3, 3, C.grey5)
    px(img, x + 1, y + h - 2, C.gold2)


# =====================================================================================
# bg_gas_station
# =====================================================================================

W, H = 480, 270
FLOOR_Y = 208


def floor(img, y0=FLOOR_Y, horizon=112, a=C.ink1, b=C.ink2):
    pix = img.load()
    for y in range(y0, H):
        d = y - horizon
        row = int(2200 / d)
        for x in range(W):
            col = int(math.floor((x - 240) * 5.0 / d))
            pix[x, y] = a if (row + col) % 2 == 0 else b


def bg_gas_station():
    img = canvas(W, H, C.ink1)
    CEIL = 36
    # ---------------- wall
    rect(img, 0, 0, W, FLOOR_Y, C.ink2)          # lit room: walls one step up from night-dark
    for x in range(20, W, 40):
        vline(img, x, CEIL + 4, 108, C.ink1)
    # wainscot (lower wall) purple panels with chair rail
    rect(img, 0, 148, W, 60, C.purp0)
    hline(img, 0, 147, W, C.ink2)
    hline(img, 0, 148, W, C.ink3)
    hline(img, 0, 149, W, C.ink)
    for x in range(10, W, 32):
        box(img, x, 156, 26, 42, C.ink1)
        hline(img, x + 1, 157, 24, C.purp1)
    rect(img, 0, 203, W, 5, C.ink)
    hline(img, 0, 203, W, C.ink2)
    # ---------------- ceiling (drop tiles) + soffit
    rect(img, 0, 0, W, CEIL, C.ink)
    for x in range(0, W, 32):
        vline(img, x, 0, CEIL, C.ink1)
    hline(img, 0, 12, W, C.ink1); hline(img, 0, 26, W, C.ink1)
    rect(img, 0, CEIL, W, 4, C.ink2)
    hline(img, 0, CEIL, W, C.ink3)
    hline(img, 0, CEIL + 3, W, C.ink)
    # ---------------- floor
    floor(img, a=C.ink2, b=C.ink3)
    # ---------------- light pools (banded) under each tube
    for cx, peak in ((96, 0.5), (240, 0.24), (384, 0.5)):
        pool(img, cx - 90, CEIL + 4, cx + 90, 147, cone(cx, CEIL + 4, 30, 62, 206, peak), only=(C.ink2, C.ink1))
        pool(img, cx - 110, FLOOR_Y, cx + 110, H, oval(cx, 240, 96, 28, peak * 0.9))
    # ---------------- fluorescent tubes (one flickering)
    for cx, flick in ((96, False), (240, True), (384, False)):
        vline(img, cx - 24, 0, 26, C.ink2); vline(img, cx + 24, 0, 26, C.ink2)
        rect(img, cx - 34, 25, 68, 6, C.ink)
        rect(img, cx - 33, 26, 66, 4, C.ink3)
        hline(img, cx - 33, 26, 66, C.grey4)
        rect(img, cx - 31, 30, 62, 3, C.ink)
        if flick:
            for x in range(cx - 30, cx + 30):
                seg = (x - (cx - 30)) // 6
                px(img, x, 31, C.grey5 if seg in (0, 1, 4, 7, 8) else C.ink3)
            hline(img, cx - 30, 31, 12, C.white)
            px(img, cx + 9, 31, C.white)
        else:
            hline(img, cx - 30, 31, 60, C.white)
    for (x, y) in ((276, 28), (278, 26), (280, 29), (203, 27), (201, 29)):
        px(img, x, y, C.grey4)

    # ================= SLIDING GLASS DOORS (centre x=58)
    dx0, dx1, dy0 = 18, 98, 94
    mid = 58
    rect(img, dx0 - 4, dy0 - 5, dx1 - dx0 + 8, FLOOR_Y - dy0 + 5, C.ink)
    rect(img, dx0 - 3, dy0 - 4, dx1 - dx0 + 6, 4, C.ink3)
    hline(img, dx0 - 3, dy0 - 4, dx1 - dx0 + 6, C.grey4)
    out = canvas(W, H)
    rect(out, dx0, dy0, dx1 - dx0, FLOOR_Y - dy0, C.blue0)
    rect(out, dx0, dy0, dx1 - dx0, 8, C.ink)
    for x in range(dx0, dx1):
        if x % 2 == 0:
            px(out, x, dy0 + 8, C.ink)
    for (x, y) in ((24, 97), (47, 99), (88, 96), (70, 101), (93, 112), (31, 115), (80, 124)):
        px(out, x, y, C.grey5)
    poly(out, [(dx0, 144), (30, 140), (36, 134), (56, 134), (60, 140), (dx1, 142), (dx1, 152), (dx0, 152)], C.purp0)
    hline(out, 36, 134, 20, C.purp1)
    rect(out, dx0, 152, dx1 - dx0, FLOOR_Y - 152, C.ink1)
    # canopy edge outside
    rect(out, dx0, 104, dx1 - dx0, 7, C.grey4)
    hline(out, dx0, 104, dx1 - dx0, C.grey5)
    hline(out, dx0, 108, dx1 - dx0, C.red1)
    hline(out, dx0, 110, dx1 - dx0, C.ink2)
    for lx in (34, 82):
        rect(out, lx - 4, 111, 8, 2, C.white)
        pool(out, lx - 28, 152, lx + 28, FLOOR_Y, cone(lx, 113, 4, 26, FLOOR_Y, 0.6), t_solid=0.25, t_dith=0.12)
    # pump
    p0 = 68
    rect(out, p0, 142, 16, 44, C.ink)
    rect(out, p0 + 1, 143, 14, 42, C.red1)
    vline(out, p0 + 1, 143, 42, C.red2)
    vline(out, p0 + 14, 143, 42, C.red0)
    rect(out, p0 + 3, 147, 10, 6, C.teal2)
    hline(out, p0 + 3, 147, 10, C.teal3)
    rect(out, p0 + 3, 156, 10, 8, C.white)
    hline(out, p0 + 4, 158, 8, C.grey4); hline(out, p0 + 4, 161, 8, C.grey4)
    rect(out, p0 + 15, 154, 3, 12, C.ink)
    rect(out, p0 - 1, 185, 18, 3, C.grey4)
    # canopy pillar
    rect(out, 38, 111, 6, FLOOR_Y - 111, C.grey4)
    vline(out, 38, 111, FLOOR_Y - 111, C.grey5)
    vline(out, 43, 111, FLOOR_Y - 111, C.ink3)
    # far motel neon
    rect(out, 22, 124, 10, 4, C.pink2); hline(out, 22, 124, 10, C.pink3)
    vline(out, 26, 128, 16, C.ink2)
    img.alpha_composite(out.crop((dx0, dy0, dx1, FLOOR_Y)), (dx0, dy0))
    # glass reflections
    for p0_ in (dx0, mid):
        for off, col in ((8, C.blue1), (13, C.blue1), (15, C.ink2)):
            for t in range(0, 60):
                x, y = p0_ + off + t // 2, dy0 + 64 - t
                if dx0 <= x < dx1 and y >= dy0 and get(img, x, y) in (C.blue0, C.ink, C.ink1, C.purp0):
                    px(img, x, y, col)
    # aluminium frames
    for x in (dx0, dx0 + 1, mid - 1, mid, mid + 1, dx1 - 2, dx1 - 1):
        vline(img, x, dy0, FLOOR_Y - dy0, C.grey4 if x == mid else C.ink3)
    hline(img, dx0, dy0, dx1 - dx0, C.grey4)
    hline(img, dx0, dy0 + 1, dx1 - dx0, C.ink3)
    rect(img, dx0, FLOOR_Y - 8, dx1 - dx0, 8, C.ink3)
    hline(img, dx0, FLOOR_Y - 8, dx1 - dx0, C.grey4)
    hline(img, dx0, FLOOR_Y - 1, dx1 - dx0, C.ink2)
    for x in (51, 63):
        rect(img, x, 144, 3, 24, C.grey4); vline(img, x, 144, 24, C.grey5); vline(img, x + 2, 144, 24, C.ink3)
    # door stickers
    rect(img, 24, 128, 21, 10, C.red1); hline(img, 24, 128, 21, C.red2); hline(img, 24, 137, 21, C.red0)
    text(img, 27, 130, "OPEN", C.white, name="micro")
    rect(img, 70, 128, 22, 9, C.gold2); hline(img, 70, 136, 22, C.gold1)
    text(img, 72, 130, "PULL", C.ink, name="micro")
    # door mat
    rect(img, 16, FLOOR_Y, 86, 4, C.ink)
    hline(img, 18, FLOOR_Y + 1, 82, C.red0)
    # "24 HRS" neon over the door
    rect(img, 30, 56, 2, 8, C.ink2); rect(img, 84, 56, 2, 8, C.ink2)  # hanging brackets
    neon_text(img, 30, 62, "24 HRS", C.pink3, C.pink1, C.pink0, k=2, name="micro")

    # ================= COOLERS (centre x=144)
    cx0, cx1, cy0 = 106, 184, 86
    pool(img, cx0 - 8, cy0 - 4, cx1 + 8, FLOOR_Y - 5,
         lambda x, y: (0.2 if (cx0 - 8 <= x < cx0 - 3 or cx1 + 3 <= x < cx1 + 8) else 0.4) if (x < cx0 or x >= cx1 or y < cy0) else 0,
         col=C.teal0, only=(C.ink1, C.purp0, C.ink2, C.ink))
    rect(img, cx0 - 2, cy0, cx1 - cx0 + 4, FLOOR_Y - cy0, C.ink)
    rect(img, cx0, cy0 + 1, cx1 - cx0, 11, C.ink2)
    rect(img, cx0 + 3, cy0 + 3, cx1 - cx0 - 6, 7, C.teal1)
    hline(img, cx0 + 3, cy0 + 3, cx1 - cx0 - 6, C.teal2)
    text(img, cx0 + 23, cy0 + 4, "ICE COLD", C.white, name="micro")
    top = cy0 + 12
    drinks = [
        [(C.red1, C.white), (C.red1, C.white), (C.lime1, C.gold2), (C.lime1, C.gold2), (C.orng1, C.ink1), (C.blue2, C.white), (C.blue2, C.white), (C.blue2, C.white)],
        [(C.purp2, C.gold2), (C.purp2, C.gold2), (C.gold2, C.red1), (C.gold2, C.red1), (C.pink2, C.white), (C.pink2, C.white), (C.lime2, C.ink1), (C.lime2, C.ink1)],
        [(C.white, C.blue1), (C.white, C.blue1), (C.white, C.blue1), (C.red2, C.ink1), (C.red2, C.ink1), (C.orng2, C.white), (C.orng2, C.white), (C.orng2, C.white)],
        [(C.lime1, C.white), (C.gold1, C.white), (C.gold1, C.white), (C.blue1, C.gold2), (C.blue1, C.gold2), (C.purp1, C.white), (C.purp1, C.white), (C.red1, C.white)],
    ]
    for i, x0 in enumerate((cx0, cx0 + 39)):
        dw = 39
        rect(img, x0 + 1, top, dw - 1, FLOOR_Y - top - 8, C.ink3)
        ix0, iy0, iw = x0 + 4, top + 3, dw - 7
        ih = FLOOR_Y - 9 - iy0
        rect(img, ix0, iy0, iw, ih, C.teal1)
        rect(img, ix0, iy0, iw, 3, C.teal3)
        for x in range(ix0, ix0 + iw):
            if x % 2 == 0:
                px(img, x, iy0 + 3, C.teal2)
        rect(img, ix0, iy0 + 4, iw, 14, C.teal2)
        shelf_ys = [iy0 + 18, iy0 + 37, iy0 + 56, iy0 + 75, iy0 + ih - 2]
        # jugs on top
        for j in range(3):
            bx = ix0 + 2 + j * 10
            rect(img, bx, iy0 + 7, 8, 11, C.white if j != 1 else C.gold3)
            rect(img, bx + 1, iy0 + 11, 6, 4, C.blue1 if j != 1 else C.orng1)
            rect(img, bx + 2, iy0 + 5, 4, 2, C.red1)
            vline(img, bx + 7, iy0 + 7, 11, C.grey5 if j != 1 else C.gold2)
        for si, sy in enumerate(shelf_ys):
            rect(img, ix0, sy, iw, 2, C.grey5)
            hline(img, ix0, sy + 2, iw, C.teal0)
            if si == len(shelf_ys) - 1:
                continue
            ny = shelf_ys[si + 1]
            row = drinks[(si + i) % 4]
            for j in range(8):
                bx = ix0 + 1 + j * 4
                if bx + 3 > ix0 + iw:
                    break
                body, cap = row[j]
                if si % 2 == 1:
                    can(img, bx, ny - 5, body)
                    if j % 3 != 1:
                        can(img, bx, ny - 10, body)
                else:
                    bottle(img, bx, ny - 12, body, cap, h=12)
        for t in range(0, 46):
            x, y = ix0 + 5 + t // 3, iy0 + 70 - t
            px(img, x, y, C.teal3)
            if t % 3:
                px(img, x + 3, y, C.teal2)
        hx = x0 + (dw - 4 if i == 0 else 3)
        rect(img, hx, top + 30, 2, 34, C.grey5); vline(img, hx + 1, top + 30, 34, C.grey4)
        rect(img, x0 + 1, FLOOR_Y - 8, dw - 1, 8, C.ink2)
        for gx in range(x0 + 3, x0 + dw - 2, 3):
            vline(img, gx, FLOOR_Y - 7, 6, C.ink)
    # "out of order" sticky on door 2
    rect(img, 168, 108, 10, 9, C.gold3); hline(img, 168, 116, 10, C.gold2)
    hline(img, 169, 110, 7, C.ink3); hline(img, 169, 112, 5, C.ink3); hline(img, 169, 114, 6, C.ink3)
    # security dome camera + convex mirror on the upper wall
    rect(img, 140, 40, 3, 6, C.ink2)
    disc(img, 141.5, 50, 5, C.ink)
    disc(img, 141.5, 50, 4, C.ink3)
    disc(img, 140.5, 49, 2, C.grey5)
    px(img, 144, 52, C.red2)
    disc(img, 176, 60, 9, C.ink)
    disc(img, 176, 60, 8, C.ink3)
    disc(img, 175, 59, 6, C.ink2)
    for (x, y) in ((171, 57), (172, 56), (173, 55)):
        px(img, x, y, C.grey5)
    px(img, 178, 62, C.teal1); px(img, 179, 62, C.teal1); px(img, 177, 63, C.pink2)
    # cooler glow on floor + reflections
    pool(img, cx0 - 30, FLOOR_Y, cx1 + 30, H, oval(145, FLOOR_Y, 52, 18, 0.6), t_solid=0.36, t_dith=0.18, col=C.teal0,
         only=(C.ink2, C.ink3))
    for x0r in (112, 151):
        for y in range(FLOOR_Y + 1, FLOOR_Y + 9, 2):
            hline(img, x0r, y, 30 - (y - FLOOR_Y), C.teal0)

    # ================= SNACK GONDOLA (x 189-223) + haunted poster
    gx0, gy0 = 189, 150
    rect(img, 188, 74, 38, 46, C.ink)
    rect(img, 189, 75, 36, 44, C.paper1)
    rect(img, 189, 75, 36, 2, C.paper0)
    disc(img, 207, 91, 7, C.white)
    rect(img, 200, 91, 15, 8, C.white)
    for x in range(200, 215, 3):
        px(img, x + 1, 98, C.paper1); px(img, x + 2, 98, C.paper1)
    for (x, y) in ((204, 89), (209, 89), (204, 90), (209, 90)):
        px(img, x, y, C.ink)
    rect(img, 206, 93, 2, 2, C.ink)
    text(img, 193, 103, "PUMP 3", C.red1, name="micro")
    text(img, 193, 110, "HAUNTED", C.ink1, name="micro")
    px(img, 207, 75, C.red2); px(img, 207, 76, C.red0)
    rect(img, gx0 - 1, gy0, 37, FLOOR_Y - gy0, C.ink)
    rect(img, gx0, gy0 + 1, 35, FLOOR_Y - gy0 - 1, C.ink2)
    rect(img, gx0 + 1, gy0 + 1, 2, FLOOR_Y - gy0 - 1, C.ink3)
    bag_cols = [C.red1, C.gold2, C.blue2, C.lime1, C.purp2, C.orng1, C.pink2]
    for si, sy in enumerate((gy0 + 16, gy0 + 34, gy0 + 52)):
        for j in range(4):
            bc = bag_cols[(j + si * 2) % len(bag_cols)]
            chip_bag(img, gx0 + 2 + j * 8, sy - 14 + (j % 2), bc, 8, 14 - (j % 2), stripe=C.white if j % 2 == 0 else C.gold3)
        rect(img, gx0, sy, 35, 3, C.grey4)
        hline(img, gx0, sy, 35, C.grey5)
        hline(img, gx0, sy + 2, 35, C.ink3)
        for j in range(0, 35, 12):
            rect(img, gx0 + 3 + j, sy + 1, 4, 2, C.lime2 if (j // 12) % 2 == 0 else C.gold3)

    # ================= HOT DOG GRILL + SLUSHIE (centre x=259)
    kx0, kx1, ky = 226, 300, 170
    rect(img, 230, 72, 64, 36, C.ink)
    rect(img, 231, 73, 62, 34, C.felt1)
    hline(img, 231, 73, 62, C.felt2)
    text(img, 235, 76, "HOT DOGS", C.gold2, name="micro")
    text(img, 235, 83, "2 FOR 3", C.white, name="micro")
    text(img, 235, 91, "SLUSH 99", C.teal2, name="micro")
    text(img, 235, 98, "NO REFUNDS", C.red2, name="micro")
    rect(img, kx0, ky, kx1 - kx0, FLOOR_Y - ky, C.ink)
    rect(img, kx0 + 1, ky + 1, kx1 - kx0 - 2, FLOOR_Y - ky - 2, C.ink3)
    rect(img, kx0 + 1, ky + 1, kx1 - kx0 - 2, 3, C.grey4)
    hline(img, kx0 + 1, ky + 1, kx1 - kx0 - 2, C.grey5)
    for x in (kx0 + 4, kx0 + 38):
        rect(img, x, ky + 8, 32, 26, C.ink2)
        hline(img, x, ky + 8, 32, C.ink1)
        rect(img, x + 13, ky + 18, 6, 2, C.grey4)
    gx, gy = 228, 152
    rect(img, gx, gy, 36, 18, C.ink)
    rect(img, gx + 1, gy + 1, 34, 16, C.ink3)
    rect(img, gx + 2, gy + 3, 32, 12, C.ink1)
    for r in range(4):
        hline(img, gx + 2, gy + 4 + r * 3, 32, C.grey4)
    for (x, y, c) in ((231, 156, 0), (241, 156, 0), (234, 159, 0), (245, 159, 0), (252, 156, 0), (238, 162, 0), (250, 162, 1)):
        if c:
            hot_dog(img, x, y, C.lime0, C.lime1, C.felt2)  # the legendary 2003 dog
        else:
            hot_dog(img, x, y)
    px(img, 256, 158, C.ink); px(img, 255, 157, C.grey5); px(img, 257, 157, C.grey5)
    rect(img, gx, gy - 12, 36, 2, C.ink3)
    vline(img, gx, gy - 12, 12, C.grey4); vline(img, gx + 35, gy - 12, 12, C.grey4)
    rect(img, gx + 1, gy - 10, 34, 10, C.ink2)
    hline(img, gx + 1, gy - 10, 34, C.ink3)
    for (x, y) in ((gx + 8, gy - 6), (gx + 16, gy - 4), (gx + 25, gy - 7)):
        px(img, x, y, C.grey4)
    rect(img, gx + 6, gy - 14, 24, 3, C.ink)
    hline(img, gx + 7, gy - 12, 22, C.orng2)
    # slushie machine (shorter, sits on the counter)
    sx, sy0 = 268, 126
    rect(img, sx, sy0, 30, 170 - sy0, C.ink)
    rect(img, sx + 1, sy0 + 1, 28, 9, C.ink3)
    rect(img, sx + 3, sy0 + 2, 24, 7, C.pink1)
    hline(img, sx + 3, sy0 + 2, 24, C.pink2)
    text(img, sx + 5, sy0 + 3, "SLUSH", C.white, name="micro")
    for i, (a_, b_, c_) in enumerate(((C.blue1, C.blue2, C.blue3), (C.red1, C.red2, C.red3))):
        tx = sx + 2 + i * 14
        rect(img, tx, sy0 + 11, 12, 22, C.ink2)
        rect(img, tx + 1, sy0 + 16, 10, 16, a_)
        rect(img, tx + 1, sy0 + 16, 10, 4, b_)
        hline(img, tx + 1, sy0 + 16, 10, c_)
        vline(img, tx + 2, sy0 + 12, 20, C.white)
        vline(img, tx + 6, sy0 + 13, 19, C.ink1)
        for yy in range(sy0 + 15, sy0 + 31, 4):
            px(img, tx + 5, yy, C.ink1); px(img, tx + 7, yy + 2, C.ink1)
        rect(img, tx + 4, sy0 + 33, 4, 4, C.ink1)
        rect(img, tx + 5, sy0 + 37, 2, 2, C.grey4)
    rect(img, sx + 1, sy0 + 33, 28, 170 - sy0 - 33, C.ink3)
    for i in range(2):
        rect(img, sx + 6 + i * 14, sy0 + 34, 4, 4, C.ink1)
        rect(img, sx + 7 + i * 14, sy0 + 38, 2, 2, C.grey4)
    rect(img, sx + 3, 164, 24, 3, C.ink)
    hline(img, sx + 3, 164, 24, C.grey4)
    for i in range(4):
        rect(img, 298, 150 + i * 5, 6, 5, C.white)
        hline(img, 298, 154 + i * 5, 6, C.grey5)
    ellipse(img, 270, 214, 16, 3, C.blue1)
    ellipse(img, 268, 213, 9, 2, C.blue2)
    px(img, 264, 213, C.blue3); px(img, 265, 213, C.blue3)

    # ================= MOP BUCKET + wet floor sign
    bx, by = 316, 186
    line(img, bx + 8, by + 2, bx + 20, by - 44, C.wood2)
    line(img, bx + 9, by + 2, bx + 21, by - 44, C.wood1)
    rect(img, bx, by, 22, 20, C.ink)
    rect(img, bx + 1, by + 1, 20, 18, C.gold2)
    vline(img, bx + 1, by + 1, 18, C.gold3)
    vline(img, bx + 19, by + 1, 18, C.gold1)
    vline(img, bx + 20, by + 1, 18, C.gold1)
    hline(img, bx + 1, by + 6, 20, C.gold1)
    rect(img, bx + 1, by + 1, 20, 2, C.ink2)
    for i in range(6):
        line(img, bx + 5 + i, by + 1, bx + 4 + i, by + 6, C.paper1 if i % 2 else C.paper2)
    rect(img, bx - 2, by + 18, 26, 3, C.ink)
    px(img, bx, by + 20, C.grey4); px(img, bx + 21, by + 20, C.grey4)
    wx, wy = 340, 176
    poly(img, [(wx + 8, wy), (wx + 11, wy), (wx + 19, wy + 31), (wx, wy + 31)], C.ink)
    poly(img, [(wx + 8, wy + 1), (wx + 11, wy + 1), (wx + 18, wy + 30), (wx + 1, wy + 30)], C.gold2)
    line(img, wx + 9, wy + 2, wx + 2, wy + 29, C.gold3)
    hline(img, wx + 2, wy + 24, 16, C.gold1)
    disc(img, wx + 12, wy + 11, 1.6, C.ink)
    line(img, wx + 11, wy + 13, wx + 7, wy + 17, C.ink)
    line(img, wx + 7, wy + 17, wx + 4, wy + 15, C.ink)
    line(img, wx + 9, wy + 15, wx + 13, wy + 18, C.ink)
    line(img, wx + 7, wy + 17, wx + 10, wy + 21, C.ink)
    hline(img, wx + 4, wy + 22, 11, C.ink2)
    # "employee of the month" frame above the bucket (it's Sal. every month.)
    rect(img, 318, 84, 26, 32, C.ink)
    rect(img, 319, 85, 24, 30, C.gold1)
    rect(img, 321, 87, 20, 20, C.ink2)
    disc(img, 331, 99, 6, C.skin2)
    rect(img, 324, 93, 14, 2, C.lime1)
    rect(img, 327, 100, 8, 2, C.grey5)
    rect(img, 324, 104, 14, 3, C.gold2)
    px(img, 329, 97, C.ink); px(img, 333, 97, C.ink)
    rect(img, 321, 108, 20, 5, C.paper0)
    hline(img, 323, 110, 16, C.paper2)

    # ================= COUNTER SECTION (x 364-480)
    rect(img, 366, 76, 114, 4, C.ink)
    hline(img, 366, 76, 114, C.wood2)
    rect(img, 366, 78, 114, 2, C.wood0)
    roll_cols = [C.pink2, C.lime2, C.gold2, C.blue2, C.orng2, C.purp2, C.teal2, C.red2]
    for i in range(8):
        ticket(img, 372 + i * 13, 63, roll_cols[i], 9, 13)
    disc(img, 420, 98, 9, C.ink)
    disc(img, 420, 98, 8, C.paper0)
    ring(img, 420, 98, 8, C.paper2)
    vline(img, 420, 92, 7, C.ink)
    hline(img, 420, 98, 5, C.ink)
    px(img, 420, 90, C.red1)
    rect(img, 372, 86, 30, 40, C.ink)
    rect(img, 373, 87, 28, 38, C.pink3)
    rect(img, 373, 87, 28, 2, C.white)
    text(img, 376, 90, "LUCKY", C.pink1, name="micro")
    text(img, 376, 97, "TODAY?", C.pink1, name="micro")
    rect(img, 378, 106, 18, 14, C.gold2)
    rect(img, 380, 109, 14, 8, C.grey4)
    rect(img, 384, 109, 6, 8, C.gold3)
    text(img, 385, 110, "7", C.red1, name="micro")
    rect(img, 444, 86, 30, 44, C.ink)
    rect(img, 445, 87, 28, 42, C.paper0)
    text(img, 447, 90, "WANTED", C.ink1, name="micro")
    disc(img, 459, 107, 6, C.wood2)
    poly(img, [(454, 104), (455, 98), (458, 102)], C.wood2)
    poly(img, [(460, 102), (463, 98), (464, 104)], C.wood2)
    px(img, 456, 106, C.ink); px(img, 461, 106, C.ink)
    rect(img, 457, 109, 4, 2, C.ink1)
    text(img, 447, 115, "TOO", C.ink2, name="micro")
    text(img, 447, 121, "LUCKY", C.red1, name="micro")
    # back shelf + coffee maker (Sal's lifeblood)
    rect(img, 404, 128, 32, 4, C.wood1); hline(img, 404, 128, 32, C.wood2)
    rect(img, 408, 108, 16, 20, C.ink)
    rect(img, 409, 109, 14, 4, C.ink3); hline(img, 409, 109, 14, C.grey4)
    rect(img, 409, 113, 3, 14, C.ink2)
    rect(img, 413, 116, 9, 11, C.ink1)
    rect(img, 414, 119, 7, 7, C.grey5)
    rect(img, 415, 122, 5, 4, C.wood0)
    hline(img, 414, 119, 7, C.white)
    px(img, 421, 110, C.red2)
    rect(img, 427, 120, 5, 8, C.paper0); hline(img, 427, 120, 5, C.white); px(img, 428, 123, C.red1)
    pool(img, 364, 82, 480, 180, oval(426, 130, 62, 50, 0.5), only=(C.ink1, C.ink2))
    # counter
    ctop = 185
    rect(img, 364, ctop - 3, 116, 4, C.ink)
    rect(img, 365, ctop - 2, 115, 2, C.wood3)
    rect(img, 364, ctop + 1, 116, FLOOR_Y - ctop - 1, C.ink)
    rect(img, 366, ctop + 2, 114, FLOOR_Y - ctop - 3, C.wood1)
    hline(img, 366, ctop + 2, 114, C.wood0)
    for x in range(372, 478, 18):
        rect(img, x, ctop + 5, 14, 14, C.wood0)
        rect(img, x + 1, ctop + 6, 12, 12, C.wood2)
        hline(img, x + 1, ctop + 6, 12, C.wood3)
        vline(img, x + 1, ctop + 6, 12, C.wood3)
    # gold star decal on the middle panel
    S(img, [".g.", "ggg", ".g."], {"g": C.gold3}, 418, 196)
    rect(img, 366, FLOOR_Y - 3, 114, 3, C.wood0)
    # register
    rx = 382
    rect(img, rx, 160, 28, 22, C.ink)
    rect(img, rx + 1, 165, 26, 16, C.paper2)
    hline(img, rx + 1, 165, 26, C.paper1)
    vline(img, rx + 26, 165, 16, C.paper3)
    rect(img, rx + 3, 161, 16, 5, C.ink)
    rect(img, rx + 4, 162, 14, 3, C.lime0)
    text(img, rx + 5, 161, "3.00", C.lime2, name="micro")
    for ky_ in range(168, 178, 3):
        for kx_ in range(rx + 3, rx + 18, 4):
            rect(img, kx_, ky_, 3, 2, C.paper0)
    rect(img, rx + 20, 168, 5, 10, C.red1)
    rect(img, rx - 2, 179, 32, 3, C.paper3)
    # tip jar
    rect(img, 366, 168, 11, 14, C.ink)
    rect(img, 367, 169, 9, 12, C.teal0)
    vline(img, 368, 170, 10, C.teal2)
    rect(img, 368, 176, 7, 4, C.lime1)
    px(img, 371, 175, C.gold2)
    # ticket dispenser case
    tx0, ty0 = 445, 148
    rect(img, tx0, ty0, 33, 34, C.ink)
    rect(img, tx0 + 1, ty0 + 1, 31, 32, C.ink2)
    rect(img, tx0 + 1, ty0 + 1, 31, 5, C.red1)
    hline(img, tx0 + 1, ty0 + 1, 31, C.red2)
    for i in range(6):
        px(img, tx0 + 4 + i * 5, ty0 + 3, C.gold3)
    for r in range(2):
        for cidx in range(4):
            c = roll_cols[(r * 4 + cidx) % len(roll_cols)]
            ticket(img, tx0 + 3 + cidx * 7, ty0 + 8 + r * 12, c, 6, 10)
    line(img, tx0 + 4, ty0 + 31, tx0 + 14, ty0 + 8, C.grey5)
    return img


# =====================================================================================
# bg_title — exterior at night
# =====================================================================================

def bg_title():
    img = canvas(W, H, C.ink)
    HZ = 176
    # sky: flat bands with short checker seams (no smeared gradients)
    bands = [(0, C.ink), (46, C.ink1), (100, C.blue0), (138, C.purp0), (160, C.pink0)]
    pix = img.load()
    for i, (y0, col) in enumerate(bands):
        y1 = bands[i + 1][0] if i + 1 < len(bands) else HZ
        rect(img, 0, y0, W, y1 - y0, col)
        if i > 0:
            prev = bands[i - 1][1]
            for y in range(y0, y0 + 4):
                for x in range(W):
                    if (x + y) % 2 == 0 and y - y0 < 2 or (y - y0 >= 2 and x % 4 == 0 and y % 2 == 0):
                        pix[x, y] = prev
    # stars
    rng = random.Random(66)
    for _ in range(150):
        x, y = rng.randrange(W), rng.randrange(150)
        if 112 <= x <= 368 and 14 <= y <= 116:
            continue
        c = rng.choice([C.grey4, C.grey4, C.grey5, C.white, C.blue3])
        if y > 110 and c == C.grey4:
            continue
        px(img, x, y, c)
    for (x, y) in ((40, 30), (410, 58), (88, 92), (452, 118), (20, 120)):
        px(img, x, y, C.white)
        for d in (1, 2):
            px(img, x - d, y, C.grey5 if d == 1 else C.grey4); px(img, x + d, y, C.grey5 if d == 1 else C.grey4)
            px(img, x, y - d, C.grey5 if d == 1 else C.grey4); px(img, x, y + d, C.grey5 if d == 1 else C.grey4)
    # moon (crescent)
    disc(img, 428, 34, 12, C.paper0)
    disc(img, 432, 31, 11, C.ink)
    disc(img, 428, 34, 12, C.paper0) if False else None
    for y in range(20, 48):
        for x in range(414, 444):
            if get(img, x, y) == C.paper0 and math.hypot(x + .5 - 433, y + .5 - 30) < 11:
                px(img, x, y, get(img, x - 20, y))
    # redo crescent cleanly
    moon = canvas(W, H)
    disc(moon, 428, 34, 12, C.paper0)
    m2 = canvas(W, H)
    disc(m2, 433, 30, 11, C.white)
    mp, m2p = moon.load(), m2.load()
    for y in range(18, 50):
        for x in range(412, 446):
            if mp[x, y][3] and not m2p[x, y][3]:
                pix[x, y] = C.paper0 if math.hypot(x - 426, y - 38) > 7 else C.paper1
    # far mesas
    poly(img, [(0, 158), (18, 150), (24, 142), (70, 142), (78, 152), (120, 156), (160, 160), (200, 158),
               (240, 162), (300, 160), (330, 150), (336, 144), (380, 144), (388, 154), (430, 158), (W, 156),
               (W, HZ), (0, HZ)], C.ink1)
    hline(img, 24, 142, 46, C.purp1); hline(img, 336, 144, 44, C.purp1)
    line(img, 18, 150, 23, 143, C.purp1); line(img, 330, 150, 335, 145, C.purp1)
    poly(img, [(0, 168), (60, 164), (140, 168), (260, 166), (380, 168), (W, 165), (W, HZ), (0, HZ)], C.ink1)
    # ground
    rect(img, 0, HZ, W, H - HZ, C.ink1)
    hline(img, 0, HZ, W, C.ink2)
    # road
    rect(img, 0, 232, W, 30, C.ink)
    hline(img, 0, 232, W, C.ink2)
    for x in range(0, W, 28):
        rect(img, x + 6, 246, 14, 2, C.gold1)
    rect(img, 0, 262, W, 8, C.ink1)
    hline(img, 0, 262, W, C.ink2)
    # forecourt slab
    poly(img, [(20, 206), (300, 206), (310, 232), (8, 232)], C.ink2)
    for x in range(40, 300, 52):
        line(img, x, 206, x - 6, 231, C.ink1)
    ellipse(img, 160, 226, 10, 2, C.ink1)  # oil stain

    # ---------------- the big pole sign (logo plate) x 120-360, y 20-110
    sx0, sy0, sx1, sy1 = 118, 16, 362, 112
    rect(img, 232, sy1, 16, 8, C.ink)  # pole (disappears behind the canopy)
    rect(img, 234, sy1, 12, 8, C.ink2)
    vline(img, 234, sy1, 8, C.ink3)
    rect(img, sx0, sy0, sx1 - sx0, sy1 - sy0, C.ink)
    rect(img, sx0 + 2, sy0 + 2, sx1 - sx0 - 4, sy1 - sy0 - 4, C.red0)
    rect(img, sx0 + 5, sy0 + 5, sx1 - sx0 - 10, sy1 - sy0 - 10, C.ink)
    rect(img, sx0 + 6, sy0 + 6, sx1 - sx0 - 12, sy1 - sy0 - 12, C.purp0)
    box(img, sx0 + 9, sy0 + 9, sx1 - sx0 - 18, sy1 - sy0 - 18, C.pink1)
    # marquee bulbs
    for x in range(sx0 + 4, sx1 - 3, 6):
        for y in (sy0 + 2, sy1 - 4):
            rect(img, x, y, 2, 2, C.gold3 if (x // 6) % 2 else C.gold2)
    for y in range(sy0 + 8, sy1 - 6, 6):
        for x in (sx0 + 2, sx1 - 4):
            rect(img, x, y, 2, 2, C.gold3 if (y // 6) % 2 else C.gold2)
    # sign glow underneath onto sky (subtle)


    # ---------------- station building (right)
    bx0, by0, bx1, by1 = 318, 132, 480, 206
    rect(img, bx0, by0, bx1 - bx0, by1 - by0, C.ink)
    rect(img, bx0 + 1, by0 + 8, bx1 - bx0, by1 - by0 - 8, C.ink2)
    rect(img, bx0, by0, bx1 - bx0, 10, C.red1)  # fascia stripe
    hline(img, bx0, by0, bx1 - bx0, C.red2)
    hline(img, bx0, by0 + 9, bx1 - bx0, C.red0)
    hline(img, bx0, by0 + 4, bx1 - bx0, C.paper0)
    # roof
    rect(img, bx0 - 4, by0 - 4, bx1 - bx0 + 4, 4, C.ink1)
    hline(img, bx0 - 4, by0 - 4, bx1 - bx0 + 4, C.ink3)
    # windows glowing warm
    for wx0 in (326, 372, 438):
        ww = 38 if wx0 != 438 else 36
        rect(img, wx0, 148, ww, 40, C.ink)
        rect(img, wx0 + 1, 149, ww - 2, 38, C.gold2)
        dither(img, wx0 + 1, 149, ww - 2, 12, C.gold3, 0.5)
        # shelves silhouettes inside
        for sy in (163, 175):
            hline(img, wx0 + 1, sy, ww - 2, C.gold1)
            for j in range(wx0 + 3, wx0 + ww - 4, 5):
                rect(img, j, sy - 5, 3, 5, C.orng1 if (j // 5) % 2 else C.gold1)
        vline(img, wx0 + ww // 2, 149, 38, C.ink)
    # door (glass, lit)
    rect(img, 412, 152, 22, 54, C.ink)
    rect(img, 413, 153, 20, 53, C.gold3)
    vline(img, 423, 153, 53, C.ink)
    # little figure silhouette inside: Sal at the counter
    rect(img, 384, 156, 8, 7, C.wood0); rect(img, 383, 154, 10, 2, C.lime1)
    rect(img, 382, 163, 12, 12, C.wood0)
    # window light spill on forecourt
    pool(img, 312, 206, W, 232, lambda x, y: 0.4 if y < 214 else (0.2 if y < 222 else 0), only=(C.ink2, C.ink1))
    # rooftop neon: a lucky star on a little frame
    rect(img, 392, 116, 2, 12, C.ink2); rect(img, 418, 116, 2, 12, C.ink2)
    star = [(406, 100), (409, 108), (418, 108), (411, 113), (414, 122), (406, 117), (398, 122), (401, 113), (394, 108), (403, 108)]
    for i in range(len(star)):
        x0_, y0_ = star[i]; x1_, y1_ = star[(i + 1) % len(star)]
        line(img, x0_, y0_ + 1, x1_, y1_ + 1, C.pink0)
    for i in range(len(star)):
        x0_, y0_ = star[i]; x1_, y1_ = star[(i + 1) % len(star)]
        line(img, x0_, y0_, x1_, y1_, C.gold3)

    # ---------------- canopy + pumps (left/centre)
    cy = 118
    for pxx in (52, 268):
        rect(img, pxx, cy + 12, 8, 206 - cy - 12, C.ink)
        rect(img, pxx + 1, cy + 12, 6, 206 - cy - 12, C.grey4)
        vline(img, pxx + 1, cy + 12, 206 - cy - 12, C.grey5)
        vline(img, pxx + 6, cy + 12, 206 - cy - 12, C.ink3)
    # light cones from canopy
    for lx in (90, 150, 210, 250):
        pool(img, lx - 50, 177, lx + 50, 232, cone(lx, cy + 14, 5, 34, 232, 0.6), t_solid=0.24, t_dith=0.12)
    rect(img, 30, cy, 262, 14, C.ink)
    rect(img, 31, cy + 1, 260, 12, C.paper0)
    rect(img, 31, cy + 5, 260, 4, C.red1)
    hline(img, 31, cy + 5, 260, C.red2)
    hline(img, 31, cy + 11, 260, C.paper2)
    for lx in (90, 150, 210, 250):
        rect(img, lx - 5, cy + 14, 10, 2, C.white)
    # pumps
    for pxx in (104, 186):
        rect(img, pxx, 166, 22, 40, C.ink)
        rect(img, pxx + 1, 167, 20, 38, C.red1)
        vline(img, pxx + 1, 167, 38, C.red2)
        vline(img, pxx + 19, 167, 38, C.red0)
        vline(img, pxx + 20, 167, 38, C.red0)
        rect(img, pxx + 4, 171, 14, 8, C.ink)
        rect(img, pxx + 5, 172, 12, 6, C.teal1)
        hline(img, pxx + 5, 172, 12, C.teal2)
        rect(img, pxx + 4, 182, 14, 10, C.paper0)
        hline(img, pxx + 5, 185, 12, C.paper2); hline(img, pxx + 5, 188, 12, C.paper2)
        rect(img, pxx + 21, 178, 3, 14, C.ink)
        line(img, pxx + 23, 190, pxx + 26, 204, C.ink)
        rect(img, pxx - 2, 204, 26, 3, C.grey4)
        hline(img, pxx - 2, 204, 26, C.grey5)
        rect(img, pxx + 6, 162, 10, 4, C.ink)
        rect(img, pxx + 7, 163, 8, 3, C.gold2)
    # out-of-order bag on pump 3 (haunted)
    rect(img, 188, 168, 16, 13, C.paper1)
    hline(img, 188, 168, 16, C.paper0)
    px(img, 193, 173, C.ink); px(img, 198, 173, C.ink); hline(img, 194, 176, 4, C.ink2)

    # ---------------- cactus (saguaro) far left
    cxx = 14
    def cact(L):
        rrect(L, cxx + 6, 140, 9, 70, C.felt3, 3)
        rrect(L, cxx, 160, 6, 18, C.felt3, 2)
        rect(L, cxx, 174, 10, 5, C.felt3)
        rrect(L, cxx + 15, 152, 6, 22, C.felt3, 2)
        rect(L, cxx + 12, 170, 9, 5, C.felt3)
    Lc = canvas(W, H)
    cact(Lc)
    shade(Lc, lo=C.felt2, hi=C.felt4, lo_w=2)
    for x in (cxx + 9, cxx + 12):
        for y in range(143, 208, 1):
            if get(Lc, x, y) in (C.felt3,):
                px(Lc, x, y, C.felt2)
    outline(Lc)
    img.alpha_composite(Lc)
    # route shield on a post
    rect(img, 300, 196, 2, 34, C.ink3)
    vline(img, 300, 196, 34, C.grey4)
    sh = canvas(W, H)
    poly(sh, [(292, 180), (310, 180), (310, 191), (301, 198), (292, 191)], C.paper0)
    hline(sh, 293, 181, 17, C.white)
    text(sh, 295, 184, "66", C.ink1, name="micro")
    outline(sh)
    img.alpha_composite(sh)

    # ---------------- the player's beat-up car (facing right) with smoking hood
    car = canvas(W, H)
    x0, y0 = 128, 196
    # body
    poly(car, [(x0, y0 + 10), (x0 + 6, y0 + 6), (x0 + 22, y0 + 6), (x0 + 30, y0 - 6), (x0 + 62, y0 - 6),
               (x0 + 72, y0 + 5), (x0 + 92, y0 + 7), (x0 + 96, y0 + 12), (x0 + 96, y0 + 24), (x0, y0 + 24)], C.orng1)
    Lb = car
    shade(Lb, lo=C.orng0, hi=C.orng2, lo_w=1)
    # mismatched primer door
    rect(car, x0 + 36, y0 + 6, 24, 17, C.teal1)
    hline(car, x0 + 36, y0 + 6, 24, C.teal2)
    vline(car, x0 + 35, y0 + 6, 17, C.orng0); vline(car, x0 + 60, y0 + 6, 17, C.orng0)
    # windows
    poly(car, [(x0 + 31, y0 - 4), (x0 + 47, y0 - 4), (x0 + 47, y0 + 4), (x0 + 25, y0 + 4)], C.blue0)
    poly(car, [(x0 + 50, y0 - 4), (x0 + 61, y0 - 4), (x0 + 68, y0 + 4), (x0 + 50, y0 + 4)], C.blue0)
    line(car, x0 + 54, y0 - 3, x0 + 57, y0 + 3, C.blue2)
    line(car, x0 + 33, y0 - 3, x0 + 29, y0 + 3, C.blue1)
    # duct tape X on the back window
    line(car, x0 + 30, y0 - 3, x0 + 38, y0 + 3, C.grey5)
    line(car, x0 + 38, y0 - 3, x0 + 31, y0 + 3, C.grey5)
    # stuff on roof: bedroll strapped
    rrect(car, x0 + 34, y0 - 11, 22, 5, C.lime1, 2)
    hline(car, x0 + 35, y0 - 11, 20, C.lime2)
    vline(car, x0 + 40, y0 - 11, 5, C.wood1); vline(car, x0 + 50, y0 - 11, 5, C.wood1)
    # bumper, lights
    rect(car, x0 + 90, y0 + 16, 7, 4, C.grey4)
    rect(car, x0 + 92, y0 + 10, 4, 3, C.gold3)
    rect(car, x0, y0 + 12, 3, 4, C.red2)
    rect(car, x0 - 1, y0 + 18, 6, 3, C.grey4)
    # dent + rust
    px(car, x0 + 78, y0 + 14, C.orng0); px(car, x0 + 79, y0 + 15, C.orng0); px(car, x0 + 80, y0 + 14, C.orng0)
    rect(car, x0 + 8, y0 + 18, 5, 3, C.wood1)
    # hood popped open slightly
    poly(car, [(x0 + 72, y0 + 4), (x0 + 89, y0 - 2), (x0 + 91, y0), (x0 + 75, y0 + 6)], C.orng0)
    line(car, x0 + 73, y0 + 4, x0 + 89, y0 - 2, C.orng2)
    # wheels
    for wxx in (x0 + 18, x0 + 76):
        disc(car, wxx, y0 + 24, 7, C.ink)
        disc(car, wxx, y0 + 24, 5, C.ink2)
        disc(car, wxx, y0 + 24, 2, C.grey4)
        px(car, wxx - 1, y0 + 23, C.grey5)
    outline(car)
    img.alpha_composite(car)
    # smoke from the hood (big, chunky puffs drifting up and right)
    puffs = [(x0 + 84, y0 - 4, 4), (x0 + 88, y0 - 9, 4), (x0 + 93, y0 - 14, 6), (x0 + 99, y0 - 18, 5),
             (x0 + 104, y0 - 24, 7), (x0 + 112, y0 - 27, 6), (x0 + 118, y0 - 34, 8), (x0 + 127, y0 - 37, 6),
             (x0 + 132, y0 - 45, 5)]
    sm = canvas(W, H)
    for (pxx, pyy, r) in puffs:
        disc(sm, pxx, pyy, r, C.grey4)
    for (pxx, pyy, r) in puffs:
        disc(sm, pxx - 1, pyy - 2, r - 2, C.grey5)
    for (pxx, pyy, r) in puffs[2::2]:
        px(sm, pxx - r // 2, pyy - r // 2 - 1, C.white); px(sm, pxx - r // 2 + 1, pyy - r // 2 - 1, C.white)
    shade(sm, lo=C.ink3, lo_bottom=True)
    img.alpha_composite(sm)
    # car shadow on ground
    for x in range(x0 - 2, x0 + 100):
        if get(img, x, y0 + 32) not in (C.ink,):
            px(img, x, y0 + 32, C.ink)
    return img


# =====================================================================================
# build
# =====================================================================================

def ground(img):
    bb = img.getbbox()
    d = img.height - bb[3]
    return shift(img, 0, d) if d else img


def check_save(img, key, meta=None):
    bad = palette_check(img, key)
    assert not bad, key
    save_art(img, key, meta=meta)


def build_cast():
    keys = []
    for name, fn in (("sal", sal_fig), ("brenda", brenda_fig), ("vinnie", vinnie_fig), ("sterling", sterling_fig)):
        for f in (0, 1):
            k = f"npc_{name}" if f == 0 else f"npc_{name}_1"
            check_save(ground(fn(f)), k); keys.append(k)
    for n in (0, 1):
        k = f"player_idle_{n}"; check_save(ground(player_fig("idle", n)), k); keys.append(k)
    for n in range(4):
        k = f"player_walk_{n}"; check_save(ground(player_fig("walk", n)), k); keys.append(k)
    return keys


def big_sheet(keys, out, k=6, bg=C.ink3, cols=8):
    ims = [Image.open(os.path.join(ART_DIR, f"{key}.png")).convert("RGBA") for key in keys]
    cw = max(i.width for i in ims) * k + 8
    ch = max(i.height for i in ims) * k + 8
    rows = (len(ims) + cols - 1) // cols
    sheet = Image.new("RGBA", (cw * min(cols, len(ims)), ch * rows), bg)
    for n, im in enumerate(ims):
        r, c = divmod(n, cols)
        sheet.alpha_composite(scale(im, k), (c * cw + 4, r * ch + 4 + (ch - 8 - im.height * k)))
    sheet.save(out)


def scene_test(out):
    bg = Image.open(os.path.join(ART_DIR, "bg_gas_station.png")).convert("RGBA")
    sc = bg.copy()
    def put(key, cx, feet):
        im = Image.open(os.path.join(ART_DIR, key + ".png")).convert("RGBA")
        sc.alpha_composite(im, (cx - im.width // 2, feet - im.height + 1))
    # Sal behind the counter: waist at the counter top
    salim = Image.open(os.path.join(ART_DIR, "npc_sal.png")).convert("RGBA")
    layer = canvas(W, H)
    layer.alpha_composite(salim, (427 - 16, 206 - 56 + 1))
    # the counter occludes his legs: redraw counter front over him
    cut = bg.crop((364, 182, 480, 208))
    layer.alpha_composite(cut, (364, 182))
    # copy register/tip jar/case back on top too
    sc.alpha_composite(layer)
    put("npc_vinnie", 100, 228)
    put("player_idle_0", 200, 228)
    put("npc_brenda", 300, 228)
    put("npc_sterling", 350, 228)
    sc.save(out.replace(".png", "_1x.png"))
    scale(sc, 3).save(out)


if __name__ == "__main__":
    what = sys.argv[1:] or ["cast"]
    if "bg" in what:
        g = bg_gas_station(); check_save(g, "bg_gas_station")
        t = bg_title(); check_save(t, "bg_title")
    if "port" in what:
        pk = []
        for k, im in (("portrait_sal", portrait_sal()), ("portrait_sal_happy", portrait_sal("happy")),
                      ("portrait_sal_worried", portrait_sal("worried")), ("portrait_player", portrait_player()),
                      ("portrait_brenda", portrait_brenda()), ("portrait_vinnie", portrait_vinnie()),
                      ("portrait_sterling", portrait_sterling()), ("portrait_coyote", portrait_coyote())):
            check_save(im, k); pk.append(k)
        big_sheet(pk, os.path.join(PREV, "_station_portraits.png"), k=5, cols=4)
    if "cast" in what:
        ks = build_cast()
        big_sheet(ks, os.path.join(PREV, "_station_cast.png"))
    if "scene" in what:
        scene_test(os.path.join(PREV, "_station_scene.png"))

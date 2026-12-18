import random
"""Props / mascot / display-lettering / UI-frame pack for Midnight Scratch.

Run:  python3 tools/pixel/packs/props.py
Deterministic; writes Resources/Art/<key>.png + previews + contact sheets.
"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from pixlib import *
from PIL import Image, ImageDraw
import numpy as np

PREV = PREVIEW_DIR
PRODUCED = []


def save(img, key, **kw):
    assert not palette_check(img, key), key
    save_art(img, key, **kw)
    PRODUCED.append(key)


# =====================================================================  mask helpers

def to_mask(img):
    return np.array(img)[:, :, 3] > 0


def dilate(m, r=1, diag=True):
    out = m.copy()
    for _ in range(r):
        n = out.copy()
        n[1:, :] |= out[:-1, :]
        n[:-1, :] |= out[1:, :]
        n[:, 1:] |= out[:, :-1]
        n[:, :-1] |= out[:, 1:]
        if diag:
            n[1:, 1:] |= out[:-1, :-1]
            n[:-1, :-1] |= out[1:, 1:]
            n[1:, :-1] |= out[:-1, 1:]
            n[:-1, 1:] |= out[1:, :-1]
        out = n
    return out


def shift(m, dx, dy):
    out = np.zeros_like(m)
    h, w = m.shape
    ys, yd = (slice(0, h - dy), slice(dy, h)) if dy >= 0 else (slice(-dy, h), slice(0, h + dy))
    xs, xd = (slice(0, w - dx), slice(dx, w)) if dx >= 0 else (slice(-dx, w), slice(0, w + dx))
    out[yd, xd] = m[ys, xs]
    return out


def paint(img, m, c):
    a = np.array(img)
    a[m] = c
    img.paste(Image.fromarray(a))


def round_corners(m):
    """Remove convex corner pixels (both orthogonal neighbours empty)."""
    up = shift(m, 0, 1); dn = shift(m, 0, -1); lf = shift(m, 1, 0); rt = shift(m, -1, 0)
    corner = m & (((~up) & (~lf)) | ((~up) & (~rt)) | ((~dn) & (~lf)) | ((~dn) & (~rt)))
    return m & ~corner


# =====================================================================  display lettering

def glyph(ch, name="jersey"):
    f = font(name, 10)
    im = Image.new("L", (40, 40))
    d = ImageDraw.Draw(im)
    d.fontmode = "1"
    d.text((5, 30), ch, font=f, fill=255, anchor="ls")
    a = np.array(im) > 0
    cols = np.where(a.any(0))[0]
    if len(cols) == 0:
        return None
    return a[22:32, cols[0]:cols[-1] + 1]  # baseline window (cap top..descender)


def word_mask(s, k=4, bold=1, spacing=2, bounce=None, space=None):
    """Returns (mask, letters) where letters = list of (x0, y0, x1, y1) bounds per glyph."""
    pieces = []
    x = 0
    for i, ch in enumerate(s):
        if ch == " ":
            x += space if space is not None else 3 * k
            continue
        g = glyph(ch)
        g = np.kron(g, np.ones((k, k), dtype=bool))
        g = np.pad(g, bold + 1)
        g = dilate(g, bold, diag=False) if bold else g
        g = round_corners(g)
        dy = (bounce[i] if bounce else 0)
        pieces.append((x, dy, g))
        x += g.shape[1] - 2 * (bold + 1) + 2 * bold + spacing
    W = x + 40
    miny = min(p[1] for p in pieces)
    H = max(p[2].shape[0] + p[1] - miny for p in pieces) + 2
    M = np.zeros((H, W), dtype=bool)
    letters = []
    for (px_, dy, g) in pieces:
        yy = dy - miny
        M[yy:yy + g.shape[0], px_:px_ + g.shape[1]] |= g
        rows = np.where(g.any(1))[0]
        cols = np.where(g.any(0))[0]
        letters.append((px_ + cols[0], yy + rows[0], px_ + cols[-1] + 1, yy + rows[-1] + 1))
    return M, letters


def letter_fill(img, M, letters, ramp, ox=0, oy=0, shine=True):
    """2-tone face (light top / mid bottom), lit top edge, darker bottom/right inner edge, shine notch."""
    lo, mid, hi, glint = ramp
    H, W = M.shape
    for (x0, y0, x1, y1) in letters:
        h = y1 - y0
        for y in range(y0, y1):
            for x in range(x0, x1):
                if not M[y, x]:
                    continue
                f = (y - y0) / max(1, h)
                c = hi if f < 0.48 else mid
                X, Y = x + ox, y + oy
                above = y > 0 and M[y - 1, x]
                below = y + 1 < H and M[y + 1, x]
                right = x + 1 < W and M[y, x + 1]
                left = x > 0 and M[y, x - 1]
                if not below or not right:
                    c = lo if f >= 0.48 else mid
                if not above:
                    c = glint
                elif not left and f < 0.48:
                    c = glint
                px(img, X, Y, c)
        if shine:
            # little diagonal shine on the first stroke of each letter
            for i in range(3):
                for x in range(x0 + 1, x1):
                    if M[y0 + 2 + i, x] and M[y0 + 2 + i, x - 1]:
                        px(img, x + ox, y0 + 2 + i + oy, glint)
                        break


def display_text(s, k, ramp, extrude, depth, border, bw=2, bounce=None, spacing=2, bold=1,
                 inner_ink=True, pad=1, deco=None):
    M, letters = word_mask(s, k, bold, spacing, bounce)
    # crop
    ys, xs = np.where(M)
    M = M[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    letters = [(a - xs.min(), b - ys.min(), c - xs.min(), d - ys.min()) for (a, b, c, d) in letters]
    m = 1 + bw + 1 + 1 + pad
    H, W = M.shape[0] + depth + 2 * m, M.shape[1] + 2 * m
    L = np.zeros((H, W), bool)
    L[m:m + M.shape[0], m:m + M.shape[1]] = M
    E = np.zeros_like(L)
    for d in range(1, depth + 1):
        E |= shift(L, 0, d)
    E &= ~L
    I = dilate(L | E, 1)
    B = dilate(I, bw) if bw else I
    O = dilate(B, 1, diag=False)
    img = canvas(W, H)
    paint(img, O, C.ink)
    if bw:
        paint(img, B & ~I, border)
        # border lit from top-left: upper rim one step lighter
        Bt = B & ~I & ~shift(B, 0, 1)
        paint(img, Bt, lighter(border))
    paint(img, I & ~(L | E), C.ink)
    paint(img, E, extrude)
    # darker last row of extrusion
    paint(img, E & ~shift(E | L, 0, -1), darker(extrude))
    if inner_ink:
        # ink seam where the face meets its extrusion (keeps letters separable)
        seam = E & shift(L, 0, 1) & ~shift(L, 1, 1)
        paint(img, seam & shift(~L, -1, 0), darker(extrude))
    letter_fill(img, L, [(a + m, b + m, c + m, d + m) for (a, b, c, d) in letters], ramp)
    return img, [(a + m, b + m, c + m, d + m) for (a, b, c, d) in letters]


def sparkle(img, x, y, c=C.white, c2=C.gold3, r=2):
    """4-point pixel twinkle."""
    for i in range(1, r + 1):
        cc = c if i == 1 else c2
        px(img, x + i, y, cc); px(img, x - i, y, cc); px(img, x, y + i, cc); px(img, x, y - i, cc)
    px(img, x, y, c)


def ink_twinkle(img, x, y, r=3, c=C.white, c2=C.gold3):
    """Sparkle with its own ink outline (free-standing)."""
    tmp = canvas(2 * r + 5, 2 * r + 5)
    sparkle(tmp, r + 2, r + 2, c, c2, r)
    outline(tmp)
    blit(img, tmp, x - r - 2, y - r - 2)


# =====================================================================  1) COUNTER PROPS

def scissors(open_=False):
    W, H = 48, 28
    img = canvas(W, H)
    # ---- blades (silver), pointing right, pivot at (21,14)
    pv = (21, 14)
    if not open_:
        # closed: two blades stacked into one long leaf, slight gap line
        poly(img, [(18, 11), (36, 11), (45, 14), (36, 16), (18, 17)], C.grey5)
        poly(img, [(18, 14), (36, 14), (45, 14), (36, 17), (18, 17)], C.grey4)
        hline(img, 20, 11, 15, C.white)
        hline(img, 23, 12, 8, C.white)
        line(img, 36, 11, 44, 14, C.white)
        hline(img, 19, 14, 25, C.ink3)  # blade seam (darker ramp)
        line(img, 36, 17, 43, 15, C.ink3)
        hline(img, 20, 17, 16, C.ink3)
    else:
        # upper blade rotated up, lower blade down
        poly(img, [(18, 10), (30, 5), (41, 1), (43, 2), (32, 9), (22, 14)], C.grey5)
        line(img, 19, 10, 41, 1, C.white)
        line(img, 23, 10, 33, 6, C.white)
        line(img, 22, 13, 42, 2, C.ink3)
        poly(img, [(18, 18), (30, 22), (41, 25), (43, 24), (32, 19), (22, 14)], C.grey4)
        line(img, 22, 15, 42, 24, C.grey5)
        line(img, 19, 18, 41, 25, C.ink3)
    # ---- handles: two pink rings on the left (three-quarter view, chunky)
    for (cx, cy, rx, ry) in ((9, 8.5, 8.5, 6.5), (9, 19.5, 8.5, 6.5)) if not open_ else ((9, 6.5, 8.5, 6.5), (9, 21.5, 8.5, 6.5)):
        ellipse(img, cx, cy, rx, ry, C.pink2)
    hole = []
    for (cx, cy) in (((9, 8.5), (9, 19.5)) if not open_ else ((9, 6.5), (9, 21.5))):
        hole.append((cx, cy))
    # shading on rings: lower-right pink1, top-left highlight pink3
    a = np.array(img)
    for (cx, cy) in hole:
        for y in range(H):
            for x in range(0, 20):
                if tuple(a[y, x]) != C.pink2:
                    continue
                dx, dy = (x + .5 - cx) / 8.5, (y + .5 - cy) / 6.5
                d = math.hypot(dx, dy)
                if d > 1.05:
                    continue
                if dx + dy > 0.75:
                    px(img, x, y, C.pink1)
                elif dx + dy < -0.85 and d > 0.75:
                    px(img, x, y, C.pink3)
    # punch the finger holes (transparent), with pink0 inner rim
    for (cx, cy) in hole:
        ellipse(img, cx, cy, 5.0, 3.0, C.pink0)
        ellipse(img, cx + 0.5, cy + 0.5, 4.5, 2.6, C.clear)
    # neck joining rings to pivot
    if not open_:
        poly(img, [(14, 10), (20, 12), (20, 16), (14, 18)], C.pink2)
        hline(img, 15, 11, 5, C.pink3)
        hline(img, 15, 16, 5, C.pink1)
        hline(img, 15, 17, 4, C.pink1)
        line(img, 16, 14, 20, 14, C.pink1)
    else:
        poly(img, [(14, 9), (21, 12), (21, 16), (14, 19)], C.pink2)
        line(img, 15, 10, 20, 12, C.pink3)
        line(img, 15, 18, 20, 16, C.pink1)
    # pivot screw (teal, like a little gem)
    disc(img, pv[0] + 0.5, pv[1], 2.2, C.teal1)
    px(img, pv[0] - 1, pv[1] - 2, C.teal3); px(img, pv[0], pv[1] - 2, C.teal2)
    px(img, pv[0] - 1, pv[1] - 1, C.teal2)
    px(img, pv[0], pv[1], C.teal0); px(img, pv[0] + 1, pv[1] - 1, C.teal0)
    outline(img)
    return img


def tip_jar():
    W, H = 24, 30
    img = canvas(W, H)
    rrect(img, 2, 6, 20, 23, C.teal0, 3)
    # neck / rim (screw thread)
    rect(img, 4, 2, 16, 4, C.grey4)
    hline(img, 5, 2, 14, C.grey5)
    hline(img, 5, 3, 3, C.white)
    hline(img, 4, 5, 16, C.ink3)
    px(img, 4, 2, C.clear); px(img, 19, 2, C.clear)
    # contents: stack of folded bills
    poly(img, [(3, 20), (12, 17), (20, 19), (20, 27), (3, 27)], C.lime1)
    line(img, 3, 20, 12, 17, C.lime2); line(img, 12, 17, 20, 19, C.lime2)
    line(img, 4, 23, 11, 21, C.lime0); line(img, 12, 21, 19, 23, C.lime0)
    px(img, 8, 20, C.lime3)
    # one bill poking up, folded diagonally
    poly(img, [(12, 3), (17, 0), (20, 8), (15, 11)], C.lime2)
    line(img, 12, 3, 17, 0, C.lime3)
    line(img, 15, 11, 20, 8, C.lime1)
    px(img, 16, 5, C.lime0); px(img, 16, 6, C.lime0); px(img, 17, 5, C.lime1)
    # coins: a neat little pile in the front
    for (cx, cy) in ((6, 25), (9, 26), (8, 24), (15, 26), (18, 25)):
        rect(img, cx - 1, cy - 1, 3, 2, C.gold2)
        px(img, cx - 1, cy - 1, C.gold3)
        px(img, cx + 1, cy, C.gold1)
    hline(img, 3, 27, 18, C.lime0)
    # glass: rim light, edge, reflections
    vline(img, 3, 8, 18, C.teal1)
    vline(img, 4, 7, 3, C.teal3)
    px(img, 4, 18, C.teal2); px(img, 4, 19, C.teal2)
    px(img, 5, 7, C.white)
    vline(img, 20, 9, 17, C.teal1)
    hline(img, 5, 6, 14, C.teal1)
    # masking-tape label with "TIPS"
    rect(img, 5, 10, 14, 7, C.paper1)
    hline(img, 5, 10, 14, C.paper0)
    hline(img, 6, 16, 13, C.paper2)
    px(img, 4, 11, C.paper1); px(img, 19, 14, C.paper1); px(img, 18, 10, C.paper2)
    text(img, 6, 11, "TIPS", C.red1, name="micro")
    outline(img)
    return img


def auto_scratcher(frame=0):
    """'The Scratch-O-Matic 66': lime desktop gizmo, hopper on top, window, rubber wheel crank on the right."""
    W, H = 44, 40
    img = canvas(W, H)
    # feet
    rect(img, 6, 35, 6, 3, C.ink2); rect(img, 28, 35, 6, 3, C.ink2)
    hline(img, 6, 35, 6, C.ink3); hline(img, 28, 35, 6, C.ink3)
    # body: rounded chunky box, three-quarter: top face lighter
    rrect(img, 3, 9, 34, 27, C.lime1, 3)
    rrect(img, 3, 9, 34, 7, C.lime2, 3)   # top face
    hline(img, 5, 9, 30, C.lime3)
    hline(img, 3, 16, 34, C.lime0)  # top/front crease (darker ramp)
    vline(img, 36, 17, 17, C.lime0)
    hline(img, 5, 34, 31, C.lime0)
    vline(img, 3, 17, 16, C.lime2)
    # teal front stripe
    rect(img, 4, 30, 32, 3, C.teal1)
    hline(img, 4, 30, 32, C.teal2)
    hline(img, 4, 32, 32, C.teal0)
    # hopper on top (teal funnel) with a ticket in it
    poly(img, [(11, 3), (29, 3), (26, 10), (14, 10)], C.teal1)
    line(img, 11, 3, 29, 3, C.teal2); line(img, 12, 4, 15, 9, C.teal2)
    line(img, 28, 4, 25, 9, C.teal0)
    rect(img, 15, 7, 10, 2, C.ink1)   # slot
    # ticket poking out of the hopper (pink scratch card)
    rect(img, 16, 1, 8, 7, C.paper0)
    rect(img, 17, 2, 6, 3, C.grey4)
    px(img, 18, 3, C.grey5); px(img, 20, 3, C.gold2)
    hline(img, 16, 6, 8, C.pink2)
    # window (scratch chamber) showing a card being scratched
    rect(img, 7, 18, 20, 10, C.ink1)
    rect(img, 8, 19, 18, 8, C.teal0)
    rect(img, 10, 20, 12, 6, C.paper1)
    rect(img, 11, 21, 10, 4, C.grey4)
    # scratch progress changes with frame
    sc = 4 if frame == 0 else 7
    rect(img, 11, 21, sc, 4, C.gold2)
    px(img, 11, 21, C.gold3)
    # little scraper arm
    ax = 11 + sc
    vline(img, ax, 19, 6, C.grey5)
    px(img, ax, 25, C.ink2)
    # glass glint
    px(img, 8, 19, C.teal3); px(img, 9, 19, C.teal2); px(img, 8, 20, C.teal2)
    line(img, 23, 19, 25, 21, C.teal1)
    # status lights
    lights = [(30, 19), (30, 23)]
    on = [C.red2, C.lime3] if frame == 0 else [C.gold2, C.pink2]
    off = [C.red0, C.lime0]
    for i, (lx, ly) in enumerate(lights):
        rect(img, lx, ly, 3, 3, C.ink1)
        c = on[i] if (frame + i) % 2 == 0 else off[i]
        px(img, lx + 1, ly + 1, c)
        if (frame + i) % 2 == 0:
            px(img, lx + 1, ly, lighter(c)); px(img, lx, ly + 1, lighter(c))
    # output tray lip at bottom front
    rect(img, 9, 28, 16, 2, C.ink2)
    hline(img, 9, 28, 16, C.ink3)
    # duct-tape patch (comedy)
    rect(img, 28, 26, 6, 3, C.grey4)
    hline(img, 28, 26, 6, C.grey5)
    px(img, 33, 28, C.ink3)
    # rubber wheel on right side (crank)
    cx, cy = 39.5, 22.5
    disc(img, cx, cy, 4.5, C.red1)
    ring(img, cx, cy, 4.5, C.red0, 1)
    disc(img, cx, cy, 1.5, C.grey4)
    spokes = [(0, -3), (3, 0), (0, 3), (-3, 0)] if frame == 0 else [(2, -2), (2, 2), (-2, 2), (-2, -2)]
    for dx, dy in spokes:
        line(img, int(cx), int(cy), int(cx) + dx, int(cy) + dy, C.red0)
    px(img, int(cx) - 2, int(cy) - 3, C.red2)
    px(img, int(cx) - 3, int(cy) - 2, C.red2)
    px(img, int(cx), int(cy), C.grey5)
    # crank handle knob on wheel rim
    kx, ky = (int(cx) + 1, int(cy) - 5) if frame == 0 else (int(cx) + 4, int(cy) - 3)
    rect(img, kx, ky, 2, 2, C.gold2); px(img, kx, ky, C.gold3)
    # brand plate on the top face
    rect(img, 6, 11, 8, 4, C.paper0)
    hline(img, 6, 14, 8, C.paper2)
    text(img, 7, 10, "66", C.red1, name="micro")
    outline(img)
    return img


def magnet():
    W, H = 28, 28
    img = canvas(W, H)
    cx, cy = 14.0, 13.0
    ang = math.radians(-35)
    ca, sa = math.cos(ang), math.sin(ang)
    Rc, half = 6.0, 3.4
    red = np.zeros((H, W), bool); sil = np.zeros((H, W), bool); spec = np.zeros((H, W), bool)
    seam = np.zeros((H, W), bool)
    for y in range(H):
        for x in range(W):
            dx, dy = x + .5 - cx, y + .5 - cy
            u = dx * ca + dy * sa
            v = -dx * sa + dy * ca
            v0 = -2.0
            if v <= v0:
                s_ = math.hypot(u, v - v0) - Rc
            else:
                s_ = abs(u) - Rc
            if abs(s_) > half or v > 9.5:
                continue
            if v > 4.5:
                sil[y, x] = True
            elif v > 3.5:
                seam[y, x] = True
            else:
                red[y, x] = True
                if 0.6 < s_ < 2.0 and v < v0 and u < 2.5:
                    spec[y, x] = True
    paint(img, red, C.red2)
    paint(img, seam, C.red0)
    paint(img, sil, C.grey5)
    M = red | sil | seam
    up, lf, dn, rt = shift(M, 0, 1), shift(M, 1, 0), shift(M, 0, -1), shift(M, -1, 0)
    paint(img, red & (~dn | ~rt), C.red1)
    paint(img, red & dn & rt & (~shift(M, -1, -1)), C.red1)
    paint(img, red & (~up | ~lf), C.red3)
    paint(img, spec, C.red3)
    paint(img, sil & (~dn | ~rt), C.grey4)
    paint(img, sil & (~up | ~lf), C.white)
    outline(img)
    # glint
    a = np.array(img)
    return img


def lamp():
    """Desk-lamp head peeking in from the top edge (arm off-screen above)."""
    W, H = 64, 40
    img = canvas(W, H)
    # hinge + arm stub at the very top
    rect(img, 28, 0, 8, 4, C.ink2); hline(img, 28, 0, 8, C.ink3); px(img, 29, 1, C.grey4)
    # cone shade: narrow at top edge, flaring to the opening
    poly(img, [(22, 2), (42, 2), (57, 27), (7, 27)], C.teal1)
    ellipse(img, 32, 3.5, 10.5, 3, C.teal1)
    # hard-stepped cylindrical shading (light from top-left)
    a = np.array(img)
    for y in range(H):
        for x in range(W):
            if tuple(a[y, x]) != C.teal1:
                continue
            # horizontal position relative to the cone's width at this row
            t = y / 27
            l, r = 22 - 15 * t, 42 + 15 * t
            f = (x - l) / max(1, (r - l))
            if f < 0.10:
                c = C.teal2
            elif f < 0.26:
                c = C.teal3 if f < 0.18 else C.teal2
            elif f < 0.70:
                c = C.teal1
            else:
                c = C.teal0
            px(img, x, y, c)
    # dithered transition between mid and shadow
    dither_mask(img, lambda x, y: 0 < y < 27 and abs((x - (22 - 15 * y / 27)) / (20 + 30 * y / 27) - 0.64) < 0.06,
                C.teal0, lambda x, y: 0.5)
    # opening: rim lip + glowing bulb
    ellipse(img, 32, 29, 26, 8, C.teal2)
    ellipse(img, 32, 29.5, 25, 7, C.ink1)
    ellipse(img, 32, 31, 22, 5.5, C.gold2)
    ellipse(img, 32, 31.5, 18, 4.2, C.gold3)
    ellipse(img, 32, 32, 10, 2.6, C.white)
    # rim shading on the right
    a = np.array(img)
    for y in range(20, H):
        for x in range(W):
            if tuple(a[y, x]) == C.teal2 and x > 44:
                px(img, x, y, C.teal1)
    # glints on the cone
    px(img, 26, 6, C.white); px(img, 25, 8, C.white); vline(img, 24, 10, 3, C.teal3)
    # dent sticker (comedy: duct tape on the shade)
    rect(img, 44, 12, 5, 3, C.grey4); hline(img, 44, 12, 5, C.grey5)
    outline(img)
    # the arm continues off the top edge: clear outline row at y=0 above hinge
    for x in range(27, 37):
        if get(img, x, 0) == C.ink and 28 <= x <= 35:
            px(img, x, 0, C.ink2)
    return img


def coffee():
    W, H = 20, 20
    img = canvas(W, H)
    # handle (white enamel loop) on the right
    rrect(img, 14, 7, 5, 7, C.grey5, 1)
    rect(img, 15, 9, 2, 3, C.clear)
    hline(img, 15, 7, 3, C.white)
    vline(img, 18, 8, 5, C.grey4)
    hline(img, 15, 13, 3, C.grey4)
    # rim: white enamel with a red diner stripe, then coffee
    disc(img, 9, 10, 8.4, C.white)
    disc(img, 9, 10, 7.4, C.red1)
    disc(img, 9, 10, 6.4, C.white)
    disc(img, 9, 10, 5.7, C.grey5)
    disc(img, 9, 10, 5.0, C.wood0)
    disc(img, 8.5, 9.5, 4.0, C.wood1)
    disc(img, 9.3, 10.3, 3.3, C.wood0)
    # lamp reflection on the coffee
    px(img, 6, 7, C.wood3); px(img, 7, 7, C.wood2); px(img, 6, 8, C.wood2)
    px(img, 11, 13, C.wood1); px(img, 12, 12, C.wood1)
    # rim shading
    a = np.array(img)
    for y in range(H):
        for x in range(W):
            c = tuple(a[y, x])
            dx, dy = x + .5 - 9, y + .5 - 10
            if c == C.white and dx + dy > 5:
                px(img, x, y, C.grey5)
            if c == C.red1 and dx + dy < -5:
                px(img, x, y, C.red2)
            if c == C.red1 and dx + dy > 6:
                px(img, x, y, C.red0)
    px(img, 4, 4, C.white)
    # coffee drip down the side of the rim (Sal pours like a maniac)
    px(img, 13, 15, C.wood1); px(img, 13, 16, C.wood0); px(img, 14, 16, C.wood1)
    outline(img)
    return img


# =====================================================================  2) LUCKY COYOTE BOBBLEHEAD

COY_HEAD = [
    # 20x16, three-quarter view facing right so the long muzzle reads. Lit from the top-left.
    # t=dark ear tip r=rufous i=inner ear G=grizzled grey-brown F=tan L=light tan W=cream w=cream shade
    # E=amber e=amber low P=pupil N=nose n=nose glint M=mouth line
    "..t.........t.......",
    "..tt.......tt.......",
    ".rtir.....ritr......",
    ".riir.....riir......",
    ".riiLL...Griir......",
    ".rLLLFGGGGGGGr......",
    "rLLFFFGGGGGFGGr.....",
    "rLLLFFFGFFLLFGrrr...",
    "FLLEPLFFFLEPLFrrrrr.",
    "LFFePFFFFFePFGrrrrnN",
    "LLFFFFFFFFFGWWWWWWNN",
    "WLLFFFFFFFGWMMMMMM..",
    "WWLLFFFFGWWWWWw.....",
    ".WWLLLLWWWWWww......",
    "..WWWWWWWWWw.w......",
    "...W.WwWw...........",
]

COY_BODY = [
    # 16x8 sitting coyote holding its own scratch ticket; bushy tail with a black tip on the left.
    "......LFFG......",
    ".....LFWWFG.....",
    ".tt.LLWWWWFG....",
    ".GF.LccccccFG...",
    ".GFLLcKKKgcFG...",
    "..GFLccccccGG...",
    "...LFFWWWWFGG...",
    "...LLLG..GLGG...",
]


def _coy_pal(stage):
    return {"t": C.wood0, "r": C.wood2, "i": C.paper0, "G": C.paper3, "F": C.paper2, "L": C.paper1,
            "W": C.paper0, "w": C.paper1, "E": C.gold2, "e": C.gold1, "P": C.ink, "N": C.ink, "n": C.grey4,
            "M": C.paper3}


def _ticket_pal(stage):
    return {"c": {1: C.paper1, 2: C.pink2, 3: C.gold2}[stage], "K": C.grey5, "g": C.white}


def coyote_head(stage):
    s = sprite(COY_HEAD, _coy_pal(stage))
    if stage == 1:
        # cheap paint: chipped near ear tip and a scuff on the brow show bare grey plastic
        px(s, 2, 0, C.grey4); px(s, 3, 1, C.grey5)
        px(s, 7, 6, C.grey5)
    if stage == 2:
        # wraparound shades with a teal glint
        hline(s, 2, 7, 12, C.ink)
        for x0 in (2, 9):
            rect(s, x0, 8, 4, 2, C.ink)
            px(s, x0 + 1, 8, C.teal2); px(s, x0 + 2, 8, C.teal1)
        hline(s, 6, 8, 3, C.ink1)
    if stage == 3:
        # smug half-lidded eyes
        for x0 in (3, 10):
            px(s, x0, 8, C.paper3); px(s, x0 + 1, 8, C.paper3)
            px(s, x0, 9, C.gold2); px(s, x0 + 1, 9, C.ink)
        # crown worn between the ears, drawn into the head so it bobbles with it
        cr = sprite([
            "Y..Y..Y",
            "YY.Y.YY",
            "yYYYYYY",
            "yYYyYYY",
            "YrYtYrY",
            "ddddddd",
            "ooooooo",
        ], {"y": C.gold3, "Y": C.gold2, "d": C.gold1, "o": C.gold0, "r": C.red2, "t": C.teal2})
        out = canvas(s.width, s.height + 3)
        blit(out, s, 0, 3)
        blit(out, cr, 4, 1)
        s = out
    return s


def coyote_body(stage, w):
    """Sitting coyote on a little base. Returns image of width w, 16 tall (base rows 10-14)."""
    img = canvas(w, 16)
    cx = w // 2
    pal = dict(_coy_pal(stage)); pal.update(_ticket_pal(stage))
    body = sprite(COY_BODY, pal)
    if stage == 3:
        # royal cape behind the body
        poly(img, [(cx - 4, 1), (cx + 3, 1), (cx + 6, 9), (cx - 7, 9)], C.red1)
        line(img, cx + 3, 1, cx + 6, 9, C.red0)
        hline(img, cx - 6, 9, 12, C.white); px(img, cx - 4, 9, C.ink2); px(img, cx + 1, 9, C.ink2)
    blit(img, body, cx - 8, 2)
    if stage == 2:
        # red bandana
        hline(img, cx - 3, 1, 5, C.red2); px(img, cx - 1, 2, C.red1); px(img, cx, 2, C.red1); px(img, cx - 2, 1, C.red3)
    bw = w - 4
    if stage == 1:
        rrect(img, 2, 10, bw, 5, C.grey4, 1)
        hline(img, 3, 10, bw - 2, C.grey5)
        hline(img, 3, 14, bw - 2, C.ink3)
        # chipped corner + bargain sticker
        px(img, 2 + bw - 1, 10, C.clear); px(img, 2 + bw - 2, 10, C.ink3)
        rect(img, 4, 11, 4, 2, C.orng2); px(img, 4, 11, C.gold3)
    elif stage == 2:
        rrect(img, 2, 10, bw, 5, C.wood1, 1)
        hline(img, 3, 10, bw - 2, C.wood2)
        hline(img, 3, 14, bw - 2, C.wood0)
        rect(img, cx - 4, 11, 8, 3, C.gold2)
        hline(img, cx - 4, 13, 8, C.gold1); px(img, cx - 4, 11, C.gold3)
        hline(img, cx - 2, 12, 4, C.gold0)
    else:
        rrect(img, 2, 10, bw, 5, C.gold1, 1)
        hline(img, 3, 10, bw - 2, C.gold2); px(img, 3, 10, C.gold3); px(img, 4, 10, C.gold3)
        hline(img, 3, 14, bw - 2, C.gold0)
        hline(img, 3, 12, bw - 2, C.gold0)
        rect(img, cx - 1, 11, 3, 3, C.pink2); px(img, cx - 1, 11, C.pink3); px(img, cx + 1, 13, C.pink1)
    return img


def bobble(stage, tilt=False):
    W, H = {1: (24, 34), 2: (26, 36), 3: (28, 40)}[stage]
    img = canvas(W, H)
    head = coyote_head(stage)
    hw, hh = head.size
    body = coyote_body(stage, W - 2)
    by = H - 1 - body.height
    blit(img, body, 1, by)
    # spring neck
    neck_x = W // 2 - 1
    for y in range(by - 1, by + 3):
        px(img, neck_x, y, C.grey4 if y % 2 else C.grey5)
        px(img, neck_x + 1, y, C.ink3 if y % 2 else C.grey4)
    hx = (W - hw) // 2 + 1
    hy = by - hh
    if tilt:
        # bobble frame: head rocks back — top rows shear 2px left, middle 1px
        sheared = canvas(hw + 2, hh)
        for y in range(hh):
            off = 0 if y < hh * 0.4 else (1 if y < hh * 0.75 else 2)
            sheared.alpha_composite(head.crop((0, y, hw, y + 1)), (off, y))
        head = sheared
        hx -= 2
    blit(img, head, hx, hy)
    outline(img)
    if stage == 3:
        if not tilt:
            ink_twinkle(img, W - 4, 4, 2)
        else:
            ink_twinkle(img, W - 3, 9, 2)
    return img


# =====================================================================  3) TITLE LOGO

def ribbon(w, h, fill, txt=None, txt_c=C.white):
    img = canvas(w, h)
    # banner with folded tails
    rect(img, 4, 0, w - 8, h - 1, fill)
    poly(img, [(0, 2), (5, 2), (5, h - 1), (0, h - 1), (2, (h + 1) // 2)], darker(fill))
    poly(img, [(w - 1, 2), (w - 6, 2), (w - 6, h - 1), (w - 1, h - 1), (w - 3, (h + 1) // 2)], darker(fill))
    hline(img, 5, 0, w - 10, lighter(fill))
    hline(img, 5, h - 2, w - 10, darker(fill))
    if txt:
        tw, _ = text_size(txt, "micro")
        text(img, (w - tw) // 2, 2, txt, txt_c, name="micro")
    return img


def coin(r=7.5):
    s = int(r * 2 + 3)
    img = canvas(s, s)
    c = s / 2
    disc(img, c, c, r, C.gold1)
    disc(img, c - 0.5, c - 0.5, r - 1, C.gold2)
    ring(img, c, c, r - 2.0, C.gold1, 1)
    # star stamped in the middle
    st = sprite(["..Y..", ".YYY.", "YYYYY", ".Y.Y."], {"Y": C.gold3})
    blit(img, st, int(c) - 2, int(c) - 2)
    px(img, int(c - r + 2), int(c - r + 2), C.white)
    px(img, int(c - r + 3), int(c - r + 1), C.gold3)
    outline(img)
    return img


def title_logo():
    W, H = 240, 96
    img = canvas(W, H)
    mid, _ = display_text("MIDNIGHT", 4, (C.pink1, C.pink2, C.pink3, C.white), C.pink0, 3, C.teal2, bw=2,
                          bounce=[0] * 8, spacing=3)
    scr, _ = display_text("SCRATCH", 5, (C.gold1, C.gold2, C.gold3, C.white), C.gold0, 4, C.teal2, bw=2,
                          bounce=[0, 0, 0, 0, 0, 0, 0], spacing=3)
    blit(img, scr, (W - scr.width) // 2, 31)
    blit(img, mid, (W - mid.width) // 2 - 10, 0)
    # lucky coin rolling off the end of MIDNIGHT
    cn = coin(10.5)
    blit(img, cn, (W + mid.width) // 2 - 10, 3)
    # subtitle ribbon pinned across the bottom of SCRATCH
    label = "ROUTE 66 - FUEL N' FORTUNE"
    tw, _ = text_size(label, "micro")
    rb = ribbon(tw + 20, 11, C.pink1, label, C.white)
    rbo = canvas(rb.width + 2, rb.height + 2)
    blit(rbo, rb, 1, 1)
    outline(rbo)
    blit(img, rbo, (W - rbo.width) // 2, H - rbo.height)
    ink_twinkle(img, 12, 44, 3)
    ink_twinkle(img, W - 12, 20, 2)
    ink_twinkle(img, 36, 12, 1)
    return img


# =====================================================================  4) PRIZE LETTERING

def stack_words(lines, W, H, gap=-2, xo=None):
    img = canvas(W, H)
    total = sum(l.height for l in lines) + gap * (len(lines) - 1)
    y = (H - total) // 2
    for i, l in enumerate(lines):
        dx = xo[i] if xo else 0
        blit(img, l, (W - l.width) // 2 + dx, y)
        y += l.height + gap
    return img


def big_prize():
    a, _ = display_text("BIG PRIZE!", 5, (C.gold1, C.gold2, C.gold3, C.white), C.gold0, 4, C.pink2, bw=2,
                        bounce=[2, -2, 1, 0, 0, -3, 2, -2, 3, -5], spacing=3)
    img = canvas(200, 80)
    blit(img, a, (200 - a.width) // 2, (80 - a.height) // 2 + 2)
    ink_twinkle(img, 188, 9, 3)
    ink_twinkle(img, 8, 66, 2)
    ink_twinkle(img, 60, 6, 1)
    return img


def mega_prize():
    ramp = (C.lime0, C.lime1, C.lime2, C.lime3)
    a, _ = display_text("MEGA", 5, ramp, C.teal0, 4, C.pink2, bw=2, bounce=[1, -2, 2, -1], spacing=3)
    b, _ = display_text("PRIZE!!", 5, ramp, C.teal0, 4, C.pink2, bw=2,
                        bounce=[0, -3, 1, -2, 2, -4, -1], spacing=3)
    img = stack_words([a, b], 220, 90, gap=-10, xo=[-30, 20])
    ink_twinkle(img, 160, 12, 3, C.white, C.lime3)
    ink_twinkle(img, 22, 74, 3, C.white, C.pink3)
    ink_twinkle(img, 206, 40, 1, C.white, C.lime3)
    return img


def jackpot():
    ramp = (C.pink1, C.pink2, C.pink3, C.white)
    a, _ = display_text("JACKPOT!", 5, ramp, C.pink0, 4, C.gold2, bw=2,
                        bounce=[1, -1, 2, -2, 1, -1, 2, -3], spacing=3)
    img = canvas(a.width + 8, a.height + 8)
    blit(img, a, 4, 4)
    ink_twinkle(img, img.width - 6, 6, 2)
    return img


# =====================================================================  5) STARBURST

def starburst(light, light_rim, dark, dark_rim, core, rays=9, phase=0):
    """Comic prize burst: a straight-edged explosion star (alternating long/short needle spikes with jittered
    angles), wedges in alternating colours, a hard rim band, and a hot core. No curves except the core."""
    W = H = 200
    img = canvas(W, H)
    cx = cy = 100
    n = rays * 2
    rng = random.Random(66 + phase)
    step = 2 * math.pi / n
    pts, tips = [], []
    for i in range(n):
        # phase 1 = the "flicker" frame: every spike shifted half a step, long/short swapped
        ang = -math.pi / 2 + (i + 0.5 * phase) * step + rng.uniform(-0.06, 0.06)
        L = (98 if i % 2 == 0 else 78) - rng.randint(0, 6)
        tips.append(ang)
        pts.append((cx + L * math.cos(ang), cy + L * math.sin(ang)))
        va = -math.pi / 2 + (i + 0.5 + 0.5 * phase) * step
        r = 44 + rng.randint(-3, 3)
        pts.append((cx + r * math.cos(va), cy + r * math.sin(va)))
    m = Image.new("L", (W, H), 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    mp = m.load()
    pix = img.load()
    for y in range(H):
        for x in range(W):
            if not mp[x, y]:
                continue
            dx, dy = x + .5 - cx, y + .5 - cy
            d = math.hypot(dx, dy)
            th = math.atan2(dy, dx)
            # nearest spike by angle
            i = min(range(n), key=lambda k: abs((th - tips[k] + math.pi) % (2 * math.pi) - math.pi))
            long_ = i % 2 == 0
            edge = any(not (0 <= x + ox < W and 0 <= y + oy < H and mp[x + ox, y + oy])
                       for ox, oy in ((3, 0), (-3, 0), (0, 3), (0, -3), (2, 2), (-2, -2), (2, -2), (-2, 2)))
            if d < 24:
                c = core
            elif edge:
                c = light_rim if long_ else dark_rim
            else:
                c = light if long_ else dark
            pix[x, y] = c
    dither_mask(img, lambda x, y: 24 <= math.hypot(x + .5 - cx, y + .5 - cy) < 30 and get(img, x, y) != C.clear,
                core, lambda x, y: 0.5)
    outline(img)
    return img


RIB_RED = (C.red0, C.red1, C.red2, C.red3)
RIB_PURP = (C.purp0, C.purp1, C.purp2, C.purp3)


def prize_ribbon(ramp, W=264, H=34):
    """Prize amount ribbon: a fat banner with gold piping and swallow-tail ends folded behind it."""
    d0, d1, d2, d3 = ramp
    img = canvas(W, H)
    TW, TH, TY = 30, 20, 13
    for side in (0, 1):
        tail = canvas(TW, TH)
        rect(tail, 0, 0, TW, TH, d1)
        hline(tail, 0, 1, TW, d2)
        rect(tail, 0, TH - 4, TW, 4, d0)
        for y in range(TH):
            depth = 8 - abs(2 * y - (TH - 1)) * 8 // TH
            for x in range(depth):
                px(tail, x if side == 0 else TW - 1 - x, y, C.clear)
        blit(img, tail, 0 if side == 0 else W - TW, TY)
    bx, bw = 20, W - 40
    # folds: dark wedge where each tail tucks under the band
    for k in range(5):
        vline(img, bx - 1 - k, TY, 5 - k, d0)
        vline(img, bx + bw + k, TY, 5 - k, d0)
    rect(img, bx, 2, bw, 24, d1)
    rect(img, bx, 2, bw, 9, d2)
    dither(img, bx, 10, bw, 3, d2, 0.5)
    rect(img, bx, 21, bw, 5, d0)
    hline(img, bx, 3, bw, d3)
    hline(img, bx, 5, bw, C.gold2)
    hline(img, bx, 22, bw, C.gold1)
    for x in range(bx + 3, bx + bw - 3, 6):
        px(img, x, 5, C.gold3)
    outline(img)
    return img


# =====================================================================  6) GAMEPAD

def _sdf_grid(W, H):
    ys, xs = np.mgrid[0:H, 0:W].astype(float)
    return xs + 0.5, ys + 0.5


def _sd_rbox(X, Y, cx, cy, hw, hh, r):
    qx = np.abs(X - cx) - (hw - r)
    qy = np.abs(Y - cy) - (hh - r)
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r


def _sd_circle(X, Y, cx, cy, r):
    return np.hypot(X - cx, Y - cy) - r


def _sd_capsule(X, Y, ax, ay, bx, by, r):
    px_, py_ = X - ax, Y - ay
    vx, vy = bx - ax, by - ay
    h = np.clip((px_ * vx + py_ * vy) / (vx * vx + vy * vy), 0, 1)
    return np.hypot(px_ - vx * h, py_ - vy * h) - r


def _smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)


def _smax(a, b, k):
    return -_smin(-a, -b, k)


def _clean(M):
    """Pixel-art cleanup: drop 1px spurs / fill 1px notches so arcs read as clean steps."""
    for _ in range(2):
        n = (shift(M, 1, 0).astype(int) + shift(M, -1, 0) + shift(M, 0, 1) + shift(M, 0, -1))
        M = (M & (n >= 2)) | (~M & (n >= 3))
    return M


def _pad_btn(ramp, letter):
    """11x11 face button: ink ring, cap in ramp[2], top-left lit, bottom-right in ramp[1], dark letter."""
    rows = [
        "...kkkkk...",
        ".kk33222kk.",
        ".k3322222k.",
        "k332222221k",
        "k322222221k",
        "k222222221k",
        "k222222211k",
        "k222222211k",
        ".k2221111k.",
        ".kk11111kk.",
        "...kkkkk...",
    ]
    s = sprite(rows, {"k": C.ink, "3": ramp[3], "2": ramp[2], "1": ramp[1]})
    G = {"A": [".#.", "#.#", "###", "#.#", "#.#"],
         "B": ["##.", "#.#", "##.", "#.#", "##."],
         "X": ["#.#", "#.#", ".#.", "#.#", "#.#"],
         "Y": ["#.#", "#.#", ".#.", ".#.", ".#."]}[letter]
    for yy, row in enumerate(G):
        for xx, ch in enumerate(row):
            if ch == "#":
                px(s, 4 + xx, 3 + yy, ramp[0])
    return s


def gamepad():
    W, H = 160, 100
    img = canvas(W, H)
    X, Y = _sdf_grid(W, H)
    # ---- silhouette as a signed-distance field (smooth unions = confident curves)
    d = _sd_rbox(X, Y, 80, 41, 64, 25, 15)
    d = _smin(d, _sd_circle(X, Y, 42, 35, 22), 6)
    d = _smin(d, _sd_circle(X, Y, 118, 35, 22), 6)
    d = _smin(d, _sd_capsule(X, Y, 42, 46, 25, 84, 14), 12)
    d = _smin(d, _sd_capsule(X, Y, 118, 46, 135, 84, 14), 12)
    d = _smax(d, -_sd_circle(X, Y, 80, 101, 32), 8)        # arch between the grips
    M = _clean(d < 0)
    # ---- triggers (behind the shell, peeking over the shoulders)
    dt_ = np.minimum(_sd_capsule(X, Y, 31, 12, 49, 10, 5.5), _sd_capsule(X, Y, 129, 12, 111, 10, 5.5))
    T = _clean(dt_ < 0) & ~M
    body, shade, deep, lit, glint = C.ink2, C.ink1, C.ink, C.ink3, C.grey4
    paint(img, T, C.ink1)
    paint(img, T & ~shift(T, 0, 1), C.ink2)               # trigger top lip catches light
    paint(img, T & ~shift(T, 0, 1) & (X < 80) & (X < 40), C.ink3)
    paint(img, T & ~shift(T, 0, 1) & (X > 80) & (X < 120), C.ink3)
    paint(img, T & shift(M, 0, -1), C.ink)                 # contact shadow where it tucks under
    # ---- body base + form shading derived from the SDF normal
    paint(img, M, body)
    gy, gx = np.gradient(d)
    nl = -(gx + gy) / (np.hypot(gx, gy) + 1e-6) / math.sqrt(2)     # facing top-left
    edge1 = M & ~(shift(M, 1, 0) & shift(M, -1, 0) & shift(M, 0, 1) & shift(M, 0, -1))
    inner = -d
    paint(img, M & (inner < 4.0) & (nl < -0.35), shade)            # bottom-right shade band
    paint(img, M & (inner < 1.5) & (nl < -0.2), shade)
    paint(img, M & (inner < 3.2) & (nl > 0.6), lit)                 # broad lit plane on the top-left curves
    paint(img, edge1 & (nl > 0.25), lit)                            # top-left highlight rim
    paint(img, edge1 & (nl > 0.8) & (Y > 22), glint)                # specular on the grips' leading edge
    # ---- bumpers: the top band of each shoulder, split off by a seam in the shade colour
    for sx in (1, -1):
        cx = 41 if sx == 1 else 119
        band = M & (np.abs(X - cx) < 21) & (Y < 21)
        top = band & (inner < 4.2)
        paint(img, top, C.ink3)
        paint(img, top & edge1, C.grey4)
        seam = band & (inner >= 4.2) & (inner < 5.2)
        paint(img, seam, C.ink1)
    # ---- thumbsticks
    def stick(cx, cy):
        disc(img, cx, cy, 10.2, C.ink)          # well
        disc(img, cx, cy, 9.2, C.ink1)
        disc(img, cx + 0.5, cy + 0.6, 7.6, C.ink)  # cap shadow side
        disc(img, cx, cy, 7.4, C.ink)
        disc(img, cx, cy, 6.6, C.ink2)          # cap rim
        disc(img, cx - 0.4, cy - 0.4, 5.6, C.ink3)
        disc(img, cx, cy, 4.2, C.ink2)          # concave dish
        disc(img, cx + 0.5, cy + 0.5, 3.0, C.ink3)
        ix, iy = int(cx), int(cy)
        px(img, ix - 4, iy - 3, C.grey4); px(img, ix - 3, iy - 4, C.grey4); px(img, ix - 3, iy - 3, C.grey5)
        px(img, ix + 1, iy + 1, C.grey4)
    stick(40.5, 37.5)
    stick(101.5, 55.5)
    # ---- d-pad in a shallow round recess
    dx, dy = 59, 55
    disc(img, dx + 0.5, dy + 0.5, 9.6, C.ink1)
    D = canvas(15, 15)
    rect(D, 5, 0, 5, 15, C.ink); rect(D, 0, 5, 15, 5, C.ink)
    rect(D, 6, 1, 3, 13, C.ink3); rect(D, 1, 6, 13, 3, C.ink3)
    hline(D, 6, 1, 3, C.grey4); vline(D, 1, 6, 3, C.grey4); hline(D, 1, 6, 5, C.grey4); vline(D, 6, 1, 5, C.grey4)
    hline(D, 6, 13, 3, C.ink2); vline(D, 13, 6, 3, C.ink2); hline(D, 9, 8, 5, C.ink2); vline(D, 8, 9, 5, C.ink2)
    px(D, 7, 7, C.ink2)                          # centre dimple
    for (ax, ay) in ((7, 3), (7, 11), (3, 7), (11, 7)):
        px(D, ax, ay, C.ink2)
    blit(img, D, dx - 7, dy - 7)
    # ---- face buttons
    fx, fy = 120, 37
    blit(img, _pad_btn((C.gold0, C.gold1, C.gold2, C.gold3), "Y"), fx - 5, fy - 16)
    blit(img, _pad_btn((C.red0, C.red1, C.red2, C.red3), "B"), fx + 6, fy - 5)
    blit(img, _pad_btn((C.lime0, C.lime1, C.lime2, C.lime3), "A"), fx - 5, fy + 6)
    blit(img, _pad_btn((C.blue0, C.blue1, C.blue2, C.blue3), "X"), fx - 16, fy - 5)
    # ---- centre cluster: home (crescent moon, our own mark), view, menu
    hx, hy = 80, 25
    disc(img, hx, hy, 5.6, C.ink)
    disc(img, hx, hy, 4.6, C.ink1)
    disc(img, hx - 0.3, hy - 0.3, 3.6, C.gold2)
    disc(img, hx + 1.2, hy - 1.2, 3.0, C.ink1)
    px(img, hx - 3, hy - 1, C.gold3)
    for bx, kind in ((66, "view"), (87, "menu")):
        by = 34
        rrect(img, bx, by, 8, 6, C.ink, 2)
        rect(img, bx + 1, by + 1, 6, 4, C.ink1)
        hline(img, bx + 2, by + 1, 4, C.ink3)
        if kind == "view":   # two overlapping windows
            hline(img, bx + 2, by + 2, 4, C.grey5); hline(img, bx + 2, by + 4, 4, C.grey5)
            px(img, bx + 2, by + 3, C.grey5); px(img, bx + 5, by + 3, C.grey5)
        else:                # hamburger
            hline(img, bx + 2, by + 2, 4, C.grey5); hline(img, bx + 2, by + 4, 4, C.grey5)
    # ---- route 66 shield sticker on the left grip
    stk = sprite([
        ".kk.kkk.kk.",
        "kppkpppkppk",
        "kpppppppppk",
        "kpppppppppk",
        "kpppppppppk",
        "kpppppppppk",
        ".kpppppppk.",
        "..kpppppk..",
        "...kkkkk...",
    ], {"k": C.ink, "p": C.paper0})
    six = [".##", "#..", "###", "#.#", "###"]
    for o in (1, 5):
        for yy, row in enumerate(six):
            for xx, ch in enumerate(row):
                if ch == "#":
                    px(stk, o + xx + 1, 2 + yy, C.red1)
    blit(img, stk, 20, 72)
    outline(img)
    return img


# =====================================================================  7) ALMANAC BOOK

def book_open():
    W, H = 300, 190
    img = canvas(W, H)
    cx = W // 2
    # leather cover peeking out around the pages
    rrect(img, 1, 6, W - 2, H - 8, C.wood1, 3)
    hline(img, 4, 6, W - 8, C.wood2)
    hline(img, 4, H - 3, W - 8, C.wood0)
    vline(img, 1, 9, H - 14, C.wood2)
    vline(img, W - 2, 9, H - 14, C.wood0)
    # leather grain (sparse darker ramp)
    noise_speckle(img, 2, 7, W - 4, H - 10, C.wood0, 260, seed=7, only_on=C.wood1)
    # stitched border
    for x in range(8, W - 8, 4):
        px(img, x, 9, C.wood3); px(img, x + 1, 9, C.wood3)
        px(img, x, H - 6, C.wood3); px(img, x + 1, H - 6, C.wood3)
    # page block edges (stacked pages at bottom + sides)
    for i, c in enumerate((C.paper2, C.paper1, C.paper2, C.paper1)):
        rrect(img, 8 - i, 12 + i, cx - 8, H - 26, c, 2)
        rrect(img, cx + i, 12 + i, cx - 8, H - 26, c, 2)
    # pages
    lp = (10, 4, cx - 11, H - 24)
    rp = (cx + 1, 4, cx - 11, H - 24)
    for (x, y, w, h) in (lp, rp):
        rect(img, x, y, w, h, C.paper0)
    # page top edges curve slightly toward spine: dip near spine
    for i in range(10):
        hline(img, cx - 10 + i, 4, 1, C.clear) if False else None
    poly(img, [(cx - 14, 4), (cx, 4), (cx, 8)], C.clear)
    poly(img, [(cx + 14, 4), (cx, 4), (cx, 8)], C.clear)
    # top edge highlight & outer edges
    hline(img, 12, 4, cx - 27, C.white)
    hline(img, cx + 15, 4, cx - 28, C.white)
    # gutter shadow: hard tone steps + dither toward spine
    for (sx, sgn) in ((cx - 1, -1), (cx, 1)):
        for i in range(0, 16):
            x = sx + sgn * i
            for y in range(5, H - 20):
                if get(img, x, y) != C.paper0 and get(img, x, y) != C.white:
                    continue
                if i < 2:
                    px(img, x, y, C.paper2)
                elif i < 6:
                    px(img, x, y, C.paper1)
                elif i < 12 and ((x + y) % 2 == 0) and i < 9:
                    px(img, x, y, C.paper1)
                elif i < 16 and (x % 2 == 0 and y % 2 == 0):
                    px(img, x, y, C.paper1)
    vline(img, cx - 1, 6, H - 26, C.paper3)
    vline(img, cx, 6, H - 26, C.paper3)
    # outer page edge shading (lighter left page top-left lit)
    vline(img, 10, 6, H - 26, C.paper1)
    vline(img, W - 11, 6, H - 26, C.paper2)
    hline(img, 12, H - 21, cx - 24, C.paper1)
    hline(img, cx + 12, H - 21, cx - 24, C.paper1)
    # ruled lines (faint), leaving header space
    for y in range(30, H - 26, 9):
        hline(img, 20, y, cx - 40, C.paper1)
        hline(img, cx + 20, y, cx - 40, C.paper1)
    # red margin line on the left page
    vline(img, 26, 8, H - 30, C.red3)
    # header rule (double)
    hline(img, 20, 20, cx - 40, C.paper2)
    hline(img, cx + 20, 20, cx - 40, C.paper2)
    # worn / dog-eared corners
    poly(img, [(W - 11, 4), (W - 11 - 10, 4), (W - 11, 14)], C.wood1)  # folded away
    poly(img, [(W - 21, 4), (W - 11, 14), (W - 21, 14)], C.paper1)
    line(img, W - 21, 4, W - 21, 14, C.paper2)
    line(img, W - 21, 14, W - 11, 14, C.paper2)
    line(img, W - 21, 4, W - 11, 14, C.paper3)
    px(img, W - 20, 5, C.paper0)
    # chewed bottom-left corner
    for (x, y) in ((10, H - 21), (11, H - 21), (10, H - 22), (12, H - 21), (10, H - 23), (11, H - 22)):
        px(img, x, y, C.paper2)
    px(img, 10, H - 21, C.wood1)
    # coffee ring (Sal's)
    ring(img, cx + 112, H - 44, 9, C.paper2, 1)
    for a_ in range(0, 360, 50):
        px(img, int(cx + 112 + 10 * math.cos(math.radians(a_))), int(H - 44 + 10 * math.sin(math.radians(a_))), C.paper1)
    # ribbon bookmark down the spine, hanging off the bottom
    rx = cx + 5
    rect(img, rx, 4, 5, H - 4, C.red1)
    vline(img, rx, 4, H - 4, C.red2)
    vline(img, rx + 4, 4, H - 4, C.red0)
    # swallow-tail cut
    px(img, rx + 2, H - 1, C.clear); px(img, rx + 1, H - 1, C.clear); px(img, rx + 3, H - 1, C.clear)
    px(img, rx + 2, H - 2, C.clear)
    # ribbon shadow on page (darker paper beside ribbon)
    vline(img, rx + 5, 5, H - 26, C.paper1)
    # cover corner metal caps
    for (x, y, fx, fy) in ((2, H - 10, 1, -1), (W - 3, H - 10, -1, -1)):
        for i in range(6):
            for j in range(6 - i):
                px(img, x + fx * j, y + 6 - i + 0, C.gold1 if (i + j) > 1 else C.gold2)
    outline(img)
    return img


# =====================================================================  8) PAGER

def big_round_rect(img, x, y, w, h, r, c):
    rect(img, x + r, y, w - 2 * r, h, c)
    rect(img, x, y + r, w, h - 2 * r, c)
    for (cx, cy) in ((x + r, y + r), (x + w - r - 1, y + r), (x + r, y + h - r - 1), (x + w - r - 1, y + h - r - 1)):
        disc(img, cx + 0.5, cy + 0.5, r + 0.5, c)


def pager():
    """SAL-TECH 3000: chunky translucent-lime 90s handheld; flat teal0 LCD rect is the menu area."""
    W, H = 260, 180
    img = canvas(W, H)
    # stubby antenna (top-left) + clip
    rrect(img, 18, 1, 12, 12, C.ink2, 2)
    hline(img, 20, 1, 8, C.ink3)
    px(img, 20, 2, C.grey4)
    rect(img, 21, 6, 6, 1, C.ink1)
    # body
    big_round_rect(img, 3, 8, W - 6, H - 10, 12, C.lime1)
    M = to_mask(img) & ~to_mask(canvas(W, H))
    body = np.zeros((H, W), bool)
    a = np.array(img)
    body = np.all(a == np.array(C.lime1), axis=2)
    # translucent plastic: visible internals in the darker ramp
    for (x0, y0, x1, y1) in ((12, 146, 58, 146), (58, 146, 58, 166), (58, 166, 116, 166),
                             (204, 146, 246, 146), (204, 146, 204, 160), (12, 40, 12, 140),
                             (247, 40, 247, 130), (146, 166, 200, 166)):
        line(img, x0, y0, x1, y1, C.lime0)
    for (x, y) in ((58, 146), (58, 166), (204, 146), (12, 40), (247, 40), (12, 140)):
        rect(img, x - 1, y - 1, 3, 3, C.lime0)
    rect(img, 118, 162, 24, 9, C.lime0)          # chip
    for i in range(6):
        px(img, 120 + i * 4, 161, C.lime0); px(img, 120 + i * 4, 171, C.lime0)
    hline(img, 119, 163, 6, C.lime1)
    # screws in corners
    for (x, y) in ((12, 16), (W - 14, 16), (12, H - 12), (W - 14, H - 12)):
        rect(img, x, y, 3, 3, C.lime0); px(img, x + 1, y + 1, C.lime2)
    # plastic bevel (top-left lit), dithered light falloff
    up = ~shift(body, 0, 1); lf = ~shift(body, 1, 0); dn = ~shift(body, 0, -1); rt = ~shift(body, -1, 0)
    paint(img, body & (up | lf), C.lime3)
    paint(img, body & ~(up | lf) & (shift(up, 0, 1) | shift(lf, 1, 0)), C.lime2)
    paint(img, body & (dn | rt), C.lime0)
    paint(img, body & ~(dn | rt) & (shift(dn, 0, -1) | shift(rt, -1, 0)), C.lime0)
    dither(img, 6, 11, W - 12, 4, C.lime2, 0.5, only_on=C.lime1)
    dither(img, 6, H - 9, W - 12, 4, C.lime0, 0.5, only_on=C.lime1)
    # screen bezel + LCD
    sx, sy, sw, sh = 30, 28, 200, 104
    rrect(img, sx - 7, sy - 7, sw + 14, sh + 14, C.ink, 3)
    rrect(img, sx - 6, sy - 6, sw + 12, sh + 12, C.ink1, 3)
    hline(img, sx - 3, sy - 6, sw + 6, C.ink2)
    vline(img, sx - 6, sy - 3, sh + 6, C.ink2)
    rect(img, sx - 1, sy - 1, sw + 2, sh + 2, C.ink)
    rect(img, sx, sy, sw, sh, C.teal0)
    # bezel label + power LED
    text(img, sx - 4, sy - 17, "SAL-TECH 3000", C.lime0, name="micro")
    rect(img, sx + sw - 8, sy - 6, 4, 3, C.ink)
    px(img, sx + sw - 7, sy - 5, C.red2); px(img, sx + sw - 6, sy - 5, C.red3)
    # three chunky buttons under the screen
    by = 147
    for (bx, ramp) in ((88, RAMPS["pink"]), (116, RAMPS["teal"]), (144, RAMPS["gold"])):
        rrect(img, bx, by - 1, 24, 13, C.ink, 2)
        rrect(img, bx + 1, by, 22, 11, ramp[1], 2)
        hline(img, bx + 3, by, 18, ramp[3])
        hline(img, bx + 2, by + 1, 20, ramp[2])
        hline(img, bx + 2, by + 9, 20, ramp[0])
        hline(img, bx + 3, by + 10, 18, ramp[0])
    # speaker grille (right of buttons)
    for i in range(4):
        rrect(img, 186 + i * 5, 147, 3, 11, C.lime0, 1)
        vline(img, 186 + i * 5, 148, 9, C.ink2)
    # side scroll wheel
    rect(img, W - 4, 58, 3, 32, C.ink2)
    for y in range(59, 90, 3):
        hline(img, W - 4, y, 3, C.ink3)
    # stickers
    def stuck(spr, x, y):
        o = canvas(spr.width + 2, spr.height + 2); blit(o, spr, 1, 1); outline(o); blit(img, o, x, y)
    smiley = sprite([
        ".yyyy.",
        "yYYYYy",
        "YkYYkY",
        "YYYYYY",
        "YkYYkY",
        ".YkkY.",
    ], {"y": C.gold3, "Y": C.gold2, "k": C.ink})
    stuck(smiley, 228, 150)
    shield = sprite([
        "wwwwwwwwwww",
        "wkkkkkkkkkw",
        "wkwwwwwwwkw",
        "wkwwwwwwwkw",
        "wkwwwwwwwkw",
        "wkwwwwwwwkw",
        "wkwwwwwwwkw",
        ".wkwwwwwkw.",
        "..wkkkkkw..",
        "...wwwww...",
    ], {"w": C.white, "k": C.ink1})
    text(shield, 2, 2, "66", C.ink1, name="micro")
    stuck(shield, 16, 146)
    star = sprite([
        "...p...",
        "..pPp..",
        "ppPPPpp",
        "pPPPPPp",
        ".pPPPp.",
        ".pP.Pp.",
        "pp...pp",
    ], {"p": C.pink1, "P": C.pink2})
    px(star, 3, 2, C.pink3)
    stuck(star, 238, 4 + 10)
    tw, _ = text_size("NO REFUNDS", "micro")
    nr = canvas(tw + 4, 9)
    rect(nr, 0, 0, tw + 4, 9, C.red1); hline(nr, 0, 0, tw + 4, C.red2); hline(nr, 0, 8, tw + 4, C.red0)
    text(nr, 2, 1, "NO REFUNDS", C.white, name="micro")
    stuck(nr, 33, 158)
    outline(img)
    return img, [sx, sy, sw, sh]


# =====================================================================  9) FX PARTICLES

def fx():
    out = {}
    out["fx_spark"] = sprite([
        "...w....",
        "...y....",
        "..yWy...",
        "wyWWWyw.",
        "..yWy...",
        "...y....",
        "...w....",
        "........",
    ], {"w": C.gold2, "y": C.gold3, "W": C.white})
    out["fx_coin_bit"] = sprite([
        ".kkkk.",
        "kYyyGk",
        "kyYYgk",
        "kyYYgk",
        "kGggdk",
        ".kkkk.",
    ], {"k": C.ink, "Y": C.gold3, "y": C.gold2, "G": C.gold2, "g": C.gold1, "d": C.gold0})
    flakes = [
        [".sw.", "swws", "gss.", ".g.."],
        ["..ws", ".wsg", "wsg.", "sg.."],
        ["....", "sww.", "gsss", ".gg."],
    ]
    for i, f in enumerate(flakes):
        out[f"fx_foil_flake_{i}"] = sprite(f, {"w": C.white, "s": C.grey5, "g": C.grey4})
    confetti = [
        (["pp..", "Ppp.", ".Pp.", "...."], C.pink3, C.pink2),
        (["....", "LL..", "lLL.", ".ll."], C.lime3, C.lime2),
        (["..t.", ".tT.", "tT..", "T..."], C.teal3, C.teal2),
        (["yy..", "yY..", "..yY", "..YY"], C.gold3, C.gold2),
    ]
    for i, (rows, a, b) in enumerate(confetti):
        rows2 = [r.replace("p", "a").replace("P", "b").replace("L", "a").replace("l", "b")
                 .replace("t", "a").replace("T", "b").replace("y", "a").replace("Y", "b") for r in rows]
        out[f"fx_confetti_{i}"] = sprite(rows2, {"a": a, "b": b})
    return out


# =====================================================================  main

def main():
    save(scissors(False), "prop_scissors")
    save(scissors(True), "prop_scissors_open")
    save(tip_jar(), "prop_tip_jar")
    save(auto_scratcher(0), "prop_auto_scratcher")
    save(auto_scratcher(1), "prop_auto_scratcher_1")
    save(magnet(), "prop_magnet")
    save(lamp(), "prop_lamp")
    save(coffee(), "prop_coffee")
    for s in (1, 2, 3):
        save(bobble(s), f"bobble_{s}")
        save(bobble(s, True), f"bobble_{s}_b")
    save(title_logo(), "ui_title_logo")
    save(big_prize(), "ui_big_prize_text")
    save(mega_prize(), "ui_mega_prize_text")
    save(jackpot(), "ui_jackpot_text")
    save(starburst(C.gold2, C.gold1, C.orng1, C.orng0, C.gold3), "ui_starburst")
    save(starburst(C.gold2, C.gold1, C.orng1, C.orng0, C.gold3, phase=1), "ui_starburst_b")
    save(starburst(C.pink2, C.pink1, C.purp1, C.purp0, C.gold3), "ui_starburst_mega")
    save(starburst(C.pink2, C.pink1, C.purp1, C.purp0, C.gold3, phase=1), "ui_starburst_mega_b")
    save(prize_ribbon(RIB_RED), "ui_prize_ribbon")
    save(prize_ribbon(RIB_PURP), "ui_prize_ribbon_mega")
    save(gamepad(), "ui_gamepad")
    save(book_open(), "ui_book_open")
    pg, rect_ = pager()
    save(pg, "ui_pager", meta={"screen": rect_})
    for k, v in fx().items():
        save(v, k)

    small = ["prop_scissors", "prop_scissors_open", "prop_tip_jar", "prop_auto_scratcher", "prop_auto_scratcher_1",
             "prop_magnet", "prop_lamp", "prop_coffee",
             "bobble_1", "bobble_1_b", "bobble_2", "bobble_2_b", "bobble_3", "bobble_3_b",
             "fx_spark", "fx_coin_bit", "fx_foil_flake_0", "fx_foil_flake_1", "fx_foil_flake_2",
             "fx_confetti_0", "fx_confetti_1", "fx_confetti_2", "fx_confetti_3"]
    contact_sheet(small, os.path.join(PREV, "_props_small.png"), cell=200, cols=8)
    big = ["ui_title_logo", "ui_big_prize_text", "ui_mega_prize_text", "ui_jackpot_text", "ui_starburst",
           "ui_starburst_mega"]
    contact_sheet(big, os.path.join(PREV, "_props_lettering.png"), cell=500, cols=3)
    contact_sheet(["ui_gamepad", "ui_book_open", "ui_pager"], os.path.join(PREV, "_props_frames.png"), cell=640, cols=3)
    native_sheet()
    print("produced", len(PRODUCED), "keys")


def native_sheet():
    """1x layout on felt — how things read at real size (then scaled 3x for viewing)."""
    sheet = canvas(480, 270, C.felt2)
    def put(k, x, y):
        im = Image.open(os.path.join(ART_DIR, k + ".png")).convert("RGBA")
        sheet.alpha_composite(im, (x, y))
    put("ui_starburst", 250, 40)
    put("ui_big_prize_text", 250, 100)
    put("prop_scissors", 10, 10); put("prop_scissors_open", 70, 10)
    put("prop_tip_jar", 130, 6); put("prop_coffee", 160, 12); put("prop_magnet", 186, 8)
    put("prop_auto_scratcher", 10, 50); put("prop_auto_scratcher_1", 60, 50)
    put("bobble_1", 110, 50); put("bobble_2", 138, 48); put("bobble_3", 168, 44)
    put("prop_lamp", 400, 0)
    put("ui_title_logo", 5, 100)
    put("ui_jackpot_text", 10, 200)
    scale(sheet, 3).save(os.path.join(PREV, "_props_native.png"))


if __name__ == "__main__":
    main()

"""UI kit: 9-slice panels, buttons, rows, insets, bars + the counter mat background.
Borders are (left, bottom, right, top) in native px (Unity Sprite border order)."""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from pixlib import *

KEYS = []


def out(img, key, border=None, meta=None):
    palette_check(img, key)
    save_art(img, key, slice_border=border, meta=meta)
    KEYS.append(key)


# ------------------------------------------------------------------ paper panel (upgrades, paytable)
def paper(key, fill=C.paper0, mid=C.paper1, edge_dark=C.paper2):
    s = 24
    img = canvas(s, s)
    rrect(img, 0, 0, s, s, C.ink, 2)
    rrect(img, 1, 1, s - 2, s - 2, fill, 1)
    # bottom/right paper thickness
    hline(img, 2, s - 3, s - 4, mid)
    vline(img, s - 3, 2, s - 4, mid)
    hline(img, 2, s - 2, s - 4, edge_dark)
    vline(img, s - 2, 2, s - 4, edge_dark)
    # top-left highlight
    hline(img, 2, 1, s - 5, C.white)
    vline(img, 1, 2, s - 5, C.white)
    # chipped corner nick bottom-left and a tiny tear top-right
    px(img, 1, s - 4, C.ink); px(img, 2, s - 3, mid)
    px(img, s - 5, 1, mid)
    out(img, key, (7, 7, 7, 7))


# ------------------------------------------------------------------ chunky 3D key buttons
BTN_RAMPS = {
    "lime": RAMPS["lime"], "pink": RAMPS["pink"], "blue": RAMPS["blue"], "gold": RAMPS["gold"],
    "red": RAMPS["red"], "purp": RAMPS["purp"], "teal": RAMPS["teal"], "orng": RAMPS["orng"],
    "paper": [C.paper3, C.paper2, C.paper1, C.paper0], "ink": [C.ink, C.ink1, C.ink2, C.ink3],
    "wood": RAMPS["wood"],
}


def button(name, ramp, pressed=False, hover=False):
    w, h = 20, 18
    img = canvas(w, h)
    dark, base, light = ramp[0], ramp[min(2, len(ramp) - 1)] if name in ("gold", "lime", "teal", "paper") else ramp[1], None
    # choose fill = mid-light step for bright colours, mid for others
    fill = ramp[2] if name in ("gold", "lime", "teal", "paper", "orng") else ramp[1] if name == "ink" else ramp[1]
    if name in ("pink", "blue", "purp", "red"):
        fill = ramp[1]
    hi = lighter(fill) if lighter(fill) != fill else ramp[-1]
    lo = darker(fill)
    gloss = False
    if hover:
        if name in ("gold", "lime", "teal", "paper", "orng"):
            gloss = True  # bright keys: keep face, add a 2px white-hot gloss rim
            hi = lighter(hi) if lighter(hi) != hi else C.white
        else:  # dark keys: face steps one shade brighter
            lo, fill = fill, hi
            hi = lighter(hi) if lighter(hi) != hi else C.white
    lip = 0 if pressed else 3
    top = 3 - lip if pressed else 0
    # outer ink
    rrect(img, 0, top, w, h - top, C.ink, 2)
    # lip (side wall)
    rrect(img, 1, top + 1, w - 2, h - top - 2, lo, 1)
    # face
    rrect(img, 1, top + 1, w - 2, h - top - 2 - lip, fill, 1)
    hline(img, 2, top + 1, w - 4, hi)
    vline(img, 1, top + 2, h - top - 4 - lip, hi)
    if gloss:
        hline(img, 3, top + 2, w - 6, lighter(fill) if lighter(fill) != fill else C.white)
        vline(img, w - 2, top + 2, h - top - 4 - lip, hi)
    # face bottom crease
    if lip:
        hline(img, 2, h - 2 - lip, w - 4, lo)
    key = f"ui_btn_{name}" + ("_p" if pressed else "_h" if hover else "")
    out(img, key, (6, 7, 6, 6))


# ------------------------------------------------------------------ shop row (ticket strip) per colour
def row(name, ramp):
    """Ticket-strip row: perforated left edge notches, coloured band."""
    w, h = 32, 24
    img = canvas(w, h)
    fill = ramp[1] if name not in ("gold", "lime", "teal", "paper", "orng") else ramp[2]
    hi = lighter(fill)
    lo = darker(fill)
    rrect(img, 0, 0, w, h, C.ink, 2)
    rrect(img, 1, 1, w - 2, h - 2, fill, 1)
    hline(img, 2, 1, w - 4, hi)
    hline(img, 2, h - 2, w - 4, lo)
    hline(img, 2, h - 3, w - 4, lo)
    # ticket notches on left/right edges (half circles)
    for (x, d) in ((0, 1), (w - 1, -1)):
        for yy in range(h // 2 - 2, h // 2 + 2):
            px(img, x, yy, C.clear)
            px(img, x + d, yy, C.ink)
        px(img, x, h // 2 - 3, C.ink); px(img, x, h // 2 + 2, C.ink)
    out(img, f"ui_row_{name}", (8, 8, 8, 8))


# ------------------------------------------------------------------ insets & bars
def inset(key, fill=C.ink1, shade=C.ink, rim=C.ink2):
    w = h = 12
    img = canvas(w, h)
    rrect(img, 0, 0, w, h, C.ink, 1)
    rect(img, 1, 1, w - 2, h - 2, fill)
    hline(img, 1, 1, w - 2, shade)       # inner top shadow
    hline(img, 1, h - 2, w - 2, rim)     # inner bottom rim light
    out(img, key, (3, 3, 3, 3))


def bar(name, ramp):
    w, h = 8, 6
    img = canvas(w, h)
    fill = ramp[2]
    rect(img, 0, 0, w, h, fill)
    hline(img, 0, 0, w, lighter(fill))
    hline(img, 0, h - 1, w, darker(fill))
    out(img, f"ui_bar_{name}", (2, 2, 2, 2))


# ------------------------------------------------------------------ speech box & tabs & misc
def speech():
    w, h = 28, 24
    img = canvas(w, h)
    rrect(img, 0, 0, w, h, C.ink, 2)
    rrect(img, 1, 1, w - 2, h - 2, C.teal0, 1)
    rbox(img, 2, 2, w - 4, h - 4, C.teal1, 1)
    hline(img, 3, 1, w - 6, C.teal1)
    out(img, "ui_speech", (8, 8, 8, 8))
    # tail pointing left (attached at left mid of box)
    t = sprite([
        "....kk",
        "..kkTT",
        "kkTTTT",
        "..kkTT",
        "....kk",
    ], {"k": C.ink, "T": C.teal0})
    out(t, "ui_speech_tail")


def tab(key, fill, hi, lo):
    w, h = 20, 14
    img = canvas(w, h)
    rrect(img, 0, 0, w, h + 2, C.ink, 2)
    rrect(img, 1, 1, w - 2, h, fill, 1)
    hline(img, 2, 1, w - 4, hi)
    img = img.crop((0, 0, w, h))
    out(img, key, (6, 1, 6, 6))


def case():
    """Ticket dispenser case (right panel): red enamel frame, inner paper well."""
    w, h = 40, 40
    img = canvas(w, h)
    rrect(img, 0, 0, w, h, C.ink, 2)
    rrect(img, 1, 1, w - 2, h - 2, C.red1, 1)
    hline(img, 2, 1, w - 4, C.red2)
    vline(img, 1, 2, h - 4, C.red2)
    hline(img, 2, h - 2, w - 4, C.red0)
    vline(img, w - 2, 2, h - 4, C.red0)
    # screws
    for (x, y) in ((3, 3), (w - 5, 3), (3, h - 5), (w - 5, h - 5)):
        rect(img, x, y, 2, 2, C.grey5); px(img, x + 1, y + 1, C.ink3)
    # inner well
    rect(img, 7, 7, w - 14, h - 14, C.ink)
    rect(img, 8, 8, w - 16, h - 16, C.ink1)
    hline(img, 8, 8, w - 16, C.ink)
    out(img, "ui_case", (10, 10, 10, 10))


def crate():
    """Wooden cash box (bottom-left money readout)."""
    w, h = 32, 24
    img = canvas(w, h)
    rrect(img, 0, 0, w, h, C.ink, 1)
    rect(img, 1, 1, w - 2, h - 2, C.wood2)
    hline(img, 1, 1, w - 2, C.wood3)
    hline(img, 1, h - 2, w - 2, C.wood1)
    vline(img, 1, 2, h - 4, C.wood3)
    vline(img, w - 2, 2, h - 4, C.wood1)
    # inner slot (where the number sits)
    rect(img, 5, 5, w - 10, h - 10, C.wood0)
    rect(img, 6, 6, w - 12, h - 12, C.wood1)
    hline(img, 6, 6, w - 12, C.wood0)
    # nails
    for (x, y) in ((2, 2), (w - 3, 2), (2, h - 3), (w - 3, h - 3)):
        px(img, x, y, C.ink2)
    # grain flecks on frame
    for (x, y) in ((9, 2), (20, 3), (14, h - 3), (25, h - 2)):
        px(img, x, y, C.wood1)
    out(img, "ui_crate", (7, 7, 7, 7))


def tape():
    img = sprite([
        ".ppppppppppppppppp.",
        "pPPPPPPPPPPPPPPPPPp",
        "pPPPPPPPPPPPPPPPPP.",
        ".PPPPPPPPPPPPPPPPPp",
        "pPPPPPPPPPPPPPPPPPp",
        ".pppppppppppppppp..",
    ], {"p": C.paper2, "P": C.paper1})
    out(img, "ui_tape")


def pin(key, ramp):
    img = sprite([
        "..kkk..",
        ".kLMMk.",
        "kLMMMDk",
        "kMMMMDk",
        ".kDDDk.",
        "..kkk..",
    ], {"k": C.ink, "L": ramp[3] if len(ramp) > 3 else ramp[-1], "M": ramp[2], "D": ramp[1]})
    out(img, key)


def spot_cell():
    w = h = 12
    img = canvas(w, h)
    rrect(img, 0, 0, w, h, C.ink, 1)
    rect(img, 1, 1, w - 2, h - 2, C.blue0)
    hline(img, 1, 1, w - 2, C.ink1)
    vline(img, 1, 1, h - 2, C.ink1)
    hline(img, 2, h - 2, w - 3, C.blue1)
    out(img, "ui_spot", (3, 3, 3, 3))
    img2 = canvas(w, h)
    rrect(img2, 0, 0, w, h, C.gold0, 1)
    rect(img2, 1, 1, w - 2, h - 2, C.gold1)
    rbox(img2, 1, 1, w - 2, h - 2, C.gold2, 1)
    hline(img2, 2, 1, w - 4, C.gold3)
    out(img2, "ui_spot_win", (3, 3, 3, 3))


def modal_dim():
    img = canvas(4, 4, C.ink)
    out(img, "ui_solid_ink")


# ------------------------------------------------------------------ counter mat background
def counter_mat():
    """Felt counter mat lit by the same top-left key light the props use (their highlights sit top-left and
    their hard shadows fall bottom-right). Everything the player touches sits inside the lit area; only the
    far bottom-right corner and a thin edge fall off, so no prop ends up in murk."""
    W, H = 480, 270
    img = canvas(W, H, C.felt2)
    rng = random.Random(7)
    lx, ly = 150, 70          # light centre: up and to the left of the ticket
    def d(x, y):
        return math.hypot((x - lx) / 1.6, (y - ly) / 1.15)
    # broad lit area (felt3) with a dithered falloff band, plus a faint warm hotspot over the ticket
    for r, amt in ((215, 0.25), (195, 0.5), (175, 0.75), (155, 1.0)):
        dither_mask(img, lambda x, y, r=r: d(x, y) < r, C.felt3, lambda x, y, a=amt: a)
    # shade: only the far bottom-right corner steps down a tone (light falloff away from the key light)
    shade = lambda x, y: (x - 300) / 180 + (y - 170) / 100
    for t, amt in ((0.9, 0.25), (1.1, 0.5), (1.3, 0.75), (1.5, 1.0)):
        dither_mask(img, lambda x, y, t=t: shade(x, y) > t and get(img, x, y) == C.felt2, C.felt1, lambda x, y, a=amt: a)
    # woven mat texture: faint diamond lattice every 12px, one tone darker
    for y in range(0, H):
        for x in range(0, W):
            if ((x + y) % 12 == 0 and (x - y) % 24 == 0) or ((x - y) % 12 == 0 and (x + y) % 24 == 0):
                c = get(img, x, y)
                if c in (C.felt1, C.felt2, C.felt3):
                    px(img, x, y, darker(c))
    # thin edge (the mat's rolled lip) instead of a heavy vignette
    def edge(x, y):
        return min(x, W - 1 - x, y, H - 1 - y)
    dither_mask(img, lambda x, y: edge(x, y) < 4, C.felt1, lambda x, y: 0.5)
    dither_mask(img, lambda x, y: edge(x, y) < 2, C.felt0, lambda x, y: 1.0)
    # coffee ring stain
    ring(img, 392, 232, 11, C.felt1, 1.0)
    # lint
    for _ in range(140):
        x, y = rng.randrange(W), rng.randrange(H)
        c = get(img, x, y)
        if c in (C.felt1, C.felt2, C.felt3):
            px(img, x, y, lighter(c))
    # stitched border (lime0 reads on every felt tone)
    for x in range(8, W - 8, 5):
        hline(img, x, 6, 2, C.lime0); hline(img, x, H - 7, 2, C.lime0)
    for y in range(8, H - 8, 5):
        vline(img, 6, y, 2, C.lime0); vline(img, W - 7, y, 2, C.lime0)
    out(img, "bg_counter_mat")


if __name__ == "__main__":
    paper("ui_paper")
    paper("ui_paper_aged", C.paper1, C.paper2, C.paper3)
    for n, r in BTN_RAMPS.items():
        button(n, r)
        button(n, r, pressed=True)
        button(n, r, hover=True)
    for n in ("lime", "pink", "blue", "gold", "red", "purp", "teal", "orng", "paper", "ink"):
        row(n, BTN_RAMPS[n])
    inset("ui_inset")
    inset("ui_inset_paper", C.paper1, C.paper2, C.white)
    for n in ("lime", "gold", "pink", "teal", "blue", "red"):
        bar(n, RAMPS[n])
    speech()
    tab("ui_tab_on", C.paper0, C.white, C.paper1)
    tab("ui_tab_off", C.paper2, C.paper1, C.paper3)
    case()
    crate()
    tape()
    pin("ui_pin_red", RAMPS["red"])
    pin("ui_pin_teal", RAMPS["teal"])
    spot_cell()
    modal_dim()
    counter_mat()
    contact_sheet([k for k in KEYS if k != "bg_counter_mat"], os.path.join(PREVIEW_DIR, "sheet_uikit.png"), cell=110, cols=8)
    print(len(KEYS), "ui kit assets")

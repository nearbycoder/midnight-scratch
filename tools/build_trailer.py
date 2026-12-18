#!/usr/bin/env python3
"""
Builds the gameplay trailer for MIDNIGHT SCRATCH -> docs/assets/trailer.mp4

Pixel-art rules (see tools/pixel/STYLE.md):
  * Native scenes are composed at the game's 480x270 art resolution and upscaled
    exactly 4x with nearest-neighbour -> 1920x1080. Nothing is ever resampled smoothly.
  * In-engine screenshots (docs/assets/screenshots, already 4x) are shown 1:1 or as an
    exact 2x "punch-in" crop. No fractional zooms, no blur, no glows.
  * All lettering is Jersey 10 / Micro 5 via pixlib.text() on the true pixel grid.
  * Scene changes are ordered-dither (Bayer) dissolves on the art-pixel grid.
Audio is the game's own music + SFX from MidnightScratch/Assets/Resources/Audio.

Usage:  TRAILER_REC=<dir from --record-trailer> python3 tools/build_trailer.py\n        (needs Pillow, numpy and ffmpeg on PATH)
"""
import math
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
sys.path.insert(0, os.path.join(ROOT, "tools", "pixel"))
from pixlib import (C, JERSEY_PX, blit, canvas, dither, hline, rect, text, text_size)  # noqa: E402

DOCS_ASSETS = os.path.join(ROOT, "docs", "assets")
ART = os.path.join(ROOT, "MidnightScratch", "Assets", "Resources", "Art")
AUDIO_DIR = os.path.join(ROOT, "MidnightScratch", "Assets", "Resources", "Audio")
TMP_DIR = os.path.join(tempfile.gettempdir(), "midnight_scratch_trailer")
os.makedirs(TMP_DIR, exist_ok=True)
OUT_MP4 = os.path.join(DOCS_ASSETS, "trailer.mp4")
POSTER = os.path.join(DOCS_ASSETS, "img", "trailer_poster.png")

AW, AH = 480, 270          # art resolution
K = 4                      # art pixel -> video pixel
W, H = AW * K, AH * K      # 1920 x 1080
FPS = 30
SR = 44100
MICRO = 10                 # Micro 5 at its pixlib-native size (cap height 5)

_art_cache = {}


def art(key):
    if key not in _art_cache:
        _art_cache[key] = Image.open(os.path.join(ART, key + ".png")).convert("RGBA")
    return _art_cache[key]


def up(img_rgba, k=K):
    """Exact integer nearest upscale of a native RGBA image -> RGB numpy array."""
    a = np.asarray(img_rgba.convert("RGB"))
    return a.repeat(k, axis=0).repeat(k, axis=1)


def paste_up(frame, img_rgba, ax, ay, k=K):
    """Composite a native RGBA sprite (binary alpha) onto a 1920 frame at art coords, upscaled k."""
    a = np.asarray(img_rgba)
    a = a.repeat(k, axis=0).repeat(k, axis=1)
    x, y = ax * k, ay * k
    h, w = a.shape[:2]
    x0, y0 = max(0, x), max(0, y)
    x1, y1 = min(frame.shape[1], x + w), min(frame.shape[0], y + h)
    if x1 <= x0 or y1 <= y0:
        return
    src = a[y0 - y:y1 - y, x0 - x:x1 - x]
    m = src[..., 3] > 0
    frame[y0:y1, x0:x1][m] = src[..., :3][m]


def nine(key, w, h, border):
    """Native 9-slice (border = l, b, r, t like the manifest) -> RGBA w x h."""
    src = art(key)
    l, b, r, t = border
    sw, sh = src.size
    out = canvas(w, h)
    cols = [(0, l, 0, l), (l, sw - r, l, w - r), (sw - r, sw, w - r, w)]
    rows = [(0, t, 0, t), (t, sh - b, t, h - b), (sh - b, sh, h - b, h)]
    for sx0, sx1, dx0, dx1 in cols:
        for sy0, sy1, dy0, dy1 in rows:
            if dx1 <= dx0 or dy1 <= dy0:
                continue
            piece = src.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST)
            out.alpha_composite(piece, (dx0, dy0))
    return out


def ease_out(t):
    t = max(0.0, min(1.0, t))
    return 1 - (1 - t) ** 3


# ------------------------------------------------------------------ caption art (pixlib.text)

def caption_tag(title, sub=None):
    """A pinned paper note with Jersey title and Micro subline, native size, with hard 2px shadow."""
    tw, th = text_size(title, "jersey", JERSEY_PX)
    sw = text_size(sub, "micro", MICRO)[0] if sub else 0
    w = max(tw, sw) + 22
    h = 34 if sub else 26
    img = canvas(w + 2, h + 6)
    shadow = canvas(w, h)
    rect(shadow, 1, 1, w - 2, h - 2, C.ink)
    blit(img, shadow, 2, 6)
    blit(img, nine("ui_paper", w, h, (7, 7, 7, 7)), 0, 4)
    text(img, 11, 11, title, C.ink1, name="jersey", size=JERSEY_PX)
    if sub:
        text(img, 11, 27, sub, C.red1, name="micro", size=MICRO)
    tape = art("ui_tape")
    blit(img, tape, (w - tape.width) // 2, 0)
    return img


def big_words(s, color, k=2, outline=C.ink):
    """Chunky display lettering: Jersey on its grid, scaled k, with ink outline + hard drop shadow."""
    tw, th = text_size(s, "jersey", JERSEY_PX)
    img = canvas(tw * k + 6 * k, th * k + 8 * k)
    ox, oy = 2 * k, 2 * k
    for dx, dy in ((k * 2, k * 2), (k, k * 2), (k * 2, k)):
        text(img, ox + dx, oy + dy, s, C.ink, name="jersey", size=JERSEY_PX, k=k)
    for dx in (-k, 0, k):
        for dy in (-k, 0, k):
            if dx or dy:
                text(img, ox + dx, oy + dy, s, outline, name="jersey", size=JERSEY_PX, k=k)
    text(img, ox, oy, s, color, name="jersey", size=JERSEY_PX, k=k)
    bb = img.getbbox()
    return img.crop(bb)


def speech_box(w, h, portrait_key, name, line, name_c=C.gold2):
    box = canvas(w + 2, h + 2)
    sh = canvas(w, h)
    rect(sh, 1, 1, w - 2, h - 2, C.ink)
    blit(box, sh, 2, 2)
    blit(box, nine("ui_speech", w, h, (8, 8, 8, 8)), 0, 0)
    p = art(portrait_key)
    blit(box, p, 6, (h - p.height) // 2)
    text(box, 60, 9, name, name_c, name="jersey", size=JERSEY_PX)
    if line:
        text(box, 60, 25, line, C.paper0, name="jersey", size=JERSEY_PX)
    return box


# ------------------------------------------------------------------ backgrounds

def night_tile_bg():
    bg = canvas(AW, AH, C.ink1)
    import random
    rng = random.Random(66)
    for _ in range(120):
        bg.putpixel((rng.randrange(AW), rng.randrange(AH)), rng.choice([C.ink2, C.ink2, C.ink3, C.grey4]))
    return bg


def felt_bg():
    bg = art("bg_counter_mat").copy()
    return bg


# ------------------------------------------------------------------ scenes
# Each scene: (duration_seconds, render(frame_index, n_frames) -> HxWx3 uint8)

def scene_opener(i, n):
    img = art("bg_title").copy()
    # logo drops into the billboard (integer art-pixel steps, little bounce)
    t0, t1 = 18, 34
    if i >= t0:
        p = ease_out((i - t0) / (t1 - t0))
        y = int(round(-100 + (12 + 100) * p))
        if t1 <= i < t1 + 3:
            y = 12 + (1 if i < t1 + 2 else 0)
        blit(img, art("ui_title_logo"), 120, y)
    # the player walks in along the forecourt, then idles
    stop = 66  # between the cactus and the pumps, clear of the car
    px_ = min(-32 + i * 2, stop)
    walking = px_ < stop
    if walking:
        spr = art(f"player_walk_{(i // 4) % 4}")
    else:
        spr = art(f"player_idle_{(i // 12) % 2}")
    blit(img, spr, px_, 176)
    # typewriter speech box
    line = TYPE_LINE
    start = 52
    chars = max(0, min(len(line), (i - start) // 2 + 1)) if i >= start else 0
    if i >= start - 6:
        box = speech_box(400, 50, "portrait_player", "You", line[:chars], name_c=C.teal2)
        blit(img, box, 40, 212)
    return up(img)


TYPE_LINE = "Twelve bucks, a dead car, and it's 3 a.m."


# ------------------------------------------------------------------ recorded gameplay footage
# The game records itself: `MidnightScratch --record-trailer <dir>` writes a 30 fps PNG sequence
# (f00000.png ...), segments.csv (name,start,end frames) and audio.csv (every SFX the game played,
# per frame, plus the scratch-loop volume envelope). Footage is already 1920x1080 at 4 px per art px.

REC_DIR = os.environ.get("TRAILER_REC", "")
SEGMENTS = {}
AUDIO_EVENTS = []          # (frame, kind, key, vol, pitch)


def load_recording():
    if not REC_DIR or not os.path.exists(os.path.join(REC_DIR, "segments.csv")):
        raise SystemExit("set TRAILER_REC to a --record-trailer output directory")
    for line in open(os.path.join(REC_DIR, "segments.csv")):
        if line.strip():
            name, a, b = line.strip().split(",")
            SEGMENTS[name] = (int(a), int(b))
    for line in open(os.path.join(REC_DIR, "audio.csv")):
        if line.strip():
            kind, f, key, vol, pitch = line.strip().split(",")
            AUDIO_EVENTS.append((int(f), kind, key, float(vol), float(pitch)))


def rec_frame(idx):
    return np.asarray(Image.open(os.path.join(REC_DIR, f"f{idx:05d}.png")).convert("RGB")).copy()


FOOTAGE_USE = {}           # label -> (first recorded frame, n frames) for audio placement


def footage_scene(seg, label, tag_title=None, tag_sub=None, tag_xy=(8, 132), trim=0.0, seconds=None):
    """Recorded gameplay with a sliding paper caption. Returns (seconds, render, label)."""
    a, b = SEGMENTS[seg]
    first = a + int(round(trim * FPS))
    n = (b - first) if seconds is None else min(b - first, int(round(seconds * FPS)))
    FOOTAGE_USE[label] = (first, n)
    tag = caption_tag(tag_title, tag_sub) if tag_title else None

    def render(i, nn):
        frame = rec_frame(first + min(i, n - 1))
        if tag is not None and i >= 8:
            tx, ty = tag_xy
            if tx == "R":
                tx = AW - tag.width - 8
            p = ease_out((i - 8) / 9)
            x = int(round(AW + 4 + (tx - AW - 4) * p))
            paste_up(frame, tag, x, ty)
        return frame
    return (n / FPS, render, label)


CARDS = ["lucky_penny", "roadside_diner", "diesel_dash", "roller_grill", "neon_arcade", "coyote_vault",
         "midnight_express", "tornado_alley", "highway_heist", "golden_rig", "syndicate_black", "crown_jewel"]
PRICES = ["$5", "$25", "$150", "$1.2K", "$10K", "$85K", "$750K", "$6.5M", "$55M", "$500M", "$4.5B", "$50B"]


def scene_rack(i, n):
    img = felt_bg()
    head = big_words("12 HAND-MADE TICKETS", C.gold2, k=2)
    blit(img, head, (AW - head.width) // 2, 14)
    gap = 14
    step = 100 + gap
    total = step * len(CARDS) - gap
    dist = total - AW + 48
    hold = 10
    t = max(0, min(n - 2 * hold, i - hold)) / (n - 2 * hold)
    off = int(round(dist * t))
    y = 76
    for k_, c in enumerate(CARDS):
        x = 24 + k_ * step - off
        if x > AW or x + 100 < 0:
            continue
        sh = canvas(100, 140)
        rect(sh, 0, 0, 100, 140, C.ink)
        blit(img, sh, x + 3, y + 3)
        blit(img, art("card_" + c), x, y)
        pw_, _ = text_size(PRICES[k_], "jersey", JERSEY_PX)
        text(img, x + 50 - pw_ // 2, y + 148, PRICES[k_], C.lime2, name="jersey", size=JERSEY_PX, shadow_c=C.ink)
    sub = "From a $5 penny pull to the $50 billion Crown Jewel"
    sw, _ = text_size(sub, "jersey", JERSEY_PX)
    rect(img, 0, AH - 26, AW, 26, C.ink)
    hline(img, 0, AH - 27, AW, C.felt0)
    text(img, (AW - sw) // 2, AH - 19, sub, C.paper0, name="jersey", size=JERSEY_PX)
    return up(img)


CREW = [("portrait_sal", "Sal", "sfx_blip_sal"), ("portrait_player", "You", "sfx_blip_player"),
        ("portrait_brenda", "Brenda", "sfx_blip_brenda"), ("portrait_vinnie", "Vinnie", "sfx_blip_vinnie"),
        ("portrait_sterling", "Sterling", "sfx_blip_sterling"), ("portrait_coyote", "Coyote", "sfx_blip_coyote")]
CREW_POP = 9  # frames between pops


def scene_crew(i, n):
    img = night_tile_bg()
    head = big_words("THE NIGHT CREW", C.teal2, k=3)
    blit(img, head, (AW - head.width) // 2, 34)
    frame_w = 60
    gap = 14
    total = len(CREW) * frame_w + (len(CREW) - 1) * gap
    x0 = (AW - total) // 2
    y = 122
    for k_, (pk, name, _) in enumerate(CREW):
        appear = 8 + k_ * CREW_POP
        if i < appear:
            continue
        bounce = -3 if i - appear < 2 else (-1 if i - appear < 4 else 0)
        x = x0 + k_ * (frame_w + gap)
        sh = canvas(frame_w, frame_w)
        rect(sh, 0, 0, frame_w, frame_w, C.ink)
        blit(img, sh, x + 2, y + 2 + bounce)
        blit(img, nine("ui_inset_paper", frame_w, frame_w, (3, 3, 3, 3)), x, y + bounce)
        blit(img, art(pk), x + 6, y + 6 + bounce)
        nw, _ = text_size(name, "jersey", JERSEY_PX)
        text(img, x + frame_w // 2 - nw // 2, y + frame_w + 10, name, C.gold2, name="jersey", size=JERSEY_PX, shadow_c=C.ink)
    if i >= 8 + len(CREW) * CREW_POP + 6:
        sub = "100+ lines of very bad advice"
        sw, _ = text_size(sub, "jersey", JERSEY_PX)
        text(img, (AW - sw) // 2, 222, sub, C.pink3, name="jersey", size=JERSEY_PX)
    return up(img)


def scene_end(i, n):
    img = art("bg_title").copy()
    blit(img, art("ui_title_logo"), 120, 12)
    blit(img, art(f"player_idle_{(i // 12) % 2}"), 66, 176)
    if i >= 10:
        rect(img, 0, 233, AW, 37, C.ink)
        hline(img, 0, 232, AW, C.ink2)
        line = "FREE ON MAC  /  WINDOWS  /  LINUX  /  ANDROID  /  iOS"
        lw, _ = text_size(line, "jersey", JERSEY_PX)
        text(img, (AW - lw) // 2, 236, line, C.gold2, name="jersey", size=JERSEY_PX)
    if i >= 36:
        s = "Download free  -  link below"
        sw, _ = text_size(s, "jersey", JERSEY_PX)
        col = C.pink2 if (i // 15) % 2 == 0 else C.pink3
        text(img, (AW - sw) // 2, 251, s, col, name="jersey", size=JERSEY_PX)
    return up(img)


# ------------------------------------------------------------------ timeline

def build_scenes():
    load_recording()
    return [
        # (seconds, render, label)
        (4.4, scene_opener, "opener"),
        footage_scene("intro", "intro", "Meet Sal", "NIGHT CLERK, BAD ADVICE", (8, 132), trim=0.3, seconds=4.6),
        footage_scene("walk", "walk", "Walk the night shift", "A STATION THAT GROWS EVERY ACT", ("R", 58), trim=0.2, seconds=4.4),
        footage_scene("scratch_penny", "penny", "Scratch it for real", "FOIL CURLS OFF UNDER THE COIN", (8, 160), trim=0.4),
        footage_scene("scratch_grill", "grill", "Upgrade. Automate.", "BIGGER COINS, AUTO-SCRATCHERS", (8, 160), trim=0.2),
        (4.4, scene_rack, "rack"),
        footage_scene("bigprize", "bigprize", "BIG PRIZES", "WILDS, VAULTS, BINGO LINES", (8, 160), trim=0.2),
        footage_scene("almanac", "almanac", "Cash out the shift", "16 PERMANENT ALMANAC PERKS", (8, 226)),
        (4.2, scene_crew, "crew"),
        footage_scene("controls", "controls", "Mouse, gamepad or touch", "HOT-SWAP ANY TIME", ("R", 226)),
        (5.4, scene_end, "end"),
    ]


BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]])
DISSOLVE = 6


def dither_mix(a, b, t):
    """Ordered-dither dissolve on the art grid: t=0 -> a, t=1 -> b."""
    thr = np.tile(BAYER, (AH // 4 + 1, AW // 4 + 1))[:AH, :AW] < t * 16
    m = thr.repeat(K, axis=0).repeat(K, axis=1)
    out = a.copy()
    out[m] = b[m]
    return out


# ------------------------------------------------------------------ audio

def read_wav(name):
    with wave.open(os.path.join(AUDIO_DIR, f"{name}.wav"), "rb") as wf:
        assert wf.getnchannels() == 1 and wf.getsampwidth() == 2 and wf.getframerate() == SR, name
        raw = wf.readframes(wf.getnframes())
    return np.frombuffer(raw, dtype=np.int16).astype(np.float32) / 32767.0


def build_audio(total_sec, starts):
    n = int(total_sec * SR)
    out = np.zeros(n, dtype=np.float32)

    def lay(clip, at, vol):
        st = int(at * SR)
        if st >= n:
            return
        end = min(n, st + len(clip))
        out[st:end] += clip[:end - st] * vol

    # music: cozy station loop, then the high-roller groove when the scratching starts
    chill = read_wav("bgm_station_chill")
    high = read_wav("bgm_highroller")
    switch = starts["penny"]
    xf = int(0.25 * SR)
    sw = int(switch * SR)
    seg = chill[:min(len(chill), sw + xf)].copy()
    seg[-xf:] *= np.linspace(1, 0, xf)
    lay(seg, 0, 0.55)
    pos = switch - 0.25
    first = True
    while pos < total_sec:
        clip = high.copy()
        if first:
            clip[:xf] *= np.linspace(0, 1, xf)
            first = False
        lay(clip, pos, 0.55)
        pos += len(high) / SR

    # synthetic scenes
    lay(read_wav("sfx_coin_clink"), 34 / FPS, 0.8)                        # logo lands
    blip = read_wav("sfx_blip_player")
    for c in range(0, len(TYPE_LINE), 2):                                  # typewriter
        if TYPE_LINE[c] != " ":
            lay(blip, (52 + c * 2) / FPS, 0.55)
    lay(read_wav("sfx_magnet"), starts["rack"] + 0.2, 0.6)
    for k_, (_, _, b) in enumerate(CREW):
        clip = read_wav(b)
        for r in range(3):
            lay(clip, starts["crew"] + (8 + k_ * CREW_POP) / FPS + r * 0.07, 0.6)
    lay(read_wav("sfx_mega_prize"), starts["end"] + 0.1, 0.85)

    # recorded footage: replay exactly what the game played, frame-accurate
    cache = {}
    loop = read_wav("sfx_scratch_loop")
    for label, (first, nf) in FOOTAGE_USE.items():
        t0 = starts[label]
        env = np.zeros(nf + 1, dtype=np.float32)
        for (f, kind, key, vol, pitch) in AUDIO_EVENTS:
            if not (first <= f < first + nf):
                continue
            at = t0 + (f - first) / FPS
            if kind == "sfx":
                if key not in cache:
                    try:
                        cache[key] = read_wav(key)
                    except FileNotFoundError:
                        continue
                clip = cache[key]
                if abs(pitch - 1.0) > 0.01:      # resample for pitch (chipmunk-style, like AudioSource.pitch)
                    idx = np.arange(0, len(clip) - 1, pitch)
                    clip = np.interp(idx, np.arange(len(clip)), clip).astype(np.float32)
                lay(clip, at, vol * 1.1)
            elif kind == "scr":
                env[f - first] = vol
        if env.max() > 0:
            # continuous scratch loop under a per-frame volume envelope (smoothed between frames)
            ns = int(nf / FPS * SR)
            e = np.interp(np.arange(ns) / SR * FPS, np.arange(len(env)), env).astype(np.float32)
            tiled = np.tile(loop, ns // len(loop) + 1)[:ns]
            lay(tiled * e, t0, 1.25)

    fade_in, fade_out = int(0.3 * SR), int(2.0 * SR)
    out[:fade_in] *= np.linspace(0, 1, fade_in)
    out[-fade_out:] *= np.linspace(1, 0, fade_out)
    peak = float(np.max(np.abs(out)))
    out = np.clip(out / max(1.0, peak / 0.95), -1, 1)

    path = os.path.join(TMP_DIR, "trailer_audio.wav")
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes((out * 32767.0).astype(np.int16).tobytes())
    return path


# ------------------------------------------------------------------ main

def main():
    scenes = build_scenes()
    frames_per = [int(round(d * FPS)) for d, _, _ in scenes]
    total_frames = sum(frames_per)
    total_sec = total_frames / FPS
    starts, acc = {}, 0
    for (d, _, label), nf in zip(scenes, frames_per):
        starts[label] = acc / FPS
        acc += nf

    wav_path = build_audio(total_sec, starts)

    cmd = [
        "ffmpeg", "-y", "-loglevel", "error",
        "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
        "-i", wav_path,
        "-c:v", "libx264", "-preset", "slow", "-crf", "20", "-tune", "animation",
        "-pix_fmt", "yuv420p", "-g", "60", "-color_primaries", "bt709", "-color_trc", "bt709", "-colorspace", "bt709",
        "-c:a", "aac", "-b:a", "160k",
        "-movflags", "+faststart", "-shortest",
        OUT_MP4,
    ]
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    prev_last = None
    fade_tail = int(1.0 * FPS)
    poster_written = False
    for (dur, render, label), nf in zip(scenes, frames_per):
        for i in range(nf):
            frame = render(i, nf)
            if prev_last is not None and i < DISSOLVE:
                frame = dither_mix(prev_last, frame, (i + 1) / (DISSOLVE + 1))
            if label == "end" and i >= nf - fade_tail:  # dither to black
                frame = dither_mix(frame, np.zeros_like(frame), (i - (nf - fade_tail) + 1) / fade_tail)
            if label == "opener" and i < 8:
                frame = dither_mix(np.zeros_like(frame), frame, (i + 1) / 9)
            if label == "end" and i == 45 and not poster_written:
                Image.fromarray(frame).save(POSTER, optimize=True)
                poster_written = True
            proc.stdin.write(np.ascontiguousarray(frame, dtype=np.uint8).tobytes())
        prev_last = frame
    proc.stdin.close()
    if proc.wait() != 0:
        raise SystemExit("ffmpeg failed")
    mb = os.path.getsize(OUT_MP4) / 1024 / 1024
    print(f"trailer: {OUT_MP4}  {total_sec:.1f}s  {mb:.2f} MB  (temp: {TMP_DIR})")


if __name__ == "__main__":
    main()

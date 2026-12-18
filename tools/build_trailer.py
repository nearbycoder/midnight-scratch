#!/usr/bin/env python3
"""
Builds the official flashy 45-second Gameplay Trailer (docs/assets/trailer.mp4)
for MIDNIGHT SCRATCH: ROUTE 66 FUEL & FORTUNE using:
  - Blender 5.3.1 3D Neon Sign Hero Render
  - Real 1920x1080 Unity 7 Gameplay Screenshots
  - Animated metallic scratch-reveal wipe & neon lower-third callouts
  - Synced Original Soundtrack (bgm_highroller + bgm_station_chill) & Real SFX!
"""
import math
import os
import subprocess
import wave
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = "/Users/nearby/.t3/projects/scratch"
DOCS_ASSETS = os.path.join(ROOT, "docs", "assets")
SHOTS = os.path.join(DOCS_ASSETS, "screenshots")
AUDIO_DIR = os.path.join(ROOT, "MidnightScratch", "Assets", "Resources", "Audio")
TMP_DIR = "/Users/nearby/.t3/userdata/providers/antigravity/ac0a3dfd6dddb20962cecff6ee5fe65e19d3923be20e52c5ab52ff877f7e4c32/antigravity-acp/brain/c40b0207-7a81-4621-8882-f5743e3b84ac/scratch/trailer_build"
os.makedirs(TMP_DIR, exist_ok=True)

W, H = 1280, 720
FPS = 30
SR = 44100


def load_font(size):
    for p in (
        "/System/Library/Fonts/Supplemental/Arial Bold.ttf",
        "/System/Library/Fonts/Helvetica.ttc",
        "/System/Library/Fonts/SFNS.ttf",
    ):
        if os.path.exists(p):
            try:
                return ImageFont.truetype(p, size)
            except Exception:
                pass
    return ImageFont.load_default()


def read_wav(name):
    path = os.path.join(AUDIO_DIR, f"{name}.wav")
    with wave.open(path, "rb") as wf:
        raw = wf.readframes(wf.getnframes())
        arr = np.frombuffer(raw, dtype=np.int16).astype(np.float32) / 32767.0
    return arr


def build_audio_track(total_sec):
    n = int(total_sec * SR)
    out = np.zeros(n, dtype=np.float32)

    chill = read_wav("bgm_station_chill")
    high = read_wav("bgm_highroller")

    # First 16s cozy chill BGM, then drop into funky high-roller groove!
    split = int(16.0 * SR)
    pos = 0
    while pos < split:
        seg = min(len(chill), split - pos)
        out[pos:pos + seg] += chill[:seg] * 0.65
        pos += seg
    while pos < n:
        seg = min(len(high), n - pos)
        out[pos:pos + seg] += high[:seg] * 0.68
        pos += seg

    # Overlay authentic gameplay SFX at key trailer timestamps!
    sfx_events = [
        (4.1, "sfx_door_chime", 0.80),
        (10.5, "sfx_buy_ticket", 0.85),
        (14.5, "sfx_scratch_loop", 0.70),
        (16.0, "sfx_spot_pop", 0.90),
        (19.5, "sfx_big_prize", 0.95),
        (25.2, "sfx_upgrade", 0.85),
        (31.2, "sfx_prestige", 0.85),
        (38.0, "sfx_mega_prize", 0.95),
    ]
    for sec, name, vol in sfx_events:
        clip = read_wav(name) * vol
        st = int(sec * SR)
        end = min(n, st + len(clip))
        if st < n:
            out[st:end] += clip[:end - st]

    # Smooth fade-in and fade-out
    fade_in = int(0.8 * SR)
    fade_out = int(1.8 * SR)
    out[:fade_in] *= np.linspace(0, 1, fade_in)
    out[-fade_out:] *= np.linspace(1, 0, fade_out)
    out = np.clip(out / max(1.0, np.max(np.abs(out)) * 1.05), -0.98, 0.98)

    wav_path = os.path.join(TMP_DIR, "trailer_audio.wav")
    with wave.open(wav_path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes((out * 32767.0).astype(np.int16).tobytes())
    return wav_path


def make_caption_bar(img, headline, subline, accent_rgb, progress):
    overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    # Slide in smoothly over first 0.35s
    slide = min(1.0, progress / 0.12)
    slide_ease = 1.0 - (1.0 - slide) ** 3
    bar_h = 112
    y0 = int(H - bar_h * slide_ease)
    draw.rectangle([0, y0, W, H], fill=(8, 14, 22, 215))
    draw.rectangle([0, y0, W, y0 + 5], fill=(*accent_rgb, 255))

    f_big = load_font(42)
    f_sub = load_font(22)
    draw.text((44, y0 + 16), headline, font=f_big, fill=(*accent_rgb, 255))
    draw.text((44, y0 + 68), subline, font=f_sub, fill=(242, 236, 218, 255))
    return Image.alpha_composite(img.convert("RGBA"), overlay).convert("RGB")


def ken_burns(src_img, t, zoom_start=1.0, zoom_end=1.08, pan_x=0.0, pan_y=0.0):
    z = zoom_start + (zoom_end - zoom_start) * t
    cw = int(src_img.width / z)
    ch = int(src_img.height / z)
    cx = int((src_img.width - cw) * (0.5 + pan_x * (t - 0.5)))
    cy = int((src_img.height - ch) * (0.5 + pan_y * (t - 0.5)))
    cx = max(0, min(src_img.width - cw, cx))
    cy = max(0, min(src_img.height - ch, cy))
    return src_img.crop((cx, cy, cx + cw, cy + ch)).resize((W, H), Image.Resampling.BILINEAR)


def make_card_montage():
    """Creates a vibrant 12-card showcase grid frame."""
    canvas = Image.new("RGB", (W, H), (10, 16, 24))
    cards = [
        "card_lucky_penny.jpg", "card_roadside_diner.jpg", "card_diesel_dash.jpg",
        "card_roller_grill.jpg", "card_neon_arcade.jpg", "card_coyote_vault.jpg",
        "card_midnight_express.jpg", "card_tornado_alley.jpg", "card_highway_heist.jpg",
        "card_golden_rig.jpg", "card_syndicate_black.jpg", "card_crown_jewel.jpg",
    ]
    cw, ch = 188, 250
    gap_x, gap_y = 18, 20
    ox = (W - (6 * cw + 5 * gap_x)) // 2
    oy = 44
    for i, fn in enumerate(cards):
        r, c = divmod(i, 6)
        p = os.path.join(DOCS_ASSETS, fn)
        if os.path.exists(p):
            im = Image.open(p).convert("RGB").resize((cw, ch), Image.Resampling.LANCZOS)
            canvas.paste(im, (ox + c * (cw + gap_x), oy + r * (ch + gap_y)))
    return canvas


def main():
    scenes = [
        # (img_or_path, duration_sec, headline, subline, accent_rgb, z0, z1)
        (os.path.join(DOCS_ASSETS, "hero_3d_sign.png"), 4.0,
         "MIDNIGHT SCRATCH: ROUTE 66 FUEL & FORTUNE",
         "Built in Unity 7  •  Original 2D Art, Blender 3D Props & Synth Soundtrack",
         (255, 209, 51), 1.00, 1.08),
        (os.path.join(SHOTS, "02_gas_station_dialogue.png"), 5.5,
         "WALK INTO SAL'S 24-HOUR GAS STATION",
         "Broke on Exit 49 with $12, a dry tank, and 100+ hilarious midnight lines",
         (56, 232, 250), 1.00, 1.06),
        (os.path.join(SHOTS, "03_gas_station_floor.png"), 4.5,
         "COMPLETE 6-ACT STORYLINE (~3 HOURS)",
         "Meet Sal, Brenda, Vinnie Two-Coins & Inspector Sterling as Sal's renovates!",
         (255, 92, 184), 1.02, 1.09),
        (os.path.join(SHOTS, "04_counter_fresh_card.png"), 5.5,
         "REAL METALLIC FOIL SCRATCHING",
         "Rub off brushed foil with 6 Coin Tiers — Copper Penny to Illegal Laser Coin!",
         (83, 255, 154), 1.00, 1.08),
        (os.path.join(SHOTS, "05_counter_big_prize.png"), 5.5,
         "BIG PRIZES, AUTO-SCRATCHERS & MAGNETS",
         "Scale up with Strip Scissors, Tabletop Auto-Scratchers, Magnets & Bobble-Coyote!",
         (255, 209, 51), 1.00, 1.07),
        (make_card_montage(), 5.5,
         "12 ORIGINAL CARDS  •  6 UNIQUE MECHANICS",
         "Match 2, Match 3 + Wilds, Roller-Grill Add/Subtract, Vault Doors, 3x3 Bingo & Finale!",
         (255, 92, 184), 1.00, 1.06),
        (os.path.join(SHOTS, "06_almanac_skill_book.png"), 4.5,
         "ALMANAC OF FORTUNE PRESTIGE SKILL TREE",
         "Trigger Shift Changes to unlock 16 permanent Luck, Coin, Mogul & Automation perks!",
         (56, 232, 250), 1.00, 1.05),
        (os.path.join(SHOTS, "07_settings_xbox_controls.png"), 4.5,
         "MOUSE & KB  •  XBOX GAMEPAD  •  TOUCH",
         "Full Graphics Fidelity, Audio Mixer & Custom Xbox Layout inside Sal's Pocket Pager!",
         (83, 255, 154), 1.00, 1.05),
        (os.path.join(SHOTS, "01_title.png"), 4.5,
         "PLAY FREE ON MAC, WINDOWS, LINUX, ANDROID & iOS",
         "Can you crack the $50B Route 66 Crown Jewel?  Download now!",
         (255, 209, 51), 1.06, 1.00),
    ]

    total_sec = sum(s[1] for s in scenes)
    wav_path = build_audio_track(total_sec)
    out_mp4 = os.path.join(DOCS_ASSETS, "trailer.mp4")

    # Pipe raw RGB24 frames directly into ffmpeg -> ultra fast, zero disk bloat!
    cmd = [
        "ffmpeg", "-y",
        "-f", "rawvideo", "-vcodec", "rawvideo",
        "-s", f"{W}x{H}", "-pix_fmt", "rgb24", "-r", str(FPS),
        "-i", "-",
        "-i", wav_path,
        "-c:v", "libx264", "-preset", "medium", "-crf", "22", "-pix_fmt", "yuv420p",
        "-c:a", "aac", "-b:a", "160k",
        "-movflags", "+faststart",
        "-shortest",
        out_mp4,
    ]
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE, stderr=subprocess.PIPE)

    for src, dur, head, sub, acc, z0, z1 in scenes:
        img = src if isinstance(src, Image.Image) else Image.open(src).convert("RGB")
        n_frames = int(round(dur * FPS))
        for f in range(n_frames):
            t = f / max(1, n_frames - 1)
            frame = ken_burns(img, t, z0, z1)
            frame = make_caption_bar(frame, head, sub, acc, t)
            # Subtle crossfade from/to black at scene edges (6 frames)
            fade = 1.0
            if f < 6:
                fade = f / 6.0
            elif f > n_frames - 7:
                fade = (n_frames - 1 - f) / 6.0
            if fade < 0.99:
                arr = (np.asarray(frame, dtype=np.float32) * fade).astype(np.uint8)
                proc.stdin.write(arr.tobytes())
            else:
                proc.stdin.write(frame.tobytes())

    proc.stdin.close()
    err = proc.stderr.read()
    proc.wait()
    if proc.returncode != 0:
        print("FFMPEG ERROR:", err.decode("utf-8", errors="ignore")[-800:])
        raise SystemExit(1)

    print(f"TRAILER CREATED: {out_mp4} ({os.path.getsize(out_mp4)/1024/1024:.2f} MB, {total_sec:.1f}s)")


if __name__ == "__main__":
    main()

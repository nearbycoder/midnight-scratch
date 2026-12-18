#!/usr/bin/env python3
"""
Procedural Original Soundtrack & Tactile SFX Synthesizer for Midnight Scratch.
Uses pure Python + NumPy to synthesize warm lo-fi synth Rhodes, highway bass,
metallic scratch-off foil rasping, cash register chimes, fanfare stings,
automatic gas station door ding-dong, and unique character dialogue blips!
"""
import os
import wave
import numpy as np

OUT_DIR = "/Users/nearby/.t3/projects/scratch/MidnightScratch/Assets/Resources/Audio"
os.makedirs(OUT_DIR, exist_ok=True)
SR = 44100


def save_wav(name, samples):
    samples = np.clip(samples, -0.98, 0.98)
    pcm = (samples * 32767.0).astype(np.int16)
    path = os.path.join(OUT_DIR, f"{name}.wav")
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    print(f"Wrote {path} ({len(samples)/SR:.2f}s)")


def midi_to_hz(m):
    return 440.0 * (2.0 ** ((m - 69.0) / 12.0))


def synth_tone(freq, dur, wave_type="sine", attack=0.008, decay=0.08):
    n = int(SR * dur)
    t = np.linspace(0, dur, n, endpoint=False)
    phase = 2.0 * np.pi * freq * t
    if wave_type == "sine":
        y = np.sin(phase)
    elif wave_type == "rhodes":
        y = 0.65 * np.sin(phase) + 0.25 * np.sin(2 * phase) * np.exp(-t * 5.0) + 0.12 * np.sin(3 * phase) * np.exp(-t * 9.0)
    elif wave_type == "square":
        y = np.sign(np.sin(phase)) * 0.5
    elif wave_type == "tri":
        y = 2.0 * np.abs(2.0 * ((t * freq) % 1.0) - 1.0) - 1.0
    elif wave_type == "saw":
        y = 2.0 * ((t * freq) % 1.0) - 1.0
    else:
        y = np.sin(phase)

    env = np.ones(n)
    a_n = min(n, max(1, int(SR * attack)))
    d_n = min(n - a_n, max(1, int(SR * decay)))
    env[:a_n] = np.linspace(0, 1, a_n)
    if d_n > 0:
        env[n - d_n:] = np.linspace(1, 0, d_n)
    return y * env


def gen_bgm_station_chill():
    """Cozy 16-second seamless lo-fi midnight gas station synth-Rhodes loop (96 BPM)."""
    bpm = 96.0
    beat = 60.0 / bpm
    bars = 8
    total_dur = bars * 4 * beat
    n = int(SR * total_dur)
    out = np.zeros(n)

    # Cozy jazzy midnight progression: Dm9 - G13 - Cmaj9 - A7alt (x2)
    chords = [
        [50, 57, 60, 64, 67],  # Dm9
        [43, 55, 59, 62, 65],  # G13
        [48, 55, 59, 62, 64],  # Cmaj9
        [45, 52, 55, 61, 64],  # A7
    ] * 2
    bass_notes = [38, 43, 36, 45, 38, 43, 36, 45]
    melody = [
        (0.5, 74, 0.7), (1.5, 72, 0.5), (2.5, 69, 1.0),
        (4.5, 71, 0.7), (5.5, 69, 0.5), (6.5, 67, 1.1),
        (8.5, 72, 0.6), (9.5, 74, 0.6), (10.5, 76, 1.2),
        (12.5, 73, 0.8), (14.0, 69, 1.2),
        (16.5, 74, 0.7), (17.5, 76, 0.5), (18.5, 77, 1.0),
        (20.5, 74, 0.7), (22.0, 71, 1.2),
        (24.5, 76, 0.8), (26.0, 74, 0.6), (27.0, 72, 1.0),
        (28.5, 73, 0.7), (30.0, 69, 1.5),
    ]

    for b_idx, chord in enumerate(chords):
        start = int(b_idx * 4 * beat * SR)
        dur = 3.85 * beat
        for note in chord:
            sig = synth_tone(midi_to_hz(note), dur, "rhodes", 0.03, 0.6) * 0.09
            end = min(n, start + len(sig))
            out[start:end] += sig[:end - start]
        # Walking warm bass
        for sub in (0.0, 2.0, 3.0):
            bs = int((b_idx * 4 + sub) * beat * SR)
            bn = bass_notes[b_idx] + (0 if sub < 3.0 else 2)
            sig = synth_tone(midi_to_hz(bn), 0.9 * beat, "tri", 0.015, 0.18) * 0.20
            end = min(n, bs + len(sig))
            out[bs:end] += sig[:end - bs]

    # Soft lo-fi melody bell
    for b_pos, m_note, b_len in melody:
        st = int(b_pos * beat * SR)
        sig = synth_tone(midi_to_hz(m_note), b_len * beat, "rhodes", 0.012, 0.25) * 0.13
        end = min(n, st + len(sig))
        out[st:end] += sig[:end - st]

    # Gentle brushed hi-hat & soft kick on beats
    rng = np.random.default_rng(7)
    for step in range(bars * 8):
        st = int(step * 0.5 * beat * SR)
        if step % 4 == 0:
            # Soft kick
            kt = np.linspace(0, 0.12, int(SR * 0.12), endpoint=False)
            k = np.sin(2 * np.pi * (110 * np.exp(-kt * 24) + 42) * kt) * np.exp(-kt * 22) * 0.22
            end = min(n, st + len(k))
            out[st:end] += k[:end - st]
        if step % 2 == 1:
            # Brushed shaker
            ht = np.linspace(0, 0.045, int(SR * 0.045), endpoint=False)
            h = rng.normal(0, 1, len(ht)) * np.exp(-ht * 70) * 0.045
            end = min(n, st + len(h))
            out[st:end] += h[:end - st]

    # Gentle normalization
    out = out / max(1e-6, np.max(np.abs(out))) * 0.65
    save_wav("bgm_station_chill", out)


def gen_bgm_highroller():
    """Upbeat 12.8-second funky neon synthwave groove for Acts 4-6 (112 BPM)."""
    bpm = 112.0
    beat = 60.0 / bpm
    bars = 6
    n = int(SR * bars * 4 * beat)
    out = np.zeros(n)
    bass_seq = [40, 40, 43, 45, 47, 45, 43, 40] * 3
    lead_seq = [64, 67, 71, 74, 76, 74, 71, 67, 69, 72, 76, 79, 76, 72, 69, 64]

    for i, note in enumerate(bass_seq):
        st = int(i * beat * SR)
        sig = synth_tone(midi_to_hz(note), 0.75 * beat, "saw", 0.01, 0.12) * 0.16
        end = min(n, st + len(sig))
        out[st:end] += sig[:end - st]

    for i in range(bars * 8):
        st = int(i * 0.5 * beat * SR)
        note = lead_seq[i % len(lead_seq)]
        sig = synth_tone(midi_to_hz(note), 0.42 * beat, "rhodes", 0.008, 0.09) * 0.14
        end = min(n, st + len(sig))
        out[st:end] += sig[:end - st]
        if i % 2 == 0:
            kt = np.linspace(0, 0.10, int(SR * 0.10), endpoint=False)
            k = np.sin(2 * np.pi * (140 * np.exp(-kt * 28) + 48) * kt) * np.exp(-kt * 24) * 0.25
            end = min(n, st + len(k))
            out[st:end] += k[:end - st]

    out = out / max(1e-6, np.max(np.abs(out))) * 0.65
    save_wav("bgm_highroller", out)


def _biquad_bandpass(x, f0, q):
    """RBJ band-pass (constant skirt gain), direct form I."""
    w0 = 2 * np.pi * f0 / SR
    alpha = np.sin(w0) / (2 * q)
    b0, b1, b2 = alpha, 0.0, -alpha
    a0, a1, a2 = 1 + alpha, -2 * np.cos(w0), 1 - alpha
    b0, b1, b2, a1, a2 = b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0
    y = np.zeros_like(x)
    x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        xi = x[i]
        yi = b0 * xi + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, xi, y1, yi
        y[i] = yi
    return y


def gen_scratch_sfx():
    """Granular coin-on-foil scrape: dense micro-crackles (foil tearing) over a gritty band-passed hiss,
    with a low pressure rumble. Built circularly so the 1.0 s loop is seamless."""
    rng = np.random.default_rng(7)
    dur = 1.0
    n = int(SR * dur)
    out = np.zeros(n)

    # gritty hiss bed, band-passed around 3.2 kHz, slowly breathing
    hiss = _biquad_bandpass(rng.normal(0, 1, n + 4000), 3200, 0.9)[4000:]
    t = np.arange(n) / SR
    breathe = 0.75 + 0.25 * np.sin(2 * np.pi * 2.0 * t) * np.sin(2 * np.pi * 5.0 * t + 1.3)
    out += hiss * breathe * 0.16

    # crackle grains: short resonant noise bursts (each a tiny piece of foil snapping off)
    grains = rng.poisson(190 * dur)
    for _ in range(grains):
        start = rng.integers(0, n)
        glen = int(SR * rng.uniform(0.0015, 0.006))
        g = rng.normal(0, 1, glen) * np.exp(-np.linspace(0, rng.uniform(4, 9), glen))
        f0 = rng.uniform(1800, 6500)
        g = _biquad_bandpass(np.concatenate([g, np.zeros(200)]), f0, rng.uniform(2.5, 7.0))
        amp = rng.uniform(0.25, 1.0) ** 2 * 0.9
        idx = (start + np.arange(len(g))) % n          # wrap: seamless loop
        out[idx] += g * amp

    # low pressure rumble of the coin dragging over card stock
    rum = _biquad_bandpass(rng.normal(0, 1, n + 4000), 220, 1.2)[4000:]
    out += rum * 0.10

    out /= np.max(np.abs(out)) + 1e-9
    save_wav("sfx_scratch_loop", out * 0.62)

    # tiny bright tick for a shaving landing on the counter
    tl = int(SR * 0.03)
    tick = rng.normal(0, 1, tl) * np.exp(-np.linspace(0, 12, tl))
    tick = _biquad_bandpass(np.concatenate([tick, np.zeros(400)]), 5200, 6.0)
    tick /= np.max(np.abs(tick)) + 1e-9
    save_wav("sfx_foil_tick", tick * 0.5)


def gen_sfx():
    rng = np.random.default_rng(42)

    # 1. Foil scratch loop + flake tick: see gen_scratch_sfx()
    gen_scratch_sfx()

    # 2. Spot pop reveal (crisp tactile upward bubble pop!)
    t = np.linspace(0, 0.14, int(SR * 0.14), endpoint=False)
    pop = np.sin(2 * np.pi * (420 + 680 * t / 0.14) * t) * np.exp(-t * 28) * 0.7
    save_wav("sfx_spot_pop", pop)

    # 3. Buy ticket (crisp paper rip + counter thump)
    t = np.linspace(0, 0.16, int(SR * 0.16), endpoint=False)
    rip = np.diff(rng.normal(0, 1, len(t)), prepend=0) * np.exp(-t * 22) * 0.35
    thump = np.sin(2 * np.pi * 160 * t) * np.exp(-t * 35) * 0.5
    save_wav("sfx_buy_ticket", rip + thump)

    # 4. Coin clink
    t = np.linspace(0, 0.28, int(SR * 0.28), endpoint=False)
    clink = (np.sin(2 * np.pi * 2450 * t) + 0.6 * np.sin(2 * np.pi * 3710 * t) + 0.4 * np.sin(2 * np.pi * 5120 * t)) * np.exp(-t * 15) * 0.35
    save_wav("sfx_coin_clink", clink)

    # 5. Small cash win (ka-ching!)
    t = np.linspace(0, 0.45, int(SR * 0.45), endpoint=False)
    w1 = synth_tone(1046.5, 0.16, "rhodes", 0.005, 0.10)
    w2 = synth_tone(1568.0, 0.32, "rhodes", 0.005, 0.22)
    win = np.zeros(int(SR * 0.45))
    win[:len(w1)] += w1 * 0.55
    s2 = int(SR * 0.11)
    win[s2:s2 + len(w2)] += w2 * 0.65
    save_wav("sfx_cash_win", win)

    # 6. BIG PRIZE fanfare!
    notes = [(0.0, 60), (0.09, 64), (0.18, 67), (0.27, 72), (0.38, 76)]
    big = np.zeros(int(SR * 1.15))
    for off, m in notes:
        st = int(off * SR)
        sig = synth_tone(midi_to_hz(m), 0.55, "rhodes", 0.008, 0.35) * 0.38
        sig += synth_tone(midi_to_hz(m + 12), 0.55, "tri", 0.01, 0.28) * 0.18
        end = min(len(big), st + len(sig))
        big[st:end] += sig[:end - st]
    save_wav("sfx_big_prize", big / max(1e-6, np.max(np.abs(big))) * 0.85)

    # 7. MEGA PRIZE royal chord cascade!
    mega = np.zeros(int(SR * 1.9))
    arp = [60, 64, 67, 71, 72, 76, 79, 84]
    for i, m in enumerate(arp):
        st = int(i * 0.075 * SR)
        sig = synth_tone(midi_to_hz(m), 1.15, "rhodes", 0.006, 0.6) * 0.35
        sig += synth_tone(midi_to_hz(m), 1.15, "saw", 0.01, 0.5) * 0.12
        end = min(len(mega), st + len(sig))
        mega[st:end] += sig[:end - st]
    save_wav("sfx_mega_prize", mega / max(1e-6, np.max(np.abs(mega))) * 0.9)

    # 8. Lose dud (funny soft descending trombone wah-wah)
    lose = np.zeros(int(SR * 0.55))
    l1 = synth_tone(293.6, 0.22, "tri", 0.01, 0.12) * 0.45
    l2 = synth_tone(261.6, 0.34, "tri", 0.01, 0.24) * 0.45
    lose[:len(l1)] += l1
    s2 = int(SR * 0.20)
    lose[s2:s2 + len(l2)] += l2
    save_wav("sfx_lose_wah", lose)

    # 9. Gas station automatic door DING-DONG chime!
    door = np.zeros(int(SR * 0.95))
    d1 = synth_tone(880.0, 0.38, "rhodes", 0.004, 0.32) * 0.65
    d2 = synth_tone(659.25, 0.55, "rhodes", 0.004, 0.48) * 0.65
    door[:len(d1)] += d1
    s2 = int(SR * 0.32)
    door[s2:s2 + len(d2)] += d2
    save_wav("sfx_door_chime", door)

    # 10. Upgrade purchased!
    upg = np.zeros(int(SR * 0.42))
    for i, hz in enumerate((523.25, 659.25, 1046.5)):
        st = int(i * 0.07 * SR)
        sig = synth_tone(hz, 0.22, "tri", 0.005, 0.15) * 0.45
        end = min(len(upg), st + len(sig))
        upg[st:end] += sig[:end - st]
    save_wav("sfx_upgrade", upg)

    # 11. Scissors snip
    t = np.linspace(0, 0.10, int(SR * 0.10), endpoint=False)
    snip = (np.diff(rng.normal(0, 1, len(t)), prepend=0) * 0.4 + np.sin(2 * np.pi * 4200 * t) * 0.35) * np.exp(-t * 45)
    save_wav("sfx_scissors", snip)

    # 12. Magnet hum pulse
    t = np.linspace(0, 0.65, int(SR * 0.65), endpoint=False)
    mag = np.sin(2 * np.pi * (180 + 520 * t) * t) * np.sin(np.pi * t / 0.65) * 0.55
    save_wav("sfx_magnet", mag)

    # 13. Shift Rebirth / Prestige cosmic shimmer
    pre = np.zeros(int(SR * 1.6))
    for i, m in enumerate([48, 55, 60, 67, 72, 79, 84]):
        st = int(i * 0.10 * SR)
        sig = synth_tone(midi_to_hz(m), 0.9, "rhodes", 0.02, 0.65) * 0.32
        end = min(len(pre), st + len(sig))
        pre[st:end] += sig[:end - st]
    save_wav("sfx_prestige", pre / max(1e-6, np.max(np.abs(pre))) * 0.85)

    # 14. Unique character dialogue blips
    voices = {
        "sfx_blip_sal":      (195.0, "tri"),
        "sfx_blip_player":   (390.0, "sine"),
        "sfx_blip_brenda":   (520.0, "rhodes"),
        "sfx_blip_vinnie":   (265.0, "saw"),
        "sfx_blip_sterling": (315.0, "square"),
        "sfx_blip_coyote":   (640.0, "rhodes"),
    }
    for name, (hz, wt) in voices.items():
        sig = synth_tone(hz, 0.065, wt, 0.004, 0.04) * 0.35
        save_wav(name, sig)


def main():
    import sys
    if len(sys.argv) > 1 and sys.argv[1] == "scratch":
        gen_scratch_sfx()
        return
    gen_bgm_station_chill()
    gen_bgm_highroller()
    gen_sfx()
    print("ALL AUDIO ASSETS SYNTHESIZED!")


if __name__ == "__main__":
    main()

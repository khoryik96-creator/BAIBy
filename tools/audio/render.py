#!/usr/bin/env python3
"""Renders BAIby's sound effects and music loops procedurally (no samples, no licences).

    python3 tools/audio/render.py --out DIR

Everything is synthesised with numpy: soft sine/FM tones with gentle envelopes, so it suits a calm game for kids.
"""
import argparse
import os
import wave

import numpy as np

SR = 44100


def env(n, attack=0.005, release=None):
    t = np.arange(n) / SR
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    r = np.exp(-t / release) if release else np.ones(n)
    return a * r


def tone(freq, dur, kind="sine", release=0.25, attack=0.004, vibrato=0.0):
    n = int(SR * dur)
    t = np.arange(n) / SR
    f = freq * (1 + vibrato * np.sin(2 * np.pi * 5 * t))
    phase = 2 * np.pi * np.cumsum(f) / SR
    if kind == "sine":
        w = np.sin(phase)
    elif kind == "bell":  # FM bell: bright attack, soft tail
        mod = np.sin(phase * 3.5) * 2.2 * np.exp(-t / 0.15)
        w = np.sin(phase + mod)
    elif kind == "box":  # music box: fundamental plus a quiet octave and twelfth
        w = np.sin(phase) + 0.35 * np.sin(2 * phase) * np.exp(-t / 0.2) + 0.15 * np.sin(3 * phase) * np.exp(-t / 0.1)
    elif kind == "soft":  # warm pad
        w = np.sin(phase) + 0.3 * np.sin(2 * phase) + 0.1 * np.sin(3 * phase)
    else:
        raise ValueError(kind)
    return w * env(n, attack, release)


def glide(f0, f1, dur, release=0.2, kind="sine"):
    n = int(SR * dur)
    t = np.arange(n) / SR
    f = f0 * (f1 / f0) ** (t / dur)
    phase = 2 * np.pi * np.cumsum(f) / SR
    w = np.sin(phase) if kind == "sine" else np.sin(phase + 1.5 * np.sin(phase * 2) * np.exp(-t / 0.05))
    return w * env(n, 0.003, release)


def noise(dur, release=0.05, low=0.0, high=1.0, seed=1):
    rng = np.random.default_rng(seed)
    n = int(SR * dur)
    x = rng.standard_normal(n)
    spec = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(n, 1 / SR) / (SR / 2)
    spec[(freqs < low) | (freqs > high)] = 0
    return np.fft.irfft(spec, n) * env(n, 0.001, release)


def place(track, clip, at):
    i = int(at * SR)
    end = min(len(track), i + len(clip))
    if end > i:
        track[i:end] += clip[: end - i]


def silence(dur):
    return np.zeros(int(SR * dur))


def reverb(x, wet=0.25):
    out = x.copy()
    for delay, gain in ((0.031, 0.5), (0.047, 0.4), (0.071, 0.3), (0.113, 0.22), (0.163, 0.15)):
        d = int(delay * SR)
        out[d:] += x[:-d] * gain * wet * 2
    return out


def norm(x, peak=0.8):
    m = np.max(np.abs(x)) or 1
    return x / m * peak


def write(path, x):
    x = np.clip(norm(x), -1, 1)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())


N = {n: 440 * 2 ** ((i - 9) / 12) for i, n in enumerate(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"])}


def note(name, octave=5):
    return N[name] * 2 ** (octave - 4)


def sfx():
    out = {}
    out["tap"] = glide(900, 700, 0.07, 0.03)
    t = silence(0.25); place(t, glide(300, 900, 0.09, 0.05), 0); place(t, tone(1400, 0.08, release=0.03) * 0.3, 0.05)
    out["pop"] = t
    t = silence(0.6)
    for i, n in enumerate(["E", "G#", "B", "E"]):
        place(t, tone(note(n, 6 if i < 3 else 7), 0.4, "bell", 0.18) * 0.7, i * 0.06)
    out["star"] = reverb(t)
    t = silence(1.4)
    for i, (n, o) in enumerate([("C", 5), ("E", 5), ("G", 5), ("C", 6)]):
        place(t, tone(note(n, o), 0.5, "bell", 0.3), i * 0.11)
    place(t, tone(note("C", 6), 0.9, "soft", 0.5) * 0.5, 0.44)
    place(t, tone(note("E", 6), 0.9, "soft", 0.5) * 0.4, 0.44)
    place(t, tone(note("G", 6), 0.9, "soft", 0.5) * 0.35, 0.44)
    out["levelup"] = reverb(t, 0.35)
    t = silence(1.0)
    place(t, noise(0.12, 0.05, 0.05, 0.35, 3) * 0.6, 0)  # paper rustle
    for i, n in enumerate(["G", "C", "E", "G"]):
        place(t, tone(note(n, 6 if i else 5), 0.5, "bell", 0.25) * 0.6, 0.12 + i * 0.07)
    out["present"] = reverb(t)
    t = silence(0.5)
    for i in range(2):
        place(t, noise(0.05, 0.015, 0.4, 0.9, 7 + i) * 0.8, i * 0.16)
        place(t, tone(3200, 0.04, release=0.01) * 0.25, i * 0.16)
    out["snip"] = t
    t = silence(0.35)
    place(t, noise(0.03, 0.01, 0.3, 1.0, 11), 0)
    place(t, noise(0.05, 0.02, 0.1, 0.6, 12) * 0.7, 0.08)
    out["camera"] = t
    t = silence(1.2)
    rng = np.random.default_rng(5)
    for i in range(9):
        f = rng.uniform(500, 1400)
        place(t, glide(f, f * 1.8, 0.06, 0.03) * rng.uniform(0.3, 0.7), rng.uniform(0, 1.0))
    place(t, noise(0.8, 0.3, 0.02, 0.2, 9) * 0.25, 0)
    out["bubbles"] = t
    t = silence(1.2)
    for i, n in enumerate(["A", "C#", "E", "A"]):
        place(t, tone(note(n, 5 if i < 3 else 6), 0.9, "bell", 0.5) * 0.6, i * 0.18)
    out["chime"] = reverb(t, 0.4)
    # Cartoon pet voices: tiny pitched "mews" and "boofs", toy-like rather than realistic.
    t = silence(0.5); place(t, glide(780, 1150, 0.12, 0.08, "fm") * 0.8, 0); place(t, glide(1150, 820, 0.18, 0.1, "fm") * 0.8, 0.11)
    out["pet_cat"] = t
    t = silence(0.45)
    for i in range(2):
        place(t, glide(260, 180, 0.11, 0.06, "fm") * 0.9 + noise(0.11, 0.05, 0.02, 0.15, 20 + i) * 0.3, i * 0.17)
    out["pet_dog"] = t
    t = silence(0.5)
    for i, f in enumerate([1500, 1800, 1650]):
        place(t, glide(f, f * 1.15, 0.05, 0.03) * 0.6, i * 0.08)
    out["pet_small"] = t
    # A baby's giggle: four quick "hee" bursts falling in pitch, each with a little wobble.
    t = silence(0.75)
    for i in range(4):
        f = 880 - i * 70
        n = int(SR * 0.09)
        tt = np.arange(n) / SR
        fr = f * (1 + 0.06 * np.sin(2 * np.pi * 28 * tt)) * (1 + 0.15 * tt / 0.09)
        ph = 2 * np.pi * np.cumsum(fr) / SR
        burst = (np.sin(ph) + 0.35 * np.sin(2 * ph) + 0.12 * np.sin(3 * ph)) * np.sin(np.pi * tt / 0.09) ** 0.7
        place(t, burst * (1 - i * 0.12), i * 0.13)
    out["giggle"] = reverb(t, 0.2)
    return out


def lullaby(bars=14):
    """A music-box lullaby in C major, 3/4 at 72 bpm: the 7-bar tune twice over 14 bars, looping seamlessly."""
    beat = 60 / 72
    melody = [("E", 5, 1), ("G", 5, 1), ("E", 5, 1), ("D", 5, 2), ("C", 5, 1), ("D", 5, 1), ("E", 5, 1), ("G", 5, 1),
              ("A", 5, 2), ("G", 5, 1), ("E", 5, 1), ("D", 5, 1), ("C", 5, 1), ("D", 5, 2), ("E", 5, 1), ("C", 5, 3),
              ("G", 4, 1)]
    chords = [("C", "E", "G"), ("G", "B", "D"), ("A", "C", "E"), ("F", "A", "C"), ("C", "E", "G"), ("F", "A", "C"),
              ("G", "B", "D"), ("C", "E", "G")]
    length = bars * 3 * beat
    t = silence(length + 2)
    at = 0
    for i in range(2):
        for n, o, d in melody:
            place(t, tone(note(n, o), d * beat + 1.2, "box", 0.9) * 0.55, at)
            at += d * beat
    chords = (chords[:7] * 2)[:bars]
    for b, chord in enumerate(chords):
        place(t, tone(note(chord[0], 3), 3 * beat + 0.5, "soft", 1.6) * 0.35, b * 3 * beat)
        for k in (1, 2):
            for j, n in enumerate(chord[1:] + chord[:1]):
                place(t, tone(note(n, 4), beat, "box", 0.5) * 0.18, b * 3 * beat + k * beat + j * beat / 3)
    t = reverb(t, 0.4)
    # Fold the tail back to the start so the loop is seamless.
    n = int(length * SR)
    loop = t[:n].copy()
    loop[: len(t) - n] += t[n:]
    return loop


def cozy(bars=8):
    """A cosy pet-room loop: soft pads and a plucked bass at 84 bpm, 4/4."""
    beat = 60 / 84
    chords = [("F", "A", "C"), ("C", "E", "G"), ("D", "F", "A"), ("A#", "D", "F")] * 2
    length = bars * 4 * beat
    t = silence(length + 2)
    rng = np.random.default_rng(3)
    for b, chord in enumerate(chords):
        start = b * 4 * beat
        for n in chord:
            place(t, tone(note(n, 4), 4 * beat + 0.6, "soft", 2.5) * 0.18, start)
        place(t, tone(note(chord[0], 2), beat * 1.5, "soft", 0.35) * 0.5, start)
        place(t, tone(note(chord[0], 2), beat * 1.5, "soft", 0.35) * 0.4, start + 2.5 * beat)
        for k in range(4):
            if rng.random() < 0.7:
                n = chord[rng.integers(0, 3)]
                place(t, tone(note(n, 6), 0.6, "bell", 0.25) * 0.2, start + k * beat + 0.5 * beat * rng.integers(0, 2))
    t = reverb(t, 0.35)
    n = int(length * SR)
    loop = t[:n].copy()
    loop[: len(t) - n] += t[n:]
    return loop


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    args = parser.parse_args()
    os.makedirs(args.out, exist_ok=True)
    for name, x in sfx().items():
        write(os.path.join(args.out, f"{name}.wav"), x)
    write(os.path.join(args.out, "music_nursery.wav"), lullaby())
    write(os.path.join(args.out, "music_pets.wav"), cozy())
    print("Rendered to", args.out)


if __name__ == "__main__":
    main()

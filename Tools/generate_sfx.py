#!/usr/bin/env python3
"""Procedurally generates the game's sound effects (sfxr-style), so all audio is original and license-free.

Usage: python3 Tools/generate_sfx.py   (writes WAVs to Assets/_Project/Audio)
Deterministic: a fixed seed means the same files every run.
"""
import math
import os
import random
import struct
import wave

RATE = 44100
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Audio")
rng = random.Random(1234)


def osc(kind, phase):
    p = phase % 1.0
    if kind == "sine":
        return math.sin(2 * math.pi * p)
    if kind == "square":
        return 1.0 if p < 0.5 else -1.0
    if kind == "saw":
        return 2.0 * p - 1.0
    if kind == "triangle":
        return 4.0 * abs(p - 0.5) - 1.0
    if kind == "noise":
        return rng.uniform(-1.0, 1.0)
    raise ValueError(kind)


def tone(kind, f0, f1, dur, vol=0.5, attack=0.005, curve=3.0, lowpass=None):
    """Frequency sweep f0->f1 with exponential decay. lowpass=(start_hz, end_hz) for a one-pole sweep."""
    n = int(dur * RATE)
    out, phase, lp = [], 0.0, 0.0
    for i in range(n):
        t = i / n
        freq = f0 * (f1 / f0) ** t if f0 > 0 and f1 > 0 else f0
        phase += freq / RATE
        s = osc(kind, phase)
        if lowpass:
            cutoff = lowpass[0] + (lowpass[1] - lowpass[0]) * t
            a = 1.0 - math.exp(-2 * math.pi * cutoff / RATE)
            lp += a * (s - lp)
            s = lp
        env = min(1.0, i / max(1, attack * RATE)) * (1.0 - t) ** curve
        out.append(s * env * vol)
    return out


def mix(*tracks):
    n = max(len(t) for t in tracks)
    return [sum(t[i] for t in tracks if i < len(t)) for i in range(n)]


def seq(*parts, gap=0.0):
    out = []
    for p in parts:
        out += p + [0.0] * int(gap * RATE)
    return out


def write(name, samples):
    peak = max(1e-9, max(abs(s) for s in samples))
    scale = min(1.0, 0.95 / peak)
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, s * scale)) * 32767)) for s in samples))
    print("wrote", os.path.relpath(path))


def main():
    os.makedirs(OUT, exist_ok=True)
    write("shoot", mix(tone("square", 950, 320, 0.08, 0.35, curve=2), tone("noise", 0, 0, 0.03, 0.15)))
    write("enemy_shoot", tone("saw", 480, 180, 0.14, 0.4, curve=2, lowpass=(3000, 800)))
    write("hit", mix(tone("noise", 0, 0, 0.05, 0.4, curve=4, lowpass=(6000, 2000)), tone("sine", 220, 110, 0.06, 0.5)))
    write("enemy_death", mix(tone("noise", 0, 0, 0.28, 0.5, curve=2.5, lowpass=(5000, 400)), tone("square", 420, 55, 0.25, 0.3)))
    write("player_hurt", mix(tone("square", 240, 70, 0.2, 0.45, curve=1.5), tone("noise", 0, 0, 0.12, 0.3, lowpass=(3000, 500))))
    write("dash", tone("noise", 0, 0, 0.2, 0.6, attack=0.02, curve=1.5, lowpass=(600, 4000)))
    write("wave_start", seq(tone("square", 440, 440, 0.12, 0.3, curve=1), tone("square", 660, 660, 0.22, 0.3, curve=1.5), gap=0.03))
    write("upgrade", seq(*[tone("triangle", f, f, 0.08, 0.45, curve=1) for f in (523, 659, 784)], tone("triangle", 1046, 1046, 0.25, 0.45, curve=2)))
    write("ui_click", tone("sine", 1400, 900, 0.035, 0.4, curve=2))
    write("game_over", seq(*[tone("square", f, f, 0.18, 0.3, curve=0.8) for f in (392, 330, 262)], tone("square", 196, 98, 0.6, 0.3, curve=1.2), gap=0.02))


if __name__ == "__main__":
    main()

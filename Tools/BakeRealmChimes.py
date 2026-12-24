"""Bake short pentatonic cues for the eight quiet breakthroughs (Python, numpy, scipy).
Run from the project root. The first note coincides with Cultivation.CrestTime.
"""
from pathlib import Path
import wave
import numpy as np
from scipy import signal

OUT = Path(__file__).resolve().parents[1] / "Assets/SkillTrial/Resources/SkillTrial/Resonance"
HZ = 32000

# MIDI pitch, onset, instrument. Subsequent notes answer the first strike.
SCORES = {
    "LuyenKhi": [(81, 0, "drop"), (85, .21, "drop"), (88, .68, "wind")],
    "TrucCo": [(57, 0, "stone"), (64, .18, "stone"), (69, .39, "stone"), (76, .92, "drop")],
    "KetDan": [(50, 0, "bronze"), (69, .08, "string"), (81, .67, "string"), (74, 1.29, "wind")],
    "NguyenAnh": [(76, 0, "drop"), (83, .22, "drop"), (88, .48, "drop"), (78, .87, "wind"), (76, 1.59, "wind")],
    "LuyenHu": [(47, 0, "bronze"), (71, .26, "drop"), (78, .74, "drop"), (83, 1.16, "wind"), (90, 1.88, "drop")],
    "HopThe": [(57, 0, "string"), (76, .06, "string"), (64, .55, "wind"), (69, .63, "wind"), (81, 1.42, "drop")],
    "DaiThua": [(45, 0, "bronze"), (69, .06, "steel"), (76, .25, "steel"), (81, .52, "steel"), (88, 1.58, "steel")],
    "ChanTien": [(50, 0, "bronze"), (62, .21, "string"), (69, .58, "string"), (76, .99, "wind"),
                  (78, 1.52, "wind"), (81, 1.96, "string"), (86, 2.44, "drop")],
}
# Attack, ring time, partial frequencies and relative weights.
VOICES = {
    "string": (.007, .63, [(1, 1), (2.003, .52), (3.008, .23), (4.023, .16), (6.058, .074)]),
    "stone": (.004, .38, [(1, 1), (1.51, .39), (2.79, .28), (4.03, .17)]),
    "wind": (.18, .62, [(1, 1), (2, .14), (3, .085)]),
    "drop": (.012, .46, [(1, 1), (2.01, .19), (3.07, .071)]),
    "bronze": (.037, 1.22, [(1, .66), (2, .8), (2.01, .32), (3.01, .38), (5.42, .21), (8.11, .11)]),
    "steel": (.02, .73, [(1, 1), (1.006, .55), (2.02, .22), (4.13, .14), (6.83, .12)]),
}


def bake(name, score):
    rng = np.random.default_rng(137 + len(name))
    t = np.arange(round((score[-1][1] + 2.13) * HZ)) / HZ
    dry = np.zeros_like(t)
    for idx, (note, onset, voice) in enumerate(score):
        hz = 440 * 2 ** ((note - 69) / 12)
        attack, decay, spectrum = VOICES[voice]
        u = np.maximum(t - onset, 0)
        phase = 2 * np.pi * hz * u
        if voice == "wind":
            phase += .49 * np.sin(29 * u) - 2.4 * (1 - np.exp(-18 * u))
        if voice == "drop":
            phase += 3.3 * (1 - np.exp(-51 * u))
        tone = np.zeros_like(t)
        for multiple, weight in spectrum:
            tone += weight * np.sin(phase * multiple) * np.exp(-u * multiple**.6 / decay)
        dry += tone * (1 - np.exp(-u / attack)) * (.86 ** idx) * min(1.37, (480 / hz) ** .36)

    # Diffuse reflections die away behind the note, leaving room for the next scene.
    s = np.arange(int(1.47 * HZ)) / HZ
    hall = rng.normal(size=len(s)) * np.exp(-4.3 * s) * (s > .041)
    hall = signal.sosfilt(signal.butter(2, 3800, fs=HZ, output="sos"), hall)
    hall /= np.linalg.norm(hall)
    out = dry + .47 * signal.fftconvolve(dry, hall)[:len(t)]
    out *= np.clip((t[-1] - t) / .55, 0, 1) ** 2
    pcm = np.round(out * (22700 / np.max(np.abs(out)))).astype("<i2")
    with wave.open(str(OUT / ("Realm" + name + ".wav")), "wb") as f:
        f.setparams((1, 2, HZ, 0, "NONE", ""))
        f.writeframes(pcm.tobytes())


if __name__ == "__main__":
    for realm, notes in SCORES.items():
        bake(realm, notes)

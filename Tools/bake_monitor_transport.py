"""Bake the original monitoring-post tape carriage and capstan. Requires numpy, scipy and ffmpeg."""
from pathlib import Path
import subprocess

import numpy as np
from scipy.signal import butter, sosfilt

RATE = 32000
OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/Audio"


def grain(t, low, high, seed):
    noise = np.random.default_rng(seed).normal(size=len(t))
    return sosfilt(butter(2, (low, high), fs=RATE, btype="bandpass", output="sos"), noise)


def encode(name, samples):
    pcm = np.asarray(samples / max(1, abs(samples).max()) * 0.88, "<f4")
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "f32le", "-ar", str(RATE),
                    "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "5",
                    str(OUT / (name + ".ogg"))], input=pcm.tobytes(), check=True)


def carriage():
    t = np.arange(round(1.25 * RATE)) / RATE
    motor = np.clip((t - .13) / .45, 0, 1)
    phase = np.cumsum(2 * np.pi * (43 + 64 * motor) / RATE)
    s = (.23 * np.sin(phase) + .105 * np.sin(phase * 2.01) + .052 * np.sin(phase * 5)) * motor
    s += .085 * grain(t, 210, 1940, 87) * motor * (1 + .3 * np.cos(phase / 11))
    for start, pitch, gain in ((.024, 432, .62), (.097, 228, .34), (.33, 160, .39), (.58, 740, .19)):
        age = np.maximum(0, t - start)
        body = .67 * np.sin(2*np.pi*pitch*age) + grain(t, 530, 4700, pitch)
        s += (t >= start) * gain * body * np.exp(-age * 60) * (1-np.exp(-age*1220))
    return s * np.clip((1.25-t)/.4, 0, 1)


def idler():
    t = np.arange(4 * RATE) / RATE
    phase = 2*np.pi*104.5*t + .135*np.sin(2*np.pi*8*t)
    hum = np.sin(phase) + .26*np.sin(2*phase) + .14*np.sin(3*phase)
    # All tonal components have whole cycles, the air noise falls to zero at the loop seam.
    breeze = .29*grain(t, 260, 1300, 717)*np.minimum(1,np.minimum(t,4-t)*50)
    return .38*hum*(.88+.12*np.cos(2*np.pi*4.5*t)) + breeze


if __name__ == "__main__":
    encode("monitor-tape-load", carriage())
    encode("monitor-tape-idler", idler())

"""Bake original East Gate Foley. This writes the shipping mono Vorbis recordings.

The glass and shutter are separate takes. A dropped steel tray rings at inharmonic
frequencies, while plaster dust hits in clusters after the dry ceiling knock.
Water on the exposed return joint is a seamless loop with intermittent small drips.
Requires NumPy, SciPy and ffmpeg. No external recordings or runtime synthesizer.
"""
from pathlib import Path
import subprocess

import numpy as np
from scipy.signal import butter, sosfilt

RATE = 32000
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Resources/Audio"


class Take:
    def __init__(self, seconds, seed):
        self.samples = np.zeros(round(seconds * RATE))
        self.random = np.random.default_rng(seed)

    def place(self, offset, signal):
        first = round(offset * RATE)
        end = min(first + len(signal), len(self.samples))
        if first < end:
            self.samples[first:end] += signal[:end-first]

    def noise(self, offset, length, band, decay, gain):
        t = np.arange(round(length * RATE)) / RATE
        noise = self.random.normal(size=len(t))
        noise = sosfilt(butter(3, band, fs=RATE, btype="bandpass", output="sos"), noise)
        self.place(offset, noise * gain * (1 - np.exp(-t * 1250)) * np.exp(-decay * t))

    def ring(self, offset, length, tones, gain, release, pitch=1):
        t = np.arange(round(length * RATE)) / RATE
        profile = np.zeros_like(t)
        for hz, level, damping in tones:
            profile += level * np.sin(2*np.pi*t*hz*pitch) * np.exp(-t*damping*release)
        self.place(offset, gain*(1-np.exp(-t*720))*profile)

    def reflections(self, taps):
        dry = self.samples.copy()
        for seconds, level in taps:
            self.place(seconds, dry * level)

    def render(self, name, loop=False, prefix="brine-site-"):
        data = self.samples
        if loop:
            # Overlap the last wet tail with the head. Samples either side of the wrap are adjacent.
            cross = round(.50 * RATE)
            fade = .5 - .5*np.cos(np.linspace(0, np.pi, cross))
            head = data[-cross:]*(1-fade) + data[:cross]*fade
            data = np.concatenate((head, data[cross:-cross]))
        else:
            data = data.copy()
            data[:70] *= np.linspace(0, 1, 70)
            data[-500:] *= np.linspace(1, 0, 500)
        data = data / max(1e-7, np.max(np.abs(data))) * .86
        target = OUTPUT / (prefix + name + ".ogg")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE),
                        "-ac", "1", "-i", "pipe:0", "-c:a", "libvorbis", "-q:a", "5", str(target)],
                       input=data.astype("<f4").tobytes(), check=True)


def glazing():
    take = Take(2.29, 1707)
    take.noise(.003, .085, (340, 8700), 79, .71)
    # The pane first cracks in its frame; larger fragments tumble onto the stone sill later.
    for time, level in ((.022, .32), (.108, .18), (.187, .14), (.286, .36)):
        take.ring(time, .29, [(1640, .9, 38), (3017, .49, 29), (4840, .22, 22)], level, 1)
    for i in range(47):
        offset = .215 + take.random.beta(1.65, 3.4) * 1.70
        gain = take.random.uniform(.03, .15) * np.exp(-(offset-.215)*1.12)
        scale = take.random.uniform(.75, 1.72)
        modes = [(1827, .91, 19), (3350, .51, 21), (4793, .18, 15)]
        take.ring(offset, .39, modes, gain, 1, scale)
        take.ring(offset + take.random.uniform(.028,.079), .24, modes, gain*.41, 1.52, scale)
    take.reflections([(.042, .11), (.125, .059)])
    take.render("pane")


def shutter():
    take = Take(2.45, 1987)
    # Loose latch, slats rubbing two guides, bottom rail hitting the counter in two corners.
    for offset, level in ((.012,.20),(.115,.09)):
        take.ring(offset,.19,[(660,.63,35),(1306,.74,37),(2665,.30,28)],level,1)
    for offset in np.linspace(.18,.57,18):
        take.noise(offset,.075,(370,4400),33,take.random.uniform(.063,.19))
    for offset, gain in ((.59, .61), (.681, .31), (.824, .14), (1.028,.059)):
        take.ring(offset,1.30,[(68,.64,11),(137,.37,8),(261,.45,5),(477,.25,6),(1125,.13,7)],
                  gain,1,take.random.uniform(.98,1.02))
        take.noise(offset,.15,(170,6600),42,gain*.88)
    take.reflections([(.031,.13),(.103,.09)])
    take.render("shutter")


def pipe():
    take = Take(2.85, 817)
    base = [(64,.69,5.9),(116,.46,5.8),(204,.31,6.6),(478,.13,9)]
    for offset,gain in ((.015,.82),(.174,.62),(.407,.31),(.782,.20),(1.122,.12),(1.52,.061)):
        take.ring(offset,1.00,base,gain,1,pitch=1-.08*offset)
        take.noise(offset,.21,(140,1200),14,gain*.36)
    # Residual pressure bleeds into the continuous leak recording.
    take.noise(.25,1.66,(670,4900),2.38,.16)
    take.reflections([(.067,.144),(.145,.075)])
    take.render("pipe")


def floor():
    take = Take(2.03, 617)
    take.ring(.01,.63,[(73,.88,13),(134,.59,17),(296,.20,20)],.56,1)
    take.noise(.01,.21,(128,1600),23,.67)
    for i in range(38):
        offset=.08 + take.random.beta(1.20,2.28)*1.63
        take.noise(offset,.09,(470,6100),take.random.uniform(47,110),
                   take.random.uniform(.032,.22)*np.exp(-offset*1.28))
    take.reflections([(.034,.18),(.083,.085),(.16,.042)])
    take.render("ceiling")


def tray():
    take = Take(1.64, 173)
    modes=[(231,.61,5),(613,.48,7),(724,.29,6),(1199,.23,8),(2341,.12,11)]
    for offset,gain, pitch in ((.016,.63,1),(.112,.32,.977),(.251,.13,1.008),(.47,.055,1.02)):
        take.ring(offset,1.03,modes,gain,1,pitch)
        take.noise(offset,.105,(290,6500),51,gain*.58)
    take.noise(.49,.49,(300,3200),8,.15)
    take.reflections([(.037,.12),(.079,.085)])
    take.render("tray")


def seep():
    take = Take(8.50, 357)
    t = np.arange(len(take.samples)) / RATE
    for low,high,gain in ((220,830,.19),(1000,2750,.12),(2900,7600,.07)):
        noise=take.random.normal(size=len(t))
        filtered=sosfilt(butter(3,[low,high],fs=RATE,btype="bandpass",output="sos"),noise)
        take.samples+=filtered*gain*(.75+.14*np.sin(t*1.716)+.09*np.cos(t*4.327))
    for offset in np.cumsum(take.random.uniform(.18,.48,26)):
        if offset>8.12:
            break
        take.noise(offset,.11,(870,4900),51,.23)
        pitch=take.random.uniform(.67,1.42)
        take.ring(offset+.002,.19,[(525,1,34),(904,.29,39)],take.random.uniform(.07,.16),1,pitch)
    take.render("seep", loop=True)


def crunch():
    take=Take(.54, 217)
    # The shoe grinds a handful of small fragments; no pane-sized ringing here.
    for offset, gain in ((.015,.47),(.077,.29),(.143,.23),(.212,.19),(.336,.09)):
        take.noise(offset,.095,(1100,7600),62,gain)
        take.ring(offset,.13,[(2480,.70,53),(4091,.41,67),(6560,.16,79)],gain*.32,1)
    take.render("crunch")


def gate_winch():
    take=Take(1.40, 317)
    modes=[(81,.56,14),(191,.48,11),(395,.35,12),(785,.19,14),(1132,.12,19)]
    for offset,gain in ((.025,.22),(.079,.41),(.146,.29)):
        take.ring(offset,.30,modes,gain,1.23)
        take.noise(offset,.11,(365,4100),54,gain*.65)
    # Small pitch differences within the links keep the roller from sounding like a motor note.
    for i,offset in enumerate(np.linspace(.194,1.110,24)):
        gain=.13+.055*np.sin(i*1.77)
        take.ring(offset,.22,modes,gain,2.3,take.random.uniform(.90,1.05))
        take.noise(offset,.085,(230,2900),23,gain*.72)
    for offset,gain in ((1.142,.22),(1.216,.78),(1.268,.18)):
        take.ring(offset,.27,modes,gain,2.15)
        take.noise(offset,.14,(190,6200),35,gain*.86)
    take.render("east-gate-winch",prefix="")


def threshold():
    # Bolt falls free, hinge complains, then the return spring takes the weight of the steel leaf.
    take = Take(2.95, 87171)
    for t, strength in ((.012, .35), (.081, .51), (.145, .29), (.27, .18)):
        take.ring(t, .31, [(144,.66,16),(503,.42,14),(1172,.28,20)],strength,1.2)
        take.noise(t,.12,(205,5400),27,strength)
    for i, t in enumerate(np.linspace(.31, .95, 16)):
        take.ring(t,.14,[(349,.4,20),(696,.4,37),(1613,.27,34)],.09+.075*np.sin(i*.22),1,1+.016*i)
    take.noise(2.48,.20,(74,1370),25,.74)
    take.ring(2.49,.44,[(81,.80,10),(172,.50,13),(415,.22,16)],.84,1)
    take.noise(2.57,.09,(660,5200),33,.27)
    take.reflections(((.030,.18),(.067,.10)))
    take.render("east-panic-bar",prefix="")
    # Three damped knuckle strikes from behind the door, each slightly differently placed.
    knocks=Take(1.49, 87172)
    for t, strength, pitch in ((.022,.78,1),(.33,.61,1.11),(.82,.84,.91)):
        knocks.noise(t,.13,(110,1370),42,strength*.76)
        knocks.ring(t,.56,[(104,.65,21),(227,.55,17),(349,.21,20),(618,.12,24)],strength,1.12,pitch)
    knocks.reflections(((.047,.13),(.093,.06)))
    knocks.render("east-door-answer",prefix="")

    # The concrete parapet shelters the landing. Water folds against the quay below
    # the listener; the loose wire overhead sings briefly between the shoe sounds.
    bank = Take(8.3, 87173)
    t = np.arange(len(bank.samples)) / RATE
    wind = sosfilt(butter(3, [45, 430], fs=RATE, btype="bandpass", output="sos"),
                   bank.random.normal(size=len(t)))
    air = .5 + .2*np.sin(t*1.1) + .1*np.cos(t*3.1)
    fade = np.clip((t-.55)/1.18,0,1) * np.clip((8.3-t)/1.6,0,1)
    bank.samples += wind * air * fade
    for onset, gain in ((1.34,.27),(2.53,.19),(4.26,.32),(5.33,.14),(6.20,.24)):
        wash = sosfilt(butter(2,[190,1850],fs=RATE,btype="bandpass",output="sos"),
                       bank.random.normal(size=RATE))
        swell = np.sin(np.linspace(0,np.pi,RATE))**1.6
        bank.place(onset,wash*swell*gain)
    bank.ring(1.92,1.32,[(530,.42,2.1),(1107,.12,3.6)],.027,1)
    bank.render("east-quay-air",prefix="")


if __name__ == "__main__":
    for bake in (glazing, shutter, pipe, floor, tray, seep, crunch, gate_winch, threshold):
        bake()

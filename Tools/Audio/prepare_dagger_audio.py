#!/usr/bin/env python3
"""Rebuild the player dagger takes from shipped CC0 Foley, using numpy and ffmpeg.

The two swishes are by qubodup (Iwan Gabovitch), the soft impacts and punch
by Kenney. See places-provenance.json in Assets/Resources/Audio/World. The
steel take also uses the CC0 CYBERDEViL and StarNinjas material credited in
DEFENSE-CREDITS.txt. No downloads or simulation randomness are involved.
"""
from functools import lru_cache
from pathlib import Path
import subprocess
import wave

import numpy as np

from prepare_world_audio import meta

ROOT = Path(__file__).resolve().parents[2] / 'Assets/Resources/Audio/World'
OUTPUT = ROOT / 'Dagger'
RATE = 48000


@lru_cache(None)
def source(name):
    pcm = subprocess.check_output(['ffmpeg', '-v', 'error', '-i', str(ROOT / name),
                                   '-ar', str(RATE), '-ac', '1', '-f', 'f32le', '-'])
    return np.frombuffer(pcm, dtype='<f4')


def unit(x):
    return x / max(np.max(np.abs(x)), 1e-6)


class Take:
    """Time arguments for envelopes and Foley cuts are in milliseconds."""

    def __init__(self, duration, variant):
        self.t = np.arange(round(duration * RATE / 1000)) * (1000 / RATE)
        self.variant = variant
        self.rng = np.random.default_rng(duration * 100 + variant)

    def cut(self, name, start, rate=1, delay=0):
        if '/' not in name:
            name = f'Combat/{name}_{self.variant:02d}.ogg'
        x = source(name)
        index = ((self.t - delay) * rate + start) * (RATE / 1000)
        y = np.interp(index, np.arange(len(x)), x, left=0, right=0)
        y[self.t < delay] = 0
        return unit(y)

    def band(self, x, lo, hi):
        # Smooth band edges keep short contacts free of pre-ringing.
        n = len(x) * 2
        f = np.fft.rfftfreq(n, 1 / RATE)
        weights = (1 - np.exp(-(f / lo)**2)) * np.exp(-(f / hi)**2)
        return unit(np.fft.irfft(np.fft.rfft(x, n) * weights)[:len(x)])

    def grain(self, lo, hi):
        return self.band(self.rng.normal(size=len(self.t)), lo, hi)

    def envelope(self, start, attack, decay):
        t = np.maximum(self.t - start, 0)
        return (1 - np.exp(-t / attack)) * np.exp(-t / decay)

    def pulse(self, center, width):
        return np.exp(-.5 * ((self.t - center) / width)**2)

    def ring(self, start, freqs, decay):
        # Inharmonic partials with successively faster damping.
        t = np.maximum(self.t - start, 0)
        cents = .976 if self.variant == 1 else 1.024
        return sum(np.sin(t * .002 * np.pi * f * cents) * self.envelope(start, .3, decay / (i + 1))
                   / (1 + .8 * i) for i, f in enumerate(freqs))

    def catch(self, start, freq, decay):
        # A short, rough descending resonance on release of pressure.
        t = np.maximum(self.t - start, 0)
        phase = .002 * np.pi * freq * (t + 1.45 * decay * (1 - np.exp(-t / decay)))
        return np.sin(phase) * self.envelope(start, .18, decay)

    def rush(self):
        # Accelerate the existing blade swish and shed the long room tail.
        offset = 33 if self.variant == 1 else 16
        swish = self.band(self.cut('swing_blade', offset, 1.22), 185, 3300)
        return (.8 * swish * self.pulse(34, 14)
                + .25 * self.grain(320, 1400) * self.pulse(26, 12)
                + .15 * self.grain(1400, 5100) * self.pulse(39, 8))

    def hit(self, surface):
        # The leading edge, body and deeper pressure are one sample-accurate
        # transient. A second muted movement follows the hand settling at 70ms.
        heavy = self.band(self.cut('hit_cut', 10, 1.08), 50, 560)
        point = self.band(self.cut('hit_pierce', 10, 1.35), 85, 820)
        weight = self.band(self.cut('hit_blunt', 17, 1.16), 165, 1100)
        body = (.44 * heavy * self.envelope(0, .7, 68) + .42 * point
                + .53 * weight * self.envelope(0, .9, 53))
        sink = self.pulse(79, 12) * self.grain(140, 820)
        if surface == 'metal':
            steel = self.cut('Defense/parry_03_dry_edge.wav', 0, 1.24)
            stop = self.cut('Defense/guard_04_damped_steel.wav', 0, 1.12)
            return (body + .54 * self.band(steel, 820, 5700) * self.envelope(0, .2, 24)
                    + .46 * stop * self.envelope(0, .2, 51)
                    + .20 * self.ring(1, [1380, 2915, 4480], 31)
                    + .11 * self.pulse(76, 7) * self.grain(540, 3000))
        if surface == 'bone':
            crack = self.envelope(1, .25, 5) + .58 * self.envelope(8, .2, 4)
            return (body + 1.06 * self.grain(950, 5350) * crack
                    + .46 * self.ring(2, [560, 1335, 2140], 11) + .12 * sink
                    + .26 * self.ring(24, [990, 1580], 5))
        if surface == 'flesh':
            # A small dry split on entry followed by several muffled catches.
            fiber = .78 * self.grain(880, 4550) * self.envelope(.8, .32, 7)
            pressure = self.envelope(5, 2, 19) + .42 * self.envelope(69, 4, 13)
            catches = sum(self.pulse(pos, width) for pos, width in
                          [(5, 1.1), (13, 2.3), (23, 1.8), (38, 2.2), (74, 3.6)])
            return (body + fiber + .58 * self.grain(250, 1580) * pressure
                    + .39 * self.grain(700, 2700) * catches + .25 * sink
                    + .15 * self.catch(14, 470, 2.5) + .17 * self.catch(18, 693, 3)
                    + .16 * self.catch(24, 386, 4) + .13 * self.catch(41, 755, 2.4)
                    + .20 * self.catch(76, 264, 4) + .15 * self.catch(79, 493, 3))
        return body + .62 * self.grain(520, 3200) * self.envelope(1, .4, 9) + .1 * sink

    def draw(self, surface):
        # Resistance breaks around 35ms into the draw. Most of the sound stays
        # low and close with just a short high-frequency release on the edge.
        rasp = self.grain(330, 1470) * self.pulse(24, 13)
        slip = self.grain(1050, 4050) * self.pulse(36, 5)
        release = self.cut('hit_pierce', 10, 1.65, 32) * self.envelope(32, 1, 19)
        if surface == 'metal':
            scrape = self.grain(1700, 4900) * self.pulse(22, 11)
            return .38 * rasp + .82 * scrape + .30 * self.ring(34, [2055, 3530], 12)
        if surface == 'bone':
            return .62 * rasp + .78 * slip + .32 * self.ring(33, [795, 2130], 6)
        if surface == 'flesh':
            return (.65 * rasp + .36 * slip + .36 * release
                    + .28 * self.catch(25, 492, 3) + .34 * self.catch(35, 345, 6)
                    + .37 * self.grain(520, 1870) * (self.pulse(15, 2) + self.pulse(29, 3)))
        return .72 * rasp + .46 * slip + .21 * release

    def write(self, stem, x, peak, output=OUTPUT):
        # Preserve the attack of these short cues with the same PCM importer
        # as the game's existing parry and guard masters.
        x *= np.minimum(self.t / .85, 1) * np.minimum((self.t[-1] - self.t) / 12, 1)
        x = unit(np.tanh(unit(x) * 1.6)) * peak
        path = output / f'{stem}_{self.variant:02d}.wav'
        with wave.open(str(path), 'wb') as f:
            f.setparams((1, 2, RATE, 0, 'NONE', ''))
            f.writeframes(np.rint(x * 32767).astype('<i2').tobytes())
        if not path.with_suffix('.wav.meta').exists():
            meta(path, 'sfx')
            importer = path.with_suffix('.wav.meta')
            text = importer.read_text().replace('compressionFormat: 1', 'compressionFormat: 0')
            importer.write_text(''.join(line.rstrip() + '\n' for line in text.splitlines()))


def prepare(output, factory, durations, peaks):
    """Both weapons use the same two variations and four contact surfaces."""
    output.mkdir(exist_ok=True)
    meta(output)
    rush_ms, hit_ms, draw_ms = durations
    rush_peak, hit_peak, draw_peak = peaks
    for number in (1, 2):
        rush = factory(rush_ms, number)
        rush.write('rush', rush.rush(), rush_peak, output)
        for kind in ('flesh', 'metal', 'bone', 'other'):
            hit = factory(hit_ms, number)
            hit.write('hit_' + kind, hit.hit(kind), hit_peak, output)
            draw = factory(draw_ms, number)
            draw.write('draw_' + kind, draw.draw(kind), draw_peak, output)


if __name__ == '__main__':
    prepare(OUTPUT, Take, (62, 140, 90), (.36, .435, .31))

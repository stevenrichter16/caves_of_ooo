#!/usr/bin/env python3
"""Render overhead contacts from the game's CC0 recordings and original layers.

The Kenney impacts and qubodup swishes are documented in places-provenance.json,
rubberduck's wooden handling Foley in utility-provenance.json, and the guard and
blade samples by StarNinjas and CYBERDEViL in DEFENSE-CREDITS.txt. Paths are
relative to Assets/Resources/Audio/World. No external recordings or downloads.
"""
import subprocess
import wave

import numpy as np

from prepare_dagger_audio import RATE, ROOT, Take, unit
from prepare_world_audio import meta

OUT = ROOT / 'Overhead'
WRENCH = 125
PULL = 200


class Overhead(Take):
    def impact(self, surface, hammer):
        # A hammer loads the low body of the hit. An edge breaks through
        # quickly, leaving a much shorter, brighter split at the front.
        weight = self.band(self.cut('hit_cut', 10), 48, 510)
        knuckle = self.band(self.cut('hit_blunt', 17), 155, 1210)
        if hammer:
            body = (.82 * weight * self.envelope(0, .8, 75)
                    + .91 * knuckle * self.envelope(0, .8, 68)
                    + .31 * self.ring(2, [147, 328, 614], 31)
                    + .53 * self.grain(215, 1450) * self.envelope(1, .3, 16))
        else:
            blade = self.cut('Defense/parry_03_dry_edge.wav', 0)
            body = (.63 * weight * self.envelope(0, .5, 54)
                    + .51 * knuckle * self.envelope(0, .7, 42)
                    + .44 * self.band(blade, 930, 6400) * self.envelope(0, .2, 12)
                    + .73 * self.grain(890, 4900) * self.envelope(0, .22, 11))

        if surface == 'metal':
            plate = self.cut('Defense/guard_04_damped_steel.wav', 0)
            modes = [482, 1173, 2320] if hammer else [1280, 2715, 4350]
            return (body + .69 * plate * self.envelope(0, .2, 68)
                    + .40 * self.ring(2, modes, 37)
                    + .29 * self.grain(1600, 5350) * self.envelope(0, .3, 16))
        if surface == 'bone':
            crack = self.envelope(0, .2, 7) + .62 * self.envelope(14, .15, 6)
            return (body + .88 * self.grain(900, 4870) * crack
                    + .47 * self.ring(6, [718, 1524, 2750], 10)
                    + .34 * self.ring(27, [1068, 1940], 8))
        if surface == 'flesh':
            crush = self.envelope(6, 1, 24) + .31 * self.envelope(26, .4, 17)
            return (body + .85 * crush * self.grain(245, 1860)
                    + .21 * self.catch(9, 450, 3) + .29 * self.catch(15, 619, 4)
                    + .32 * self.catch(28, 372, 5) + .27 * self.catch(33, 552, 3)
                    + .25 * self.grain(735, 2875) * self.pulse(42, 7))
        return body + .64 * self.grain(475, 2120) * self.envelope(1, .2, 13)

    def strain(self, surface, hammer):
        # Load the hands, then break the resistance in steps. Space between
        # the irregular creaks leaves room for the stroke to stop completely.
        t = WRENCH
        hold = self.envelope(t, 4, 87) * np.clip((PULL + 6 - self.t) / 12, 0, 1)
        grip = self.cut('Utility/handle_wood_01.ogg', 12, delay=t)
        grit = self.grain(125, 845)
        strain = .27 * grip + .49 * grit
        if surface == 'metal':
            strain += self.grain(990, 3560) * (.6 + self.pulse(t + 37, 14))
            strain += .36 * self.ring(t + 17, [736, 1455], 24)
        elif surface == 'bone':
            strain += .5 * self.ring(t + 9, [548, 1240], 6)
            strain += .82 * self.grain(680, 2770) * self.pulse(t + 27, 8)
            strain += .26 * self.ring(t + 44, [726, 1590], 7)
        elif surface == 'flesh':
            strain += .39 * self.catch(t + 11, 249, 7) + .45 * self.catch(t + 26, 456, 5)
            strain += self.grain(420, 1820) * (.4 + .53 * self.pulse(t + 52, 9))
        if not hammer:
            strain += .37 * self.grain(540, 2410) * self.pulse(t + 41, 12)
        return strain * hold

    def pull_free(self, surface, hammer):
        t = PULL
        # The release is shorter than the original impact. A hammer unloads
        # through the handle. Blade friction stops abruptly as the edge clears.
        air = self.band(self.cut('swing_natural', 0, delay=t - 20), 155, 1590)
        snap = air * self.pulse(t + 37, 15) * .46
        if hammer:
            snap += .48 * self.ring(t, [283, 654, 1075], 12)
            snap += .68 * self.grain(320, 2510) * self.envelope(t, .45, 12)
        else:
            snap += .95 * self.grain(1280, 4830) * self.envelope(t, .3, 10)
            snap += .47 * self.grain(360, 1850) * self.pulse(t + 6, 7)
        if surface == 'metal':
            snap += .48 * self.ring(t + 3, [1430, 2900], 21)
        elif surface == 'bone':
            snap += .54 * self.ring(t + 7, [826, 1550, 2430], 7)
        elif surface == 'flesh':
            snap += .52 * self.catch(t + 2, 535, 3) + .58 * self.catch(t + 8, 300, 5)
            snap += .32 * self.catch(t + 18, 417, 3)
        return snap

    def save(self, surface, hammer):
        # One voice for all three beats. Normalize the stages independently
        # so the pull-free remains softer than the primary hit on every take.
        x = unit(self.impact(surface, hammer))
        x += (.142 if hammer else .183) * unit(self.strain(surface, hammer))
        x += (.255 if hammer else .325) * unit(self.pull_free(surface, hammer))
        x *= np.minimum(self.t / .7, 1) * np.minimum((self.t[-1] - self.t) / 14, 1)
        x = unit(np.tanh(x * 1.45)) * .45

        # Band-limited 24 kHz mono PCM keeps the full attack without codec
        # pre-echo and the sixteen continuous takes below 230 KiB.
        rate = 24000
        pcm = subprocess.check_output([
            'ffmpeg', '-v', 'error', '-f', 'f32le', '-ar', str(RATE), '-ac', '1',
            '-i', 'pipe:0', '-ar', str(rate), '-f', 's16le', 'pipe:1'
        ], input=x.astype('<f4').tobytes())
        family = 'hammer' if hammer else 'cleave'
        write_pcm(OUT / f'{family}_{surface}_{self.variant:02d}.wav', rate, pcm)


def write_pcm(path, rate, pcm):
    with wave.open(str(path), 'wb') as f:
        f.setparams((1, 2, rate, 0, 'NONE', ''))
        f.writeframes(pcm)
    importer = path.with_suffix('.wav.meta')
    if not importer.exists():
        meta(path, 'sfx')
        text = importer.read_text().replace('compressionFormat: 1', 'compressionFormat: 0')
        importer.write_text(''.join(line.rstrip() + '\n' for line in text.splitlines()))


def split_hatchets():
    # The first tug starts 120 ms into the original hatchet contact.
    # Keep its snap 80 ms into the new release, at the source mix level.
    for material in ('flesh', 'bone', 'other'):
        for take in (1, 2):
            suffix = f'{material}_{take:02d}.wav'
            with wave.open(str(OUT / ('cleave_' + suffix)), 'rb') as f:
                rate = f.getframerate()
                samples = np.frombuffer(f.readframes(f.getnframes()), dtype='<i2').astype(float)
            cut = round(.120 * rate)
            ramp = .5 - .5 * np.cos(np.linspace(0, np.pi, round(.005 * rate)))
            samples[cut-len(ramp):cut] *= ramp[::-1]
            samples[cut:cut+len(ramp)] *= ramp
            for phase, part in (('hit', samples[:cut]), ('release', samples[cut:])):
                write_pcm(OUT / f'hatchet_{phase}_{suffix}', rate, np.rint(part).astype('<i2').tobytes())


if __name__ == '__main__':
    OUT.mkdir(exist_ok=True)
    meta(OUT)
    for blunt in (False, True):
        for material in ('flesh', 'metal', 'bone', 'other'):
            for take in (1, 2):
                Overhead(294, take).save(material, blunt)
    split_hatchets()

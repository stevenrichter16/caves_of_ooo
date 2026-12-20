#!/usr/bin/env python3
"""Rebuild two-handed spear Foley from local CC0 material with numpy and ffmpeg.

The swishes by qubodup and impacts by Kenney are in places-provenance.json.
The wooden grip uses rubberduck's 80 CC0 RPG SFX (utility-provenance.json).
The metal surface uses the CYBERDEViL and StarNinjas sources credited in
DEFENSE-CREDITS.txt. All paths refer to Assets/Resources/Audio/World.

The shaft and point travel on the animation clock. Each source plays at its
original speed. Variants change the physical layers, never the playback pitch.
"""
from prepare_dagger_audio import ROOT, Take, prepare


class SpearTake(Take):
    def shaft(self, offset, delay=0):
        wood = self.cut('Utility/handle_wood_01.ogg', offset, delay=delay)
        return self.band(wood, 175, 2300)

    def rush(self):
        # Hands close on the shaft first. The haft moves a broader column of
        # air, with a brighter rush from the tip just before contact.
        offset = 14 if self.variant == 1 else 46
        haft = self.band(self.cut('swing_blunt', offset), 85, 1300)
        tip = self.band(self.cut('swing_blade', 8, delay=15 if self.variant == 1 else 40),
                        510, 3900)
        return (.76 * haft * self.pulse(62, 26) + .33 * tip * self.pulse(82, 16)
                + .22 * self.shaft(12) * self.pulse(21, 11)
                + .24 * self.grain(210, 1100) * self.pulse(43, 23)
                + .13 * self.grain(1300, 4100) * self.pulse(86, 10))

    def hit(self, surface):
        # Transmit the hit up the wood. Its low ring decays into the first
        # hold. The hands drive once more about 90 ms after contact.
        mass = self.band(self.cut('hit_cut', 11), 55, 610)
        weight = self.band(self.cut('hit_blunt', 18), 135, 1450)
        point = self.band(self.cut('hit_pierce', 11), 85, 820)
        knock = self.shaft(30) * self.envelope(0, .7, 24)
        drive = self.pulse(105, 15) * self.grain(110, 580)
        body = (.55 * mass * self.envelope(0, 1, 82)
                + .53 * weight * self.envelope(0, .6, 59) + .30 * point
                + .20 * knock + .14 * self.ring(4, [200, 565, 945], 26)
                + .10 * self.shaft(0, 73) * self.pulse(104, 10))

        if surface == 'metal':
            edge = self.cut('Defense/parry_03_dry_edge.wav', 0)
            plate = self.cut('Defense/guard_04_damped_steel.wav', 0)
            return (body + .63 * self.band(edge, 680, 5100) * self.envelope(0, .3, 27)
                    + .44 * plate * self.envelope(0, .2, 54)
                    + .28 * self.ring(2, [1015, 2480, 3740], 42)
                    + .14 * self.grain(940, 3500) * self.pulse(97, 9))
        if surface == 'bone':
            fracture = self.envelope(1, .15, 6) + .64 * self.envelope(13, .3, 4)
            return (body + 1.18 * self.grain(1080, 5290) * fracture
                    + .50 * self.ring(2, [645, 1650, 2370], 14)
                    + .39 * self.ring(25, [985, 1770], 11)
                    + .24 * self.ring(102, [426, 1390], 7) + .17 * drive)
        if surface == 'flesh':
            fibers = self.grain(710, 4200) * self.envelope(1, .25, 10)
            pressure = self.envelope(4, 1.8, 22) + .63 * self.envelope(92, 5, 18)
            return (body + .88 * fibers + .62 * self.grain(220, 1720) * pressure
                    + .18 * self.catch(11, 476, 3) + .19 * self.catch(19, 597, 3)
                    + .16 * self.catch(26, 316, 4) + .13 * self.catch(32, 694, 3)
                    + .29 * drive + .20 * self.catch(97, 236, 5)
                    + .26 * self.catch(104, 542, 4) + .15 * self.catch(109, 317, 5)
                    + .13 * self.grain(510, 2450) * self.pulse(116, 10))
        return body + .68 * self.grain(520, 2700) * self.envelope(1, .3, 12) + .24 * drive

    def draw(self, surface):
        # Wrench at the socket, break free at 50 ms, then catch the returning
        # shaft. No second full-strength attack transient on release.
        friction = self.grain(220, 1200) * self.pulse(28, 17)
        snap = self.grain(940, 4000) * self.pulse(49, 7)
        recoil = self.band(self.cut('swing_natural', 0, delay=15), 165, 1280)
        hands = (.15 * self.shaft(10, 49) * self.pulse(74, 10)
                 + .28 * recoil * self.pulse(76, 16) + .45 * friction)
        if surface == 'metal':
            return (hands + .65 * self.grain(1160, 5000) * self.pulse(33, 13)
                    + .29 * self.ring(48, [1480, 2980], 16))
        if surface == 'bone':
            return hands + .68 * snap + .53 * self.ring(47, [805, 1740], 9)
        if surface == 'flesh':
            return (hands + .34 * snap + .38 * self.catch(38, 498, 4)
                    + .42 * self.catch(49, 287, 6) + .20 * self.catch(55, 570, 3)
                    + .34 * self.grain(345, 1810) * self.pulse(40, 10)
                    + .38 * self.cut('hit_pierce', 10, delay=45) * self.envelope(45, .8, 18))
        return hands + .56 * snap


if __name__ == '__main__':
    prepare(ROOT / 'Spear', SpearTake, (110, 175, 115), (.375, .45, .315))

"""Shorter versions of existing idles when the next cell is busy.

Keep prey clear of neighboring bodies on the same 36-beat timeline.
"""

import marsh
import pack
import pricklebrow as g


def pounce(s, body, t):
    """Fold the brush and pounce in place when a neighboring furrow is occupied."""
    f = round(t * 35)
    brace = pack.hit(f, 8, 23, width=4)
    jump = pack.arch(f, 10, 21)
    follow = pack.hold(f, 17, 20, 25, 30)
    y = -round(5 * jump)

    # Pin both paws through the crouch. Reach, then strike the soil a beat
    # before the rear toes land. Unfold the wrist last on the return.
    px = 11 + round(2 * pack.arch(f, 10, 19) - pack.hold(f, 16, 19, 28, 31))
    py = min(15, 15 + y + round(2 * pack.arch(f, 18, 23))) - round(pack.arch(f, 28, 31))
    rx = 4 + round(pack.hold(f, 15, 21, 25, 29) - 2 * jump)
    ry = 15 + y - round(jump + pack.arch(f, 25, 29))
    stepping = 5 <= f <= 31
    face = pack.quadruped(
        s, body, False, t, y=y, fore=2 * brace - jump, hind=2 * brace,
        front=(px - 12, py - y - 15) if stepping else (0, 0),
        rear=(rx - 5, ry - y - 15) if stepping else (0, 0),
        nod=0.13 * brace + 0.21 * jump - 0.30 * follow,
        reach=-pack.hold(f, 2, 7, 26, 33) - 2 * pack.hold(f, 17, 19, 20, 22),
        lift=-follow, tip=3 * brace + 2.3 * jump,
        swing=5.5 * pack.hold(f, 4, 6, 26, 27),
    )
    pack.stalker_chin(s, face, f, compact=True)
    if 12 <= f <= 20:
        s.dot((px, py - 2), "#b15b27")
    if 12 <= f <= 29:
        s.path([(px + 1, py - 2), (min(px + 2, 14), py - 1)], "#161b18")
        s.path([(px, py - 1), (px + 1, py - 1)], "#d8b26a")

    if not 3 <= f <= 26:
        return
    # The cricket cuts up past the descending wrist and vaults over the ears.
    ink, green, wing = "#191f26", "#d7f557", "#f5ffd3"
    if f in (19, 20):
        v = 12 if f == 19 else 7
        s.path([(14, v - 2), (14, v + 1)], ink)
        s.path([(14, 14), (13, 14)] if f == 19 else [(13, 5), (14, 5)], ink)
        s.dot((14, v), green)
        s.dot((14, v - 1), wing)
        return
    if f < 19:
        u = 8 + round(4 * pack.ramp(f, 3, 10) - pack.ramp(f, 12, 16))
        v = 18 - round(3 * pack.ramp(f, 11, 16))
    else:
        u, v = [(12, 2), (11, -1), (10, -2), (8, -2), (6, -2), (4, -1)][f - 21]
    s.path(
        [(u - 2, v), (u - 1, v - 1), (u + 1, v - 1), (u + 2, v + 1), (u - 1, v + 1)],
        ink,
    )
    s.path([(u - 1, v), (u + 1, v)], green)
    s.dot((u - 1, v), wing)
    if f > 10:
        s.dot((u + 1, v - 2), ink)
    if f in (3, 4, 9, 10, 15, 16, 21, 22, 24, 25):
        s.dot((u, v - 1), wing)


# The lower hind pad at (1, 11) leaves less headroom. Sweep the base
# behind the near ankle and turn below it. Leave the gnat a clear passage.
ROOT = ((4, "kcatk"), (4, "kcatk"), (4, "kcatk"), (5, "kcatk"), (5, "kcatk"))
CURL = (
    g.PARTS["tail"],
    (11, *ROOT[:3], (3, "kcatk"), (2, "kcatk"), (1, "fcakk")),
    (11, *ROOT[:3], (4, "kcatk"), (4, "kcatk"), (3, "kcatk"), (2, "fcakk")),
    (11, *ROOT[:3], (4, "kcatk"), (4, "kcat"), (4, "kcat"), (4, "kcak"), (3, "fck")),
    (11, *ROOT, (5, "kcatk"), (4, "kccatk"), (3, "kcatk"), (2, "fcakk")),
    (11, *ROOT, (6, "kcatk"), (5, "kccatk"), (1, "fcccaatk"), (3, "ktkk")),
    (11, *ROOT, (6, "kcatk"), (1, "f...kccatk"), (1, "kcccaatk"), (2, "ktttkk")),
    (11, *ROOT, (1, "f....kcatk"), (1, "ck..kccatk"), (1, "kcccaatk"), (2, "ktttkk")),
    (11, *ROOT, (2, "f...kcatk"), (1, "kc..kccatk"), (2, "kccaatk"), (3, "kttkk")),
    (11, *ROOT[:4], (2, "f...kcatk"), (1, "kc...kcatk"),
     (1, "kck.kccatk"), (2, "kccaatk"), (3, "kttkk")),
    (11, *ROOT[:4], (3, "f..kcatk"), (2, "kc..kcatk"), (1, "kck.kccatk"),
     (2, "kccaatk"), (3, "kttkk")),
    # The tip meets its own shaft one row below the heel on beats 11 and 20.
    (11, *ROOT[:3], (6, "kcatk"), (3, "cf.kcatk"), (1, "cac..kcatk"),
     (1, "kck.kccatk"), (2, "kccaatk"), (3, "kttkk")),
)


GNAT = ((0, 14), (0, 15), (1, 16), (1, 16), (1, 15), (1, 14), (1, 14))


def lure(p, _body, t):
    j = round(35 * t)
    g.pose(p, lift=-int(4 <= j <= 23), glance=5 <= j <= 28,
           arm=g.BRACE if 4 <= j <= 28 else None, tail_cel=CURL[g.LURE_BENDS[j]])
    if 2 <= j <= 32:
        previous = g.LURE_BENDS[j - 1]
        if previous <= len(GNAT):
            x, y = GNAT[previous - 1]
            p.dot(x, y, g.INK)
            p.dot(x + 1, y, "#da8d3f")
            p.dot(x + j % 2, y - 1, "#c6f5d9")
            if j % 2:
                p.dot(x, y - 1, "#7ffaff")
        else:
            # Bank the wing in the three-pixel gap below the far foot.
            ink, amber, wing = g.INK, "#da8d3f", "#c6f5d9"
            turn = ((ink, amber, wing), (amber, wing, ink), (amber, ink, wing), (ink, wing, amber))
            colors = turn[2 * int(previous >= 10) + j % 2]
            # The folded wing can drift toward the tip at full curl.
            # Keep the spread wing clear of the heel on the other beat.
            drift = int(g.LURE_BENDS[j] == 11 and j % 2 == 0)
            for (x, y), c in zip(((0, 13), (1, 13), (0, 14)), colors):
                p.dot(x + drift, y, c)
            if j % 2:
                p.dot(2, 13, "#7ffaff")


WRIST = (8, (8, "kat"), (9, "ka"), (9, "ka"), (9, "ka"), (9, "kc"), (9, "ak"))
TUCK = (
    g.PARTS["tail"],
    (11, ROOT[0], (4, "kcat"), (3, "kcat"), (2, "kcat"), (1, "kck"), (1, "f")),
    (11, ROOT[0], (3, "kcat"), (2, "kcat"), (1, "kcat"), (1, "kck"), (1, "cf")),
    (11, ROOT[0], (3, "kcat"), (2, "kcat"), (1, "kcat"), (1, "kck"), (2, "kcf")),
)


def stalk(p, _body, t):
    j = round(35 * t)
    coil = g.hold(t, 0.05, 0.28, 0.39, 0.49)
    snap = g.hold(t, 0.39, 0.5, 0.58, 0.76)
    z = min(1, max(0, (t - 0.39) / 0.15))
    leap = 4 * z * (1 - z)
    swallow = g.hold(t, 0.67, 0.76, 0.82, 0.91)
    # Fold the near toes in to leave a clear diagonal from lip to prey.
    brace = g.hold(t, 0.08, 0.32, 0.60, 0.84)
    wrist = 12 <= j <= 23
    x, y = g.pose(p, y=-2 * leap + snap, reach=-2 * brace,
                  lift=-coil + snap + 2 * swallow + int(j == 23),
                  arm=WRIST if wrist else None, far=g.FOLDED if brace > 0.25 else None,
                  front=(-1, 0) if 6 <= j <= 24 and not wrist else (0, 0),
                  rear=(0, -1) if 3 <= j <= 23 else (0, 0), tail_cel=TUCK[round(2 * brace + coil)])
    if 3 <= j <= 21:
        if j < 17:
            u = 10 + round(3 * g.ease(t, 0.07, 0.4))
            v = 18 - j % 2 - round(5 * g.ease(t, 0.4, 0.5))
        else:
            # Catch one pixel inside the edge, clear of another gnat.
            u, v = ((13, 12), (13, 12), (13, 12), (13, 10), (x + 2, y + 1))[j - 17]
            p.line(g.LIP, (x + 3, y + 1), (u + 1, v))
            p.line(g.PINK, (x + 2, y + 1), (u, v))
        if j < 21:
            p.oval(u, v, 1, 1, "#ce4c2b", g.INK)
            p.dot(u + 1, v + 1 - j % 2, g.INK)
            p.dot(u, v - 1, g.EYE)
        p.dot(u, v, "#f48428")


def silver_catch(p, body, t):
    # The fish turns up under the jaw. It keeps its fork until the catch
    # has cleared the water, then disappears before the throat rises.
    j = round(35 * t)
    coil = marsh.hold(j, 2, 6, 9, 13)
    snap = marsh.hold(j, 11, 14, 16, 20)
    chin = marsh.hold(j, 16, 21, 24, 29)
    gape = marsh.hold(j, 9, 13, 14, 17)
    marsh.warden_rig(
        p, body, lift=2 * coil - 4 * snap + 4 * chin,
        y=-coil + 0.6 * snap, jaw=7 * gape, blink=16 <= j < 19,
    )
    if 3 <= j <= 11:
        x = 15 - j
        y = (18, 18, 18, 17, 17, 17, 18, 18, 17)[j - 3]
        p.oval(x, y, 3, 1, "#92ebff", "#10353e")
        p.dot(x - 1, y, marsh.INK)
        p.dot(x + 1, y - 1, marsh.GLINT)
        p.dot(x, y, "#d2fcff")
        p.dot(x + 1, y + 1, "#40adbd")
        p.line("#f4905b", (x + 3, y - 1), (x + 2, y), (x + 3, y + 1))
    if 7 <= j <= 15:
        wave = j - 6
        x = 8 + round(wave * 0.75)
        z = marsh.arch(wave / 9)
        p.dot(x, 18 - round(3 * z), marsh.WET)
        p.dot(x - 1, 18 - round(2 * z), marsh.GLINT)
    if 12 <= j <= 19:
        x, y = ((3, 16), (2, 15), (2, 15), (2, 15),
                (2, 15), (2, 14), (2, 12), (2, 9))[j - 12]
        if j <= 15:
            p.oval(x, y, 1, 2, "#8cdae6", "#0d404a")
            p.dot(x, y - 1, marsh.GLINT)
            p.dot(x, y + 1, "#61b3c9")
            p.dot(x - 1, y - 1, marsh.INK)
        if j <= 17:
            p.dot(x, y, "#e4fffb")
            p.dot(x + 1, y - 1, marsh.WET)
        p.line("#f4905b", (x - 1, y + 2), (x, y + 1), (x + 1, y + 2))
    if 21 < j < 32:
        swallow = (j - 21) / 11
        u, v = 4 + 4 * swallow, 13 - 2 * chin
        p.oval(u, v, 2, round(marsh.arch(swallow)), "#7a8851", marsh.INK)
        p.line("#b3b880", (u - 1, v), (u + 1, v))

"""Viper and sari-snake ambient cels. All coordinates are in the 16 x 24 cell.

East-bank animals have distinct anatomy and a different facing. Their rest
colors, mouths and contact rows come from the regional drawings. In each
performance the neck unrolls between a moving skull and a planted coil.
"""

from dataclasses import dataclass
from math import pi, sin

from PIL import Image

BEHAVIORS = {
    "Viper": [
        "Taste the breeze", "Bank patrol", "Thread the loop", "Chin on coil",
        "Reed sway", "Hook the tail", "Dust the jaw", "Look behind",
        "Belly wave", "High watch",
    ],
    "SariSnake": [
        "Stone bask", "Mantle the jaw", "Pit sweep", "Lift the far coil",
        "Under the chin", "Litter test", "Scale rub", "Slope watch",
        "Tighten the knot", "Long exhale",
    ],
}


def _curve(frame, *keys):
    for (a, start), (b, end) in zip(keys, keys[1:]):
        if frame <= a:
            return start
        if frame < b:
            u = (frame - a) / (b - a)
            return start + (end - start) * u * u * (3 - 2 * u)
    return keys[-1][1]


def _hold(f, a, b, c, d):
    return _curve(f, (a, 0), (b, 1), (c, 1), (d, 0))


@dataclass
class _Pose:
    x: float = 0              # Leftward for vipers, toward the nose for the sari.
    lift: float = 0
    bow: float = 0            # Lateral bend, independent of the skull.
    turn: float = 0           # Profile, three-quarter, front, return side, profile.
    pitch: float = 0
    jaw: float = 0
    taste: float = -1         # -1 keeps a regional resting tongue.
    flick: int = 0
    far: float = 0            # Height of the rear loop.
    wide: float = 0           # Pressure across the ground coil.
    tip: float = 0
    chest: float = 0
    under: bool = False
    sample_ground: bool = False
    rest_fork: bool = False
    roll: int = 0             # Viper only. Index of the moving belly fold.


def _viper(i, f, east):
    if i == 0:
        # Draw a little weight in, lift into a clear patch, sample twice.
        crouch = _hold(f, 1, 4, 5, 9)
        reach = _hold(f, 5, 13, 22, 33)
        follow = _hold(f, 12, 17, 19, 25)
        first = _hold(f, 10, 13, 15, 18)
        second = _hold(f, 18, 20, 21, 24)
        return _Pose(
            x=2*reach+follow-.7*crouch, lift=5*reach-crouch-.7*follow,
            bow=1.4*_hold(f, 4, 9, 11, 18)-1.1*_hold(f, 19, 23, 26, 32),
            pitch=_hold(f, 7, 10, 14, 19), far=crouch-_hold(f, 8, 14, 24, 31),
            taste=4*first+3*second if 3 <= f <= 31 else -1,
            flick=1 if f in (12, 13, 20) else -1, tip=1.5*_hold(f, 18, 22, 24, 30),
        )
    if i == 1:
        # The nose checks the near bank, crosses the front, then checks the far side.
        near = _hold(f, 1, 10, 13, 23)
        far = _hold(f, 14, 23, 26, 33)
        return _Pose(
            x=4*near-far, lift=-2*near+1.4*far,
            turn=1.8*(far if east else near), pitch=-near,
            bow=1.7*_hold(f, 5, 12, 16, 22)-1.3*far,
            wide=_hold(f, 2, 8, 11, 17)-_hold(f, 18, 24, 26, 32), tip=_hold(f, 15, 19, 28, 33),
            taste=0 if 3 <= f <= 30 else -1,
        )
    if i == 2:
        # The snout disappears beneath the front turn, then surfaces on the other side.
        dip = _hold(f, 6, 15, 20, 30)
        reach = _hold(f, 2, 10, 14, 23)
        release = _hold(f, 18, 23, 26, 32)
        return _Pose(
            x=(4 if east else 5)*reach+1.5*release,
            lift=1.2*_hold(f, 1, 4, 5, 8)-(7 if east else 6)*dip,
            turn=0 if east else _hold(f, 4, 10, 19, 26),
            pitch=-_hold(f, 6, 9, 23, 29), bow=1.6*dip-1.2*release,
            under=10 <= f <= 25, wide=2*dip, far=1.8*release,
            tip=2*_hold(f, 10, 14, 17, 24), taste=0 if 2 <= f <= 32 else -1,
        )
    if i == 3:
        # Open the loop before letting the chin rest on the scales.
        rest = _hold(f, 6, 14, 23, 31)
        prop = _hold(f, 2, 8, 21, 29)
        return _Pose(
            x=(2 if east else 1)*prop+_hold(f, 11, 15, 17, 23),
            lift=-(3 if east else 2)*rest-_hold(f, 14, 17, 22, 28),
            far=prop, wide=rest, pitch=-_hold(f, 5, 9, 11, 15),
            bow=-1.3*prop, chest=_hold(f, 20, 23, 25, 30),
            taste=0 if 4 <= f <= 32 else -1,
        )
    if i == 4:
        # Bend starts at the ribs. The skull follows a few pictures later.
        return _Pose(
            x=_curve(f, (1, 0), (10, 3), (20, -1), (28, 2), (34, 0)),
            lift=2.5*_hold(f, 3, 8, 26, 34)-_hold(f, 12, 16, 17, 23),
            bow=_curve(f, (1, 0), (6, -2.6), (15, 2.4), (24, -2.1), (32, 0)),
            far=_hold(f, 11, 14, 18, 21), tip=_hold(f, 5, 8, 11, 14),
            pitch=_hold(f, 17, 20, 21, 24),
            taste=0 if 6 <= f <= 29 else -1,
        )
    if i == 5:
        # Roll the taper out from under the near loop. Only the free tip folds.
        uncurl = _hold(f, 4, 15, 21, 31)
        return _Pose(
            tip=_curve(f, (2, 0), (7, 3), (13, 6), (17, 8),
                       (20, 7), (23, 8), (28, 3), (33, 0)),
            x=3*uncurl, lift=(1 if east else 2)*uncurl,
            bow=-1.8*uncurl, far=_hold(f, 3, 6, 12, 18),
            pitch=-_hold(f, 12, 16, 20, 26), wide=-uncurl,
            taste=0 if 3 <= f <= 30 else -1,
        )
    if i == 6:
        # Two scale-length scrubs across the same raised ridge.
        land = _hold(f, 2, 10, 25, 32)
        slide = _hold(f, 10, 13, 14, 18)+_hold(f, 18, 21, 23, 27)
        return _Pose(
            x=(3.5 if east else 4)*land-2.7*slide,
            lift=-(4 if east else 3)*land+slide,
            pitch=-land, turn=0 if east else 1.2*land,
            bow=1.3*land-2*slide, far=land-slide, wide=slide,
            taste=0 if 2 <= f <= 31 else -1,
        )
    if i == 7:
        # Show both eyes on the way round. Hold the second profile.
        pivot = _hold(f, 5, 14, 22, 31)
        up = _hold(f, 1, 7, 24, 34)
        return _Pose(
            x=(2 if east else 5)*pivot, lift=3*up-2*pivot,
            bow=-1.8*_hold(f, 7, 13, 25, 30), turn=4*pivot,
            pitch=-_hold(f, 15, 18, 21, 25), far=up-pivot,
            tip=2*_hold(f, 17, 21, 25, 31), taste=0 if 3 <= f <= 33 else -1,
        )
    if i == 8:
        # Pass the lifted outer turn along the belly before the taper unfolds.
        # Keep the resting fork tucked away until the tail has settled.
        return _Pose(
            far=2.9*_hold(f, 1, 8, 9, 17),
            wide=2*_hold(f, 6, 13, 15, 21)-_hold(f, 18, 22, 24, 29),
            tip=3.3*_hold(f, 19, 24, 25, 31),
            bow=-1.5*_hold(f, 3, 9, 12, 18), chest=_hold(f, 2, 5, 8, 13),
            taste=0 if 2 <= f <= 32 else -1,
            roll=f-8 if 9 <= f <= 24 else 0,
        )
    # High watch. Leave the mouth closed and stretch to full height.
    rise = _hold(f, 4, 16, 22, 35)
    inhale = _hold(f, 10, 15, 18, 24)
    return _Pose(
        x=rise+_hold(f, 17, 22, 25, 30),
        lift=(5 if east else 8)*rise-_hold(f, 1, 3, 4, 7),
        bow=-1.5*_hold(f, 3, 9, 10, 16)+1.2*_hold(f, 22, 26, 27, 31),
        pitch=_hold(f, 5, 10, 19, 24), chest=1.7*inhale,
        wide=-1.8*rise, far=-rise, tip=_hold(f, 23, 27, 29, 33),
        taste=0 if 2 <= f <= 31 else -1,
    )


def _sari(i, f, field):
    if i == 0:
        # Flatten from the belly out. The chin lands after the weight spreads.
        settle = _hold(f, 7, 16, 24, 32)
        belly = _hold(f, 1, 11, 25, 34)
        breathe = _hold(f, 13, 17, 19, 25)
        return _Pose(
            x=(belly if field else .3*belly)-1.3*_hold(f, 2, 6, 8, 12),
            lift=1.3*_hold(f, 2, 5, 6, 11)-(3 if field else 1)*settle-breathe,
            pitch=-_hold(f, 7, 11, 13, 17), bow=1.2*belly,
            wide=2*belly, far=-settle, chest=belly+breathe,
            tip=-1.8*_hold(f, 5, 13, 21, 30), rest_fork=f <= 6 or f >= 30 or (not field and 16 <= f <= 22),
            taste=0 if 2 <= f <= 32 else -1,
        )
    if i == 1:
        # Ease the cheeks apart and hinge the lower jaw, keeping the neck back.
        open_up = _hold(f, 7, 15, 20, 26)
        head = _hold(f, 2, 10, 22, 33)
        return _Pose(
            x=-2*head, lift=2*head+open_up, jaw=2*open_up,
            pitch=head, chest=1.8*_hold(f, 4, 10, 17, 24), bow=-head,
            wide=-_hold(f, 9, 14, 23, 32), far=_hold(f, 20, 24, 26, 32),
            taste=0 if 2 <= f <= 32 else -1,
        )
    if i == 2:
        # A shallow search, holding the pits level as the eye pair comes around.
        near = _hold(f, 3, 11, 16, 25)
        over = _hold(f, 15, 23, 26, 32)
        return _Pose(
            x=-3.2*near+over, lift=near-1.5*over,
            turn=2.4*near, pitch=-over, bow=-1.6*near+1.3*over,
            far=_hold(f, 4, 10, 12, 18), wide=-over,
            taste=0 if 3 <= f <= 31 else -1,
        )
    if i == 3:
        # An arch rises behind the shoulder before the rear coil settles.
        arch = _hold(f, 3, 14, 19, 31)
        brace = _hold(f, 1, 9, 22, 34)
        return _Pose(
            far=4*arch, wide=-brace, x=-brace-.7*arch, lift=brace+1.8*arch,
            bow=-1.4*brace, tip=-1.7*_hold(f, 7, 14, 18, 28),
            pitch=-_hold(f, 15, 20, 23, 28), taste=0 if 5 <= f <= 28 else -1,
        )
    if i == 4:
        # A single deliberate tail tuck. The jaw makes space, then covers the tip.
        tuck = _hold(f, 3, 16, 21, 33)
        head = _hold(f, 6, 12, 15, 21)
        return _Pose(
            tip=7*tuck, x=-2*tuck, lift=2*head-_hold(f, 17, 21, 23, 29),
            pitch=-tuck, chest=head, wide=-tuck, bow=-1.4*head,
            taste=0 if 4 <= f <= 31 else -1,
        )
    if i == 5:
        # One downstroke over the litter. Keep the fork rooted at the lower lip.
        reach = _hold(f, 4, 14, 21, 31)
        test = _hold(f, 12, 16, 19, 24)
        brace = _hold(f, 1, 5, 7, 12)
        slip = _hold(f, 18, 22, 25, 33)
        return _Pose(
            x=-2*reach+test, lift=brace-3*reach-test, pitch=-reach, sample_ground=True,
            bow=1.2*reach-1.3*brace, turn=1.3*reach,
            wide=reach-slip, far=brace-reach, tip=-1.6*slip,
            taste=3*test if 2 <= f <= 32 else -1, flick=-1,
        )
    if i == 6:
        # Cheek slides down the high coil, compressing it on each pass.
        turn = _hold(f, 3, 11, 24, 33)
        rub = _hold(f, 10, 14, 15, 19)+_hold(f, 18, 22, 23, 28)
        # The stone snake needs a longer cheek stroke to survive the dust.
        # Keep the existing spacing on the striped figure.
        x = -2.7*turn+1.7*rub if field else -3.1*turn+2.4*rub
        lift = 1.4*turn-2.4*rub if field else 2.1*turn-3.1*rub
        return _Pose(
            x=x, lift=lift, turn=turn,
            far=2.1*turn-rub if field else 1.4*turn-0.6*rub,
            pitch=-turn, bow=-1.6*turn+rub,
            wide=-1.4*rub, chest=rub, taste=0 if 4 <= f <= 31 else -1,
        )
    if i == 7:
        # Brace, unstack slowly, then look downhill. No forward lunge.
        rise = _hold(f, 3, 15, 24, 34)
        look = _hold(f, 12, 18, 22, 28)
        return _Pose(
            x=-rise-look, lift=5*rise-look, bow=-1.5*rise,
            turn=2*look, pitch=_hold(f, 4, 10, 12, 16),
            far=-rise, wide=-rise, chest=rise-look,
            tip=-_hold(f, 2, 6, 20, 28), taste=0 if 3 <= f <= 30 else -1,
        )
    if i == 8:
        # Tail slides under the weighted roll and the outside turn closes over it.
        catch = _hold(f, 2, 10, 23, 33)
        draw = _hold(f, 6, 15, 22, 31)
        knot = _hold(f, 11, 19, 23, 28)
        return _Pose(
            tip=-3*catch, wide=-2*draw, far=draw+knot,
            x=-2*knot, lift=1.5*draw-knot, bow=-1.8*draw,
            chest=knot, pitch=-knot, taste=0 if 2 <= f <= 32 else -1,
        )
    # A slow breath. Volume passes from the throat to the supporting coil.
    throat = _hold(f, 1, 9, 12, 21)
    ribs = _hold(f, 6, 14, 17, 25)
    roll = _hold(f, 14, 21, 24, 32)
    return _Pose(
        chest=2*throat, lift=2*throat-roll, bow=1.2*ribs, far=ribs,
        wide=2*roll, x=-throat, pitch=throat,
        tip=-1.5*_hold(f, 19, 24, 27, 34), taste=0 if 4 <= f <= 28 else -1,
    )


class _Cell:
    def __init__(self, inks):
        self.im = Image.new("RGBA", (16, 24))
        self.inks = inks

    def paint(self, x, y, *rows):
        for v, row in enumerate(rows, y):
            for u, c in enumerate(row, x):
                if c != ".":
                    assert 0 <= u < 16 and 0 <= v < 24, (u, v, x, y, row)
                    self.im.putpixel((u, v), self.inks[c])

    def cel(self, runs):
        for x, y, *rows in runs:
            self.paint(x, y, *rows)


def _pigments(**colors):
    return {k: (*bytes.fromhex(code), 255) for k, code in colors.items()}


def _ribs(cell, top, anchor, runs, dx, bow, chest=0, right=False):
    """Roll the ventral plates out from the collar. Keep the last rib planted."""
    span = anchor - top
    if span < 0:
        return
    last = None
    for y in range(top, anchor + 1):
        u = (y - top) / max(1, span)
        width = sin(pi*u)
        offset = round(dx*(1-u) + bow*width)
        x, row = runs[round((len(runs)-1)*u)]
        n = round(chest*width)
        if n:
            row = row[:2] + row[2]*n + row[2:]
            if not right:
                x -= n
        x = min(max(0, x+offset), 15-len(row))
        if last is not None:
            # At a deep bend the bearing can sweep several pixels in one row.
            # Overlap the ventral plates so the throat remains continuous.
            step = max(1, len(row)-2)
            while abs(last - x) > step:
                last += step if x > last else -step
                cell.paint(min(last, 15-len(row)), y, row)
        cell.paint(x, y, row)
        last = x


def _fork(cell, x, y, length, side, rise, tip="r"):
    # The root touches the snout, the two points open only at full extension.
    for s in range(length):
        h = round(rise*min(1, s / max(1, length-2)))
        if s == length-1 and length >= 3:
            cell.paint(x + side*s, y+h-1, tip, ".", tip)
        else:
            cell.paint(x + side*s, y+h, "r")


# North Works. Catch light on the turns, leaving the lower coil unlit.
_GRASS = _pigments(b="18212d", c="2d553a", d="bed065", e="fff09b", f="e8d483",
                   g="689947", r="e05446")

_GRASS_HEAD = (
    (".ddd", "dggcc", "cccec", "gffcb"),
    (".ddd", "dggcc", "ceceb", ".ffcb"),
    (".ddd", "ggccg", "ecbce", ".cfc."),
    (".ddd", "ccggd", "becec", "bcff."),
    (".ddd", "ccggd", "ceccc", "bcffg"),
)
_GRASS_NEAR = (
    ((3, 19, "cg", "cd", "bb"), (5, 21, "bcccc"), (5, 22, "cccccc")),
    ((3, 19, "cg", "cd", "bbb"), (5, 22, "cccccc")),
    ((2, 19, "cg", "cgd", ".bb"), (4, 22, "ccccccc")),
    ((1, 19, "cgg", "cgd", ".bbc"), (3, 22, "cccccccc")),
    ((1, 19, "cg", "cd", "cbbcc"), (2, 22, "ccccccccc")),
)
_GRASS_FAR = (
    ((7, 17, "gcc"), (3, 18, "ggdggcc")),
    ((3, 17, "ggdggcc"), (2, 18, "ccccccc")),
    ((4, 16, "gdgg"), (3, 17, "gccbccc"), (2, 18, "ccb..cc")),
    ((4, 15, "ddc"), (3, 16, "dccbc"), (2, 17, "cc..bccc", "cc...cc")),
    ((4, 14, "ddc"), (3, 15, "dccbc"), (3, 16, "cb..cc"),
     (2, 17, "cc...ccc", "cc...cc")),
)
_GRASS_TIP = (
    ((10, 19, "dgc", "cgc", "cbc"),),
    ((10, 19, ".dc", "cgc", "ccb"),),
    ((10, 18, ".dc", "cgc", "cc", "cc"),),
    ((10, 17, "..d", ".cc", "ccb", "cc", "cc"),),
    ((10, 16, "...d", "..cc", ".cc", "ccb", "cc", "cc"),),
    ((10, 15, "....d", "...cc", "..cc", ".cc", ".cb", ".cc", "cc"),),
    ((10, 14, "....d", "....c", "...cc", "..cc", ".cc", ".cb", ".cc", "cc"),),
    ((10, 14, "...d", "....c", "....c", "...cc", "..cc", ".ccb", ".cc", "cc"),),
    ((10, 14, "..dc", ".c..c", "....c", "...cc", "..cc", ".ccb", ".cc", "cc"),),
)

# Belly wave. Expose the pale underside as the raised left turn rolls
# down the front of the belly and around the tail root, frames 9–24.
_GRASS_ROLL = (
    (3, 16, "dc"), (2, 17, "dc"), (2, 18, "dc"), (1, 19, "dc"),
    (1, 20, "ddc", "cbb"), (2, 20, ".dc", "dcc"), (3, 20, ".dc", "dcb"),
    (4, 20, ".dc", "dcb"), (5, 20, ".dc", "dcb"), (6, 20, ".dc", "dcb"),
    (7, 20, ".dc", "dcb"), (8, 20, ".dc", "dcb"), (9, 20, ".dc", "dcb"),
    (10, 19, "dc", "dc"), (11, 18, "dc"), (12, 17, "d"),
)
_EAST_ROLL = (
    (3, 14, "hl", "lg"), (3, 15, "hl", "lg"), (3, 16, "hl", "lg"),
    (1, 17, "#hl", "lhg"), (1, 18, "lhl", "ghg"),
    (2, 18, "glhg", "ghhg", "#ss#"), (3, 18, "glhg", "gohhg", "sgsl", ".##"),
    (4, 18, "glhg", "gohhg", "sgsl", ".##"), (5, 18, "glhg", "gohhg", "sgsl"),
    (6, 18, "glhg", "gohhg", "sgsl"), (7, 18, "glhg", "gohhg", "sgsl"),
    (8, 18, "gglg", "gohh", "ssgl"), (9, 18, "gglg", "sgoh", "ssgh"),
    (11, 19, "ggl", "goh"), (13, 19, "gh", "lh"), (14, 18, "lh", "gg"),
)


def _north(p):
    cell = _Cell(_GRASS)
    x, y = 9 - round(p.x), 11 - round(p.lift)
    turn, pitch = round(p.turn), round(p.pitch)
    cell.cel(_GRASS_FAR[1 + round(p.far)])
    cell.cel(_GRASS_TIP[round(p.tip)])
    if p.under:
        # Roll the arch back over the crown. The snout comes through in
        # front of this turn and behind the lower, foreground edge.
        cell.paint(5, max(13, min(y, 15)-1), ".dddc", "dcccbc", "cb..bc", "cb..bc", "...cc")
    else:
        cell.cel(_GRASS_NEAR[2 + round(p.wide)])
    if p.roll:
        cell.paint(*_GRASS_ROLL[p.roll - 1])
    # The head turns about its hinge. Back views carry the throat under the
    # opposite cheek. The root does not follow the crown across the ground.
    hinge = x - 1 + turn
    root = 8
    if y+3 > 17:
        for v in range(17, y+4):
            u = round(root + (hinge-root)*(v-17)/(y+3-17))
            cell.paint(u, v, "dc")
    else:
        span = 17-y-3
        last = hinge
        for v in range(y+3, 18):
            q = (v-y-3) / max(1, span)
            u = round(hinge + (root-hinge)*q + p.bow*sin(pi*q))
            if abs(u-last) > 1:
                cell.paint(min(u, last), v, "c"*(abs(u-last)+1))
            cell.paint(u, v, ("cc" if v == 17 else "dc") + "b"*round(p.chest*sin(pi*q)))
            last = u
    head = _GRASS_HEAD[turn]
    if turn in (0, 4) and pitch:
        head = ((".dddc", "dgcec", "cgffc", "cccb.") if pitch > 0
                else ("ddd..", "dggc.", "cccec", "cgffc", "...cb"))
        if turn == 4:
            head = tuple(row.ljust(5, ".")[::-1] for row in head)
    cell.paint(x, y, *head)
    if p.under:
        cell.cel(_GRASS_NEAR[2 + round(p.wide)])
    if round(p.taste) > 0:
        _fork(cell, x+5, y + (2 if pitch else 3), round(p.taste), 1, -p.flick)
    return cell.im


# East bank. Read the endpoint pigments from the supplied Peat Works body.
# The four shadow rows stay planted under the lowest loop throughout.
_EAST_HEAD = (
    ("...#####.", ".##mmmgl#", "#wgl#hgg#", "#hh#ggsl#", ".##ccsl#."),
    ("..#####..", ".#mlmmgl#", "#gh#ghgg#", "#wglggsl#", ".#hhcsl#.", "..###..."),
    ("..#####..", ".#lmmml#.", "#gh#g#hg#", "#sggwggs#", ".#chhhc#.", "..#####.."),
    ("..#####..", "#lgmmlm#.", "#gghg#hg#", "#lsgglgw#", ".#lschh#.", "....###.."),
    (".#####...", "#lgmmm##.", "#ggh#lgw#", "#lsgg#hh#", ".#lscc##."),
)
_EAST_RIBS = (
    (9, "#hlg#"), (9, "#hlg#"), (9, "#oggs#"), (10, "#hhl#"),
    (11, "#og#"), (10, "#glg#"), (10, "#mls#"),
)
_EAST_FAR = (
    ((4, 15, "#####"), (3, 16, "#lhogh#"), (2, 17, "#ggssggs#")),
    ((4, 14, "#####"), (3, 15, "#glhog#"), (2, 16, "#mhgshgg#", "#ls###ss#")),
    ((4, 13, "#####"), (3, 14, "#glhog#"), (2, 15, "#mhgshgg#", "#ls###gs#", "#gs#..#s#")),
    ((4, 12, "#####"), (3, 13, "#glhog#"), (2, 14, "#mhgshgg#", "#ls###gs#", "#gs#..#s#", "#ls#..#g#")),
    ((4, 11, "####"), (3, 12, "#glho#"), (2, 13, "#mhgshg#", "#ls###gs#", "#gs#..#s#", "#lg#..#g#", "#ls#..#g#")),
)
_EAST_NEAR = (
    ((3, 18, "#lggohgmhs#", "#sggoohgs#"), (4, 20, "##ssss##")),
    ((2, 18, "#glgohggmhs#", "#sggoohggs#"), (3, 20, "##sssss##")),
    ((1, 18, "#glggohggmhs#", "#ssggoohggs#"), (2, 20, "###sssss##")),
    ((0, 18, "#glggohgggmhs#", "#ssggoohgggs#"), (1, 20, "###ssssss##")),
    ((0, 18, "#lgggoohggmhs#", "#ssggooohggs#", ".##sssssss##"),),
)
_EAST_TIP = (
    ((14, 19, "#m"), (12, 20, "glg#", "s##")),
    ((15, 18, "m"), (14, 19, "#l"), (12, 20, "glg#", "s##")),
    ((15, 17, "m"), (14, 18, "#l", "lg"), (12, 20, "gls#", "s##")),
    ((15, 16, "m"), (14, 17, "#l", "lg", "gs"), (12, 20, "gls#", "s##")),
    ((15, 15, "m"), (14, 16, "#l", "lg", "gg", "gs"), (12, 20, "gls#", "s##")),
    ((15, 14, "m"), (14, 15, "#l", "lg", "gg", "og", "gs"), (12, 20, "gls#", "s##")),
    ((15, 13, "m"), (14, 14, "#l", "lg", "gg", "og", "hg", "gs"), (12, 20, "gls#", "s##")),
    ((14, 12, "m", ".l", ".l", "lg", "gg", "og", "hg", "gs"), (12, 20, "gls#", "s##")),
    ((13, 12, "ml", "..l", "..l", ".lg", ".gg", ".og", ".hg", ".gs"), (12, 20, "gls#", "s##")),
)


def _east(p, body):
    entries = {
        "#": (9, 6), "w": (7, 8), "h": (11, 8), "o": (10, 13),
        "m": (9, 7), "l": (13, 7), "g": (12, 7), "s": (12, 9),
        "c": (9, 10), "r": (6, 11),
    }
    cell = _Cell({k: body.getpixel(xy) for k, xy in entries.items()})
    for y, (x, w, opacity) in enumerate(((3, 10, 82), (1, 14, 148), (2, 12, 194), (4, 10, 125)), 20):
        cell.im.paste((*cell.inks["#"][:3], opacity), (x, y, x+w, y+1))
    x, y = 6 - round(p.x), 6 - round(p.lift)
    turn, pitch = round(p.turn), round(p.pitch)
    cell.paint(5, 21, "##ggohg", "..######")
    cell.cel(_EAST_TIP[round(p.tip)])
    cell.cel(_EAST_FAR[1 + round(p.far)])
    if p.under:
        # Expose the far arch when the head tucks. This keeps the animal's
        # mass on screen while the snout passes under the front loop.
        cell.paint(7, 11, "..####", ".#mlgl#", "#ohgghg#",
                   "#gs##og#", "#s#.#hl#", "....#lg#", "....#gs#")
    else:
        cell.cel(_EAST_NEAR[2 + round(p.wide)])
    if p.roll:
        cell.paint(*_EAST_ROLL[p.roll - 1])
    ribs = _EAST_RIBS
    if p.tip >= 3.5:
        # Make room to see daylight on either side of the raised tail.
        ribs = tuple((u - 2, row) for u, row in ribs)
    _ribs(cell, y+5, 17, ribs, x-6-round(turn*.55), p.bow, p.chest)
    head = _EAST_HEAD[turn]
    if turn in (0, 4) and pitch:
        head = ((".#####...", "#wmmlgg#.", "#hg#hggg#", ".#hcgssl#", "..##csl#.") if pitch > 0
                else ("....####.", "..##mmlg#", ".#lg#hgg#", "#wglggsl#", "#hh#csl#.", ".##....."))
        if turn == 4:
            head = tuple(row.ljust(9, ".")[::-1] for row in head)
    cell.paint(x, y, *head)
    if p.under:
        cell.cel(_EAST_NEAR[2 + round(p.wide)])
    if p.taste < 0:
        cell.paint(x-1, y+5, ".r", "r.r")
    elif round(p.taste):
        _fork(cell, x, y+(2 if pitch else 3), round(p.taste), -1, -p.flick)
    return cell.im


# Sari from the tepui. The chipped cap sits over a red pit, with a line of
# lighter stone under the jaw. The front roll ends in a low, dull taper.
_STONE = _pigments(
    k="101323", t="322439", b="594046", a="836055", c="ad7462",
    o="db9163", h="f5c58d", w="fff1bf", r="ff5344", m="752e35", f="ff936b",
)
_STONE_HEAD = (
    (".....kkkkk", "...kkwhcc", "..kakrktb", ".kckhrktcck", "kohkbbcoak", ".kwwhhckk", "..kkkkk"),
    ("....kkkkkk", "..kkwhcccak", ".kakrkbbcck", "kckhrktbkrk", "kohkbbkohk", ".kwhhhack", "..kkkkk"),
    ("...kkkkk", ".kkwhccaakk", "kacbkakbcak", "khrkccckrhk", ".krbakatrk", "..khkbkhk", "...khhhk", "....kkk"),
)
_STONE_LOW = (
    (".....kkkkk", "...kkwhcc", "..kakrktb", ".kckhrktock", ".khkbbbokk", "kowhhcckk", ".kkkkk"),
    ("....kkkkkk", "..kkwhcccak", ".kakrkbbcck", ".kkhrktbkrk", ".kohbbkohk", ".kwhhhakk", "..kkkk"),
)
_STONE_LIFT = (
    ("....kkkkk", "..kkwhcca", ".khckrkbcck", "koakhrktcok", "khhhbboakk", ".kkkkkk"),
    ("....kkkkk", "..kkwhcca", ".khckrkbcck", "koakhrktcok", "khhhbboakk", ".kmmmtk", ".kwhhck", "..kkkk"),
    ("....kkkkk", "..kkwhcca", ".khckrkbcck", "koakhrktcok", "khhhbboakk", ".kttmtk", "..kmmck", "..kwhhck", "...kkkk"),
)
_STONE_RIBS = ((11, "khbk"), (11, "khbk"), (10, "khobk"), (9, "kotbak"))
_STONE_FAR = (
    # Recess the supporting coil to keep daylight under the snout.
    ((5, 18, "kkhcatctbk"),),
    ((2, 18, "kkkkkkcatctbk"),),
    ((4, 16, "kkkkk"), (3, 17, "khocack"), (2, 18, "kaaabbactctbk")),
    ((4, 15, "kkkkk"), (3, 16, "khocack"), (2, 17, "kaababck", "katkkkactctbk")),
    ((4, 14, "kkkkk"), (3, 15, "khocack"), (2, 16, "kaababck", "katkkkabk", "kbbk..kactctk")),
    ((4, 13, "kkkkk"), (3, 14, "khocack"), (2, 15, "kaababck", "katkkkabk", "kbbk..kack", "kbak..kactctk")),
)
_STONE_NEAR = (
    ((4, 19, "kcbbtbctak", "khooccaak", "abaabbtk"), (4, 22, "kkkkkkkk")),
    ((2, 19, "kacbbtbtcatk", "kkohoccaaabk"), (4, 21, "aabbttabk"), (3, 22, "kkkkkkkkk")),
    ((1, 19, "kacbbktbtcatk", "kkkococcaaabk"), (4, 21, "aabbttabk"), (2, 22, "kkkkkkkkkk")),
    ((2, 19, "kabbktbtcatbk", "kkoccocaabbbk"), (4, 21, "aabbttaabk"), (2, 22, "kkkkkkkkkkk")),
    ((4, 19, "kbktbtcatbbk", "koccooccabk"), (4, 21, "ababbttaabk"), (2, 22, "kkkkkkkkkkkk")),
)
_STONE_TIP = (
    (),
    ((3, 21, "k"),),
    ((2, 21, "kb"),),
    ((0, 21, "kacb"),),
    ((0, 20, "ak", ".kcb"),),
    ((0, 19, "a", "ck", ".kcb"),),
    ((0, 18, "a", "ck", "bak", ".kcb"),),
    ((0, 17, ".a", "ck", "bak", "bak", ".kcb"),),
    ((0, 16, "..c", ".ca", "bk", "bak", "bak", ".kcb"),),
    ((0, 15, "...c", "..ca", ".ck", "bak", "bak", "bak", ".kcb"),),
    ((0, 15, "..cco", ".ck", "bak", "bak", "bak", "bak", ".kcb"),),
)


def _stone(p, frame=0, bask=False):
    # The heavy head hangs over a dished throat. Unfold from the
    # high standing profile, then let the gesture carry the weight.
    approach = 1 - _hold(frame, 2, 9, 26, 33)
    p.lift += 1 + approach if bask else 2 * approach
    p.bow -= 2.2 * approach

    cell = _Cell(_STONE)
    x, y = 1 - round(p.x), 9 - round(p.lift)
    turn, pitch = round(p.turn), round(p.pitch)
    tucked = p.tip < -2.5 and p.wide < -1.5
    if tucked:
        cell.paint(3, 16, "..kkkkk", ".khochakk", "kacbbacbck")
    else:
        cell.cel(_STONE_FAR[1 + round(p.far)])
    # The upper arc stays over the back as the jaw drops onto the near loop.
    drift = round(-.35*p.x)
    if y <= 10:
        cell.paint(9+drift, y, ".kk", ".ack", "caoak", ".ckabk", "...kbk")
        _ribs(cell, y+5, 17, _STONE_RIBS, drift, p.bow, p.chest)
    elif y == 11:
        cell.paint(8, 11, ".kkkk", ".acack", "ccbaabk", ".taacbk", "..khobk", "..khcak", ".kotbak")
    elif y == 12:
        cell.paint(7, 12, "..kkkk", ".kcoack", "acbaaabk", ".ktbcabk", "..khhobk", ".kootbak")
    else:
        # Compressed arch. Run the shoulder horizontally behind the head,
        # then let the near side cover it. A loose vertical tip reads as a tail.
        cell.paint(6, 13, "..kkkkk", ".kcoacck", ".aabbabck", "..bcttcbk", "..khhoabk")
    if p.sample_ground and y >= 11:
        cell.paint(3, 18, "kkhccaatctbk")
    if tucked:
        cell.paint(3, 19, "kacbkbtactk", ".kohoccabk", ".kaabbttk", ".kkkkkkkk")
    else:
        cell.cel(_STONE_NEAR[2 + round(p.wide)])
        cell.cel(_STONE_TIP[3 + round(p.tip)])
    head = _STONE_HEAD[turn]
    if pitch < 0 and turn <= 1:
        head = _STONE_LOW[turn]
    elif pitch > 0 and not turn:
        head = _STONE_LIFT[round(p.jaw)]
    cell.paint(x, y, *head)
    # The fork leaves the dark lip as the head rises, then retracts
    # before the chin settles on the near turn.
    if (p.taste < 0 or p.rest_fork) and turn == 0 and pitch == 0 and x >= 1 and y <= 10:
        cell.paint(x-1, y+4, "f", ".rr", "f")
    if round(p.taste) > 0:
        _fork(cell, x, y+5, round(p.taste), -1, 1, "f")
    return cell.im


# PeatWorksFigures.Bands. This drawing faces the other way and has its own
# vermilion, gold and plum ink set. The two regional light pages use the same
# drawing, without the Adder's extra ground shadow.
_BANDS = _pigments(
    k="10111d", t="221829", b="55302a", e="95522d", g="d78a30",
    y="ffca48", f="ffedac", o="f05d2f", r="b22f2c", d="702038",
)
_BANDS_HEAD = (
    ("..kkkk", ".kooyrk", "krgrfokk", "kbobtttk", "kerfffk", "kggkk"),
    ("..kkkk", ".kooyrk", "krgrfokk", "ktobttok", "kerrfffk", ".kggkk"),
    ("..kkkk", ".kyooork", "kftggtfk", "kttgottk", ".kofbok", "..kggk"),
)
_BANDS_LOW = (
    ("..kkkk", ".kooyrk", "krgrfokk", "kbobtttk", "kgerook", ".kkfffk", "...kkk"),
    ("..kkkk", ".kooyrk", "krgrfokk", "ktobttok", ".keroook", "..kfffk", "...kkk"),
)
_BANDS_LIFT = (
    ("..kkkk", ".kooyrkk", "krgrfotk", "kbobttfk", "kerfffk", "kggkk"),
    ("..kkkk", ".kooyrkk", "krgrfotk", "kbobttfk", "kerffkk", "kggdddk", ".kkffk"),
    ("..kkkk", ".kooyrkk", "krgrfotk", "kbobttfk", "kerffkk", "kggdddk", ".kboook", "..kffk"),
)
_BANDS_RIBS = ((5, "kfoek"), (5, "kffbk"), (5, "krok"), (5, "borb"))
_BANDS_FAR = (
    ((2, 18, "kgrkffkrrokk"),),
    ((2, 17, "kkk....kkk"), (1, 18, "kogrkffkrrokk")),
    ((2, 16, "kkkk"), (1, 17, "kogrk...kkk", "krrbkffkrrokk")),
    ((2, 15, "kkkk"), (1, 16, "koyrrk", "krrbk...kkk", "kgbbkffkrrokk")),
    ((2, 14, "kkkk"), (1, 15, "koyrrk", "krrbok", "kgbbk...kkk", "krokkffkrrokk")),
    ((2, 13, "kkkk"), (1, 14, "koyrrk", "krrbok", "kgbbkk", "krokk...kkk", "krrbkffkrrokk")),
)
_BANDS_NEAR = (
    ((2, 19, "krfokbrbgfk", "kgoorgfrrbk", ".kberrrbek", "..kkkkkk"),),
    ((1, 19, "krrfokbrbgfyk", "kgooorgfrrbk", ".kkberrrbek", "..kkkkkk"),),
    ((0, 19, "krrfokbrbgfyook", "kbgfooorgfrrbok", ".kkberrrbekkebk", "...kkkkkk...kk"),),
    ((0, 19, "krrfokbrbgfyrook", "kbgfooorgfrrrbok", ".kkberrrbekkkebk", "..kkkkkkkk...kk"),),
    ((0, 19, "kgrrrfobrrgfyook", "krbgooorgffrrbok", ".kkberrrbbeekkbk", "..kkkkkkkk...kk"),),
)
_BANDS_TIP = (
    (),
    ((12, 19, "rk", "bk", "k"),),
    ((12, 19, "rok", "bok", "kk"),),
    (),
    ((12, 19, "oyk", "rbk", "ebk", "kk"),),
    ((12, 18, "..o", "oyk", "rbk", "ebk", "kk"),),
    ((12, 17, "...o", "..ek", "oyk", "rbk", "ebk", "kk"),),
    ((12, 16, "...o", "...g", "..ek", "oyk", "rbk", "ebk", "kk"),),
    ((12, 15, "...o", "...g", "..rk", "..ek", "oyk", "rbk", "ebk", "kk"),),
    ((12, 14, ".og", "...g", "...r", "..bk", "..ek", "oyk", "rbk", "ebk", "kk"),),
    ((11, 14, "ogrr", "...rg", "....r", "...bk", "...ek", ".oyk", ".rbk", ".ebk", ".kk"),),
)


def _bands(p):
    cell = _Cell(_BANDS)
    x, y = 6 + round(p.x), 8 - round(p.lift)
    if p.sample_ground:
        y = min(11, y)
        x += round(-p.lift/4)
    turn, pitch = round(p.turn), round(p.pitch)
    cell.cel(_BANDS_FAR[1+round(p.far)])
    _ribs(cell, y+6, 17, _BANDS_RIBS, x-6+turn, -p.bow, p.chest, right=True)
    cell.cel(_BANDS_NEAR[2+round(p.wide)])
    cell.cel(_BANDS_TIP[3+round(p.tip)])
    head = _BANDS_HEAD[turn]
    if pitch < 0 and turn <= 1:
        head = _BANDS_LOW[turn]
    elif pitch > 0 and not turn:
        head = _BANDS_LIFT[round(p.jaw)]
    cell.paint(x, y, *head)
    if p.taste < 0:
        cell.paint(x+7, y+4, "rr", ".r")
    elif round(p.taste):
        _fork(cell, x+7, y+5, round(p.taste), 1, 1)
    return cell.im


def sari_body():
    return _stone(_Pose())


def bands_body():
    return _bands(_Pose())


def draw(species, i, t, body):
    result = Image.new("RGBA", (32, 32))
    frame = round(35*t)
    if frame in (0, 35):
        cell = body
    elif species == "Viper":
        east = body.getpixel((9, 6))[3] == 255
        pose = _viper(i, frame, east)
        cell = _east(pose, body) if east else _north(pose)
    elif species == "SariSnake":
        field = body.getpixel((6, 10)) == _BANDS["k"]
        pose = _sari(i, frame, field)
        cell = _bands(pose) if field else _stone(pose, frame, i == 0)
    else:
        raise ValueError(species)
    result.paste(cell, (8, 4))
    return result

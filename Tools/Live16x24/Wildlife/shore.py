"""Piebald magpie and two reedfrog bodies. Each pose fits one 16×24 cell.

The bill, corvid's two toe roots and frog wrists are working landmarks.
Both frog palettes are sampled from the actual body. The Sodden cast shadow stays put.
"""
from PIL import Image, ImageDraw


BEHAVIORS = {
    "Magpie": [
        "Silt probe", "One-eyed appraisal", "Look behind", "Quill comb",
        "Tail fan", "Rain mantle", "Rattle call", "Cheek scratch",
        "Mud rake", "Roost tuck",
    ],
    "Reedfrog": [
        "Oil rub", "Peat press", "Reed lookout", "Slow gulp", "Face wash",
        "Hind web stretch", "Midge flick", "Side listen", "Knee drum",
        "Split blink",
    ],
}


def key(f, *poses):
    """Native pixel inbetweens. Repeated values mark deliberate holds."""
    a, p = poses[0]
    if f <= a:
        return p
    for b, q in poses[1:]:
        if f <= b:
            return round(p + (q - p) * (f - a) / (b - a))
        a, p = b, q
    return p


class Cell:
    def __init__(self, ink):
        self.im = Image.new("RGBA", (16, 24))
        self.pen = ImageDraw.Draw(self.im)
        self.ink = ink

    def line(self, color, *points):
        assert all(0 <= x < 16 and 0 <= y < 24 for x, y in points), points
        self.pen.line(points, fill=self.ink[color])

    def dot(self, color, x, y):
        assert 0 <= x < 16 and 0 <= y < 24, (x, y)
        self.im.putpixel((x, y), self.ink[color])

    def stamp(self, x, y, rows, facing=1):
        for v, row in enumerate(rows, y):
            for u, c in enumerate(row):
                if c != ".":
                    self.dot(c, x + facing*u, v)


# The ivory shoulder stays on the wing as it opens. The quieter ochre
# underside turns towards the viewer at the breast and under each claw.
_CORVID = {
    "k": "10111d", "b": "292d3e", "g": "308479", "l": "65bba1",
    "t": "b29071", "h": "efbf74", "w": "faedc9", "@": "fffcd8",
}
_BREAST = (
    "....kkkk", "..kkbbkkk", ".kggbbkkk", "kgggbbkkkk", "kgggbkwwtk",
    "kggbkwwwwk", ".kbkwwwwtk", ".kkwwwttk", "..kbttkk", "...kkk",
)
_FOLDED = (
    "....kkk", "...kwwwk", "..kwwtk", ".klggtk", "klgggk",
    "klggk", "kggk", "kgk", "k",
)
_HEAD = (
    "..kkk", ".kbbbk", "kbkb@khk", "kbbbbkwhh", ".kbkkkkk", ".kkkk", "..kkk",
)
# Point of the upper and lower quill on a sweep around the rump. The
# shorter vane stays clear of the nape even when the throat extends.
_TIPS = {
    -7: ((0, 16), (1, 19)), -6: ((0, 14), (0, 18)),
    -5: ((0, 12), (0, 16)), -4: ((0, 10), (0, 14)),
    -3: ((0, 8), (0, 12)), -2: ((1, 6), (0, 10)),
    -1: ((2, 4), (0, 8)), 0: ((3, 3), (0, 7)),
    1: ((3, 2), (0, 5)), 2: ((4, 1), (1, 4)), 3: ((5, 0), (2, 3)),
}


def _quill(c, tip, root):
    tx, ty = tip
    rx, ry = root
    upright = ry-ty > rx-tx
    count = max(1, abs(rx-tx), abs(ry-ty))
    a, b = tip
    for j in range(count+1):
        u = tx+round((rx-tx)*j/count)
        v = ty+round((ry-ty)*j/count)
        if j and u != a and v != b:
            c.dot("k", a if upright else u, v if upright else b)
        c.dot("k", u, v)
        if j:
            ink = "l" if j in (1, 2) else "g"
            c.dot(ink, u+int(upright), v-int(not upright))
        a, b = u, v


def _feet(c, x, y, foot):
    for joint in (6, 11):
        if joint == 11 and foot:
            continue
        hip = joint + int(joint == 6) + x
        c.line("k", (hip-1, 17+y), (joint-1, 20))
        c.line("h", (hip, 17+y), (joint, 20))
        c.stamp(joint-1, 21, (".kht", "kk.k"))


def _base(x=0, y=0, tail=0, fan=0, foot=None, probe=False):
    c = Cell({k: tuple(bytes.fromhex(v))+(255,) for k, v in _CORVID.items()})
    _feet(c, x, y, foot)
    root = (5+x, 15+y)
    for tip in (_FAN[fan] if fan else _TIPS[tail]):
        _quill(c, tip, root)
    if probe:
        c.stamp(3, 11, ("....kkkk", "..kkbbkkk", ".kggbbkkkk", "kgggbbkkkkk",
                         "kggkbkwwwtk", ".kbkwwwwwtk", "..kwwwwttk", "...kttttk", "....kkkk"))
    else:
        c.stamp(4+x, 10+y, _BREAST)
    return c


# Keep the eye in the skull during a turn. Pitch three puts a narrow,
# two-tone bill in the one clear column beyond the front toes.
_SKULL = {
    0: _HEAD,
    1: ("..kkk", ".kbbbk", "kbbkbk", "kbbb@kk", ".kbkkkht", "..kkk.kkh"),
    2: ("..kkk", ".kbbbk", "kbbkbk", "kbb@kk", ".kbkkhk", "..kkkth", "......kh"),
    3: (".kkk", "kbbbk", "kbkbkk", "kbb@kk", ".kbkkt", "..kkkh", "....kh", ".....w", ".....h"),
    -1: ("......kht", "...kkhkk", "..kbbkk", ".kbk@k", "kbbbk", ".kkkk", "..kk"),
}
_FRONT = (".kkkk", "kbbbbk", "k@kk@k", "kbhtbk", "kkhtkk", ".kkkk", "..kk")
_TILT = ("..kkk", ".kbbbk", "kbbk@k", "kbkkkhh", "kbbbk.kk", ".kkk")
_CHATTER = (
    ("......kht", "....khkk", "..kkkk", ".kbk@k", "kbbbbk", ".kbkkk", "..kk"),
    ("......hht", "....khkk", "..kkkk", ".kbk@ktt", "kbbbbkkk", ".kbkkk", "..kk"),
    ("......hht", "....khkk", "..kkkk", ".kbk@k", "kbbbbkhht", ".kbkkkkk", "..kk"),
)
_WINGS = (
    (3, 10, _FOLDED),
    (2, 9, (".....kkk", "...kkwwwk", "..klgwwtk", ".klgggtk", "klgggkk", "kgggk", "kgkk", "kk")),
    (1, 8, ("....kkk", "..kklggk", ".klgggwwk", "klglgwwwk", "kggggtkk", ".kgkggk", "..kkk")),
    (0, 6, ("..kkk", "kklggk", "klgglgk", ".kglgggkk", "klkgkgwwkk", ".kgggkwwwk", "..kkkgwtk", "....kkgk")),
    (0, 4, ("k..k", "klklk", "kglggk", ".kglggk", "klggkgk", "kglggggkk",
            ".kkgkgwwkk", "klgggwwwtk", ".kkggkttk", "...kkkgk")),
    (0, 2, ("k", "klk", "kgk.k", ".klklk", "kggkgk", "kllgggk", ".kgllgk",
            "kgggkgkk", ".klggkwwk", ".kkgkwwwk", "..kkkgtkk", "....kbgk", ".....kk")),
)
_FAN = (
    (),
    ((3, 2), (0, 6), (0, 9)),
    ((4, 1), (0, 5), (0, 10)),
    ((4, 1), (1, 4), (0, 9), (0, 13)),
    ((5, 0), (1, 3), (0, 8), (0, 13), (0, 17)),
)


def _claw(c, x, y, foot):
    u, v, comb = foot
    if comb:
        # The claw folds against the cheek, with a black outer shin
        # framing the opening between the lifted leg and the white bib.
        hip = (11+x, 18+y)
        ankle = max(15, v+1)
        c.line("k", hip, (13, 19), (15, 17), (15, ankle), (u+1, v))
        c.line("t", (hip[0]+1, hip[1]), (13, 18), (14, 17), (14, ankle))
        c.line("h", (14, ankle), (u, v))
        c.stamp(u-1, v-1, ("h.k", ".ht"))
    else:
        # The far toes stay fixed as the other foot draws a shallow furrow.
        c.line("k", (10+x, 18+y), (10, v-1), (u, v), (u+1, v))
        c.line("h", (11+x, 18+y), (11, v-2), (u, v-1), (u+1, v-1))
        c.dot("w", u+1, v-1)
        if v <= 20:
            c.dot("t", u+1, v)
        if u <= 8:
            c.stamp(5, 21, (".kht", "kk.k"))


def _bird(*, hx=7, hy=5, side=1, pitch=0, tail=0, wing=0, x=0, y=0, fan=0,
          shut=False, gape=0, foot=None, tuck=False, tilted=False, probe=False):
    c = _base(x, y, tail, fan, foot, probe)
    if shut:
        c.ink["@"] = c.ink["b"]
    anchor = hx+2 if side >= 0 else hx-2
    for d in (-1, 0, 1):
        c.line("k", (9+x+d, 11+y), (anchor+d, hy+4))
    if side == 0:
        face = _FRONT
    elif tilted:
        face = _TILT
    else:
        face = _CHATTER[gape] if pitch == -2 else _SKULL[pitch]
    if tuck:
        c.stamp(hx, hy, face, side or 1)
    if probe:
        # Slide the shoulder forward over the keel as the bill reaches down.
        c.stamp(2, 11, (".....kkk", "...kkwwwk", "..klgwwtk", ".klgggtk",
                         "klgggkk", "kgggk", "kkk"))
    else:
        wx, wy, feathers = _WINGS[wing]
        c.stamp(wx+x, wy+y, feathers)
    if not tuck:
        c.stamp(hx, hy, face, side or 1)
    if foot:
        _claw(c, x, y, foot)
    return c.im


def magpie_body():
    """One exact, right-facing rest frame for the dry North Works owner."""
    return _bird()


def magpie(body, i, f):
    def k(*p):
        return key(f, *p)

    if i == 0:  # Two deliberate contacts beyond the front toe, then lift.
        dip = k((3, 0), (7, 2), (10, 1), (13, 9), (16, 9), (19, 6),
                (21, 9), (23, 9), (26, 3), (30, -1), (34, 0))
        return _bird(
            hx=10 if dip >= 6 else 8 if dip >= 4 else 7, hy=5+dip,
            pitch=3 if dip >= 6 else 2 if dip >= 4 else int(dip >= 2),
            probe=dip >= 5, x=int(dip >= 4), y=int(dip >= 5),
            tail=k((4, 0), (8, -2), (10, -1), (14, 3), (18, 1), (22, 3),
                   (24, 3), (28, -1), (31, -2), (34, 0)),
            shut=f in (13, 21),
        )
    if i == 1:  # A sideways head cock, kept well above probing height.
        face = 6 <= f <= 10 or 22 <= f <= 25
        return _bird(
            x=-int(6 <= f <= 10), hx=6 if face else 8 if 12 <= f <= 20 else 7,
            hy=k((3, 5), (6, 4), (10, 4), (13, 6), (18, 6), (21, 5),
                 (24, 4), (28, 4), (31, 5)),
            side=0 if face else 1, tilted=12 <= f <= 20,
            tail=k((3, 0), (8, -2), (12, -1), (16, 1), (21, 0), (24, -2), (30, 0)),
            shut=f in (9, 27),
        )
    if i == 2:  # Train drops first so the backward bill has air underneath.
        back = 8 <= f <= 24
        return _bird(
            hx=k((3, 7), (6, 6), (7, 6), (8, 12), (11, 11), (14, 11),
                 (17, 12), (24, 12), (25, 4), (27, 4), (30, 7)),
            hy=k((3, 5), (7, 4), (10, 5), (13, 5), (16, 2), (22, 2),
                 (25, 5), (28, 6), (31, 5)),
            side=-1 if back else 0 if 5 <= f <= 27 else 1,
            pitch=-int(16 <= f <= 22), y=-int(17 <= f <= 22),
            tail=k((4, 0), (8, -4), (12, -5), (18, -3), (25, -3), (29, 1), (33, 0)),
            shut=f in (6, 25),
        )
    if i == 3:  # Pull the folded tips individually with the pale, angled bill.
        back = 7 <= f <= 27
        return _bird(
            hx=k((6, 7), (7, 12), (11, 12), (15, 10), (17, 10), (20, 12),
                 (24, 9), (26, 9), (27, 11), (28, 7)),
            hy=k((3, 5), (6, 4), (10, 6), (15, 8), (17, 8), (19, 5),
                 (21, 6), (25, 8), (28, 4), (32, 5)),
            side=-1 if back else 0 if 5 <= f <= 29 else 1,
            pitch=2 if 9 <= f <= 17 or 20 <= f <= 26 else int(back),
            wing=k((6, 0), (10, 1), (15, 0), (20, 1), (24, 0)),
            tail=k((3, 0), (8, -4), (14, -5), (18, -4), (24, -6), (28, -3), (32, 0)),
            shut=f in (14, 24),
        )
    if i == 4:  # Five blades open from the rump in an uneven double fan.
        return _bird(
            hy=k((3, 5), (8, 6), (16, 6), (20, 5), (26, 4), (30, 5)),
            tail=k((3, 0), (6, -2), (9, 0), (27, 0), (31, -2), (34, 0)),
            fan=k((9, 0), (14, 4), (17, 4), (19, 2), (22, 4), (26, 0)),
            shut=f in (23, 24),
        )
    if i == 5:  # White shoulder turns up with the wing while the train folds down.
        return _bird(
            y=int(11 <= f <= 24),
            hy=k((3, 5), (7, 4), (11, 7), (14, 8), (22, 8),
                 (25, 6), (27, 4), (31, 5)),
            pitch=int(12 <= f <= 24),
            wing=k((4, 0), (8, 3), (11, 5), (19, 5), (21, 4), (23, 5),
                   (26, 3), (30, 0)),
            tail=k((3, 0), (8, -4), (12, -6), (23, -6), (28, -3), (33, 0)),
            shut=14 <= f <= 16,
        )
    if i == 6:  # Open the lower mandible twice after the first long call.
        high = 9 <= f <= 25
        return _bird(
            y=-int(high),
            hy=k((2, 5), (5, 7), (8, 4), (10, 2), (14, 2), (17, 3),
                 (19, 2), (24, 2), (26, 4), (29, 6), (32, 5)),
            pitch=-2 if high else -int(7 <= f <= 26),
            gape=2 if 10 <= f <= 13 or f in (19, 20, 23, 24) else int(f in (9, 14, 21, 25)),
            tail=k((3, 0), (7, 1), (11, -3), (16, -1), (19, -2), (23, -3), (30, 1), (34, 0)),
            shut=f in (11, 12, 24),
        )
    if i == 7:  # One planted leg. Set the cheek down against the rising claw.
        toe = k((4, 22), (8, 18), (11, 12), (13, 15), (15, 12),
                (17, 15), (19, 12), (21, 15), (23, 12), (28, 22))
        return _bird(
            x=k((4, 0), (8, -2), (24, -2), (28, 0)), hx=7-int(8 <= f <= 24),
            hy=k((3, 5), (7, 6), (10, 8), (14, 8), (16, 7), (21, 8),
                 (24, 8), (27, 4), (31, 5)),
            foot=(k((4, 11), (8, 13), (11, 10), (23, 10), (26, 13), (28, 11)),
                  toe, toe <= 17) if toe < 22 else None,
            tail=k((4, 0), (8, -3), (12, -5), (17, -4), (22, -5), (26, -2), (31, 0)),
            shut=11 <= f <= 23,
        )
    if i == 8:  # Reach with a curled toe before both groundward pulls.
        toe = k((5, 11), (8, 13), (11, 14), (13, 14), (16, 3), (19, 3),
                (22, 12), (23, 13), (25, 4), (27, 4), (31, 11))
        heel = k((5, 22), (8, 19), (12, 22), (16, 22), (18, 21), (21, 19),
                 (23, 22), (25, 22), (27, 20), (31, 22))
        return _bird(
            x=-int(7 <= f <= 12 or 21 <= f <= 23),
            hy=k((2, 5), (7, 6), (12, 6), (16, 7), (19, 6),
                 (21, 5), (25, 6), (30, 5)),
            pitch=1 if 5 <= f <= 29 else 0,
            foot=(toe, heel, False) if 5 < f < 31 else None,
            tail=k((4, 0), (8, -2), (12, -2), (16, 1), (20, 0),
                   (22, -2), (26, 1), (30, -1), (34, 0)),
            shut=f in (17, 18),
        )
    # The final primary covers the nose. A little of the crown remains.
    return _bird(
        y=k((3, 0), (7, 1), (12, 2), (23, 2), (27, 1), (31, 0)),
        hx=k((3, 7), (6, 6), (7, 6), (8, 11), (12, 10), (24, 10),
             (26, 11), (27, 6), (30, 7)),
        hy=k((3, 5), (6, 5), (10, 8), (14, 10), (19, 10), (22, 9), (24, 10),
             (27, 7), (30, 4), (33, 5)),
        side=-1 if 8 <= f <= 26 else 0 if 6 <= f <= 28 else 1,
        pitch=int(9 <= f <= 26),
        tail=k((4, 0), (9, -3), (13, -6), (24, -6), (30, 0)),
        wing=k((7, 0), (11, 2), (16, 1), (23, 1), (26, 2), (30, 0)),
        shut=10 <= f <= 26, tuck=11 <= f <= 25,
    )


# The east bank frog wears an ink line, gold eyelids and a pale lower jaw.
# Its everyday counterpart has smaller eyes and a green chin one row higher.
_EAST = {
    "#": (3, 11), "m": (3, 12), "h": (4, 12), "g": (5, 12), "w": (5, 13),
    "o": (3, 14), "l": (3, 15), "f": (7, 15), "s": (2, 16), "c": (9, 18),
}
_COMMON = {
    "#": (3, 13), "m": (4, 12), "h": (9, 17), "g": (4, 14), "w": (4, 12),
    "o": (6, 14), "l": (6, 14), "f": (6, 14), "s": (5, 16), "c": (9, 17),
}


class Reed(Cell):
    def __init__(self, body):
        self.east = body.getpixel((3, 11))[3] == 255
        palette = _EAST if self.east else _COMMON
        super().__init__({c: body.getpixel(xy) for c, xy in palette.items()})
        if self.east:
            # PeatWorksPalette.Shadow. Restore the part underneath the frog
            # as well, so a raised foot only reveals the shadow beneath it.
            for y, (x, n, a) in enumerate(((3, 10, 82), (1, 14, 148), (2, 12, 194), (4, 10, 125)), 20):
                self.pen.line((x, y, x+n-1, y), fill=(*self.ink["#"][:3], a))
        dusk = self.ink["g"][:3] == (0x29, 0x61, 0x6B)
        self.ink["p"] = (202, 111, 107, 255) if dusk else (233, 135, 102, 255)
        self.ink["r"] = (109, 50, 61, 255)

    def eye(self, j, x, top, lid, gaze):
        if self.east:
            cap = (".###.", "#mhg#", "#h#w#")
            if lid == 1:
                cap = (".###.", "#llg#", "#h#w#")
            elif lid == 2:
                cap = (".....", ".###.", "#mlg#")
            elif gaze:
                cap = (".###.", "#mhg#", "##wh#" if gaze < 0 else "#hw##")
            base = ("#o#og", "go#o#")[j] if lid < 2 else ("####g", "g####")[j]
        else:
            cap = (".ww.", "#w##" if gaze <= 0 else "##w#")
            if lid:
                cap = (".ff.", "#w##") if lid == 1 else ("....", ".fg.")
            base = ("#ggf", "ggg#")[j] if lid < 2 else ("###f", "g###")[j]
        self.stamp(x, top, (*cap, base))

    def head(self, lift, lean, lids, roll, gaze, yaw, gape):
        x = lean
        y = (11 if self.east else 12) - lift
        # During a turn the far eye slips inwards and the exposed cheek
        # shows the round tympanum between the eye and the folded knee.
        if yaw:
            if self.east:
                profile = ("..##..###", ".#mh##mhg#", ".#w###w#h#",
                           ".#o#ggo#oglgg", "#lmffggmglcsg#",
                           "#sg#gg#gggsgg#", ".########gg##")
            else:
                profile = ("..w...ww", ".#w#.#w##", ".#ggffgggfff",
                           "#ffgggfggcsg#", "#sssssssggsg#")
            self.stamp(0, y, profile)
            if lids[1]:
                self.stamp(6, y+1, ("lgg", "###", "sgs") if self.east else ("fg#", "###"))
            return
        for j, sign in enumerate((-1, 1)):
            v = min(0, sign * roll)
            ex = ((2, 9) if self.east else (3, 9))[j] + x
            self.eye(j, ex, y+v, lids[j], gaze)
            if v < 0:
                self.stamp(ex, 14-lift, (("#glgg" if j == 0 else "gglg#") if self.east
                                         else ("#ggf" if j == 0 else "ggg#"),))
        if self.east:
            self.stamp(7+x, 13-lift, ("##", "mm"))
            self.stamp(2+x, 15-lift, ("#lmggffggml#",))
            self.stamp(1+x, 16-lift, ("#sgg#gggg#ggs#",))
            self.stamp(4+x, 17-lift, ("########",))
        else:
            self.stamp(7+x, 14-lift, ("ff",))
            self.stamp(2+x, 15-lift, ("#fffggggfff#",))
            self.stamp(1+x, 16-lift, ("#fffssssssggg#",))
        if gape:
            # Open from the center out. A curved tongue sits at the bottom
            # of the mouth, above the moving light edge of the lower jaw.
            shape = {
                1: ("##rrrr##", "#hhwwhh#"),
                2: ("#rrrrrr#", "g#rppp#g", ".#hwwh#."),
                3: ("#rrrrrr#", "#rr##rr#", "g#pppp#g", ".#hwwh#."),
                4: ("#rrrrrr#", "#r####r#", "g#rrrr#g", "g#pppp#g", ".#hwwh#."),
            }
            self.stamp(4+x, self.lip+1, shape[gape])

    def haunch(self, j, raise_knee, web, tap):
        outer, sign = (0, 1) if j == 0 else (15, -1)
        knee = 17 - raise_knee
        if tap:
            # Tuck the supporting knee under the cheek. Expose the entire
            # outer pad on the other side against the empty strip below it.
            level, pose = {
                1: (17, ("...s", "...#", "..#g", "..#g", "..#s", "..lg")),
                2: (17, (".#lg", ".sgs", ".sgg", ".mlg", "..#s")),
                3: (15, ("#l", "lg", "mmlg", "#sgg", "...s")),
                4: (16, ("#l", "mlgg", "glgs", "sggs", "mmfg", "##s")),
                -1: (17, (".#sg", "#gls", "#sg#", ".#gg", "gmml", "wmmg")),
            }[tap]
            self.stamp(outer, level, pose, sign)
            return
        if self.east:
            shin = ("#mls", "#gls", "#sgf", ".#gs", "..##")
            foot = ".mm#"
        else:
            shin = (".#ss", ".#s#", "..##", ("..sg", "..ss")[j], "..s.")
            foot = (".ff.", ".gg.")[j]

        if raise_knee:
            for x, c in ((2, "#"), (3, "s")):
                u = outer+x*sign
                self.line(c, (u, knee+3), (u, 21))
            self.stamp(outer, knee-1, (".###", "#mlg", "#gls", "#sfs", ".#gs"), sign)
        else:
            self.stamp(outer, knee, shin, sign)
        if not web:
            self.stamp(outer, 22, (foot,), sign)
            return
        # The ankle unfolds outside the knee. All three web tips remain
        # attached to the long shank through the sweep.
        tip = 22-web
        ankle = min(18, tip+4)
        self.line("#", (outer+3*sign, 20), (outer, ankle), (outer+2*sign, tip))
        self.line("g", (outer+3*sign, 19), (outer+sign, ankle), (outer+3*sign, tip))
        self.line("l", (outer+3*sign, 18), (outer+2*sign, ankle), (outer+3*sign, tip))
        if web >= 7:
            self.stamp(outer, tip-2, (".m", "..lg", "mllg", ".sgl", "msg"), sign)
        else:
            self.stamp(outer, tip, ("mfm", ".gs"), sign)

    def belly(self, lift, lean, palms):
        # The front feet are planted independently. Straightening the
        # elbows opens the arch between them, instead of stretching skin.
        for j, sign in enumerate((-1, 1)):
            x = 5 if j == 0 else 10
            if lift >= 2:
                self.stamp(x+lean+3*sign, 17-lift, ("#s", ".#"), -sign)
            if lean or lift > 0:
                # A fold of skin ties the high, offset shoulder into the
                # planted hindquarter. Leave a wedge of air below the chin.
                self.line("s", (x+2*sign+lean, 16-lift), (x+2*sign, 19))
                self.line("g", (x+sign+lean, 16-lift), (x+sign, 19))
            if palms[j] is None:
                if lift > 0 or lean:
                    elbow = (x+sign+lean, 20-lift)
                    self.line("#", elbow, (x, 21))
                    self.line("g", (elbow[0]-sign, elbow[1]), (x-sign, 21))
                foot = "#m#" if self.east else ("ccc", "fff")[j]
                self.stamp(x-1, 22, (foot,))
        shape = (("hhwwwchh", "lhcccchl", "#ggllgg#", "lg####gl") if self.east
                 else ("sgwwwcgs", "gccccccs", "ggccccss", "ggccccss", ".g....s."))
        if lift > 0:
            shape = (*shape[:3], "sggllggs", ".sggggs.", "..####..")
            if lift >= 4:
                shape = (*shape[:3], "sggccggs", "sggllggs", ".sggggs.", "..####..")
        for j, row in enumerate(shape):
            y = self.lip + j + 1
            if y <= 21:
                self.stamp(4+lean, y, (row,))

    def palm(self, j, target, lift, lean):
        sign = -1 if j == 0 else 1
        x, y = target
        shoulder = ((4 if j == 0 else 11)+lean, 18-lift)
        elbow = ((3 if j == 0 else 12)+lean, max(17-lift, min(y+3, 20)))
        for dx, ink in ((-sign, "#"), (sign, "#"), (0, "l")):
            self.line(ink, (shoulder[0]+dx, shoulder[1]), (elbow[0]+dx, elbow[1]), (x+dx, y))
        self.stamp(x-1, y-1, ("m#m", "mlm", ".g."))

    def rest(self, *, lift=0, lean=0, roll=0, yaw=0, gaze=0, lids=(0, 0),
             knees=(0, 0), palms=(None, None), web=0, taps=(0, 0),
             gape=0, swallow=0, oil=0):
        self.lip = (17 if self.east else 16) - lift
        for j in (0, 1):
            if oil and j == 0:
                # The near knee folds under the chin. Keep the rear toes down.
                self.stamp(2, 17, (".#s", ".#g", ".sg", ".sg", "#s"))
            else:
                self.haunch(j, knees[j], web if j == 0 else 0, taps[j])
        self.belly(lift, lean, palms)
        self.head(lift, lean, lids, roll, gaze, yaw, gape)
        for j, step in enumerate(taps):
            if step == 3:
                # Keep a slit of air between the outer knee and the eye.
                u, sign = (0, 1) if j == 0 else (15, -1)
                self.stamp(u, 15, ("#l", "lg"), sign)
                for y in (15, 16):
                    self.im.putpixel((u+2*sign, y), (0, 0, 0, 0))
        if swallow:
            self.stamp(5+lean, self.lip+swallow, (".hhhh.", "ghwwhg", ".gccg."))
        if oil:
            # Open a narrow channel between the fingertips and the cheek.
            self.im.putpixel((2, 16), (0, 0, 0, 0))
            self.dot("#", 3, 16)
            if oil >= 2:
                self.stamp(3, 17, ("lg", "sg") if oil == 2 else ("lg", "ll"))
        for j, point in enumerate(palms):
            if point and oil and j == 0:
                x, y = point
                if x == 1 and y <= 18:
                    # Hinge at the elbow. The web can clear the cheek at
                    # the very edge of the cell without crossing either eye.
                    self.stamp(0, 18, ("#l###", "#glgl#", ".####"))
                    self.stamp(0, y-1, ("m.", "lm", "ml", "#g"))
                else:
                    self.palm(j, point, lift, lean)
                    self.stamp(x+2, y-1, ("#", "#"))
            elif point:
                self.palm(j, point, lift, lean)
        if oil:
            self.stamp(1, 22, ("mm#" if self.east else "ff",))
        return self.im


def reedfrog(body, i, f):
    c = Reed(body)

    def k(*p):
        return key(f, *p)

    if i == 0:  # Lift the web clear of the cheek and drag it down the bent thigh.
        x = k((4, 5), (8, 1), (12, 1), (14, 2), (17, 3), (18, 3),
              (21, 1), (22, 1), (23, 2), (26, 3), (30, 5))
        y = k((3, 22), (6, 20), (8, 18), (10, 16), (12, 16), (17, 21),
              (18, 21), (21, 17), (22, 17), (25, 20), (27, 21), (30, 22))
        wet = 3 if f in (17, 18, 25, 26) else 2 if f in (19, 27) else 1
        return c.rest(
            lean=int(6 <= f <= 28), gaze=-int(5 <= f <= 25),
            oil=wet if 6 <= f <= 28 else 0,
            palms=((x, y) if y < 22 else None, None),
            lids=(1, 1) if f in (26, 27) else (0, 0),
        )
    if i == 1:  # Settle into the peat in two stages. Leave the eyes above it.
        low = k((2, 0), (5, -1), (8, 1), (12, 2), (15, 2), (18, 3),
                (23, 3), (26, 2), (29, 0), (31, -1), (34, 0))
        lid = k((9, 0), (12, 1), (16, 1), (18, 2), (20, 2), (22, 1), (24, 0))
        return c.rest(lift=-low, lids=(lid, lid), roll=int(7 <= f <= 10)-int(24 <= f <= 27))
    if i == 2:  # Unfold both forearms. Only the eyes turn while the frog listens.
        lift = k((2, 0), (5, -1), (9, 2), (13, 5), (17, 5), (20, 4),
                 (22, 5), (24, 5), (28, 2), (30, -1), (34, 0))
        gaze = -1 if 10 <= f <= 16 else int(19 <= f <= 25)
        return c.rest(lift=lift, gaze=gaze, roll=gaze, lids=(2, 2) if f in (17, 18) else (0, 0))
    if i == 3:  # A leisurely gape closes before a single descending swallow.
        lift = k((3, 0), (6, 1), (10, 3), (13, 4), (17, 4), (21, 2), (24, 1),
                 (27, -1), (30, 0))
        gape = k((7, 0), (11, 2), (14, 4), (17, 4), (20, 0))
        blink = k((9, 0), (13, 2), (19, 2), (22, 1), (25, 0))
        return c.rest(
            lift=lift, gape=gape, lids=(blink, blink),
            swallow=k((20, 1), (24, 3)) if 20 <= f <= 24 else 0,
        )
    if i == 4:  # The two palms close over the eyes a beat apart.
        def wash(u):
            h = key(u, (3, 0), (7, 4), (10, 9), (13, 9), (16, 6),
                    (18, 8), (21, 8), (24, 4), (27, 0))
            lid = key(u, (7, 0), (10, 2), (20, 2), (23, 0))
            dx = key(u, (3, 0), (7, -2), (11, 0), (14, 1), (16, -1),
                     (19, 0), (22, -2), (27, 0))
            return h, lid, dx
        a, b, x = wash(f)
        d, e, y = wash(f-3)
        return c.rest(
            lift=k((4, 0), (8, 1), (12, 0), (17, -1), (21, 0), (25, 1), (31, 0)),
            palms=((5+x, 22-a) if a else None, (10-y, 22-d) if d else None), lids=(b, e),
        )
    if i == 5:  # Let the hind ankle unwind before the toes spread.
        web = k((5, 0), (9, 4), (14, 11), (18, 11), (20, 10),
                (22, 12), (24, 12), (28, 5), (31, 0))
        return c.rest(
            lean=int(5 <= f <= 29), web=web, roll=-int(10 <= f <= 26),
            lift=k((2, 0), (6, 1), (10, 0), (16, -1), (23, -1), (28, 1), (32, 0)),
            knees=(int(web >= 3), 0), gaze=int(6 <= f <= 24),
            lids=(1, 2) if f in (19, 20, 21) else (0, 0),
        )
    if i == 6:  # Follow a midge, then flick one curled tongue within the cell.
        lift = k((3, 0), (8, 1), (13, -1), (16, -1), (18, 2), (20, 2),
                 (22, 0), (24, 1), (28, 0))
        reach = k((16, 0), (18, 11), (19, 11), (21, 4), (22, 0))
        lean = int(8 <= f <= 15)-int(17 <= f <= 21)
        c.rest(lift=lift, lean=lean, gaze=int(6 <= f <= 21), roll=int(8 <= f <= 14),
               gape=int(17 <= f <= 22), swallow=1 if 24 <= f <= 26 else 0,
               lids=(2, 2) if f in (23, 24) else (0, 0))
        if reach:
            x = 10+lean
            y = c.lip+1
            tip = min(13, x+reach)
            curl = int(reach >= 9)
            arc = [(x, y), (x+2, y-1), (tip, y-reach//2), (tip, y-reach+2*curl),
                   (tip-2*curl, y-reach)]
            c.line("r", *((u+int(j >= 2), v+int(j < 2)) for j, (u, v) in enumerate(arc)))
            c.line("p", *arc)
            if curl:
                c.dot("p", tip-3, y-reach)
        return c.im
    if i == 7:  # Offer the far ear to the sound while bracing on one elbow.
        yaw = -int(7 <= f <= 24)
        return c.rest(
            lean=-int(5 <= f <= 26), yaw=yaw, gaze=-int(4 <= f <= 29),
            lift=k((2, 0), (5, 1), (8, 1), (12, -1), (17, -1), (20, 1),
                   (23, 1), (26, 0), (29, 1), (33, 0)),
            roll=int(7 <= f <= 17)-int(20 <= f <= 24),
            knees=(0, k((6, 0), (11, 2), (17, 2), (20, 1), (25, 0))),
            lids=(0, 2) if 13 <= f <= 15 else (0, 0),
        )
    if i == 8:  # A quiet face above alternating lifted knees and toe strikes.
        def beat(start, steps):
            return steps[f-start] if start <= f < start+len(steps) else 0

        # With the palms planted, the bent knee can clear the ground.
        # Begin the next lift on the last frame of each grounded pad.
        left = beat(4, (1, 2, 3, 3, 3, 3, 4, -1, -1, -1)) or beat(18, (3, 3, 3, 4, -1, -1, -1))
        right = beat(13, (3, 3, 4, -1, -1, -1)) or beat(24, (3, 3, 4, -1, -1, -1))
        brace = int(4 <= f <= 30)
        return c.rest(taps=(left or brace, right or brace))
    # Draw the lids separately. The second eye is still watching as the first
    # closes. Hold the lids down before each eye comes back up in sequence.
    left = k((4, 0), (6, 1), (9, 2), (18, 2), (21, 1), (23, 0))
    right = k((11, 0), (14, 1), (16, 2), (25, 2), (28, 1), (31, 0))
    return c.rest(lids=(left, right), roll=-int(6 <= f <= 13)+int(22 <= f <= 29),
                  lift=k((3, 0), (6, 1), (9, 0), (14, 0), (17, -1), (22, -1),
                         (25, 0), (29, 1), (33, 0)))


def draw(species, i, t, body):
    assert body.size == (16, 24) and body.mode == "RGBA"
    frame = Image.new("RGBA", (32, 32))
    f = round(35*t)
    if f in (0, 35):
        pose = body
    elif species == "Magpie":
        pose = magpie(body, i, f)
    else:
        pose = reedfrog(body, i, f)
    frame.paste(pose, (8, 4))
    return frame

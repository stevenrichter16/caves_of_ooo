"""North Works magpie and two reedfrog bodies. Each pose fits one 16×24 cell.

The bill, corvid's two toe roots and frog wrists are working landmarks.
Light is sampled from the actual body. The Sodden cast shadow stays put.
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
    def __init__(self, body, palette):
        self.im = Image.new("RGBA", (16, 24))
        self.pen = ImageDraw.Draw(self.im)
        self.ink = {c: body.getpixel(xy) for c, xy in palette.items()}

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


# k black plumage, s folded wing, m iridescent edge, w bib, b feet and bill.
_MAGPIE = {"k": (10, 11), "s": (6, 17), "m": (6, 16), "w": (12, 11), "b": (13, 12)}

# The train pivots from the rump. Its tip describes a short arc to the left
# before rising behind the back. The last two poses foreshorten the shaft.
_TRAIN = {
    -2: (2, 18, ("...kk", "..kmk", ".kmk", "kms", "ks", "s")),
    -1: (1, 18, ("....kk", "..kmmk", ".kmkk", "ksk", "ss")),
    0: (1, 18, ("...kkk", ".kmmmk", ".kkk", "sss")),
    1: (1, 18, ("..kkkk", "kmmmkk", "sssk")),
    2: (0, 17, ("...kkkk", "kmmmmkk", "sssskk")),
    3: (0, 16, ("mmm", "kssmmkk", ".kkkkkk")),
    4: (0, 15, ("mm", "ksmm", ".kssmkk", "...kkkk")),
    5: (0, 14, ("m", "smm", ".ksmm", "..kssk", "....kkk")),
    6: (1, 13, ("m", "sm", "ksm", ".ksm", "..ksmk", "...kkk")),
    7: (1, 12, ("m", "sm", "ksm", ".ksm", "..ksm", "...ksk", "....kk")),
    8: (2, 11, ("m", "sm", "ks", "ksm", ".ksm", ".ksm", "..ksk", "...kk")),
    9: (3, 11, ("m", "sm", "ks", "ksm", ".ks", ".ksm", ".ksk", "..kk")),
}

# From folded primaries to a one-sided shelter. The outside feathers
# separate from one another before the leading edge passes the crown.
_WING = [
    (4, 15, ("..kkkk", "..mmms", "..ssss", "kkksss", "..kk")),
    (3, 14, ("....mm", "..kmmss", ".kmsssk", "ksskskk", "..kkk")),
    (2, 13, ("...mmmk", ".kmmswsk", "kmsswwsk", "ksskskk", "..kkk")),
    (1, 11, ("..mmm", "mmsssm", "kswwssmk", "..kswwssk", "kssksmskk", "..kkkkk")),
    (0, 9, ("mmm", "kssmm", "..kswsm", "mmskwwsk", "kskkswsmm", "..mkksssk",
            "...kkkskkk", "......kk")),
    (0, 7, ("mmm", "kssmm", "..kswsm", "mmkswwsk", "ksskswssk", "...kksmsk",
            ".mksksmsk", "..kkkkskk", ".....kkkkk")),
    (0, 5, ("mm", "ksmm", "..ksmm", "mmkswsm", "ksskwssm", "..kkkwwsk",
            ".mmskswsk", "..ksksmsk", "....kkskk", ".....kssk", ".......kkk")),
]

# Eye socket @ stays on the skull through the pitch change, even when
# the bill points straight down. Negative pitch points the bill upwards.
_PROFILE = {
    -2: ("....b", "...t", ".mkk", "mk@k", "kkkk", ".kk"),
    -1: ("....b", "mkkb", "kk@", "kkk"),
    0: ("mkk", "kk@", "kkkbb"),
    1: ("mkk", "kkk", "kk@b", "....b"),
    2: (".mk", "mkkk", "kk@k", "..kt", "....b"),
    3: ("mkk", "kkk", "k@k", ".kt", "..t", "..b"),
}


def _bird(body, *, x=0, y=0, hx=10, hy=10, side=1, pitch=0, tail=0,
          wing=0, gape=0, shut=False, fan=0, foot=None, tucked=False):
    c = Cell(body, _MAGPIE)
    c.ink["t"] = tuple((b+w)//2 for b, w in zip(c.ink["b"], c.ink["w"]))
    c.ink["@"] = c.ink["m" if shut else "w"]

    # Both ankles flex under the belly. A single foot can reach forward,
    # over or behind the other while the far toes hold the same pixels.
    c.line("b", (8+x, 19+y), (8, 21), (8, 22), (7, 22))
    if foot is None:
        c.line("b", (11+x, 19+y), (11, 21), (11, 22), (12, 22))

    def train(level):
        tx, ty, rows = _TRAIN[level]
        c.stamp(max(0, tx+x), ty+y, rows)

    if fan:
        # Splay the paired quills from a single pin. Keep air between
        # the upper and lower vanes, even at the widest spread.
        train(tail + fan)
        train(tail - fan)
    train(tail)
    c.stamp(6+x, 15+y, ("kkkkww", "ksssww", "ksssww", "ksssww", ".kwww"))

    # Grow the neck from the collar, behind a turning head.
    turn = side if side else 1
    throat = hx if side else hx+1
    for u in (0, 1):
        c.line("k", (10+x+u, 14+y), (throat+u*turn, hy+2))
    if pitch == -2:
        c.line("k", (11+x, 15+y), (hx+2, hy+4))
        c.line("s", (10+x, 14+y), (hx+1, hy+5))
    if hy >= 14+y:
        c.line("k", (10+x, 15+y), (throat, hy+2))

    def skull():
        if not side:
            c.stamp(hx, hy, (".mmk", "k@k@k", "kkbkk", "..b"))
            return
        if gape and pitch == -2:
            # The upper beak keeps its pitch while the jaw falls away.
            c.stamp(hx, hy, ("", "...ttb", ".mkkb", "mk@k",
                              "kkkbbt" if gape == 2 else "kkkbt", ".kk"), side)
        else:
            c.stamp(hx, hy, _PROFILE[pitch], side)
            if gape:
                c.line("t", (hx+2*side, hy+2), (hx+4*side, hy+2+gape))
        if side < 0 and pitch == 2:
            # A plane of pale horn parts the dark quills on each stroke.
            c.stamp(hx-2, hy+3, (".tw", "..t"), -1)

    if tucked:
        skull()
    wx, wy, feather = _WING[wing]
    if side < 0 and pitch == 2:
        # Turn the white underside away from the bill during preening.
        feather = tuple(row.replace("w", "s") for row in feather)
    c.stamp(wx+x, wy+y, feather)
    if not tucked:
        skull()

    if foot:
        # A flexed hock leaves the brown toes clear of the cream bib.
        toe_x, toe_y, comb = foot
        hock = (11+x, 19+y)
        if comb:
            # The lifted heel bends round the bib, leaving a narrow wedge
            # of daylight between the shin and the breast.
            heel = (13, min(19, toe_y+3))
            c.line("b", hock, heel, (toe_x+1, toe_y), (toe_x, toe_y-1))
            c.dot("t", toe_x, toe_y)
            c.dot("t", toe_x-1, toe_y-1)
        else:
            heel = (11+x, min(21, toe_y-1))
            c.line("b", hock, heel, (toe_x, toe_y), (toe_x+1, toe_y))
            # Tuck the raised toe behind the two planted pads on the pull.
            if toe_y != 22 or toe_x+1 not in (7, 8):
                c.dot("t", toe_x+1, toe_y)
            if toe_y <= 20 and toe_x <= 13:
                c.dot("b", toe_x+1, toe_y+1)
    return c.im


def magpie(body, i, f):
    def k(*p):
        return key(f, *p)

    if i == 0:  # First aim the eye, then commit the weight to the bill.
        dip = k((3, 0), (7, 2), (10, 1), (13, 7), (16, 7), (19, 5),
                (21, 7), (23, 7), (26, 3), (30, -1), (34, 0))
        return _bird(
            body, hx=10+(dip >= 2)+2*(dip >= 5), hy=10+dip,
            pitch=3 if dip >= 5 else min(2, max(0, dip)),
            x=int(dip >= 4), y=int(dip >= 5), wing=int(dip >= 6),
            tail=k((5, 0), (10, 2), (14, 6), (18, 5), (23, 6),
                   (26, 4), (30, -1), (34, 0)),
            shut=f in (13, 21),
        )
    if i == 1:  # Pivot through a frontal glance to put one eye over a find.
        face = 6 <= f <= 10 or 22 <= f <= 25
        return _bird(
            body, x=-int(5 <= f <= 10), hx=k((2, 10), (6, 8), (10, 8), (12, 11),
                    (21, 11), (23, 9), (26, 10)),
            hy=k((3, 10), (6, 9), (11, 9), (13, 13), (18, 13), (21, 12),
                 (24, 9), (28, 9), (31, 10)),
            side=0 if face else 1, pitch=2 if 13 <= f <= 20 else int(12 <= f <= 21),
            tail=k((5, 0), (10, -1), (14, 2), (21, 3), (24, 0), (29, 1), (33, 0)),
            shut=f in (9, 27),
        )
    if i == 2:  # Look over the far shoulder, then check high behind.
        back = 8 <= f <= 24
        return _bird(
            body, hx=k((3, 10), (6, 9), (9, 8), (14, 8), (17, 9), (26, 9), (30, 10)),
            hy=k((3, 10), (7, 9), (10, 10), (13, 10), (16, 7), (22, 7),
                 (25, 10), (28, 11), (31, 10)),
            side=-1 if back else 0 if 5 <= f <= 27 else 1,
            pitch=-int(16 <= f <= 22), y=-int(17 <= f <= 22),
            tail=k((5, 0), (10, 2), (15, 2), (18, -1), (25, 0), (28, 1), (33, 0)),
            shut=f in (6, 25),
        )
    if i == 3:  # Draw two differently spaced passes along the left primaries.
        back = 7 <= f <= 27
        return _bird(
            body, hx=k((3, 10), (5, 9), (8, 10), (11, 10), (15, 8), (17, 8),
                       (20, 10), (24, 7), (26, 7), (28, 9), (32, 10)),
            hy=k((3, 10), (6, 9), (10, 10), (15, 11), (17, 11), (19, 9),
                 (21, 10), (25, 11), (28, 9), (32, 10)),
            side=-1 if back else 0 if 5 <= f <= 29 else 1,
            pitch=2 if 9 <= f <= 17 or 20 <= f <= 26 else int(back),
            wing=k((6, 0), (10, 2), (15, 1), (20, 2), (24, 1), (30, 0)),
            tail=k((8, 0), (14, -1), (18, 1), (24, -1), (28, 1), (32, 0)),
            shut=f in (14, 24),
        )
    if i == 4:  # Raise the folded train, then open it from the base.
        return _bird(
            body, hy=k((3, 10), (8, 11), (16, 11), (20, 10), (26, 9), (30, 10)),
            tail=k((3, 0), (5, -1), (9, 3), (13, 4), (21, 4), (27, 3),
                   (31, -1), (34, 0)),
            fan=k((9, 0), (14, 5), (17, 5), (19, 3), (22, 5), (26, 0)),
            shut=f in (23, 24),
        )
    if i == 5:  # Shelter the back beneath a raised wing. Bow under the rain.
        return _bird(
            body, y=int(11 <= f <= 24), hx=10+int(10 <= f <= 24),
            hy=k((3, 10), (7, 9), (11, 12), (14, 13), (22, 13),
                 (25, 11), (27, 9), (31, 10)),
            pitch=int(12 <= f <= 24),
            wing=k((4, 0), (8, 3), (11, 6), (19, 6), (21, 5), (23, 6),
                   (26, 3), (30, 0)),
            tail=k((5, 0), (10, 2), (14, 1), (24, 1), (28, -1), (33, 0)),
            shut=14 <= f <= 16,
        )
    if i == 6:  # The throat rises first. Short chatter follows a long croak.
        high = 9 <= f <= 15 or 19 <= f <= 25
        return _bird(
            body, y=-int(high),
            hx=10, hy=k((2, 10), (5, 12), (8, 8), (10, 7),
                   (14, 7), (17, 9), (19, 7), (21, 7), (22, 8), (24, 7),
                   (26, 9), (29, 11), (32, 10)),
            pitch=-2 if high else -int(7 <= f <= 26),
            gape=2 if 10 <= f <= 13 or f in (19, 20, 23, 24) else int(f in (9, 14, 21, 25)),
            tail=k((3, 0), (7, 1), (11, -2), (16, 1), (19, -1), (23, -2), (30, 1), (34, 0)),
            shut=f in (11, 12, 24),
        )
    if i == 7:  # Lower the cheek to a raised claw, keeping the far foot set.
        toe = k((4, 22), (8, 19), (11, 15), (13, 17), (15, 15),
                (17, 17), (19, 15), (21, 17), (23, 15), (28, 22))
        return _bird(
            body, x=-int(6 <= f <= 26), hx=10,
            hy=k((3, 10), (7, 11), (10, 13), (14, 13), (16, 12), (21, 13),
                 (24, 13), (27, 9), (31, 10)),
            foot=(k((4, 11), (8, 13), (11, 11), (23, 11), (26, 13), (28, 11)),
                  toe, toe <= 18) if toe < 22 else None,
            tail=k((5, 0), (10, 2), (14, 1), (17, 2), (22, 1), (26, -1), (31, 0)),
            shut=11 <= f <= 23,
        )
    if i == 8:  # Reach with a curled foot, then pull hard against the ground.
        toe = k((5, 11), (8, 13), (11, 14), (13, 14), (16, 6), (19, 6),
                (22, 12), (23, 13), (25, 7), (27, 7), (31, 11))
        heel = k((5, 22), (8, 19), (12, 22), (16, 22), (18, 21), (21, 19),
                 (23, 22), (25, 22), (27, 20), (31, 22))
        return _bird(
            body, x=-int(7 <= f <= 12 or 21 <= f <= 23),
            hx=10+int(14 <= f <= 18 or 24 <= f <= 27),
            hy=k((2, 10), (7, 12), (12, 12), (16, 14), (19, 13),
                 (21, 11), (25, 13), (30, 10)),
            pitch=1 if 5 <= f <= 29 else 0,
            foot=(toe, heel, False) if 5 < f < 31 else None,
            tail=k((4, 0), (8, -1), (12, -1), (16, 4), (20, 1),
                   (22, 0), (26, 3), (30, -1), (34, 0)),
            shut=f in (17, 18),
        )
    # The last primary covers the nose when the head goes to roost.
    return _bird(
        body, y=k((3, 0), (7, 1), (12, 2), (23, 2), (27, 1), (31, 0)),
        hx=k((3, 10), (6, 9), (12, 8), (24, 8), (27, 9), (30, 10)),
        hy=k((3, 10), (6, 10), (10, 13), (14, 15), (19, 15), (22, 14), (24, 15),
             (27, 12), (30, 9), (33, 10)),
        side=-1 if 8 <= f <= 26 else 0 if 6 <= f <= 28 else 1,
        pitch=int(9 <= f <= 26),
        tail=k((4, 0), (9, 1), (13, 2), (24, 2), (30, 0)),
        wing=k((7, 0), (11, 2), (16, 1), (23, 1), (26, 2), (30, 0)),
        shut=10 <= f <= 26, tucked=11 <= f <= 25,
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
        super().__init__(body, _EAST if self.east else _COMMON)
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
        if self.east:
            shin = ("#mls", "#gls", "#sgf", ".#gs", "..##")
            foot = ".mm#"
        else:
            shin = (".#ss", ".#s#", "..##", ("..sg", "..ss")[j], "..s.")
            foot = (".ff.", ".gg.")[j]

        if raise_knee:
            for x, c in ((2, "#"), (3, "s")):
                u = outer+x*sign
                self.line(c, (u, knee+3), (u, 21-tap))
            self.stamp(outer, knee-1, (".###", "#mlg", "#gls", "#sfs", ".#gs"), sign)
        else:
            self.stamp(outer, knee, shin, sign)
        if not web:
            if tap:
                self.stamp(outer, 21-tap, (".lg#", "mmg" if self.east else "ffg"), sign)
            else:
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
            self.haunch(j, knees[j], web if j == 0 else 0, taps[j])
        self.belly(lift, lean, palms)
        self.head(lift, lean, lids, roll, gaze, yaw, gape)
        if swallow:
            self.stamp(5+lean, self.lip+swallow, (".hhhh.", "ghwwhg", ".gccg."))
        for j, point in enumerate(palms):
            if point:
                self.palm(j, point, lift, lean)
        if oil:
            # A short wet seam, attached to the hip above the fingers.
            top = 17 - knees[0]
            self.stamp(0, top-1, (".mw", ".w"))
            if oil >= 2:
                self.stamp(0, top+1, ("wm",))
            if oil == 3:
                self.dot("m", 0, top+2)
        return self.im


def reedfrog(body, i, f):
    c = Reed(body)

    def k(*p):
        return key(f, *p)

    if i == 0:  # Gloss the near flank, rub down, then reach up for a second pass.
        hand = k((3, 0), (7, 3), (12, 7), (14, 7), (18, 4), (22, 7),
                 (23, 7), (27, 4), (31, 0))
        palm = (k((3, 5), (9, 3), (14, 3), (18, 2), (22, 3),
                  (26, 2), (31, 5)), 22-hand)
        return c.rest(
            lean=int(6 <= f <= 28), lift=k((3, 0), (8, 1), (13, 0), (21, 1), (25, 0)),
            roll=int(10 <= f <= 25), gaze=-int(5 <= f <= 24),
            knees=(k((5, 0), (12, 4), (16, 4), (19, 3), (22, 4), (26, 2), (30, 0)), 0),
            oil=k((9, 0), (13, 1), (17, 3), (19, 3), (22, 1), (25, 3), (28, 0)),
            palms=(palm if hand else None, None), lids=(2 if f in (23, 24) else 0, 0),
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
        reach = k((16, 0), (18, 10), (19, 10), (21, 4), (22, 0))
        lean = int(8 <= f <= 15)-int(17 <= f <= 21)
        c.rest(lift=lift, lean=lean, gaze=int(6 <= f <= 21), roll=int(8 <= f <= 14),
               gape=int(17 <= f <= 22), swallow=1 if 24 <= f <= 26 else 0,
               lids=(2, 2) if f in (23, 24) else (0, 0))
        if reach:
            x = 10+lean
            y = c.lip+1
            tip = min(14, x+reach)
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
    if i == 8:  # The knees alternately lift and tap beside planted palms.
        a = k((3, 0), (7, 4), (9, 4), (11, 0), (17, 0), (20, 3), (22, 0))
        b = k((9, 0), (12, 3), (14, 3), (16, 0), (21, 0), (24, 4), (25, 4), (27, 0))
        return c.rest(knees=(a, b), taps=(a//2, b//2), roll=int(a >= 3)-int(b >= 3),
                      lean=int(a >= 3)-int(b >= 3),
                      lids=(1, 1) if f in (11, 16, 22, 27) else (0, 0))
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

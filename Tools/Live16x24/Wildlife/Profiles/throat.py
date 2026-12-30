"""W18 and W20, fourth study. Hand-authored native attack drawings for the registered right view.

frames(short_name, rest, variant) accepts an RGBA 32-square source and returns
ten independent 32-square cels in the order specified by SLOTS. Spans are
top-down native x positions followed by palette letters. Blank pixels are
transparent. Center pivot, no source resizing, clock, shadows or hit effects.
"""
from PIL import Image, ImageDraw

SLOTS = ("contact", "compression", "release", "overshoot", "settle",
         "miss_reach", "miss_whiff", "high", "low", "high_recovery")
LABELS = {
    "summit_singer": ("Throat check", "Palm strike", "Low spring"),
    "glasspane_frog": ("Single reach", "Two-hand clasp", "Toe rake"),
}
TIMES_MS = (0, 60, 106, 160, 222, 300)
# Sample the exact supplied profile, including its local palette.
SAMPLES = {
    "summit_singer": {"k": (13, 12), "s": (12, 15), "m": (13, 13), "l": (12, 14),
                      "g": (18, 16), "f": (15, 15), "w": (12, 11)},
    "glasspane_frog": {"k": (18, 17), "s": (16, 20), "m": (19, 21), "l": (18, 18),
                       "a": (13, 21), "y": (19, 18), "w": (14, 21), "r": (15, 22),
                       "h": (16, 24)},
}


def _sheet():
    return Image.new("RGBA", (32, 32))


def _rows(im, pal, y, drawing):
    for start, line in enumerate(drawing.split(), y):
        x, pixels = line.split(":")
        x = int(x)
        assert 0 <= x and x + len(pixels) <= 32 and 0 <= start < 32
        for dx, key in enumerate(pixels):
            if key != ".":
                im.putpixel((x + dx, start), pal[key])
    return im


def _pose(pal, y, drawing):
    return _rows(_sheet(), pal, y, drawing)


def _arm(im, pal, points, edge, core, light, hand):
    """A bent upper arm, forearm and individually placed finger pads."""
    protect = [(xy, im.getpixel(xy)) for xy in ((x, y) for y in range(12, 27)
               for x in range(14, 22)) if "r" in pal and im.getpixel(xy) in (pal["r"], pal["h"])]
    pen = ImageDraw.Draw(im)
    pen.line(points, fill=pal[edge], width=3, joint="curve")
    for x, y in points[1:-1]:
        pen.rectangle((x - 1, y - 1, x + 1, y + 1), fill=pal[edge])
    pen.line(points, fill=pal[core], width=1)
    for x, y in light:
        im.putpixel((x, y), pal[hand[0]])
    _rows(im, pal, hand[1], hand[2])
    for point, color in protect:
        im.putpixel(point, color)
    return im


# The rising throat advances beyond the lip. The rear hock stays low, the near
# wrist braces underneath, and both eyes stay visible throughout the turn.
_SINGER_CHECK = {
    0: (11, """
        17:kk....kk
        16:kwwk..kfwk
        15:kwkfklkfkwk
        13:kkklmllklmlgk
        11:kkllmmlkkkkkkk
        10:klmllmkmkfffggglk
        9:klmlmmkmkfwwffggglk
        9:klmsklmlkffgggggglk
        10:kslmkmlmkllgggglk
        10:kmklmk.kmlkkllk
        9:lflk.lflk.kflk"""),
    1: (12, """
        16:kk....kk
        15:kwwk..kfwk
        14:kwkfklkfkwk
        12:kkklmllklmlgk
        11:klmmlmkkkkkkk
        10:klmllmkmkfffgglk
        9:kllmmskmkfwwffggglk
        9:klmsklmlkffgggglk
        10:kmklmkkmlkklllk
        9:lflk.lflk.kflk"""),
    2: (10, """
        14:kkk..kk
        13:kwfwkkwwfk
        13:klkffklfklk
        12:kmllllllmlk
        10:klllmkkkkkkk
        10:slslslfwwffk
        9:klslslmfffgglk
        8:klmlllmfggggllk
        8:kllmkmkmggllkllk
        9:kllkmlkkllkmkk
        10:klkkmkk..kmk
        9:lflk.lflk.kflk"""),
    3: (9, """
        12:kkk...kkk
        11:kwfwk.kwwfk
        11:klkffklfkllk
        11:klmlllllmlmk
        10:klllkkkkkkkk
        9:kslslsfwwfflmk
        9:klslslffgggllk
        8:klmlllmfgggglmlk
        8:kllmkmkgggglkllk
        9:klmlmmggllmlmk
        11:kmkkllk.kmk
        10:klkkmkk..kmk
        9:lflk.lflk.kflk"""),
    4: (10, """
        12:kkk...kkk
        11:kwfwk.kwwfk
        11:klkffklfkllk
        11:klmlllllmlmk
        10:klllkkkkkkkk
        9:kslslsfwwfflmk
        9:klslslffgggllk
        8:klmlllmlfggglmlk
        8:kllmkmkmggglkllk
        9:kllkmlkkllkmkk
        10:klkkmkk..kmk
        9:lflk.lflk.kflk"""),
    5: (11, """
        15:kkk
        14:kwffkkfk
        13:kmwkflgkwk
        11:kllmlllllllk
        10:slllsmkkkkkk
        10:slslslkfwffgk
        9:klslslmffggglk
        9:kmllsmkfgggglk
        10:kssmlmkllggk
        10:kmk.kmk.kkmk
        9:lflk.lflk.kflk"""),
    6: (12, """
        14:kkk
        13:kwffkkfk
        12:kmwkflgkwk
        10:kllmlllllllk
        10:slllsmkkkkkk
        9:kslslslkfwfgk
        9:klslslmffgglk
        9:kmllsmkfggglk
        10:kmk.kmkkllmk
        9:lflk.lflk.kfl"""),
    7: (6, """
        18:kk....kk
        17:kwwk..kfwk
        16:kwkfklkfkwk
        15:klmmllklmlgk
        14:kmmmlmmkkkkk
        14:kmlmkkfwwfggk
        13:klmlmkffggglk
        12:klmmlmkllgglk
        11:klmmlklmkkllk
        10:kllmmkmlmkkk
        9:klmllmksllk
        9:klssmk.kmlk
        10:kmslk..kmlk
        10:kslmk...kmlk
        10:kmklmk..kmlk
        9:lflk.lflk.kflk"""),
    8: (13, """
        17:kk....kk
        15:kkwwk..kfwk
        13:kllwkfklkfkwk
        11:kkklmllklmlglk
        10:klmmlmlkkkkkkkk
        9:kllmmmskmkkffffggk
        9:klmsklmlkffwwfgggk
        10:kmklmkkmlklggggk
        9:lflk.lflk.kflk"""),
    9: (8, """
        15:kk....kk
        14:kwwk..kwwk
        13:kwkfklkfkwk
        12:kllmllklkllmk
        12:kmmlllllmmkk
        11:klmkkkkkkkkk
        11:kmmlkfwwffggk
        10:klmlmklffgglk
        10:kllmsmlklllk
        9:klmlmlkskkmk
        10:kmslk..kmlk
        10:kslmk...kmlk
        10:kmklmk..kmlk
        9:lflk.lflk.kflk"""),
}


def _singer_check(pal, rest):
    return [_pose(pal, *_SINGER_CHECK[i]) for i in range(10)]


# A high palm drops in a fan. The dark rear hand stays under the throat.
# Elbow and finger rows are painted through the arc, including the hand
# returning across the chest. A miss curls the web before it unfolds.
_SINGER_PALM = {
    0: (10, """
        12:kk.....kk
        11:kwwk...kwwk
        10:kwkfklklkfkwk
        10:klmllklkllmlk
        11:kmmlllllmmk...fk
        10:kmkkkkkkkkkk..lmlf
        9:klmkfwwfgkmk.kllflk
        9:kllmkfgggklllmllflf
        9:klmskllggkmlfflkflk
        10:kslmkkkkmk.kkk
        10:kmklmk.kmlk
        9:lflkflk.lflk"""),
    1: (11, """
        13:kk....kk
        12:kwwk..kwwk
        11:kwkfklkfkwk
        11:klmllklkllmk
        10:kmmlllllmmk
        10:kmkkkkkkkkk
        9:klmkfwwfgkmk...lfk
        9:kllmkfgggkmlkkllmlf
        10:kslmklgglkmlllflfk
        10:kmklmkkmlkkmffmlf
        9:lflkflk.lflk...lfk"""),
    2: (11, """
        14:kkk
        13:kwffkkfk
        12:kmwkflgkwk
        11:klmlllllllk
        10:slllsmkkkkkk
        10:slslslfwwffk
        9:klslslmffgglmk
        9:kmllsmkgggklmk
        10:kssmlmkllklfk
        10:kmk.kmkkfmlfk
        9:lflk.lflklflfk"""),
    3: (9, """
        14:kkk
        13:kwffkkfk
        12:kmwkflgkwk
        11:klmlllllllk
        11:slmkkkkkkk
        10:slslmlfwwfk
        10:slslslfggglk
        9:kllslsmggglmk
        9:kmllsmklllkmk
        10:kssmlmkkllk
        11:kmlkmlkmlk
        10:kmk.kmlflk
        9:lflk.lflflk"""),
    4: (10, """
        15:kkk
        14:kwffkkfk
        13:kmwkflgkwk
        11:kllmlllllllk
        10:slllsmkkkkkk
        10:slslslfwwffk
        9:klslslmffggglk
        9:kmllsmkgggglmk
        10:kssmlmkllkmk
        11:kmlkmlk.kmk
        10:kmk.kmk.kmlk
        9:lflk.lflkklfl"""),
    5: (10, """
        11:kk.....kk
        10:kwwk...kwwk
        9:kwkfklklkfkwk
        9:klmllklkllmlk
        10:kmmlllllmmk
        10:kkkkkkkkkk.lf
        10:klkfwwffgklfk
        9:kllmkffggmllfk
        9:klmskllggkmlfk
        10:kslmkkkkkkml
        10:kmklmk.kmlk
        9:lflkflk.lflk"""),
    6: (11, """
        11:kk.....kk
        10:kwwk...kwwk
        9:kwkfklklkfkwk
        9:klmllklkllmlk
        10:kmmlllllmmk
        10:kkkkkkkkkk
        9:klmkfwwfgkmlk
        9:kllmkfgggkllk
        10:kslmkllglmlk
        10:kmklmkkmlflk
        9:lflkflk.kflfk"""),
    7: (9, """
        12:kk.....kk
        11:kwwk...kwwk..lfk
        10:kwkfklklkfkwk.klff
        10:klmllklkllmlk.kmlk
        11:kmmlllllmmk.klflf
        10:kmkkkkkkkkkklmlk
        10:klkfwwffgkllflk
        9:kllmkffgggklmk
        9:klmskllgglkkk
        10:kslmkkkkmk
        10:kmklmk.kmlk
        10:klklmk.kmlk
        9:lflkflk.lflk"""),
    8: (12, """
        13:kk....kk
        12:kwwk..kwwk
        11:kwkfklkfkwk
        11:klmllklkllmk
        10:kmmlllllmmk
        10:kmkkkkkkkkk
        9:klmkfwwfgkmkk...lfk
        9:kllmkfgggklmmlfmlfk
        10:kmklmkkmlkkllfllfk
        9:lflkflk.lflk...kfl"""),
    9: (9, """
        12:kk.....kk
        11:kwwk...kwwk
        10:kwkfklklkfkwk
        10:klmllklkllmlk
        11:kmmlllllmmk.klf
        10:kmkkkkkkkkk.kmlfk
        10:klkfwwffgklfllfk
        9:kllmkffgggklmmkk
        9:klmskllgglkkk
        10:kslmkkkkmk
        10:kmklmk.kmlk
        10:klklmk.kmlk
        9:lflkflk.lflk"""),
}


def _singer_web(pal, rest):
    return [_pose(pal, *_SINGER_PALM[i]) for i in range(10)]


# The rear web pushes off into a low leap. Both front feet rise above the
# ground, unfold on impact, then catch the weight on a shortened forearm.
_SINGER_SPRING = {
    0: (10, """
        18:kk....kk
        17:kwwk..kwwk
        15:kkwkfklkfkwk
        13:kkllmllklkllmk
        12:klmmlmlllllmmk
        11:klmlmsmkkkkkkkk
        10:klmskklmkfwwfgglk
        10:kmklmlkmkggggglk
        11:kkmlk.kmkkkkmflk
        10:kmllk..klfk.kflk
        10:kmk
        9:lflk"""),
    1: (13, """
        17:kk....kk
        15:kkwwk..kwwk
        13:kllwkfklkfkwk
        11:kkmmlmllklkllmk
        10:klmmmlmlllllmmk
        9:klmlmsmkkkkkkkkkk
        9:klmskkmlkfwwffglmk
        10:kmklmkmkllggglkmk
        9:lflkflklflkkkkflfk"""),
    2: (11, """
        15:kkk
        14:kwffkkfk
        13:kmwkflgkwk
        11:kllmlllllllk
        10:slllsmkkkkkk
        10:slslslfwwffk
        9:klslslmffggglk
        9:kmllsmkgggglmk
        10:kssmlmkllkmk
        10:kmk.kmkkklmk
        9:lflk.lflk.kflk"""),
    3: (10, """
        14:kkk
        13:kwffkkfk
        12:kmwkflgkwk
        10:kllmlllllllk
        9:slllsmkkkkkk
        9:slslslfwwffk
        8:klslslmffggglk
        8:kmllsmkgggglmk
        9:kssmlmkllkmk
        10:kmlkmlk.kmk
        10:kmk.kmk.kmk
        9:lflk.lflk.kfl"""),
    4: (10, """
        15:kkk
        14:kwffkkfk
        13:kmwkflgkwk
        11:kllmlllllllk
        10:slllsmkkkkkk
        10:slslslfwwffk
        9:klslslmffggglk
        9:kmlmsmkgggglmk
        10:ksslmmkllkmk
        11:kllkmlk.kmk
        10:kmk.kmk..kmk
        9:lflk.lflk.kflk"""),
    5: (10, """
        14:kk...kk
        13:kwwk.kwwk
        12:kwkfklkfkwk
        11:klmllklkllmk
        10:kmmlllllmmmk
        10:kmkkkkkkkkkk
        9:klmlkfwwffgklk
        9:kmlmkffggglmlk
        10:ksmkmlgggkflk
        11:kmklflkk
        10:kmk
        9:lflk"""),
    6: (13, """
        12:kk...kk
        11:kwwk.kwwk
        10:kwkfklkfkwk
        10:klmllklkllmk
        10:kmmlllllmmk
        9:klmkkkkkkkkk
        9:kmlmkfwwffgkk
        9:klkmsmlggglmk
        9:lflkflkkkkflk"""),
    7: (5, """
        18:kk....kk
        17:kwwk..kwwk
        16:kwkfklkfkwk
        15:klmllklkllmk
        14:kmmlllllmmmk
        14:kmkkkkkkkkkkk
        13:klmlkfwwffgglk
        12:klmmlkfggggglk
        11:klmmsklmlllkmfk
        10:kllmmklflkk.kfk
        10:kmlmlkk
        11:kmmlk
        12:kmlk
        12:kmlk
        11:kmlk
        10:kmk
        9:lflk"""),
    8: (13, """
        18:kk....kk
        15:kkkwwk..kwwk
        13:klmlwkfklkfkwk
        11:kkmlmlmllklkllk
        10:klmsmkmllllllmmk
        9:klmkmlkmkkkkkkkkk
        9:kmskmlmlkfwwffgglk
        10:kmklmkkmlkgglkmk
        9:lflkflk.lflkkkflfk"""),
    9: (8, """
        15:kk....kk
        14:kwwk..kwwk
        13:kwkfklkfkwk
        12:klmllklkllmk
        11:kmmlllllmmmk
        11:kmkkkkkkkkkk
        10:klmlkfwwffgglk
        10:kmlmkfggggglk
        10:kmmsklmlllkmfk
        10:kmllklflkk.kfk
        11:kmlk
        11:kmk
        10:kmk
        9:lflk"""),
}


def _singer_lunge(pal, rest):
    return [_pose(pal, *_SINGER_SPRING[i]) for i in range(10)]


# The foreground traveler and the game rim conceal a short whiff at x24.
# Pull the shoulder back and draw an empty arc ending at x21 or x22. Keep
# the six rose pixels visible while the hand and chin turn above the heel.
_GLASS_SHORT = (
    {
        2: (17, """
            17:kkk
            16:klyyk
            13:kkkmykylk
            11:kwwaalmylllk
            10:klallaaasmkk
            10:klmlararwawk
            9:klaaalrrhalmk
            9:klmsslahawlslk
            10:ksllmmsk.kllk
            10:klmkk...kallk
            8:kmlllak..kllwk"""),
        5: (16, """
            15:kkk
            14:klyyk
            11:kkkmykylk
            9:kwwaalmylllk
            9:klallaaasmkk
            9:klmllararwaklw
            9:klaaalrrhalkal
            9:klmsslahawllwk
            10:ksllmmsklssk
            10:klmkk...kmk
            10:klk.....ksmk
            8:kmlllak...kmlk"""),
        6: (18, """
            16:kkk
            12:kkkklyyk
            11:kwwalmykylk
            10:klallamylllk
            9:klmallaaasmkk
            9:klaaalrarwawk
            9:klmssmrrhalmk
            10:ksllmlhawllw
            10:klmkk.kkllak
            8:kmlllak...klmk"""),
    },
    {
        2: (16, """
            16:kkk
            15:klyyk
            12:kkkmykylk
            10:kwwaalmylllk
            10:klallaaasmkk
            9:klmllararwakmk
            9:klaaalrrhalmml
            9:klmsslahawllsk
            10:ksllmmsk.sllk
            10:klmkk...sllk
            10:klk.....klaw
            8:kmlllak...klmk"""),
        5: (14, """
            17:kkk
            16:klyyk
            13:kkkmykylk
            12:kwalmylmlk
            11:kwallasmkk
            11:klmararwawmk
            10:klmalrrhasmml
            9:klaaslahawslmk
            9:klmssmlmsksllk
            10:kslllmsk.klaw
            11:ksmmk...kslk
            10:klmk....kmk
            10:klk......kmk
            8:kmlllak...kmlk"""),
        6: (16, """
            16:kkk
            15:klyyk
            12:kkkmykylk
            10:kwwaalmylllk
            10:klallaaasmkk
            9:klmllararwamk
            9:klaaalrrhamml
            9:klmsslahawllk
            10:ksllmmsksllk
            10:klmkk...kalw
            10:klk.....kllk
            8:kmlllak...klmk"""),
    },
    {
        2: (18, """
            17:kkk
            12:kkkkklyyk
            11:kwwaalmykylk
            10:klalllamylllk
            9:klmallaaasmkk
            9:klaaalrarwawk
            9:klmssmrrhalsk
            10:ksllmlhawklk
            10:klmkk.kklalwk
            8:kmlllak..kllwk"""),
        5: (18, """
            14:kkk.kkk
            12:kkwwaklyyk
            11:klallmykylk
            10:klmlllmylllk
            9:kllallaaasmkk
            9:klmslararwawlw
            9:kssmlmrrhalalw
            10:klmmmlhawslkk
            10:klmkk.kkslllw
            8:kmlllak...klmk"""),
        6: (18, """
            16:kkk
            12:kkkklyyk
            11:kwwalmykylk
            10:klallamylllk
            9:klmallaaasmkk
            9:klaaalrarwawk
            9:klmssmrrhalsk
            10:ksllmlhawllk
            10:klmkk.kklalw
            8:kmlllak..kllwk"""),
    },
)


# For the little frog the warm spot stays behind the web. Long and short
# hind folds are separate drawings. A planted far hand supports a single reach.
_GLASS_TORSO = {
    "watch": (16, """
        18:kkk
        17:klyyk
        14:kkkmykylk
        12:kwwaalmylllk
        11:klallaaasmkk
        10:klmlararwawk
        9:klaaalrrhalmk
        9:klmsslahawmk
        10:ksllmmsk.klk
        10:klmkk....kmk
        10:klk......ksmk
        8:kmlllak....kmslk"""),
    "lean": (17, """
        19:kkk
        17:kklyyk
        14:kkklmykylk
        12:kwwaaalmylllk
        11:klallaalasmkk
        10:klmllararwawk
        9:klaaaalrrhamk
        9:klmssmlahawmk
        10:kslllmsk.klk
        10:klmkk....ksmk
        8:kmlllak....kmslk"""),
    "turn": (16, """
        17:kkk
        16:klyyk
        13:kkkmykylk
        11:kwwaalmylllk
        10:klallaaasmkk
        10:klmlararwawk
        9:klaaalrrhalmk
        9:klmsslahawmk
        10:ksllmmsk.klk
        10:klmkk....kmk
        10:klk......ksmk
        8:kmlllak....kmslk"""),
    "rise": (14, """
        18:kkk
        17:klyyk
        15:kkmykylk
        14:kwalmylmlk
        13:kwallasmkk
        12:klmararwawk
        11:klmalrrhamk
        10:klaaslahawk
        9:klmssmlmskk
        10:kslllmsk.klk
        11:ksmmk...kmk
        10:klmk.....kmk
        10:klk......ksmk
        8:kmlllak....kmslk"""),
    "fold": (18, """
        18:kkk
        13:kkkkklyyk
        11:kwwaalmykylk
        10:klalllamyllllk
        9:klmallaaaasmkk
        9:klaaalrarwawk
        9:klmssmrrhamk
        10:ksllmlhawmk
        10:klmkk.kksmk
        8:kmlllak...kmslk"""),
    "coil": (18, """
        14:kkk.kkk
        12:kkwwaklyyk
        11:klallmykylk
        10:klmlllmylllk
        9:kllallaaasmkk
        9:klmslararwawk
        9:kssmlmrrhamk
        10:klmmmlhawmk
        10:klmkk.kksmk
        8:kmlllak...kmslk"""),
}


def _glass_recover(rest, pal, variant):
    # The paired wrists fold back inside the raised knees. Keep the pane
    # and the web outlines fixed while the light shifts onto the pads.
    image = rest.copy()
    if variant == 0:
        _rows(image, pal, 24, "19:alm 19:mlk 18:mlsk 18:laalk")
    elif variant == 1:
        _rows(image, pal, 24, "11:kla 11:smm 11:kalm 10:llaak")
        _rows(image, pal, 24, "19:am 19:mlk 18:mlsk 18:laalk")
    else:
        _rows(image, pal, 25, "11:smm 11:kalm 10:llaak")
    return image


# The wrist needs a continuous light path, including the diagonal approach.
# Paint the near arm and the separate pads with native rows. A transparent
# opening below the muzzle is deliberate. Preserve all six heart pixels.
_SINGLE_ARM = {
    0: ("watch", 19, """
        25:klk
        25:alk
        24:klaw
        19:ls..slalk
        18:wlllaalmk
        19:ksllssk
        19:kmkk"""),
    1: ("lean", 22, """
        24:klw
        20:ls.kslaw
        19:wllaallk
        19:ksllssk
        19:ksmk"""),
    3: ("turn", 22, """
        19:llk
        18:wls
        18:als
        17:klak
        17:klwmk
        19:kmslk"""),
    7: ("rise", 13, """
        25:klk
        25:alk
        24:klaw
        24:slak
        25:alk
        24:alsk
        20:wwkals
        20:llals
        19:wllsk
        19:kssk"""),
    8: ("fold", 22, """
        25:klk
        25:alk
        19:ls.ksllaw
        19:lllaalwk
        19:kssssk"""),
    9: ("watch", 20, """
        24:lk
        23:kal
        19:ls.alsk
        18:wllalwk
        19:kllssk"""),
}


def _glass_single(pal, rest):
    out = []
    for i in range(10):
        if i in _GLASS_SHORT[0]:
            im = _pose(pal, *_GLASS_SHORT[0][i])
        elif i == 4:
            im = _glass_recover(rest, pal, 0)
        else:
            key, y, span = _SINGLE_ARM[i]
            im = _pose(pal, *_GLASS_TORSO[key])
            _rows(im, pal, y, span)
        out.append(im)
    return out


# Two hands open vertically on the same side of the traveler. The extended
# rear leg takes the entire load until the nearer hand comes back underneath.
_VAULT = {
    "spring": (12, """
        19:kkk
        18:klyyk
        16:kkmykylk
        15:kwalmylmlk
        14:kwallasmkk
        13:klmararwawk
        12:klmalrrhamk
        11:klaaslahawk
        11:klmssmlmsk
        12:kslllmsk
        13:ksmmk
        12:klmk
        11:klmk
        10:klmk
        10:klk
        8:kmlllak"""),
    "brace": (14, """
        20:kkk
        19:klyyk
        16:kkkmykylk
        14:kwwaalmylllk
        13:klallaaasmkk
        12:klmlararwawk
        11:klaaalrrhalmk
        11:klmsslahawmk
        12:ksllmmsk
        12:ksmmk
        11:klmk
        10:klmk
        10:klk
        8:kmlllak"""),
    "high": (8, """
        19:kkk
        18:klyyk
        16:kkmykylk
        15:kwalmylmlk
        14:kwallasmkk
        13:klmararwawk
        13:kllarrhamk
        12:klaaslhawk
        12:klmssmlmsk
        12:kslllmsk
        13:ksmmk
        14:klmk
        14:klmk
        13:klmk
        12:klmk
        11:klmk
        10:klmk
        10:klk
        10:kmk
        8:kmlllak"""),
}


def _glass_clasp(pal, rest):
    # Upper left of the visible pane. Keep the heart framed as the leg
    # folds and the near wrist returns, including on a miss.
    windows = ((16,17),(16,19),(14,21),(14,23),(14,22),
               (14,19),(14,21),(16,13),(15,22),(16,17))
    # The far palm is darker, with a different reach. It draws behind the head.
    data = (
        ("spring", ((19,17),(22,18),(25,17)), (16,"25:mlk 24:mml 25:sl"),
         ((21,19),(22,22),(25,22)), (20,"25:lk 24:kalw 24:lalk 25:lk")),
        ("brace", ((20,19),(23,20),(25,19)), (18,"25:mk 24:mmk 25:sm"),
         ((20,21),(22,23),(24,23)), (21,"24:lk 23:kalw 23:lalk 24:lk")),
        None,
        ("coil", None, None, ((19,24),(20,25),(19,26)), (25,"19:lk 18:kal 18:lalk")),
        None,
        None,
        None,
        ("high", ((19,14),(22,14),(25,12)), (11,"25:mk 24:mml 25:sl"),
         ((21,15),(22,17),(25,16)), (14,"25:lk 24:kalw 24:lalk 25:lk")),
        ("lean", ((20,22),(22,23),(25,21)), (20,"25:mk 24:mml 25:sl"),
         ((20,23),(22,25),(25,25)), (23,"25:lk 24:kalw 24:lalk 25:lk")),
        ("spring", ((19,17),(21,19),(23,18)), (17,"23:mk 23:mml"),
         ((21,19),(22,22),(22,23)), (22,"22:lk 21:kalw 22:llk")),
    )
    out = []
    for i, command in enumerate(data):
        if i in _GLASS_SHORT[1]:
            im = _pose(pal, *_GLASS_SHORT[1][i])
        elif command is None:
            im = _glass_recover(rest, pal, 1)
        else:
            shape, far, far_hand, near, (y, span) = command
            im = _sheet()
            if far is not None:
                _arm(im, pal, far, "k", "m", (), ("l", *far_hand))
            layers = _VAULT if shape in _VAULT else _GLASS_TORSO
            _rows(im, pal, *layers[shape])
            _arm(im, pal, near, "s", "l", (), ("a", y, span))
        left, top = windows[i]
        assert im.getpixel((left+2,top+2)) == pal["h"]
        _rows(im, pal, top, f"{left}:wrwrw {left}:wrrhw {left}:awhaw")
        out.append(im)
    return out


def _glass_rake(pal, rest):
    # Four spread pads in the first pose. The forearm comes back under the
    # chest, dragging well below the jaw. The high rake passes above the eye.
    data = (
        ("coil", ((19,24),(20,24),(23,23),(25,23)), ((20,23),(22,22)), (21,"25:lw 24:kal 24:lmlw 24:klk 25:lw")),
        ("fold", ((19,24),(21,25),(23,25),(24,24)), ((21,24),(23,24)), (23,"24:lw 23:kalw 24:lk 25:lw")),
        None,
        ("turn", ((19,22),(19,24),(16,25)), (), (24,"15:lk 15:all 15:klw")),
        None,
        None,
        None,
        ("turn", ((19,22),(21,24),(24,21),(25,18)), ((23,21),(24,19)), (15,"25:lw 24:kal 24:lmlw 24:klk 25:lw")),
        ("coil", ((19,24),(20,25),(23,26),(25,25)), ((20,24),(23,25)), (23,"25:lw 24:kal 24:lmlw 24:klk 25:lw")),
        ("turn", ((19,22),(21,24),(23,22)), ((20,23),), (20,"23:lw 22:kal 22:lmlw 22:klk 23:lw")),
    )
    out = []
    for i, command in enumerate(data):
        if i in _GLASS_SHORT[2]:
            im = _pose(pal, *_GLASS_SHORT[2][i])
        elif command is None:
            im = _glass_recover(rest, pal, 2)
        else:
            shape, path, shine, (y, span) = command
            im = _pose(pal, *_GLASS_TORSO[shape])
            _arm(im, pal, path, "s", "l", shine, ("a", y, span))
        out.append(im)
    return out


def frames(name, rest, variant):
    """Return ten cels. All offsets and gameplay event ownership belong to the renderer."""
    if rest.size != (32, 32) or rest.mode != "RGBA":
        raise ValueError("Expected a centered native 32 by 32 RGBA profile")
    if name not in LABELS or variant not in (0, 1, 2):
        raise ValueError((name, variant))
    pal = {letter: rest.getpixel(pos) for letter, pos in SAMPLES[name].items()}
    if len(set(pal.values())) != len(pal) or any(c[3] != 255 for c in pal.values()):
        raise ValueError("The supplied rest does not match the W18 or W20 profile landmarks")
    if name == "summit_singer":
        implementation = (_singer_check, _singer_web, _singer_lunge)[variant]
    else:
        implementation = (_glass_single, _glass_clasp, _glass_rake)[variant]
    return implementation(pal, rest)

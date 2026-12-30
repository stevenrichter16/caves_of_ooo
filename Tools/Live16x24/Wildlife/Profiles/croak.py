"""The Singer checks a chest, boot or hood with the inflated throat.

All poses face the right half of the map before reflection. The two pads
at the heel stay on row 21 in screen space. Up and down have two pixels
of registration for the round cap. Compact side views follow the gap
between the other two bodies when the corner is occupied.
"""
from throat import _pose, SAMPLES

# Body is at the bottom for the overhead turn. A pale bottom lip
# crosses the dark mouth between the two ears of the gold pouch.
_RISE = """
  12:kklllmllkk
  11:kwffkkffwlk
  10:klwfkllkfwlk
  10:klmlkffklmlk
  9:klkkllmmllkllk
  9:klklklklklklmk
  9:kmklklklklkmlk
  9:kllklklkllkmlk
  10:kllmmmmllklmk
  10:klmkllmlkmlk
  10:klmk.kk.kmlk
  10:klmk....kmlk
  10:kmk......kmk
  9:lflk......klfl"""
_HIGH = """
  14:kkkkk
  13:kfwwflk
  12:kfggggglk
  12:klggggggk
  12:kllgggglk
  12:kkkkkkkkk
  12:klffffflk"""
_PRESS = """
  12:kkkkkkkkk
  11:klfwwfffglk
  11:klggggggglk
  12:kllgggllk
  12:kkkkkkkkk
  12:kllfffllk"""
# The back puffs up first on the low push. The pads stop at the
# same bank as in profile while the throat drops between the hands.
_LOW_BODY = """
  11:kkk......kkk
  10:klmlkkkkkkmlk
  10:klklmmllmmlkk
  10:klklklklklmlk
  9:klmklklklklllk
  9:klmlklklklmllk
  9:kmmkllmmlkkmmk
  9:klkkkwfkklfwkkk
  9:klkkfwflklwfkml
  8:lflklkflmlfklkfl
  11:kllmllllmllk
  11:klkkkkkkkkmk
  10:kmkfwwffffklmk
  10:klklfgggglklmk
  9:lflklggggglkflk"""
_LOW = """
  12:kllgggllk
  13:klllllk
  14:kkkkk"""
_FLAT = """
  11:kllggggllk
  12:kllllllk
  13:kkkkkk"""
# Head and rump share a contour on the side. Keep the break below
# the elbow throughout the arm of the stroke that bears the load.
_SIDE = """
  15:kkk..kkk
  14:kwffkkfwfk
  13:klwkfllkfmk
  11:kklllmllllmlk
  10:klllkllkkkkkkk
  9:klklklklkfwwffflk
  9:klklklklkfggggggglk
  9:kllklklkklgggggggglk
  10:ksmlmlkmlkllggggglk
  10:kmklmk.kmlkklkk
  9:lflk.lflk.kflk"""
_HELD = """
  14:kkk..kkk
  13:kwffkkfwfk
  12:klwkfllkfmk
  11:kklllmllllmk
  10:klklklklkkkkk
  9:kllklklklfwwfffglk
  9:klmlklklkffggggggglk
  9:klmslmlmkllggggggglk
  10:kmklmkkmlkkllllk
  9:lflk.lflk.kflk"""
# A turned face instead of a diagonal translation. The nearer heel
# and elbow pull in under the flank while the lip clears the neighbor.
_CROWN = """
  28:kkk
  25:kkfflk
  24:kfwgglk
  22:kllgggglk
  20:kkfklgggglk
  19:kwflkllllk
  18:klkflkkkkk
  17:klllllmkk
  16:klmmkllmk
  16:klmmkllk
  15:klmlklmlk"""
_CROWN_PRESS = """
  27:kkkk
  25:kkwffk
  24:kffgglk
  21:kkllgggglk
  19:kkffkllgglk
  18:kwfkllkkkk
  17:klkfllllk
  16:klllmlllk
  16:kllmklllk
  15:klmlklmlk
  15:klmlklmlk"""
_RIDGE = """
  13:kkllklklkmk
  12:kmlklklklmk
  12:klmlklkmlk
  11:kmlmlmklmk
  9:kfllmlmkkmk
  9:klmmslk.klmk
  10:klmmk..klmk
  10:kmslk...kmk
  10:klmk....kmk
  10:kmk.....kmk
  9:lflk....lflk"""
_TUCK_HIGH = """
  28:kkk
  26:kkffk
  24:kfwgglk
  23:kfggggk
  19:kkk.kgggk
  18:kwflklggk
  17:klkflllkk
  15:kkkllmlmlk
  15:kflmmkllmk
  16:kllmkllk
  15:klmlklmlk"""
_TUCK_PRESS = """
  27:kkkk
  26:kfffk
  24:kfwgglk
  23:klggglk
  18:kkk.klggk
  17:kwflkllkk
  16:klkflmllk
  16:kllmlmllk
  16:kmmmkllk
  15:klmlklmlk
  15:klmlklmlk"""
_BANK = """
  11:kkk
  10:klllk...kkk
  9:klmfmlk.klmlk
  9:klmkllkkmllmk
  9:klmklmlmlmkllk
  10:klmkllmllmmk
  10:kmklklklklmlk
  10:klklklklkllmk
  10:kmkklklklmlmk
  9:lflk.llmmlmlmk
  13:kmlmkmllkk"""
_SLOPE = """
  14:kllmklkwfk..kkk
  15:kllmlklwflkkffwk
  16:klmlklkflmlfkfk
  17:kmlklllllmllk
  17:klmkkkklkkkkkk
  17:kmk..kfwwffggk
  16:lflk..klggggglk
  23:klgggglk
  24:klllllk
  26:kkkkk"""
_BEND = """
  14:kllmklkwfk.kkk
  15:kllmlklwflkffwk
  16:klmlklkflmfkfk
  17:kmlkllllmllk
  17:klmkkkklkkkkk
  17:kmk..kfwwffglk
  16:lflk.kllggggglk
  22:kllgggglk
  24:klllllk
  27:kkkk"""
_TUCK_LOW = """
  14:kllmklkwfk
  15:kllmlkwfl
  16:klmklkfk
  17:kmlkllk
  18:kmlklk
  20:klllkk
  21:kkffggkk
  22:kfwgggglk
  23:klgggllk
  26:kkkkk"""
_TUCK_BEND = """
  14:kllmklkwfk
  15:kllmlkwfl
  16:klmklkfk
  17:kmlkllk
  18:kmlklk
  20:kllkk
  21:kklffkkk
  22:kfwgggglk
  22:kllgglllk
  26:kkkkk"""

# The hind webs stay in the same pocket on the release. A miss has
# already lost its breath before the two compressions ever meet.
_EXHALE = """
  14:kkkkk
  13:kfwfflk
  12:kllgggllk
  12:kkkkkkkkk
  12:kllmffmlk"""
_PUFF = """
  14:kkkk
  13:kfwflk
  12:kllgglllk
  12:kkkkkkkkk"""
_BREATH = """
  14:kkkk
  13:klfflk
  12:kkkkkkkkk"""
_SHRINK = """
  10:klmkllmlkmlk
  10:kmlmkkkkmlmk
  9:lflk......klfl"""
_UNDER = """
  11:kkk......kkk
  10:klmlkkkkkkmlk
  10:klklmmllmmlkk
  9:klklklklklmlmk
  9:klmklklklklllk
  9:klmlklklklmllk
  9:kmmkllmmlkkmmk
  9:klkkkwfkklfwkkk
  9:klkkfwflklwfkml
  8:lflklkflmlfklkfl
  11:kllmllllmllk
  11:klkkkkkkkkmk"""
_SHORT = """
  14:kkk..kk
  13:kwffkkfwk
  12:klwkflkfmk
  11:kllmmllmmlk
  10:klklklklkkk
  9:kllklklkfwwfk
  9:klmlklklfgglk
  10:kmllllklglk
  10:kmklmkkmlk
  9:lflk.lflk.klk"""
_EMPTY = """
  13:kkk..kk
  12:kwffkkfwk
  11:klwkflkfklk
  10:kllmmllmmlk
  9:kllklklklkkkk
  9:klmklklkfwwlk
  9:klmlklklfgglk
  10:kmlmlkllglk
  10:kmklmkkmlk
  9:lflk.lflk.klk"""
_WIND = """
  13:kkk..kk
  12:kwffkkfwk
  11:klwkflkfklk
  10:kllmmllmmlk
  9:kllklklklkkkk
  9:klmklklkfwwlk
  9:klmlklklfgglk
  9:klmllmlklglk
  10:kmllmkllllk
  10:kmklmkkmlk
  9:lflk.lflk.klk"""

def attacks(rest, original):
    pal = {k: rest.getpixel(xy) for k,xy in SAMPLES["summit_singer"].items()}

    def pose(y, *pieces):
        return _pose(pal, y, " ".join(pieces))

    def begin(piece, stop):
        return " ".join(piece.split()[:stop])

    out = dict(enumerate(original))
    out.update({
        0: pose(11, _SIDE), 1: pose(12, _HELD),
        3: pose(11, """12:kkk...kkk 11:kfwwkkkwwfk 11:kfkflllfkflk
                      10:kllllmlmlllllk 9:kllmlkkkkkkkkk 9:klslslklfwwflk
                      8:kslslslkfgggflk 8:klmsmsklggggglmk
                      9:klmkklkllllkmlk 10:kmk.klmkk.kmk 9:lflk.lflk.klflk"""),
        4: rest.copy(),
        5: pose(12, _SHORT), 6: pose(12, _EMPTY),
        7: pose(3, _HIGH, _RISE),
        8: pose(10, _LOW_BODY, "12:kfggggglk", _LOW),
        9: pose(4, _PRESS, _RISE),
        10: pose(2, _TUCK_HIGH, _RIDGE),
        11: pose(10, _BANK, _TUCK_LOW),
        12: rest.copy(), 13: pose(11, _WIND),
        14: pose(6, _PUFF, begin(_RISE,9), _SHRINK),
        15: pose(7, _BREATH, begin(_RISE,9), _SHRINK),
        16: pose(11, _UNDER, "12:kfwwfgglk 13:klllllk 14:kkkkk"),
        17: pose(11, _UNDER, "12:kffgglllk 13:kkkkkkk"),
        18: pose(10, _LOW_BODY, "12:kfggggglk", _FLAT),
        19: pose(10, _BANK, _TUCK_BEND),
        20: pose(2, _TUCK_PRESS, _RIDGE),
        21: pose(2, _CROWN, _RIDGE),
        22: pose(10, _BANK, _SLOPE),
        23: pose(2, _CROWN_PRESS, _RIDGE),
        24: pose(10, _BANK, _BEND),
        25: pose(5, _EXHALE, begin(_RISE,9), _SHRINK),
        26: pose(12, _UNDER, "12:kfwwffglk 12:kllgggllk 13:kkkkkkk"),
        27: pose(7, """19:kkk.kk 17:kwffkfwk 15:klkflkfkl 15:klmlmmllk
                       14:klkklllllk 15:klmkfwwfk 14:klmlkfgglk 13:kllmlklglk
                       12:klmlmlkmkk 11:kllkmkklmk 10:klmlmk.klmk 10:kmslk...kmk
                       10:klmk....kmk 10:kmk.....kmk 9:lflk....lflk"""),
        28: pose(12, begin(_BANK,10), """13:kllmklkwfk 14:kllmlkwflk
                     15:klmklkfkk 16:kmlklll 17:klmkkkk
                     19:klfwfk 21:klllkk 22:kkkk"""),
    })
    return out

"""Sky-Sari's ordinary adjacent rake. Keep the six airborne originals separate.

All stamps face east, with top-down coordinates in the 32x32 attack cell.
Only the six low hit/pressure drawings receive a 2 px downward displacement.
The marked stoop, planted body, timing and palette stay in their own sources.
"""
from PIL import Image
from aviary import draw
from talons import Cel, SKY, CHEST, TAIL, HEAD, FOOT


def _paint(*layers):
    cel = Cel(SKY)
    for left, top, rows in layers:
        cel.paint(left, top, rows)
    return cel.image


# The far leg and toe stay at the same ground line on a sideways rake.
# Fold the outermost feather so it cannot touch a body behind the bird.
_SUPPORT = (13, 19, ".kkk/.kctk/.kbk/.kgyk/.kbkk")
_FAN = (8, 5,
        "kk/kmpkk/kkmppkk/.kcmpppk/kkccmpppk/kctcmpppk/"
        ".kttctcmppk/kctttctmmk/ktttttccck/.ktktktck/..kk.k.k")
_HALF = (8, 8,
         "kkk/kcmppkk/.kccmppkk/kkctcmpppk/kcttcmpppk/"
         ".ktttccmk/kttttcck/ktcttck/.kkktk/...kk")
_BACK = (8, 11,
         "..kkkkk/kkmppppkk/kctcmpppmk/kkttcmpppk/"
         "kcttctmmpk/.kttttctmk/..kkktctk/....kk.k")
_GATHER = (8, 13,
           "......kkk/....kpppmk/...kppmctk/..kmmpctk/.kmmpcttk/"
           ".kmctcttk/kcctcttk/kctttk/ktktk/kk.k")
_CURL = (16, 16,
         "........kkkk/......kkygyyk/..kppkyykkbk/.kppmygyyyyk/"
         "kmmcyyk..kkk/.kkkbykkbk/....kk")
_SHORT = (15, 15, "....kk/...kyyk/..kmybk/.kmyyyk/kpmk.by/kmckk.k/.kkk")
_CLUTCH = (14, 15, "....kk/...kyyk/..kmykk/.kpmyyyk/kppmk.bk/kmmkybk/.kk.kk")
_PULL = (14, 17, "..kkk/.kppmk/kppmmyk/kkmcyyyk/.kkbykkb/..kkk.k")


def _side(wing, head, hx, hy, foot, brace=True):
    return _paint(TAIL["rest"], _SUPPORT, CHEST["brace" if brace else "stand"],
                  foot, wing, (hx, hy, HEAD[head]))


# A bird attacking high leans back and sweeps the heel past its cheek.
# The hooked bill stays to the left of the raised leg. Only the claws
# reach into the upper cell. The dark wedge is the counterbalancing wing.
_LOOK_UP = ("...kkkk/.kkpsspkk/kmppkkgyk/kppmkrkyk/kmppmppkk/"
            ".kpppk~k/..kmppk/...kspk/....kk")
_HIGH_BODY = (10, 8,
              "....kkkk/...kmpppk/..kcmpmpk/.kctkmpppk/kcttkmpppk/"
              "kttttcmppk/kttcttcmk/.kttctck/..kkctk/....kk")
_SWEEP = (8, 11,
          "....kkk/...kmppk/..kmppctk/.kmppcttk/kmpctcttk/"
          "kmpctttk/kctctttk/kttcttkk/ktktktk/kktktk/.kk.k")
_BACK_BEAT = (6, 4,
              "kk/kppkk/.kmpmkk/.ktcmppkk/..kctcmppk/"
              "..kctttcmk/..kkctttck/..kcttttk/..kcttktk/...kk.kk")
_CLOSE = (8, 9,
          "kkk/kmppkk/kkmpppkk/kctcmpppk/ktttcmppk/"
          ".kcttctcmk/kctttttck/.ktttktk/..kk.kk")
_TRAIL = (9, 14, "..ktck/.ktctk/kcttk/kttk/kck/kk")
_BALANCE = (12, 15, "..kk/.kcmk/kcttk/.kctk/.kbyk/..kyyk/..kbk/...k")
_HIGH = (
    (13, 1,
     "..kk.kkk/.kyykyyk/.kbygyyk/.kk.kyyk/....kyyk/.....kyk/.....kbk/"
     "....kymk/....kpmk/...kppmk/..kppmk/.kppmk/kpmmk/kmck/.kk"),
    (13, 1,
     "..kk..kk/..kyykyk/.kykgyyk/.kk.kyyk/....kbyk/....kyyk/....kyyk/"
     "....kymk/....kpmk/...kppmk/..kppmk/.kppmk/kmck/.kk"),
)
# Between the two crowded corners, a short toe turns inward. If the
# adjacent cells are both clear, the other toe can spread into the gap.
_UP_CORNER = (
    (17, 1,
     "..........kk.k/........kkyygk/......kkyyykkk/.....kkyyk/"
     "....kkbygk/....kmyyk/...kppmkk/..kpppmk/.kppmmk/kpmmkk/kcmk/.kk"),
    (17, 1,
     "..........kkkk/........kkyygk/......kkybykkk/.....kkyyk/"
     "....kbyyk/...kmyyyk/...kppmkk/..kpppmk/..kpmck/.kcmk/.kk"),
)
_UP_SPREAD = (
    (17, 1,
     ".........kk.kk/........kyykyk/.......kbyygyk/......kyyyk.k/"
     ".....kbyykyyk/....kmyykk.k/...kpppmk/..kpppmk/.kppmmk/kpmmkk/kcmk/.kk"),
    (17, 1,
     "..........kkkk/........kkyygk/.......kyykbyk/......kbyykkk/"
     ".....kyyyykk/....kmykkbk/...kpppk/..kpppmk/..kpmck/.kcmk/.kk"),
)
_TURN_HIGH = (15, 6,
              ".....kk/....kyyk/....kbk/....kyyk/....kyyk/"
              "...kyyk/..kymk/.kpmck/kppmk/kmck/.kk")
_TURN_BACK = (15, 7,
              ".....kkk/....kyygk/...kyykbk/...kyykk/...kmyyk/"
              "..kppmk/.kpmck/kppmk/kmck/.kk")
_TURN_OUT = (15, 7,
             ".....kkk/....kyygk/....kykbk/....kyyk/...kyyk/..kymk/"
             ".kpmck/kppmk/kmck/.kk")


# The body tips into the diagonal. Bend the feathered thigh up in
# front of the near shoulder. Keep the other leg trailing well below it.
_HIGH_FLANK = (11, 7,
               ".....kkkk/...kkmpppk/..kcmpppspk/.kctkmppppk/kcttkmmpppk/"
               "kttttctmmk/kttcttcckk/.kttctck/..kkctk/....kk")
_DIAG_WING = (8, 9,
              "......kkkk/....kkmppmk/...kmpppctk/..kmppctttk/.kmmpctctk/"
              "kmmpctttkk/kcttctctk/kttcttkk/ktktktk/kktktk/.kk.k")
_REAR_LEG = (13, 14, "..kkk/.kcmtk/kctk/.kbykk/..kyyk/..kbk/...k")


def _up(foot, press=False):
    if foot in _UP_CORNER or foot in _UP_SPREAD:
        return _paint(_TRAIL, _REAR_LEG, _HIGH_FLANK, _BACK_BEAT if press else _DIAG_WING,
                      (10 if press else 11, 6 if press else 5, _LOOK_UP), foot)
    return _paint(_TRAIL, _BALANCE, _HIGH_BODY, _CLOSE if press else _SWEEP,
                  (8 if foot in _HIGH else 9, 7 if press else 6, _LOOK_UP), foot)


# On the downward reach the far leg braces behind a rounded thigh.
# Two dark notches divide the near toes from the hook of the bill.
_LOOK_DOWN = ("..kkkkk/.kmppspk/kmppppkkk/.kpmkrkggk/"
              "..kmppmkyk/...kmpkkbk/....kk~~k")
_LOW_WING = (8, 5,
             "kk/kppk/kkmpkk/.kcmpmk/kkccmppk/kctcmpppk/"
             ".kcttcmppk/kttttctcmk/ktctttctk/.kttcttk/..kktkk/...kk")
_LOW_BODY = (9, 12,
             "...kkkk/..kcmpmk/.kcttmppk/kctttmpppk/kttctkmppk/"
             ".kttttkmmpk/..ktkttcmk/...kttctk/....kkkk")
_LOW_BRACE = (10, 17, "..kkk/.kcmk/.kctk/kbyyk/kkbk")
_LOW = (
    (12, 19,
     "..kkkk/.kpppmk/kpppmmk/kmpmmmk/.kkbyyk/...kyyk/.kkyyykk/"
     "kgyygyyyk/kykkykbyk/kb.kk.kyk/k....kbyk/.....kk"),
    (12, 19,
     "..kkkk/.kpppmk/kpppmmk/kmpmmmk/.kkbyyk/..kyyyk/..kyyykk/"
     ".kykgyyyk/.kbkkkbyk/.kk..kyk/....kbyk/....kk"),
)
_DOWN_CORNER = (
    (14, 18,
     ".kkkk/kpppmk/kpppmmk/.kmmppmk/..kmpmmmk/...kkppmk/"
     ".....kbyyk/......kgyyk/.......kbyykyyk/.......kk.kkyyyk/"
     "...........kbkyyk/...........kk.kyk/..............kkk"),
    (14, 18,
     ".kkkk/kpppmk/kpppmmk/.kmmpmpk/..kmpppmk/...kkppmk/"
     ".....kbyyk/......kgyyk/........kyykyyk/........kbkkyyyk/"
     "........kk.kbyyyk/...........kk.kyk/..............kkk"),
)
_DOWN_SPREAD = (
    (14, 18,
     ".kkkk/kpppmk/kpppmmk/.kmmppmk/..kmpmppmk/...kkppmmyk/"
     "......kbyyyk/.......kygyykkk/........kykkbyyk/........kbk.kyyyk/"
     "........kk..kkyyk/............kykyk/............kk.kk"),
    (14, 18,
     ".kkkk/kpppmk/kpppmmk/.kmmppmk/..kmpmppmk/...kkppmmk/"
     "......kbyyk/.......kyyykk/........kygyyyk/........kbkkkyyk/"
     "........kk..kyyyk/............kbkyk/............kk.kk"),
)
_LOW_PULL = (13, 17, ".kkkk/kpppmk/kpppmk/.kmmyk/..kbyk/..kyyyk/..kbkyk/..kk.kk")
_LOW_OUT = (14, 17, ".kkkk/kpppmk/kpppmyk/.kmmcyyk/..kkbyyk/....kyyk/....kbkyk/....kk.kk")


_DOWN_WING = (8, 7,
              "kk/kmpkk/kkmppkk/.kcmpppkk/kkccmppppk/kctctcmpppk/"
              ".kttctcmpppk/kkctttctmmk/ktttttcccmk/.ktktktctk/..kk.kk.k")
_DOWN_FLANK = (11, 13,
               "...kkkkk/..kcmpmpk/.kcttmpppk/kctttmppppk/kttctkmpppk/"
               ".kttttkmmpk/..ktkttcmk/...kttctk/....kkkk")
_DOWN_CHEST = (15, 18, ".kkkkk/kppppmk/kpppppmk/.kmmmcmk/..kkkmmkk")


def _down(foot, press=False):
    if foot in _DOWN_CORNER or foot in _DOWN_SPREAD:
        return _paint(TAIL["rest"], _LOW_BRACE, _DOWN_FLANK, _HALF if press else _DOWN_WING,
                      _DOWN_CHEST, foot, (13, 14 if press else 13, _LOOK_DOWN))
    return _paint(TAIL["rest"], _LOW_BRACE, _LOW_BODY, _HALF if press else _LOW_WING,
                  foot, (11, 13 if press else 12, _LOOK_DOWN))


def attacks():
    rest = Image.new("RGBA", (32, 32))
    rest.paste(draw("sky_sari"), (8, 8))
    withdraw = _side(_BACK, "shut", 11, 9, _PULL, False)
    return {
        0: _side(_FAN, "stare", 13, 8, FOOT["rake"]),
        1: _side(_HALF, "stare", 13, 9, _CURL),
        2: withdraw,
        3: _side(_GATHER, "watch", 12, 8, (17, 19, ".kk/kcck/kkyk/kygyk/kbk.kb"), False),
        4: rest,
        5: _side(_FAN, "stare", 11, 8, _SHORT),
        6: _side(_HALF, "shut", 11, 10, _CLUTCH),
        7: _up(_HIGH[0]),
        8: _down(_LOW[0]),
        9: _up(_HIGH[1], True),
        10: _up(_UP_CORNER[0]),
        11: _down(_DOWN_CORNER[0]),
        12: rest.copy(),
        13: withdraw.copy(),
        14: _up(_TURN_HIGH),
        15: _up(_TURN_OUT, True),
        16: _down(_LOW_PULL),
        17: _down(_LOW_OUT, True),
        18: _down(_LOW[1], True),
        19: _down(_DOWN_CORNER[1], True),
        20: _up(_UP_CORNER[1], True),
        21: _up(_UP_SPREAD[0]),
        22: _down(_DOWN_SPREAD[0]),
        23: _up(_UP_SPREAD[1], True),
        24: _down(_DOWN_SPREAD[1], True),
        25: _up(_TURN_HIGH, True),
        26: _down(_LOW_PULL, True),
        27: _up(_TURN_BACK),
        28: _down(_LOW_OUT),
    }

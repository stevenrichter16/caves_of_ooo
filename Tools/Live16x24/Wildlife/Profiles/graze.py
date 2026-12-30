"""W01 · a defensive shove, at native scale.

The small resident faces west. Both tall residents normally look east.
Only the attacking cels turn. The muzzle is the blunt, working end.
A swept reed crest rides on the shoulder behind it.
"""
from PIL import Image, ImageOps


# Coordinates on the west-facing resting body in the attack canvas.
# Take all ink straight from the matching costume, including the dusk reed.
_FIELD = {
    "k": (18, 7), "s": (17, 8), "r": (17, 9), "f": (13, 15),
    "g": (10, 13), "h": (21, 14), "w": (11, 15), "p": (10, 17),
    "m": (17, 17), "d": (10, 19),
}
_SMALL = {
    "k": (8, 19), "h": (15, 13), "f": (12, 15), "g": (12, 16),
    "s": (10, 20), "d": (23, 19),
}


def _draw(pic, inks, x, y, strokes):
    for v, line in enumerate(strokes.split("/"), y):
        for u, ch in enumerate(line, x):
            if ch != ".":
                assert 0 < u < 31 and 0 < v < 31
                pic.putpixel((u, v), inks[ch])


# The blunt pale underlip breaks the dark chin line, including on the
# smallest body. Ear pin, raised cheek and far whisker give three balances.
_FIELD_MUZZLE = {
    "drive": (
        "...kk...kk/....kkkhhk/...kksssfk/...kkwkfff/"
        "..kkkkffh/kggppppfh/kgggggsh/.kkdksgh/..kkkkk"
    ),
    "lift": (
        ".....kkkk/..kkksffk/.ksswkffk/.kkkkfff/"
        "kpppffhh/kgggffhh/kkdkshhd/.kkkkkk"
    ),
    "swing": (
        "...kk...kk/.kkhgkkkfk/.kgsssfhk/.kwkkwff/"
        "kkkkkkfh/kpppppfg/kgdggdgf/kkggssdh/.kkkkkk"
    ),
    "chin": (
        ".....kk/..kkkfk/.kgssff/kkwkfff/.kkffhh/"
        "kpppffh/kgggffh/kkdksdd/.kkkkk"
    ),
    "check": (
        "k....kk/.kk.kfk/.gkkkff/.ksssfk/kkwkffk/"
        ".kkkffh/kkpppfh/kgggffh/kkdksdd/.kkkkk"
    ),
}
_SMALL_MUZZLE = {
    "drive": "....hhhhh/..fggffh/..ffkffh/kffffsfh/kkssssfh/..ddssh",
    "lift": "...hhhh/..fggffh/hffkfffh/kffffsfh/kssssffh/.ddshh",
    "swing": "..h...hhh/.hhhfghfh/.fgggffh/hfkffkfh/kffffsfh/kkssssf/.ddshh",
    "chin": "....hhh/..ffgffh/.fkfffhh/kffffsh/kksssfh/..ddsh",
    "check": "..h..h/...hhhf/..fggff/.fkffff/kfffsfh/kksssfh/...shh",
}


# The forelegs tuck, spread or lift under the collar. The two hind hooves
# hold their ground even when the shoulder drops under pressure.
_FIELD_FEET = {
    "brace": ("...kfkkk/...kdkfk/...kdkfk/...dk.kfk/..kkk.fk/.....kfk/....kkk",
              ".hkkhk/khkhfk/.dk.kfk/.dk..fk/kkk..fk/.....fk/....kkk"),
    "rock": ("...kkfkk/..kdkkfk/..kd..kfk/..kd..kfk/.kkk...fk/.......fk/......kkk",
             "..khkk/..dkfk/..dk.fk/..dk.fk/.kkk.fk/.....fk/....kkk"),
    "paw": ("...kffkk/..kdkkfk/.kdk.fk/kkk..kfk/......fk/.....kfk/.....kkk",
            ".khhkk/.kdkfk/..dk.fk/..dk.fk/.kkk.fk/.....fk/....kkk"),
}
_SMALL_FEET = {
    "brace": (".hhhfh/.h.fh/.h.fh/kk.kk", "dhfh/.h.fh/.h.fh/.k.kk"),
    "rock": ("..hhfh/..h.fh/..h.fh/..k.kk", "dh.fh/.h.fh/.h.fh/.k.kk"),
    "paw": ("..hhfh/.h..fh/k...fh/....kk", "dhfh/.h.fh/.h.fh/.k.kk"),
}


def _stance(pic, inks, field, leg, step):
    fore, hind = (_FIELD_FEET if field else _SMALL_FEET)[leg]
    if field:
        _draw(pic, inks, 9, 19, fore)
        _draw(pic, inks, 16, 19, hind)
        # Through the hock the hoof stays at (21,25).
        _draw(pic, inks, 16 + step, 16, "khhhhk/kfhfhhk/khhhhfkk/.khhddk")
    else:
        _draw(pic, inks, 9, 21, fore)
        _draw(pic, inks, 17, 21, hind)
        _draw(pic, inks, 17 + step, 18, "hffffhh/hfffffh/hfffhh/.hdfh")


_FIELD_COAT = (
    "....kkkkkk/...khhhhhhk/..khffffffkk/.kfffsffsfkh/"
    "kffffhfffhkk/kffhhmfhhhk/khhhhhhhhgk/kdhhhhhhhdk/.kkdddddkk/..kkkkkk"
)
_SMALL_COAT = (
    "..hhhhhhh/.fggfffffh/fffffffffhh/ffffffffffhd/"
    "hffhffffffhd/.ffhffhhfh.d/.hhddddhh"
)

# Bend the comb back first, flex forward after the muzzle releases.
_FIELD_REEDS = {
    "back": "........kk/......kkssk/....kkssrk/..kksrrkkk/.ksrrkkrkk/krkrkkrkk/kkkrkrk",
    "set": "......kk/....kkskk/..kkskrksk/..krrkrrkkk/.kskrkkrksk/krkkrrkrkk/kkkrkrk",
    "front": "...kk/..ksk.kk/..krkksk/kkrrkkrkk/kskrkrkksk/krkkrrkrkk/.kkrkrk",
}
_SMALL_REEDS = {
    "back": "......hh/...hhhh.hh/.hhhhhhhh",
    "set": "....h/..hh.h.h/.hhhhhh.hh",
    "front": "..h/..hh..h/.hhhhhh.hh",
}


def _profile(inks, field, take, cel):
    """Horizontal contact and missed thrusts share a lighter gather."""
    pic = Image.new("RGBA", (32, 32))
    hit = cel in (0, 1)
    held = cel == 1
    away = cel in (3, 6, 13)
    if hit:
        step = (-2, -1, -2)[take] + held
        drop = (1, -1, 0)[take] + int(held and take > 0)
        comb = ("back", "set", "back")[take] if not held else "set"
        leg = ("brace", "paw", "rock")[take] if not held or take == 0 else "rock"
    else:
        step = -1 if cel == 2 else 0
        drop = int(cel in (5, 13))
        comb = "front" if cel in (2, 6) else "set"
        leg = "brace" if cel in (2, 5) else "rock"
        if take == 1 and cel in (2, 5):
            leg, drop = "paw", -1
        if take == 2 and cel in (5, 6):
            comb, drop = "back", int(cel == 6)
    _stance(pic, inks, field, leg, step)
    if field:
        _draw(pic, inks, 11 + step, 11 + drop, _FIELD_COAT)
        _draw(pic, inks, 13 + step, 7 + drop, _FIELD_REEDS[comb])
    else:
        _draw(pic, inks, 12 + step, 15 + drop, _SMALL_COAT)
        _draw(pic, inks, 12 + step, 13 + drop, _SMALL_REEDS[comb])

    faces = _FIELD_MUZZLE if field else _SMALL_MUZZLE
    if hit:
        face = ("drive", "lift", "swing")[take]
        x = 4
        y = (13, 12, 12)[take] if field else (15, 14, 14)[take]
        y += (1, 1, 0)[take] if held else 0
    else:
        face = "check" if away else "chin"
        # Keep the checked nose tucked throughout the return. Only the
        # first release of a landed shove follows the weight forward.
        x = 8 if cel == 2 else 10
        y = {2: 10, 3: 11, 5: 12, 6: 10, 13: 11}[cel] + (0 if field else 4)
        if take == 1 and cel == 5:
            y -= 2
        elif take == 2 and cel in (5, 6):
            face = "swing"
    if hit:
        if field:
            _draw(pic, inks, 9, y + 2, "kkhkk/kfffh/fffff/hhhhf/hdddk")
        else:
            _draw(pic, inks, 8, y + 1, ".hhhh/fffffh/fffgfh/ffffh/.hhd")
    _draw(pic, inks, x, y, faces[face])
    if hit and take == 0:
        # The colored lip stays beside the pack. One dark pad reaches
        # the narrow seam at the hip of the other traveler as well.
        _draw(pic, inks, 3, 18 + held, "k/k")
    return pic


# Foreshortening is drawn here instead of stretching the profile.
# In a northern shove, the nose breaks the outline beyond two folded ears.
# The ridge turns down the back. The two rear feet are visible below it.
_FIELD_NAPE = (
    "..kkkkk/.kggggpk/kggdgpkk/kppkkffkk/"
    ".kkwkffsfk/.khkfffsfk/.kfhhffffkk/"
    "kfkhdhhhhfk/kk.khdhhhfk/...kkddhhk"
)
_SMALL_NAPE = (
    ".kkkk/.ksggs/hssffsf/.fkkfghh/"
    "hfffgffh/hhhfffffh/..hhfffhh"
)
_FIELD_AWAY = (
    "...kkkkk/..khffffkk/.khffffffhk/"
    "kffsfhfffffk/kfffhfffsfhk/khfhffhfffhk/"
    ".hhhhhmmhhhk/.khdhhhgfhk/..kkhddhhk/...kkkkkk"
)
_SMALL_AWAY = (
    "..hhhhh/.hggffgfh/fffffffffh/fffffffffh/"
    "hfhffffffhh/.hffffffhh/.hhhddddhh"
)
_FIELD_HAUNCH = (
    "....kk/..kksk/.kskrkk/krkrksk/"
    "kkrrrkk/.rkrkrk/.kkrkk"
)
_SMALL_HAUNCH = "...h/..hh/h.h.h/.hhhh"


def _north(inks, field, take, held, miss=False):
    pic = Image.new("RGBA", (32, 32))
    # Keep one cheek in view above the near shoulder. A symmetric head
    # above the ridge reads like a little rider on the grazer's back.
    under = 0 if miss else 4
    cheek = (0, 2, -1)[take]
    load = -int(take == 1)
    tip = 9 + 2 * held if miss else 8
    if field:
        _draw(pic, inks, 11, 18 + under,
            "...khhhkhhk/...kfkhkhfk/..kfkk.kdfk/..kfk...kfk/"
            "...kf...kfkk/...kf...kfk/..kkk...kfk/........kkk")
        _draw(pic, inks, 9, 13 + under,
            "..kfhkkhhkk/.kdhffhhhhhk/kdkkhhhhhhhk/"
            "kdk.kdk/kkk.kdk/...kkk")
        _draw(pic, inks, 12 + load, 11 + under + held, _FIELD_AWAY)
        _draw(pic, inks, 10 + cheek, tip, _FIELD_NAPE)
        _draw(pic, inks, 16 + load, 12 + int(miss) + held, _FIELD_HAUNCH)
        if not miss:
            _draw(pic, inks, 13, 15, "khfh/khfh/kffhk/kffhk/kfhk/.kk")
            if held and take == 0:
                _draw(pic, inks, 13, 12, "wkfh/kffh/fghh")
    else:
        _draw(pic, inks, 11, 19 + under,
            "..hhffffhh/.hfh.hhhfh/.fh..h.hfh/"
            "hfh..k..fh/hf......fh/kk......kk")
        _draw(pic, inks, 12, 14, "..hhhhh/.hffffhh/hffffffhh/hfffffffhh/hfffffffhh/hhffffhhh")
        _draw(pic, inks, 12 + load, 12 + under + held, _SMALL_AWAY)
        _draw(pic, inks, 11 + cheek, tip + 3,
            "..hffhh/.hfffffh/.hfffffh/"
            "hfffffffh/.fffffffh/.hhffffh")
        _draw(pic, inks, 11 + cheek, tip, _SMALL_NAPE)
        _draw(pic, inks, 17 + load, 12 + int(miss) + held, _SMALL_HAUNCH)
        _draw(pic, inks, 10, 13 + under, "hffhf/hfh/dh/kk")
        if not miss:
            _draw(pic, inks, 12, 15, "hfffh/hgffh/hffh/hffh/.hh")
    return pic


# The turn passes through a short frontal pose with both ears open. The
# same nose drops between the shoulders for a low push at a southern hood.
_FIELD_FRONT = (
    "kk........kk/kfkk.kk.kkfk/.khksssskhk/"
    "..kffffffk/..kwkffkwk/..kkkffkkk/"
    "..kppppppk/..kgdggdgk/..kkggsgkk/...kkkkkk"
)
_SMALL_FRONT = (
    "h........h/hhggffgghh/.hffffffh/.ffkffkff/"
    ".fffffffh/..sggggs/..skssks/...kkkk"
)
_FIELD_CHEST = (
    "....kkkk/...khffhk/..khffffhk/.kfsfffhsfk/"
    "kffhffffhffk/kffhhffhhffk/khhfffffdhhk/"
    "khhfffffhhhk/khhhmffmhhhk/.khdhhhhddk/"
    "..kkddddkk/...kkkkkk"
)
_SMALL_CHEST = (
    "...hhhhh/..hggffghh/.hfffffffh/"
    "hfffffffffh/hfffffffffh/hfhffffffhh/hhfffffhhfh/.hhhddddhh"
)


def _south(inks, field, take, held, miss=False, pivot=False):
    pic = Image.new("RGBA", (32, 32))
    catch = not (pivot or miss)
    # The low contact uses a three-pixel tile drop.
    hem = -3 if catch else 0
    swing = (0, 1, -2)[take] if not pivot else 0
    chin = 27 if catch else (20 if pivot else 23 - 2 * held)
    if field:
        _draw(pic, inks, 9, 18 + hem,
            "..kd......dk/.kdk......kdk/.kdk......kdk/kfkk......kkfk/"
            "kfk........kfk/kfk........kfk/.fk........fk/kkk........kkk")
        _draw(pic, inks, 10, 10 + hem + int(held), _FIELD_CHEST)
        _draw(pic, inks, 11, 7 + hem + int(held), _FIELD_REEDS["back" if take == 2 else "set"])
        if catch:
            _draw(pic, inks, 11 + swing, 14,
                "...ksffhk/..khfsffhk/.khfsffhhk/kffhffffhhk/"
                "khhffffffhk/khhhffhhhdk/.khhhhhhkk/..kkkkkkk")
        _draw(pic, inks, 10 + swing, chin - 9, _FIELD_FRONT)
        if catch:
            _draw(pic, inks, 8, 18, "kfk/kfk/kfk/kkk")
            _draw(pic, inks, 21, 18, "kfk/kfk/kfk/kkk")
            if held:
                _draw(pic, inks, 12 + swing, 20, "ksssssfk/kfsffsff/kwkffkwk/kkkppkkk")
    else:
        _draw(pic, inks, 10, 18 + hem,
            ".hh......hh/.fh......hf/hfh......hfh/"
            "hf..h..h..fh/hf..h..h..fh/hf..k..k..fh/kk........kk")
        _draw(pic, inks, 10, 14 + hem + int(held), _SMALL_CHEST)
        _draw(pic, inks, 11, 13 + hem + int(held), _SMALL_REEDS["set"])
        if catch:
            _draw(pic, inks, 11 + swing, 17,
                ".hhhffhh/.hfffggfh/hfffffffh/"
                "hffffffffh/hffffffhh/.hhffffh")
        _draw(pic, inks, 11 + swing, chin - 7, _SMALL_FRONT)
        if catch:
            _draw(pic, inks, 9, 18, "hfh/hf/hf/kk")
            _draw(pic, inks, 20, 18, "hfh/.fh/.fh/.kk")
            if held:
                _draw(pic, inks, 13 + swing, 22, "gffffg/fkffkf/hfgghf")
    return pic


# A diagonal is a different drawing. Project the working corner beyond
# either occupied neighbor, keeping the legs and rump over the source.
_FIELD_UP = (
    "kkkkk/kpppgkk/.kgggfkk/...kdggkwkskk/"
    "....kkkksfffhk/.....khkffffhk/.....khhffhhk/"
    "......khhhhhk/.......kkhhk"
)
_SMALL_UP = (
    "kkkkk/ksssggh/.sssgffh/...dsgfkffhh/"
    "....hffkffghh/.....hhfffffh/......hfffffh/.......hhffhh"
)
_FIELD_DOWN = (
    ".......kk...kk/.......kfkkkfk/.......ksfffhk/"
    ".......kkfffhk/.......kwkffhk/......kksffhk/"
    ".kkkggfffhk/kppppggddk/kgggdggkk/kkddkkk"
)
_SMALL_DOWN = (
    ".......h..hh/.......hfggh/.......hffgh/"
    ".......fkkfh/......hfggh/.hhhffgssh/"
    "kfffgsssd/ksssdhh/kkkkk"
)


# In open ground the cheek takes the weight of the shove. The near
# ear follows the upper lid. Keep the bright nose level with the boot.
_BROW = (
    "kkkkk...kk..kk/kggpgkkkkfkkfk/kggggsskksssfk/kkdgkkwkffffhk/"
    ".kkkhkkkfffhkk/..kkghfffffhk/...kkhhffhhk/.....kkhhhk/.......kkk"
)
_SHEAR = (
    "kkkkk...hh..h/ksssfffffhhfh/hsgggfgffffh/hssfgkfffffh/"
    ".hhdfffffghh/..hhffffffhh/...hhhhfffh/.....hhhh"
)
_PRESS = (
    "........kk..kk/........kfkkfk/.......ksfffhk/......kksfffhk/"
    ".....kkswkkffhk/...kkkfffffhkk/.kkpppggffhk/kgggggghhkk/kdgdsdhkk/kkkkkkk"
)
_CROWN = (
    "........h..hh/.......hffgfh/......hhffgh/.....hffkffh/"
    "...hhfffffgfh/.hhgffgfffhh/kfffgsssddh/kssssdhdhh/kkkkkkk"
)


def _bank(inks, field, take, north, held, open_corner=False):
    pic = Image.new("RGBA", (32, 32))
    # A narrow transfer across the unoccupied corner. Keep the upper
    # shoulder broad. Pay for the last inch with a step onto the forefeet.
    x = 14 + int(take == 1)
    level = (0, -1, 1)[take] + int(held)
    if north:
        if field:
            _draw(pic, inks, 13, 17,
                "...kffhk.hhkk/..kfhkkhhkfhk/.kdfkk..kdhfk/kdkk...kdkkfk/kdk....kdk.fk/"
                "kkk....kdk.fk/.......kkk.fk/...........fk/...........fk/..........kkk")
            _draw(pic, inks, x - 1, 11 + level, _FIELD_COAT)
            _draw(pic, inks, 12, 8,
                "...kkkkk/..khhffhk/.kffffhhk/"
                "khhffhhhk/.khffhhhhk/.khhhdddk/.kkdhhk")
            _draw(pic, inks, x + 1, 8 + level, _FIELD_REEDS["back" if not held else "set"])
            _draw(pic, inks, 16, 18, "kghk/kffk/kffk/.kfk/.kfk/.kfk/kkk")
            _draw(pic, inks, 22, 18, "khhk/kfhk/.kfk/.kfk/..fk/..fk")
            _draw(pic, inks, 5, 5, _BROW if open_corner else _FIELD_UP)
            if held:
                _draw(pic, inks, 12, 10, ".fffh/ghhfh/.hhdh")
            if take == 1:
                _draw(pic, inks, 13, 18, "kffk/kfk/kkk")
            if take == 2:
                _draw(pic, inks, 13, 7, ".kk/kfsk/kfhk/khhk")
        else:
            _draw(pic, inks, 14, 17,
                "...hfh.hhhfhh/..hfh..hhffh/.hfh...h.hfh/hfh....h.hfh/"
                "kk.....k..fh/..........fh/..........fh/..........kk")
            _draw(pic, inks, x - 1, 12 + level, _SMALL_AWAY)
            _draw(pic, inks, 12, 9,
                ".hhhh/.ffffh/..ffgfh/..hffgfh/"
                "...hffffh/...hhffffh/....hhffffh/.....hhfffh")
            _draw(pic, inks, x, 10 + level, _SMALL_REEDS["back" if not held else "set"])
            _draw(pic, inks, 17, 17, "fgfh/hffh/.hfh/.hfh/..fh/..kk")
            _draw(pic, inks, 22, 17, "ffhh/hffh/.hfh/.hfh/..fh/..fh")
            _draw(pic, inks, 5, 5, _SHEAR if open_corner else _SMALL_UP)
            if held:
                _draw(pic, inks, 13, 10, "ggfh/hffh/.hhf")
            if take == 2:
                _draw(pic, inks, 14, 7, "hh/hfh/hfh")
    else:
        if field:
            _draw(pic, inks, 16, 15,
                "...kffkhhk/..kffkkdfk/..kfkkkdfk/"
                ".kfkk.kdfk/.kfk.kkkfk/.kfk....fk/.kkk...kkk")
            _draw(pic, inks, x + 1, 8 + level, _FIELD_COAT)
            _draw(pic, inks, x + 2, 4 + level, _FIELD_REEDS["back" if not held else "set"])
            _draw(pic, inks, 12, 13,
                "...kffffffk/..kffffhhhk/.kfffffhhhk/kfffhffhhhk/"
                "kfhhhhhddk/khhffhhkk/kkhhhddk/.kkhkk")
            _draw(pic, inks, 18, 15, "..khm/.kfhk/kfhk/kfk/kfk/kfk/.fk/.fk/kkk")
            _draw(pic, inks, 5, 18, _PRESS if open_corner else _FIELD_DOWN)
            if held:
                _draw(pic, inks, 12, 21, "kffh/kwkf/kkhf/ghk")
            if take == 1:
                _draw(pic, inks, 12, 16, "kk.k/kfkk/kfk/khk")
            if take == 2:
                _draw(pic, inks, 14, 21, "sff/kwk/fkk")
        else:
            _draw(pic, inks, 15, 15,
                "..hfffhh.hfh/.hffh.hhh.fh/.hfh..hh..fh/"
                "hfh...k...fh/hf........fh/kk........kk")
            _draw(pic, inks, x + 1, 10 + level, _SMALL_COAT)
            _draw(pic, inks, x + 1, 8 + level, _SMALL_REEDS["back" if not held else "set"])
            _draw(pic, inks, 12, 13,
                "...hffffh/..hffffffh/.hfffffffh/hfffffffh/"
                "hfffffhh/hfffffh/hffffh/.hhfh/..hh")
            _draw(pic, inks, 18, 15, ".hfgh/hffh/hfh/hfh/.fh/.fh/.fh/.kk")
            _draw(pic, inks, 5, 19, _CROWN if open_corner else _SMALL_DOWN)
            if held:
                _draw(pic, inks, 13, 21, "ggf/kkf/hfh")
            if take == 2:
                _draw(pic, inks, 14, 20, "hfg/ffg/fkf")
    return pic


# At the release the nose has just cleared the traveler. Keep the cheek
# pitched toward the blow while the crest springs back over the shoulder.
# The forefoot lands under the chest before the next, more compact drawing.
_FIELD_RELEASE = (
    (10, 6, "..kkkkk/.kpppgk/kggdggkk/kggkkffkk/.kkwkfsfk/kfhkffsfk/"
     "kkkhffffk/..khffffk/...khhhhk/...kkhhk"),
    (10, 16, "kk.......kk/kfkk.ss.kkfk/.khksssfkhk/.kffffffhk/"
     ".kwkffkwkk/.kkkffkkk/.kppppppk/.kgdggdgk/.kkggsgkk/..kkkkkk"),
    (8, 5, "......kk..k/kkkk.kfkkkfk/kppgkkhfkhfk/kgggkkssffk/.kdkwkfsfhk/"
     "..kkkhfffhk/...kghffhhk/....khffhk/....kkhhhk/.....kkhk"),
    (9, 17, "...kk...kk/...kfkkkfk/..kksssfhk/.kkfffffhk/"
     ".kwkfffhhk/.kkkffhhk/kpppffhk/kgggdgk/kkdggk/.kkkk"),
)
_SMALL_RELEASE = (
    (10, 9, ".kkkk/kssggs/kfsfkgfh/.fkffgfh/.hfffggfh/.hhfffffh/"
     "..hhffffh/...hhfffh/....hhfhh"),
    (10, 18, "h........h/hhhggffghh/.hffffffh/.ffkffkff/.hfggffh/"
     "..sggggs/..skssks/...kkkk"),
    (8, 7, ".......h.h/hhhh..hfhfh/.ksggghffffh/.ksskgfgffh/.hhkkfffgfh/"
     "..hhhffgfh/...hhffffh/....hhfffh/.....hhffh/......hhh"),
    (9, 19, "...h...hh/...hfggfh/..hfffgfh/.hkffggh/.kffffh/"
     "ksssgfh/kfsgdh/kkkkk"),
)


def _release(inks, field, index):
    pic = Image.new("RGBA", (32, 32))
    if index in (0, 2):
        if field:
            _draw(pic, inks, 10, 16,
                "..kfkkfhkdhhk/.kdhkffk.kdfk/kdhkkfk.kdkfk/"
                "kdk.kfk.kdkfk/kkk.kfk.kkkfk/....kfk....fk/"
                "....kfk....fk/...kkk.....fk/..........kkk")
            _draw(pic, inks, 11, 10, _FIELD_AWAY)
            _draw(pic, inks, 16, 8, _FIELD_HAUNCH)
        else:
            _draw(pic, inks, 10, 17,
                ".hffhffhhhffh/hfhhfh.h.hffh/hfh.fh.h..hfh/"
                "kk..fh.k..hfh/....fh....fh/...kk.....fh/..........kk")
            _draw(pic, inks, 12, 13, _SMALL_AWAY)
            _draw(pic, inks, 17, 11, _SMALL_HAUNCH)
    elif field:
        _draw(pic, inks, 9, 17,
            "..khfkkhkdkkk/.kkhfkdhkkdfk/kfk..kdk..kfk/"
            "kfk..kdk..kfk/kfk..kkk..kfk/kfk........fk/"
            "kkk........fk/...........fk/..........kkk")
        if index == 3:
            _draw(pic, inks, 15, 19, ".khk/.kfk/.kfk/.kfk/.kfk/.kfk/kkk")
        _draw(pic, inks, 10, 11, _FIELD_CHEST)
        _draw(pic, inks, 12, 8, _FIELD_REEDS["set"])
    else:
        _draw(pic, inks, 9, 18,
            "..hfh.hhhfhfh/.hfhh.fh.hffh/hfh.h.fh.h.ffh/"
            "hfh.k.fh.k.fh/kk....kk...fh/...........fh/...........kk")
        if index == 3:
            _draw(pic, inks, 15, 20, ".hfh/.hfh/.fh/.fh/.kk")
        _draw(pic, inks, 11, 14, _SMALL_CHEST)
        _draw(pic, inks, 12, 13, _SMALL_REEDS["set"])
    _draw(pic, inks, *(_FIELD_RELEASE if field else _SMALL_RELEASE)[index])
    return pic


def frames(name, centered_body, take=0):
    """Twenty-nine 32 px cels. Take 0 braces, 1 lifts, 2 turns the cheek."""
    assert name in ("ReedbackGrazer", "ReedbackGrazer-Field", "ReedbackGrazer-Field-Night")
    assert centered_body.mode == "RGBA" and centered_body.size == (32, 32)
    assert take in (0, 1, 2)
    field = name != "ReedbackGrazer"
    # Shadows stay on the ground. Accept both an already-cleaned canvas and
    # the original first idle cel with its semitransparent registration shadow.
    body = Image.new("RGBA", (32, 32))
    body.paste(centered_body, (0, 0), centered_body.getchannel("A").point(
        lambda a: 255 if a == 255 else 0
    ))
    if field:
        body = ImageOps.mirror(body)
    inks = {ch: body.getpixel(pos) for ch, pos in (_FIELD if field else _SMALL).items()}
    assert all(color[3] == 255 for color in inks.values())
    result = []
    for cel in range(21):
        if cel == 4:
            pic = body.copy()
        elif cel in (7, 9, 14, 15):
            pic = _north(inks, field, take, cel in (9, 15), cel in (14, 15))
        elif cel in (8, 12, 16, 17, 18):
            pic = _south(inks, field, take, cel in (17, 18), cel in (16, 17), cel == 12)
        elif cel in (10, 11, 19, 20):
            pic = _bank(inks, field, take, cel in (10, 20), cel in (19, 20))
        else:
            pic = _profile(inks, field, take, cel)
        result.append(pic)
    for held in (False, True):
        for north in (True, False):
            result.append(_bank(inks, field, take, north, held, open_corner=True))
    # N, S, NW and SW at the original world pivot.
    result.extend(_release(inks, field, i) for i in range(4))
    return result

"""W06–07. Native west-facing strikes for the salt hound and the roost bird.

Drawings use the 32-pixel combat cell, origin at upper left. Each part starts
with its upper-left (x, y). A slash ends a scanline and dots reveal prior art.
The opening cel lands immediately. The first recovery drawing also follows
an empty bite so that the jaw cannot cross back over a successful dodge.
"""
from PIL import Image, ImageOps


def _colors(**ink):
    return {k: (*bytes.fromhex(v), 255) for k, v in ink.items()}


# The standing inks from brine.py and steward.py. Wine is the inside of
# the hound's mouth. The two brightest bird colors stay on the bill and eye.
SALT = _colors(k="171821", d="353445", t="525464", a="71798c", b="afb9c3",
               c="d4e2de", w="fffdf1", e="69f1fe", m="822f42", p="f69981")
LEAF = _colors(k="151419", t="371e2b", b="532639", r="943d24", a="c7763f",
               p="e5ad69", m="f1dfb2", s="fff8d4", e="fff96c")


def _paint(ink, *parts):
    image = Image.new("RGBA", (32, 32))
    for left, top, rows in parts:
        for y, line in enumerate(rows.split("/"), top):
            for x, key in enumerate(line, left):
                if key != ".":
                    assert 0 <= x < 32 and 0 <= y < 32, (x, y)
                    image.putpixel((x, y), ink[key])
    return image


# W06. The near hind toes end at (21–22,22). Draw the hock, shin and
# shortened far paw around that anchor as the sacrum drives the shoulder.
_HOCK = {
    "brace": (17, 17, ".ktbk/.kbtk/.kt.kk/kt..ak/kk..bk/....kk"),
    "sink": (17, 17, ".ktbk/.kbbk/.ktkk/kt..kk/kk..bk/....kk"),
    "bound": (17, 15, "..kk/.kbwk/.kbck/.kttk/.kt.kk/kt..ak/kk..bk/....kk"),
    "reel":  (17, 17, "..kwck/.kkbbk/.ktkbk/.tk.tk/kk..bk/....kk"),
    "set":   (17, 16, "..kwwk/.ktack/.kkbk/.kktk/.kt.kk/kk..bk/....kk"),
    "fold": (17, 17, ".kwwk/.kabck/.kkbbk/.kt.tk/kk..bk/....kk"),
}
_HOOK = {
    "stream": (18, 11, "..kk/..kwk/...ak/...ak/..kk/.kk"),
    "fold": (18, 13, "..kwk/...ak/..ktk/.kk"),
    "lift":   (18, 9, ".kk/.kwk/..kbk/...ak/...tk/...tk/..kk/.kk"),
    "drop": (19, 13, ".kk/.kwk/..ak/kkk"),
    "rest":   (20, 11, "kk/kwk/.ak/.kk/kk"),
    "curl":   (19, 10, "kk/kwk/..bk/..ak/..tk/.kk"),
}
# Different loads on the forelegs. In a forward bite the leftmost toes
# brace the chest. In the rising snap the same wrist curls off the ground.
_PAWS = {
    "plant": (8, 17, "....kbkk/...kabk/..kt.ktk/.ka..kt/kbc..kk/kkk"),
    "check": (8, 17, "....kbkk/..kkcbk/..ka.tk/.kb..tk/kbc..kk/kkk"),
    "scrape": (8, 17, "....kbk/....kbk/...kbtk/..ka.tk/kbc..kk/kkk"),
    "coil": (10, 15, "..kkbk/.ktcbk/.ktkbk/kk.kaak/...kbk/...kk"),
    "catch": (9, 16, "...kcbk/..kbkbk/..ka.kbk/.kt..ktk/.kb..kk/..kbk/..kk"),
    "tuck": (10, 16, "...kcbk/..ktkbk/.kt.kak/.kk.bck/....kk"),
    "draw": (11, 17, "..kcbk/.ktkbk/kt.kak/kk.kb/...kb/...kk"),
    "lift": (11, 17, "..kcbk/.ktkbk/kt.kak/kk.kbk/...kk"),
    "stand": (11, 17, ".kcbtk/..kbkk/.kkbk/kt.ak/kk.bk/...kk"),
    "low": (13, 18, ".kbbk/ktkak/ktkbk/kkkck/..kk"),
}
# The raised strip on the back terminates in two white chips over the
# haunch. A dark seam through the rib cage separates the two near legs.
_BACK = {
    "drive": (11, 13, "...kkkkk/..kwccbwk/.kwcbtbcwk/kwctkttack/.kbk..ktbk"),
    "press": (11, 14, "...kkkkk/..kwccbwk/.kwcbtbcwk/kwctkttack/.kbk..ktbk"),
    "dive": (11, 13, ".....kkk/....kwcwk/..kwccbcwk/.kwbtttak/kwctkttkk/.kbk"),
    "run": (11, 13, "...kkkkk/.kwwcccbk/kwcbttbcwk/kbctktatbk/.kcbk..kk"),
    "raise": (11, 12, ".kkkkk/kwcccbkk/kcbbttcwwk/kwctktabck/.kbk..kkk"),
    "low": (11, 14, "......kkk/....kkwcwk/..kkwcbccwk/kwcbbtttak/kbwtkttkk/.kcbk"),
    "haul": (12, 14, "..kkkkk/.kwccbcwk/kcwcttbcwwk/kbctkttack/.kbkk.kkbk"),
    "set": (12, 14, "...kkkk/.kwcbccwk/kwcttbbwwk/kcbtkttack/.kbkk.kkbk"),
    "spring": (10, 11, "..kk/.kbck/.kwctbk/..kwccck/..kccbbckk/...kwcttbwwk/...kcbtkttak/....kk..kk"),
}

# Keep the cyan socket one pixel wide, even when the ear turns away. The
# nose caps the upper jaw. The lower jaw closes up into the fork on a hit.
_MUZZLE = {
    "open": (3, 10, "........k..k/.......kk.kk/......kwkkpk/....kkkbtbak/kkwccckekcw/kbcbwctdbck/.kkk.wkmmpw/.....kmmbk/.kwcbcwck/..kkkk"),
    "bite": (3, 11, "........k..k/.......kk.kk/......kwkkpk/....kkkbtbak/kkwccckekcw/kbcwcbtdbck/.kkkbwmcwk/...kkkkk"),
    "low": (3, 11, "...........k/......k..kkk/......kkkppk/.....kwktbak/....kkkekcw/kkkwcctdbk/kbcbkwmmpw/.kk..kmmck/.kwbccwck/..kkkk"),
    "crush": (3, 12, "...........k/......k..kkk/......kkkppk/.....kwktbak/....kkkekcw/..kwcctdbk/kkbckwmmbk/kcbcbcbkk/.kkkkkk"),
    "rise": (3, 9, "..........kk/......k..kk/....kkkkkwpk/.kkwcckbtbk/kkbcbckekcw/kbkkwktdbck/....kmmpw/..kwcbck/...kkk"),
    "close": (3, 10, "..........kk/......k..kk/....kkkkkwpk/.kkwcckbtbk/kkbcbckekcw/kbcwmktdbck/.kkkbccwk/....kkk"),
    "pull": (9, 11, "...k...kk/...kk.kk/...kwkpk/..kktkbk/"
                    "kwckekcw/kkbctdbk/.kmkwck/.kcbk/..kk"),
    "recover": (10, 9, "...k...k/...kk.kk/..kkwkpk/.kkbtkbk/"
                       "kwckekcw/kkbctdbck/.kkkwctk/...kcbk"),
    "duck": (9, 12, "...k...kk/...kk.kk/...kwkpk/..kktkbk/"
                    "kwckekcw/kkbctdbck/.kkkwctk/...kcbk"),
    "empty": (9, 10, "....k...k/....kk.kk/...kkwkpk/.kkkktkbk/"
                     "kwcckekcw/kbwctdbck/.wkmmpwk/.kcbck/..kkk"),
    "check": (9, 12, "....k...kk/...kkk.kk/.kkkwwkpk/kwcckekcw/"
                     "kkbctdbck/.kkkwctk/...kcbk"),
    "sky": (7, 6, "kk/kwk/kbwk/.kcwk/.kbcwk...k/...ktbkkpk/k..mkekbc/kwkmmtbcw/.kccbwck/..kkkcbk"),
    "earth": (6, 14, "......k..kk/.....kwkkpk/....ktkcbk/...kkekcwk/..kwctdbk/.kwkkmcw/kcw.kmbk/kwk.kck/kk..kk"),
    "high_pull": (9, 8, "kk...k/kck..kk/.kwkkwkpk/.kbktkbk/kcbkekcw/.kmctdbk/..kbwctk/...kcbk"),
    "short_low": (9, 12, "....k..kk/....kkkpk/...kwktbk/..kkkekcw/kwccctdbk/kbkkwmmpk/.kwcbck/..kkkk"),
    "short_high": (9, 9, ".....k..k/.kkk.kkpk/kwcbkwkbk/kbkbkekcw/..wmktdbk/.kcmcwck/..kkkcbk"),
    "shut_high": (9, 10, ".....k..k/.kkk.kkpk/kwcbkwkbk/kbcbkekcw/.kkwktdbk/..kmcwck/...kkcbk"),
}


def _hound(muzzle, back, paws, hock, tail):
    return _paint(SALT, _HOOK[tail], _HOCK[hock], _PAWS[paws],
                  _BACK[back], _MUZZLE[muzzle])


def _hound_takes(rest, take):
    # Side bite, low drag, and a spring from the hocks. The head breaks
    # clear before the front leg returns under the body.
    starts = (
        (("open","drive","plant","brace","stream"),
         ("bite","press","check","sink","fold"),
         ("pull","haul","tuck","reel","rest"),
         ("recover","set","draw","set","curl")),
        (("low","dive","scrape","brace","lift"),
         ("crush","low","scrape","sink","lift"),
         ("recover","set","lift","fold","rest"),
         ("duck","haul","stand","set","drop")),
        (("rise","raise","coil","bound","fold"),
         ("close","run","catch","brace","stream"),
         ("duck","haul","stand","fold","lift"),
         ("pull","set","stand","set","curl")),
    )
    fail = (
        (("empty","haul","draw","fold","curl"),
         ("check","haul","stand","reel","rest")),
        (("short_low","haul","stand","reel","lift"),
         ("duck","haul","draw","fold","curl")),
        (("short_high","set","tuck","set","rest"),
         ("shut_high","haul","lift","fold","lift")),
    )
    steep = (("sky","spring","tuck","brace","drop"),
             ("earth","low","low","sink","lift"),
             ("high_pull","set","tuck","reel","rest"))
    settle = ImageOps.mirror(rest)
    # The ear lifts last. Everything else has settled into the live stance.
    settle.putpixel((16,10), (0,0,0,0))
    settle.putpixel((17,11), SALT["k"])
    return [_hound(*pose) for pose in starts[take]] + [settle] + [
        _hound(*pose) for pose in (*fail[take], *steep)]

# W07. The two feet have different grips. Let the rear one release in the
# short wing-assisted hop. On a steep dive the near foot tucks instead.
_FEET = {
    "brace": (12, 19, ".kk...kk/.kak..ka/..ka..ka/..kp..kp/kmmk.kpk"),
    "step": (11, 19, ".kk....kk/.ka...ka/..ka..ka/..kp...kp/kmmk..kpk"),
    "load": (11, 20, ".kk...kk/..ka..ka/..kp...kp/kmmk..kpk"),
    "kick": (12, 18, ".k...kk/.k...kak/.ka...kpk/.ka...kppk/..kp...kk/kmmk"),
    "land": (12, 20, ".k....kk/..ka..ka/..kp..kp/kmmk.kpk"),
    "stand": (12, 20, "..kk..kk/..ka..ka/..kp..kp/kmmk.kpk"),
    "tip": (12, 18, "..kk..kk/..ka..ka/.ka...ka/..ka..ka/..kp..kp/kmmk.kpk"),
    "drawn": (12, 18, "..k...kk/..ka..ka/..kp..ka/.kmmk.ka/......kp/.....kpk"),
}
_CROP = {
    "lean": (10, 13, "....kkkk/..kkarrbk/.kpaabrbbk/kmpabrrbbk/kparbrbbbk/kmabbbbtk/.krbbttk/..kkkkk"),
    "press": (10, 14, "....kkkk/..kkarrbk/.kpaabrbbk/kmpabrrbbk/kparbrbbbk/.kmabbbtk/..krbttk/...kkkk"),
    "draw": (11, 13, "....kkk/..kkarrbk/..kpaabrbk/.kmpabrbbk/.kparbrbbk/"
                     ".krbbbbkk/..ktbbbk/...kkkk"),
    "launch": (10, 12, "....kkkk/..kkarrbbk/.kpaabrbbk/kmpabrrbbk/kparbrbbbk/"
                       ".krbbbttk/..kkttkk/...kkk"),
    "drop": (9, 13, ".....kkk/...kkarrbk/..kpaabrbk/.kmpabrrbk/.kparbrbbk/"
                    ".krabbbbtk/..krbbbtk/...kkkkk"),
    "upright": (12, 13, "..kkkk/..krbbbbk/..kpaarrbk/kmpabrrbk/kparbrbbk/"
                        "krbbbbkk/.ktbbkk/.kkkkkk"),
    "lift": (11, 9, ".kkk/kbbbk/krabk/kpabk/kmpabk/kmpaarbk/.kparrbbk/"
                    ".kparrbbk/..krabbbk/..ktbbbk/...kkkk"),
    "bow": (10, 14, "....kkkk/...krabbbk/.kkpaabbbk/kmpabrrbbk/kparbrbbbk/"
                    "krabbbbtk/.krbbttk/..kkkkk"),
}
# The pale covert spot is a constant landmark. Separate the tail from
# the raised primaries, then lay the wing over it from the shoulder.
_TAIL = {
    "short": (16, 16, "..kkkk/.krrabkk/kbbbrbbk/.ktbkk/.kk"),
    "down": (16, 17, "..kk/.krbkk/kbrrabk/.ktbbbk/..kkkk"),
    "level": (16, 15, "...kkkk/.kkrrabk/kbbrrbbk/.ktbbkk/.kk"),
    "up": (16, 12, ".....kk/...kkrk/..krabk/.krrbk/ktbbk/kttk/.kk"),
    "rump": (16, 16, "..kkkk/.krrabk/kbbbrbk/.ktbbk/..kk"),
}
_WING = {
    "edge": (14, 13, "......kk/....kkak/.kkkapbk/kraarkk/kraapbbk/krarrbkk/krbbkk/kttk"),
    "straight": (13, 14, "..kkkkkk/.kraabrrkk/kraaaprrbk/krarrbkkk/"
                         "krbbkk/ktbk/.kk"),
    "closed": (15, 14, ".kk/kraarkk/kraapbkkk/bkrarrbak/bkrbbkk/bkttbrrbk/kkk.kkkkk"),
    "fold": (14, 13, ".kkk/kraarkk/kraapbkkk/bkrarrbak/bkrbbkk/bkttbrrbk/kkk.kkkkk"),
    "raise": (13, 8, ".......kk/......kpk/.kk..kapk/.kakkpak/.krappkk/"
                      "krraarkkk/kraaabrak/krarrbkk/krrbbk/kttk/.kk"),
    "sweep": (13, 10, "........kk/.....kkpak/....kapbk/.kkkarrkk/kraapbakk/"
                       "kraarrbk/krarrbkk/krbbkk/ktbk/.kk"),
    "sink": (13, 15, "..kkkkk/.kraarrkk/kraapbrrkk/krarrbbbak/krbbkkkk/ktbbk/.kk"),
    "fan": (13, 6, "......kk/.....kpk/....kapk/..kkkrak/..kpkarkk/..kaprkapk/.krapkapk/.karrarbk/krraapbakk/kraarrrbk/krarrbbk/krbbkk/ktbk/.kk"),
    "knife": (13, 7, ".....kk/....kpk/...kapk/..karkk/..krarkk/.karapbk/"
                     "krarrrbk/kraapbk/krarrbk/krbbkk/ktbk/.kk"),
    "pitch": (14, 10, "......kk/....kkpk/...kapak/.kkarrkk/kraapbkrk/"
                      "kraarrbk/krarrbk/krbbkk/ktbk/.kk"),
}
# Crop, throat and bill pivot separately. Keep the lower mandible and
# pale hook clear of the front toe, even on the descending strike.
_BILL = {
    "jab": (3, 10, ".......kkkkk/......kaarrbk/....kmmmkkkbk/..ksmmpkekrbk/.ksmpppkktbbk/ksmpppkkbbbk/kppkkpkrbbk/kpk..kkpabk/kk"),
    "pinch": (3, 11, ".......kkkkk/......kaarrbk/....kmmmkkkbk/..ksmmpkekrbk/.ksmpppkktbbk/ksmpppkkbbbk/kppkkpkrbbk/kpk..kkkk/kk"),
    "snatch": (3, 10, ".......kkkkk/......kaarrbk/....kmmkkkkbk/..ksmmppkekrbk/.ksmppppkktbbk/ksmppkkkbbbk/kpkk..krbbk/kk...kpkkabk/....kppk/.....kk"),
    "shut": (3, 11, ".......kkkkk/......kaarrbk/....kmmkkkkbk/..ksmmppkekrbk/.ksmppppkktbbk/ksmppkkkbbbk/kpkkpkrbbk/kk...kpabk"),
    "chop": (3, 9, ".......kkkkk/......karrbk/.....kbkkkrbk/....kmpkekrbk/...ksmpkktbbk/..ksmppkrbbk/.ksmppkkpabk/ksmpkk.pkk/kpk...kk/kk"),
    "cut": (3, 10, ".......kkkkk/......karrbk/.....kbkkkrbk/....kmpkekrbk/...ksmpkktbbk/..ksmppkrbbk/.ksmppkkpabk/ksmpkk.k/kpk/kk"),
    "release": (9, 10, ".....kkkkk/....karrbbk/...kbkkkrbk/..kmpkekrbk/"
                       ".ksmppktbbk/ksmppkrbbk/kpakkbrbbk/kkk..kpabk/k"),
    "down": (9, 11, "....kkkkk/...kaarrbk/..kbkkkrbk/.kmpkekrbk/"
                    ".ksmkkkbbk/.kmpkrbbk/kpkkkpabk/kk"),
    "lift": (9, 8, "....kkkkk/..kkkarrbk/.ksmpkkkrbk/ksmppkekbbk/"
                   "kpakkkkbrbk/kk..kkrbbk/k....kpabk"),
    "watch": (9, 9, ".....kkkkk/....kaarrbk/..kmmkkkkbk/.ksmpkekrbk/"
                    "ksmppkktbbk/kppkkkbbbk/kpk..krbbk/kk...kpabk"),
    "empty": (9, 10, ".....kkkkk/....kaarrbk/..kmmkkkkbk/.ksmpkekrbk/"
                     "ksmppkktbbk/kppkkkrbbk/kpk.pkabbk/kk.kpakbbk/....kk"),
    "loose": (9, 12, "....kkkkk/...kaarrbk/..kbkkkrbk/.kmpkekrbk/"
                     ".ksmkkkbbk/kmpbkrbbk/kpk.kpabk/kk"),
    "sky": (7, 6, ".kkk/ksmpk/ksmmpkk/kpmmparbk/kkpkpkkrbk/.k..kekrbk/..kppkrbbk/...kkrrbk/....kpabk"),
    "earth": (6, 14, "...kkkkk/..kaarrbk/.kbkkkrbk/.kbkekrbk/kppkkkmpk/ksmpkbmk/kmpkk/kp.k/kpk/kk"),
    "withdraw": (8, 7, ".kkk/ksmpkkk/kpmmpaark/kkkpkkkrbk/.kakbekbbk/..kpkkrbbk/...kpkpabk/....kkkk"),
}


def _bird(bill, crop, wing, tail, feet):
    return _paint(LEAF, _FEET[feet], _TAIL[tail], _CROP[crop],
                  _WING[wing], _BILL[bill])


def _bird_takes(rest, take):
    # A long planted peck, a wing-assisted hop and a hook descending onto
    # the target. The short miss returns via the same clear break.
    starts = (
        (("jab","lean","edge","short","brace"),
         ("pinch","press","straight","level","brace"),
         ("release","draw","fold","down","stand"),
         ("lift","upright","closed","short","stand")),
        (("snatch","launch","fan","rump","kick"),
         ("shut","lean","sweep","short","kick"),
         ("down","press","sink","short","land"),
         ("watch","draw","raise","down","stand")),
        (("chop","drop","knife","up","step"),
         ("cut","press","pitch","up","load"),
         ("lift","upright","edge","level","tip"),
         ("release","draw","fold","short","stand")),
    )
    fail = (
        (("empty","draw","edge","short","brace"),
         ("down","press","straight","level","stand")),
        (("empty","draw","fan","rump","kick"),
         ("down","draw","sweep","short","kick")),
        (("release","draw","knife","up","step"),
         ("loose","press","pitch","up","load")),
    )
    steep = (("sky","lift","sweep","down","tip"),
             ("earth","bow","raise","up","drawn"),
             ("withdraw","lift","edge","short","tip"))
    settle = rest.copy()
    # Ease the last pale covert into the folded wing on return to rest.
    settle.putpixel((19,16), LEAF["a"])
    settle.putpixel((20,16), LEAF["p"])
    return [_bird(*pose) for pose in starts[take]] + [settle] + [
        _bird(*pose) for pose in (*fail[take], *steep)]


def frames(name, body, take=0):
    """Return hit, clamp, break, recoil, settle, miss, whiff, high, low, high return."""
    assert body.size == (32, 32) and body.mode == "RGBA" and take in range(3)
    if name in ("brittle_hound", "BrittleHound"):
        return _hound_takes(body, take)
    if name in ("sima_steward", "SimaSteward"):
        return _bird_takes(body, take)
    raise ValueError(name)

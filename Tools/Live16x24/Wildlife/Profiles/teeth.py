"""W06–07. Native west-facing strikes for the salt hound and the roost bird.

Drawings use the 32-pixel combat cell. Each part starts at its upper-left
(x, y). A slash ends a scanline, and dots reveal the layer underneath.
The two extra diagonal poses bend around the neighboring animal.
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


# W06. The planted hind toes land at x21–22 on row 22 on the side bite.
# Let the hock fold even as the shoulder extends past the leading paw.
_HOCK = {
    "brace": (17, 17, ".ktbk/.kbtk/.kt.kk/kt..ak/kk..bk/....kk"),
    "sink": (17, 17, ".ktbk/.kbbk/.ktkk/kt..kk/kk..bk/....kk"),
    "bound": (17, 15, "..kk/.kbwk/.kbck/.kttk/.kt.kk/kt..ak/kk..bk/....kk"),
    "reel": (17, 17, "..kwck/.kkbbk/.ktkbk/.tk.tk/kk..bk/....kk"),
    "set": (17, 16, "..kwwk/.ktack/.kkbk/.kktk/.kt.kk/kk..bk/....kk"),
    "fold": (17, 17, ".kwwk/.kabck/.kkbbk/.kt.tk/kk..bk/....kk"),
}

# Salt tip above the haunch, with a delay as the chest comes back.
_HOOK = {
    "stream": (18, 11, "..kk/..kwk/...ak/...ak/..kk/.kk"),
    "fold": (18, 13, "..kwk/...ak/..ktk/.kk"),
    "lift": (18, 9, ".kk/.kwk/..kbk/...ak/...tk/...tk/..kk/.kk"),
    "drop": (19, 13, ".kk/.kwk/..ak/kkk"),
    "rest": (20, 11, "kk/kwk/.ak/.kk/kk"),
    "curl": (19, 10, "kk/kwk/..bk/..ak/..tk/.kk"),
}

# Plant on the level bite, reach low on the drag, curl up on the spring.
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
}

# Keep the chipped crust and the dark seam behind the shoulder.
_BACK = {
    "drive": (11, 13, "...kkkkk/..kwccbwk/.kwcbtbcwk/kwctkttack/.kbk..ktbk"),
    "press": (11, 14, "...kkkkk/..kwccbwk/.kwcbtbcwk/kwctkttack/.kbk..ktbk"),
    "dive": (11, 13, ".....kkk/....kwcwk/..kwccbcwk/.kwbtttak/kwctkttkk/.kbk"),
    "run": (11, 13, "...kkkkk/.kwwcccbk/kwcbttbcwk/kbctktatbk/.kcbk..kk"),
    "raise": (11, 12, ".kkkkk/kwcccbkk/kcbbttcwwk/kwctktabck/.kbk..kkk"),
    "low": (11, 14, "......kkk/....kkwcwk/..kkwcbccwk/kwcbbtttak/kbwtkttkk/.kcbk"),
    "haul": (12, 14, "..kkkkk/.kwccbcwk/kcwcttbcwwk/kbctkttack/.kbkk.kkbk"),
    "set": (12, 14, "...kkkk/.kwcbccwk/kwcttbbwwk/kcbtkttack/.kbkk.kkbk"),
}

# The black nose caps the upper jaw. Close the lower jaw up into the fork.
# The near glass fang at (8,16) stays in front of the red hinge.
_MUZZLE = {
    "open": (3, 10, "........k..k/.......kk.kk/......kwkkpk/....kkkbtbak/kkwccckekcw/"
                    "kbcbwctdbck/.kkk.wkmmpw/.....kmmbk/.kwcbcwck/..kkkk"),
    "bite": (3, 11, "........k..k/.......kk.kk/......kwkkpk/....kkkbtbak/kkwccckekcw/"
                    "kbcwcbtdbck/.kkkbwmcwk/...kkkkk"),
    "low": (3, 11, "...........k/......k..kkk/......kkkppk/.....kwktbak/....kkkekcw/"
                   "kkkwcctdbk/kbcbkwmmpw/.kk..kmmck/.kwbccwck/..kkkk"),
    "crush": (3, 12, "...........k/......k..kkk/......kkkppk/.....kwktbak/....kkkekcw/"
                     "..kwcctdbk/kkbckwmmbk/kcbcbcbkk/.kkkkkk"),
    "rise": (3, 9, "..........kk/......k..kk/....kkkkkwpk/.kkwcckbtbk/kkbcbckekcw/"
                   "kbkkwktdbck/....kmmpw/..kwcbck/...kkk"),
    "close": (3, 10, "..........kk/......k..kk/....kkkkkwpk/.kkwcckbtbk/kkbcbckekcw/"
                     "kbcwmktdbck/.kkkbccwk/....kkk"),
    "pull": (9, 11, "...k...kk/...kk.kk/...kwkpk/..kktkbk/kwckekcw/kkbctdbk/.kmkwck/.kcbk/"
                    "..kk"),
    "recover": (10, 9, "...k...k/...kk.kk/..kkwkpk/.kkbtkbk/kwckekcw/kkbctdbck/.kkkwctk/"
                       "...kcbk"),
    "duck": (9, 12, "...k...kk/...kk.kk/...kwkpk/..kktkbk/kwckekcw/kkbctdbck/.kkkwctk/"
                    "...kcbk"),
    "empty": (9, 10, "....k...k/....kk.kk/...kkwkpk/.kkkktkbk/kwcckekcw/kbwctdbck/.wkmmpwk/"
                     ".kcbck/..kkk"),
    "check": (9, 12, "....k...kk/...kkk.kk/.kkkwwkpk/kwcckekcw/kkbctdbck/.kkkwctk/...kcbk"),
    "short_low": (9, 12, "....k..kk/....kkkpk/...kwktbk/..kkkekcw/kwccctdbk/kbkkwmmpk/"
                         ".kwcbck/..kkkk"),
    "short_high": (9, 9, ".....k..k/.kkk.kkpk/kwcbkwkbk/kbkbkekcw/..wmktdbk/.kcmcwck/"
                         "..kkkcbk"),
    "shut_high": (9, 10, ".....k..k/.kkk.kkpk/kwcbkwkbk/kbcbkekcw/.kkwktdbk/..kmcwck/"
                         "...kkcbk"),
    "retract": (9, 12, "....k..kk/....kkkpk/...kwktbk/..kkkekcw/kwccctdbk/kbkkwmbck/.kkcbbk/"
                       "..kkk"),
    "prick": (10, 10, "...k...k/...kk.kk/...kwkpk/..kktkbk/kwckekcw/kkbctdbck/.kkkwctk/"
                      "...kcbk"),
}

# On the steep turns the flank shortens and the rear foot comes under the
# body. The striking edge leads the shifted silhouette in either direction.
_HOUND_STEEP = (
    # Rise
    (5, 5, "kk/kwk/.kwck/.kcbwk/..kbcwk...k/....ktbkkpk/.k..mkekbc.kk/.kwkmmtbcw.wk/"
           "..kccbwkcckak/...kkkcbkwckk/....kcbtbbwk/...ktkbtktck/..kt.kak.kbk/..kk.kbk.kbk/"
           ".....kk.ktkk/........kt.k/.......kk.bk/..........kk"),
    # Drop
    (6, 9, ".........kk/........kwk/..........ak/.....kkkk.kk/....kwccwkk/....kkcckwck/"
           "...kwkkpkcbk/..kktkcbktbk/..kkekcwktbk/.kwctdbckkkk/.kwkkmcw.kak/kwc.kmck.kbk/"
           "kwk.kck.kbk/kck.kk..kk/kk"),
    # Withdrawal
    (9, 8, "kk...k/kck..kk/.kwkkwkpk/.kbktkbk.kk/kcbkekcw.kwk/.kmctdbk..ak/..kbwctbwkkk/"
           "...kcbtbcck/...kctktbbwk/..ktkbktktck/.kt.kak.kbk/.kk.kbk.kbk/....kk.kt.k/"
           "......kk..bk/..........kk"),
    # Diagonal rise
    (5, 3, "kk/kwck/.kwcck/..kwcbk/..kkwck/..kkkwbkkkk..k/...kwmmkekk.kpk/....kwmktbcwwk/"
           ".....kkbbcctwk/.......kctbcwk...kk/.......kbttccwk..kwk/.......ktkttbcwk...ak/"
           ".......kbk.kbcwk...ak/.......kk..ktabk..kk/...........ktkacwkk/"
           "..........kb.ktbbak/..........kk.kt.ktk/.............ka..ak/.............ka..ak/"
           "............kkk..bk/.................kk"),
    # Diagonal drop
    (4, 9, "................kk/...............kwk/.................ak/............kkk..ak/"
           "...........kwccwkk/..........kcccbtwk/.........kwcttkbak/........kwcbkk.kbk/"
           "........kkbkk..katk/.......kwkpk..bk.kak/.......kbktcakkk.kbk/"
           ".......kekcwk.kt..kk/......kctdbck.bk/......kwkmcwkkk/...kkkwcmwk/.kkwcbkmk/"
           "kwcck.kck/kckk.kck/kk...kk"),
    # Three-quarter return when the strike faces away from the standing pose.
    (10, 10, "..k.....k/..kk...kk/..kpkkkwk/.kkbtbtbk/.kbckekcwk/.kwcbkcbwkk/.ktbwctbkkk/"
             ".ktbkwttbk/.ktkkcbktk/ktk.kak.kak/kbk.kbk.kbk/kk..kb..kbk/....kk..kk"),
)


def _hound(muzzle, back, paws, hock, tail):
    return _paint(SALT, _HOOK[tail], _HOCK[hock], _PAWS[paws],
                  _BACK[back], _MUZZLE[muzzle])


def _hound_takes(rest, take):
    # Side bite, low drag, and a spring from the hocks. The head breaks
    # clear before the front leg returns under the body.
    starts = (
        (("open", "drive", "plant", "brace", "stream"),
         ("bite", "press", "check", "sink", "fold"),
         ("pull", "haul", "tuck", "reel", "rest"),
         ("recover", "set", "draw", "set", "curl")),
        (("low", "dive", "scrape", "brace", "lift"),
         ("crush", "low", "scrape", "sink", "lift"),
         ("retract", "haul", "lift", "fold", "rest"),
         ("prick", "set", "stand", "set", "drop")),
        (("rise", "raise", "coil", "bound", "fold"),
         ("close", "run", "catch", "brace", "stream"),
         ("duck", "haul", "stand", "fold", "lift"),
         ("pull", "set", "stand", "set", "curl")),
    )
    fail = (
        (("empty", "haul", "draw", "fold", "curl"),
         ("check", "haul", "stand", "reel", "rest")),
        (("short_low", "haul", "stand", "reel", "lift"),
         ("duck", "haul", "draw", "fold", "curl")),
        (("short_high", "set", "tuck", "set", "rest"),
         ("shut_high", "haul", "lift", "fold", "lift")),
    )
    # The live hound stands facing east. The ear is the last part to rise.
    settle = ImageOps.mirror(rest)
    settle.putpixel((16, 10), (0, 0, 0, 0))
    settle.putpixel((17, 11), SALT["k"])
    hit = [_hound(*pose) for pose in starts[take]]
    miss = [_hound(*pose) for pose in fail[take]]
    return hit + [settle] + miss + [_paint(SALT, cel) for cel in _HOUND_STEEP]


# W07. The rear claw releases for a short hop. Keep the near toes on row 23.
_FEET = {
    "brace": (12, 19, ".kk...kk/.kak..ka/..ka..ka/..kp..kp/kmmk.kpk"),
    "step": (11, 19, ".kk....kk/.ka...ka/..ka..ka/..kp...kp/kmmk..kpk"),
    "load": (11, 20, ".kk...kk/..ka..ka/..kp...kp/kmmk..kpk"),
    "kick": (12, 18, ".k...kk/.k...kak/.ka...kak/.ka....kppk/..kp...kkk/kmmk"),
    "land": (12, 20, ".k....kk/..ka..ka/..kp..kp/kmmk.kpk"),
    "stand": (12, 20, "..kk..kk/..ka..ka/..kp..kp/kmmk.kpk"),
    "tip": (12, 18, "..kk..kk/..ka..ka/.ka...ka/..ka..ka/..kp..kp/kmmk.kpk"),
}

# Show a short feather step beneath the lifting wing.
_TAIL = {
    "short": (16, 16, "..kkkk/.krrabk/kbbbrbk/.ktbkk/.kk"),
    "down": (16, 17, "..kk/.krbkk/kbrrabk/.ktbbbk/..kkkk"),
    "level": (16, 15, "...kkkk/.kkrrabk/kbbrrbbk/.ktbbkk/.kk"),
    "rump": (16, 16, "..kkkk/.krrabk/kbbbrbk/.ktbbk/..kk"),
}

# Follow the pale covert down the leading edge through the braking stroke.
_WING = {
    "edge": (14, 13, "......kk/....kkak/.kkkapbk/kraarkk/kraapbbk/krarrbkk/krbbkk/kttk"),
    "straight": (13, 14, "..kkkkkk/.kraabrrkk/kraaaprrbk/krarrbkkk/krbbkk/ktbk/.kk"),
    "closed": (15, 14, ".kk/kraarkk/kraapbkkk/bkrarrbak/bkrbbkk/bkttbrrbk/kkk.kkkkk"),
    "fold": (14, 13, ".kkk/kraarkk/kraapbkkk/bkrarrbak/bkrbbkk/bkttbrrbk/kkk.kkkkk"),
    "sweep": (13, 10, "........kk/.....kkpak/....kapbk/.kkkarrkk/kraapbakk/kraarrbk/"
                      "krarrbkk/krbbkk/ktbk/.kk"),
    "sink": (13, 15, "..kkkkk/.kraarrkk/kraapbrrkk/krarrbbbak/krbbkkkk/ktbbk/.kk"),
    "fan": (13, 6, "......kk/.....kpk/....kapk/..kkkrak/..kpkarkk/..kaprkapk/.krapkapk/"
                   ".karrarbk/krraapbakk/kraarrrbk/krarrbbk/krbbkk/ktbk/.kk"),
    "brake": (15, 11, "......kk/....kkpk/..kkapak/.krarakk/kraapbrk/krarrkk/krbbk/ktbk/.kk"),
    "rake": (14, 12, "......kk/.kk.kkak/krakkapk/kraapabk/krarrbbak/krbbkrbk/ktbk.kk/.kk"),
    "brush": (14, 14, "..kkk/.kraabkk/kraapbrkk/krarrbbak/krbbkrbk/ktbk.kk/.kk"),
}

# The full crop tips forward ahead of the feet.
_CROP = {
    "lean": (10, 13, "....kkkk/..kkarrbk/.kpaabrbbk/kmpabrrbbk/kparbrbbbk/kmabbbbtk/"
                     ".krbbttk/..kkkkk"),
    "press": (10, 14, "....kkkk/..kkarrbk/.kpaabrbbk/kmpabrrbbk/kparbrbbbk/.kmabbbtk/"
                      "..krbttk/...kkkk"),
    "draw": (11, 13, "....kkk/..kkarrbk/..kpaabrbk/.kmpabrbbk/.kparbrbbk/.krbbbbkk/..ktbbbk/"
                     "...kkkk"),
    "launch": (10, 12, "....kkkk/..kkarrbbk/.kpaabrbbk/kmpabrrbbk/kparbrbbbk/.krbbbttk/"
                       "..kkttkk/...kkk"),
    "drop": (9, 13, ".....kkk/...kkarrbk/..kpaabrbk/.kmpabrrbk/.kparbrbbk/.krabbbbtk/"
                    "..krbbbtk/...kkkkk"),
    "upright": (12, 13, "..kkkk/..krbbbbk/..kpaarrbk/kmpabrrbk/kparbrbbk/krbbbbkk/.ktbbkk/"
                        ".kkkkkk"),
}

# Keep the lower mandible distinct from both the upper hook and the crop.
_BILL = {
    "jab": (3, 10, ".......kkkkk/......kaarrbk/....kmmmkkkbk/..ksmmpkekrbk/.ksmpppkktbbk/"
                   "ksmpppkkbbbk/kppkkpkrbbk/kpk..kkpabk/kk"),
    "pinch": (3, 11, ".......kkkkk/......kaarrbk/....kmmmkkkbk/..ksmmpkekrbk/.ksmpppkktbbk/"
                     "ksmpppkkbbbk/kppkkpkrbbk/kpk..kkkk/kk"),
    "snatch": (3, 10, ".......kkkkk/......kaarrbk/....kmmkkkkbk/..ksmmppkekrbk/"
                      ".ksmppppkktbbk/ksmppkkkbbbk/kpkk..krbbk/kk...kpkkabk/....kppk/"
                      ".....kk"),
    "shut": (3, 11, ".......kkkkk/......kaarrbk/....kmmkkkkbk/..ksmmppkekrbk/.ksmppppkktbbk/"
                    "ksmppkkkbbbk/kpkkpkrbbk/kk...kpabk"),
    "chop": (3, 10, ".......kkkkk/......karrbk/.....kbkkkrbk/....ksmkekrbk/...ksmpkktbbk/"
                    "..ksmmpkrbbk/.ksmmpkkpabk/ksmpkk.pkk/kpk...kk/kk"),
    "cut": (3, 11, ".......kkkkk/......karrbk/.....kbkkkrbk/....ksmkekrbk/...ksmpkktbbk/"
                   "..ksmmpkrbbk/.ksmmpkkpabk/ksmpkk.k/kpk/kk"),
    "release": (9, 10, ".....kkkkk/....karrbbk/...kbkkkrbk/..kmpkekrbk/.ksmppktbbk/"
                       "ksmppkrbbk/kpakkbrbbk/kkk..kpabk/k"),
    "down": (9, 11, "....kkkkk/...kaarrbk/..kbkkkrbk/.kmpkekrbk/.ksmkkkbbk/.kmpkrbbk/"
                    "kpkkkpabk/kk"),
    "lift": (9, 8, "....kkkkk/..kkkarrbk/.ksmpkkkrbk/ksmppkekbbk/kpakkkkbrbk/kk..kkrbbk/"
                   "k....kpabk"),
    "watch": (9, 9, ".....kkkkk/....kaarrbk/..kmmkkkkbk/.ksmpkekrbk/ksmppkktbbk/kppkkkbbbk/"
                    "kpk..krbbk/kk...kpabk"),
    "empty": (9, 10, ".....kkkkk/....kaarrbk/..kmmkkkkbk/.ksmpkekrbk/ksmppkktbbk/kppkkkrbbk/"
                     "kpk.pkabbk/kk.kpakbbk/....kk"),
}

# On the steep turns the flank shortens and the rear foot comes under the
# body. The striking edge leads the shifted silhouette in either direction.
_BIRD_STEEP = (
    # Rise
    (5, 5, "kkk/ksmpk/ksmmpkk/kpmmparbk/kkpkpkkrbk/.k..kekrbk/..kppkrbbk.kk/...kkrrbk.kpk/"
           "....kpabkkpak/....kmpkrark/...kpakraapbk/...krbkrarrkk/....krkrbbkrk/"
           "....kkktbbbak/.....kk.kkkkk/.....ka..ka/.....ka..ka/.....kp..kp/...kmmk.kpk"),
    # Drop
    (6, 8, ".........kk/........kpk/.......kapk/......krrak/....kkkarpk/...kraaprbkk/"
           "...kkkkkrbak/..kaarrbkkrk/..kbkkkrbkbk/.kbkekrbktk/.kppkkkmpkbk/ksmpkbmkbkk/"
           "kmpkk.kmmka/kp.k..kk.ka/kpk......kp/.kk.....kpk"),
    # Withdrawal
    (8, 7, ".kkk/ksmpkkk/kpmmpaark/kkkpkkkrbk/.kakbekbbk/..kpkkrbbk/...kpkpabk.kk/"
           "....kkkkk.kpk/...kmpakkkpak/...kpabkraark/...krbbkraapk/....krbkrark/"
           "....kkktbbrbk/.....kk.kkkkk/.....ka..ka/.....kp..kp/...kmmk.kpk"),
    # Diagonal rise
    (5, 3, "kk/ksmk/ksmpk/kpmmpkk/kk.kmpk/...kpppkaarrk/...kkmkbkkkrbk/.....kpkekrbk/"
           "......kkktbbk.....kk/.......krbbbk....kpk/.......kpabkk...kapk/"
           ".......kmpbkr.kkapbk/.......kparbkkraabk/.......krbbkraapbkk/"
           "........kbbkrarrbbak/........kttkrbbkrbk/.........kkktbkkkkk/..........kkkkkk/"
           "..........ka..ka/..........ka..ka/..........kp..kp/.........kmmk.kpk"),
    # Diagonal drop
    (4, 9, "................kk/...............kpk/..............kapk/.............krapk/"
           "...........kkraapk/..........kraarrbkk/.........kkraapbbak/........kkkrarrbrbk/"
           ".......kkkkrbbktkk/.......kaarrbkk.kak/.......kbkkkrbkk.kpk/.......kkekrbkak.kk/"
           "......kmpktbbkpk/......ksmpkpakkk/...kkksmppk/.kksmppkk/ksmppkpk/kmpkk.kpk/"
           "kpk...kk/kk"),
    # Three-quarter return when the strike faces away from the standing pose.
    (10, 9, "....kkkk/...krraak/..kbrkkkbk/..kbkekmkk/.kbkkpmsk/.kbrkpmskk/.kapkkppkakk/"
            "karpm.kpkapk/kpkapk.kkbrak/.kbrkbbrkbbrk/.kkbtkttkkbtk/...kkkkkk.kk/...ak..ak/"
            "...pk..pk/..kmmk.kpk"),
)


# In the missed chop the bird checks the bill against its crop. Both
# drawings stay two pixels inside the ordinary short reach.
_CHECKED_CHOP = (
    (11, 10, "....kkkkk/...kaarrbk/..kbkkkrbk/.kmpkekrbk.k/ksmppktbbkkk/ksmpkrbbkak/"
             "kppkkpabkapk/kpk.kmpkarbk/kk..kpakrbk/...krbbktkk/..kakkkkak/...ka...ka/"
             "...kp...kp/.kmmk..kpk"),
    (11, 12, "....kkkkk/...kaarrbk/..kbkkkrbk/.kmpkekrbk/ksmpktbbk/ksmpkrbbkak/kppkkpabkapk/"
             "kpk.kmpkrbk/kk.krbbktkk/...kakkkak/...kp...kp/.kmmk..kpk"),
)


def _bird(bill, crop, wing, tail, feet):
    return _paint(LEAF, _FEET[feet], _TAIL[tail], _CROP[crop],
                  _WING[wing], _BILL[bill])


def _bird_takes(rest, take):
    # A long planted peck, a wing-assisted hop and a hook descending onto
    # the target. The short miss returns via the same clear break.
    starts = (
        (("jab", "lean", "edge", "short", "brace"),
         ("pinch", "press", "straight", "level", "brace"),
         ("release", "draw", "fold", "down", "stand"),
         ("lift", "upright", "closed", "short", "stand")),
        (("snatch", "launch", "fan", "rump", "kick"),
         ("shut", "lean", "sweep", "short", "kick"),
         ("down", "press", "sink", "short", "land"),
         ("watch", "draw", "brake", "short", "stand")),
        (("chop", "drop", "rake", "level", "step"),
         ("cut", "press", "brush", "level", "load"),
         ("lift", "upright", "edge", "level", "tip"),
         ("release", "draw", "fold", "short", "stand")),
    )
    fail = (
        (("empty", "draw", "edge", "short", "brace"),
         ("down", "press", "straight", "level", "stand")),
        (("empty", "draw", "fan", "rump", "kick"),
         ("down", "draw", "sweep", "short", "kick")),
    )
    # The last spot settles one pixel back into the folded wing.
    settle = rest.copy()
    settle.putpixel((19, 16), LEAF["a"])
    settle.putpixel((20, 16), LEAF["p"])
    hit = [_bird(*pose) for pose in starts[take]]
    miss = ([_paint(LEAF, cel) for cel in _CHECKED_CHOP] if take == 2
            else [_bird(*pose) for pose in fail[take]])
    return hit + [settle] + miss + [_paint(LEAF, cel) for cel in _BIRD_STEEP]


# A side miss must also clear the traveler's hood and the miss bar
# during the break. Keeping it separate preserves the longer hit poses.
def _shorten(frame, ink, patches):
    out = frame.copy()
    for left, top, scanlines in patches:
        for y, line in enumerate(scanlines.split("/"), top):
            for x, key in enumerate(line, left):
                out.putpixel((x, y), (0, 0, 0, 0) if key == "." else ink[key])
    return out


def frames(name, body, take=0):
    """Hit, clamp, break, recoil, settle, miss, whiff, high, low, high
    return, diagonal high, diagonal low, turn and short break.
    """
    assert body.size == (32, 32) and body.mode == "RGBA" and take in range(3)
    if name in ("brittle_hound", "BrittleHound"):
        row = _hound_takes(body, take)
        if take == 0:
            row[5] = _shorten(row[5], SALT, ((9, 14, ".kw/.kb/.kw"),))
            row[6] = _shorten(row[6], SALT, ((9, 15, ".kw/.k"),))
            return row + [_shorten(row[2], SALT, ((9, 15, ".kw/.k"),))]
    elif name in ("sima_steward", "SimaSteward"):
        row = _bird_takes(body, take)
        if take == 2:
            return row + [_shorten(row[2], LEAF, ((9, 11, ".ksm/.kpa/.kk./.k"), (22, 16, "k./k.")))]
    else:
        raise ValueError(name)
    return row + [row[2]]

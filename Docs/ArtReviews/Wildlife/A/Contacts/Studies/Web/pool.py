"""The two bank residents attack from the native A14 drawings.

The first beat is the event. Each grip, sweep or bite has a shorter check
that never reaches the traveler. Only the existing grapple owns a held bite.
"""

from PIL import Image


def _inks(body, keys, points):
    assert len(keys) == len(points)
    inks = dict(zip(keys, map(body.getpixel, points)))
    assert all(c[3] == 255 for c in inks.values())
    return inks


def _draw(cel, ink, *parts):
    pixel = cel.load()
    for x, y, shape in parts:
        for dy, line in enumerate(shape.split("/")):
            for dx, mark in enumerate(line):
                if mark != ".":
                    pixel[x + dx, y + dy] = ink[mark]


def _gin_inks(body, marsh):
    # Folds, skin, chalk, reflected light and the warm underside of the web.
    if marsh:
        swatches = ((11, 14), (10, 21), (13, 18), (14, 16), (11, 15),
                    (17, 15), (17, 15), (12, 15), (13, 17))
    else:
        swatches = ((15, 13), (9, 19), (13, 15), (11, 14), (11, 15),
                    (11, 15), (12, 12), (11, 15), (11, 14))
    return _inks(body, "#sdabwpfo", swatches)


# Rear toe and lifted knee. Coordinates relative to the lip.
_KNEE = {
    "drive": (3, -1, "..###/.#aba#/#addad#/##dds#/.#as#/..#ado#/.#dds##/..#ofo#"),
    "sit": (3, 0, ".###/#aad#/#ads#/#ds#/##do#/.#off#"),
    "hop": (3, -1, "..###/.#bba#/.#ada#/#aas#/##dd##/.#afo#/.###"),
    "spring": (2, 0, ".###/#bad#/#dda#/##ds#/.#ad#/.#ad#/..#ad#/..#as#/..#of#"),
    "brace": (3, -1, "...###/..#bad#/.#aads#/#dds##/#as#/.#ddo#/.##ofo#"),
    "check": (2, 0, ".###/#bad#/#dda#/#das#/#as#/.#ao#/.#os#/..#ff#"),
    "high": (2, -2, ".####/#baad#/#adsd#/#ds#d#/#saaf#/##oo#"),
}
_CHEST = {
    "full": (-5, 0, ".#aaaaaaa#/#adwppwwwd#/#aawwwwwaa#/##aawwwaad#/.#sdaaad##/..######"),
    "low": (-5, 0, ".#aaaaaaa#/#aawpwwwad#/#aaawwwadd#/.#sdaaad##/..######"),
    "roll": (-5, 0, ".#aaaaaaa#/#awpwwawad#/#awwwwaddd#/#aaawads##/.#daasd#/..#####"),
}
_SUPPORT = {
    "plant": (1, 1, "..#ad#/.#ad#/.#as#/#ad#/#od#/##ffo#"),
    "bend": (1, 1, "..#ad#/.#ad#/.#as#/#od#/##ffo#"),
    "tuck": (1, 1, "..#ad#/.#ad#/#od#/#ffo#/.###"),
    "long": (1, 1, "..#ad#/.#ad#/.#as#/#ad#/#ad#/#od#/##ffo#"),
}
# Hand poses. Turn the palm out so the far edge of the web survives the pack.
_PALM = {
    "stop": (2, 6, ".....of/..of#fa#of/..#fabbaaf/.#faabaab#/foaabbbafo/.#fbaad#/"
                   "ofabadfo/fao#bad#/....#bad#/....#bad#/....#bad#/....#baa#/"
                   "....#baaa#/.....#baaadd#/......##dad#/........###"),
    "push": (2, 8, "...of.of/..#fffaf#/..ofaabaf#/ofbabafo#/fofbbaad#/ofaabafo/"
                   "..#fad#/....#aad#/....#bad#/....#bad#/....#baa##/.....#baaad#/"
                   "......##saad#/........####"),
    "fold": (8, 11, "of#/fba#/oaf#/#ad#/#ad#/#ba#/.#baaad#/..#bad#/...###"),
    "fall": (8, 16, "....#a#/...#ad#/.#aaad#/#fo##s#/.#oo##/ffaf#/.#"),
    "draw": (8, 17, "...#ad#/..#ad#/.#ad#/.#od#/#ofo#/..#"),
    "elbow": (3, 16, ".#aad#/#baaad#/#ad#ad##/.#ad#sad#/.#ad####/..#od#/.#ffo#"),
    "prop": (3, 17, ".#aad##/#baaaad#/#ad##ad#/.#ad#.##/.#od#/##ffo#"),
    "sweep": (3, 12, "...fo/.ofo#/ffba#/.ofad#/fooad#/..#oad#/.#f##ad#/.....#aaaa#/"
              "......##ad#/........##"),
    "cut": (3, 16, "....#oa#/.o##aad#/fbaaad###/of##sdaad#/fo#.##saa#/.fo...###"),
    "check": (10, 15, ".fo/foa#/ofaad#/fo#ad#/.fo#ad#/...#ds#/....##"),
    "catch": (10, 17, ".#ad#/#ooad#/fo#ad#/.#f##a#/.fo#.##"),
    "tuck": (10, 17, "..#ad#/.#ad#/#fad#/#oad#/.#fs#/.##"),
}
# For steep reaches bring the body to the hand. The head pitches forward
# over the elbow, still showing both eyes. The heel folds behind the hip.
_HIGH_THIGH = (
    (9, 11, ".#####...###/#dbabd##badad#/#adsd##adsddad#/##as##ad#dsdd#/#da##ad#.#ds#/"
     "#add##ad#.#as#/.#aa#.##a##ad#/..#ao#.#of##as#/..#of#.#ff#.ad#/..###.....#od#/"
     "..........#ffo#"),
    (9, 12, ".#####...###/#dbabd##badad#/#adsd##adsddad#/##as##ad#dsdd#/#da##ad#.#ds#/"
     "#add##ad#.#as#/.#aa#.##a##ad#/..#ao#.#of##as#/..#of#.#ff##od#/..###.....#ffo#"),
)
_LOW_THIGH = (
    (8, 14, "...###......###/..#bad###..#baa#/.#baa#aad##abad#/#aaadadads#adas#/#dd##sadad#dds#/"
     "#ad#.##dsds#do#/.#of#..#aa##of#/.###....###.##"),
    (8, 15, "...###.....####/..#bad###..#baa#/.#baa#aad##abad#/#aaadadads#adad#/#dd##sadad#dsd#/"
     "#ad#.##dsds#oo#/.#of#..#aa####/.###....###"),
)
_REACH = {
    "north": (
        (8, 4, ".....of/...fo#ofo/..#fbaaf#/.#ofad##/#faad#/f#add#/##ad#./#baa#/##aad#/.#aaa#/"
         "..#ad#..."),
        (8, 4, ".....of/...fo#ofo/..#fbaa#/..#oad##/.#faad#/of#add#/##ad#./#baa#/##aad#/.#aaa#/"
         "..#ad#..."),
    ),
    "high": (
        (8, 8, "..fo/.#fa#/.faaf#/#oaad#/#ad#/#ad#/#ad#/#aa#/.#aa#/.#ad#/..#ad#/..##"),
        (8, 10, ".fo/ofa#/foa#/..ad#/.#ad#/#aad#/#baa#/.#aad#/..##"),
    ),
    "south": (
        (8, 18, "....#ad#/...#bad#/..#bad#/.#bad#/.#daa##/..#abaaff/..#ffaabaf#/.of#ofa##fo/...#ofaaaf/......of"),
        (8, 19, "....#ad#/...#aad#/..#bad#/.#dad#/.#baa##/..#ffaabaf#/.of##of##fo/....#fabaf/.....of"),
    ),
    "low": (
        (8, 17, "..#ad#/.#ad#/#aa#/#ad#/.#ad#/.#oaa#/#ofaafo/fo#of#/...fo"),
        (8, 19, "..#ad#/.#aad#/#bad#/#oad##/foafafo/.fo##"),
    ),
}


# The near hand crooks around the ankle or over the hood. Fold the near
# leg under the belly. The shoulder follows the palm into the corner.
_ARCH = (
    (8, 10, ".....#######/...##aababad#/.##daaadddsad#/#baaddss###ad#/#aa##aad##das#/"
     "#ad##ad#.##ds#/#bad#ad#..#of##/#aao#of#.#ffof#/#off####..###"),
    (8, 11, "......#######/...###ababad#/.##baaadddsad#/#aaaddsd##dad#/#ad##aad##das#/"
     "#ad##ad#..#of##/#bad#of#.#ffof#/#aao####..###/#off#"),
)
_STOOP = (
    (8, 13, "..###....#####/.#bad#..#baaab#/#baaaa###adsad#/#addaddsaadssd#/#asdaoaa##dsad#/"
     "#dds#baa#.#aad#/#aad#aas#.#aoa#/.#dd#dsa#.#ofo#/#ad##ddaaad###/#sd#s##ddad#/.#oad#.#adad#"),
    (8, 13, "..###.....####/.#bad#..##baab#/#baaaa###adsad#/#addaddsaadssd#/#asdaoaa##dsad#/"
     "#dds#baa#.#aad#/#aad#aas#.#aoa#/.#dd#dsa#.#ofo#/#ad##ddaaad###/#sd#s##ddad#/.#oad#.#adad#"),
)
# Curl toward the ankle from outside the cheek. Spread the finger pads
# above the boot edge. On the second beat the elbow drops, the pads fold.
_UPPER_WEB = (
    (1, 4, ".of#.of/.#fbaff/ofaaaaf/..#oba#/...#faa#/....#oa#/.....#ba#/.....#aad#/"
     "......#aad#/......#daaa#/.......#bad#"),
    (1, 4, ".of##/.#fbaf#/ofaaaf/..#oad#/...#faa#/....#fa#/.....#ba#/.....#aa#/"
     "......#aad#/......#daaa#/.......#bad#"),
)
_LOWER_WEB = (
    (1, 21, ".......#bad#/.......#aad#/......#aaa#/..##baad#/..#faa##/..#oaafo/.#abaaf#/of#foofo/.of#"),
    (1, 21, ".......#bad#/.......#aad#/......#aaad#/..##baad#/..#faa##/..#ofafo/.#abaafo/of#foofo/.of#"),
)


# Swing a wider elbow through an empty corner. Knuckles fan outward
# before the elbow drops, with the forearm behind the near eye.
_FAN = (
    (1, 3, ".of#..of/.#foafaf#/ofbaababof/.#bbaadofo/.ofbaad#/ofabafo/"
           ".#aadofo/..#ad#/..#ad#/..#ab#/.#bad#/.#baaa##/..#aabbadd#/"
           "...##addad#/.....#####"),
    (1, 3, "..ofo/.#foaf#/ofbaaff#/.ofbaaafo/.#baaado/ofaabfo/.#fadofo/"
           "..#ad#/..#ad#/..#ad#/..#ba#/..#baa##/..#baaadd##/...##bbaad#/"
           ".....#####"),
)
_FLAT = (
    (1, 19, ".......#bad#/......#aaad#/.....#baad#/.....#baad#/....#aaad#/"
     "...#baaad#/..#fbaaaofo/.#ofaabaf#/ofabaf#af/of#fof#/.of#"),
    (1, 19, "........#bad#/.......#aad#/......#bad#/.....#baad#/....#aaad#/"
     "...#baaadd#/..#faaaaofo/.#ofbaaf#/#fabaf#af/of#fof#/.of#"),
)


def _gin(body, marsh, take):
    ink = _gin_inks(body, marsh)
    face = body.crop((9, 14, 22, 21) if marsh else (10, 12, 22, 17))

    def pose(x, y, leg, chest, foot, hand, behind=False, cheek=0):
        # Both eyes and the mouth line belong to the original resting crop.
        out = Image.new("RGBA", (32, 32))

        def rel(part):
            u, v, shape = part
            return x + u, y + v, shape

        _draw(out, ink, rel(_KNEE[leg]), rel(_CHEST[chest]), rel(_SUPPORT[foot]))
        if behind:
            _draw(out, ink, hand)
        out.alpha_composite(face, (x - 6 + cheek, y + 1 - face.height))
        if not behind:
            _draw(out, ink, hand)
        return out

    lift = 3 if marsh else 0

    def side(x, y, leg, chest, foot, palm):
        # Reach for the same cuff from both native resting heights.
        a, b, shape = _PALM[palm]
        start = b + (1 if palm in ("stop", "push", "sweep", "cut") and marsh else lift)
        # Hold the eyes back from the rising web until the elbow has folded.
        return pose(x, y + lift, leg, chest, foot, (a, start, shape),
                    behind=palm == "fold", cheek=2 if palm in ("stop", "push", "fold") else 0)

    # Feet down and web out, an elbow-led shoulder check, or a high slap.
    blows = (
        ((14, 15, "drive", "full", "long", "stop"),
         (14, 16, "brace", "low", "plant", "push"),
         (14, 16, "brace", "roll", "plant", "fold"),
         (15, 17, "sit", "low", "bend", "draw")),
        ((10, 16, "drive", "roll", "plant", "elbow"),
         (10, 17, "brace", "low", "bend", "prop"),
         (13, 17, "brace", "low", "bend", "fall"),
         (15, 16, "sit", "full", "plant", "draw")),
        ((14, 14, "hop", "full", "tuck", "sweep"),
         (13, 15, "drive", "roll", "long", "cut"),
         (14, 17, "brace", "low", "bend", "fall"),
         (15, 16, "sit", "roll", "plant", "draw")),
    )[take]
    hit, push, release, collect = [side(*p) for p in blows]

    def vault(gesture, press=False, room=False):
        high = gesture in ("north", "rise")
        diagonal = gesture in ("rise", "drop")
        if diagonal:
            out = Image.new("RGBA", (32, 32))
            if high:
                y = 12 + 2 * marsh
                _draw(out, ink, _ARCH[press], (8, y, _CHEST["low" if press else "full"][2]),
                      (13, y + 1, _SUPPORT["bend"][2]))
                # Keep the near eye clear. The wrist wraps around the
                # outside edge and the elbow crosses below the iris.
                _draw(out, ink, (_FAN if room else _UPPER_WEB)[press])
                out.alpha_composite(face, (10, 8 if press or not room else 7))
                if room:
                    _draw(out, ink, (8, 13, ".#/.#/aad#/add#/##"))
                else:
                    _draw(out, ink, (8, 12, "a#/.a#/..ad#/..#dad#/...###"))
            else:
                _draw(out, ink, _STOOP[press], (9, 20, "#dwpwwwaa#/#aawwwad##/#daaadad##/.######"),
                      (17, 20, ".#ad#/#ad#/#od#/#ffo#"))
                out.alpha_composite(face, (8, 21 - face.height))
                _draw(out, ink, (_FLAT if room else _LOWER_WEB)[press])
            return out
        x = 17 if high else 16
        y = (11 + 2 * marsh if high else 16) + press
        out = Image.new("RGBA", (32, 32))
        _draw(out, ink, (_HIGH_THIGH if high else _LOW_THIGH)[press],
              (x - 5, y, _CHEST["low" if press else "full"][2]))
        if high:
            _draw(out, ink, _REACH[gesture][press])
        out.alpha_composite(face, (x - 6, y + 1 - face.height))
        if not high:
            _draw(out, ink, (18, 17 + press, "..#ad#/.#ad#/#ad#/#od#/#ffo#"), _REACH[gesture][press])
        return out

    def high_check(fold=False):
        if fold:
            return pose(15, 14 + 2 * marsh, "sit", "roll", "plant", _REACH["high"][1], behind=True)
        return pose(16, 13 + 2 * marsh, "spring", "roll", "long", _REACH["high"][0], behind=True)

    def low_check(fold=False):
        return pose(14 if fold else 15, 17 + fold, "brace" if fold else "high", "low",
                    "tuck", _REACH["low"][fold])

    # A raised hand must fold down around the eye, rather than disappear
    # into the chin. Brake at the elbow with the finger pads still apart.
    fold_up = (9, 6, "..fo/#ofaafo/foaab#/..#ad#/.#ad#/#aad#/#bad#/##aad#/.#aad#/..##")
    fold_out = (8, 7, ".of..fo/foaaf#/#obafo/.#ad#/.#ad#/.#ad#/.#ad#/.#bad#/..#aaad#/...##ad#/.....##")
    fold_down = (9, 18, "...#ad#/..#bad#/.#bad#/#aad#/#ad#/.#aaofo/ofbaafo#/.of#ofafo/...fo")
    fold_in = (9, 19, "....#ad#/...#bad#/..#bad#/.#baad#/#baaafo/#faaf#/of#fof#/.fo")

    pivot = body.copy()
    # The shoulder is back in place while the reaching web finishes folding.
    _draw(pivot, ink, (10, 18 + lift, "...#ad#/..#ad#/.#ad#/.#od#/#ofo#"))
    return [
        hit, push, release, collect, body.copy(),
        side(16, 15, "check", "roll", "long", "check"),
        side(16, 17, "high", "low", "bend", "catch"),
        vault("north"), vault("south"), vault("north", True), vault("rise"), vault("drop"), pivot,
        side(16, 16, "high", "full", "plant", "tuck"),
        high_check(), high_check(True), low_check(), low_check(True),
        vault("south", True), vault("drop", True), vault("rise", True),
        vault("rise", room=True), vault("drop", room=True),
        vault("rise", True, True), vault("drop", True, True),
        pose(15, 13 + 2 * marsh, "spring", "full", "long", fold_up, behind=True),
        pose(15, 18 + marsh, "high", "low", "bend", fold_down),
        pose(15, 13 + 2 * marsh, "spring", "full", "long", fold_out, behind=True),
        pose(15, 18 + marsh, "high", "low", "bend", fold_in),
    ]


# The shoulder and the fixed rear ankle, separate from the working hinge.
_BACK = {
    "flat": (10, 13, "......#..#/..##.#r##r#/##rr#rbbrbb#/#rhhcccrchrb#/#ccrrbbbbb##/"
             "#rbbrb#brb#/#bchc##cr##/.#chb##bcc#/.#cb#.#bhc#/.###...ch##/.##..##..##"),
    "low": (10, 14, "......#..#/...###r##r#/###rrrhbrbb#/#hhcccrrchbb#/#rrbbbbbb##/"
            "#bcrb##brb#/#bchc##br##/.#hc##.#chb#/.###...ch##/.##..##..##"),
    "twist": (11, 12, "......#/.#..##r##/####rbbbr#/#rhhcrrbrb#/#cchhccrhbb#/"
              "#rccrrbbbb#/#bbbrbb#b#/#bchr##cr##/#hcb##.#bc#/#cb#...#hc#/.###..ch##/.##.##..##"),
    "heel": (13, 13, "......#/.##.##r##/####rbrbb#/#rhhccrchb#/#chrrbbbb#/#rbbrb#b#/"
             "#bchc#cr##/#chb##bcc#/#cb#.#bhc#/.###..ch##/.##.##..##"),
}
_BROW = {
    "watch": (0, 0, ".###/#rbb#/#h###/##QF#/#####"),
    "low": (0, 1, ".###/#hbb#/##QF#/#####"),
    "blink": (0, 1, ".###/#hrb#/##Fr#/#####"),
    "tilt": (0, 0, "..##/.#bb#/#h###/#QF#b/#####"),
}
# Pale scutes across the upper snout, ivory pegs above the wine-dark mouth.
# Leave a bite of the background at the very end when the jaw opens.
_BITE = {
    "snap": (4, 14, ".##/#vb#######/#hchchhhhrb#/#cchhccrrbb#/#L#L#L#mbbc#/...##mmmmrc#/"
             "....mmmmmrb#/L#LL##mrcb#/#shhshhcc#/.#######"),
    "lock": (4, 15, ".#...####/#v####bbbr#/#hchchhhhrrb#/#cchhccrrbb#/#L#L#L#mmbc#/"
             "#mmLmmmmmrc#/#shhshhhcrb#/.#######"),
    "scoop": (3, 14, "......###/.#####bbb#/#vhchhhhhhrr#/#chhcccrrrb#/#L#L#L#mbbc#/....##mmmrc#/"
              "......#mmrb#/..L.L#mmrb#/#shhshhcc#/.#######"),
    "catch": (3, 14, "......###/.#####bbb#/#vhchhhhhhrr#/#chhcccrrrb#/#L#L#L#mbbc#/"
              "#mLmmmmmrc#/Lhhshhhhrb#/.#######"),
    "hook": (3, 14, ".......###/......#rbb#/....##hcrr#/.###hccrbb#/#vhchh#mbb#/#chh#Lmmrc#/"
             "#L#Lmm#hr#/.mm#Lshc#/#sshc##/.####"),
    "tug": (3, 15, ".......###/....###rbb#/.###hchcrr#/#vhchccrbb#/#chh#L#mbb#/#L#Lmmshrc#/"
            "#shhhhc##/.####"),
    "give": (8, 15, ".#..#####/#v##rbbrc#/#hchhhhrb#/#crhccrrb#/#L#L#mbc#/"
             "..mmLmhb#/L#L#hrb#/#shhhc#/.#####"),
    "loose": (10, 16, ".#..#####/#vbrchhhrb#/#hchchccrb#/#L#L#Lbrb#/.mmmmbc#/#shhshrc#/.#####"),
    "empty": (10, 13, ".#/#v###/#hhch##/.#L#L#rb#/.#..#Lmrc#/....##mb#/"
              ".....#mb#/....#mb#/..#L#rc#/#shhhc#/.#####"),
    "check": (10, 15, ".#..####/#v##brbb#/#hchhhhrb#/#crhccrrb#/#L#L#mbc#/..mmmmrb#/"
              "#shshrc#/.#####"),
    "back": (8, 8, ".##/#vh##/#hchh##/.#Lchhcc#/.#sh#Lrc#/..#rhmmrc#/...#shhrbc#/"
             "....###bbc#/......###"),
    "curl": (8, 16, ".....####/...##rhhrb#/..#hhccbrb#/.#chh#Lmr#/#chhLmmc#/#vh#mLsb#/"
             ".##shhc#/..####"),
    "withdraw": (10, 16, ".#..####/#vbrchhhrb#/#hchchccrb#/#L#L#Lbrb#/#mmmmbc#/#shhshrc#/.#####"),
}
_PIVOT = (
    (9, 12, "...###...##/..#brb###hr#/.##h##br##bb#/.#b#F#bb#QF#b#/##rr##bb###rr##/#bbrhhcchhhccb#/"
     "#bcvhhrhvhbrcb#/#b#hchrchhbbrb#/#b#L#L#L#rb#bc#/#hc#mmmmrb#bh#/.#b#shhhr#.ch#/.##.#####.##"),
)
# Foreshorten the muzzle, roll the shoulder forward, and leave a few
# irregular pegs over dark gums. Keep the small amber eye above the hinge.
_RISE = (9, 11, "...##..###/.##rbbrrbbr#/#brbbccrrrbb#/#cchrccchhrb#/#hhcrrccrbb#/"
         "#bccrbbrbbrb#/#bbrbbcrbbcc#/#c#bbchrb#bc#/#h##bcrb##h#/#c#.#bbb#.#cc#/##..#hccb#.##/"
         ".....#hccb#..#/......#rcb###h#/.......#hccrh#/........#####")
_BEND = (7, 8, "....####..#/...#rbb##rr##/.##brhhcbrbb#/##hccrrchhbb#/#hccrrbcrbb#/#brrbbrbbrb#/"
         ".##bcrrbrcc#/.#cbchrb#bc#/.#h#crb##h#/.#c#bb#.#c#/.###hcb#.##/....#cc#...#/.....#bb##b#/"
         "......#rrrc#/.......####")
_TURN = (8, 12, ".........###/.....#.##cc##/..###r#rbbrhc#/.#brbrccrrb#c#/#hbbbhhhcb#.#/"
         "#cbrrccbbr###/##hhccrbbrhc#/#brrbbbrbcch#/#crbcbrhb###/#bhhcbbc#ch##/"
         "#rhcrb#chccch#/#hcrb#.chh##c#")
_DIVE = (10, 10, "......####/......#rcb##/....##rbbcc#/....#rbb##h#/.#.#ccrb#.##/#c#rhhbbr#c#/"
         "#hcbhhcrbch#/#bcrccrhhrb#/.##rbbrbb##/.#rcbhrbcr#/#bchbcrbhcb#/#bcrhbbhrcb#/"
         "##brbbbbbr##/..###..###")
_LIFT = (
    (10, 4, "...##/..#vh#...L#/.#hhc#...s#/.#hchL...sh#/.#hcc#..Lhr#/.#chhLmmsr#/"
     ".#rch#mmhr#/..#ccrLmrb#/...#hcrrbb#/....#bbbb#"),
    (10, 4, "...##/..#vh#L#/.#hhc#r#/.#chhLch#/.#hcc#mr#/.#chhLmcr#/"
     ".#rch#mrbb#/..#ccrLmbb#/...#hcrrbb#/....#bbbb#"),
)
_SLOPE = (
    (1, 3, "..##/.#vh##/.#hhcc#/..L#hch/#sh..L#h/...sh#mLchcc#/....hsmmmLbhb#/"
     ".....rhLmmm#bb#/......chhmmmcb#/.......#hhchrb#/.........###"),
    (1, 3, "..##/.#vh##/.#hhcc#/#sL#hch/.#shrL#h/...#s##Lchcc#/....rcmL##bhb#/"
     ".....rchh###bb#/......chhrrrcb#/.......#hhchrb#/.........###"),
)
_DROP = (
    (11, 19, ".#bbbrrb#/#bccrbbrb#/#rchLmmrb#/#chc#mmcr#/#hhcLmmhr#/#chc#mLrc#/"
     "#hchL..ch#/#chh#..Lr#/.#vh#..r#/.###"),
    (11, 19, ".#bbbrrb#/#bccrbbrb#/#rchLmmrb#/#chc#mmcr#/#hhcLmrh#/#chc#mrc#/"
     "#hchLmh#/#chh#cr#/.#vh#L#/.###"),
)
_RAKE = (
    (1, 21, ".......#hhhr#/.......#hchrmm#/......#hhLmmch#/...#chhLmmr/..#chh#msh/.#hhL..Lh/#vh#..Lsh/"
     "#ch#..sh/.##...s#/.....##"),
    (1, 21, ".......#hhhr#/.......#hchrmm#/......#hhLmmch#/...#chh#Lmr/..#chhLmrr/.#hhLmch#/#vh#Lsh#/"
     "#chhcr#/.####"),
)


# Let the lower jaw scoop around the boot. Preserve an open pocket of
# dark water between the teeth until the press.
_GAPE = (
    (1, 3, "..##/.#vh###/.#hhcch#/.#shhchh#/...L#L#hhr/#sL...#Lchcc#/"
     ".#shL..mmmLbhb#/..#shLmmmm#bb#/...#hhrmmbrrb#/....#chhchrb#/.....######"),
    (1, 3, "..##/.#vh###/.#hhcch#/#schhchh#/.#shL#Lhhr/..#shhmmchcc#/"
     "...#shhL##bhb#/....#hchh#rbb#/.....#hcrrrcb#/......#hchrb#/.......####"),
)
_SEIZE = (
    (1, 21, ".......#hhhr#/......#hhcrmm#/.....#hchLmmch#/...#hchLmmmcr#/"
     "..#chhLmmmLcr#/.#hh#..mmLhr#/#vh#...Lshr#/#ch#.L#shr#/.##..shhr#/.....###"),
    (1, 21, ".......#hhhr#/......#hhcrmm#/.....#hchLmmch#/...#hch##mmcr#/"
     "..#chhLmLshr#/.#hhLmhshr#/#vh#Lshr#/#chhshr#/.#####"),
)


def _warden(body, take):
    ink = _inks(body, "#rbhQFcvLms", (
        (14, 12), (14, 13), (15, 13), (14, 14), (15, 15), (16, 15),
        (18, 16), (9, 17), (9, 19), (12, 20), (9, 21)
    ))

    def paint(*parts):
        out = Image.new("RGBA", (32, 32))
        _draw(out, ink, *parts)
        return out

    def side(back, x, y, eye, mouth):
        u, v, shape = _BROW[eye]
        return paint(_BACK[back], _BITE[mouth], (x + u, y + v, shape))

    # Drive forward on the far heel, scoop upward or twist across the shin.
    blows = (
        (("flat", 9, 10, "watch", "snap"), ("low", 9, 11, "watch", "lock"),
         ("flat", 12, 11, "watch", "give"), ("heel", 13, 12, "blink", "loose")),
        (("low", 9, 10, "low", "scoop"), ("low", 9, 10, "low", "catch"),
         ("flat", 12, 10, "tilt", "give"), ("heel", 13, 11, "low", "loose")),
        (("twist", 10, 11, "tilt", "hook"), ("flat", 9, 11, "watch", "tug"),
         ("low", 12, 11, "low", "give"), ("heel", 13, 12, "blink", "loose")),
    )[take]

    def steep(view, close=False, pull=0):
        back, jaws, eye_x, eye_y = view
        x, y, shape = jaws[close]
        u, v, armor = back
        # A checked reach pulls the head four pixels back and the shoulder
        # two. The next drawing turns the jaw through a shallow angle.
        return paint((u, v + pull // 2, armor), (x, y + pull, shape),
                     (eye_x, eye_y + pull // 2, _BROW["watch"][2]))

    north = (_RISE, _LIFT, 10, 10)
    # Curl the tail tip inside the hip on the way back from the boots.
    tucked = ((9, 11, _RISE[2].rsplit("/", 4)[0] +
               "/.....#hccb##c#/......#rcb#h#/.......#hcch#/........####"), _LIFT, 10, 10)
    south = (_DIVE, _DROP, 11, 16)
    rise = (_BEND, _SLOPE, 9, 8)
    drop = (_TURN, _RAKE, 8, 19)
    gape = (_BEND, _GAPE, 9, 8)
    seize = (_TURN, _SEIZE, 8, 19)

    hit, push, release, collect = [side(*p) for p in blows]
    return [
        hit, push, release, collect, body.copy(),
        side("heel", 14, 11, "tilt", "empty"), side("heel", 14, 11, "watch", "check"),
        steep(north), steep(south), steep(north, True), steep(rise), steep(drop), paint(*_PIVOT),
        side("heel", 14, 12, "low", "withdraw"),
        steep(north, pull=4), side("twist", 13, 9, "watch", "back"),
        steep(south, pull=-4), side("heel", 12, 13, "watch", "curl"),
        steep(south, True), steep(drop, True), steep(rise, True),
        steep(gape), steep(seize), steep(gape, True), steep(seize, True),
        # Close the long axis of the snout before swinging across the body.
        steep(tucked, True, pull=2), steep(south, True, pull=-3),
        paint(_BACK["twist"], (8, 6, _BITE["back"][2]), (13, 9, _BROW["tilt"][2])),
        paint((12, 13, _BACK["heel"][2]), (9, 18, _BITE["curl"][2]), (12, 15, _BROW["watch"][2])),
    ]


def frames(name, centered_body, take=0):
    """Return 29 cels at native pitch, authored to the west.

    The hit and press pairs are W 0/1, N 7/9, S 8/18, NW 10/20 and SW
    11/19. With free flanks, use NW 21/23 and SW 22/24 instead.
    Release on W 2, N 25, S 26, NW 27 or SW 28. The miss pairs are
    W 5/6, high 14/15 and low 16/17, followed by 13. Gather on 3, then
    4 or 12 for the final change of facing before the regular idle body.
    """
    assert centered_body.mode == "RGBA" and centered_body.size == (32, 32)
    assert take in range(3)
    if name == "Riverwarden":
        return _warden(centered_body, take)
    if name in ("GinFrog", "GinFrog-Marsh", "GinFrog-Marsh-Night"):
        return _gin(centered_body, name != "GinFrog", take)
    raise ValueError(name)

"""W08 and W09. Native westward cels for the existing melee event.

The bat bites. A defending moth can only make a small unarmed contact.
No nectar visit, dust, new attack, light, or movement of the actor's tile.
Legends sample each exact, centered rest body. One character is one pixel.
"""
from PIL import Image


def _paint(colors, pose):
    left, top, rows = pose
    image = Image.new("RGBA", (32, 32))
    for y, row in enumerate(rows.split(), top):
        for x, key in enumerate(row, left):
            if key != ".":
                assert 0 < x < 31 and 0 < y < 31, (x, y)
                image.putpixel((x, y), colors[key])
    return image


# The amber eyes over red slits and warm ears belong to the original bat.
# Keep the inner fang visible when the pack hides the outer one.
_BAT = {
    "#": (13, 8), "x": (9, 14), "v": (9, 13), "m": (10, 13),
    "u": (9, 12), "s": (10, 12), "p": (13, 9), "d": (14, 10),
    "g": (13, 10), "a": (14, 12), "r": (14, 13),
}

# The level snap keeps the nearer wrist below the far one until release.
_SNAP = (3, 5, """
    ............#
    ............###
    ...........#umv##
    ....#....##mvx#x#
    ....#p..p##vx#..#
    ....#d##g#xx#...#
    ...#######x#.##
    ..##a#xx###.#su##
    ..##r#vx#x#usumvx#
    #gd###xx#umvmv#xx#
    ###f.p#x#vvxx#.###
    ....#p#xvxx##...#
    .#pdd#.###x##
    ..###.....#..#
    """)
_CLAMP = (3, 7, """
    ...........#
    ....#....#.###
    ....#p..p##umv#
    ....#d##g#vx#x#
    ...#######x#..#
    ..##a#xx##..#
    ..##r#vx####su##
    #gd###xv#x#umvmx#
    ###fp#xx#ummvx#x#
    ..####xvvvx##...#
    ......####x##
    ..........#.#
    """)
_BREAK = (9, 6, """
    ..........#
    ..........##
    ...#...#.#um#
    ...#p.p#.#mv#
    ...#d#g##vx.#
    ..######x##..#
    ..#a##a##..###
    .##r##r###usmv#
    #gd#xxvx#umvxv#
    .##f#xvx#mx#x.#
    ..####vv##..#
    .....#xx#
    ......##
    """)
_RISE = (9, 5, """
    ............#
    ....#....#..##
    ....#p..p#.#su#
    .#..#d##g##umv#
    .##.######mvxx#
    #um##a##a#vx#x#
    #vmx#r##r#xv#.#
    #xvm#xdgx###
    #.#########
    #...##vv##
    .....#vv#
    .....#xx#
    ......##
    """)
_CHECK = (9, 8, """
    ....#....#
    ....#p..p#
    ....#d##g#...#
    .#..######..##
    .##.#a##a#.#um#
    #us##r##r##mmv#
    #vmx#xdgx#vxx##
    #xv########m#.#
    #.#x##vv##x#
    #..#.#vv#..#
    .....#xx#
    ......##
    """)
_SHORT = (9, 5, """
    .........#
    ........###
    ...#..##umv#
    ...#pg#vx#x#
    ...#dg#x#.##
    ..######..#
    .##a#xx#.#su##
    .##r#vx##umvm#
    #dg##xx#mvx#x#
    #f.p#xvx#x#..#
    ...p#xvx#v#
    .#dg#######
    ..##....#.#
    """)
_EMPTY = (9, 7, """
    ........#
    ...#..####
    ...#pp#mv#
    ...#dg#xx#
    ..#####x#.#
    .##a#xx###su##
    .##r#vx#umvmv#
    #dg##xx#mv#xx#
    #fp##xvx#x#..#
    .####xvx#v#
    .....######
    .........#
    """)
# A leading mouth can meet a boot while the compact trailing arm clears
# the other occupant of the row. Reopen the fingers after breaking away.
_UP = (6, 7, """
    ##
    #dg##p#.#
    .#f##d#.#p#
    ..#a####dg#
    .pg#r##x###
    .#g##xxv##su#
    ..##xvx#uum#
    ....#xv#vm#
    ....#xv#x#
    ....#vxx##
    ....#us###
    .....#vmx#
    .....#v#x#
    .....##.#
    .....#
    """)
_DOWN = (6, 12, """
    ..........#
    .........###
    ........#sum#
    ....#..#umvm#
    ...#p##mvx#xv#
    ...#dg#vx#.#x#
    ..#####x#....#
    .##a#xx#xx###
    .##r#xv#usmm#
    #dg###x#mv#x#
    ###f.p##x#..#
    ....#p###
    ..#pd#
    ...##
    """)
_UP_OUT = (9, 7, """
    ......#
    ....#.p#
    ...#p#g#
    #dg#####
    ##f#a#xx#..#
    ..##r#vx##um#
    ...##xv#xum#
    ....#vx#mvx#
    ....#vv#x#x#
    ...#um###..#
    ...#x#xx#
    ...#..##
    """)

# A bank. The far wrist stays up and the near thumb dives below the ribs.
# It sweeps back through level as the head turns home.
_BANK = (3, 5, """
    .............#
    ............##
    ...........#us##
    ....##..##.#mvxv#
    ....#p#.#p#vx#.#
    ....#gd#dg#x#..#
    ....#######x#
    ...##a#xx###
    ..###r#vx#xvx###
    .#gd###xx#xvvxx##
    ###f.f.p##usm##.#
    .....#gp##x#usm#
    .#pddd##.#xvmu##
    ..####...#xvv#vx#
    ..........#x#.#x#
    ..........##..#.#
    ..........#.....#
    """)
_BANK_CLAMP = (3, 6, """
    .............#
    ............###
    .....##.##.#suv#
    .....#p##p#mv#x#
    .....#gd#g#x#..#
    ....#######x#
    ...##a#xx####
    ..###r#vx#xvx###
    .#gd###xx#xvvxx#
    ###fpfp###usm##.#
    ..########umsvv#
    .........#xvum#vx#
    ..........#xx#.#x#
    ..........#x#....#
    ...........#
    """)
_BANK_OUT = (9, 7, """
    ..........#
    ...##..##.##
    ...#p#.#p#su#
    ...#gd#dg#mv#
    ...######x#x#
    ..##a#xx#x#.#
    ..##r#vx###
    .#dg####xx##
    .#f#xvv##usm#
    .###xvx#xvum#
    #um##xx#xv#x#
    #xv#.####x#.#
    #.##....##..#
    ........#
    """)
_BANK_RISE = (9, 5, """
    .#
    .#.##....##
    #su#p#..#p#
    #vm#gd##dg#
    #xv#######
    #.#x#a##a#..#
    ..###r##r#.##
    ....#xdgx##um#
    ....######smv#
    ....##vv##xxv#
    .....#vv#.#.##
    .....#xx#.#..#
    ......##
    """)
_BANK_CHECK = (9, 8, """
    ...##....##
    ...#p#..#p#
    ...#gd##dg#..#
    .#..######..##
    .##.#a##a#.#su#
    #us##r##r##mmv#
    #vmx#xdgx#vxx##
    #xv########m#.#
    #.#x##vv##x#
    #..#.#vv#..#
    .....#xx#
    ......##
    """)

# Lift the far wrist into one continuous edge. Keep the leading eye
# high and leave room between the near fang and the neighboring hood.
_BANK_SHORT = (10, 4, """
    .............#
    ............##
    ..........#su
    .##..##..#um
    .#p#.#p##mv#
    .#gd#dg#vvx#
    #a####xvx#.#
    #r#xx###...#
    dg##vx#
    f..px#xx##
    ...p#x#usmv#
    ...g#xx#vmv#
    #pgd#.#xxuv#
    .###...#vx##
    .......##v.#
    ........##x#
    .........##
    ..........#
    """)
_BANK_EMPTY = (10, 6, """
    ...........#
    ..........##
    .##.##...#su
    .#p#p#..#uv#
    .#d#g###mvx#
    .#####xx##.#
    #a#xx##x#..#
    #r#vx#xvv##
    dg####xvxxx#
    fpfp#x#usm##
    ####..#xvum#
    .......#v#x#
    ........#x.#
    .........##
    ..........#
    """)

# An undercut. The chin goes up first. The hips swing below the shoulders
# until the tight return beat brings the two eyes back into view.
_SCOOP = (3, 8, """
    ...#..#....#....#
    ...##.#p..p#...###
    ...#u##d##g#..#usm#
    ...#v#########umvv#
    ...#x#a##a###umvxv#
    ...###r##r##mvx#.x#
    #gd####xx##vxv#..##
    ###f.p#vx#vx##....#
    ....#p#xvx###
    .#pdd#xvvx#
    ..###.#vv#
    ......#xx#
    .......###
    """)
_SCOOP_CLAMP = (3, 8, """
    ......#....#
    ....#.#p..p#....#
    ....###d##g#...###
    ...#um######..#usm#
    ...#vx#a##a###umvv#
    ...#x##r##r##mvx#x#
    #gd####xxx##vxv#.##
    ###fp#xvxx#xx##...#
    ..####xvvx###
    ......#vv#
    ......#xx#
    .......##
    """)
_SCOOP_OUT = (9, 6, """
    ...#...#
    ...#p.p#
    ...#d#g#
    ..######....#
    .##a##a##..###
    .##r##r###sum#
    #gd#xxvx#umvx#
    #f###xvx#mv#x#
    .##x#xvx#x#..#
    .#mv##vv##
    .#x#.#xx#
    .#....##
    """)
_SCOOP_RISE = (9, 5, """
    ....#....#
    ....#p..p#
    ....#d##g#
    ....######
    ....#a##a#
    ..###r##r###
    .#us#xdgx#um#
    #mvx######xvm#
    #xx###vv###xx#
    #.#..#vv#..#.#
    #....#xx#....#
    ......##
    """)
_SCOOP_SHORT = (9, 8, """
    ....#....#..#
    ..#.#p..p#.##
    ..###d##g##su#
    .#uv######umv#
    .#vx#a##a#mxv#
    .#xx#r##r#x#x#
    #dg##xxx#xv#.#
    ##f.p#vx#v#
    ...#p#vx##
    .#pd##vv#
    ..##.#xx#
    ......##
    """)
_SCOOP_EMPTY = (9, 8, """
    ....#....#
    ..#.#p..p#..#
    ..###d##g#.##
    .#uv######umv#
    .#vx#a##a#mvx#
    .#xx#r##r#x#x#
    #dg##xxx#xv#.#
    ##fp#xvx#v#
    .####vvx##
    .....#xx#
    ......##
    """)

# The final checked pose retains the rest face and pivots the outer arms.
_BAT_TAKES = (
    (_BANK, _BANK_CLAMP, _BANK_OUT, _BANK_RISE, _BANK_CHECK,
     _BANK_SHORT, _BANK_EMPTY, _UP, _DOWN, _UP_OUT),
    (_SNAP, _CLAMP, _BREAK, _RISE, _CHECK, _SHORT, _EMPTY, _UP, _DOWN, _UP_OUT),
    (_SCOOP, _SCOOP_CLAMP, _SCOOP_OUT, _SCOOP_RISE, _CHECK,
     _SCOOP_SHORT, _SCOOP_EMPTY, _UP, _DOWN, _UP_OUT),
)


# The common moth has chalky pale wings and a moss-colored vein. In the
# Grove, three bands cross a violet wing. The dark stem between them turns
# with the thorax, and the feelers bend away from the point of contact.
_GROVE = {
    "#": (8, 10), "v": (10, 15), "s": (9, 13), "h": (9, 11),
    "l": (12, 10), "c": (9, 14), "b": (15, 15), "e": (12, 10),
}
_COMMON = {
    "#": (9, 9), "v": (14, 10), "s": (10, 10), "h": (10, 10),
    "l": (10, 10), "c": (10, 10), "b": (15, 11), "e": (10, 10),
}

# Wing check. The leading fan meets the shoulder and folds against the
# thorax. The far fan lifts clear, then the two wings trade height.
_FAN = (4, 7, """
    .............###
    ..........e.#hh#
    ......e..#.#hll#
    .......#.#.lsov#
    ..####.###hlscc#
    .#hhhl###llccv#
    #lolvsv#hlcvv##
    #lslcc#h#vvllh#
    #ccsvl#b#ccvh#
    #vvlh##v#vlh#
    .##hhl######
    ..#llh#
    ...###
    """)
_FAN_FOLD = (4, 8, """
    ..........####
    .....e..e#hhhl#
    ......#.#llsov#
    .......##lsscc#
    ...###.##lccv#
    .##hhl###svvh#
    #hllss#h#cvlh#
    #lovsc#b#llh#
    #lsvcl#v####
    #ccvh##v#
    .##lhh##
    ..#lh#
    ...##
    """)
_FAN_OUT = (9, 7, """
    .....e...e
    ......#.#..###
    ###...###.#hhl#
    #hh#######llsv#
    #llsh##hlsosvc#
    #sosl#h#lsvccv#
    #ccss#b#ccvvh#
    #vvcc#v#vvllh#
    .#hlv#v#hhlh#
    .#lhh#######
    ..###
    """)
_FAN_RISE = (9, 6, """
    .###....e
    .#hh#...#
    #hllv#.#...###
    #lsovh###.#hh#
    #sslc####hhll#
    #ccsv#h#llsoc#
    .#vcl#b#ssccv#
    .#hlh#v#ccvvh#
    ..##vv#vvvhh#
    ....###hllh#
    .......####
    """)
_MOTH_SETTLE = (9, 9, """
    ###........###
    #hh#e....e#hh#
    #llh##..##hll#
    #ssl######lss#
    #ccsl####lscc#
    #vvccshhsccvv#
    .hhvvvbbvvvhh
    .##hlv##vlh##
    ...#llvvll#
    ...########
    """)
_FAN_SHORT = (9, 7, """
    ...........###
    ......e...#hh#
    ...e..#..#hll#
    ....#.#.#hlso#
    .....###hlsvc#
    ..###v#hlsccv#
    .#hhlv#slcvh#
    #hlos#h#cvhh#
    #sslc#b#vll#
    #ccsv#v####
    .#hvl##
    .#hh#
    ..##
    """)
_FAN_FALL = (9, 9, """
    .....e.....###
    ..e..#...##hh#
    ...###..#hlls#
    ....####hlosc#
    ..###v#hlsccv#
    .#hhv#hlscvh#
    #hlls#b#cvhh#
    #losc#v#llh#
    #ccsv######
    .#hhvl#
    ..#ll#
    ...##
    """)
_FAN_UP = (6, 5, """
    ..###
    .#hhl#..e
    #hllsv#.#..e
    #loscc##..#
    #ssvslv###..###
    #ccvlv##h###hh#
    .#vhlh#hb#hlls#
    .#llh##v#lsosc#
    ..###.##v#sccv#
    ........#cvvh#
    ........#vhlh#
    .........####
    """)
_FAN_DOWN = (6, 11, """
    ...........###
    ....e...e.#hh#
    .....#.#.#hll#
    ......###hlsv#
    .....##v#lsoc#
    ....###h#sscc#
    ..##hl#b#ccvh#
    .#hlls#v#vvh#
    .#lsvc######
    #svoccvl#
    #ccsvlh#
    #llhhv#
    .####
    """)
_FAN_UP_OUT = (9, 6, """
    ...e..e
    .##.##...###
    #hh###..#hh#
    #llvh###hll#
    #sosl#h#lsoc#
    #ccss#b#sscc#
    .#vcc#v#cvvh#
    .#hlv#v#vlh#
    ..###v#ll##
    .....####
    """)

# Side-on body check. Both forefeet brace below the eye. The paired
# wings swing back along the flanks, then brake the upward recoil.
_BUMP = (3, 6, """
    .........####
    ........#hhhl#
    .......#hllsc#
    ......#hloscc#
    ....e.#lsscvvh#
    ....#.#sscvhh#
    ...e.##ccvlh#
    ....###vvhlh#
    ...##eh#Vvvl##
    .#hh##hBVVBb##
    #vlhlh#v#hhhv##
    #hvv##.#hllsvc#
    .##....#lsoscvh#
    .......#ssccvh#
    .......#ccvlh#
    ........#lhh#
    .........###
    """)
_BUMP_FOLD = (3, 7, """
    ........####
    .......#hhh#
    ......#hllsc#
    .....e#loscc#
    .....##sscvh#
    ...e.##ccvll#
    ....###vvhh##
    ...##eh#Vvvl#
    .#hh##hBVVBb#
    #vlhlh#v#hlhv##
    #hvv##.#hllsvc#
    .##...#hlosccv#
    ......#ssccvh#
    .......#lvhh#
    ........###
    """)
_BUMP_OUT = (9, 6, """
    ...e....###
    ....#..#hhl#
    .e..#.#hlls#
    ..####hlosc#
    .#v##hlsscv#
    .#eh#ssccvh#
    #h##hccvlh#
    .#.#bVVhh##
    ...#v#hllh#
    ...#v#losvc#
    ....#ssccvh#
    ....#ccvlh#
    .....####
    """)
_BUMP_RISE = (10, 6, """
    .....e...####
    ..e..#..#hhhl#
    ...#.###hllsv#
    ..#####hloscc#
    .#hhl#hlsscvv#
    #hlls#h#ccvlh#
    #sosc#b#vhlh#
    #sscc#v#llh#
    #ccvvh#####
    .#vhlh#
    ..####
    """)
_BUMP_SHORT = (9, 6, """
    .......####
    ......#hhhl#
    .....#hllsc#
    ..e.#hloscc#
    ..#.#lsscvvh#
    .e.##sscvhh#
    ..###ccvlh#
    .##eh#VVhh##
    #hh##hBVVVh##
    #vlh#v#hlhv##
    .#hv#.#llsvc#
    ..##.#lsoscvh#
    .....#ssccvh#
    ......#cvlh#
    .......###
    """)
_BUMP_EMPTY = (9, 8, """
    .....####
    ....#hhhl#
    ..e#hllsc#
    ..##losccv#
    .e#ssccvh#
    ..##cvll##
    .##eh#VVhh##
    #hh##hBVVVhl#
    #vlh#v#hlhvv#
    .#hv##hloscv#
    ..##.#lsccvh#
    ......#vhlh#
    .......####
    """)
_BUMP_UP = (6, 7, """
    ##..e
    #hh#.#..#
    #vl###.#hhl#
    .##el##hlls#
    ..##hh#losc#
    ...#v#sscc#
    ...#b#cvvh#
    ...##hvlh#
    ....#lhvv#
    ....#llhv#
    ....#losc#
    .....#cvh#
    .....#lhh#
    .....###
    """)
_BUMP_DOWN = (6, 12, """
    .......####
    ......#hhhl#
    .....#hllsc#
    ...e.#losccv#
    ...#.#ssccvh#
    ..e##hccvlh#
    ..###v#hh##
    ..#vh#lsvvll#
    .#el##ssoccv#
    #hh#b#ccvvh#
    #v##vvvhlh#
    .#.######
    """)
_BUMP_UP_OUT = (9, 7, """
    ....e..###
    .e..#.#hhl#
    ..###hllsc#
    .#ev#hlosc#
    #hh#hlsscv#
    .#v#bsscvh#
    ..##v#vhl#
    ..#hs#vl#
    ..#lv###
    ..#cvhl#
    ...#hh#
    ....##
    """)

# A low glancing brush. The near forewing wheels around the head and
# carries the two low hind lobes over the body as the moth peels away.
_BRUSH = (4, 9, """
    .......e...e
    ........#.#.####
    ..#####.####hhhl#
    .#hhhlh#v##hllsc#
    #hllssv##hlosccv#
    #lsovcc#h#sscvvh#
    #ssccvv#b#ccvhl#
    #ccvvll#v#vhlh#
    .#vhh###vvllh#
    ..###..#hl###
    ........##
    """)
_BRUSH_PRESS = (4, 10, """
    .......e..e
    .......#.#..###
    ...###.####hhh#
    .##hhlh#v#hlls#
    #hhllsv##lsosc#
    #lloscc#h#sccv#
    #svccvv#b#cvvh#
    .#cvvhl#v#vlh#
    .#lhh##vv#lh#
    ..###..####
    """)
_BRUSH_OUT = (9, 8, """
    ...........##
    .....e..e.#hl#
    ......###.#hl#
    .....####hlsv#
    ...##h##hlsoc#
    ..#hhl#h#sccv#
    .#hlls#b#cvvh#
    #hlosc#v#hlh#
    #ssccv##llh#
    #ccvvl#..##
    .#vhh#
    ..###
    """)
_BRUSH_RISE = (10, 7, """
    ..###
    .#hhl#..e
    .#llsh#.#..##
    #hlosvl###hh#
    #sscvv#v#lls#
    #ccsvl#h#soc#
    .#vvhl#b#ssc#
    .#hlv#v#ccvh#
    ..###.##vhl#
    ........###
    """)
_BRUSH_SHORT = (9, 9, """
    .....e....e
    ......#..#.##
    ..###.####hhh#
    .#hhl#v##hlls#
    #hllsv##hsosc#
    #loscc#h#sscv#
    #ccvvh#b#ccvh#
    #vhlh##v#vhh#
    .###..#vlh##
    .......###
    """)
_BRUSH_EMPTY = (9, 10, """
    .....e..e
    ......##..###
    ......####hhl#
    ..####v##hlls#
    .#hhlv##hsosc#
    #hllsc#h#sscv#
    #loscc#b#ccvh#
    #ccvvl#v#vhh#
    .#vhh##vlh##
    ..###..###
    """)

_COMMON_SETTLE = (9, 8, """
    .##........##
    .#h#######.h#
    .#hh#v#v###h#
    ##hh##b###hh##
    #hhlhhbhhhlhh#
    #hhvhhbhhhvhh#
    ##hhvhbhhvhh##
    .#hhhhbhhhhh#
    .##hh#b##hh##
    ..##########
    ...#......#
    """)


_MOTH_TAKES = (
    (_BUMP, _BUMP_FOLD, _BUMP_OUT, _BUMP_RISE, _MOTH_SETTLE,
     _BUMP_SHORT, _BUMP_EMPTY, _BUMP_UP, _BUMP_DOWN, _BUMP_UP_OUT),
    (_FAN, _FAN_FOLD, _FAN_OUT, _FAN_RISE, _MOTH_SETTLE,
     _FAN_SHORT, _FAN_FALL, _FAN_UP, _FAN_DOWN, _FAN_UP_OUT),
    (_BRUSH, _BRUSH_PRESS, _BRUSH_OUT, _BRUSH_RISE, _MOTH_SETTLE,
     _BRUSH_SHORT, _BRUSH_EMPTY, _FAN_UP, _FAN_DOWN, _FAN_UP_OUT),
)


def frames(name, body, take=0):
    """Contact, compress, break, recoil, settle, miss, whiff, up, down, up-out."""
    key = name.replace("_", "").replace("-", "").lower()
    if key == "cavebat":
        inks, poses = _BAT, _BAT_TAKES[take]
    elif key in ("grovelanternmoth", "grovelanternmothgrove"):
        inks = _COMMON if key == "grovelanternmoth" else _GROVE
        poses = _MOTH_TAKES[take]
    else:
        raise ValueError(name)
    colors = {mark: body.getpixel(xy) for mark, xy in inks.items()}
    if any(color[-1] != 255 for color in colors.values()):
        raise ValueError(f"Expected the centered, open-winged {name} rest sprite")
    if inks is _BAT:
        colors["f"] = (255, 240, 195, 255)
    else:
        # The pale moth has a dark thorax behind its eye. The Grove
        # form retains the two separate bands through this same turn.
        colors["B"] = colors["b"] if inks is _GROVE else colors["#"]
        colors["V"] = colors["v"] if inks is _GROVE else colors["#"]
        colors["o"] = colors["#"] if inks is _GROVE else colors["b"]
        if inks is _COMMON:
            # A thin chalk rim catches the light when the wing turns edge-on.
            colors["l"] = colors["e"] = (239, 235, 193, 255)
            colors["s"] = (179, 185, 158, 255)
            poses = (*poses[:4], _COMMON_SETTLE, *poses[5:])
    return [_paint(colors, pose) for pose in poses]

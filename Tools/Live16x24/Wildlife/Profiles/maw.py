"""W19. A rooted shearing bite, a low trap and a rearing snap.

Rows are hand-drawn in a 32×32 neutral field, right-facing. The higher marsh
crest and pale chin distinguish the drowned-wood form from its brown cousin.
The near hind foot bears weight while the upper lip follows the boot or hood.
"""
from PIL import Image

# In each pair the second color is the existing Peat Works ink. Dark wine
# stays inside the jaws. The upper fang is never the eye highlight.
INK = {
    '#': ('251d20','10111d'), 'k': ('221921','221829'), 'b': ('51322d','55302a'),
    'm': ('71633e','b22f2c'), 'r': ('a36240','b22f2c'), 'o': ('bf8143','f05d2f'),
    's': ('d2ac70','d78a30'), 'g': ('d2ac70','ffca48'), 'f': ('ffe398','ffedac'),
    'd': ('602436','702038'), 't': ('aa5336','f05d2f')
}
COLORS = [{k: bytes.fromhex(v[i]) for k,v in INK.items()} for i in range(2)]

# Coordinates are measured from the support row, including for high thrusts.
SHEAR = """
..........####
.......###orrs##
....###foorossor#
...#sffbmmsf#groo#
..#omrrrbms##brrro#
..#rrsbbrosrrogsffg#
.#orsrrbbsoffffsggg#
.#rrrmbrosfkfkkf###
.#osrmbb##kkdkk#
.#rrrmbm#kdddkk#
.#orrmbm#kdttttoo###
.#rrbmbbrroossgffgs#
..#bbbrmrrroooorrb#
..#bb#.rrb#.#brr##
.#rss#.#rs#.##ros#
"""
CLAMP = """
..........####
.....#####roso##
....#ffbooosgso#
...#sobbmmsf#gro#
...#mrrrbrs##broo#
..#rossoomorrsfffg#
..#oorrmbbsoffgsss#
.#rorrrbmsfkkfkkk#
.#srrmbm#kkkddkkr#
.#orrmbbrrooossfg#
..#rrbrrrrmmrrrb#
..#bbb#rmbbbbrb#
..#bb#.rrb.#br#
.#rss#.#rs#.#ro#
"""
DRAW = """
.......###.###
.....##sfg#gfg#
....#sro#ror#o#
...#borr#bro#r#
..#mrrbbroorrr#
..#orsbrogfffg#
.#orrrb#fkkfk#
.#srrmb#kkdd#
.#rrrmbbroossg#
..#bbbrroorrb#
..#rmbrbrrrb#
.#orb#.rr#.br#
.#rs#.#rs#.#ro#
"""
RECOIL = """
......###.###
.....#sgg#sfg#
....#ro#oro#ro#
...#grr#rbr#rb#
..#gsrbroogffg#
.#orrrb#fkkkf#
.#orgsb#kkdk#
.#srrb#kddtk#
.#orbmbrooosfg#
.#rrrbrrogffgo#
..#rrb#rrroob#
..#rb#.rr#.b#
.#rss#.#rs#.rs#
"""
FALL = """
...........####
.......####roso##
.....##fosrrsgggo#
....#ffrbmrsf#gro#
...#sombrrrs##broo#
..#mrrbboorrrrooro#
..#rrssbmrrroossffg#
.#orroormbroooffsgg#
.#srrrmmb#kfkkf####
.#orrbmb#kddttk#
..#brrmm#kddtrooor##
..#bbbrroorossgffgs#
..#bb#.rrb#brroorr#
.#rss#.#rs#.##ro##
"""
TRAP = """
...........####
.....######sgso#
....#ffroorfg#go#
...#sommrrrs##bro#
..#mmrrbboorroorro#
..#rrrsmbrrrooosfg#
.#oorrmmbrroofffgs#
.#orrbmb#kfkfkfk##
.#srrmbb#kdttttroo#
..#rrmmbrrossssgss#
..#bb#brmmmbrrrbb#
..#bb#.rrb#.bro#
.#rss#.#rs#.#ros#
"""
REAR = """
.............####
..........###srrs#
........##srsfg##o#
.......#fobrrsg#roo#
.....##sobbmrosffgg#
....#ffrrrsoffgf###
...#srrrbbgffkk#
...#mmrroosfkdk#..#
..#orrrbrb#kdtk#.os#
..#rrssbm#kdttrrofg#
.#orrormb#dttrosgs#
.#srrmmbbrooossrb#
.#ormrmbmorroorb#
..#rbbmrmrrbrb#
..#bbbrmmr#.br#
..#bb#.rrb.#ro#
.#rss#.#rs#
"""
UP = """
..........####
.......###soro#
......#frrsgf#o#
....##obmmos##ro#
...#ffsrbrososffg#
...#srbrrbsoffgf#
..#mrrsbrofkfkf##
..#rrrmb#kddkrrg#
.#orrmbbrrososs#
.#srrmbmrrroor#
.#orbmrmmrrbb#
..#bbrrrmbbbr#
..#bb#.rrb.ros#
.#rss#.#rs#
"""
SHORT = """
......###..###
....##sff##gfg#
...#ro#gorsr#o#
..#ror#brbrb#b#
..#orrbrossoor#
.#rrsrbbogffgg#
.#orrbb#fkkfk#
.#srrmb#kkdk#
.#orrmbkddtk#
.#rorbbrrossgg#
..#rrrbrooorr#
..#bb#.rr#.br#
.#rs#.#rs#.#ro#
"""
CLOSE = """
.......###.###
.....##sfg#gfg#
....#sro#rsr#o#
...#rrbr#brb#r#
..#orrbbroorrr#
.#rrsrbrogffgg#
.#orrmb#kkfkk#
.#srrmbroosss#
..#orrrrooorb#
..#bmrrbrrrb#
.#orb#.rr#.br#
.#rs#.#rs#.#ro#
"""


def draw(block, marsh):
    image = Image.new('RGBA',(32,32))
    rows = block.strip().splitlines()
    x0, y0 = 8, 27-len(rows)
    ink = COLORS[marsh]

    def place(x, y, key):
        if key != '.':
            image.putpixel((x+x0, y+y0), (*ink[key], 255))
    for y,line in enumerate(rows):
        for x,key in enumerate(line):
            place(x, y, key)
    if marsh and block in (DRAW,RECOIL,SHORT,CLOSE):
        # Both eye ridges show again as the mouth turns back to the camera.
        for start in (rows[0].index('#'), rows[0].rindex('#')-2):
            for y, line in [(-2, '###'),(-1, '#gf#'),(0, '#gfs#')]:
                for x, key in enumerate(line):
                    place(start + x - (0 if y == -2 else 1), y, key)
    elif marsh:
        # The higher scarlet ridge of the drowned-wood form, above the eye.
        edge = rows[0].index('#')
        for y,line in [(-2,'####'),(-1,'#goro#'),(0,'#ffrror#')]:
            for x,key in enumerate(line):
                place(edge+x-y-4, y, key)
    return image


def _side(name, rest, variant):
    assert name in ('maw_toad', 'maw_toad_marsh') and rest.size == (32,32)
    marsh = name.endswith('_marsh')
    sequence = ((SHEAR,CLAMP,DRAW,RECOIL), (FALL,TRAP,CLOSE,DRAW), (REAR,UP,CLAMP,CLOSE))[variant]
    cels = [draw(sheet,marsh) for sheet in sequence]
    # The selected take returns to the exact cheek and chin of each
    # resident. Only the alternate studies lift the chin on that beat.
    settle = rest.copy()
    if variant:
        for dx, key in enumerate('rssgo'):
            settle.putpixel((17+dx,24), (*COLORS[marsh][key],255))
    miss = ((SHORT,CLOSE), (CLOSE,SHORT), (UP,SHORT))[variant]
    return cels + [settle] + [draw(pose,marsh) for pose in miss]


# A4 regional highlights. Coordinates here are in the 16×24 body cell.
# Retain the D5 shear, and carry a single bright lower edge through recoil.
_MARSH_INK = (
    ((7,8,'gs'),(5,11,'gs'),(11,18,'ddoosg')),
    ((7,9,'gs'),(5,11,'gs'),(13,18,'gg')),
    ((11,18,'gf'),),
    ((10,18,'gg'),),
    (),
    ((8,11,'s'),(11,19,'gf')),
    ((11,18,'g'),),
)


def _chin(cels):
    def place(i, x, y, line):
        for col, key in enumerate(line, 8 + x):
            cels[i].putpixel((col, 4 + y), (*COLORS[1][key], 255))

    for i, patches in enumerate(_MARSH_INK):
        if not patches:
            continue
        for x, y, keys in patches:
            place(i, x, y, keys)
        place(i, 2, 22, 'g')
        place(i, 8, 22, 'g')
    for i, a, b, y in ((2,8,12,10),(3,7,11,10),(5,7,12,10),(6,8,12,11)):
        for x in (a, b):
            place(i, x, y, '#')
            place(i, x, y+1, '#')
            old = x - int(i == 5 and x == a)
            place(i, old, y+2, 'o')
            place(i, old, y+3, 'r')


# Curl the upper lip around a boot. The shorter lower jaw is visible
# below the boot even when the upper edge sits behind the traveler.
_HIGH_FOOT = """
.#rrrb#orrb#ro#
.#srrb#orrbb#b#
.#rrb#rrmbb#ob#
.#rb#rrrbb##rb#
..#b#.rrbb#.#o#
..#bb#.rrb..#r#
.#rss#.#rs#.rs#
"""
_NORTH = """
.....#######
...##osfffgs#
..#orossgffg#
..#rroosff##
.#sroogsff...##
.#orrrogf#..#fg#
.#orrogfkk..#fs#
.#sgrrogfkk#fsr#
.#gf#rogfkkdgo#
.#sg#rrosfkdgs#
.#orrbbrogffgo#
..#rrrbbrroso#
...#brrbbbro#
..#mrrrmrroo#
..#mrrrroorrb#
.##rrssoorrro##
.#orrrrbbbbros#
.#gorbrroorrro#
.#rrr#rroor#ro#
"""
_GRIP = """
......#####
....##rosffg#
...#oroooggfg#
...#rrroosffg#
..#srrrroogfs#
..#orrogfffgs#
..#osroogfkgo#
.#sgrroosfkgo#
.#oggrroffkg#
.#gf#rroogfg#
.#sg#brroogs#
.#orrbbrooob#
..#rrrbbrror#
..#mrrrbbroo#
.##rrbroorrrb#
.#orrssooorrro#
.#orrrrbbbbros#
.#gorbrroorrro#
.#rrr#rroor#ro#
"""
_FOLD = """
......######
.....#sgoofg#
....#orrogff#
...#srrroogf#
..#ogrrosoffgs#
..#gf#grofkfg#
.##sg#rrosfgs#
.#orrbbbrooso#
.#rrrbsrrrrob#
.#srrbrroorrob#
.#rrr#rroor#ro#
"""
# Let the teeth close on air high above the shoulder. The diagonal
# return uses a wider roll of the same cheek.
_CATCH_AIR = """
......##...##
.....#gf#.#gg#
....#rof#.#fg#
...#srsgf#fgs#
..#gorofkkgs#
..#gf#rgfkfo#
.##sg#rrosfgo#
.#orrbbrroos#
.#rrrbrrrrob#
.#srrbrroorrob#
.#rrr#rroor#ro#
"""
_SHUT_AIR = """
......#####
.....#sffgs#
....#rogfgo#
..##srrfgor#
..#gsrofgo#
.##gf#rsoos#
.#osg#rrroo#
.#rrrbrrrrob#
.#srrbrroorrob#
.#rrr#rroor#ro#
"""
_HIGH_ROLL = """
........###..##
......##sff##fg
....##oroogfkfg
...#mrrrosfkkgs
..#sgrrosffkfg#
..#gf#rrogfkgs#
.##sg#rrosofgs#
.#orrbbrrooso#
.#rrrbrrrrob#
.#srrbrroorrob#
.#rrr#rroor#rb#
"""

# A downturned bite. The far toe braces at the same height as the near
# heel. The upper arch stays wide. The lower jaw pivots round the hood.
_LOW_BACK = """
.....###..###
....#gfg##sgg#
...#ro#orro#or#
..#srr#broo#ro#
.#ogrrroooggsr#
.#rrbrooggfffg#
.#rr#oofkkkfkg#
.#rb#ogfkkkkks#
.#rb#rgkkddkkg#
"""
_LOW_OPEN = """
.#rb#oggkddkfo#
.#rb#rfkdddkfs#
.#rb#rgfkkkfgo#
..#rb#sgfkkfgr#
.#rss.rof#kfgs#
.....#rof#.fgs#
....#rogf..#gs#
....#osg#..#fo#
.....#gf...fg#
......#g...g#
"""
_LOW_PRESS = """
.#rb#ofkddkfsb#
.#rb#rofkdkgor#
.#rb#rofgkfgor#
..#rb#ogfkgorr#
.#rss.rofkfgrs#
.....#rogkfgs#
.....#rogffgo#
......#osfgs#
......#osffg#
.......#osg#
"""
_LOW_FOLD = """
......###.###
.....#sgg#sfg#
....#ro#oro#ro#
...#srr#rrr#ro#
..#grrrooosgsr#
.#orbbrogffggg#
.#orsb#fkkkfk#
.#srmb#fkkddg#
.#orrb#sgkddf#
.#rrrb#ogfkkg#
..#rrb#osgfgo#
..#rb#.roogg#
.#rss#.#rs#fg#
..........#g#
"""
_LOW_AIR = """
......###.###
.....#sgg#sfg#
....#ro#oro#ro#
...#srr#rrr#ro#
..#grrrooosgsr#
.#orbbrogffggg#
.#orsb#fkkkfk#
.#srmb#fkkddg#
.#orrb#sgkddf#
.#rrrb#ogfkfg#
..#rrb#osg#gs#
..#rb#.rog.fg#
.#rss#.#rs#.g#
"""
_LOW_SHUT = """
.......###.###
.....##sgg#sfg#
....#sro#oro#o#
...#borr#brb#r#
..#mrrbbroorrr#
..#orsbrogfffg#
.#orrrb#fkkfk#
.#srrmb#ofkfg#
.#rrrmbbogfgo#
..#bbbrroogf#
..#rmbrbrrro#
.#orb#.rr#.br#
.#rs#.#rs#.#ro#
"""


def _pose(marsh, parts, *, ridges=(), depth=0, offset=0):
    """Place a drawing by its lowest row in world pixels relative to rest.
    Low contacts sit two rows higher in the cell, canceled by the renderer.
    """
    image = Image.new('RGBA', (32,32))
    ink = COLORS[marsh]

    def run(left, top, row):
        for x, key in enumerate(row, 8+left):
            if key == '.':
                continue
            assert 0 < x < 31 and 0 < top-offset < 31, (x,top,key)
            image.putpixel((x,top-offset), (*ink[key],255))

    drawing = [line for part in parts for line in part.strip().splitlines()]
    for y, row in enumerate(drawing, 27+depth-len(drawing)):
        run(0, y, row)
    # The high crests fold behind the jaw when the head turns up.
    if marsh:
        for x, y, row in ridges:
            run(x,y,row)
        run(2,26,'g')
    return image


_LOW_CREST = ((5,11,'###..###'), (4,12,'#gsg##sgs#'), (4,13,'#gfs##sgg#'))
_HIGH_CREST = ((0,6,'###'), (0,7,'#gsr#'), (0,8,'#sor#'))


def _ridge(rows, down=0, across=0):
    return tuple((x+across, y+down, row) for x, y, row in rows)


def _upright(marsh):
    def high(part, ridge=()):
        return _pose(marsh, (part,_HIGH_FOOT), ridges=ridge)
    def low(jaw):
        return _pose(marsh, (_LOW_BACK,jaw), ridges=_LOW_CREST, depth=5, offset=2)
    return {
        7: high(_NORTH, _HIGH_CREST), 8: low(_LOW_OPEN),
        9: high(_GRIP, _ridge(_HIGH_CREST, 1)),
        14: high(_CATCH_AIR), 15: high(_SHUT_AIR),
        16: _pose(marsh, (_LOW_AIR,), ridges=_ridge(_LOW_CREST, 1)),
        17: _pose(marsh, (_LOW_SHUT,), ridges=_ridge(_LOW_CREST, 1, 1)),
        18: low(_LOW_PRESS),
        25: high(_FOLD), 26: _pose(marsh, (_LOW_FOLD,), depth=1, ridges=_ridge(_LOW_CREST, 1)),
        27: high(_HIGH_ROLL),
    }

# On a diagonal the back leg stays low. The pale underside folds toward the
# cheek if either flank is hidden or occupied. The narrowest part of the
# elbow must pass the corner without crossing a second animal.
_RISE_BACK = """
..#rosrrbrosor#
.#osrrbbrrbrrr#
.#sorbbrrooro#
.#rrb#brooorb#
.#rrb#rroorrb##
.#rrrobrorrbrb#
"""
_RISE = """
.................###.##
...............##sffgfg
.............##rosgffg#
...........##rrroogs#
.........##rrorroogf#
........#orsorrogffk#.#
.......#sgsrrrooffk#.fg
......#srrrooogfk#..og#
.....#gsgroosffkk##fgs#
....#sgf#rogfkkddkfgs#
...#soro#rosfkddkfgs#
...#orrbbbroogfffgs#
..#sorrrrbbrroogs#
"""
_RISE_TIGHT = """
..................####g
.................#osffg
................#rog
...............#osf
...........####ogf
..........#oroffg
.........#srooffg
.......##rroogfk
.....##sgrofgkkf
....#sgf#rfkkdg
...#soro#rokdfg
...#orrbbrosfg#
..#sorrrrbbros#
"""
_RISE_CLOSE = """
..................#####
................##osffg
..............##rosgffg
............##orroogfg#
..........##orrrrooffg#
.........#rsorroogffgs#
........#sorrrooggfgs#
.......#ssrrooosffgs#
......#ogsoroofffgs#
.....#sgf#roogfkfgs#
....#soro#rosfkfgs#
...#sorrbbrooffgo#
..#sorrrrbbrroos#
"""
_RISE_CLOSED_TIGHT = """
...................###g
.................##osfg
................#rog
...............#osg
.............##rfg
...........##rofg
..........#rrofg#
........##srofg#
......##gsrogfg#
.....#sgf#roffg
....#soro#rofg#
...#sorrbbrors#
..#sorrrrbbror#
"""
_RISE_CREST = ((4,7,'###'),(3,8,'#gsg#'),(3,9,'#sor#'))
# The upper jaw passes over the hood. The near leg leans into the bite,
# toes curled around the same point as in the original shear.
_DIP = """
.......#####
.....##soroog##
...##sorrrrsgsg#
..#gorrbbrogf#ro#
.#sorrmbbroog#roo#
.#grrrbbrrroosggso#
.#rrb#bbrroosgfffgs#
.#rrb#rrbroofkkfffgs#
.#rrb#orbrogfkkk##ffg#
..#rb#orbbofkkdk#..#gf#
..#rb#rb#rogkdddk#...g#
.#rss#gs.#ogfkddkk#
..........#osfkddkg#
...........#osfkkkgf#
............#rogfffgsg#
.............#rroossggf
...............##rrrofg
.................#####g
"""
_DIVE_LOCK = """
.......#####
.....##soroog##
...##sorrrrsgsg#
..#gorrbbrogf#ro#
.#sorrmbbroog#roo#
.#grrrbbrrroosggso#
.#rrb#bbrroosgfffg#
.#rrb#rrbroofkkfffg#
.#rrb#orbroofkkksffg#
..#rb#orbbrosfkkkffg#
..#rb#rb#roogffkkkffg#
.#rss#gs.#roosfkkkffg#
..........#roosffkkfgs#
...........#rroosfffgs#
.............#rroosffgf
...............#rrrosgf
.................##roog
...................##sg
"""
_DIP_TIGHT = """
......#####
....##sorro##
...#sorrrssgs#
..#gorrbrogf#r#
.#sorrrbrog#ro#
.#grrrbbroogso#
.#rrb#brrogfgs#
.#rrb#rbrofkkfg
.#rrb#orbofkkkf
..#rb#orbfkkdkg
..#rb#rb#ogfddg
.#rss#gs.#ogfkg
............#ofk
.............#ofg
..............#offfggg#
...............#ogk##sg
................#ogfffg
.................#rroog
"""
_LOCK_TIGHT = """
......#####
....##sorro##
...#sorrrssgs#
..#gorrbrogf#r#
.#sorrrbrog#ro#
.#grrrbbroogso#
.#rrb#brrrooso#
.#rrb#rrbrogffg
.#rrb#orbrofkfg
..#rb#orb#rofg#
..#rb#rb#roosfg
.#rss#gs.#roogf
............#rgf
.............#osf
..............#rosfffg#
...............#rosfkfg
................#rooffg
..................#osfg
"""
_DIP_ROLL = """
......#####
...###sorro#
..#gooroosro#
.#srrbbrrogsr#
.#gsrrbbrgf#r#
.#rrmbbbosg#o#
.#rrrmbbroosgs#
.#orrbrorogffg#
..#rb#rrb#rofkg
..#bb#orb#ofkdg
.#rss#rs#.#ofkg
............#sf#
"""
_DIP_CREST = ((8,13,'###'),(7,14,'#gsg#'),(7,15,'#sor#'))


def _slant(marsh):
    def rise(part, pressed):
        ridge = _ridge(_RISE_CREST, pressed, pressed)
        return _pose(marsh, (part,_RISE_BACK,_HIGH_FOOT), ridges=ridge)
    def low(part):
        return _pose(marsh, (part,), ridges=_DIP_CREST, depth=6, offset=2)
    return {
        10: rise(_RISE_TIGHT, False), 11: low(_DIP_TIGHT),
        19: low(_LOCK_TIGHT), 20: rise(_RISE_CLOSED_TIGHT, True),
        21: rise(_RISE, False), 22: low(_DIP),
        23: rise(_RISE_CLOSE, True), 24: low(_DIVE_LOCK),
        28: _pose(marsh, (_DIP_ROLL,), ridges=_ridge(_DIP_CREST, 2), depth=1),
    }


def frames(name, rest, variant):
    """FollowThroughCel layout. Artwork faces east. Mirror for west.

    Retain the three side performances. 7–11 and 18–24 are the boot and
    hood contacts. The straight and corner returns each get a distinct
    drawing in 25–28. A low contact (8,11,18,19,22,24) is painted two
    screen pixels lower, keeping the hind web planted at (10,26).
    """
    marsh = name == 'maw_toad_marsh'
    cels = _side(name, rest, variant)
    if marsh and variant == 0:
        _chin(cels)
    extra = {12: rest.copy(), 13: cels[2].copy(), **_upright(marsh), **_slant(marsh)}
    cels.extend(extra[i] for i in range(7,29))
    if variant == 0:
        # The opening traveler's narrower sleeve can slip out of the old
        # press, though the broader Peat Works coat fills the same space.
        cels[1].putpixel((25,16), (*COLORS[marsh]['o'],255))
        for y in (16,17,18,19):
            cels[1].putpixel((26,y), (*COLORS[marsh]['s'],255))
            cels[1].putpixel((27,y), (*COLORS[marsh]['#'],255))
        # Keep a pixel of space for the miss bar and the interaction rim.
        # Draw in the far brow only. The hip and the hinge stay put.
        for i in (5,6,13):
            for y in range(14,18):
                if cels[i].getpixel((22,y))[3]:
                    cels[i].putpixel((22,y), (0,0,0,0))
                    cels[i].putpixel((21,y), (*COLORS[marsh]['#'],255))
        # Fold the middle foot behind the chin on a low miss. The hind
        # toe at (10,26) still bears the weight through the return.
        for i in (13,16,17):
            cels[i].paste((0,0,0,0), (14,26,19,27))
            cels[i].putpixel((16,25), (*COLORS[marsh]['g'],255))
    return cels

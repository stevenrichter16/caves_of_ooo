"""W19. A rooted shearing bite, a low trap and a rearing snap.

Rows are hand-drawn in a 32×32 neutral field, right-facing. The marsh crest
sits higher. The near hind foot stays planted through the shear and low bite.
The throat draws up between bites. A missed bite falls shut short of the mark.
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
....###...###
...#sff#.#sff#
..#rogso#rsoso#
..#ro#orrro#or#
.#orm#brrrb#rb#
.#rrbbrsffffsg#
.#mr#fkkfkkfk#
.#sr#kkkddkk#
.#rm#kdttttk#
.#rb#rosossgo#
..#rmrrroorrb#
.#gr##.rb#.br#
.#rs#.#rs#.#ro#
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


def frames(name, rest, variant):
    assert name in ('maw_toad', 'maw_toad_marsh') and rest.size == (32,32)
    marsh = name.endswith('_marsh')
    sequence = ((SHEAR,CLAMP,DRAW,RECOIL), (FALL,TRAP,CLOSE,DRAW), (REAR,UP,CLAMP,CLOSE))[variant]
    cels = [draw(sheet,marsh) for sheet in sequence]
    # Let the weight settle under the same eye before the final still.
    settle = rest.copy()
    for dx, key in enumerate('rssgo'):
        settle.putpixel((14+dx,23), (*COLORS[marsh][key],255))
    miss = ((SHORT,CLOSE), (CLOSE,SHORT), (UP,SHORT))[variant]
    return cels + [settle] + [draw(pose,marsh) for pose in (*miss,REAR,FALL,UP)]

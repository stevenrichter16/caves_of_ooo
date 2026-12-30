"""The orchard spider strikes in three-quarter view, facing left in source.

Keep the red pair, two ivory hooks and ripe green abdomen. The hind toes
brace while the near knee opens and the fangs fold under the head.
"""
from PIL import Image

INK = {
    'k': '171420', 'b': '433044', 'd': '2f5c35', 'g': '579843',
    'm': '99cf50', 'c': 'c5eb78', 's': 'aace82', 'f': 'ffefbf',
    'e': 'ff6035', 'u': '942234', 'r': '752843', 't': '2d1622',
}
INK = {key: (*bytes.fromhex(value), 255) for key, value in INK.items()}

# Take 0 runs low, take 1 raises the abdomen, take 2 turns the full mask.
DASH = (
    '.............kkk',
    '........kk..kmcmkk..kk',
    '......kkmgkkcmgmmgkkgdk',
    '.....kgk.kdgmgmggdk..dk',
    '.....d..kkbkgmggddk...k',
    '..kkkkkkbbbkgdgddkk...',
    '.kebekkgdkkmgkkkmgk',
    '.krttkgskddkk..kd.kgk',
    'ffkfkdd..kd.gk..k...k',
    '..ff.g...kd..dk',
    '...kd.....k...dk',
    '..kd......k....d',
    '..k.............k',
)
REAR = (
    '..........kkkk',
    '.........kmccmk',
    '.....kk.kmcmmggk.kk',
    '....kgskgmmgggdkkgdk',
    '...kd..kgmgmgddk...d',
    '...k..kkdgggddk.k...k',
    '...kkkbbkkgkkkgsgk',
    '.kkbbbkmmgk..kd..k',
    '.kekekgdkd..k.k...k',
    'fkrtkkd..kd....g',
    'fkkfkdk...g.....d',
    '..ff.k.....d.....k',
    '...k.k.....k',
)
SPRING = (
    '..........kkkk',
    '......kk.kmcmmk...kk',
    '.....kgskcmggmgkkgsk',
    '....kd..kgmmggdk.k..k',
    '..kkk..kkgmgdgdk..d',
    '.kgsgkkbbkgdddkgk..k',
    '.k.kbbbbkkmgkkgkdk',
    '.kkekkeuk.kdkk..dk',
    '.kkrttrkkgmk.dk..k',
    'ffkktfkkdk..k.dk',
    '...ff.kd.....k.k',
    '......k.......d.k',
    '.....k.........k',
)


def stamp(rows, x, y):
    result = Image.new('RGBA', (32, 32))
    for j, line in enumerate(rows, y):
        for i, key in enumerate(line, x):
            if key != '.':
                assert 0 <= i < 32 and 0 <= j < 32
                result.putpixel((i, j), INK[key])
    return result


def strike(take):
    return stamp((DASH, REAR, SPRING)[take], 4, (9, 7, 7)[take])

# Jaws close with the load on the forefeet, the rear legs still wide.
CLOSE = (
    '..........kkkk',
    '.....kk..kmcmmkk..kk',
    '....kgmkkcmgmggdkkggk',
    '...kd..dkgmmgggdk...k',
    '...k..kkkgmgdgddk.k..k',
    '..kkkkbbkdggddkkdgsk',
    '.kbbbkmgdkkggkgdk..dk',
    '.kekekgkkd..kkdk.k..k',
    'fktrkkd.kd..kd..k',
    '.ffkgd...g...kd..k',
    '...kd....d....k',
    '...k.....k....k',
)
# Withdraw the face between two sets of knees, then let the back swing
# round. The fangs are small ivory commas against the lower rim here.
BREAK = (
    '........kkkk',
    '...kk..kmcmmkk.kk',
    '..kgmk.kcmgmmgkgdk',
    '.kd..dkggmggmgk..d',
    '.k..kkkgmmggddk..k',
    '...kmgkdggddkkgmk',
    '..kd.kkbbkkdgdk..k',
    '..k.kbbbkmgkd.d...k',
    '...kkekkekd.k..k',
    '..gdkrtrkgdk.d..k',
    '.dkfkffkd.k...d',
    'k...kd.....k...k',
    '....k',
)
ROCK = (
    '.......kkkk',
    '...kk.kmccmk..kk',
    '..kgskcmgmggkkgsk',
    '.k..dkmmggmgdk..d',
    'k...kgmgmggdk.k..k',
    '..mgkggdgdddkmgk',
    '.kd.kddggddkgk.dk',
    'k...kkbbbbkkd...k',
    '..gmkkekkekkmg',
    '.kd.dkrttrkd.dg',
    'k..g.kfkkfk.g..k',
    'k..dkk....kkd..k',
    '..kd........dk',
    '..k..........k',
)
SETTLE = (
    '......kkkk',
    '...k.kmcmmk..k',
    '..gskkcmgmk.sgk',
    '.k..dgmggmgdk.kk',
    'k...kgggmggk...k',
    'k.gmkggdgddkmg',
    '.dk.kddggddk.kd',
    'k..dkkbbbbkkd..k',
    '..gmkkekkekkmg',
    '.kd.dkrttrkd.dk',
    'k..g.kfkkfk.g..k',
    'k..dkk....kkd..k',
    '..kd........dk',
    '..k..........k',
)
# The short miss ends with daylight between the open hooks and the
# player's hood. The knee folds under the head on the next beat.
SHORT = (
    '........kkkk',
    '....kk.kmcmmk..kk',
    '...kgskcmgmmgkkgdk',
    '..kd..kggmggdk...k',
    '..k..kkgmggddk.g..k',
    '..kkkbbkdgdkkdmgk',
    '.kbbbbkkmgk..kd..k',
    '.kekkekgdkkgk.d..k',
    'fkrttrkd..dk...k',
    'f.kffkkd..kdk...k',
    '...k.k..d..k.k',
    '.....k..k.....k',
    '....k',
)
FOLD = (
    '.......kkkk',
    '..kk..kmcmmk..kk',
    '.kgskkcmgmmgkkgdk',
    'k...dkmmggmdk...k',
    'k...kgmgmggdk....k',
    '..ggkdggddkkmgk',
    '.kd.kkbbbkkgd.dk',
    '.k.kbbbkmgkd.k.k',
    '..kkekkekd.k..k',
    '.gdkrtrkd.k..dk',
    'kdffkfkkd..d..k',
    'k...k.k.k...k',
    '....k........k',
)
# From above the hook opens to the north first, preceding the eyes.
HIGH = (
    'ff..ff',
    '.fkkfkgk...kk',
    '.krrrkdk..kgdk',
    '.kekkekk.kd..k',
    'kkbbbkmgkdk...k',
    'k.gkkkdkdkmkk',
    '..dk..kgmcmggmgk',
    '..k..kdcmgmmkk.dk',
    '....kdkgmggmdk..k',
    '....kkgmgggddk',
    '...kd.kdggddkgsk',
    '...k..kkgkkk.k.dk',
    '....kd.k..gd.k..k',
    '....k......dk',
    '............k',
)
LOW = (
    '........kk..kk',
    '...kk..kmckkgsk',
    '..kgskkcmgmmk..d',
    '..k..kgmmggmdk..k',
    '.k..kgmgmggddk',
    '...gkdgggddkkmgk',
    '..kdkkggdkkgd.kdk',
    '.k.kdkbbkkdk.k..k',
    '.k.dkbbbkmgk..k',
    '..k.kekkekdk..k',
    '..kgkrttrkk.k',
    '.kd.fkkfk.d.k',
    '.k.ff.ff..k',
    'k',
)
TUCK = (
    '...kk..kk',
    '..kgskkgsdk',
    '.kd..kk..d.k',
    '.kffkfkk.k..k',
    '..krtrkkgk..k',
    '..kekekd.kggk',
    'kgkbbkkgkkd.dk',
    'k.kddkgmcmgg.k',
    '..kkkgcmgmmkk.k',
    '.kd.kgmgmggdk',
    '.k.kdggmggddkgk',
    '...k.kddgdk.g.dk',
    '..k...kkkk..d..k',
    '.....kd......k',
    '.....k',
)


def frames(name, body, take=0):
    assert name == 'GiantSpider' and body.size == (32, 32)
    return [strike(take), stamp(CLOSE, 5, 10), stamp(BREAK, 8, 10),
            stamp(ROCK, 8, 8), stamp(SETTLE, 8, 9), stamp(SHORT, 9, 9),
            stamp(FOLD, 9, 10), stamp(HIGH, 7, 7), stamp(LOW, 5, 10),
            stamp(TUCK, 8, 7)]

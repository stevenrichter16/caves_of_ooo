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
    '......kk.kmccmk..kk',
    '.....kgskcmmgmgkkgdk',
    '....kd..kgmgmmgdk..k',
    '....k..kkgmggddgk.k',
    '...kkkkbkdggddkkdgmk',
    '..kebbekkmggkkgdk.dk',
    '.fkkrktkmgkd.ks..k.k',
    'fftrrtkdk.d..kdk..k',
    'f..ffkgd..kd..kd',
    '...f.kd....g...k',
    '....kd.....k....k',
    '....k',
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
    return stamp((DASH, REAR, SPRING)[take], (4, 4, 3)[take], (8, 7, 8)[take])

# Jaws close with the load on the forefeet, the rear legs still wide.
CLOSE = (
    '..........kkkk',
    '.....kk..kmcmmk.kk',
    '....kgmkkcmgmggkgdk',
    '...kd..dkgmmgggdk.k',
    '...k..kkkgmgdgdk.k',
    '..kkkkbbkdggddkkmgk',
    '.kbbbkmgdkkggkgdk.k',
    '.kekekgkkd..kkd.k',
    'fkrtkkd.kd..kd..k',
    'ffkfgd...g...kd..k',
    '..ffkd...d....k',
    '....k....k....k',
)
# Withdraw the face between two sets of knees, then let the back swing
# round. The fangs are small ivory commas against the lower rim here.
BREAK = (
    '.......kkkk',
    '...kk.kmcmmk.kk',
    '..kgskcmgmmkmgdk',
    '.kd..kggmggdk..k',
    '..k.kkgmmgddkk',
    '...kgkdggddkgmk',
    '..kd.kkbbkkgd.dk',
    '..k.kbbbmggkd..k',
    '...kkekkekdk.k',
    '..gdkrtrkgdk.dg',
    '.dkfkffkd.k...k',
    '.k..kd.....k..k',
    '....k',
)
ROCK = (
    '.......kkkk',
    '...kk.kmccmk.k',
    '..kgskcmgmggkgk',
    '.k..dkmmggmgdkkk',
    'k...kgmgmggdk..k',
    '..mgkggdgdddkmg',
    '.kd.kddggddkgkdk',
    'k...kkbbbbkkd..k',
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
    '......kkkk',
    '...kkkmcmmk.k',
    '..kgkcmgmmkgdk',
    '.kd.dggmggdk.k',
    '.k..kgmggddkk',
    '..kkbbkdgkkggk',
    '.kbbbkkmgkkd.k',
    '.kekkekgdkgk.d',
    'fkrttrkd.kdk.k',
    'f.kffkkd..dk',
    '...k.k..d.kk',
    '....k...k..k',
    '....k',
)
FOLD = (
    '......kkkk',
    '..kk.kmcmmk.k',
    '.kgskcmgmmgkgk',
    'k..dkmmggmdk.k',
    'k..kgmgmggdk',
    '.ggkdggddkkmgk',
    'kd.kkbbbkkgddk',
    'k.kbbbkmgkd.kk',
    '.kkekkekd.k..k',
    'gdkrtrkd.k..dk',
    'kffkfkkd..d..k',
    '...k.k.k...k',
    '...k........k',
)
# From above the hook opens to the north first, preceding the eyes.
HIGH = (
    'ff..ff',
    '.fkkfk',
    '.krrrk',
    '.kekkekk',
    '.kkbbkgdk.kk',
    '..kgkkkdkkgdk',
    '..kdk.kmgmkkdk',
    '...k.kmcmmgk.k',
    '...kkcmgmggkk',
    '..kgdkggmddkgk',
    '..k.kdggddkgkdk',
    '....dkggdk.k..k',
    '.....kdkkd..k',
    '.....k..gd.k',
    '.........k',
)
LOW = (
    '........kkk',
    '.......kmcmk',
    '......kcmgmmk',
    '....kkgmmggdk',
    '...kgskggddkk',
    '...kdkkggkkgdk',
    '..k.dkbbkkdk.k',
    '..k.kbbbkmgk.k',
    '...kkekkekdk..k',
    '..kgkrttrkk.k',
    '.kd.fkkfk.d.k',
    '.k.ff.ff..k',
    'k',
)
TUCK = (
    '.....kk..kk',
    '....kgskkgsdk',
    '...kd..kk..d.k',
    '...kffkfkk.k.k',
    '....krtrkkgkk',
    '....kekekd.k',
    '..kgkbbkkgkkg',
    '..k.kddkgmcgdk',
    '...k.kgcmgmmkk',
    '...kkkgmgmgdk',
    '..kd.ggmggddkg',
    '..k..kddgdk.gk',
    '....k.kkkk..d',
    '.....kd......k',
    '.....k',
)


def frames(name, body, take=0):
    assert name == 'GiantSpider' and body.size == (32, 32)
    return [strike(take), stamp(CLOSE, 5, 9), stamp(BREAK, 8, 10),
            stamp(ROCK, 8, 8), stamp(SETTLE, 8, 9), stamp(SHORT, 10, 9),
            stamp(FOLD, 10, 10), stamp(HIGH, 7, 7), stamp(LOW, 5, 10),
            stamp(TUCK, 8, 7)]

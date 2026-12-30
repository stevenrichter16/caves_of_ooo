"""Replay the W05 release measurements. Requires Python 3.10+ and Pillow.

Use Check.py alone for a portable review. Supply the pilot checkout at
656bd1f33 to compare the archived masks and AR4 row with the project.
A second argument can point to the proposed version of pounce.py.
"""
from pathlib import Path
from itertools import product
from statistics import mean
import csv
import math
import sys
import re
import importlib.util
from PIL import Image, ImageOps

D = Path(__file__).resolve().parent
PALETTE = dict(k="151522", t="292760", a="4149bb", c="8ba8fc", f="dedbed",
               b="b74719", m="ff9b2e", s="ffce41", e="fffec1",
               r="972e47", p="f28976")
COLORS = {k: (*bytes.fromhex(v), 255) for k, v in PALETTE.items()}


def read(name):
    with (D / name).open(newline='') as file:
        return list(csv.DictReader(file))


def points(image, threshold=255):
    a = image.convert('RGBA').getchannel('A')
    return {(i % a.width, i // a.width) for i, alpha in enumerate(a.tobytes()) if alpha >= threshold}


def shifted(shape, x, y):
    return {(u+x, v+y) for u, v in shape}


def flip(shape, width=32):
    return {(width-1-u, v) for u, v in shape}


def grown(shape):
    return {(u+x, v+y) for u, v in shape for x, y in product((-1, 0, 1), repeat=2)}


def clearance(shape, others):
    for count in range(32):
        if shape & others:
            return count
        shape = grown(shape)
    raise AssertionError('No obstacle')


def cel(sheet, index):
    return sheet.crop((index*32, 0, index*32+32, 32))


def masks_from_checkout(root):
    # Project the same resting neighbors and Peat Works/Opening poses as
    # the earlier Landing/Verify.py source study, at the centered pivot.
    sys.path.insert(0, str(root / 'Tools/Live16x24/Wildlife/Profiles'))
    import render
    out = render.OUT
    shapes = []
    for path in sorted((out.parent/'Wildlife').glob('*.png')) + sorted(out.glob('profile_*.png')):
        with Image.open(path) as image:
            if image.width > 32:
                image = image.crop((0, 0, 32, 32))
            shapes.append(points(render.centered(image) if image.width == 16 else image))
    shapes.append(shifted(points(render.BODIES['maw_toad_marsh']), 8, 4))
    assert len(shapes) == 31
    code = render.REGION.read_text().split('string[] Hood')[1].split('};')[0]
    pattern = re.findall(r'"([.#a-z]{16})"', code)
    assert len(pattern) == 24
    for hurt in (True, False):
        hood = {(x,y) for y,line in enumerate(pattern) for x,s in enumerate(line) if s != '.'}
        if hurt:
            hood = {(x-1, y+2) if y<15 else (x,y) for x,y in hood if x or y>=15}
            hood.update(((10,3), (12,5), (14,4)))
        name = 'opening-motion.png' if hurt else 'opening-base.png'
        with Image.open(out.parent/name) as im:
            left = 48 if hurt else 0
            opening = points(im.crop((left,0,left+16,24)),128)
        for figure in (hood, opening):
            shapes.extend(shifted(v,8,4) for v in (figure, flip(figure,16)))
    return shapes


def drawings():
    edits = {}
    with Image.open(D/'Drawings.png') as sheet:
        assert sheet.size == (128,32)
        for i, edit in enumerate(read('Source.csv')):
            image = Image.new('RGBA', (32,32))
            for y, row in enumerate(edit['rows'].split('/'), int(edit['y'])):
                for x, key in enumerate(row, int(edit['x'])):
                    if key != '.':
                        image.putpixel((x,y), COLORS[key])
            assert image.tobytes() == cel(sheet,i).tobytes()
            edits[edit['name']] = image
    assert list(edits) == ['AR4','Level','Fold','Slant']
    return edits


def check_source(row, masks, edits):
    if len(sys.argv) < 2:
        return
    root = Path(sys.argv[1]).resolve()
    assert masks_from_checkout(root) == masks
    live = root/'Assets/Resources/Sprites/Live16x24/WildlifeProfiles/wildlife_followthrough.png'
    with Image.open(live) as sheet:
        assert row.tobytes() == sheet.crop((0,256,928,288)).tobytes()
    print('All 39 source masks and the AR4 gecko row agree with the checkout.')
    if len(sys.argv) == 3:
        import pounce
        spec = importlib.util.spec_from_file_location('alternative', sys.argv[2])
        alt = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(alt)
        for kind, take in product(('PrickleBrowGecko','Furrowstalker'), range(3)):
            rest = ImageOps.mirror(cel(row,4))
            old = pounce.frames(kind,rest,take)
            new = alt.frames(kind,rest,take)
            assert len(old) == len(new) == 29
            for i, (a,b) in enumerate(zip(old,new)):
                selected = (i==28 and kind=='PrickleBrowGecko')
                assert b.tobytes() == (edits['Slant'] if selected else a).tobytes()
        print('Only gecko cel 28 changes across the three source takes.')


def indicators(im, direction, approach=False):
    # Coordinates use screen y from the top left of the 32 pixel cell.
    def world(s):
        if direction > 0:
            s = flip(s)
        return shifted(s, 2*direction, 5) if approach else s
    def center(shape):
        return tuple(mean(seq) for seq in zip(*shape))
    def mark(key):
        return {xy for xy in mask if im.getpixel(xy) == COLORS[key]}
    mask = points(im)
    eye = mark('e')
    throat = mark('s')
    tips = mark('f')
    assert len(eye) == 1 and throat and len(tips) == 3
    # The tail is the rightmost pale tip before reflection, with a
    # vertical tie resolved toward the raised tail on lower diagonals.
    tail = max(tips,key=lambda v:(v[0],-v[1]))
    return dict(body=center(world(mask)), eye=center(world(eye)),
                throat=center(world(throat)), tail=center(world({tail})))


def measure():
    atlas = Image.open(D/'Row31.png').convert('RGBA')
    assert atlas.size == (928,32)
    with Image.open(D/'Masks.png') as silhouettes:
        assert silhouettes.size == (39*32,32)
        masks = [points(cel(silhouettes,i)) for i in range(39)]
    edits = drawings()
    assert edits['AR4'].tobytes() == cel(atlas,28).tobytes()
    check_source(atlas,masks,edits)
    body = set().union(*masks)
    environment = set()
    for a,b in product((-1,0,1), repeat=2):
        if a or b:
            environment.update(shifted(body | flip(body),16*a,24*b))
    for name,draw in edits.items():
        mask = points(draw)
        assert set(draw.getchannel('A').tobytes()) == {0,255}
        assert all(0<x<31 and 0<y<31 for x,y in mask)
        piece = {next(iter(mask))}
        while delta := (grown(piece) & mask) - piece:
            piece.update(delta)
        assert piece == mask
        for direction in (1,-1):
            view = flip(mask) if direction>0 else mask
            number = {(16+16*direction+x,16+y) for x in range(-6,6) for y in range(-8,10)}
            near, badge = clearance(view,environment), clearance(view,number)
            assert near>=3 and badge>=3
            release = indicators(draw,direction)
            gathered = indicators(cel(atlas,3),direction)
            for room,hit,press in (('open',22,24),('tight',11,19)):
                for kind,approach in (('damage',press),('armor',hit)):
                    incoming = indicators(cel(atlas,approach),direction,True)
                    for key,coordinate in release.items():
                        yield dict(drawing=name, direction='SE' if direction>0 else 'SW',
                                   room=room, kind=kind, cel=approach, opaque=len(mask),
                                   clearance=near, markerGap=badge, landmark=key,
                                   x=round(coordinate[0],3), y=round(coordinate[1],3),
                                   incoming=round(math.dist(incoming[key],coordinate),3),
                                   outgoing=round(math.dist(coordinate,gathered[key]),3))


def scorpions():
    with Image.open(D/'Scorpion.png') as strip:
        assert strip.size == (80,24)
        if len(sys.argv) > 1:
            loc = Path(sys.argv[1])/'Assets/Resources/Sprites/Live16x24/Wildlife/Bodies/wild_scorpion.png'
            with Image.open(loc) as atlas:
                assert atlas.convert('RGBA').tobytes() == strip.convert('RGBA').tobytes()
        for name, draw in drawings().items():
            mask = points(draw)
            for direction, frame, other_side in product((1,-1), range(5), (0,1)):
                x = frame*16
                visitor = points(strip.crop((x,0,x+16,24)))
                near = shifted(flip(visitor,16) if other_side else visitor,8+16*direction,4)
                shape = flip(mask) if direction>0 else mask
                separation = clearance(shape,near)
                outlines = len(grown(shape) & grown(near))
                yield dict(drawing=name,direction='SE' if direction>0 else 'SW',
                           scorpion=frame,reflected=other_side,gap=separation,
                           shared=len(shape & near),withRims=outlines)


def verify():
    guests = [{k:str(v) for k,v in row.items()} for row in scorpions()]
    assert guests == read('Near.csv') and len(guests)==80
    assert all(int(row['shared']) == 0 for row in guests)
    print('80 scorpion placements checked.')

    rows = [{k:str(v) for k,v in row.items()} for row in measure()]
    assert rows == read('Motion.csv') and len(rows)==128
    clock = read('Clock.csv')
    for view in ('SE','SW','SE tight'):
        group = [r for r in clock if r['view']==view]
        assert [int(r['sample']) for r in group] == list(range(17,17+len(group)))
        assert all(float(a['ms'])<float(b['ms']) for a,b in zip(group,group[1:]))
        assert float(group[1]['ms']) == 0
        onset = next(float(r['ms']) for r in group if r['cel']=='28')
        gather = next(float(r['ms']) for r in group if r['cel']=='3')
        assert 106<=onset<160<=gather<222
        print(view, 'recorded hold', round(gather-onset,3),'ms')
    print('Four drawings, 128 landmark comparisons. Neighbor and marker margins passed.')


if __name__ == '__main__':
    assert __debug__
    verify()

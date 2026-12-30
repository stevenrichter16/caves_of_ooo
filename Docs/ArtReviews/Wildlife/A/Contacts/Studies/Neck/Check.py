"""Check all W01 release placements against the pilot source and atlas."""
from pathlib import Path
from itertools import product
import csv
import hashlib
import importlib.util
import re
import sys
from PIL import Image

ROOT = Path(sys.argv[1]).resolve()
PROFILES = ROOT / 'Tools/Live16x24/Wildlife/Profiles'
SOURCE = Path(sys.argv[2]) if len(sys.argv) > 2 else None
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(PROFILES))
import render


def load(path):
    spec = importlib.util.spec_from_file_location('candidate', path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def mask(image, threshold=255):
    alpha = image.convert('RGBA').getchannel('A')
    return {(i % alpha.width, i // alpha.width) for i, a in enumerate(alpha.tobytes())
            if a >= threshold}


def shift(points, dx, dy):
    return {(x + dx, y + dy) for x, y in points}


def mirror(points, width):
    return {(width - 1 - x, y) for x, y in points}


def hood(hurt):
    code = render.REGION.read_text().split('string[] Hood')[1].split('};')[0]
    pattern = re.findall(r'"([.#a-z]{16})"', code)
    assert len(pattern) == 24
    points = {(x, y) for y, line in enumerate(pattern) for x, ch in enumerate(line) if ch != '.'}
    if hurt:
        points = {(x - 1, y + 2) if y < 15 else (x, y) for x, y in points if x or y >= 15}
        points.update(((10, 3), (12, 5), (14, 4)))
    return points


def travelers():
    for hurt in (True, False):
        name = 'opening-motion.png' if hurt else 'opening-base.png'
        x = 48 if hurt else 0
        with Image.open(render.OUT.parent / name) as source:
            opening = mask(source.crop((x, 0, x + 16, 24)), 128)
        for figure in (hood(hurt), opening):
            yield figure
            yield mirror(figure, 16)


def company():
    lives = sorted((render.OUT.parent / 'Wildlife').glob('*.png'))
    bodies = []
    for path in lives + sorted(render.OUT.glob('profile_*.png')):
        with Image.open(path) as img:
            if img.width > 32:
                img = img.crop((0, 0, 32, 32))
            bodies.append(mask(render.centered(img) if img.width == 16 else img))
    bodies.append(shift(mask(render.BODIES['maw_toad_marsh']), 8, 4))
    assert len(bodies) == 31
    occupied = set().union(*bodies)
    return occupied | mirror(occupied, 32)


def margin(body):
    """Dilate by one pixel, including diagonals."""
    return {(u + x, v + y) for x, y in body for u, v in product((-1, 0, 1), repeat=2)}


def gap(a, b):
    """Manhattan distance between the nearest occupied pixels."""
    current = set(a)
    for distance in range(33):
        if current & b:
            return distance
        current = {(x+u, y+v) for x, y in current
                   for u, v in ((-1,0),(1,0),(0,-1),(0,1),(0,0))}
    raise ValueError('Unexpected separation')


def badge(x):
    return {(u, v) for u in range(x-6, x+6) for v in range(8, 23)} | {
        (u, v) for u in range(x-2, x+2) for v in range(23, 26)
    }


def check():
    assert __debug__, 'Use Python with assertions enabled.'
    records = []
    company_mask, figures = company(), list(travelers())
    assert len(figures) == 8
    with Image.open(HERE / 'Release.png') as artwork:
        assert artwork.mode == 'RGBA' and artwork.size == (128, 96)
        artwork.load()
    with Image.open(render.OUT / 'wildlife_followthrough.png') as atlas:
        assert atlas.mode == 'RGBA' and atlas.size in ((800,288), (928,288))
        atlas.load()
    with (HERE / 'Ink.csv').open() as file:
        inks = {(int(r['row']), int(r['column'])): r['rgbaSha256'] for r in csv.DictReader(file)}
        assert len(inks) == 87
    member = load(SOURCE) if SOURCE else render.graze
    directions = (('N', 0, -1), ('S', 0, 1), ('NW', -1, -1),
                  ('NE', 1, -1), ('SW', -1, 1), ('SE', 1, 1))
    for i, name in enumerate(('ReedbackGrazer', 'ReedbackGrazer-Field', 'ReedbackGrazer-Field-Night')):
        with Image.open(render.OUT.parent / 'Wildlife' / (name+'.png')) as idle:
            body = idle.convert('RGBA').crop((0, 0, 32, 32))
        sequence = member.frames(name, body)
        assert len(sequence) == 29
        for j, im in enumerate(sequence):
            assert im.size == (32, 32) and im.mode == 'RGBA'
            assert hashlib.sha256(im.tobytes()).hexdigest() == inks[i+23, j], (name,j)
            x, y = j*32, i*32
            if x < atlas.width:
                assert atlas.crop((x,y,x+32,y+32)).tobytes() == im.tobytes(), (name,j)
            if j < 25:
                continue
            x -= 800
            assert artwork.crop((x,y,x+32,y+32)).tobytes() == im.tobytes()
            raw = mask(im)
            assert all(0 < a < 31 and 0 < b < 31 for a,b in raw)
            assert all(im.getpixel(p) == (0,0,0,0)
                       for p in product(range(32), repeat=2) if p not in raw)
            connected = {next(iter(raw))}
            while added := (margin(connected) & raw) - connected:
                connected.update(added)
            assert connected == raw
        for direction, dx, dy in directions:
            k = 25+(dy > 0)+2*int(dx != 0)
            shape = mask(sequence[k])
            if dx > 0:
                shape = mirror(shape, 32)
            adjacent = set().union(*(shift(company_mask, 16*u, 24*v)
                                     for u,v in product((-1,0,1),repeat=2)
                                     if (u,v) not in ((0,0),(dx,dy))))
            v = shift(set().union(*figures),8+16*dx,4+24*dy)
            distance = gap(shape,v)
            bystander = gap(shape,adjacent)
            mark = gap(shape,badge(16+dx*16)) if dx and dy>0 else None
            assert distance >= 3 and bystander >= 2 and (mark is None or mark >= 4)
            records.append([i+23,direction,k,len(shape),distance,bystander,
                            mark if mark is not None else ''])
    with (HERE / 'Clearance.csv').open() as file:
        rows = list(csv.reader(file))
    assert rows[1:] == [list(map(str,r)) for r in records]
    print('Verified 75 retained cels, 12 releases, 18 placements and', atlas.width//32, 'atlas columns.')


if __name__ == '__main__':
    check()

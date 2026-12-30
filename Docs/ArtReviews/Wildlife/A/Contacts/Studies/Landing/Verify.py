"""Check the eight release cels against the native atlas and the motion ledger.

Run python3 -B Verify.py /path/to/pilot with Pillow. Both creature rows
of the study are included. The pilot repository supplies the masks.
"""
import math
from statistics import mean
from pathlib import Path
from itertools import product
import csv
import re
import sys
from PIL import Image

ROOT = Path(sys.argv[1]).resolve()
PROFILES = ROOT / 'Tools/Live16x24/Wildlife/Profiles'
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(PROFILES))
import render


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


def clearance(shape, environment):
    distance = 0
    while not shape & environment:
        distance += 1
        assert distance <= 32
        shape = margin(shape)
    return distance


def center(shape):
    return tuple(mean(values) for values in zip(*shape))


def poses():
    # Screen coordinates, positive down. Origin at the top left of a 32 px cel.
    for direction in ('N', 'S', 'NW', 'NE', 'SW', 'SE'):
        x = int('E' in direction) - int('W' in direction)
        y = 1 if 'S' in direction else -1
        if not x:
            yield direction, x, y, 'straight', 9 if y < 0 else 18, 25 if y < 0 else 26
        else:
            for room, upper, lower in (('open', 23, 24), ('tight', 20, 19)):
                yield direction, x, y, room, upper if y < 0 else lower, 27 if y < 0 else 28


def evaluate():
    with Image.open(HERE / 'Cels.png') as strip:
        assert strip.mode == 'RGBA' and strip.size == (928, 64)
        strip.load()
    with Image.open(render.OUT / 'wildlife_followthrough.png') as packed:
        assert packed.size in ((800, 288), (928, 288)) and packed.mode == 'RGBA'
        for i, y in enumerate((96, 256)):
            assert packed.crop((0, y, packed.width, y + 32)).tobytes() == \
                strip.crop((0, i*32, packed.width, i*32 + 32)).tobytes()
        print(f'{packed.width // 32} atlas columns compared per animal.')
    figures = list(travelers())
    bodies = company()
    others = set()
    for u, v in product((-1, 0, 1), repeat=2):
        if u == v == 0:
            continue
        others.update(shift(bodies, 16 * u, 24 * v))
        for mask_ in figures:
            others.update(shift(mask_, 16 * u + 8, 24 * v + 4))

    for i, row in enumerate((26, 31)):
        for direction, dx, dy, room, press, release in poses():
            landmarks = {}
            for label, cel in (('press', press), ('previous', 2), ('release', release), ('gather', 3)):
                im = strip.crop((cel*32, i*32, cel*32 + 32, i*32 + 32))
                ox, oy = (dx*2, dy*(5 if dx else 3)) if label == 'press' else (0, 0)
                raw = mask(im)

                def transform(shape):
                    return shift(mirror(shape, 32) if dx > 0 else shape, ox, oy)

                all_pixels = transform(raw)
                eye = (240, 200, 80) if i == 0 else (255, 254, 193)
                tip = (255, 240, 194) if i == 0 else (255, 206, 65)

                def feature(color):
                    return transform({pt for pt in raw if im.getpixel(pt)[:3] == color})

                landmarks[label] = dict(center=center(all_pixels), eye=center(feature(eye)),
                                        leadingInk=center(feature(tip)))
                if label != 'release':
                    continue
                assert set(im.getchannel('A').tobytes()) == {0, 255}
                assert min(min(x, y, 31-x, 31-y) for x, y in raw) >= 1
                group = {next(iter(raw))}
                while extra := (margin(group) & raw) - group:
                    group.update(extra)
                assert group == raw
                n = len(raw)
                gap = clearance(all_pixels, others)
                assert gap >= 3
                digit = ''
                if dy == 1 and dx:
                    marker = {(16 + 16*dx + u, 16 + v) for u in range(-6, 6) for v in range(-8, 10)}
                    digit = clearance(all_pixels, marker)
                    assert digit >= 3
                assert len(feature(eye)) == (2 if row == 26 and cel == 26 else 1)
                assert len(feature(tip)) >= (5 if i == 0 else 1)
                if row == 31:
                    assert len(feature((222, 219, 237))) == 3

            for feature_name in ('center', 'eye', 'leadingInk'):
                p, a, b, g = (marks[feature_name] for marks in landmarks.values())
                gap1, gap2 = math.dist(p, a), math.dist(p, b)
                assert gap2 < gap1
                assert max(gap2, math.dist(b, g)) < max(gap1, math.dist(a, g))
                yield dict(row=row, direction=direction, room=room, press=press, release=release,
                           pixels=n, clearance=gap, markerGap=digit, feature=feature_name,
                           previousStep=round(gap1, 3), revisedStep=round(gap2, 3),
                           previousToGather=round(math.dist(a, g), 3),
                           revisedToGather=round(math.dist(b, g), 3))


if __name__ == '__main__':
    assert __debug__
    rows = [{k: str(v) for k, v in item.items()} for item in evaluate()]
    with (HERE / 'Motion.csv').open() as stream:
        assert rows == list(csv.DictReader(stream))
    print('20 turn placements compared. All 60 feature rows and clearances agree.')

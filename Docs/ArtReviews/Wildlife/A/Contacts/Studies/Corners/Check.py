"""Recheck the open-flank study against both traveler poses and all standing bodies.

Run python3 -B Check.py /path/to/pilot [candidate_pounce.py] with Pillow installed.
The optional second argument also verifies the source drawings against the study.
"""
from pathlib import Path
from itertools import product
import csv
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


def clearance(shape, environment):
    distance = 0
    while not shape & environment:
        distance += 1
        assert distance <= 32
        shape = margin(shape)
    return distance


def read(name):
    with (HERE / name).open() as f:
        return {(int(row['row']), row['direction'], int(row['cel'])): row
                for row in csv.DictReader(f)}


def check():
    assert __debug__, 'Use Python with assertions enabled.'
    with Image.open(HERE / 'Drawing.png') as sheet:
        assert sheet.mode == 'RGBA' and sheet.size == (128, 64)
        sheet.load()
    with Image.open(HERE / 'Current.png') as original:
        assert original.mode == 'RGBA' and original.size == sheet.size
        original.load()
    with Image.open(render.OUT / 'wildlife_followthrough.png') as atlas:
        assert atlas.mode == 'RGBA' and atlas.size in ((672, 288), (800, 288), (928, 288))
        atlas.load()
    module = load(SOURCE) if SOURCE else None
    bodies, figures = company(), list(travelers())
    checks, spacing = read('Checks.csv'), read('Clearance.csv')
    assert len(checks) == len(spacing) == 16 and checks.keys() == spacing.keys()
    tests = 0
    for (row, direction, cel), expected in checks.items():
        measure = spacing[row, direction, cel]
        x = (10, 20, 11, 19).index(cel) * 32
        y = (26, 31).index(row) * 32
        image = sheet.crop((x, y, x + 32, y + 32))
        stage = {10: 21, 11: 22, 20: 23, 19: 24}[cel]
        top = (row - 23) * 32

        def packed(column):
            return atlas.crop((column * 32, top, column * 32 + 32, top + 32)).tobytes()

        assert original.crop((x, y, x + 32, y + 32)).tobytes() == packed(cel)
        if atlas.width >= 800:
            assert image.tobytes() == packed(stage)
        if module:
            name = 'Furrowstalker' if row == 26 else 'PrickleBrowGecko'
            # Rest does not contribute to the four authored diagonal drawings.
            for take in (0, 1, 2):
                sequence = module.frames(name, Image.new('RGBA', (32, 32)), take)
                assert len(sequence) in (21, 25, 29)
                # The larger atlas retains the tight bite at its old index.
                index = cel if len(sequence) == 21 else stage
                art = sequence[index]
                assert image.tobytes() == art.tobytes(), (name, cel, take)
        dx = 1 if 'E' in direction else -1
        dy = 1 if 'S' in direction else -1
        assert (cel in (10, 20)) == (dy < 0)
        assert (int(expected['x']), int(expected['y'])) == (2 * dx, 5 * dy)
        raw = mask(image)
        assert len(raw) == int(expected['area'])
        assert all(0 < a < 31 and 0 < b < 31 for a, b in raw)
        assert all(image.getpixel(p) == (0, 0, 0, 0)
                   for p in product(range(32), repeat=2) if p not in raw)
        connected = {next(iter(raw))}
        while added := (margin(connected) & raw) - connected:
            connected.update(added)
        assert connected == raw

        def position(points):
            return shift(mirror(points, 32) if dx > 0 else points, 2 * dx, 5 * dy)

        def colored(rgb):
            return position({uv for uv in raw if image.getpixel(uv)[:3] == rgb})

        shape = position(raw)
        other, flanks = set(), set()
        for u, v in product((-1, 0, 1), repeat=2):
            if (u, v) in ((0, 0), (dx, dy)):
                continue
            collection = flanks if (u, v) in ((dx, 0), (0, dy)) else other
            collection.update(shift(bodies, 16 * u, 24 * v))
        assert len(shape & flanks) == int(expected['flankPixels'])
        assert len(shape & other) == int(expected['otherPixels']) == 0
        assert clearance(shape, other) == int(measure['distanceToOtherBodies']) >= 3
        if dy > 0:
            # Eleven by seventeen, including the bottom point of the red single-digit marker.
            marker = {(16 + 16 * dx + i, 16 + j) for i in range(-6, 5) for j in range(-7, 10)}
            assert clearance(shape, marker) == int(measure['distanceToNumber']) >= 2
        eye = colored((240, 200, 80) if row == 26 else (255, 254, 193))
        assert len(eye) == 1
        if row == 26:
            jaw = feature = colored((255, 240, 194))
        else:
            feature = colored((255, 206, 65))
            jaw = colored((65, 73, 187)) | colored((139, 168, 252))
            assert len(feature) == 1
            assert len(colored((242, 137, 118))) == int(cel in (10, 11))
        visible, embedded = [], []
        for label, target in zip(list(expected)[-8:], figures, strict=True):
            face = shift(target, 8 + 16 * dx, 4 + 24 * dy)
            assert not (eye | colored((242, 137, 118))) & face
            assert len(shape & face) == int(expected[label]) >= 3
            visible.append(len(feature - face))
            embedded.append(len(jaw & face))
            tests += 1
        assert min(visible) == int(expected['minVisible']) >= (4 if row == 26 else 1)
        assert min(embedded) == int(measure['minChromatic']) >= 1
    print(f'{len(checks)} placements, 31 standing bodies in both orientations, '
          f'{tests} traveler projections, including both hurt poses, passed.')


if __name__ == '__main__':
    check()

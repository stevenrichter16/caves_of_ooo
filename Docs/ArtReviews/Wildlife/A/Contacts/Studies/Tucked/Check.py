"""Verify the two diagonal bites on 31 standing silhouettes and 8 traveler masks.

Run python3 -B Check.py /path/to/pilot [path/to/pounce.py] from this folder.
The default is the generator in the pilot checkout. Nothing is written.
"""
from pathlib import Path
from itertools import product
import csv
import importlib.util
import re
import sys
from PIL import Image, ImageOps

ROOT = Path(sys.argv[1]).resolve()
PROFILES = ROOT / 'Tools/Live16x24/Wildlife/Profiles'
SOURCE = Path(sys.argv[2]) if len(sys.argv) > 2 else PROFILES / 'pounce.py'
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


def check():
    assert __debug__, 'Use Python with assertions enabled.'
    render.pounce = load(SOURCE)
    sheet = render.follow_through()
    bodies = company()
    traveler = list(travelers())
    with Path(__file__).with_name('Contacts.csv').open() as f:
        rows = list(csv.DictReader(f))
    assert len(rows) == 16
    tests = 0
    for row in rows:
        dx = 1 if 'E' in row['direction'] else -1
        dy = 1 if 'S' in row['direction'] else -1
        k, r = int(row['cel']), int(row['row']) - 23
        image = sheet.crop((k * 32, r * 32, (k + 1) * 32, (r + 1) * 32))
        shape = shift(mask(ImageOps.mirror(image) if dx > 0 else image), 2 * dx, 5 * dy)
        company_pixels = set()
        for u, v in product((-1, 0, 1), repeat=2):
            if (u, v) not in ((0, 0), (dx, dy)):
                company_pixels.update(shift(bodies, 16 * u, 24 * v))
        assert not shape & company_pixels, (r, k, dx, dy)
        edges = sum(any((x+u, y+v) in company_pixels
                        for u,v in ((1,0),(-1,0),(0,1),(0,-1))) for x,y in shape)
        assert edges == int(row['occupied_edges'])
        def colors(rgb):
            points = {(x,y) for x,y in mask(image) if image.getpixel((x,y))[:3] == rgb}
            return shift(mirror(points,32) if dx > 0 else points,2*dx,5*dy)
        eye = colors((240,200,80) if r == 3 else (255,254,193))
        assert len(eye) == 1
        if r == 8:
            assert len(colors((242,137,118))) == int(k in (10,11))
        for label, target in zip(list(row)[-8:], traveler):
            face = shift(target, 8 + 16 * dx, 4 + 24 * dy)
            count = len(shape & face)
            assert not eye & face
            if r == 3:
                assert len(colors((255,240,194)) - face) >= 3
            else:
                assert not colors((242,137,118)) & face
                assert len(colors((255,206,65)) - face) == 1
            assert count == int(row[label]) and count >= 2, (r, k, label, count)
            tests += 1
    print(f'{len(rows)} poses, 31 bodies in both orientations, {tests} traveler placements passed.')


if __name__ == '__main__':
    check()

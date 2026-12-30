"""Recompute the first extension from the shipped PNGs and tables with Python 3 and Pillow."""
import csv
from collections import Counter
from functools import lru_cache
from pathlib import Path
from statistics import median
from math import cos, sin, floor, radians, sqrt
from PIL import Image

here = Path(__file__).resolve().parent
poses = {
    'rest': (0., 0., 0., 1., 1.),
    'recover': (.5, -.75, -4., 1.04, .91),
    'hunch': (.5, -1., -7., 1.10, .78),
    'heave': (1.25, -1.5, -17., 1.16, .58),
}

def need(ok, detail):
    if not ok:
        raise ValueError(detail)

def rows(path):
    with path.open(encoding='utf-8', newline='') as f:
        return list(csv.DictReader(f))

def key(r):
    return (r['route'], r['case'], int(r.get('sample', 18)))

def unpack(checks):
    clip = Image.open(here / 'Windows.png').convert('RGB')
    player = Image.open(here / 'Player.png').convert('RGBA')
    cels = Image.open(checks / 'Art' / 'Native.png').convert('RGBA')
    need((clip.size, player.size, cels.size) == ((660,1200), (32,24), (640,320)), 'PNG size')
    headings = {key(r)[:2]: r for f in ('Actions.csv', 'Repeats.csv') for r in rows(checks / f)}
    extension = {key(r): r for f in ('Submitted.csv', 'RepeatSamples.csv') for r in rows(checks / f) if r['phase'] == '0'}
    table = rows(here / 'Checks.csv')
    need(len(table) == len(extension) == 291 and len(headings) == 105, 'expected rows')
    need([key(r) for r in table] == list(extension), 'different recording order')
    return clip, tuple(player.getpixel((x,y)) for y in range(24) for x in range(32)), cels, headings, extension, table

def window(clip, i):
    x, y = (i % 15) * 44, (i // 15) * 60
    return clip.crop((x, y, x+44, y+60))

@lru_cache(None)
def warp(sprite, hurt, flip, kind, ox, oy, pivot=24):
    # Coordinates measured from the top left of the unrotated 16 x 24 cell.
    # Invert rotation, then scale. Sprites sample at pixel centers.
    _, _, theta, width, height = poses[kind]
    c, s = cos(radians(theta)), sin(radians(theta))
    pix = sprite
    result = []
    for y in range(-8,32):
        for x in range(-10,26):
            u, v = x+.5-8-ox, pivot-y-.5-oy
            i = floor((u*c+v*s)/width+8)
            j = floor(pivot-(-u*s+v*c)/height)
            if flip:
                i = 15-i
            if not (0 <= i < 16 and 0 <= j < 24):
                continue
            rgb = pix[i+16*int(hurt)+32*j]
            if rgb[3] >= 128:
                result.append((x,y,rgb[:3],hurt and (i,j) == (14,4)))
    return result

def traveler(player, h, r, old=False):
    x0, y0 = 22+8*int(h['dx'])-8, 30+12*int(h['dy'])-12
    kind = r['pose']
    ox, oy = float(r['offsetX']), float(r['offsetUp'])
    if old:
        kind = r['aim']
        ox, oy = poses[kind][:2]
        ox -= 1
    # The W11 to W15 study uses one traveler. Cache by pose, without a mutable image key.
    vals = warp(player, r['body']=='4', r['flip']=='1', kind, ox, oy, 12 if old else 24)
    body = {(x+x0,y+y0):rgb for x,y,rgb,_ in vals}
    core = {(x+x0,y+y0) for x,y,_,spark in vals if not spark}
    return body, core

def attacker(sheet, h, e):
    x0 = 22-8*int(h['dx'])-16+int(e['x'])
    y0 = 30-12*int(h['dy'])-16+int(e['yDown'])
    sx = int(e['cel'])*32
    sy = (int(e['row'])-13)*32
    pix = sheet.load()
    result = {}
    for j in range(32):
        for i in range(32):
            rgba = pix[sx+i,sy+j]
            if rgba[3] >= 128:
                result[x0+(31-i if e['flip']=='1' else i),y0+j] = rgba[:3]
    return result

def rim(points):
    return {(x+u,y+v) for x,y in points for u,v in ((1,0),(-1,0),(0,1),(0,-1))} - set(points)

def separation(a, b):
    if set(a).intersection(b):
        return (0,0)
    distances = [(abs(x-u),abs(y-v)) for x,y in a for u,v in b]
    return min(x+y for x,y in distances), min(max(x,y) for x,y in distances)

def correlation(pattern, screen, neighbors=True):
    # Remove a separate mean per color channel. Compare the centered RGB vectors jointly.
    pixels = screen.load()
    n = len(pattern)
    pts = list(pattern)
    values = list(pattern.values())
    sr, sg, sb = map(sum, zip(*values))
    norm1 = n*sum(r*r+g*g+b*b for r,g,b in values) - sr*sr-sg*sg-sb*sb
    def score(u,v):
        cross = nr = ng = nb = magnitude = 0
        for (x,y),(r,g,b) in zip(pts,values):
            a, c, d = pixels[x+u,y+v]
            cross += r*a+g*c+b*d
            nr += a
            ng += c
            nb += d
            magnitude += a*a+c*c+d*d
        norm2 = n*magnitude-nr*nr-ng*ng-nb*nb
        return (n*cross-sr*nr-sg*ng-sb*nb)/sqrt(norm1*norm2)
    best = score(0,0)
    if neighbors:
        need(all(score(dx,dy) < best for dy in (-1,0,1) for dx in (-1,0,1) if dx or dy), 'neighbor fit')
    return best

def run(checks):
    clip, player, cels, headings, extension, table = unpack(checks)
    first = Counter()
    nearest = 0
    earlier, current = [], []
    for i,r in enumerate(table):
        k = key(r)
        h, e = headings[k[:2]], extension[k]
        need(i == int(r['window']) and r['frame'] == e['frame'], k)
        need(r['pose'] == e['posture'].replace('still','rest'), k)
        need(r['aim'] == h['posture'].replace('still','rest'), k)
        im = window(clip,i)
        body,core = traveler(player,h,r)
        animal = attacker(cels,h,e)
        ink = len(body.keys() & animal.keys())
        edge = len(rim(animal) & core)
        need(ink == int(r['ink']) == int(e['templateOverlap']), k)
        need(len(animal) == int(e['pixels']) and len(core & animal.keys()) == int(r['exSpark']), k)
        need(edge == int(r['edge']), k)
        grid, box = separation(animal,body)
        need(grid == int(r['gridDistance']) == int(e['impactDistance']) and box == int(r['boxDistance']), k)
        now = correlation(body,im)
        need(abs(now-float(r['travelerRGB'])) <= .000006 and abs(correlation(animal,im)-float(r['actorRGB'])) <= .000006, k)
        for kind in poses:
            if kind == r['pose']:
                continue
            trial = traveler(player,h,dict(r,pose=kind))[0]
            need(correlation(trial,im,neighbors=False) < now, ('different bent pose', k, kind))
        nearest += 1
        if k[-1] == 18:
            need(ink == int(h['estimate']) and grid == int(h['distance']), k)
            first['repeat' if 'again' in k[0] else 'first',h['decision'],grid] += 1
            if h['decision'] == 'damage':
                legacy,_ = traveler(player,h,r,old=True)
                need(len(legacy.keys() & animal.keys()) == int(r['oldInk']), k)
                old = correlation(legacy,im,neighbors=False)
                need(abs(old-float(r['oldRGB'])) <= .000006, k)
                earlier.append(old)
                current.append(now)
    print(len(table), 'frames across', len(headings), 'attacks. Both positions beat their eight neighboring shifts.')
    print(nearest, 'predicted traveler poses beat the other three poses at the same position.')
    print('Onset counts by roll and grid distance', sorted(first.items()))
    print('Traveler median RGB correlation for first Hurt', round(median(earlier),4), 'to', round(median(current),4))

if __name__ == '__main__':
    run(here.parent)

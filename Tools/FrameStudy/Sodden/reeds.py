"""Compare repeated clumps in actual Reed Maze and Peat Cuts inventories."""
import csv
import sys
from collections import Counter
from pathlib import Path


def pattern(x, y):
    v = (x * 982451653 ^ y * 961748927) & 0xffffffff
    v = ((v ^ (v >> 16)) * 0x7feb352d) & 0xffffffff
    return (v ^ (v >> 15)) & 31


def drift(zone):
    v = 2166136261
    for ch in zone:
        v = ((v ^ ord(ch)) * 16777619) & 0xffffffff
    return v % 10


def current(x, y, shift):
    tip = pattern(x + shift, y) % 3
    return ((7*x + 19*y + shift + tip) // 5 + shift) % 10


def inventory(path):
    for file in sorted(path.glob('Overworld.*.tsv')):
        with file.open() as stream:
            if not stream.readline().startswith(('# ReedMaze ', '# PeatCuts ')):
                continue
            # Form zero retains its original foreground. Count only tagged plants.
            plants = {(int(row['x']), int(row['y'])): part.split(':')[1]
                      for row in csv.DictReader(stream, delimiter='\t')
                      if row['level'] == '0'
                      for part in row['actors'].split(',')
                      if part.startswith(('Reeds:1:', 'Reeds:2:'))}
        yield file.stem, plants


def census(path):
    pairs, before, after = Counter(), Counter(), Counter()
    sites = plants = 0
    groups = {
        'touching': [(1, 0), (0, 1), (1, 1), (-1, 1)],
        'two or three apart': [(2, 0), (0, 2), (3, 0), (0, 3)],
        'diagonal 2 by 1': [(2, 1), (-2, 1), (1, 2), (-1, 2)],
        'across by 4 to 8': [(i, 0) for i in range(4, 9)]
    }
    for zone, stand in inventory(path):
        sites += 1
        plants += len(stand)
        phase = drift(zone)
        for (x, y), form in stand.items():
            for label, offsets in groups.items():
                for dx, dy in offsets:
                    u, v = x + dx, y + dy
                    if stand.get((u, v)) != form:
                        continue
                    pairs[label] += 1
                    before[label] += pattern(x, y) % 10 == pattern(u, v) % 10
                    after[label] += current(x, y, phase) == current(u, v, phase)
    if not plants:
        raise ValueError(f'No tagged rushes in {path}')
    print(f'{path.name} — {sites} sites, {plants} tagged reeds')
    for label in groups:
        print(f'{label} — {pairs[label]} equal-form pairs, {before[label]} repeated before, {after[label]} after')
    if after['touching']:
        raise ValueError('Identical plumes side by side')


if __name__ == '__main__':
    if len(sys.argv) < 2:
        raise SystemExit('Supply one or more COO_INVENTORY folders.')
    for folder in sys.argv[1:]:
        census(Path(folder))

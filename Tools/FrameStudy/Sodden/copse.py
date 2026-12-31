"""Count identical silhouettes in populated stands. Supply two inventory directories."""
import csv
import itertools
import sys
from pathlib import Path


def staggered(x, y):
    # Compare within one address. Its additive shift and the coprime
    # permutation of the 12 slots preserve every equality.
    band = (y + 2) // 3
    return ((x + band) // 3 + 4 * band) % 12


def earlier(x, y):
    v = (y * 982451653 ^ 17 * 961748927) & 0xffffffff
    v = ((v ^ (v >> 16)) * 0x7feb352d) & 0xffffffff
    salt = (v ^ (v >> 15)) & 31
    return (x * (7 if y & 1 else 5) + 7 * y + salt) % 12


def inventory(path):
    for file in sorted(path.glob('Overworld.*.tsv')):
        with file.open() as stream:
            if not stream.readline().startswith('# DrownedCopse '):
                continue
            trees = [(int(row['x']), int(row['y']))
                     for row in csv.DictReader(stream, delimiter='\t')
                     if row['level'] == '0' and 'DeadTree:' in row['actors']]
        yield file.stem, trees


def report(path, selector):
    count = 0
    short, near = 0, 0
    stands = list(inventory(path))
    if not stands:
        raise ValueError(f'No populated stands in {path}')
    main = set()
    for zone, trees in stands:
        count += len(trees)
        if zone == 'Overworld.15.2.0':
            main = {selector(x, y) for x, y in trees if 14 <= x <= 37 and 12 <= y <= 20}
        for (x, y), (u, v) in itertools.combinations(trees, 2):
            if selector(x, y) != selector(u, v):
                continue
            square = ((x - u) * 16) ** 2 + ((y - v) * 24) ** 2
            short += square < 96 ** 2
            near += square < 160 ** 2
    print(path.name, selector.__name__, len(stands), count, short, near, len(main), sep='\t')


if __name__ == '__main__':
    if len(sys.argv) < 2:
        raise SystemExit('copse.py INVENTORY [INVENTORY ...]')
    print('inventory\tshape\tstands\ttrunks\tunder96px\tunder160px\t15.2_south')
    for folder in sys.argv[1:]:
        for choice in (earlier, staggered):
            report(Path(folder), choice)

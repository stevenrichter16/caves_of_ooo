"""Validate the paired, controlled player reproductions. See README.md for staging."""
import argparse
import re
from pathlib import Path

SCENES = ('north', 'ties', 'brined', 'rising', 'rush')


def check(condition, message):
    if not condition:
        raise ValueError(message)


def observations(folder):
    log = folder.with_name(folder.name + '-player.log').read_text(errors='replace')
    check('Initializing Metal device caps' in log and (folder/'done').exists(), f'Incomplete Metal take {folder}')
    check('Exception:' not in log and 'Shader error' not in log, f'Player error in {folder}')
    result = {}
    for name in SCENES:
        events = []
        for line in log.splitlines():
            if line.startswith('[Review] ' + name + ' '):
                _, _, frame, key, tick, cell, hp, numbers, *detail = line.split()
                if key in ('-', '_') and int(frame):
                    continue
                events.append((key, int(tick), cell, int(hp.split('=')[1]), int(numbers.split('=')[1]),
                               ' '.join(detail)))
        check(events and events[0][0] == '-', f'Missing opening of {name}')
        result[name] = events
    return result


def verify(folder, fixed):
    scene = observations(folder)
    fight = scene['north']
    check([e[0] for e in fight].count('a') == 1, 'Expected one melee action')
    before, hit = fight[-2:]
    check(hit[:4] == ('a', 4410, '56,9,Upper', 33) and before[3:5] == (40, 0), 'Changed fight')
    check(hit[4] == (2 if fixed else 0), 'Wrong number of damage receipts')

    deck = scene['ties']
    check([e[0] for e in deck] == list('-bfbf'), 'Missing strike or reference redraw')
    wear = []
    for e, hp in zip(deck, (8, 7, 7, 6, 6)):
        check(e[1:3] == (4310, '47,13,Ground'), 'A strike moved the traveler or changed the clock')
        tile = re.fullmatch(rf'hp={hp} tile=Peat Works (\d+)', e[-1])
        check(tile, f'Unexpected board at {e}')
        wear.append(tile[1])
    check(len(set(wear[::2])) == 3, 'Expected three distinct board frames')
    check(wear[1::2] == (wear[2::2] if fixed else wear[:4:2]), 'Wrong timing of wear')

    for name, tick, steps in [('brined', 6040, (10, 11)), ('rising', 11950, (11, 10))]:
        colors = []
        shift = scene[name]
        check([e[0] for e in shift] == list('-.f'), f'Wrong input in {name}')
        for e, step, when in zip(shift, (*steps, steps[1]), (tick, tick+10, tick+10)):
            check(e[1:3] == (when, '48,10,Ground'), f'Wrong mark in {name}')
            tint = re.fullmatch(rf'liquid=3 light={step} deck=RGBA\(([^)]+)\)', e[-1])
            check(tint, f'Wrong surface or light at {e}')
            colors.append(tint[1])
        check(colors[0] != colors[2] and colors[1] == colors[2 if fixed else 0],
              f'Unexpected upper tint at {tick}')

    reeds = scene['rush']
    check([e[0] for e in reeds] == list('-DU'), 'Expected both steps in the reeds')
    for e, row in zip(reeds, (13, 14, 13)):
        occupied = row == 14
        shade = 16 if fixed or not occupied else 0
        check(e[2] == f'24,{row},Ground' and e[-1] == f'shade={shade} covered={occupied} water=1',
              f'Wrong reed or shore at {e}')
    return {name: [e[:4] for e in take] for name, take in scene.items()}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('before', type=Path)
    parser.add_argument('after', type=Path)
    args = parser.parse_args()
    for f in ['seed.txt', 'marks.tsv', '../probe.sha1', *(name+'.tsv' for name in SCENES)]:
        check((args.before/f).read_bytes() == (args.after/f).read_bytes(), f'Different {f}')
    check(verify(args.before, False) == verify(args.after, True), 'Different gameplay')
    print('Five Metal scenes matched. Both receipts, two splits, dusk, dawn, and occupied reeds verified.')


if __name__ == '__main__':
    main()

#!/usr/bin/env python3
"""Prepare, check and cut the ten active melee skill comparisons."""
import argparse
from pathlib import Path

from review_short_blades import KEYS, audio, export, gameplay, triptych

# Class, label, frames after the command (including frame zero), weapons.
SKILLS = [
    ('LongBlades_EnGarde', 'En Garde', 58, 'LongSword LongSword Claymore'),
    ('LongBlades_FollowThrough', 'Follow Through', 56, 'LongSword LongSword Claymore'),
    ('ShortBlades_Disengage', 'Disengage', 43, 'Dagger Dagger GlassblownStiletto'),
    ('Axe_HookAndDrag', 'Hook and Drag', 62, 'Hatchet Hatchet Battleaxe'),
    ('Axe_RendArmor', 'Rend Armor', 62, 'Hatchet Battleaxe Hatchet'),
    ('Axe_Whirlwind', 'Whirlwind', 64, 'Battleaxe Hatchet Battleaxe'),
    ('Axe_Berserk', 'Berserk', 65, 'Hatchet Battleaxe BreacherCleaver'),
    ('Cudgel_Conk', 'Conk', 46, 'Mace Cudgel Warhammer'),
    ('Cudgel_Disarm', 'Disarm', 55, 'Cudgel Mace Warhammer'),
    ('Cudgel_ChargingStrike', 'Charging Strike', 57, 'Mace Warhammer Cudgel'),
]
STANCES = ('EnGarde', 'Berserk')
SELF = STANCES + ('Whirlwind',)
DIRECTIONS = {**KEYS, 'W': (-1, 0, 'LeftArrow')}


def shots():
    for view in range(3):
        for skill, _, frames, weapons in SKILLS:
            name = skill.split('_')[1]
            angle = ('E', 'N', 'W' if name in STANCES else 'NE')[view]
            dx, dy, key = DIRECTIONS[angle]
            distance = (3, 2, 3)[view] if name == 'ChargingStrike' else 1
            lethal = name == 'FollowThrough' and view == 0
            weapon = weapons.split()[view]
            setup = (f'Prep{skill}:{weapon}:SoddenPassageGuard:{dx*distance}:{dy*distance}:6:'
                     f'{1 if lethal else 80}/30 None/18')
            film = 'film None/20 Digit1/2 None/80' if name in SELF else f'film None/6 Digit1/2 None/12 {key}/2 None/80'
            steps = 3 if name == 'Disengage' else distance - 1 + int(lethal)
            yield setup, film, name, weapon, frames, key, lethal, (49 + dx*steps, 7 + dy*steps)


def plan():
    for line in Path(__file__).with_name('mace-session.txt').read_text().splitlines()[:2]:
        print(line)
    for setup, film, *_ in shots():
        print(setup)
        print(film)
    print('quit')


def verify(session, log, number, shot):
    setup, film, name, weapon, frames, key, lethal, end = shot
    take = session / f'take-{number}'

    def rows(key):
        return (take / (key + '.tsv')).read_text(encoding='utf-8-sig').splitlines()

    def section(n):
        return log.split(f'[Walk] Command {n}\n')[1].split('[Walk] Command ')[0]

    for n, command in ((number-2, setup), (number-1, film)):
        assert (session / f'run-{n}.txt').read_text().strip() == command, take
    command = 'AxeBerserk' if name == 'Berserk' else name
    assert f'Bound Command{command} ' in section(number-1), take
    if name not in STANCES + ('Disengage',):
        assert 'visible=True' in section(number-1), take
    assert rows('keys') == (['20 Digit1'] if name in SELF else ['6 Digit1', f'20 {key}']), take
    assert len(list(take.glob('*.png'))) == len(rows('time')) == 102, take
    assert all(abs(float(row.split()[-1]) - 1/60) < 1e-6 for row in rows('time')), take
    assert rows('swing') == [f'{20+i} {weapon}' for i in range(frames)], take
    moves = [row for row in rows('movement') if row.startswith('move ')]
    assert len(moves) == frames, take
    for i, row in enumerate(moves):
        rider = name in ('HookAndDrag', 'Conk')
        assert row.startswith(f'move {20+i} {name} {rider} {lethal} ') and row.endswith(str(end)), take
    rest = '(0.00, 0.00, 0.00)'
    assert (rest in moves[0]) == (end == (49, 7)) and rest in moves[-1], take
    count = {'FollowThrough': 1, 'HookAndDrag': 1, 'Whirlwind': 3, 'Conk': 1, 'ChargingStrike': 2}
    assert section(number).count('[Duel] damage 20 SoddenPassageGuard ') == count.get(name, 0), take
    assert ('lethal=True' in section(number)) == lethal, take
    audio(take)
    return take


def comparison(skill, takes, output):
    key, title, _, weapons = skill
    name = key.split('_')[1]
    # Source windows in the 1920x1080 Game view. Leave room for status words
    # and the outside guards. Keep the pixel grid sharp in the close views.
    width, height, xs, ys = 288, 408, (616, 584, 616), (178, 120, 120)
    directions = ('East', 'North', 'Northeast')
    if name in STANCES:
        xs, ys = (584,)*3, (268,)*3
        directions = ('East', 'North', 'West')
    elif name == 'Disengage':
        xs, ys = (584,)*3, (240,)*3
    elif name == 'FollowThrough':
        ys = (234, 172, 172)
    elif name == 'Disarm':
        ys = (236, 178, 178)
    elif name == 'Conk':
        ys = (292, 120, 120)
    elif name == 'RendArmor':
        width, height, xs, ys = 360, 510, (612, 548, 612), (162, 100, 100)
    elif name == 'ChargingStrike':
        width, height, xs, ys = 360, 510, (594, 548, 594), (118, 26, 26)
    elif name == 'Whirlwind':
        width, height, xs, ys = 480, 680, (488,)*3, (160, 212, 114)
        directions = ('West, north, east', 'North, southwest, southeast', 'Northwest, northeast, south')
    names = {'LongSword': 'Longsword', 'BreacherCleaver': 'Breacher cleaver',
             'GlassblownStiletto': 'Glassblown stiletto'}
    labels = [f'{d}   ·   {names.get(w, w)}' for d, w in zip(directions, weapons.split())]
    if name == 'FollowThrough':
        labels[0] += '   ·   Kill and step'
    origins = [(960-x, 540-y) for x, y in zip(xs, ys)]
    path = output / (name + '.mp4')
    triptych(title, takes, path, 360, 510, origins, labels, (width, height))
    return path


def join(paths, output, filename='Ten-Skills.mp4'):
    args, graph, pairs = [], [], []
    for i, path in enumerate(paths):
        args += ['-threads', '2', '-i', str(path)]
        # Each clip has 102 real-time frames and an 82-frame slow replay.
        # Remove the AAC padding so later hotbar presses keep their timing.
        graph.append(f'[{i}:a]apad=whole_len=212800,atrim=end_sample=212800[a{i}]')
        pairs.append(f'[{i}:v][a{i}]')
    graph.append(''.join(pairs) + f'concat=n={len(pairs)}:v=1:a=1[v][a]')
    export(args, graph, output / filename)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    actions = parser.add_subparsers(required=True, dest='action')
    actions.add_parser('plan')
    exporter = actions.add_parser('encode')
    for key in ('session', 'log', 'output'):
        exporter.add_argument(key, type=Path)
    params = parser.parse_args()
    if params.action == 'plan':
        plan()
    else:
        params.output.mkdir(parents=True, exist_ok=True)
        log = params.log.read_text(errors='replace')
        takes = [verify(params.session, log, 4 + 2*i, shot) for i, shot in enumerate(shots())]
        print(f'Validated all {len(takes)} hotbar takes', flush=True)
        clips = [comparison(skill, takes[i::len(SKILLS)], params.output) for i, skill in enumerate(SKILLS)]
        join(clips, params.output)
        gameplay(takes, params.output, 'Ten-Skills-Gameplay.mp4')

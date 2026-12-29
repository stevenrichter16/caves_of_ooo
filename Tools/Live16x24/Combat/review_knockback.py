#!/usr/bin/env python3
"""Record and check Slam and Ground Pound through the live hotbar."""
import argparse
from pathlib import Path

from review_short_blades import audio, gameplay, triptych
from review_weapon_skills import DIRECTIONS, join


# Name, weapon, direction, starting HP, visible actors (from, to) in skill order.
# In the wall takes the player moves one or two rows north during setup.
WALL = [('49,5', '49,4')]
WEST = [('50,6', '51,5'), ('50,8', '51,9')]
SHOTS = [
    ('Slam', 'Mace', 'E', 80, [('50,7', '53,7')]),
    ('GroundPound', 'Warhammer', 'E', 80, [('49,6', '49,5'), ('50,7', '51,7'), ('48,7', '47,7')]),
    ('Slam', 'Warhammer', 'N', 80, WALL),
    ('GroundPound', 'Cudgel', 'N', 80, [('49,4', '49,4'), ('50,5', '51,5'), ('48,5', '47,5')]),
    ('Slam', 'Cudgel', 'NE', 80, [('50,6', '51,5'), ('52,4', '52,4')]),
    ('GroundPound', 'Mace', 'W', 80, WEST + [('48,7', '47,7')]),
    ('Slam', 'Warhammer', 'N', 1, WALL),
    ('GroundPound', 'Mace', 'W', 1, WEST + [('48,7', '48,7')]),
]


def commands(shot):
    name, weapon, angle, hp, _ = shot
    dx, dy, key = DIRECTIONS[angle]
    setup = f'PrepCudgel_{name}:{weapon}:SoddenPassageGuard:{dx}:{dy}:6:{hp}/30 None/18'
    film = f'film None/6 Digit1/2 None/12 {key}/2 None/80' if name == 'Slam' else 'film None/20 Digit1/2 None/80'
    return setup, film


def plan():
    for line in Path(__file__).with_name('mace-session.txt').read_text().splitlines()[:2]:
        print(line)
    for shot in SHOTS:
        print(*commands(shot), sep='\n')
    print('quit')


def verify(session, log, number, shot):
    name, weapon, angle, hp, paths = shot
    take = session / f'take-{number}'
    slam = name == 'Slam'

    def rows(key):
        return (take / (key + '.tsv')).read_text(encoding='utf-8-sig').splitlines()

    def section(n):
        return log.split(f'[Walk] Command {n}\n')[1].split('[Walk] Command ')[0]

    for n, command in enumerate(commands(shot), number - 2):
        assert (session / f'run-{n}.txt').read_text().strip() == command, take
    assert f'Bound Command{name} ' in section(number-1) and f'hp={hp} visible=True' in section(number-1), take
    assert rows('keys') == (['6 Digit1', '20 ' + DIRECTIONS[angle][-1]] if slam else ['20 Digit1']), take
    assert len(list(take.glob('*.png'))) == len(rows('time')) == 102, take
    assert all(abs(float(row.split()[-1]) - 1/60) < 1e-6 for row in rows('time')), take
    frames = range(20, 87 if slam else 92)
    assert rows('swing') == [f'{i} {weapon}' for i in frames], take

    # A free throw stuns without dealing damage. A collision can also
    # damage a second guard. A dead Ground Pound victim stays in place.
    damaging = not slam or angle != 'E'
    assert section(number).count('[Duel] damage 20 SoddenPassageGuard ') == (len(paths) if damaging else 0), take
    assert section(number).count('lethal=True') == int(hp == 1), take
    expected = []
    for i, (start, end) in enumerate(paths):
        secondary = slam and i > 0
        collision = slam and damaging and not secondary
        stunned = not secondary and (slam or hp > 1 or start != end)
        expected.append(f'{start} {end} {secondary} {collision} {stunned} {damaging} False')
    pushes = [row for row in rows('movement') if row.startswith('push ')]
    assert pushes == [f'push {i} {row}' for i in frames for row in expected], take
    audio(take)
    return take


def encode(session, log, output):
    output.mkdir(parents=True, exist_ok=True)
    text = log.read_text(errors='replace')
    takes = [verify(session, text, 4 + i*2, shot) for i, shot in enumerate(SHOTS)]
    slam, pound = output / 'Slam.mp4', output / 'GroundPound.mp4'
    # Keep the weapon apex, impact, second guard and landing readouts in view.
    triptych('Slam', takes[:6:2], slam, 360, 540,
             [(356, 440), (472, 520), (380, 520)],
             ('Mace   ·   Three tiles', 'Warhammer   ·   Wall', 'Cudgel   ·   Second guard'), (480, 720))
    triptych('Ground Pound', takes[1:6:2], pound, 360, 540,
             [(520, 522), (520, 522), (520, 516)],
             ('Warhammer   ·   East', 'Cudgel   ·   North wall', 'Mace   ·   West'), (576, 864))
    join([slam, pound], output, 'Slam-GroundPound.mp4')
    gameplay(takes[:6], output, 'Slam-GroundPound-Gameplay.mp4')
    gameplay(takes[6:], output, 'Slam-GroundPound-Lethal.mp4')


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
        encode(params.session, params.log, params.output)

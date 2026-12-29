#!/usr/bin/env python3
"""Verify and compare three naturally selected takes of each fatal motion."""
import argparse
from pathlib import Path
import subprocess as sp
import tempfile

from review_deaths import (ELEMENTS, FRAMES, GUARD, PAIR_SAMPLES, REPLAY,
                           commands, mix, shot, soundtrack)
from review_melee import FF, title
from review_short_blades import export

# Death style, launch command, reader-facing title. Each triple comes
# from an uninterrupted sequence against the same type of guard.
STYLES = (
    ('Stab', 'Dagger', 'Dagger'),
    ('Impale', 'Spear', 'Spear'),
    ('Slash', 'LongSword', 'Longsword'),
    ('Chop', 'Hatchet', 'Hatchet'),
    ('Blow', 'Mace', 'Mace'),
    ('Crush', 'Warhammer', 'Warhammer'),
    ('Stagger', 'Unarmed', 'Unarmed'),
    ('Freeze', 'Cold', 'Freezing'),
    ('Burn', 'Heat', 'Burning'),
    ('Dissolve', 'Acid', 'Acid'),
    ('Shock', 'Electric', 'Electrocution'),
)


def plan():
    yield from Path(__file__).with_name('mace-session.txt').read_text().splitlines()[:2]
    for _, action, label in STYLES:
        for _ in range(3):
            yield from commands((action, GUARD, label))
    yield 'quit'


def verify_take(session, log, n, style, action, target=GUARD, frames=FRAMES):
    take = session / f'take-{n}'

    def section(index):
        return log.split(f'[Walk] Command {index}\n')[1].split('[Walk] Command ')[0]

    def rows(key):
        return (take / (key + '.tsv')).read_text(encoding='utf-8-sig').splitlines()

    prep, event = section(n-1), section(n)
    assert f'{target}=(50,7) hp=1 visible=True' in prep, take
    assert event.count(f'[Duel] damage 20 {target} 1 lethal=True') == 1, take
    assert event.count(f'[Death] 20 {target} at 50,7 ') == 1, take
    assert len(rows('time')) == len(list(take.glob('*.png'))) == frames, take
    assert all(abs(float(row.split()[-1]) - 1/60) < 1e-6 for row in rows('time')), take
    mix(take, frames)
    if action in ELEMENTS:
        assert f'[Element] 20 {action} on {target}' in event, take
        assert not rows('keys') and not rows('swing'), take
    else:
        assert rows('keys') == ['20 RightArrow'] and f'key={action}\n' in event, take
        swing = rows('swing')
        assert 20 <= len(swing) < 90, take
        assert swing == [f'{i+20} {action}' for i in range(len(swing))], take

    # Read the style and variation from the displayed texture on every
    # frame. The order of the three rehearsals does not dictate the result.
    falls = [r.split() for r in rows('movement') if r.startswith('fall ')]
    assert len(falls) >= 18 and all(len(r) == 5 for r in falls), take
    visible = [int(r[1]) for r in falls]
    assert visible[0] >= 20 and visible[-1] < frames-1, take
    assert visible == list(range(visible[0], visible[-1]+1)), take
    assert len({r[2] for r in falls}) >= 10, take
    assert {r[3] for r in falls} == {style}, (take, style, falls[0])
    variant = int(falls[0][4])
    assert variant in range(3) and all(int(r[4]) == variant for r in falls), take
    return variant, take


def verify(session, log):
    for i, command in enumerate(plan()):
        assert (session / f'run-{i}.txt').read_text().strip() == command, i
    for j, (style, action, label) in enumerate(STYLES):
        shots = [verify_take(session, log, 4 + 6*j + 2*k, style, action) for k in range(3)]
        assert {v for v, _ in shots} == {0, 1, 2}, (style, shots)
        ordered = [path for _, path in sorted(shots)]
        print(label, *(p.name for p in ordered), flush=True)
        yield ordered


# A representative frame offset after withdrawal or elemental damage.
# The video plays each group in sync even when the poses peak at different times.
MOMENTS = (
    (12, 10, 7), (9, 11, 9), (12, 15, 20), (7, 5, 5),
    (5, 8, 13), (5, 8, 11), (10, 19, 17), (32, 26, 36),
    (18, 22, 23), (28, 37, 32), (12, 10, 22),
)


def contact_sheet(groups, path):
    inputs, graph, panels, layout = [], [], [], []
    labels = [title('DEATHS', 22, 37, 22, '0x9bb4b6')]
    for col, roman in enumerate(('I', 'II', 'III')):
        labels.append(title(roman, f'{354+260*col}-text_w/2', 37, 24, '0xf8ce75'))
    for row, takes in enumerate(groups):
        labels.append(title(STYLES[row][2], 22, 184 + row * 228, 23))
        for col, take in enumerate(takes):
            movement = (take / 'movement.tsv').read_text(encoding='utf-8-sig').splitlines()
            start = int(next(r for r in movement if r.startswith('fall ')).split()[1])
            frame = start + MOMENTS[row][col]
            i = len(panels)
            inputs += ['-threads', '1', '-i', str(take / f'{frame:04d}.png')]
            graph.append(f'[{i}:v]vflip,crop=252:220:636:316[c{i}]')
            panels.append(f'[c{i}]')
            layout.append(f'{260*col}_{228*row}')
    graph.append(''.join(panels) + f'xstack=inputs={len(panels)}:layout=' + '|'.join(layout)
                 + ':fill=0x101e22,pad=1024:2596:228:74:0x101e22,' + ','.join(labels) + '[v]')
    sp.run(FF + inputs + ['-filter_complex_threads', '3', '-filter_complex', ';'.join(graph),
           '-map', '[v]', '-frames:v', '1', str(path)], check=True)


def render_group(index, takes, path):
    # At 1920×1080, each original art pixel covers four input pixels.
    # The 9:4 enlargement keeps integer steps for the arms and particles.
    inputs, graph = [], []
    for i, take in enumerate(takes):
        inputs += shot(take)
        graph.append(f'[{i}:v]vflip,crop=272:392:626:240,scale=612:882:flags=neighbor,setsar=1[c{i}]')
    inputs += mix(takes[0])
    labels = [title(STYLES[index][2], 28, 49, 42),
              title(f'{index+1:02d}   /   {len(STYLES)}', '960-text_w/2', 49, 25, '0x9bb4b6')]
    for i, letter in enumerate(('I', 'II', 'III')):
        labels.append(title(letter, f'{334+626*i}-text_w/2', 1030, 34, '0xf8ce75'))
    graph += [
        '[c0][c1][c2]xstack=inputs=3:layout=0_0|626_0|1252_0:fill=0x101e22,' +
        'pad=1920:1080:28:98:0x101e22,' + ','.join(labels) + ',split[rt][slow]',
        '[rt]' + title('Real time', '1892-text_w', 49, 30, '0xa4e4d1') + '[live]',
        f'[slow]trim=start_frame={REPLAY[0]}:end_frame={REPLAY[1]},setpts=2*(PTS-STARTPTS),fps=60,' +
        title('Half speed', '1892-text_w', 49, 30, '0xa4e4d1') + '[half]',
        '[live][half]concat=n=2:v=1:a=0[v]',
        '[3:a]' + soundtrack(PAIR_SAMPLES) + '[a]',
    ]
    export(inputs, graph, path)


def encode(groups, output, gameplay):
    output.mkdir(parents=True, exist_ok=True)
    contact_sheet(groups, output / 'Variations.png')
    comparison(groups, output / 'Variations.mp4', render_group, PAIR_SAMPLES)
    if gameplay:
        full_view(groups, output / 'Variations-Gameplay.mp4', FRAMES)


def comparison(groups, movie, render, samples):
    with tempfile.TemporaryDirectory() as tmp:
        inputs, graph, streams = [], [], []
        for j, takes in enumerate(groups):
            path = Path(tmp) / f'triple-{j}.mp4'
            render(j, takes, path)
            inputs += ['-threads', '2', '-i', str(path)]
            graph.append(f'[{j}:a]apad=whole_len={samples},atrim=end_sample={samples}[a{j}]')
            streams.append(f'[{j}:v][a{j}]')
        graph.append(''.join(streams) + f'concat=n={len(streams)}:v=1:a=1[v][a]')
        export(inputs, graph, movie)


def full_view(groups, movie, frames):
    inputs, graph, streams = [], [], []
    for j, take in enumerate(t for group in groups for t in group):
        inputs += shot(take) + mix(take, frames)
        graph.append(f'[{2*j}:v]vflip,setsar=1[v{j}]')
        graph.append(f'[{2*j+1}:a]' + soundtrack(frames * 800, frames) + f'[a{j}]')
        streams.append(f'[v{j}][a{j}]')
    graph.append(''.join(streams) + f'concat=n={len(streams)}:v=1:a=1[v][a]')
    export(inputs, graph, movie)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    actions = parser.add_subparsers(required=True, dest='action')
    actions.add_parser('plan')
    for command in ('verify', 'encode'):
        exporter = actions.add_parser(command)
        exporter.add_argument('session', type=Path)
        exporter.add_argument('log', type=Path)
    exporter.add_argument('output', type=Path)
    exporter.add_argument('--no-gameplay', action='store_true')
    params = parser.parse_args()
    if params.action == 'plan':
        print(*plan(), sep='\n')
    else:
        groups = list(verify(params.session, params.log.read_text(errors='replace')))
        if params.action == 'encode':
            encode(groups, params.output, not params.no_gameplay)

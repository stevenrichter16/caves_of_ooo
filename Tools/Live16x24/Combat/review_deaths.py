#!/usr/bin/env python3
"""Capture paired deaths and walking poses in the live 16×24 renderer."""
import argparse
from pathlib import Path
import re
import tempfile

from review_melee import title
from review_short_blades import export

GUARD = 'SoddenPassageGuard'
FRAMES = 156
SAMPLES = FRAMES * 800  # 48 kHz mix at 60 fps.
# Real time, then a silent half-speed pass through release and landing.
REPLAY = (16, 142)
PAIR_SAMPLES = SAMPLES + 1600 * (REPLAY[1] - REPLAY[0])

# Shot = title, left (action, subject, caption), right (ditto).
PAIRS = [
    ('Thrusts', ('Dagger', GUARD, 'Dagger'), ('Spear', GUARD, 'Spear')),
    ('Cuts', ('LongSword', GUARD, 'Longsword'), ('Hatchet', GUARD, 'Hatchet')),
    ('Blunt force', ('Mace', GUARD, 'Mace'), ('Warhammer', GUARD, 'Warhammer')),
    ('Temperature', ('Cold', GUARD, 'Frozen'), ('Heat', GUARD, 'Burning')),
    ('Corrosion and shock', ('Acid', GUARD, 'Acid'), ('Electric', GUARD, 'Electricity')),
    ('Creature silhouettes', ('Cold', 'MawToad', 'Maw toad   ·   Frozen'),
     ('Electric', 'Furrowstalker', 'Furrowstalker   ·   Electricity')),
    ('Walking', ('Gait', 100, 'Healthy'), ('Gait', 10, 'Badly wounded')),
]
ELEMENTS = {'Cold', 'Heat', 'Acid', 'Electric'}
SHOTS = [shot for _, left, right in PAIRS for shot in (left, right)]


def commands(shot):
    action, actor, _ = shot
    if action == 'Gait':
        return (f'PrepGait:{actor}/24 None/12', 'film None/20 ' + 'RightArrow/2 None/12 '*3 + 'RightArrow/2 None/92')
    weapon = 'Unarmed' if action in ELEMENTS else action
    prep = f'PrepFatal:{weapon}:{actor}:1:0:6:1/24 None/12'
    # Isolate one typed damage event on the real target. No artificial
    # animation, death or corpse events are emitted by this recorder.
    if action in ELEMENTS:
        return prep, f'film None/20 Element:{action}/136'
    return prep, 'film None/20 RightArrow/2 None/134'


def plan():
    yield from Path(__file__).with_name('mace-session.txt').read_text().splitlines()[:2]
    for shot in SHOTS:
        yield from commands(shot)
    yield 'quit'


def mix(take, frames=FRAMES):
    sound, = take.glob('mix-*.f32')
    rate = int(sound.stem.split('-')[1])
    assert abs(sound.stat().st_size / 8 / rate - frames/60) < .03, take
    return ['-f', 'f32le', '-ar', str(rate), '-ac', '2', '-i', str(sound)]


def verify(session, log):
    def event(index):
        return log.split(f'[Walk] Command {index}\n')[1].split('[Walk] Command ')[0]

    for i, command in enumerate(plan()):
        assert (session / f'run-{i}.txt').read_text().strip() == command, i
    for i, (action, actor, _) in enumerate(SHOTS):
        n = 4 + 2*i
        take = session / f'take-{n}'
        prep, record = event(n-1), event(n)

        def lines(key):
            return (take / (key + '.tsv')).read_text(encoding='utf-8-sig').splitlines()

        assert len(lines('time')) == len(list(take.glob('*.png'))) == FRAMES, take
        assert all(abs(float(line.split()[-1])-1/60) < 1e-6 for line in lines('time')), take
        mix(take)
        if action == 'Gait':
            match = re.search(r'\[Gait\] player hp=(\d+)/(\d+)', prep)
            assert match, take
            hp, maximum = map(int, match.groups())
            assert (hp == maximum if actor == 100 else 0 < hp <= maximum/4), take
            moves = [line.split() for line in lines('movement') if '\tPlayer\t' in line]
            assert [r[2:7] for r in moves] == [[str(x), '7', str(x+1), '7', 'False']
                                               for x in range(49, 53)], take
            bodies = [r.split() for r in lines('movement') if r.startswith('gait ')]
            assert len(bodies) == FRAMES, take
            wounded = [r for r in bodies if r[-1] == 'True']
            if actor == 100:
                assert not wounded, take
            else:
                # The damaged walk and the recovering idle use distinct poses.
                assert len({r[2] for r in wounded if 20 <= int(r[1]) < 80}) >= 2, take
                assert any(int(r[1]) >= 80 for r in wounded), take
            assert lines('keys') == [f'{f} RightArrow' for f in (20, 34, 48, 62)], take
            assert not lines('swing') and '[Death]' not in record, take
        else:
            assert f'{actor}=(50,7) hp=1 visible=True' in prep, take
            assert f'[Duel] damage 20 {actor} 1 lethal=True' in record, take
            assert record.count(f'[Death] 20 {actor} at 50,7 ') == 1, take
            visible = [int(r.split()[1]) for r in lines('movement') if r.startswith('fall ')]
            assert len(visible) >= 18 and visible[0] >= 20 and visible[-1] < FRAMES-1, take
            assert visible == list(range(visible[0], visible[-1]+1)), take
            if action in ELEMENTS:
                assert f'[Element] 20 {action} on {actor}' in record, take
                assert not lines('swing') and not lines('keys'), take
            else:
                assert lines('keys') == ['20 RightArrow'] and f'key={action}\n' in record, take
                swing = lines('swing')
                assert 25 <= len(swing) < 90, take
                assert swing == [f'{f+20} {action}' for f in range(len(swing))], take
        yield take


def shot(take):
    return ['-threads', '2', '-framerate', '60', '-i', str(take / '%04d.png')]


def soundtrack(whole, frames=FRAMES):
    # The recorder's mix runs for the real-time frames only.
    return (f'aresample=48000,atrim=end_sample={frames * 800},afade=t=in:d=0.016,'
            f'afade=t=out:st={frames/60 - .06:.5f}:d=0.06,apad=whole_len={whole}')


def render_pair(info, takes, path):
    label, left, right = info
    x = 544 if left[0] == 'Gait' else 582
    graph = [f'[{j}:v]vflip,crop=368:352:{x}:260,scale=920:880:flags=neighbor,setsar=1[c{j}]'
             for j in range(2)]
    # These windows retain the approach, damage number and final drop at 1920×1080.
    graph += [
        '[c0][c1]xstack=inputs=2:layout=0_0|936_0:fill=0x101e22,pad=1920:1080:32:100:0x101e22,' +
        title(label, 32, 50, 42) + ',' +
        title(left[-1], '492-text_w/2', 1030, 31, '0xf8ce75') + ',' +
        title(right[-1], '1428-text_w/2', 1030, 31, '0xf8ce75') + ',split[rt][slow]',
        '[rt]' + title('Real time', '1888-text_w', 50, 30, '0xa4e4d1') + '[live]',
        f'[slow]trim=start_frame={REPLAY[0]}:end_frame={REPLAY[1]},setpts=2*(PTS-STARTPTS),fps=60,' +
        title('Half speed', '1888-text_w', 50, 30, '0xa4e4d1') + '[half]',
        '[live][half]concat=n=2:v=1:a=0[v]',
        '[2:a]' + soundtrack(PAIR_SAMPLES) + '[a]',
    ]
    export(shot(takes[0]) + shot(takes[1]) + mix(takes[0]), graph, path)


def encode(session, log, output):
    takes = list(verify(session, log.read_text(errors='replace')))
    output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp:
        inputs, graph, streams = [], [], []
        for j, info in enumerate(PAIRS):
            path = Path(tmp) / f'pair-{j}.mp4'
            render_pair(info, takes[2*j:2*j+2], path)
            inputs += ['-threads', '2', '-i', str(path)]
            graph.append(f'[{j}:a]apad=whole_len={PAIR_SAMPLES},atrim=end_sample={PAIR_SAMPLES}[a{j}]')
            streams.append(f'[{j}:v][a{j}]')
        graph.append(''.join(streams) + f'concat=n={len(streams)}:v=1:a=1[v][a]')
        export(inputs, graph, output / 'Deaths.mp4')

    inputs, graph, streams = [], [], []
    for j, take in enumerate(takes):
        inputs += shot(take) + mix(take)
        graph.append(f'[{2*j}:v]vflip,setsar=1[v{j}]')
        graph.append(f'[{2*j+1}:a]' + soundtrack(SAMPLES) + f'[a{j}]')
        streams.append(f'[v{j}][a{j}]')
    graph.append(''.join(streams) + f'concat=n={len(streams)}:v=1:a=1[v][a]')
    export(inputs, graph, output / 'Gameplay.mp4')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    actions = parser.add_subparsers(required=True, dest='action')
    actions.add_parser('plan')
    exporter = actions.add_parser('encode')
    for key in ('session', 'log', 'output'):
        exporter.add_argument(key, type=Path)
    params = parser.parse_args()
    if params.action == 'plan':
        print(*plan(), sep='\n')
    else:
        encode(params.session, params.log, params.output)

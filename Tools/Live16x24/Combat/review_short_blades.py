#!/usr/bin/env python3
"""Prepare and verify real hotbar captures of blade abilities."""
from pathlib import Path
import argparse
import subprocess as sp
from review_melee import FF, title

SHORT_BLADES = [
    ('Shank', 'Dagger', 'E'), ('Flurry', 'Dagger', 'E'),
    ('Shank', 'Dagger', 'N'), ('Flurry', 'Dagger', 'N'),
    ('Shank', 'GlassblownStiletto', 'NE'), ('Flurry', 'GlassblownStiletto', 'NE'),
]
BACKSTAB_LUNGE = [
    ('Backstab', 'Dagger', 'E'), ('Lunge', 'LongSword', 'E'),
    ('Backstab', 'Dagger', 'N'), ('Lunge', 'LongSword', 'N'),
    ('Backstab', 'GlassblownStiletto', 'NE'), ('Lunge', 'Claymore', 'NE'),
]
KEYS = {'E': (1, 0, 'RightArrow'), 'N': (0, -1, 'UpArrow'), 'NE': (1, -1, 'Numpad9')}


def plan(shots):
    for line in Path(__file__).with_name('mace-session.txt').read_text().splitlines()[:2]:
        print(line)
    for name, weapon, angle in shots:
        x, y, key = KEYS[angle]
        if name == 'Lunge' and angle != 'NE':
            x, y = x * 2, y * 2
        if name == 'Backstab' and angle == 'E':
            name = 'BackstabFlank'
        print(f'Prep{name}:{weapon}:SoddenPassageGuard:{x}:{y}:6:80/18 None/14')
        print(f'film None/6 Digit1/2 None/12 {key}/2 None/80')
    print('quit')


def audio(take):
    mix, = take.glob('mix-*.f32')
    rate = int(mix.stem.split('-')[1])
    assert abs(mix.stat().st_size / 8 / rate - 102/60) < .03, take
    return ['-f', 'f32le', '-ar', str(rate), '-ac', '2', '-i', str(mix)]


def verify(folder, log, shot, number):
    name, weapon, angle = shot
    take = folder / f'take-{number}'

    def lines(key):
        return (take / (key + '.tsv')).read_text(encoding='utf-8-sig').splitlines()

    def section(n):
        return log.split(f'[Walk] Command {n}\n')[1].split('[Walk] Command ')[0]

    assert f'Bound Command{name} ' in section(number-1) and 'visible=True' in section(number-1), take
    assert lines('keys') == ['6 Digit1', '20 ' + KEYS[angle][-1]], take
    assert len(list(take.glob('*.png'))) == len(lines('time')) == 102, take
    assert all(abs(float(x.split()[-1]) - 1/60) < .000001 for x in lines('time')), take
    beats = [row.split() for row in lines('movement') if row.startswith('blade ')]
    frames = {'Shank': 51, 'Flurry': 60, 'Backstab': 57, 'Lunge': 53}[name]
    assert frames - 1 <= len(beats) <= frames, take
    assert lines('swing') == [f'{j+20} {weapon}' for j in range(len(beats))], take
    assert {int(b[2]) for b in beats} == set(range(3 if name == 'Flurry' else 1)), take
    landed = {int(b[2]) for b in beats if b[3] == 'True'}
    flank = name == 'Backstab' and angle == 'E'
    assert landed and len(landed) + int(flank) == section(number).count('[Duel] damage 20 SoddenPassageGuard '), take
    if name in ('Backstab', 'Lunge'):
        motion = [row.split(maxsplit=4) for row in lines('movement') if row.startswith('skill ')]
        assert len(motion) == len(beats) - 1, take
        assert all(m[2] == name and m[3] == str(flank) for m in motion), take
        assert len({m[4] for m in motion}) == 1, take
    assert 'lethal=True' not in section(number), take
    for index in landed:
        assert max(float(b[5]) for b in beats if int(b[2]) == index) > 1.5, take
    audio(take)
    return take


def encode(name, takes, output):
    width, height = 224, 306
    origins = [(334, 233), (358, 328), (334, 328)]
    labels = ('East   ·   Dagger', 'North   ·   Dagger', 'Northeast   ·   Glassblown stiletto')
    if name in ('Backstab', 'Lunge'):
        width, height = 256, 380
        origins = [(318, 322), (350, 348), (348, 348)]
    if name == 'Lunge':
        origins = [(324, 282), (350, 416), (348, 348)]
        labels = ('East   ·   Longsword', 'North   ·   Longsword', 'Northeast   ·   Claymore')
    triptych(name, takes, output / (name + '.mp4'), width, height, origins, labels)


def triptych(name, takes, path, width, height, origins, labels, crop=None):
    src_w, src_h = crop or (width, height)
    args, graph = [], []
    pitch = 2 * width + 12
    right = 3 * pitch + 4
    bottom = height * 2 + 152
    for i, folder in enumerate(takes):
        args += ['-threads', '2', '-framerate', '60', '-i', str(folder / '%04d.png')]
        # Center on the player and guard in the viewport above the hotbar.
        x, y = origins[i]
        graph.append(f'[{i}:v]vflip,crop={src_w}:{src_h}:iw/2-{x}:ih/2-{y},scale={width*2}:{height*2}:flags=neighbor,setsar=1[a{i}]')
    args += audio(takes[0])
    graph.append(f'[a0][a1][a2]xstack=inputs=3:layout=0_0|{pitch}_0|{2*pitch}_0:fill=0x101b20,' +
                 f'pad={right+24}:{bottom}:20:82:0x101b20,' + title(name, 23, 41, 34) + ',' +
                 ','.join(title(label, f'{20 + width + pitch*i}-text_w/2', bottom-35, 20, '0xf8ce75')
                          for i, label in enumerate(labels)) + ',split[rt][slow]')
    graph.append('[rt]' + title('Real time', f'{right}-text_w', 41, 22, '0xa4e4d1') + '[normal]')
    graph.append('[slow]trim=start_frame=12:end_frame=94,setpts=2*(PTS-STARTPTS),fps=60,' +
                 title('Half speed', f'{right}-text_w', 41, 22, '0xa4e4d1') + '[replay]')
    graph.append('[normal][replay]concat=n=2:v=1:a=0[v]')
    graph.append('[3:a]aresample=48000,atrim=end_sample=81600,afade=t=in:d=0.02,afade=t=out:st=1.55:d=0.12,apad=whole_len=212800[a]')
    export(args, graph, path)


def export(args, graph, path):
    sp.run(FF + args + ['-filter_complex_threads', '3', '-filter_complex', ';'.join(graph),
           '-map', '[v]', '-map', '[a]', '-c:v', 'libx264', '-crf', '13', '-preset', 'veryfast',
           '-threads', '4', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '160k', '-movflags', '+faststart',
           str(path)], check=True)


def gameplay(takes, output, filename):
    # Keep the hotbar, log and all floating numbers visible at game scale.
    args, graph, pairs = [], [], []
    for i, folder in enumerate(takes):
        args += ['-threads', '2', '-framerate', '60', '-i', str(folder / '%04d.png')] + audio(folder)
        graph.append(f'[{2*i}:v]vflip,pad=ceil(iw/2)*2:ceil(ih/2)*2,setsar=1[v{i}]')
        graph.append(f'[{2*i+1}:a]aresample=48000,apad=whole_len=81600,atrim=end_sample=81600,'
                     f'afade=t=in:d=0.012,afade=t=out:st=1.65:d=0.05[a{i}]')
        pairs.append(f'[v{i}][a{i}]')
    graph.append(''.join(pairs) + f'concat=n={len(pairs)}:v=1:a=1[v][a]')
    export(args, graph, output / filename)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    actions = parser.add_subparsers(required=True, dest='action')
    planner = actions.add_parser('plan')
    exporter = actions.add_parser('encode')
    for key in ('session', 'log', 'output'):
        exporter.add_argument(key, type=Path)
    exporter.add_argument('--first', type=int, default=4, help='Number of first filmed take')
    for command in (planner, exporter):
        command.add_argument('--backstab-lunge', action='store_true', help='Use Backstab and Lunge')
    params = parser.parse_args()
    shots = BACKSTAB_LUNGE if params.backstab_lunge else SHORT_BLADES
    if params.action == 'plan':
        plan(shots)
    else:
        params.output.mkdir(parents=True, exist_ok=True)
        log = params.log.read_text(errors='replace')
        takes = [verify(params.session, log, shot, params.first + 2*i) for i, shot in enumerate(shots)]
        for start, shot in enumerate(shots[:2]):
            encode(shot[0], takes[start::2], params.output)
        gameplay(takes, params.output, 'Backstab-Lunge-Gameplay.mp4' if params.backstab_lunge else 'Gameplay.mp4')

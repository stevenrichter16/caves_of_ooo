#!/usr/bin/env python3
"""Stage and verify three live severances per location, then compare their motion."""
import argparse
from pathlib import Path
import subprocess as sp
import tempfile

from review_melee import FF, join, title

GUARD = 'SoddenPassageGuard'
# A fresh editor starts at variation one for each part. Alternate sides
# where the anatomy provides two independently targetable parts.
TARGETS = [
    ('Arm', GUARD, 31, (1, 2, 1)),
    ('Hand', GUARD, 31, (2, 1, 2)),
    ('Feet', GUARD, 31, (0, 0, 0)),
    ('Wing', 'Tatterjay', 30, (17, 18, 17)),
    ('Tail', 'Furrowstalker', 32, (0, 0, 0)),
    ('Tendril', 'ChoirTendril', 33, (0, 0, 0)),
    ('Head', GUARD, 27, (0, 0, 0)),
]
CAPTIONS = {
    'Head': ('Cheek-first roll', 'Hanging tear', 'High tumble'),
    'Arm': ('Elbow snap', 'Slow tear', 'Cartwheel'),
    'Hand': ('Last grasp', 'Palm slide', 'Spinning twitch'),
    'Feet': ('Low bounce', 'Split tumble', 'Long skid'),
    'Tail': ('Whiplash', 'Tight curl', 'High flick'),
    'Wing': ('Folding glide', 'Pinwheel', 'Final flutter'),
    'Tendril': ('Lash', 'Airborne coil', 'Dragging spasm'),
}


def sequence():
    for variation in range(3):
        for part, foe, hp, sides in TARGETS:
            yield part, foe, hp, sides[variation]


def plan():
    for line in Path(__file__).with_name('mace-session.txt').read_text().splitlines()[:2]:
        print(line)
    for part, foe, hp, side in sequence():
        print(f'PrepLongSword:{foe}:1:0:6:{hp}:{part}:{side}:sever/18 None/14')
        print('closeup None/20 RightArrow/2 None/78')
    print('quit')


def verify(session, log):
    takes = {part: [] for part in CAPTIONS}
    for i, (part, foe, _, side) in enumerate(sequence()):
        n = 4 + 2*i
        take = session / f'take-{n}'

        def lines(name):
            return (take / (name + '.tsv')).read_text(encoding='utf-8-sig').splitlines()

        event = log.split(f'[Walk] Command {n}\n')[1].split('[Walk] Command ')[0]
        setup = log.split(f'[Walk] Command {n-1}\n')[1].split('[Walk] Command ')[0]
        assert 'visible=True' in setup and 'key=LongSword\n' in event, take
        assert f'[Duel] damage 20 {foe} ' in event, take
        assert event.count('[Duel] severed ') == 1 and f'[Duel] severed 20 {foe} {part} {side}\n' in event, take
        assert lines('keys') == ['20 RightArrow'] and len(list(take.glob('*.png'))) == 100, take
        clock = lines('time')
        assert len(clock) == 100 and all(abs(float(x.split()[-1])-1/60) < 1e-6 for x in clock), take
        assert lines('swing') == [f'{i} LongSword' for i in range(20, 63)], take
        assert (take / 'mix-48000.f32').stat().st_size >= 630000, take
        takes[part].append(take)
    return takes


def render(part, takes, folder):
    inputs, graph = [], []
    left = 190 if part == 'Feet' else 180  # Allow room for the second boot on the long slide.
    for j, take in enumerate(takes):
        inputs += ['-threads', '2', '-framerate', '60', '-i', str(take / '%04d.png')]
        graph.append(f'[{j}:v]vflip,crop=256:208:{left}:172,scale=768:624:flags=neighbor,setsar=1[p{j}]')
    inputs += ['-f', 'f32le', '-ar', '48000', '-ac', '2', '-i', str(takes[0] / 'mix-48000.f32')]
    labels = [title(part, 32, 62, 54)]
    for i, label in enumerate(CAPTIONS[part]):
        labels.append(title(f'{i+1}    /    {label}', f'{416+784*i}-text_w/2', 812, 40, '0xf8ce75'))
    graph += [
        '[p0][p1][p2]xstack=inputs=3:layout=0_0|784_0|1568_0:fill=0x101e22,' +
        'pad=2400:876:32:126:0x101e22,' + ','.join(labels) + ',split[rt][slow]',
        '[rt]' + title('Real time', '2368-text_w', 62, 42, '0xa4e4d1') + '[live]',
        '[slow]trim=start_frame=35:end_frame=95,setpts=2*(PTS-STARTPTS),fps=60,' +
        title('Half speed', '2368-text_w', 62, 42, '0xa4e4d1') + '[replay]',
        '[live][replay]concat=n=2:v=1:a=0[v]',
        '[3:a]atrim=end_sample=80000,afade=t=in:d=0.02,afade=t=out:st=1.59:d=0.07,apad=whole_len=176000[a]',
    ]
    clip = folder / (part + '.mp4')
    sp.run(FF + inputs + ['-filter_complex_threads', '3', '-filter_complex', ';'.join(graph),
           '-map', '[v]', '-map', '[a]', '-c:v', 'libx264', '-threads', '4', '-preset', 'veryfast',
           '-crf', '14', '-pix_fmt', 'yuv420p', '-b:a', '160k', '-c:a', 'aac', str(clip)], check=True)
    return clip


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest='command', required=True)
    commands.add_parser('plan')
    encoder = commands.add_parser('encode')
    for key in ('session', 'log', 'output'):
        encoder.add_argument(key, type=Path)
    args = parser.parse_args()
    if args.command == 'plan':
        plan()
    else:
        takes = verify(args.session, args.log.read_text())
        args.output.mkdir(exist_ok=True, parents=True)
        with tempfile.TemporaryDirectory() as tmp:
            join([render(part, shots, Path(tmp)) for part, shots in takes.items()],
                 args.output / 'Dismemberment.mp4')

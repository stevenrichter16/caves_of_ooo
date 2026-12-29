#!/usr/bin/env python3
"""Print the keyboard session, or check and encode its paired 60 Hz takes."""
from pathlib import Path
import argparse
import re
import subprocess as sp
import tempfile

GROUPS = {
    'Knives': 'EchoKnife ChoirSpine GlassblownStiletto TemporalShard',
    'Heavy': 'Greatsword Claymore Battleaxe BreacherCleaver Warhammer ThunderHammer CounterweightMaul DissolutionMaul',
    'Reach': 'FirstRootGlaive Cudgel OldWorldPipe CurationSaltRake Unarmed',
    'Swords': ('ShortSword LongSword FrozenCutlassPerch LoanerLongsword TemperedLongSword FlamingSword '
               'IceSword Sporeblade PalimpsestBlade SeveranceEdge ForgedWeapon'),
    'Variants': 'LoanerDagger AcidicDagger VenomDagger LoanerSpear EmberSpear CryoLance',
    'Approved': 'Hatchet Dagger Spear Mace',
}
WEAPONS = ' '.join(GROUPS.values()).split()
FONT = '/System/Library/Fonts/Supplemental/Verdana Bold.ttf'
FF = ['ffmpeg', '-nostdin', '-v', 'error', '-y']


# One example per stroke, including all four knives and both
# hammer grips. The layout places each defender in its compass direction.
STROKES = (GROUPS['Knives'] + ' ShortSword LongSword FrozenCutlassPerch ' +
           GROUPS['Reach'] + ' Greatsword Battleaxe BreacherCleaver Warhammer CounterweightMaul ThunderHammer').split()
DIRECTIONS = [
    (-1, -1, 'Numpad7'), (0, -1, 'UpArrow'), (1, -1, 'Numpad9'),
    (-1, 0, 'LeftArrow'), (1, 0, 'RightArrow'),
    (-1, 1, 'Numpad1'), (0, 1, 'DownArrow'), (1, 1, 'Numpad3'),
]


def plan(compass):
    for line in Path(__file__).with_name('mace-session.txt').read_text().splitlines()[:2]:
        print(line)
    directions = DIRECTIONS if compass else [DIRECTIONS[4], DIRECTIONS[1]]
    for weapon in (STROKES if compass else WEAPONS):
        for dx, dy, key in directions:
            print(f'Prep{weapon}:SoddenPassageGuard:{dx}:{dy}:6:80/18 None/14')
            print(f'closeup None/20 {key}/2 None/68')
    print('quit')


def verify(session, log, number, weapon, key):
    take = session / f'take-{number}'

    def lines(name):
        return (take / (name + '.tsv')).read_text(encoding='utf-8-sig').splitlines()

    event = log.split(f'[Walk] Command {number}\n')[1].split('[Walk] Command ')[0]
    assert f'key={weapon}\n' in event and '[Duel] damage 20 SoddenPassageGuard ' in event, (weapon, number)
    assert 'lethal=True' not in event and 'visible=True' in log.split(f'[Walk] Command {number-1}\n')[1].split('[Walk] Command ')[0]
    assert lines('keys') == ['20 ' + key] and len(list(take.glob('*.png'))) == 90, take
    assert len(lines('time')) == 90 and all(abs(float(x.split()[-1])-1/60) < 1e-6 for x in lines('time'))
    swings = lines('swing')
    assert swings == [f'{i+20} {weapon}' for i in range(len(swings))] and 25 <= len(swings) < 58, take
    assert (take / 'mix-48000.f32').stat().st_size > 500000, take
    return take, int(swings[-1].split()[0])


def title(text, x, y, size, color='0xfaf3e0', when=''):
    label = f"drawtext=fontfile={FONT}:text='{text}':x={x}:y={y}-text_h/2:fontsize={size}:fontcolor={color}"
    return label + (f":enable='{when}'" if when else '')


def render(weapon, session, log, folder, replay=True):
    n = 4 + WEAPONS.index(weapon) * 4
    east, end = verify(session, log, n, weapon, 'RightArrow')
    north, other_end = verify(session, log, n+2, weapon, 'UpArrow')
    assert end == other_end, weapon
    inputs, graph = [], []
    for j, take in enumerate((east, north)):
        inputs += ['-threads', '3', '-framerate', '60', '-i', str(take / '%04d.png')]
        x, y = (110, 157) if not j else (86, 94)
        graph.append(f'[{j}:v]vflip,crop=308:288:{x}:{y},scale=616:576:flags=neighbor,setsar=1[p{j}]')
    inputs += ['-f', 'f32le', '-ar', '48000', '-ac', '2', '-i', str(east / 'mix-48000.f32')]
    # Keep the input at frame 20. Repeat only the swing at half speed.
    length = (end + 6 - 16) * 2
    label = re.sub(r'(?<!^)([A-Z])', r' \1', weapon)
    pair = ('[p0][p1]xstack=inputs=2:layout=0_0|632_0:fill=0x101e22,pad=1280:720:16:72:0x101e22,' +
            ','.join([title(label, 22, 36, 31), title('East', '324-text_w/2', 682, 24, '0xf8ce75'),
                      title('North', '956-text_w/2', 682, 24, '0xf8ce75')]))
    live = title('Real time', '1258-text_w', 36, 23, '0xa4e4d1')
    if replay:
        graph += [pair + ',split[rt][slow]', '[rt]' + live + '[live]',
                  f'[slow]trim=start_frame=16:end_frame={end+6},setpts=2*(PTS-STARTPTS),fps=60,' +
                  title('Half speed', '1258-text_w', 36, 23, '0xa4e4d1') + '[replay]',
                  '[live][replay]concat=n=2:v=1:a=0[v]']
    else:
        graph.append(pair + ',' + live + '[v]')
        length = 0
    graph.append(f'[2:a]atrim=end_sample=72000,afade=t=in:d=0.02,afade=t=out:st=1.42:d=0.07,apad=whole_len={(90+length)*800}[a]')
    clip = folder / (weapon + '.mp4')
    sp.run(FF + inputs + ['-filter_complex_threads', '3', '-filter_complex', ';'.join(graph),
           '-map', '[v]', '-map', '[a]', '-c:v', 'libx264', '-crf', '14', '-preset', 'veryfast', '-threads', '4',
           '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '160k', str(clip)], check=True)
    return clip


def compass_clip(weapon, takes, folder):
    inputs, graph, layout = [], [], []
    assert len(takes) == 8 and len({end for _, end in takes}) == 1, weapon
    for j, ((dx, dy, _), (take, _)) in enumerate(zip(DIRECTIONS, takes)):
        inputs += ['-threads', '1', '-framerate', '60', '-i', str(take / '%04d.png')]
        left = 240 + dx * 24 - 146
        top = {-1: 228, 0: 294, 1: 340}[dy] - 146
        label = ('N' if dy < 0 else 'S' if dy else '') + ('W' if dx < 0 else 'E' if dx else '')
        graph.append(f'[{j}:v]vflip,crop=292:292:{left}:{top},scale=584:584:flags=neighbor,setsar=1,' +
                     title(label, 13, 22, 21) + f'[v{j}]')
        layout.append(f'{8+592*(dx+1)}_{8+592*(dy+1)}')
    inputs += ['-f', 'f32le', '-ar', '48000', '-ac', '2', '-i', str(takes[4][0] / 'mix-48000.f32')]
    labels = [title(f'MELEE    /    {STROKES.index(weapon)+1:02d}', '(w-text_w)/2', 737, 28, '0xf8ce75'),
              title('Real time', '(w-text_w)/2', 1053, 29, '0xa4e4d1')]
    words = re.findall('[A-Z][a-z]*', weapon)
    for index, word in enumerate(words):
        labels.append(title(word, '(w-text_w)/2', 892 + 66 * (index - (len(words)-1)/2), 52))
    graph.append(''.join(f'[v{j}]' for j in range(8)) + 'xstack=inputs=8:layout=' + '|'.join(layout) +
                 ':fill=0x101e22,pad=1784:1784:0:0:0x101e22,' + ','.join(labels) + '[v]')
    graph.append('[8:a]apad,atrim=end_sample=72000,afade=t=in:d=0.028,afade=t=out:st=1.43:d=0.065[a]')
    clip = folder / (weapon + '.mp4')
    sp.run(FF + inputs + ['-filter_complex_threads', '3', '-filter_complex', ';'.join(graph),
           '-map', '[v]', '-map', '[a]', '-c:v', 'libx264', '-crf', '16', '-preset', 'veryfast', '-threads', '4',
           '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '160k', str(clip)], check=True)
    return clip


def join(clips, movie):
    listing = clips[0].parent / 'clips.txt'
    listing.write_text(''.join(f"file '{p.name}'\n" for p in clips))
    sp.run(FF + ['-f', 'concat', '-safe', '0', '-i', str(listing), '-c', 'copy',
                 '-movflags', '+faststart', str(movie)], check=True)
    sp.run(FF + ['-xerror', '-i', str(movie), '-f', 'null', '-'], check=True)
    print(movie, flush=True)


def encode(session, log, output, groups, compass=False, overview=False):
    output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp:
        folder = Path(tmp)
        if overview:
            order = ['Swords', 'Knives', 'Heavy', 'Reach', 'Variants']
            clips = [render(w, session, log, folder, replay=False) for g in order for w in GROUPS[g].split()]
            join(clips, output / 'Full-Speed.mp4')
        elif compass:
            clips = []
            for index, weapon in enumerate(STROKES):
                takes = [verify(session, log, 4 + 16 * index + 2 * j, weapon, key)
                         for j, (_, _, key) in enumerate(DIRECTIONS)]
                clips.append(compass_clip(weapon, takes, folder))
            join(clips, output / 'Directions.mp4')
        else:
            for group in groups:
                clips = [render(w, session, log, folder) for w in GROUPS[group].split()]
                join(clips, output / (group + '.mp4'))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest='mode', required=True)
    commands.add_parser('plan').add_argument('--compass', action='store_true')
    video = commands.add_parser('encode')
    video.add_argument('session', type=Path)
    video.add_argument('log', type=Path)
    video.add_argument('output', type=Path)
    choice = video.add_mutually_exclusive_group()
    choice.add_argument('--group', choices=GROUPS, action='append')
    choice.add_argument('--compass', action='store_true')
    choice.add_argument('--overview', action='store_true', help='Use paired takes without replays for the review reel')
    args = parser.parse_args()
    if args.mode == 'plan':
        plan(args.compass)
    else:
        encode(args.session, args.log.read_text(errors='replace'), args.output, args.group or GROUPS, args.compass, args.overview)

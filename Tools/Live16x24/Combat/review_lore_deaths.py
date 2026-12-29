#!/usr/bin/env python3
"""Compare live lore deaths in groups of three, ordered by the renderer’s choices."""
import argparse
from pathlib import Path
import subprocess as sp
import tempfile

from review_death_variations import comparison, full_view, verify_take
from review_deaths import GUARD, mix, shot, soundtrack
from review_melee import FF, title
from review_short_blades import export

FRAMES = 228
REPLAY = (16, 160)
SAMPLES = FRAMES * 800 + (REPLAY[1] - REPLAY[0]) * 1600
# The sheet shows each motion near its peak. The movie keeps all strikes synchronized.
STYLES = (
    ('LastKnot', GUARD, 'The last knot', ('The tree', 'Drawn apart', 'The coil'), (81, 84, 103)),
    ('BloomWarden', 'BloomedWarden', 'Bloomed warden',
     ('The last step', 'Suspended', 'The parasol'), (107, 92, 108)),
    ('BloomHound', 'BloomedHound', 'Bloomed hound',
     ('Split spine', 'Raking wave', 'The cradle'), (109, 85, 109)),
)


BESTIARY = (
    ('Shale', 'MarlbackScrabbler', 'Marlback Scrabbler',
     ('The last wall', 'Shale slide', 'Fault line'), (72, 80, 91)),
    ('Spines', 'PrickleBrowGecko', 'Sima Pricklebrow',
     ('Alarm call', 'Pinned', 'Shed tail'), (81, 92, 87)),
    ('SeedFlight', 'SimaSteward', 'Sima-Steward',
     ('The last seed', 'Scatter', 'Fading clicks'), (86, 78, 81)),
    ('LanternDust', 'GroveLanternMoth', 'Grove Lantern Moth',
     ('Candle', 'Pinwheel', 'Falling leaves'), (74, 75, 83)),
    ('GlassHeart', 'GlasspaneFrog', 'Glasspane Frog',
     ('Last beat', 'Reflex leap', 'Resin veil'), (76, 85, 92)),
    ('GreatMaw', 'MawToad', 'Maw-Toad',
     ('Swallow', 'Stolen lights', 'Tongue lash'), (83, 92, 70)),
    ('Constrict', 'CanopyStrangler', 'Canopy Strangler',
     ('Lost grip', 'Death grip', 'Unspooled'), (84, 94, 85)),
    ('Masonry', 'StoneGolem', 'Stone Golem',
     ('Remembered wall', 'Stone fist', 'Quartz seam'), (91, 77, 82)),
    ('Burrow', 'DuneLurker', 'Dune Lurker',
     ('Undertow', 'Last ambush', 'Windward'), (82, 86, 87)),
    ('WardIron', 'VaultSentinel', 'Vault Sentinel',
     ('Seal the door', 'Short circuit', 'Broken lock'), (90, 89, 86)),
)


# Separate demonstration. Pin the same heartbeat on three different bodies.
TRANSFER = ('GlassHeart', ('GlasspaneFrog', GUARD, 'MawToad'), 'Last beat   ·   One movement, three bodies',
            ('Glasspane Frog', 'Passage Guard', 'Maw-Toad'), ())


def plan(styles=STYLES):
    prep = 'PrepBestiary' if styles is BESTIARY else 'PrepLore'
    yield from Path(__file__).with_name('mace-session.txt').read_text().splitlines()[:2]
    for _, actor, *_ in styles:
        for _ in range(3):
            yield f'{prep}:LongSword:{actor}:1:0:6:1/24 None/12'
            yield f'film None/20 RightArrow/2 None/{FRAMES-22}'
    if styles is BESTIARY:
        for actor in TRANSFER[1]:
            yield f'{prep}:LongSword:{actor}:1:0:6:1:{TRANSFER[0]}:1/24 None/12'
            yield f'film None/20 RightArrow/2 None/{FRAMES-22}'
    yield 'quit'


def verify(session, log, styles=STYLES):
    for i, command in enumerate(plan(styles)):
        assert (session / f'run-{i}.txt').read_text().strip() == command, i
    for j, (style, actor, label, *_) in enumerate(styles):
        variants = {}
        for n in range(4 + 6*j, 10 + 6*j, 2):
            v, take = verify_take(session, log, n, style, 'LongSword', actor, FRAMES)
            event = log.split(f'[Walk] Command {n}\n')[1].split('[Walk] Command ')[0]
            if style in ('BloomWarden', 'BloomHound'):
                assert event.count(f'[Combat] {label.lower()} opens.') == 1, take
            movement = (take / 'movement.tsv').read_text(encoding='utf-8-sig').splitlines()
            assert [int(r.split()[1]) for r in movement if r.startswith('fall ')] == list(range(51, 151)), take
            assert v not in variants, (style, v, take)
            variants[v] = take
        ordered = [variants[i] for i in range(3)]
        print(label, *(p.name for p in ordered), flush=True)
        yield ordered


def verify_transfer(session, log):
    for i, actor in enumerate(TRANSFER[1]):
        n = 4 + 6*len(BESTIARY) + 2*i
        v, take = verify_take(session, log, n, TRANSFER[0], 'LongSword', actor, FRAMES)
        assert v == 0, take
        yield take


def contact_sheet(groups, path, styles=STYLES):
    inputs, graph, labels, layout = [], [], [], []
    for row, takes in enumerate(groups):
        _, _, label, names, moments = styles[row]
        labels.append(title(label, 28, 42 + row*536, 33))
        for col, take in enumerate(takes):
            i = len(layout)
            inputs += ['-threads', '1', '-i', str(take / f'{moments[col]:04d}.png')]
            graph.append(f'[{i}:v]vflip,crop=240:202:650:316,scale=480:404:flags=neighbor[c{i}]')
            layout.append(f'{494*col}_{536*row}')
            labels.append(title(names[col], f'{268+494*col}-text_w/2', 510+536*row, 26, '0xf8ce75'))
    graph.append(''.join(f'[c{i}]' for i in range(len(layout))) + f'xstack=inputs={len(layout)}:layout=' + '|'.join(layout)
                 + f':fill=0x101e22,pad=1524:{536*len(groups)+16}:28:80:0x101e22,' + ','.join(labels) + '[v]')
    sp.run(FF + inputs + ['-filter_complex_threads', '3', '-filter_complex', ';'.join(graph),
           '-map', '[v]', '-frames:v', '1', str(path)], check=True)


def render_group(index, takes, path, styles=STYLES):
    inputs, graph = [], []
    _, _, label, names, _ = styles[index]
    labels = [title(label, 28, 86, 46)]
    for i, take in enumerate(takes):
        inputs += shot(take)
        graph.append(f'[{i}:v]vflip,crop=272:328:628:272,scale=612:738:flags=neighbor,setsar=1[c{i}]')
        labels.append(title(names[i], f'{334+626*i}-text_w/2', 986, 35, '0xf8ce75'))
    graph += [
        '[c0][c1][c2]xstack=inputs=3:layout=0_0|626_0|1252_0:fill=0x101e22,' +
        'pad=1920:1080:28:164:0x101e22,' + ','.join(labels) + ',split[rt][slow]',
        '[rt]' + title('Real time', '1892-text_w', 86, 30, '0xa4e4d1') + '[live]',
        f'[slow]trim=start_frame={REPLAY[0]}:end_frame={REPLAY[1]},setpts=2*(PTS-STARTPTS),fps=60,' +
        title('Half speed', '1892-text_w', 86, 30, '0xa4e4d1') + '[half]',
        '[live][half]concat=n=2:v=1:a=0[v]',
        '[3:a]' + soundtrack(SAMPLES, FRAMES) + '[a]',
    ]
    export(inputs + mix(takes[0], FRAMES), graph, path)


def add_chapters(path, group_frames):
    # Preserve the gameplay frames and their original mix. The comparison
    # and the full-view reel have different lengths for the same ten chapters.
    metadata = [';FFMETADATA1']
    for i, (_, _, name, *_) in enumerate(BESTIARY):
        metadata.extend(['[CHAPTER]', 'TIMEBASE=1/60', f'START={i*group_frames}',
                         f'END={(i+1)*group_frames}', f'title={name}'])
    with tempfile.TemporaryDirectory(dir=path.parent) as tmp:
        movie = Path(tmp) / path.name
        sp.run(FF + ['-i', str(path), '-f', 'ffmetadata', '-i', 'pipe:0', '-map', '0:v',
                     '-map', '0:a', '-map_chapters', '1', '-c', 'copy', '-movflags', '+faststart',
                     str(movie)], input='\n'.join(metadata)+'\n', text=True, check=True)
        movie.replace(path)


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
    for action in actions.choices.values():
        action.add_argument('--bestiary', action='store_true', help='Record the ten creature sets')
    params = parser.parse_args()
    styles = BESTIARY if params.bestiary else STYLES
    prefix = 'Bestiary' if params.bestiary else 'Lore'
    if params.action == 'plan':
        print(*plan(styles), sep='\n')
    else:
        log = params.log.read_text(errors='replace')
        groups = list(verify(params.session, log, styles))
        if params.bestiary:
            transfer = list(verify_transfer(params.session, log))
            print('Transfer', *(take.name for take in transfer), flush=True)
        if params.action == 'encode':
            params.output.mkdir(parents=True, exist_ok=True)
            contact_sheet(groups, params.output / f'{prefix}-Variations.png', styles)
            comparison(groups, params.output / f'{prefix}-Variations.mp4',
                       lambda i, takes, path: render_group(i, takes, path, styles), SAMPLES)
            if params.bestiary:
                add_chapters(params.output / 'Bestiary-Variations.mp4', SAMPLES // 800)
                render_group(0, transfer, params.output / 'Bestiary-Transfer.mp4', [TRANSFER])
            if not params.no_gameplay:
                full_view(groups, params.output / f'{prefix}-Gameplay.mp4', FRAMES)
                if params.bestiary:
                    add_chapters(params.output / 'Bestiary-Gameplay.mp4', 3 * FRAMES)

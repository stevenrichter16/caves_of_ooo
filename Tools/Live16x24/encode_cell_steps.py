#!/usr/bin/env python3
"""Export motion previews from Caves Of Ooo > Studies > Capture cell movement."""
import argparse
import json
from pathlib import Path
import subprocess

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('take', type=Path, help='Directory from the Unity capture log')
parser.add_argument('output', type=Path, nargs='?',
                    default=Path('Docs/Verification/WorldVisualPass/CellStepStudy'))
args = parser.parse_args()
out = args.output
names = ['Current', 'Linear', 'Brake', 'Plant', 'Bound', 'Flow']
out.mkdir(parents=True, exist_ok=True)


def ff(*args):
    subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-xerror', '-y', *map(str, args)], check=True)


def movie(name):
    return ['-an', '-c:v', 'libx264', '-threads', 5, '-preset', 'veryfast', '-crf', 13,
            '-pix_fmt', 'yuv420p', '-movflags', '+faststart', out / (name + '.mp4')]


def gif(name, frames, width):
    filters = (f'fps={frames},scale={width}:-1:flags=neighbor,split[v][g];'
               '[g]palettegen=stats_mode=diff[pal];[v][pal]paletteuse=dither=bayer:bayer_scale=4')
    return ['-filter_complex', filters, '-loop', '0', out / (name + '.gif')]


sources, layout = [], []
for i, name in enumerate(names):
    folder = args.take / name
    if len(list(folder.glob('???.png'))) != 300 or not (folder / 'title.png').exists():
        raise ValueError(f'Incomplete Unity capture in {folder}')
    clip = ['-framerate', 60, '-i', folder / '%03d.png']
    ff(*clip, '-vf', 'scale=iw*2:ih*2:flags=neighbor,setsar=1', *movie(name))
    ff(*clip, *gif(name, 50, 896))
    sources.extend([*clip, '-framerate', 60, '-i', folder / 'title.png'])
    layout.append(f'[{2*i+1}:v]scale=iw*4:ih*4:flags=neighbor,setsar=1[title{i}];'
                  f'[title{i}][{2*i}:v]vstack=inputs=2,setsar=1[p{i}]')
    print('Ready', name, flush=True)

layout.append(''.join(f'[p{i}]' for i in range(6)) +
              'xstack=inputs=6:layout=0_0|w0_0|0_h0|w0_h0|0_h0+h0|w0_h0+h0')
ff(*sources, '-filter_complex', ';'.join(layout), '-frames:v', 300, *movie('Comparison'))
ff('-i', out / 'Comparison.mp4', *gif('Comparison', 25, 896))
ff('-i', out / 'Comparison.mp4', '-vf', 'setpts=2*PTS', '-r', 30, *movie('HalfSpeed'))

# A frame lost while combining the still title strips and animated views would
# subtly change the comparison's cadence. Check the finished streams themselves.
for name in [*names, 'Comparison', 'HalfSpeed']:
    path = out / (name + '.mp4')
    stream = json.loads(subprocess.check_output([
        'ffprobe', '-v', 'error', '-select_streams', 'v:0', '-show_streams',
        '-of', 'json', path]))['streams'][0]
    expected = 10 if name == 'HalfSpeed' else 5
    if int(stream['nb_frames']) != 300 or abs(float(stream['duration']) - expected) > .001:
        raise ValueError(f'Unexpected timing in {path}')

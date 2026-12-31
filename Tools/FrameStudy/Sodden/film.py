"""Check finished Sodden clips against both the key table and standalone player logs.

The crossing uses validate-crossing.py. This verifier covers separate camera
marks and the fixed key intervals of BeatingFilm.Follow. Only allow a camera
exception for a labeled in-motion comparison. It never certifies a strict pair.
"""
import argparse
import csv
import json
import re
import subprocess
from pathlib import Path

from match import require, rows


def at(units):
    # Fixed 60 Hz export. Input spacing in the table uses 24 Hz.
    return (units * 60 + 12) // 24


def clock(time_base, points, count):
    numerator, denominator = (int(n) for n in time_base.split('/'))
    # Presentation order can differ from decode order with B frames.
    require(len(points) == count and denominator > 0 and all(
        60 * numerator * pts == i * denominator for i, pts in enumerate(sorted(points))
    ), 'An encoded frame is missing, repeated or off the 60 Hz clock')


def inspect(path, count):
    obj = json.loads(subprocess.check_output([
        'ffprobe', '-v', 'error', '-show_streams', '-of', 'json', str(path)
    ]))
    video, sound = obj['streams']
    require((video['codec_name'], video['width'], video['height'], video['avg_frame_rate']) ==
            ('h264', 1920, 1080, '60/1'), f'Video format changed at {path}')
    require(sound['codec_name'] == 'aac' and int(sound['channels']) == 2, f'Audio format changed at {path}')
    require(int(video['nb_frames']) == count, f'Frame loss at {path}')
    packets = subprocess.check_output([
        'ffprobe', '-v', 'error', '-select_streams', 'v:0', '-show_entries',
        'packet=pts', '-of', 'csv=p=0', str(path)
    ], text=True)
    clock(video['time_base'], [int(x) for x in packets.splitlines()], count)
    require(abs(float(video['duration']) - count / 60) < 0.0001, f'Video clock at {path}')
    require(abs(float(sound['duration']) - count / 60) < 0.022, f'Audio clock at {path}')
    decoded = subprocess.run(['ffmpeg', '-nostdin', '-v', 'info', '-xerror', '-i', str(path),
                              '-map', '0', '-af', 'volumedetect', '-f', 'null', '-'],
                             check=True, stderr=subprocess.PIPE, text=True)
    peak = re.search(r'max_volume: ([-.0-9]+) dB', decoded.stderr)
    require(peak and float(peak[1]) > -91, f'Silent or missing audio at {path}')


def opening(folder, table, name, ordinary):
    design = (folder / 'design.txt').is_file()
    require((folder / 'done').is_file() and design == (not ordinary),
            f'Incomplete take or wrong sight mode at {folder}')
    record = [r for r in rows(folder / 'marks.tsv') if r['name'] == name]
    require(len(record) == 1, f'Duplicate or missing {name} at {folder}')
    mark = record[0]
    address, x, y, tick = table[:4]
    require((mark['zone'], mark['x'], mark['y'], mark['tick']) ==
            ('Overworld.' + address, x, y, tick), f'Opening {name} at {folder}')
    visible = int(mark['visible'])
    require(0 < visible <= 2000 and (ordinary or visible == 2000), f'Sight at {folder}')
    return mark


def take(folder, table, name, ordinary=False):
    mark = opening(folder, table, name, ordinary)
    keys, spacing, hold = table[4:]
    count = at(2 * int(hold) + len(keys) * int(spacing))
    expected = {at(int(hold) + i * int(spacing)): key for i, key in enumerate(keys)}
    samples = rows(folder / (name + '.tsv'))
    require(len(samples) == count, f'{folder} {name} ended after {len(samples)} of {count}')
    for i, r in enumerate(samples):
        require(r['frame'] == str(i) and r['command'] == expected.get(i, '-'),
                f'Input {i} at {folder} {name}')
        require(r['screen'] == '1920x1080' and r['camera'] == '14.3438',
                f'View at {folder} {name} frame {i}')
    log = folder.with_name(folder.name + '-player.log').read_text(errors='replace')
    clock = re.findall(r'\[SoddenClock\] ' + re.escape(name) +
                       r' frames=(\d+) fps=60 opening=(\d+) closing=(\d+) held=(\d+) shown=([\d.]+)s', log)
    require(len(clock) == 1, f'Capture clock missing at {folder} {name}')
    frames, opening, closing, held, shown = clock[0]
    require(count == int(frames) == int(closing) - int(opening) + 1 and abs(float(shown) - count / 60) < 1e-5,
            f'Clock skipped a frame at {folder} {name}')
    require((folder / (name + '.audio')).read_text().split()[-1] == 'True', 'Missing game audio')
    inspect(folder / (name + '.mp4'), count)
    return mark, held, samples


def compare(a, b, allow_follow):
    require(a[:2] == b[:2], 'Different opening or hit stop')
    require(len(a[2]) == len(b[2]), 'Different lengths')
    changed = []
    last = -100
    for i, (one, two) in enumerate(zip(a[2], b[2])):
        if one['command'] != '-':
            last = i
        if one == two:
            continue
        keys = {k for k in one.keys() | two.keys() if one.get(k) != two.get(k)}
        require(allow_follow and keys <= {'xWorld', 'yWorld'} and 0 < i < len(a[2])-1
                and i-last < 24, f'Frame {i} changed in {sorted(keys)}')
        delta = [abs(float(one[k]) - float(two[k])) / scale
                 for k, scale in (('xWorld', 1), ('yWorld', 1.5))]
        require(max(delta) <= 1.0001, f'Large camera shift at {i}')
        changed.append(i)
    return changed


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('table', type=Path)
    parser.add_argument('before', type=Path)
    parser.add_argument('after', type=Path)
    parser.add_argument('--only', action='append')
    parser.add_argument('--follow', action='store_true', help='Allow labeled moving camera differences.')
    parser.add_argument('--ordinary', action='store_true', help='Require ordinary sight in both recordings.')
    args = parser.parse_args()
    with args.table.open() as stream:
        data = [r for r in csv.reader(stream, delimiter='\t') if len(r) == 8]
    require(data and len(data) == len({r[0] for r in data}), 'Missing or ambiguous walk')
    require(set(args.only or []) <= {r[0] for r in data}, 'Unrecognized name')
    for path in ['seed.txt', '../probe.sha1'] + ([] if args.ordinary else ['design.txt']):
        require((args.before / path).read_bytes() == (args.after / path).read_bytes(), 'Different ' + path)
    print('clip\tframes\tinputs\thit_stop_frames\tchanged_camera_frames\tcomparison')
    for name, *spec in data:
        if args.only and name not in args.only:
            continue
        a, b = [take(f, spec, name, args.ordinary) for f in (args.before, args.after)]
        changed = compare(a, b, args.follow)
        print(name, len(a[2]), len(spec[4]), a[1], len(changed),
              'different moving cameras' if changed else 'strict', sep='\t')


if __name__ == '__main__':
    main()

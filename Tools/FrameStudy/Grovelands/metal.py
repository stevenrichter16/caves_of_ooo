"""Verify repeated views of a live camera before and after a full zone repaint.

The ScreenCapture PNG at each mark checks the ordinary game view separately.
The RGB comparison itself runs synchronously in MetalRead.cs on the world camera.
"""
import argparse
import csv
from pathlib import Path
import re
import subprocess

here = Path(__file__).resolve().parent
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('folder', type=Path)
parser.add_argument('--table', type=Path, default=here / 'pixels.tsv')
parser.add_argument('--marks', default="18,35,42,88,129,160,195,248,317")
parser.add_argument('--out', type=Path)
args = parser.parse_args()
run = args.folder
log = (run.parent / (run.name+"-player.log")).read_text(errors="replace")
if (run/'done').read_text().strip() != 'ok' or (run/'design.txt').exists():
    raise ValueError("Use a finished game with ordinary sight")
if (run/'seed.txt').read_text().strip() != "65":
    raise ValueError('Expected seed 65')
entries = [s.split('\t') for s in args.table.read_text().splitlines() if s.strip()]
frames = [int(x) for x in args.marks.split(',')]
if not entries or not frames or sorted(set(frames)) != frames:
    raise ValueError("Supply distinct readback marks in order")
expected = [(t[0], i) for t in entries for i in frames]
paint = re.findall(r"\[ComparePaint\] phase=([\w-]+) step=(\d+) maps=(\d+) cells=(\d+) mismatches=(\d+)", log)
haze = re.findall(r"\[CompareHaze\] ([\w-]+) (\d+) bytes=(\d+) image=([a-f0-9]{32})", log)
with (run/'pixels.csv').open() as source:
    records = list(csv.DictReader(source))
if ([(p[0], int(p[1])) for p in paint] != expected or
        [(p[0], int(p[1])) for p in haze] != expected or
        [(p["name"], int(p["frame"])) for p in records] != expected):
    raise ValueError("Missing, duplicated or reordered comparisons")
with (run/'marks.tsv').open() as source:
    marks = list(csv.DictReader(source, delimiter='\t'))
if [p["name"] for p in marks] != [t[0] for t in entries]:
    raise ValueError("Camera marks out of order")
traces = {}
for mark, (name, zone, x, y, tick, *_) in zip(marks, entries):
    if ([mark[k] for k in ('zone','x','y','tick','camera','screen')] !=
            ["Overworld."+zone, x, y, tick, "14.3438","1920x1080"]):
        raise ValueError(f"Changed stage {name}")
    with (run/(name+'.tsv')).open() as source:
        traces[name] = list(csv.DictReader(source, delimiter='\t'))

fields = ['name','frame','tick','x','y','level','rain','maps','cells','fogBytes','fogImage',
          'api','pairs','unstable','changed','peak','screenMean']
report = []
for (name, frame), row, (_,_,maps,cells,wrong), (_,_,size,digest) in zip(expected,records,paint,haze):
    spot = traces[name][frame]
    if (int(spot['frame']) != frame or spot['tick'] != row['tick'] or
            spot['camera'] != '14.3438' or spot['screen'] != '1920x1080'):
        raise ValueError(f"Trace mismatch {name} {frame}")
    path = run / f"{name}-{frame:04d}.png"
    # Alpha can be fully opaque even in a completely black transition.
    mean = float(subprocess.check_output(['magick',path,'-alpha','off','-colorspace','Gray',
                                          '-format','%[fx:mean]','info:']))
    if (int(maps)<1 or int(cells) != 2000*int(maps) or int(wrong) or int(size) != 1280*600*4 or
            row['api'] != 'Metal' or row['width'] != '1920' or row['height'] != '1080' or
            int(row['pairs']) != 1920*1080 or int(row['unstable']) or int(row['changed']) or
            int(row['peak']) or mean<.012):
        raise ValueError(f"Inspect {path}, screen mean {mean:g}, {row}, bad cells {wrong}")
    rec = {**spot,**row,"maps":maps,"cells":cells,"fogBytes":size,"fogImage":digest,"screenMean":mean}
    report.append([rec[k] for k in fields])
if args.out:
    args.out.parent.mkdir(exist_ok=True, parents=True)
    with args.out.open('w') as dest:
        csv.writer(dest,delimiter='\t',lineterminator='\n').writerows([fields]+report)
print(len(expected),'stable draws,',sum(int(p['pairs']) for p in records),'Metal pixel pairs,',
      sum(int(p[3]) for p in paint),'cells,',sum(int(h[2]) for h in haze),'fog bytes,',
      len({h[-1] for h in haze}), 'distinct fog images, zero discrepancies.')

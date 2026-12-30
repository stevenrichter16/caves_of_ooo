"""Check where the frame time went on the 160 paid movement steps.

Run after the Timing/recheck.py integrity test. Medians are independent.
Zone, catalog and environmental timers can overlap. Do not add them.
"""
from pathlib import Path
import collections
import csv
import statistics
import sys

ROOT = Path(__file__).resolve().parent
KEYS = ['frameMs', 'InputMs', 'TurnsMs', 'ZoneMs', 'CatalogMs', 'EnvironmentMs', 'ActorsMs']

def measured():
    rows = collections.defaultdict(list)
    with (ROOT/'Timing/Events.csv').open() as f:
        for r in csv.DictReader(f):
            if r['phase'] in ('wade', 'walk') and r['event']:
                key = r['build'], r['run'], r['phase']
                assert float(r['AttackCoreMs']) == 0 and r['comparable'] == 'True'
                assert int(r['event']) == len(rows[key]) + 1
                rows[key].append(r)
    assert len(rows) == 8
    for (build, run, phase), entries in sorted(rows.items()):
        assert len(entries) == 20
        opposite = rows['ABaseSThree' if build=='AR5' else 'AR5', run, phase]
        for r, other in zip(entries, opposite):
            assert all(r[k] == other[k] for k in ('event', 'tick', 'x', 'y', 'views'))
        for segment, cut in [('first', entries[:1]), ('repeat', entries[1:])]:
            median = {k: round(statistics.median(float(r[k]) for r in cut), 4) for k in KEYS}
            yield dict(build=build, run=run, phase=phase, segment=segment, steps=len(cut),
                       late=sum(float(r['frameMs']) > 16.67 for r in cut),
                       changedCells=sum(int(r['cells']) for r in cut), **median)

def main(generate=False):
    data = list(measured())
    out = ROOT/'Travel.csv'
    if generate:
        with out.open('x', newline='') as f:
            w = csv.DictWriter(f, fieldnames=list(data[0]), lineterminator='\n')
            w.writeheader()
            w.writerows(data)
    with out.open() as f:
        published = list(csv.DictReader(f))
    assert published == [{k: str(v) for k, v in r.items()} for r in data]
    print('Checked', sum(r['steps'] for r in data), 'steps in', len(data), 'windows.')

if __name__ == '__main__':
    main(sys.argv[1:] == ['--write'])

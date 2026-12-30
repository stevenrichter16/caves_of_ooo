"""Verify the within-build checks and retain the collector's between-build verdict."""
from pathlib import Path
import collections
import csv
import hashlib
import io
import json
import re
import zipfile

parent = Path(__file__).resolve().parent
totals = []
for number in (1, 2):
    folder = parent/f'Paint{number}'
    for line in (folder/'SHA256.txt').read_text().splitlines():
        digest, name = line.split('  ', 1)
        assert digest == hashlib.sha256((folder/name).read_bytes()).hexdigest()
    src = json.loads((folder/'Sources.json').read_bytes())
    series = []
    with zipfile.ZipFile(folder/'Evidence.zip') as z, (folder/'Steps.csv').open() as f:
        assert z.testzip() is None
        allrows = list(csv.DictReader(f))
        for build in ('ABaseSThree', 'AR5'):
            label = f'compare{number}'
            trial = src[build]['trials'][label]
            prefix = f'{build}/{label}/'
            rows = [r for r in allrows if r['build'] == build]
            assert len(rows) == 68
            markers = [s for s in z.read(prefix+'markers.txt').decode().splitlines() if '[ComparePaint]' in s]
            assert len(markers) == len(rows)
            places = []
            counts = []
            cells = 0
            for row, line in zip(rows, markers):
                assert row['run'] == label and row['mismatches']=='0'
                phase, step = row['phase'], int(row['step'])
                maps = int(row['maps'])
                assert maps > 0 and int(row['cells']) == maps*2000
                assert line == f'[ComparePaint] phase={phase} step={step} maps={maps} cells={maps*2000} mismatches=0'
                raw = list(csv.DictReader(io.StringIO(z.read(prefix+phase+'.csv').decode())))[int(row['row0'])]
                assert all(raw[k]==row[k] for k in ('tick', 'x', 'y', 'full', 'partial'))
                assert min(int(raw[k]) for k in ('full','partial')) >= 1
                places.append((phase, step, row['x'], row['y'], row['tick']))
                counts.append(maps)
                cells += maps*2000
            assert z.read(prefix+'proof.txt').decode().strip()==f'68 comparisons, {cells} tilemap cells, 0 mismatches'
            print(build, label, cells, 'cells', dict(collections.Counter(counts)), 'exclusions', trial['issues'])
            series.append((places, counts))
            totals.append(cells)
        assert series[0][0] == series[1][0]
        different = [i+1 for i,(x,y) in enumerate(zip(series[0][1], series[1][1])) if x!=y]
        print(label, len(different), 'of 68 steps differ in layer count')
print('Checked', sum(totals), 'cells within their respective players. No assertion of identical pixels across builds.')

"""Read a Batch A timing and paint report offline. Requires only Python 3.9+.

Run python3 -B recheck.py [REPORT ...]. No Unity process, network, private
save, original machine path, repository or extracted files are needed.
"""
from collections import defaultdict
import csv
from datetime import datetime
import hashlib
import io
import json
import math
from pathlib import Path
import re
from statistics import median
import sys
import zipfile

BASE = 'ABaseSThree'
REVISION = '92f30a11b678bcba8308e08b616c8778de9a5fc4'
WEST = """01W ReedbackGrazer 11.3.0 25 14 3610 2 26 14
02W Furrowstalker 11.3.0 16 12 3610 2 17 12
03W GinFrog 16.8.0 35 6 3610 2 36 6
05W PrickleBrowGecko 2.3.0 41 11 3610 2 42 11
04W Riverwarden 16.8.0 31 6 3610 65 32 6
"""
DUSK = WEST.replace(' 3610 ', ' 6000 ')
ROUTE = {s.split()[0]: s.split()[1:] for s in WEST.splitlines()}
# HP before, HP after, zone population, camera anchor, actual sprite rect.
CASES = {
    '01W': (40, 38, 2317, 424, 388, 'Peat Works relief', 24),
    '02W': (38, 34, 2317, 280, 340, 'wild_furrowstalker', 16),
    '03W': (34, 32, 2709, 486, 196, 'Peat Works relief', 24),
    '05W': (32, 29, 2274, 486, 316, 'wild_pricklebrow_gecko', 16),
    '04W': (29, 22, 2709, 486, 196, 'wild_riverwarden', 16),
}
PROBES = {
    'FrameStudy.cs': '03b7b67dfb4526783511649aa197b65b9bd0832afd63a738a898a7ae7c3a2248',
    'DTime.cs': 'fe947849f48d4a025b26fd4e4e7c31ae60e3b10d418980c36b05e559a5ac9572',
    'FieldWork.cs': '95cee1b6e09e8a404074dd0fbf48740ffc9113321fd71e9a270b437d011f1393',
}
REPORT_SHA = 'b37d7b8129efc45e5801281ffc2bfb189ae1b1e6c3857d4cce1025a0baa83800'
SECTIONS = ('Input Turns Zone Paint Fov Light BaseCells Environment Sidebar Hotbar Rain Air Ambient '
            'Attack AttackCore Damage Actors Reconcile Door Pack Catalog Step Fog Cell Surface Upper Swing BodyRead').split()
HEADER = 'frameMs threadBytes tick x y full partial cells envWrites reuse gc0 baseCount catalogCount views'.split()
HEADER += [k + s for s in ('Ms', 'Bytes') for k in SECTIONS] + ['lastGpuMs']
PHASES = 'start shore repaint rain wade night walk melee door crowd stride turn-dagger turn-sword'.split()
DURATIONS = dict(zip(PHASES, (2, 2, 3, 2, 5, 2, 5, 6, 3, 2, 4, 5.5, 5.5)))
EVENTS = {'door': ('DoorMs', 12), 'stride': ('PackMs', 16), 'melee': ('AttackMs', 6), 'repaint': ('full', 20)}
PATHS = {'wade': (28, 16, 3620, 'RRRRDDLLUULLRRRRDDLL'), 'walk': (31, 9, 9010, 'RRRRRRRRRRLLLLLLLLLL'),
         'turn-dagger': (31, 9, 9210, 'AAAAA'), 'turn-sword': (31, 9, 9260, 'AAAAA')}
STATIC = {'start': (40, 12, 10), 'shore': (28, 16, 3010), 'rain': (28, 16, 3620),
          'night': (31, 9, 9010), 'repaint': (28, 16, 3010)}
PAINT = ('wade', 'walk', 'door', 'stride')
QUIET = ('start', 'shore', 'rain', 'night', 'crowd')
RUN_RE = re.compile(r'(?:timeAAct-[1-9]\d*-west|(?:standard|compare)[1-9]\d*)')


def require(ok, label):
    if not ok:
        raise ValueError(label)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def unique(pairs):
    result = dict(pairs)
    require(len(result) == len(pairs), 'Duplicate JSON keys')
    return result


def number(value):
    x = float(value)
    require(math.isfinite(x), 'Nonfinite number ' + value)
    return x


def obj(raw):
    return json.loads(raw, object_pairs_hook=unique, parse_float=number, parse_constant=number)


def as_json(data):
    return (json.dumps(data, allow_nan=False, indent=2) + '\n').encode()


def table(rows):
    out = io.StringIO(newline='')
    w = csv.DictWriter(out, fieldnames=list(rows[0]), lineterminator='\n')
    w.writeheader()
    w.writerows(rows)
    return out.getvalue().encode()


def kind(run):
    require(RUN_RE.fullmatch(run), 'Unexpected run name ' + run)
    return 'west' if run.startswith('timeAAct-') else 'paint' if run.startswith('compare') else 'standard'


def labels(run):
    return {'west': list(ROUTE), 'standard': PHASES, 'paint': PHASES[:-2]}[kind(run)]


def parse_rows(raw, phase):
    data = csv.reader(io.StringIO(raw.decode()))
    require(next(data, None) == HEADER, phase + ' header')
    rows = []
    last_gc = 0
    for i, values in enumerate(data):
        require(len(values) == len(HEADER), f'{phase} missing columns on row {i}')
        row = dict(zip(HEADER, map(number, values)))
        require(row['frameMs'] > 0 and min(row.values()) >= 0 and row['gc0'] >= last_gc and
                all(v.is_integer() for k, v in row.items() if not k.endswith('Ms')), f'{phase} bad counters on row {i}')
        # Unity writes elapsed times to 0.0001 ms. Keep integer elapsed offsets at boundaries.
        row['units'] = round(row['frameMs'] * 10000)
        require(row['units'] / 10000 == row['frameMs'], f'{phase} invalid clock resolution')
        last_gc = row['gc0']
        rows.append(row)
    require(0 < len(rows) < 12000, phase + ' row count')
    return rows


def scene(row):
    return tuple(int(row[k]) for k in ('x', 'y', 'tick'))


def positive(rows, key):
    return [i for i, r in enumerate(rows) if r[key] > 0]


def west_phase(phase, rows, get, log, dusk):
    data = obj(get(phase + '.json'))
    species, zone, *ns = ROUTE[phase]
    x, y, tick, seed, ax, ay = map(int, ns)
    old, new, count, sx, sy, texture, height = CASES[phase]
    observed = data['setup']
    if dusk:
        tick = 6000
        # Dusk can have different residents and weather. Verify the complete
        # recorded setup against its own control, without substituting daytime.
        count = observed['population']
        require(type(count) is int and count > 0, phase + ' missing population')
    valid = observed['Valid'] if dusk else phase != '05W'
    rain = observed['Raining'] if dusk else phase in ('03W', '04W')
    require(type(valid) is bool and type(rain) is bool, phase + ' invalid weather flags')
    setup = dict(label=phase, id=species, map='Overworld.' + zone, worldSeed='65', staged=True, seed=seed,
                 x=x, y=y, tick=tick, ax=ax, ay=ay, sx=sx, sy=sy, tx=sx - 16, ty=sy, scale=1, light=10 if dusk else 0,
                 Valid=valid, Raining=rain, wet=phase == '04W', population=count,
                 facing='South', weapon='NaturalWeapon_fist', startHP=old, energy=1000)
    outcome = dict(resolved=True, endHP=new, endTick=tick, endFacing='West')
    require(data['setup'] == setup and data['outcome'] == outcome, phase + ' wrong fixture or outcome')
    key = data['key']
    tile = {'01W': 'Peat Works 16902' if dusk else 'Peat Works 3334',
            '03W': 'Peat Works 15806' if dusk else 'Peat Works 2238'}.get(phase, 'Live16x24 ' + texture.replace('wild_', 'wild '))
    sprites = {tile}
    if phase == '01W':
        sprites.update('Peat Works ' + str(int(tile.split()[-1]) + offset) for offset in (4, 8))
    require((key['width'], key['height'], key['texture']) == (16, height, texture) and
            key['tile'] == tile and key['sprite'] in sprites, phase + ' standing region')
    roster = sorted(get(phase + '-residents.txt').decode().splitlines())
    for resident in (f'{species} {ax} {ay} visible=True South', f'Player {x} {y} visible=True South'):
        require(roster.count(resident) == 1, phase + ' wrong foreground pair')
    n, idx, lost = data['frames'], data['trigger'], data['unfocused']
    require(n == len(rows) and type(idx) is int and 0 < idx < n and type(lost) is int and 0 <= lost <= n,
            phase + ' trigger or focus sample count')
    require(log.count(f'[Field] D timing {phase} {species} n={n} trigger={idx} HP={old}->{new} unfocused={lost}') == 1,
            phase + ' timing marker')
    require(all(scene(r) == (x, y, tick) and r['views'] == 1 for r in rows), phase + ' world or view change')
    require(positive(rows, 'AttackMs') == [idx] == positive(rows, 'AttackCoreMs'), phase + ' unmatched trigger')
    before = sum(r['units'] for r in rows[:idx]) / 10000
    after = sum(r['units'] for r in rows[idx:]) / 10000
    require(before >= 535 and after >= 935, phase + ' incomplete interval')
    data.update(beforeMs=before, fromTriggerMs=after, rosterSHA256=sha(as_json(roster)))
    signature = {k: data[k] for k in ('setup', 'key', 'outcome', 'rosterSHA256')}
    return [idx], data, signature


def standard_phase(phase, rows, log):
    positions = list(map(scene, rows))
    views = 33 if phase in ('stride', 'crowd') else 5 if phase == 'start' else 1
    require(all(r['views'] == views for r in rows), phase + ' different active view count')
    require(sum(r['frameMs'] for r in rows) >= DURATIONS[phase] * 1000 - 30, phase + ' incomplete interval')
    ids = []
    if phase in PATHS:
        x, y, tick, path = PATHS[phase]
        expected = [(x, y, tick)]
        for key in path:
            x += (key == 'R') - (key == 'L')
            y += (key == 'D') - (key == 'U')
            tick += 10
            expected.append((x, y, tick))
        ids = [j for j in range(1, len(rows)) if positions[j] != positions[j - 1]]
        require([positions[0]] + [positions[i] for i in ids] == expected, phase + ' path or clock')
        require(all(min(rows[i]['InputMs'], rows[i]['TurnsMs']) > 0 for i in ids), phase + ' missing paid input')
        if phase.startswith('turn-'):
            require(log.count(f'[FrameStudy] {phase}: inputs=5 playerStrikes=5 weaponPoses=5 paidFrames=5') == 1,
                    phase + ' player strike tally')
            require(all(rows[i]['AttackCoreMs'] > 0 for i in ids), phase + ' missing paid attack')
    else:
        require(set(positions) == {STATIC.get(phase, (31, 9, 9210))}, phase + ' camera or world changed')
        if phase in EVENTS:
            column, n = EVENTS[phase]
            ids = positive(rows, column)
            require(len(ids) == n, phase + ' event count')
    signature = dict(initialAndEventPositions=[positions[i] for i in [0] + ids], views=views)
    return ids, dict(frames=len(rows), eventRows=ids, **signature), signature


def paint_steps(build, run, log, phases, proof):
    checks = [s for s in log if '[ComparePaint]' in s]
    expected = [(phase, j, idx) for phase in PAINT for j, idx in enumerate(phases[phase][0], 1)]
    require(len(checks) == len(expected) == 68, run + ' ordered comparison count')
    steps = []
    for line, (phase, j, idx) in zip(checks, expected):
        match = re.fullmatch(r'\[ComparePaint\] phase=(\w+) step=(\d+) maps=(\d+) cells=(\d+) mismatches=0', line)
        require(match, run + ' skipped or failed paint comparison')
        name, step, maps, cells = match.groups()
        require((name, int(step)) == (phase, j) and int(maps) > 0 and int(cells) == int(maps) * 80 * 25,
                run + ' paint order or map coverage')
        r = phases[phase][1][idx]
        require(r['full'] >= 1 and r['partial'] >= 1, run + ' missing incremental or reference pass')
        x, y, tick = scene(r)
        steps.append(dict(build=build, run=run, phase=phase, step=j, row0=idx, x=x, y=y, tick=tick,
                          maps=int(maps), cells=int(cells), mismatches=0, full=int(r['full']), partial=int(r['partial'])))
    total = sum(s['cells'] for s in steps)
    require(proof.strip() == f'68 comparisons, {total} tilemap cells, 0 mismatches', run + ' official reporter result')
    return steps


def distribution(rows):
    times = sorted(r['units'] for r in rows)
    n = len(rows)
    def q(percent):
        return times[(percent * n - 1) // 100] / 10000
    result = dict(n=n, minMs=times[0] / 10000, medianMs=median(times) / 10000,
                  p95Ms=q(95), p99Ms=q(99), maxMs=times[-1] / 10000,
                  over16_67=sum(v > 166700 for v in times), overExact60=sum(v * 60 > 10000000 for v in times),
                  over20=sum(v > 200000 for v in times), over30Hz=sum(v * 30 > 10000000 for v in times),
                  sumMs=sum(times) / 10000, combatRows=sum(r['AttackCoreMs'] > 0 for r in rows))
    for section in ('Zone', 'Actors', 'Input', 'Turns', 'Catalog', 'AttackCore', 'Damage'):
        result[section + 'MedianMs'] = round(median(r[section + 'Ms'] for r in rows), 5)
    result.update({key: int(sum(r[key] for r in rows)) for key in ('full', 'partial', 'cells')})
    return result


def group_intervals(build, run, phases):
    groups = defaultdict(list)
    events = []
    west = kind(run) == 'west'
    for phase, (ids, rows) in phases.items():
        groups['all-' + phase].extend(rows)
        groups['west-all' if west else 'standard-all'].extend(rows)
        actions = [rows[i] for i in ids]
        elapsed = 0
        if west:
            idx, = ids
            groups['west-before'].extend(rows[:idx])
            groups['west-trigger'].extend(actions)
            groups['west-first-trigger' if phase == '01W' else 'west-later-triggers'].extend(actions)
            groups[phase + '-trigger'].extend(actions)
            elapsed = -sum(r['units'] for r in rows[:idx])
        else:
            if phase in QUIET:
                groups['quiet'].extend(rows)
            if phase in (*PAINT, 'repaint', 'turn-dagger', 'turn-sword'):
                groups['standard-seven'].extend(rows)
            if ids:
                groups[phase + '-events'].extend(actions)
                groups[phase + '-first'].append(actions[0])
                groups[phase + '-repeat'].extend(actions[1:])
                if phase in ('walk', 'wade'):
                    groups['move'].extend(actions)
                    groups[phase + '-between'].extend(r for i, r in enumerate(rows) if i not in ids)
                if phase.startswith('turn-'):
                    groups['paid-turns'].extend(actions)
        for i, row in enumerate(rows):
            if west and elapsed >= 0:
                groups['west-0to300' if elapsed < 3000000 else 'west-after300'].append(row)
                if 0 < elapsed < 3000000:
                    groups['west-0to300-except-trigger'].append(row)
            if i in ids or row['units'] * 60 > 10000000:
                event = dict(build=build, run=run, phase=phase, row0=i, event=ids.index(i) + 1 if i in ids else '',
                             offsetMs=elapsed / 10000, over16_67=int(row['units'] > 166700),
                             overExact60=int(row['units'] * 60 > 10000000))
                event.update({k: int(row[k]) for k in ('x', 'y', 'tick', 'full', 'partial', 'cells', 'views')})
                event.update({k: row[k] for k in ('frameMs', 'AttackMs', 'AttackCoreMs', 'DamageMs', 'SwingMs',
                             'BodyReadMs', 'InputMs', 'TurnsMs', 'ZoneMs', 'ActorsMs', 'CatalogMs', 'EnvironmentMs')})
                events.append(event)
            elapsed += row['units']
    return [dict(build=build, run=run, window=k, **distribution(rows)) for k, rows in groups.items()], events


def inspect_run(build, run, revision, probe, get):
    mode = kind(run)
    is_west, paint = mode == 'west', mode == 'paint'
    system = get('system.txt').decode().strip()
    dimensions = '1280x800' if is_west else '1920x1080'
    require(system.endswith(f' {dimensions} quality=5 sync=1 target=-1 clockHz=10000000 mode=Flat16x24 compare={paint}'),
            run + ' resolution, presentation, quality or clock')
    require(get('done.txt').strip() == b'ok', run + ' incomplete player result')
    identity = obj(get('log.json'))
    require(identity['player'] == build + '/Study.app' and re.fullmatch(r'[0-9a-f]{64}', identity['sha256']),
            run + ' player identity')
    log = get('markers.txt').decode().splitlines()
    observer = obj(get('observer.json'))
    issues = []
    dusk = run in ('timeAAct-4-west', 'timeAAct-5-west')
    if is_west:
        manifest = DUSK if dusk else WEST
        require(observer['revision'] == revision and observer['probe'] == probe and observer['route'] == manifest and
                observer['routeSha'] == sha(manifest.encode()), run + ' observer identity or route')
        require([s for s in log if s.startswith('[Field] mode=')] ==
                ['[Field] mode=dtime zoomSteps=0 frames=36 build='], run + ' wrong field mode')
        start = observer['started']
        ok = observer['ok'] is True and observer['status'] == 0 and observer['other'] == []
    else:
        require(not any(s.startswith('[Field]') for s in log), run + ' unexpected field route')
        start = observer['start']
        ok = observer['result'] == 'OK' and observer['otherLaunch'] == []
    if not ok:
        issues.append('observer flagged this run')
    end = observer['end']
    require(start.endswith('+00:00') and end.endswith('+00:00') and datetime.fromisoformat(start) < datetime.fromisoformat(end),
            run + ' observer times')
    require(paint == any('[ComparePaint]' in s for s in log), run + ' comparison mode')
    transitions = [s for s in log if s.startswith('[Zone] Transitioned to ')]
    zones = [r[1] for r in ROUTE.values()] if is_west else ['0.8.0', '0.8.0', '6.5.0'] + ['6.5.0'] * (3 if paint else 0)
    require(transitions == ['[Zone] Transitioned to Overworld.' + v for v in zones], run + ' zone order')
    cases, signatures, phases, traces = {}, {}, {}, {}
    frames = [s for s in log if s.startswith('[FrameStudy]') and s.endswith(' frames')]
    for phase in labels(run):
        original = get(phase + '.csv')
        traces[phase] = sha(original)
        rows = parse_rows(original, phase)
        if is_west:
            ids, cases[phase], signatures[phase] = west_phase(phase, rows, get, log, dusk)
        else:
            ids, cases[phase], signatures[phase] = standard_phase(phase, rows, log)
        phases[phase] = (ids, rows)
    require(frames == [f'[FrameStudy] {phase}: {len(rows)} frames' for phase, (_, rows) in phases.items()],
            run + ' marker sequence or frame count')
    unfocused = sum(q['unfocused'] for q in cases.values()) if is_west else None
    if unfocused:
        issues.append(f'{unfocused} unfocused samples')
    rec = dict(started=start, ended=end, system=system, observerOK=ok, unfocused=unfocused,
               focus=('lost' if unfocused else 'held during sampling') if is_west else 'unrecorded',
               log=identity, issues=issues, cases=cases, frameRecordsSHA256=sha(as_json(traces)))
    if is_west:
        rec['routeSHA256'] = observer['routeSha']
    windows, events, steps = [], [], []
    if paint:
        require(identity['reportSHA256'] == REPORT_SHA, run + ' official reporter identity')
        steps = paint_steps(build, run, log, phases, get('proof.txt').decode())
        signatures['paintMaps'] = [s['maps'] for s in steps]
        rec['paint'] = dict(checks=len(steps), cells=sum(s['cells'] for s in steps), mismatches=0)
    else:
        windows, events = group_intervals(build, run, phases)
    rec['sceneSHA256'] = sha(as_json([system, signatures]))
    return rec, windows, events, steps


def check_pairs(sources, windows, events, steps):
    trials = {(b, r): t for b, entry in sources.items() for r, t in entry['trials'].items()}
    order = sorted((t['started'], t['ended'], b, r) for (b, r), t in trials.items())
    for j, (_, stop, b, r) in enumerate(order):
        for start, _, bb, rr in order[j+1:]:
            if start >= stop:
                break
            trials[b, r]['issues'].append('overlap with ' + bb + '/' + rr)
            trials[bb, rr]['issues'].append('overlap with ' + b + '/' + r)
    unique_trials = {}
    for key, trial in trials.items():
        prior = unique_trials.setdefault(trial['frameRecordsSHA256'], key)
        if prior != key:
            trial['issues'].append('reused frame records from ' + '/'.join(prior))
    references = {}
    for (build, run), t in trials.items():
        key = (kind(run), t.get('routeSHA256'))
        if build == BASE:
            references.setdefault(key, t['sceneSHA256'])
        t['sceneMatch'] = t['sceneSHA256'] == references.get(key)
        if not t['sceneMatch']:
            t['issues'].append('scene differs from control')
        if build != BASE:
            control = trials.get((BASE, run))
            if control is None:
                t['issues'].append('no control with this run number')
            elif control['issues']:
                t['issues'].append('matching control flagged')
        t['comparable'] = not t['issues']
    for row in windows + events + steps:
        trial = trials[row['build'], row['run']]
        row.update(comparable=trial['comparable'], focus=trial['focus'])
    pairs = []
    original = {(r['run'], r['window']): r for r in windows if r['build'] == BASE}
    for r in windows:
        build, name = r['build'], r['run']
        if build == BASE or not r['comparable']:
            continue
        control = original[name, r['window']]
        first = 'control' if trials[BASE, name]['ended'] <= trials[build, name]['started'] else 'candidate'
        record = dict(build=build, run=name, window=r['window'], first=first, controlN=control['n'], candidateN=r['n'])
        for k in ('medianMs', 'p95Ms', 'p99Ms', 'maxMs', 'over16_67', 'AttackCoreMedianMs', 'ZoneMedianMs'):
            record['delta_' + k] = round(r[k] - control[k], 5)
        record['deltaLatePercentagePoints'] = round(100 * (r['over16_67'] / r['n'] - control['over16_67'] / control['n']), 5)
        pairs.append(record)
    return pairs


def audit(raw):
    """Reconstruct every published row from the selected original data."""
    used = set()
    def read(name):
        require(name in raw and name not in used, 'Missing or duplicate evidence ' + name)
        used.add(name)
        return raw[name]
    index = obj(read('index.json'))
    require(list(index)[0] == BASE, 'Baseline missing')
    sources, windows, events, steps = {}, [], [], []
    for build, runs in index.items():
        require(build == BASE or re.fullmatch(r'AR[0-9][A-Za-z0-9_-]*', build), 'Invalid build label')
        require(runs and len(set(runs)) == len(runs), 'Missing or duplicate run')
        rev = read(build + '/revision.txt').decode().strip()
        require(re.fullmatch(r'[a-f0-9]{40}', rev) and (rev == REVISION) == (build == BASE), build + ' commit')
        require(obj(read(build + '/saves-fingerprint.json'))['revision'] == rev, build + ' build receipt')
        probe = obj(read(build + '/timing-fingerprint.json'))
        require(all(probe['project/Assets/Scripts/' + k] == v for k, v in PROBES.items()), build + ' probe versions')
        sources[build] = dict(revision=rev, probe=PROBES, trials={})
        for run in runs:
            prefix = f'{build}/{run}/'
            try:
                rec, stats, marks, paint = inspect_run(build, run, rev, probe, lambda filename: read(prefix + filename))
            except (KeyError, ValueError, TypeError, IndexError) as exc:
                raise ValueError(prefix + str(exc)) from exc
            sources[build]['trials'][run] = rec
            windows.extend(stats)
            events.extend(marks)
            steps.extend(paint)
    require(used == set(raw), 'Unused files in evidence')
    pairs = check_pairs(sources, windows, events, steps)
    files = {'Sources.json': as_json(sources)}
    for name, rows in [('Windows', windows), ('Events', events), ('Steps', steps), ('Pairs', pairs)]:
        if rows:
            files[name + '.csv'] = table(rows)
    files['README.md'] = describe(sources, windows, events, steps, pairs).encode()
    return files, all(t['comparable'] for entry in sources.values() for t in entry['trials'].values())


def describe(sources, windows, events, steps, pairs):
    links = ['[Builds and conditions](Sources.json)', '[Original records](Evidence.zip)', '[Offline check](recheck.py)',
             '[File hashes](SHA256.txt)']
    if windows:
        links[:0] = ['[All windows](Windows.csv)', '[Events and late intervals](Events.csv)']
    if pairs:
        links.insert(2, '[Paired differences](Pairs.csv)')
    if steps:
        links.insert(2, '[Paint checks](Steps.csv)')
    title = 'Batch A timing and paint' if steps and windows else ('Batch A frame times' if windows else 'Batch A paint')
    if windows and all(r['run'] in ('timeAAct-4-west', 'timeAAct-5-west') for r in windows):
        title = 'Batch A frame times at dusk'
    lines = ['# ' + title, '', ' · '.join(links), '']
    for b, data in sources.items():
        lines.append(f"- {b} at \u0060{data['revision']}\u0060")
    trials = {(b, r): t for b, entry in sources.items() for r, t in entry['trials'].items()}
    for (b, r), t in trials.items():
        if t['issues']:
            lines.append(f"- **Exclude {b}/{r}** for " + ', '.join(t['issues']) + '.')
    if windows:
        lines += ['', '## Frame times', '',
                  'Each row summarizes one standalone run or a subset of it. The 60 FPS budget is 16.67 ms. '
                  'Times span early Update to the next early Update, including render and present waits. '
                  'The CSV also counts intervals strictly above 1000/60 ms. Percentiles use nearest rank. '
                  'Windows overlap and should be read separately.', '',
                  '| Build | Run | Window | Frames | Median ms | p95 ms | p99 ms | Max ms | >16.67 ms |',
                  '| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |']
        captions = {'west-all': 'West, all', 'west-0to300-except-trigger': 'Following intervals to 300 ms',
                    'standard-all': 'All phases', 'quiet': 'Quiet', 'move': 'Walk and wade',
                    'melee-events': 'Direct melee', 'paid-turns': 'Paid attacks', 'repaint-events': 'Forced repaint'}
        for r in windows:
            if r['window'] in captions:
                lines.append('| {build} | {run} | {caption} | {n} | {medianMs:.4f} | {p95Ms:.4f} | {p99Ms:.4f} | '
                             '{maxMs:.4f} | {over16_67} |'.format(**r, caption=captions[r['window']]))
    if pairs:
        lines += ['', '### Matched changes', '',
                  'Each value subtracts the same numbered control from the candidate. A positive time means a longer interval. '
                  'The final column is the change in the share over 16.67 ms, in percentage points. '
                  'The first grazer frame and the median of 40 paid steps are listed separately from the whole-run percentiles.', '',
                  '| Candidate | Run | Ran first | Δ p95 ms | Δ p99 ms | Δ first grazer ms | Δ step median ms | Δ late share |',
                  '| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |']
        deltas = {(v['build'], v['run'], v['window']): v for v in pairs}
        for (build, run, window), rec in deltas.items():
            if window not in ('west-all', 'standard-all'):
                continue
            def change(label):
                x = deltas.get((build, run, label))
                return f"{x['delta_medianMs']:+.4f}" if x else '—'
            lines.append(f"| {build} | {run} | {rec['first']} | {rec['delta_p95Ms']:+.4f} | "
                         f"{rec['delta_p99Ms']:+.4f} | {change('01W-trigger')} | {change('move')} | "
                         f"{rec['deltaLatePercentagePoints']:+.2f} |")
    if any(kind(run) == 'west' for b, run in trials):
        lines += ['', '## Five westward attacks', '',
                  'Each cell gives the interval that contains the direct melee call, with the nested AttackCore time in parentheses. '
                  'These clocks overlap. Each process opens with the grazer. Later attacks use different animals. '
                  'The probe checks the occupants after nine frames, waits a second, then samples about 550 ms before the call and 950 ms from it. '
                  'First use here excludes scene setup and initial preparation of body artwork.', '',
                  '| Build | Run | 01 Grazer | 02 Furrowstalker | 03 Gin Frog | 05 Gecko | 04 Riverwarden | Unfocused |',
                  '| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |']
        for (b, run), t in trials.items():
            if kind(run) == 'west':
                values = [f"{e['frameMs']:.4f} ({e['AttackCoreMs']:.4f})" for e in events
                          if e['build'] == b and e['run'] == run and e['event']]
                lines.append('| ' + ' | '.join([b, run, *values, str(t['unfocused'])]) + ' |')
        lines += ['', 'The staged route uses normal zoom at 1280 × 800 and world seed 65. '
                  'HP follows 40 → 38 → 34 → 32 → 29 → 22 in the order above. Only the Riverwarden uses roll seed 65 and stands in shallows. '
                  'The others use 2. The weapon field identifies the traveler’s primary weapon. '
                  'The probe checks the visible pair, creature roster, standing region, screen positions, population and outcome.',
                  '', '| Baseline run | Fixed tick | Light step | Zone populations in order | Rain recorded | Weather unavailable |',
                  '| --- | ---: | ---: | --- | --- | --- |']
        for (b, run), t in trials.items():
            if b == BASE and kind(run) == 'west':
                setups = [q['setup'] for q in t['cases'].values()]
                counts = ', '.join(str(a['population']) for a in setups)
                rain = ', '.join(a['label'] for a in setups if a['Valid'] and a['Raining']) or 'None'
                unknown = ', '.join(a['label'] for a in setups if not a['Valid']) or 'None'
                lines.append(f"| {run} | {setups[0]['tick']} | {setups[0]['light']}/20 | {counts} | {rain} | {unknown} |")
        if any(r in ('timeAAct-4-west', 'timeAAct-5-west') for b, r in trials):
            lines += ['', 'At tick 6000 the regional grazer and Gin Frog use the intermediate light page. '
                      'The timing captures the whole frame. It cannot isolate a texture upload or verify the displayed colors. '
                      'Dusk has its own control.']
        lines += ['', 'The A route is recorded in observer.json. The three D route hashes in the build receipt describe other files. '
                  'For these attacks, zero in Events.csv denotes the start of the interval containing the call. '
                  '“Following intervals to 300 ms” counts subsequent frames that start before 300 ms. '
                  'No per-frame pose or actual impact time was read back.']
    if any(kind(run) == 'standard' for b, run in trials):
        lines += ['', '## Standard route', '',
                  'All 13 phases run at 1920 × 1080. The probe uses seed 65 and three zoom steps after transitions. '
                  'Quiet combines start, shore, rain, night and crowd. Move isolates 20 wades at the shore and 20 walks in the grove. '
                  'Each advances the clock by ten ticks. Direct melee is six player attacks against a Gin Frog. '
                  'Dagger and sword each account for five paid inputs against a hostile Gin Frog. '
                  'The deliberate full repaint test has 20 invalidations. Event offsets start at each phase boundary.',
                  '', 'The checker compares zone order, player coordinates, ticks, active view counts and event tallies. '
                  'Standard logs do not record foreground focus, full rosters, per-frame weather or the identity of any counterattacker. '
                  'The probe accepts background input. A movement hitch alone cannot establish an attack cost.']
        moves = [r for r in windows if r['window'] == 'move']
        if all(r['combatRows'] == 0 for r in moves):
            lines += ['', 'None of the recorded walk or wade steps registered time in AttackCore.']
    if steps:
        lines += ['', '## Separate full-paint check', '',
                  '| Build | Run | Ordered steps | Tilemap cells | Mismatches |',
                  '| --- | --- | ---: | ---: | ---: |']
        for (b, run), t in trials.items():
            if 'paint' in t:
                lines.append(f'| {b} | {run} | ' + '{checks} | {cells:,} | {mismatches} |'.format(**t['paint']))
        lines += ['', 'For each build, a synchronous full paint was compared with that same frame’s incremental submission. '
                  'The 1920 × 1080 run covers 20 wades, 20 walks, 12 door changes and 16 group moves. '
                  'Each comparison checks the occupied and empty cells of every included 80 × 25 layer for tile or sprite identity, color and transform. '
                  'Counts are repeated cell observations. Popup maps, final shader pixels, HUD and individual attack poses require separate checks. '
                  'Comparison frames are excluded from timing. The archive preserves the ordered zero-mismatch log records and phase data. '
                  'It cannot reconstruct the private in-memory tilemaps.']
    if any(t['log']['computeBufferWarnings'] or t['log']['finalizerWarnings'] for t in trials.values()):
        lines += ['', 'The original logs include thread finalization or ComputeBuffer disposal warnings. '
                  'Sources.json records the counts per run. Their effect on the sampled intervals is unknown.']
    lines += ['', '## Recheck', '',
              'The run timestamps in Sources.json are UTC. A process observer periodically sampled other Unity batch work and frame studies. '
              'Activity between checks remains possible. The archive includes selected player log lines and original log digests. '
              'The checker can reproduce the tables from these records. The full private logs and player binaries remain outside this package. '
              'The standalone checker needs only Python 3.9 or later. Run it inside this folder.', '',
              '~~~sh', 'python3 -B recheck.py', '~~~']
    return '\n'.join(lines) + '\n'


def verify(folder):
    files = {}
    for row in (folder / 'SHA256.txt').read_text().splitlines():
        expected, name = row.split('  ', 1)
        require(re.fullmatch(r'[A-Za-z0-9.-]+', name) and name not in files, 'Invalid manifest entry')
        raw = (folder / name).read_bytes()
        require(sha(raw) == expected, 'File hash mismatch ' + name)
        files[name] = raw
    require(all(target == 'SHA256.txt' or target in files for target in re.findall(r'\]\(([^)]+)\)', files['README.md'].decode())), 'Broken link')
    with zipfile.ZipFile(io.BytesIO(files.pop('Evidence.zip'))) as z:
        require(sum(e.file_size for e in z.infolist()) < 250000000, 'Excessive uncompressed evidence')
        require(len(z.namelist()) == len(set(z.namelist())) and z.testzip() is None, 'Archive error')
        original = {}
        for name in z.namelist():
            require(re.fullmatch(r'[A-Za-z0-9_./-]+\.(?:txt|csv|json)', name) and not name.startswith('/') and
                    '..' not in name.split('/'), 'Unexpected archive path')
            raw = z.read(name)
            require(not any(t in raw for t in (b'/Users/', b'.sav.gz', b'save-')), 'Private data')
            original[name] = raw
    files.pop('recheck.py')
    expected, ok = audit(original)
    require(set(files) == set(expected), 'Missing or unexpected result tables')
    for name, raw in expected.items():
        require(files[name] == raw, 'Recomputed result differs in ' + name)
    source = obj(expected['Sources.json'])
    if 'Windows.csv' in expected:
        stats = list(csv.DictReader(io.StringIO(expected['Windows.csv'].decode())))
        all_runs = [s for s in stats if s['window'] in ('west-all', 'standard-all')]
        print('Recomputed', len(stats), 'windows from', sum(int(r['n']) for r in all_runs), 'timed intervals,',
              sum(int(r['over16_67']) for r in all_runs), 'over 16.67 ms')
    for build, entry in source.items():
        for run, t in entry['trials'].items():
            if 'paint' in t:
                print(build, run, '{checks} comparisons, {cells} tilemap cells, {mismatches} mismatches'.format(**t['paint']))
    require(ok, 'One or more runs are unmatched. See Sources.json.')
    print('Verified', folder.name)


if __name__ == '__main__':
    try:
        for arg in sys.argv[1:] or [Path(__file__).resolve().parent]:
            verify(Path(arg).resolve())
    except (ValueError, OSError, KeyError, zipfile.BadZipFile) as error:
        raise SystemExit('Verification failed. ' + str(error)) from None

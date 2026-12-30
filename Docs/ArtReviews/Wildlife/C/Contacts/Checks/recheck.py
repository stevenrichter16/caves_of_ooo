"""Verify exported C evidence offline with Python 3 and its standard library.

Give one or more output directories. No game, private save, machine paths,
external packages, network or repository are used. All files are read only.
"""
import csv
import hashlib
import io
import json
import math
from pathlib import Path
import re
import statistics
import sys
import zipfile


def require(ok, label):
    if not ok:
        raise ValueError(label)


def data(raw):
    return json.loads(raw)


def table(raw):
    rows = list(csv.DictReader(io.StringIO(raw.decode('utf-8'))))
    require(rows and all(None not in row and None not in row.values() for row in rows), 'Missing CSV data')
    return rows


def digest(raw):
    return hashlib.sha256(raw).hexdigest()


def check_distribution(record, rows):
    times = sorted(float(row['frameMs']) for row in rows)
    count = len(times)
    require(count == int(record['n']) and all(math.isfinite(v) and v > 0 for v in times), 'Wrong frame count')
    summary = dict(minMs=times[0], medianMs=statistics.median(times), p95Ms=times[(95*count-1)//100],
                   p99Ms=times[(99*count-1)//100], maxMs=times[-1], sumMs=math.fsum(times),
                   over16_67=sum(t > 16.67 for t in times), overExact60=sum(t > 1000/60 for t in times),
                   over20=sum(t > 20 for t in times), over30Hz=sum(t > 1000/30 for t in times))
    for k, value in summary.items():
        require(abs(float(record[k]) - value) < 1e-6, 'Incorrect '+k+' in '+record['window'])


def clocks(files, z):
    windows = table(files['Windows.csv'])
    events = table(files['Events.csv'])
    sources = data(files['Sources.json'])
    total = 0
    late = 0
    for build, meta in sources.items():
        fp = data(z.read(build+'/timing-fingerprint.json'))
        require(all(fp['project/Assets/Scripts/'+k] == v for k, v in meta['probe'].items()), 'Probe mismatch')
        for run, description in meta['trials'].items():
            base = build+'/'+run+'/'
            obs = data(z.read(base+'observer.json'))
            west = run.startswith('timeCAct')
            if west:
                require(obs['revision'] == meta['revision'] and obs['probe'] == fp and
                        digest(obs['route'].encode()) == obs['routeSha'] == meta['westSHA256'], 'Route mismatch')
                require(description['unfocused'] == sum(q['unfocused'] for q in description['cases'].values()), 'Focus mismatch')
            else:
                require(description['unfocused'] is None and description['focus'] == 'unrecorded', 'Unverified focus')
            selected = {r['window']: r for r in windows if (r['build'],r['run']) == (build,run)}
            reported = {(r['phase'],int(r['row0'])):r for r in events if (r['build'],r['run']) == (build,run)}
            used = set()
            counts = {}
            def add(name, rows):
                counts.setdefault(name, []).extend(rows)
            for phase, q in description['cases'].items():
                rows = table(z.read(base+phase+'.csv'))
                require(len(rows)==q['frames'], 'Source length')
                add('all-'+phase, rows)
                total += len(rows)
                if west:
                    require(data(z.read(base+phase+'.json')) == q, 'Source case changed')
                    idx = q['trigger']
                    require([i for i,r in enumerate(rows) if float(r['AttackMs']) > 0] == [idx] ==
                            [i for i,r in enumerate(rows) if float(r['AttackCoreMs']) > 0], 'Unmatched resolver')
                    add('west-all',rows)
                    add('west-before',rows[:idx])
                    add('west-trigger',[rows[idx]])
                    add('west-first-trigger' if phase=='11W' else 'west-later-triggers',[rows[idx]])
                    offset=0.0
                    for row in rows[idx:]:
                        add('west-0to300' if offset<300 else 'west-after300',[row])
                        offset+=float(row['frameMs'])
                    indices = [idx]
                else:
                    add('standard-all',rows)
                    if phase in ('start','shore','rain','night','crowd'):
                        add('quiet',rows)
                    if phase in ('wade','walk','turn-dagger','turn-sword','stride','door','repaint'):
                        add('standard-seven',rows)
                    indices = q['eventRows']
                    if phase in ('walk','wade','turn-dagger','turn-sword'):
                        require(indices == [j for j in range(1,len(rows)) if rows[j]['tick'] != rows[j-1]['tick']],
                                'World clock events')
                    elif indices:
                        column = dict(door='DoorMs',stride='PackMs',melee='AttackMs',repaint='full')[phase]
                        require(indices == [j for j,r in enumerate(rows) if float(r[column]) > 0], 'Event indexing')
                    if indices:
                        acts = [rows[i] for i in indices]
                        add(phase+'-events',acts)
                        add(phase+'-first',acts[:1])
                        add(phase+'-repeat',acts[1:])
                        if phase in ('walk','wade'):
                            add('move',acts)
                            add(phase+'-between',[r for j,r in enumerate(rows) if j not in indices])
                        if phase in ('turn-dagger','turn-sword'):
                            add('paid-turns',acts)
                for j, r in enumerate(rows):
                    over = float(r['frameMs']) > 16.67
                    late += over
                    if over or j in indices:
                        key = phase,j
                        event = reported[key]
                        require(float(event['frameMs']) == float(r['frameMs']) and int(event['over16_67']) == over and
                                bool(event['event']) == (j in indices),'Unexpected late/event row')
                        used.add(key)
            require(set(counts) == set(selected) and set(reported) == used,'Missing windows or events')
            for name, values in counts.items():
                check_distribution(selected[name],values)
    print('Recomputed',len(windows),'windows from',total,'intervals with',late,'over 16.67 ms')


def saves(files, z):
    records = table(files['Checks.csv'])
    actions = table(files['Actions.csv'])
    holds = table(files['Holds.csv'])
    samples = table(files['Frames.csv'])
    damage = table(files['Damage.csv']) if 'Damage.csv' in files else []
    builds = data(files['Builds.json'])
    checked = 0
    displayed = 0
    for r in records:
        stage,series,reader,source,case=(r[k] for k in ('stage','series','reader','source','case'))
        key = f'bs-{series}-{source}'
        original = f'{source}/{key}/{case}/'
        if stage == 'restart':
            key += '-restart'
        root = f'{reader}/{key}/{case}/'
        local = stage=='local'
        state = data(z.read(original+'entry-state.json'))
        ticket = data(z.read(root+('fixture' if local else 'resave')+'-ticket.json'))
        v = data(z.read(root+'verified.json'))
        require(v['source']==builds[source]['revision'] and v['build']==builds[reader]['revision']==ticket['version'],
                'Reader or source revision')
        require(v['quick']==r['sourceQuick'] and v['info']==r['sourceInfo'] and
                ticket['quick']==r['slotQuick'] and ticket['info']==r['slotInfo'] and ticket['expected']==state['core'],
                'Slot identity or state')
        events = data(z.read(root+'events.json'))
        frames = data(z.read(root+'frames.json'))
        checked += len(frames)
        def selected(row):
            return all(row[k]==r[k] for k in ('source','reader','stage','series','case','species','owner','player'))
        recorded = list(filter(selected,samples))
        require(len(recorded)==len(frames),'Missing displayed frame')
        for actual, sample in zip(frames,recorded):
            require(actual['frame']==int(sample['frame']) and actual['label']==sample['label'] and
                    actual['current']==sample['player'] and actual['ready'] and
                    actual['subject']['topId']==sample['owner'] and actual['subject']['owner'] and
                    actual['player']['topId']==sample['player'] and actual['player']['owner'], 'Owner or frame mismatch')
        if local:
            action, = filter(selected,actions)
            ready = int(action['settledIndex'])
            press = int(action['lastInputIndex'])
            require(events[press]['kind']=='input' and events[ready]['kind']=='settled' and
                    events[ready]['current']==action['player'] and events[ready+1]['kind']=='checkpoint', 'Turn order')
            if action['attackIndex']:
                event = int(action['attackIndex'])
                attack = events[event]
                require(press<event<ready and attack['kind']=='attack' and attack['actor']==attack['current']==action['owner'] and
                        attack['target']==action['player'] and attack['action']==action['attackAction'] and
                        events[press]['tick']<=attack['tick']<=events[ready]['tick'], 'Wrong paid action')
            changes = list(filter(selected,damage))
            require(sum(int(x['loss']) for x in changes)==int(action['totalLoss']) and
                    sum(int(x['loss']) for x in changes if x['category']=='impact')==int(action['impactDamage']), 'Damage attribution')
            for change in changes:
                row=events[int(change['eventIndex'])]
                require(row['kind']=='damage' and row['target']==action['player'] and row['amount']==int(change['loss']), 'Damage event')
                if change['receiptIndex']:
                    sound=events[int(change['receiptIndex'])]
                    require(sound['kind']=='sound' and sound['action']==row['action']==action['attackAction'] and
                            sound['amount']==row['amount'], 'Impact receipt')
        stages=['control'] if local else ['import','reload']
        slot_frames=0
        for phase in stages:
            observation, = (h for h in holds if selected(h) and h['phase']==phase)
            rr=[f for f in frames if f['label'].startswith(phase+'-')]
            require(len(rr)==int(observation['frames'])>=8 and
                    rr[-1]['time']-rr[0]['time']>=.519999 and rr[-1]['frame']-rr[0]['frame']==len(rr)-1,
                    'Incomplete hold')
            require(all(f['strikes']==0 and f['pose'] is None and f['tick']==state['core']['tick'] and
                        f['hp']==state['core']['hp'] and f['energy']==state['core']['energy'] for f in rr),
                    'Turn or strike advanced')
            require([x['kind'] for x in events if x['phase']==phase]==['load','first','held'], 'Unexpected replay')
            for label in ('first','held'):
                require(data(z.read(root+phase+'-'+label+'-state.json'))==state,'Loaded state changed')
            slot_frames+=len(rr)
        require(data(z.read(root+('saved' if local else 'resaved')+'-state.json'))==state and
                int(r['frames'])==slot_frames,'Saved state changed')
        displayed+=slot_frames
    require(len(samples)==checked and sum(int(h['frames']) for h in holds)==displayed,'Totals')
    print('Verified',len(actions),'input records and',len(holds),'loads over',displayed,'held frames')
    print('Private Quick slot bytes and screenshots are absent. Their original hashes are recorded.')


def verify(path):
    files={}
    for line in (path/'SHA256.txt').read_text().splitlines():
        expected,name=line.split('  ',1)
        require(re.fullmatch(r'[A-Za-z0-9.-]+',name) and name not in files,'Invalid digest entry')
        payload=(path/name).read_bytes()
        require(digest(payload)==expected,'Digest mismatch for '+name)
        files[name]=payload
    require(all(link in files for link in re.findall(r'\]\(([^)]+)\)',files['README.md'].decode())), 'Unresolved link')
    with zipfile.ZipFile(io.BytesIO(files['Evidence.zip'])) as z:
        require(z.testzip() is None and len(z.namelist())==len(set(z.namelist())), 'Archive error')
        for name in z.namelist():
            require('..' not in name.split('/') and not name.startswith('/') and name.endswith(('.json','.csv','.txt')), 'Private file')
            require(not any(b in z.read(name) for b in (b'/' + b'Users/',b'.sav.gz',b'save-')), 'Private path')
        if 'Sources.json' in files:
            clocks(files,z)
        else:
            saves(files,z)


if __name__=='__main__':
    if len(sys.argv)<2:
        raise SystemExit('Provide one or more report directories')
    for arg in sys.argv[1:]:
        verify(Path(arg))

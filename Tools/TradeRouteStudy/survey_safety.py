"""Standalone isolated route-survey checks. Use --seeds 64 for a quick smoke run."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import csv
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import time
import xml.etree.ElementTree as ET

STUDY = Path(__file__).resolve().parent
ROOT = STUDY.parents[1]
RUNNER = ROOT / 'Tools/EditModeRunner'
ARCHIVE = ROOT / 'Docs/Verification/TradeRouteStudy/dispatch.csv'
TEST = 'CavesOfOoo.Tests.RouteStudyTests.Survey'


def build(out, env):
    for name in ('Program.cs', 'EditModeRunner.csproj', 'patch.py'):
        shutil.copy(RUNNER / name, out)
    shutil.copytree(RUNNER / 'Stubs', out / 'Stubs')
    sources = ['Dispatch.cs', 'RouteStudy.cs'] + sorted(p.name for p in STUDY.glob('SurveySafety*.cs'))
    for name in sources:
        shutil.copy(STUDY / name, out)
    (out / 'tests.props').write_text(
        '<Project><ItemGroup><Compile Include="$(RepoRoot)/Assets/Tests/EditMode/Gameplay/World/DensityLootCensusTests.cs"/>'
        f'<Compile Include="{";".join(sources)}"/></ItemGroup></Project>')
    with (out / 'build.log').open('w') as log:
        for cmd in ([sys.executable, 'patch.py'], ['dotnet', 'build', '-nologo', '-v', 'q']):
            subprocess.run(cmd, check=True, cwd=out, env=env, stdout=log, stderr=subprocess.STDOUT)


def require(condition, message):
    if not condition:
        raise RuntimeError(message)


def run(out, name, test, seeds, deliver=None, surveys=None):
    case = out / name
    case.mkdir()
    if surveys:
        for seed, masks in surveys.items():
            (case / f'{seed}.json').write_text(json.dumps(masks))
    env = dict(os.environ, COO_REPO=str(ROOT), COO_QUIET='1', STUDY_SEEDS=seeds, SURVEY_MODE=name,
               SURVEY_CHANNEL=str(out))
    with (case / 'runner.log').open('w') as log, subprocess.Popen(
        ['dotnet', out / 'bin/Debug/net8.0/EditModeRunner.dll', '--workers=1', '--result=test.xml',
         '--where', 'test == ' + TEST + test], cwd=case, env=env, stdout=log, stderr=subprocess.STDOUT
    ) as p:
        try:
            if deliver:
                end = time.monotonic() + 90
                while not (case / 'waiting').exists():
                    require(p.poll() is None and time.monotonic() < end, f'{name} failed to start')
                    time.sleep(.05)
                incoming = case / 'pending'
                incoming.write_text(json.dumps(deliver()))
                incoming.rename(case / 'input.json')
            require(p.wait() == 0, f'{name} failed, see {case}/runner.log')
        finally:
            if p.poll() is None:
                p.kill()
    tests = ET.parse(case / 'test.xml').findall('.//test-case')
    require(len(tests) == 1 and tests[0].get('fullname') == TEST + test and tests[0].get('result') == 'Passed',
            f'{name} expected exactly one passing {test} probe')
    print(f'{name} passed', flush=True)
    return case


def terrain(out, seeds, workers=1):
    rows = {}
    modes = ['forward', 'reverse', 'canonical']
    with ThreadPoolExecutor(max_workers=workers) as jobs:
        cases = {mode: jobs.submit(run,out,mode,'Terrain',seeds) for mode in modes}
    for mode in modes:
        case = cases[mode].result()
        data = [json.loads(line) for line in (case / 'terrain.jsonl').read_text().splitlines()]
        require([str(r['seed']) for r in data] == seeds.split(',') and all(r['mode'] == mode for r in data),
                f'{mode} seed set or role changed')
        rows[mode] = data
    errors = []
    for forward, reverse, canonical in zip(*rows.values()):
        keys = [m['zone'] for m in forward['masks']]
        require(len(set(keys)) == len(keys) > 1 and keys[::-1] == [m['zone'] for m in reverse['masks']],
                'reverse order control failed')
        for candidate in (forward,reverse):
            require(candidate['requiresOwner']==canonical['requiresOwner'], 'eligibility changed')
            def by_zone(row):
                return {m['zone']: m for m in row['masks']}
            a, b = by_zone(candidate), by_zone(canonical)
            diff = [k for k in sorted(a.keys() | b.keys()) if a.get(k) != b.get(k)]
            if diff or candidate['version'] != canonical['version']:
                errors.append([forward['seed'],candidate['mode'],diff])
    (out / 'differences.json').write_text(json.dumps(errors))
    require(not errors, f'terrain differences {errors[:3]}')
    return rows['forward']


def footprint(out, seeds, source):
    def measure(case, **kwargs):
        path = run(out,case,'Footprint',seeds,**kwargs)
        records = [json.loads(line) for line in (path / 'footprint.jsonl').read_text().splitlines()]
        require([str(r['seed']) for r in records] == seeds.split(',') + ['65','65']
                and [r['version'] for r in records[-2:]] == [8,9], 'missing wire controls')
        return records
    baseline = measure('footprint')
    if source:
        masks = {}
        for role in ['sentinel-', '']:
            require(json.loads((source / (role+'differences.json')).read_text()) == [], 'unverified survey')
            for line in (source / (role+'forward') / 'terrain.jsonl').read_text().splitlines():
                row = json.loads(line)
                masks[row['seed']] = row['masks']
        consumed = measure('surveyed',surveys=masks)
        for a,b in zip(baseline,consumed):
            require(all(a[k] == b[k] for k in ['seed','configured','ZoneID','cached','raised','version',
                        'wireBytes','ID','X','Y','Level']), f"save parity failed on {a['seed']}")


def geometry(out, seeds, archive):
    path = run(out,'geometry','Geometry',seeds)
    def index(rows):
        return {(r['seed'],r['service'],r['from'],r['to'],r['cargo'],r['return']):r for r in rows}
    with (path / 'geometry.csv').open() as f:
        rows = list(csv.DictReader(f))
    actual = index(rows)
    expected = index(r for r in archive if r['seed'] in seeds.split(','))
    require(len(rows) == len(actual) == 6*len(seeds.split(',')) and actual.keys() == expected.keys(),
            'missing service or seed')
    fields = ['shortSteps','shortExposure','plannedSteps','plannedExposure','receiver','counterExposure']
    delta = [(k, field, expected[k][field], actual[k][field]) for k in actual for field in fields
             if expected[k][field] != actual[k][field]]
    (out/'geometry-differences.json').write_text(json.dumps(delta,indent=2))
    print(f'{len(actual)} controls. {len(delta)} fields changed since archive.',flush=True)


def endpoints(out):
    for mode, count in [('start',0),('pair',2),('network',7)]:
        path = run(out,mode,'Endpoints','64')
        row = json.loads((path / 'endpoints.jsonl').read_text())
        require(len(row['towns']) == count and row['cached'] == count+1, f'unexpected {mode} endpoint count')


def report(out):
    """Condense a successful joint run. Keep raw per-cell digests and NUnit XML in the private directory."""
    def records(mode, stem):
        path = out / mode / (stem + '.jsonl')
        return [json.loads(line) for line in path.read_text().splitlines()]

    def digest(value):
        normalized = json.dumps(value,sort_keys=True,separators=(',',':')).encode()
        return hashlib.sha256(normalized).hexdigest()

    checks = {}
    for result in sorted(out.glob('*/test.xml')):
        cases = ET.parse(result).findall('.//test-case')
        require(len(cases)==1 and cases[0].get('result')=='Passed',f'failed probe {result.parent.name}')
        checks[result.parent.name] = cases[0].get('name')
    controls = {mode: json.loads((out/mode/'sentinel.json').read_text()) for mode in ('control','consume')}
    require(controls['control']==controls['consume'], 'live sentinel changed')
    live = json.loads(controls['control']['before'])
    live['visited'] = sum(live['visited'])
    evidence = {
        'revision': (out/'revision.txt').read_text().strip(),
        'passed': checks, 'liveBeforeInspection': live,
        'liveAndThirdShopDigest': {k:digest(v) for k,v in controls.items()},
        'sentinelDifferences': json.loads((out/'sentinel-differences.json').read_text()),
        'terrainDifferences': json.loads((out/'differences.json').read_text())
    }
    (out/'verification.json').write_text(json.dumps(evidence,indent=2)+'\n')

    with (out/'survey.csv').open('w', newline='') as f:
        writer = csv.writer(f,lineterminator='\n')
        writer.writerow(['seed','requested','cached','requiresOwner','unavailable','upper','retainedAfterUnload','landingCells',
                         'exposedCells','surveyMs','surveyBytes','maskDigest'])
        for row in records('forward','terrain'):
            masks = sorted(row['masks'],key=lambda m:m['zone'])
            unavailable = '|'.join(m['zone'] for m in masks if m['geometry'] is None)
            writer.writerow([row['seed'],len(masks),row['cached'],'|'.join(row['requiresOwner']),unavailable,row['raised'],row['retained'],
                             sum(m['landings'] for m in masks),sum(m['visibleThreats'] for m in masks),
                             round(row['millis'],2),row['allocated'],digest(masks)])
    with (out/'baseline.csv').open('w', newline='') as f:
        fields = ['seed','ZoneID','cached','raised','version','wireBytes','startMs','startBytes',
                  'saveMs','saveBytes','restoreMs','restoreBytes']
        writer = csv.writer(f,lineterminator='\n')
        writer.writerow(['case']+fields)
        for mode in ['footprint','start','pair','network']:
            for row in records(mode,'footprint' if mode=='footprint' else 'endpoints'):
                kind = ('configured' if row['configured'] else 'ordinary') if mode=='footprint' else mode
                writer.writerow([kind]+[round(row[k],2) if k.endswith('Ms') else row[k] for k in fields])
    print(f"Evidence in {out}/verification.json, survey.csv, baseline.csv and geometry/geometry.csv")


def sparse(out, seed):
    folder = out / ('seed-' + seed)
    folder.mkdir()
    (folder / 'bin').symlink_to(out / 'bin', target_is_directory=True)
    t = time.monotonic()
    with ThreadPoolExecutor(max_workers=1) as jobs:
        producer = jobs.submit(run,folder,'producer','Producer',seed)
        try:
            host = run(folder,'cold','Cold',seed)
        except Exception:
            (folder / 'abort').touch()
            raise
        producer.result()
    elapsed = (time.monotonic()-t)*1000
    oracle = run(folder,'oracle','Cold',seed)
    omit = run(folder,'omit','Omissions',seed)
    live = json.loads((host/'plan.json').read_text())
    full = json.loads((oracle/'plan.json').read_text())
    require(all(live[k] == full[k] for k in ['seed','weight','first']), 'world or load changed')
    details = {}
    for k in ['outward','back']:
        path = live.pop(k)
        actual = full.pop(k)
        require(path and actual and path['Success'] and actual['Success'], f'{seed} {k} held or refused')
        require(path == actual, f'{seed} {k} changed compared with full generation')
        details[k] = {**path, 'Steps':len(path['Steps'])-1}
    samples = []
    for i in range(live['requested']):
        answer = json.loads((folder/f'answer{i}').read_text())
        samples.append({k:v for k,v in answer.items() if k not in ['Out','Home']})
    omitted = [json.loads(line) for line in (omit/'omitted.jsonl').read_text().splitlines()]
    require(len(samples)==len(omitted)<=8, 'unexpected sample count')
    result = dict(elapsedMs=elapsed, live=live, full=full, **details, samples=samples, omitted=omitted)
    (folder/'result.json').write_text(json.dumps(result,indent=2)+'\n')
    print(seed,'validated',live['requested'],'samples in',round(elapsed),'ms',flush=True)


def founding(out, seed):
    folder = out / ('seed-' + seed)
    folder.mkdir()
    (folder / 'bin').symlink_to(out / 'bin', target_is_directory=True)
    results = {}
    for mode in ['control','founded','full']:
        path = run(folder,mode,'Founding',seed)
        results[mode] = json.loads((path/'founding.json').read_text())
    require(results['control']['road'] is None and
            results['founded']['road'] == results['full']['road'], 'different road')
    require(len({record.pop('third') for record in results.values()})==1, 'unrelated shop changed')
    for record in results.values():
        road = record.pop('road')
        if road:
            record['steps'] = [len(road[leg])-1 for leg in ['Outward','Home']]
            record['addresses'] = hashlib.sha256(json.dumps(road,sort_keys=True).encode()).hexdigest()
    (folder/'founding.json').write_text(json.dumps(results,indent=2)+'\n')
    print('Founding matched full generation on',seed,flush=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--seeds', help='comma-separated subset of the archive')
    parser.add_argument('--phase', choices=['03','04','both','11','17','founding','23','51'],default='both')
    parser.add_argument('--surveys', type=Path, help='completed 03 directory to consume on a separate 04 run')
    parser.add_argument('--workers', type=int, choices=(1,2,3), default=1,
                        help='concurrent isolated terrain processes, 1 for serial timings')
    args = parser.parse_args()
    with ARCHIVE.open() as f:
        archive = list(csv.DictReader(f))
    all_seeds = list(dict.fromkeys(row['seed'] for row in archive))
    require(len(all_seeds) == 32 and len(archive) == 192, 'archive incomplete')
    seeds = args.seeds or {'11':'64','17':'64,2026','founding':'64,2026','23':'64,1,10,16,20,1729'}.get(args.phase,','.join(all_seeds))
    selected = seeds.split(',')
    if args.phase in ('17','founding','23'):
        require(all(str(int(n))==n and -(2**31)<=int(n)<2**31 and int(n)!=0 for n in selected),'invalid seed')
    else:
        require(set(selected) <= set(all_seeds), 'invalid archive subset')
    require(len(selected)==len(set(selected)), 'duplicate seed')
    out = Path(tempfile.mkdtemp(prefix='trade-survey-',dir='/tmp'))
    print(out,flush=True)
    for filename, cmd in [('revision', ['git','rev-parse','HEAD']), ('changes', ['git','status','--short']),
                          ('runtime', ['dotnet','--info'])]:
        (out / (filename + '.txt')).write_bytes(subprocess.check_output(cmd,cwd=ROOT))
    build(out,dict(os.environ,COO_REPO=str(ROOT)))
    if args.phase == '51':
        case = run(out,'morrow','Morrow',seeds)
        rows = [json.loads(line) for line in (case / 'morrow.jsonl').read_text().splitlines()]
        require([str(r['seed']) for r in rows] == selected,'incomplete seed survey')
        fields = ['seed','mass','cords','Ordinary','Retained','Available','aTender','bTender','purse',
                  'spikes','localNeeds','workshops','found','hold','Requests','steps','back',
                  'actual','walk','risk','home','homeRisk','blocked','via','ownershipRequired']
        with (out/'candidate.csv').open('w',newline='') as f:
            writer = csv.DictWriter(f,fieldnames=fields,lineterminator='\n',extrasaction='ignore')
            writer.writeheader()
            for row in rows:
                writer.writerow(dict(row,via='|'.join(row['via']),ownershipRequired='|'.join(
                    zone for zone in row['via'] if zone in row['reserved'])))
        if '64' in selected:
            run(out,'commissions','MorrowContracts','64')
        print(f'Evidence in {out}/candidate.csv and, for seed 64, commissions/commissions.jsonl')
        return
    if args.phase == 'founding':
        for seed in selected:
            founding(out,seed)
        return
    if args.phase == '17':
        for seed in selected:
            sparse(out,seed)
        return
    if args.phase == '11':
        case = run(out,'walker','Walker',seeds)
        print((case/'walk.jsonl').read_text())
        return
    if args.phase == '23':
        case = run(out,'choices','Choices',seeds)
        print((case/'choices.jsonl').read_text())
        return
    if args.phase != '04':
        control = run(out,'control','Sentinel','65')
        live = run(out,'consume','Sentinel','65',lambda: terrain(out,'65')[0]['masks'])
        require(json.loads((control/'sentinel.json').read_text()) == json.loads((live/'sentinel.json').read_text()),
                'live state or unrelated shop changed')
        for name in ('forward','reverse','canonical','differences.json'):
            (out / name).rename(out / ('sentinel-' + name))
        terrain(out,seeds,args.workers)
        print('Survey parity observed',flush=True)
    if args.phase != '03':
        footprint(out,seeds,out if args.phase == 'both' else args.surveys)
        endpoints(out)
        geometry(out,seeds,archive)
        if args.phase == 'both':
            report(out)


if __name__ == '__main__':
    main()

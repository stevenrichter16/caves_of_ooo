"""Iteration 01. Run with python3 Tools/TradeRouteStudy/generation.py from any directory."""
import copy
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET

STUDY = Path(__file__).resolve().parent
ROOT = STUDY.parents[1]
RUNNER = ROOT / 'Tools/EditModeRunner'
TEST = 'CavesOfOoo.Tests.RouteStudyTests.ReviewGeneration'


def build(out, env):
    for name in ('Program.cs', 'EditModeRunner.csproj', 'patch.py'):
        shutil.copy(RUNNER / name, out)
    shutil.copytree(RUNNER / 'Stubs', out / 'Stubs')
    for name in ('Dispatch.cs', 'RouteStudy.cs', 'GenerationProbe.cs'):
        shutil.copy(STUDY / name, out)
    (out / 'tests.props').write_text(
        '<Project><ItemGroup><Compile Include="$(RepoRoot)/Assets/Tests/EditMode/Gameplay/World/DensityLootCensusTests.cs"/>'
        '<Compile Include="RouteStudy.cs;Dispatch.cs;GenerationProbe.cs"/></ItemGroup></Project>')
    with (out / 'build.log').open('w') as log:
        for cmd in ([sys.executable, 'patch.py'], ['dotnet', 'build', '-nologo', '-v', 'q']):
            subprocess.run(cmd, check=True, cwd=out, env=env, stdout=log, stderr=subprocess.STDOUT)


def run(out, name, extra=0, early=0):
    case = out / name
    case.mkdir()
    env = dict(os.environ, COO_REPO=str(ROOT), COO_QUIET='1', EXTRA_PORTER=str(extra), EARLY_TOWN=str(early))
    with (case / 'runner.log').open('w') as log:
        subprocess.run(['dotnet', out / 'bin/Debug/net8.0/EditModeRunner.dll', '--workers=1',
                        '--result=test.xml', '--where', 'test == ' + TEST],
                       check=True, cwd=case, env=env, stdout=log, stderr=subprocess.STDOUT)
    tests = ET.parse(case / 'test.xml').findall('.//test-case')
    if len(tests) != 1 or tests[0].get('fullname') != TEST or tests[0].get('result') != 'Passed':
        raise RuntimeError(f'{name}: expected exactly one passing generation probe')
    result = json.loads((case / 'generation.json').read_text())
    if (result['extra'], result['early']) != (bool(extra), bool(early)):
        raise RuntimeError(f'{name}: perturbation missing')
    return result['observed']


def compare(left, right):
    return {key: [left.get(key), right.get(key)] for key in sorted(left.keys() | right.keys())
            if left.get(key) != right.get(key)}


def main():
    out = Path(tempfile.mkdtemp(prefix='trade-generation-'))
    print(out, flush=True)
    for filename, cmd in [('revision', ['git', 'rev-parse', 'HEAD']), ('changes', ['git', 'status', '--short']),
                          ('runtime', ['dotnet', '--info'])]:
        (out / (filename + '.txt')).write_bytes(subprocess.check_output(cmd, cwd=ROOT))
    build(out, dict(os.environ, COO_REPO=str(ROOT)))
    base = run(out, 'baseline')
    cases = {'extra': (1, 0), 'early': (0, 1)}
    observations = {key: run(out, key, *flags) for key, flags in cases.items()}
    if compare(base, run(out, 'repeat')):
        raise RuntimeError('Unstable baseline')
    for field in ['units', 'ink']:
        control = copy.deepcopy(base)
        vial = next(i for i in control['stock'] if i['ink'] is not None)
        vial[field] += 1
        if set(compare(base, control)) != {'stock'}:
            raise RuntimeError('Missed ' + field + ' control')
    differences = {}
    for key, snapshot in observations.items():
        delta = compare(base, snapshot)
        if delta:
            if compare(snapshot, run(out, key + '-repeat', *cases[key])):
                raise RuntimeError('Unstable perturbation ' + key)
            differences[key] = delta
        print(key, 'changed', list(delta))
    (out / 'differences.json').write_text(json.dumps(differences, indent=2))
    print('Controls detected. ' + ('Repeatable drift.' if differences else 'Parity observed.'))
    return 1 if differences else 0


if __name__ == '__main__':
    try:
        sys.exit(main())
    except (OSError, subprocess.CalledProcessError, RuntimeError, ValueError, ET.ParseError) as error:
        print(f'Inconclusive: {error}', file=sys.stderr)
        sys.exit(2)

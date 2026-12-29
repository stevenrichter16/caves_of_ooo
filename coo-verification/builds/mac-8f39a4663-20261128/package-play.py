import hashlib
import json
import os
import plistlib
import shutil
import signal
import subprocess
import sys
import time
from pathlib import Path

run = Path(__file__).resolve().parent
app = run / 'CavesOfOoo.app'
identity = plistlib.loads((app / 'Contents/Info.plist').read_bytes())
executable = app / 'Contents/MacOS' / identity['CFBundleExecutable']
domain = identity['CFBundleIdentifier']
support = Path('/Users/steven/Library/Application Support')
normal_roots = (support / 'DefaultCompany/caves-of-ooo/Saves', support / domain / 'Saves')
fixture = Path('/Users/steven/coo-verification/runs/OlderdeepLampReadout20261128/archives/OlderdeepAdjacentLamp')
archive = json.loads((fixture / 'receipt.json').read_text())
private = run / 'private-home'
private_slot = private / 'Library/Application Support' / domain / 'Saves' / archive['game']


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def pins(root):
    return {str(file.relative_to(root)): digest(file) for file in sorted(root.rglob('*')) if file.is_file()}


def prefs(name, env=None):
    result = subprocess.run(['defaults', 'export', name, '-'], capture_output=True, env=env)
    return None if result.returncode else plistlib.loads(result.stdout)


def save_state():
    return {str(root): pins(root) for root in normal_roots}


def player_ids():
    check = subprocess.run(['pgrep', '-x', executable.name], capture_output=True, text=True)
    assert check.returncode in (0, 1), check.stderr
    return [int(pid) for pid in check.stdout.splitlines()]


def build_pins():
    build = json.loads((run / 'build-report.json').read_text())
    inputs = json.loads((run / 'input-pins.json').read_text())
    assert build['commit'] == inputs['commit'] and build['result'] == 'Succeeded' and build['errors'] == 0
    staging = Path(inputs['project'])
    changed = [name for name, expected in inputs['pins'].items()
               if not (staging / name).is_file() or digest(staging / name) != expected]
    assert not [name for name in changed if name.startswith('Assets/Scripts/') and name.endswith('.cs')], changed
    assert all(pins(Path(old)) == previous for old, previous in inputs['retainedApps'].items())
    files = pins(app)
    binaries = {}
    for name in files:
        candidate = app / name
        with candidate.open('rb') as stream:
            head = stream.read(4)
        if head in (bytes.fromhex('cafebabe'), bytes.fromhex('cafebabf'), bytes.fromhex('cffaedfe'), bytes.fromhex('feedfacf')):
            arch = subprocess.check_output(['lipo', '-archs', str(candidate)], text=True).split()
            assert set(arch) == {'x86_64', 'arm64'}, (candidate, arch)
            binaries[name] = arch
    assert len(files) == 186 and len(binaries) == 6, (len(files), binaries)
    summary = {'build': build, 'committedInputs': inputs['committedInputs'],
               'stagingImportChanges': changed, 'inputManifestSha256': digest(run / 'input-pins.json'),
               'appFiles': files, 'universalBinaries': binaries,
               'retainedAppFiles': {name: len(files) for name, files in inputs['retainedApps'].items()}}
    (run / 'package-pins.json').write_text(json.dumps(summary, indent=2) + '\n')
    print(json.dumps({'appFiles': len(files), 'universalBinaries': len(binaries), 'stagingImportChanges': len(changed)}), flush=True)


def launch(label):
    assert not player_ids(), 'Another standalone player is active'
    assert (run / 'package-pins.json').is_file()
    if not private.exists():
        private_slot.mkdir(parents=True)
        original = Path(archive['archive'])
        for name, expected in archive['files'].items():
            assert digest(original / name) == expected
            shutil.copyfile(original / name, private_slot / name)
        assert pins(private_slot) == archive['files']
        state = save_state()
        (run / 'normal-saves-before.json').write_text(json.dumps(state, indent=2) + '\n')
        for name in (domain, 'unity.DefaultCompany.caves-of-ooo'):
            if (data := prefs(name)) is not None:
                (run / (name + '-initial.plist')).write_bytes(plistlib.dumps(data))
        (run / 'player-plist-before.json').write_text(json.dumps({
            str(path): digest(path) for name in (domain, 'unity.DefaultCompany.caves-of-ooo')
            if (path := Path('/Users/steven/Library/Preferences') / f'{name}.plist').is_file()}))
    assert save_state() == json.loads((run / 'normal-saves-before.json').read_text())
    env = dict(os.environ, CFFIXED_USER_HOME=str(private))
    log = run / f'player-{label}.log'
    assert not log.exists()
    protected = [str(root) for root in normal_roots]
    protection = ' '.join(f'(subpath {json.dumps(path)})' for path in protected)
    profile = f'(version 1)(allow default)(deny file-write* {protection})(deny file-read-data {protection})'
    command = ['/usr/bin/sandbox-exec', '-p', profile, str(executable), '-logFile', str(log),
               '-screen-fullscreen', '0', '-screen-width', '1440', '-screen-height', '900']
    with (run / f'player-{label}-stdout.log').open('xb') as stream:
        process = subprocess.Popen(command, env=env, stdin=subprocess.DEVNULL, stdout=stream,
                                   stderr=subprocess.STDOUT, start_new_session=True)
    receipt = {'pid': process.pid, 'executable': str(executable), 'log': str(log), 'label': label,
               'startPrivateSave': pins(private_slot), 'normalRootsDenied': protected, 'privateHome': str(private)}
    (run / f'process-{label}.json').write_text(json.dumps(receipt, indent=2) + '\n')
    for _ in range(100):
        if process.poll() is not None:
            raise RuntimeError(f'Player quit with {process.returncode}; see {log}')
        if log.is_file() and '[Bootstrap] DONE.' in log.read_text(errors='replace'):
            assert player_ids() == [process.pid]
            print(json.dumps({'pid': process.pid, 'private': str(private), 'booted': label}), flush=True)
            return
        time.sleep(0.2)
    raise RuntimeError(f'Player startup timed out; see {log}')


def stop(label):
    receipt = json.loads((run / f'process-{label}.json').read_text())
    pid = receipt['pid']
    if not player_ids():
        return
    assert player_ids() == [pid]
    command = subprocess.check_output(['ps', '-p', str(pid), '-o', 'command='], text=True).strip()
    assert command.startswith(str(executable) + ' '), command
    os.kill(pid, signal.SIGTERM)
    for _ in range(80):
        if not player_ids():
            return
        time.sleep(0.15)
    raise RuntimeError('Owned player did not exit')


def preservation():
    assert not player_ids()
    original_saves = json.loads((run / 'normal-saves-before.json').read_text())
    assert save_state() == original_saves
    preference_files = json.loads((run / 'player-plist-before.json').read_text())
    preference_bytes = {name: Path(name).is_file() and digest(Path(name)) == saved
                        for name, saved in preference_files.items()}
    all_prefs = {}
    for name in (domain, 'unity.DefaultCompany.caves-of-ooo'):
        original = run / (name + '-initial.plist')
        assert prefs(name) == (plistlib.loads(original.read_bytes()) if original.is_file() else None)
        all_prefs[name] = True
    published = json.loads((run / 'package-pins.json').read_text())
    assert pins(app) == published['appFiles']
    input_record = json.loads((run / 'input-pins.json').read_text())
    assert all(pins(Path(previous)) == files for previous, files in input_record['retainedApps'].items())
    fixture_unchanged = pins(Path(archive['archive'])) == archive['files']
    assert fixture_unchanged
    status = {'normalSaveFiles': sum(len(files) for files in original_saves.values()),
              'normalSaveRoots': list(original_saves), 'normalPrefsIdentical': all_prefs,
              'pinnedNormalPreferenceFilesMatchBytes': preference_bytes, 'playerStopped': True,
              'privateFixtureUnchanged': fixture_unchanged, 'privateSlotAfter': pins(private_slot),
              'publishedAppAndRetainedAppsExact': True}
    (run / 'preservation.json').write_text(json.dumps(status, indent=2) + '\n')
    print(json.dumps(status), flush=True)


if sys.argv[1] == 'verify':
    build_pins()
elif sys.argv[1] == 'launch':
    launch(sys.argv[2])
elif sys.argv[1] == 'stop':
    stop(sys.argv[2])
elif sys.argv[1] == 'preserve':
    preservation()

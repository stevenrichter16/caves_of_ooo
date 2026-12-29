import hashlib
import json
import os
import subprocess
import sys
from pathlib import Path

source = Path('/Users/steven/caves-of-ooo')
project = Path('/Users/steven/coo-verification/mac-82f5cc2df-20261127')
output = Path(__file__).resolve().parent
commit = sys.argv[1]
old_commit = '2530927765f6d7d7a364a6f968865293d20315f3'
input_roots = ('ArtSource', 'Assets', 'Packages', 'ProjectSettings')
harness_name = 'Assets/Editor/CodexCandidateBuild.cs'
retained = (
    output.parent / 'mac-253092776-20261129/CavesOfOoo.app',
    output.parent / 'mac-af1f75988-20261129/CavesOfOoo.app',
    output.parent / 'mac-33073a09c-20261129/CavesOfOoo.app',
    output.parent / 'mac-f76ccd97f-20261129/CavesOfOoo.app',
    output.parent / 'mac-8edd824df-20261129/CavesOfOoo.app',
    output.parent / 'mac-46b7acebb-20261129/CavesOfOoo.app',
    output.parent / 'mac-374687411-20261129/CavesOfOoo.app',
    output.parent / 'mac-44b75045e-20261129/CavesOfOoo.app',
    output.parent / 'mac-a4da8c27c-20261129/CavesOfOoo.app',
    output.parent / 'mac-7477468e0-20261129/CavesOfOoo.app',
    output.parent / 'mac-f7fa2cab1-20261129/CavesOfOoo.app',
    output.parent / 'mac-5f370b7ed-20261129/CavesOfOoo.app',
    output.parent / 'mac-85c520911-20261129/CavesOfOoo.app',
    output.parent / 'mac-acb0c547c-20261129/CavesOfOoo.app',
    output.parent / 'mac-c216af284-20261128/CavesOfOoo.app',
    output.parent / 'mac-3ed7a8f01-20261128/CavesOfOoo.app',
    output.parent / 'mac-c44ef523d-20261128/CavesOfOoo.app',
    output.parent / 'mac-1f4f786c5-20261128/CavesOfOoo.app',
    output.parent / 'mac-ab8045104-20261128/CavesOfOoo.app',
    output.parent / 'mac-84dc52508-20261128/CavesOfOoo.app',
    output.parent / 'mac-cbfd12321-20261128/CavesOfOoo.app',
    output.parent / 'mac-e03f1ece8-20261128/CavesOfOoo.app',
    output.parent / 'mac-872128afc-20261128/CavesOfOoo.app',
    output.parent / 'mac-8f39a4663-20261128/CavesOfOoo.app',
    output.parent / 'mac-4102a2fb1-20261128/CavesOfOoo.app',
    output.parent / 'mac-a6534b3a2-20261128/CavesOfOoo.app',
    output.parent / 'mac-af2414486-20261128/CavesOfOoo.app',
    output.parent / 'mac-7a13bf458-20261128/CavesOfOoo.app',
    output.parent / 'mac-2af18031c-20261128/CavesOfOoo.app',
    output.parent / 'mac-fd6579219-20261128/CavesOfOoo.app',
    output.parent / 'mac-2e98519f4-20261127/CavesOfOoo.app',
    output.parent / 'mac-2c4931acc-20261127/CavesOfOoo.app',
    output.parent / 'mac-9dae6a99c-20261127/CavesOfOoo.app',
    source / 'Builds/Verification/2026-11-17-machines-c600701d0-current/CavesOfOoo.app',
)


def git(*args):
    return subprocess.check_output(['git', *args], cwd=source)


def paths_in(root):
    return {str(path.relative_to(root)) for section in input_roots
            for path in (root / section).rglob('*') if path.is_file()}


def sha(data):
    return hashlib.sha256(data).hexdigest()


def blob_id(data):
    return hashlib.sha1(f'blob {len(data)}\0'.encode() + data).hexdigest()


assert not (project / 'Temp/UnityLockfile').exists()
assert not (project / 'Library/EditorInstance.json').exists()
assert not (output / 'CavesOfOoo.app').exists()
assert git('rev-parse', 'HEAD', 'origin/main').decode().splitlines() == [commit, commit]
work = git('ls-tree', '-rz', commit, '--', *input_roots).decode().split('\0')
expected = {}
for line in filter(None, work):
    header, name = line.split('\t')
    mode, kind, identity = header.split()
    assert kind == 'blob' and mode in ('100644', '100755'), (name, mode, kind)
    expected[name] = (identity, mode)
assert len(expected) >= 32284, len(expected)
allowed_extra = {harness_name, harness_name + '.meta', 'ProjectSettings/Packages/com.unity.probuilder/Settings.json'}
extra = paths_in(project) - expected.keys()
assert extra <= allowed_extra, sorted(extra)

staged = {}
replaced = []
for name, (identity, mode) in expected.items():
    path = project / name
    content = path.read_bytes() if path.is_file() else None
    if content is None or blob_id(content) != identity:
        content = git('cat-file', 'blob', identity)
        assert blob_id(content) == identity, name
        path.parent.mkdir(parents=True, exist_ok=True)
        temporary = path.with_name(path.name + '.coo-stage')
        temporary.write_bytes(content)
        temporary.chmod(0o755 if mode == '100755' else 0o644)
        os.replace(temporary, path)
        replaced.append(name)
    staged[name] = sha(content)

harness = project / harness_name
original = harness.read_text()
old_destination = output.parent / 'mac-253092776-20261129'
assert original.count(str(old_destination)) == 2 and original.count(old_commit) == 1
harness.write_text(original.replace(str(old_destination), str(output)).replace(old_commit, commit))
previous = {}
for app in retained:
    assert app.is_dir(), app
    previous[str(app)] = {str(path.relative_to(app)): sha(path.read_bytes())
                          for path in sorted(app.rglob('*')) if path.is_file()}
    assert len(previous[str(app)]) > 100, app
result = {'commit': commit, 'project': str(project), 'committedInputs': len(staged),
          'pins': staged, 'updatedStagingInputs': replaced, 'extraInputs': sorted(extra),
          'harnessSha256': sha(harness.read_bytes()), 'retainedApps': previous}
(output / 'input-pins.json').write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps({'commit': commit, 'staged': len(staged), 'replaced': len(replaced),
                  'retainedAppFiles': [len(value) for value in previous.values()]}), flush=True)

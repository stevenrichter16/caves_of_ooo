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
old_commit = '2593f3673c5d3c731cb47ce4f383860faa921b00'
input_roots = ('ArtSource', 'Assets', 'Packages', 'ProjectSettings')
harness_name = 'Assets/Editor/CodexCandidateBuild.cs'
retained = (
    output.parent / 'mac-posy-bench-menu-20261130/CavesOfOoo.app',
    output.parent / 'mac-c-menu-ground-distil-20261130/CavesOfOoo.app',
    output.parent / 'mac-gleaners-pack-one-20261130/CavesOfOoo.app',
    output.parent / 'mac-second-bowl-camp-box-20261130/CavesOfOoo.app',
    output.parent / 'mac-c-menu-choices-final-20261130/CavesOfOoo.app',
    output.parent / 'mac-c-menu-choices-20261130/CavesOfOoo.app',
    output.parent / 'mac-c-menu-fire-20261130/CavesOfOoo.app',
    output.parent / 'mac-tine-field-stakes-20261130/CavesOfOoo.app',
    output.parent / 'mac-c-menu-fill-pump-pickup-20261130/CavesOfOoo.app',
    output.parent / 'mac-wellmeet-ballast-20261130/CavesOfOoo.app',
    output.parent / 'mac-c-menu-hearth-20261130/CavesOfOoo.app',
    output.parent / 'mac-leather-patch-20261130/CavesOfOoo.app',
    output.parent / 'mac-c-menu-20261130/CavesOfOoo.app',
    output.parent / 'mac-mixed-lamp-oil-20261130/CavesOfOoo.app',
    output.parent / 'mac-peat-box-bake-20261130/CavesOfOoo.app',
    output.parent / 'mac-second-bowl-handoff-20261130/CavesOfOoo.app',
    output.parent / 'mac-f5ea95cf-20261130/CavesOfOoo.app',
    output.parent / 'mac-a9180119-20261130/CavesOfOoo.app',
    output.parent / 'mac-ea88c2ef-20261130/CavesOfOoo.app',
    output.parent / 'mac-55c03bd9-20261130/CavesOfOoo.app',
    output.parent / 'mac-b6cda298-20261130/CavesOfOoo.app',
    output.parent / 'mac-6a1c4249-20261130/CavesOfOoo.app',
    output.parent / 'mac-e270beeb-20261129/CavesOfOoo.app',
    output.parent / 'mac-71a32058-20261129/CavesOfOoo.app',
    output.parent / 'mac-cbd04664-20261129/CavesOfOoo.app',
    output.parent / 'mac-85eea810-20261129/CavesOfOoo.app',
    output.parent / 'mac-ed94d537-20261129/CavesOfOoo.app',
    output.parent / 'mac-faster-porter-20261129/CavesOfOoo.app',
    output.parent / 'mac-4d4b7545f-20261129/CavesOfOoo.app',
    output.parent / 'mac-0b8d244f0-20261129/CavesOfOoo.app',
    output.parent / 'mac-1d7497cb3-20261129/CavesOfOoo.app',
    output.parent / 'mac-7861fcfa3-20261129/CavesOfOoo.app',
    output.parent / 'mac-99d8eb66d-20261129/CavesOfOoo.app',
    output.parent / 'mac-a24082817-20261129/CavesOfOoo.app',
    output.parent / 'mac-3f5a412c1-20261129/CavesOfOoo.app',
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
assert git('rev-parse', 'HEAD', 'origin/main').decode().splitlines() == [commit, 'ac0c33068a0d89f3272054452318749fa3a47b63']
work = git('ls-tree', '-rz', commit, '--', *input_roots).decode().split('\0')
expected = {}
for line in filter(None, work):
    header, name = line.split('\t')
    mode, kind, identity = header.split()
    assert kind == 'blob' and mode in ('100644', '100755'), (name, mode, kind)
    expected[name] = (identity, mode)
assert len(expected) >= 32284, len(expected)
allowed_extra = {harness_name, harness_name + '.meta',
    'Assets/Editor/CodexCMenuFireAudit.cs', 'Assets/Editor/CodexCMenuFireAudit.cs.meta', 'ProjectSettings/Packages/com.unity.probuilder/Settings.json'}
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
old_destination = output.parent / 'mac-posy-bench-menu-20261130'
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

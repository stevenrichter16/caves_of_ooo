set -eu
build_commit="$1"
run_dir=/Users/steven/coo-verification/runs/SledExactReleaseAudit20261201
project_dir=/Users/steven/coo-verification/mac-82f5cc2df-20261127
package=/Users/steven/coo-verification/builds/mac-loaded-sled-audit-20261201
test ! -e "$project_dir/Temp/UnityLockfile"
mkdir "$package"
python3 - "$build_commit" "$project_dir" "$package" "$run_dir" <<'PY'
from pathlib import Path
import hashlib, json, subprocess, sys
commit, clone, package, work = sys.argv[1:]
clone, package, work = Path(clone), Path(package), Path(work)
previous = package.with_name('mac-courtesy-station-audit-20261201')
pins = json.loads((previous / 'input-pins.json').read_text())
prior = pins['commit']
changed = subprocess.check_output(['git','diff','--name-only',prior,commit,'--','Assets','ProjectSettings','Packages','ArtSource'],text=True).splitlines()
assert changed, (prior, commit)
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
for name in changed:
    item = subprocess.check_output(['git','show',f'{commit}:{name}'])
    digest = hashlib.sha256(item).hexdigest()
    assert sha(clone / name) == digest, name
    pins['pins'][name] = digest
for name, expected in pins['pins'].items():
    if name.startswith('Assets/Scripts/') and name.endswith('.cs'):
        assert sha(clone / name) == expected, name
baseline_app = previous / 'CavesOfOoo.app'
pins['retainedApps'][str(baseline_app)] = {str(f.relative_to(baseline_app)): sha(f) for f in sorted(baseline_app.rglob('*')) if f.is_file()}
harness = clone / 'Assets/Editor/CodexCandidateBuild.cs'
text = harness.read_text()
assert str(previous) in text and prior in text
text = text.replace(str(previous), str(package)).replace(prior, commit)
text = text.replace('        PlayerSettings.SetArchitecture', '        CodexSledFixture.Run();\n        PlayerSettings.SetArchitecture')
harness.write_text(text)
fixture = work / 'CodexSledFixture.cs'
target = clone / 'Assets/Editor/CodexSledFixture.cs'
assert not target.exists()
target.write_text(fixture.read_text().replace('        EditorApplication.Exit(0);\n', ''))
pins.update(commit=commit, committedInputs=len(pins['pins']), updatedStagingInputs=len(changed),
    harnessSha256=sha(harness), privateFixtureEditorOnly={'path': str(target), 'sha256': sha(target)})
(package / 'input-pins.json').write_text(json.dumps(pins,indent=2)+'\n')
PY
ulimit -n 16384
CFFIXED_USER_HOME=/Users/steven/coo-verification/runs/MeasuredInk20261201/editor-user-home /Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -projectPath "$project_dir" -buildTarget StandaloneOSX -executeMethod CodexCandidateBuild.Run -quit -logFile "$run_dir/loaded-sled-build.log"
app="$package/CavesOfOoo.app"
codesign --force --deep --sign - "$app"
codesign --verify --deep --strict "$app"
exe_name=$(/usr/libexec/PlistBuddy -c 'Print CFBundleExecutable' "$app/Contents/Info.plist")
lipo -archs "$app/Contents/MacOS/$exe_name"

#!/bin/bash
set -euo pipefail
cd /Users/steven/caves-of-ooo
release=$(git rev-parse HEAD)
test "$release" = "$(git ls-remote origin refs/heads/main | cut -f1)"
out="/Users/steven/coo-verification/builds/mac-${release:0:9}-20261129"
prior=/Users/steven/coo-verification/builds/mac-46b7acebb-20261129
scratch=/Users/steven/coo-verification/runs/LoadingGuardChoices20261129
stage=/Users/steven/coo-verification/mac-82f5cc2df-20261127
test ! -d "$out/CavesOfOoo.app"
mkdir -p "$out/fixture"
cp "$scratch/stage.py" "$out/stage.py"
cp "$prior/package-play.py" "$prior/packaged_ui.py" "$prior/route-input" "$prior/recognize.swift" "$prior/restore-play-preferences.py" "$out/"
python3 "$out/stage.py" "$release"
archive=/Users/steven/coo-verification/runs/LoadingGuardChoices20261129/held-archive
export COO_CARRIER_FIXTURE_SOURCE="$archive/c6079358f8fc4e4d83fd8416612932e3/Quick.sav.gz"
export COO_CARRIER_FIXTURE_TARGET="$out/fixture/Quick.sav.gz"
python3 - "$stage" "$scratch" <<'STAGE'
from pathlib import Path
import sys
harness = Path(sys.argv[1]) / 'Assets/Editor/CodexCandidateBuild.cs'
source = harness.read_text()
before = '    private static void WriteCarrierFixture()'
assert source.count(before) == 1
harness.write_text(source.split(before)[0] + (Path(sys.argv[2]) / 'FixtureMethod.txt').read_text() + '\n}\n')
STAGE
/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath "$stage" -buildTarget StandaloneOSX -executeMethod CodexCandidateBuild.Run -logFile "$out/editor-build.log"
python3 - "$archive" "$out" <<'FIXTURE'
from pathlib import Path
import hashlib,json,shutil,sys
original,out = map(Path,sys.argv[1:])
a=json.loads((original/'receipt.json').read_text())
source=Path(a['archive'])
assert all(hashlib.sha256((source/name).read_bytes()).hexdigest()==sha for name,sha in a['files'].items())
shutil.copyfile(source/'Quick.json',out/'fixture/Quick.json')
a['archive']=str(out/'fixture')
a['files']={name:hashlib.sha256((out/'fixture'/name).read_bytes()).hexdigest() for name in ('Quick.json','Quick.sav.gz')}
(out/'fixture/receipt.json').write_text(json.dumps(a,indent=2)+'\n')
FIXTURE
cd "$out"
codesign --verify --deep --strict CavesOfOoo.app
python3 package-play.py verify

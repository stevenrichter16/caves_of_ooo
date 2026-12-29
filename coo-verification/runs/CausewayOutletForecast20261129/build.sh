#!/bin/bash
set -euo pipefail
cd /Users/steven/caves-of-ooo
release=$(git rev-parse HEAD)
test "$release" = "$(git ls-remote origin refs/heads/main | cut -f1)"
out="/Users/steven/coo-verification/builds/mac-${release:0:9}-20261129"
prior=/Users/steven/coo-verification/builds/mac-8edd824df-20261129
scratch=/Users/steven/coo-verification/runs/CausewayOutletForecast20261129
stage=/Users/steven/coo-verification/mac-82f5cc2df-20261127
test ! -d "$out/CavesOfOoo.app"
mkdir -p "$out/fixture"
cp "$scratch/stage.py" "$out/stage.py"
cp "$prior/package-play.py" "$prior/packaged_ui.py" "$prior/route-input" "$prior/recognize.swift" "$prior/restore-play-preferences.py" "$out/"
python3 "$out/stage.py" "$release"
archive="$scratch/before-bite"
python3 - "$stage" <<'STAGE'
from pathlib import Path
import sys
harness = Path(sys.argv[1]) / 'Assets/Editor/CodexCandidateBuild.cs'
source = harness.read_text()
before = '    private static void WriteCarrierFixture()'
assert source.count(before) == 1
source = source.split(before)[0].replace('        try { WriteCarrierFixture(); }\n        catch (Exception error) { Debug.LogWarning("[CarrierFixture] " + error); }\n','')
harness.write_text(source + '}\n')
STAGE
/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath "$stage" -buildTarget StandaloneOSX -executeMethod CodexCandidateBuild.Run -logFile "$out/editor-build.log"
cp "$archive/receipt.json" "$out/fixture/receipt.json"
cd "$out"
codesign --verify --deep --strict CavesOfOoo.app
python3 package-play.py verify

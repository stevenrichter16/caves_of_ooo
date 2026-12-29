#!/bin/bash
set -euo pipefail
cd /Users/steven/caves-of-ooo
release=$(git rev-parse HEAD)
test "$release" = "$(git ls-remote origin refs/heads/main | cut -f1)"
out="/Users/steven/coo-verification/builds/mac-${release:0:9}-20261129"
prior=/Users/steven/coo-verification/builds/mac-253092776-20261129
scratch=/Users/steven/coo-verification/runs/TrapToBox20261129
stage=/Users/steven/coo-verification/mac-82f5cc2df-20261127
test ! -d "$out/CavesOfOoo.app"
mkdir -p "$out/fixture"
cp "$scratch/stage.py" "$out/stage.py"
cp "$prior/package-play.py" "$prior/packaged_ui.py" "$prior/route-input" "$prior/recognize.swift" "$prior/restore-play-preferences.py" "$out/"
python3 "$out/stage.py" "$release"
/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath "$stage" -buildTarget StandaloneOSX -executeMethod CodexCandidateBuild.Run -logFile "$out/editor-build.log"
cp "$scratch/fixture/receipt.json" "$out/fixture/receipt.json"
cp "$scratch/restore-play-preferences.py" "$out/restore-play-preferences.py"
cd "$out"
codesign --verify --deep --strict CavesOfOoo.app
python3 package-play.py verify

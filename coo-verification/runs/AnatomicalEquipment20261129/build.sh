#!/usr/bin/env bash
set -euo pipefail
cd /Users/steven/caves-of-ooo
release=$(git rev-parse HEAD)
test "$release" = "$(git ls-remote origin refs/heads/main | cut -f1)"
project_path=/Users/steven/coo-verification/mac-82f5cc2df-20261127
previous=/Users/steven/coo-verification/builds/mac-3f5a412c1-20261129
output="/Users/steven/coo-verification/builds/mac-${release:0:9}-20261129"
test ! -d "$output"
mkdir "$output"
python3 - "$previous/stage.py" "$output/stage.py" <<'PY'
from pathlib import Path
import sys
stage = Path(sys.argv[1]).read_text().replace(
    "old_commit = '06e8aa4c4407e91fb5b3e9ead6dd5c4b30ff8ecf'", "old_commit = '3f5a412c1d45b89b593ac427be79b8cb74451b59'").replace(
    "old_destination = output.parent / 'mac-06e8aa4c4-20261129'", "old_destination = output.parent / 'mac-3f5a412c1-20261129'").replace(
    "    output.parent / 'mac-253092776-20261129/CavesOfOoo.app',", "    output.parent / 'mac-3f5a412c1-20261129/CavesOfOoo.app',")
Path(sys.argv[2]).write_text(stage)
PY
ulimit -n 16384
python3 "$output/stage.py" "$release"
/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath "$project_path" -buildTarget StandaloneOSX -executeMethod CodexCandidateBuild.Run -logFile "$output/editor-build.log"
codesign --verify --deep --strict "$output/CavesOfOoo.app"
/usr/bin/lipo -archs "$output/CavesOfOoo.app/Contents/MacOS/$(/usr/libexec/PlistBuddy -c 'Print CFBundleExecutable' "$output/CavesOfOoo.app/Contents/Info.plist")"
python3 - "$output/build-report.json" <<'PY'
import json, sys
r = json.load(open(sys.argv[1]))
print({k:r[k] for k in ('commit','result','errors','warnings','bytes','seconds')})
PY
printf '%s\n' "$output"

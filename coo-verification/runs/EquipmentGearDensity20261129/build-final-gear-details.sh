#!/usr/bin/env bash
set -euo pipefail
cd /Users/steven/caves-of-ooo
release=$(git rev-parse HEAD)
test "$release" = "$(git ls-remote origin refs/heads/main | cut -f1)"
project_path=/Users/steven/coo-verification/mac-82f5cc2df-20261127
previous=/Users/steven/coo-verification/builds/mac-99d8eb66d-20261129
output="/Users/steven/coo-verification/builds/mac-${release:0:9}-20261129"
test ! -d "$output"
mkdir "$output"
python3 - "$previous/stage.py" "$output/stage.py" <<'PY'
from pathlib import Path
import sys
source = Path(sys.argv[1]).read_text()
pairs = {
    "old_commit = 'a240828179b13ee623e6904573e8d42f52e11344'": "old_commit = '99d8eb66dd90edacc9c538dfca0d716abab72a14'",
    "old_destination = output.parent / 'mac-a24082817-20261129'": "old_destination = output.parent / 'mac-99d8eb66d-20261129'",
    "    output.parent / 'mac-a24082817-20261129/CavesOfOoo.app',": "    output.parent / 'mac-99d8eb66d-20261129/CavesOfOoo.app',\n    output.parent / 'mac-a24082817-20261129/CavesOfOoo.app',",
}
for before, after in pairs.items():
    assert source.count(before) == 1, before
    source = source.replace(before, after)
Path(sys.argv[2]).write_text(source)
PY
ulimit -n 16384
python3 "$output/stage.py" "$release"
/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath "$project_path" -buildTarget StandaloneOSX -executeMethod CodexCandidateBuild.Run -logFile "$output/editor-build.log"
codesign --verify --deep --strict "$output/CavesOfOoo.app"
/usr/bin/lipo -archs "$output/CavesOfOoo.app/Contents/MacOS/$(/usr/libexec/PlistBuddy -c 'Print CFBundleExecutable' "$output/CavesOfOoo.app/Contents/Info.plist")"
printf '%s\n' "$output"

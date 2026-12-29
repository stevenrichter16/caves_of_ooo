#!/bin/bash
set -eu
cd /Users/steven/caves-of-ooo
source Tools/CloneVerification/env.sh
r=$HOME/coo-verification/runs/WorkshopShift20261213
ref=$(git rev-parse --short=9 "$1")
dest=$(coo_need_clone "$2")
src="$r/verified-source-$ref"
if [ ! -d "$src" ]; then
  mkdir -p "$src"
  set -o pipefail
  git archive "$ref" Assets Packages ProjectSettings | tar -xf - -C "$src"
fi
test ! -e "$r/$4.xml"
for part in Assets Packages ProjectSettings; do rsync -a --delete "$src/$part/" "$dest/$part/"; done
DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$COO_UNITY" -batchmode -nographics -projectPath "$dest" -runTests -testPlatform EditMode -testFilter "$3" -testResults "$r/$4.xml" -logFile "$r/$4.log" > /dev/null 2>&1 || :
python3 Tools/CloneVerification/summarize.py "$r/$4.xml"

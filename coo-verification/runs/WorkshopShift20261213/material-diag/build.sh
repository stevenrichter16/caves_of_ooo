#!/bin/bash
# Build an isolated Mac player from the verification clone, for play evidence.
#
#   COO_MAIN     the working checkout to copy from        (default ~/caves-of-ooo)
#   COO_CLONE    the verification clone to build in       (default ~/coo-verification/clone)
#   COO_BUILD_OUT      where the .app goes                (required)
#   COO_BUILD_PRODUCT  the player's product name, which decides its save folder
#   COO_UNITY    the Unity binary                         (default 6000.3.4f1)
#
# The two BuildOnly/ files are copied into the clone for the build and removed again, so
# nothing from this folder ever lives under Assets.
set -u
HERE="$(cd "$(dirname "$0")" && pwd)"
M="${COO_MAIN:-$HOME/caves-of-ooo}"; N="${COO_CLONE:-$HOME/coo-verification/clone}"
U="${COO_UNITY:-/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity}"
LOG="${COO_BUILD_LOG:-/tmp/coo-playharness-build.log}"
[ -n "${COO_BUILD_OUT:-}" ] || { echo "set COO_BUILD_OUT"; exit 2; }
for d in Assets Packages ProjectSettings; do rsync -a --delete --exclude 'InitTestScene*' "$M/$d/" "$N/$d/"; done
python3 "$HERE/trace.py" "$N"
mkdir -p "$N/Assets/Editor" "$N/Assets/Scripts/BuildOnly"
cp "$HERE/BuildOnly/PlayHarnessBuild.cs" "$N/Assets/Editor/PlayHarnessBuild.cs"
cp "$HERE/BuildOnly/PlayHarnessKeyDriver.cs" "$N/Assets/Scripts/BuildOnly/PlayHarnessKeyDriver.cs"
"$U" -batchmode -nographics -quit -projectPath "$N" -executeMethod PlayHarnessBuild.Mac -logFile "$LOG" > /dev/null 2>&1
echo "exit=$?"
grep -F 'error CS' "$LOG" | sort -u | head -5
grep -F 'COO_BUILD_RESULT' "$LOG" | tail -2
echo "compile errors: $(grep -F -c 'error CS' "$LOG" || true)"
rm -rf "$N/Assets/Scripts/BuildOnly" "$N/Assets/Scripts/BuildOnly.meta"
rm -f "$N/Assets/Editor/PlayHarnessBuild.cs" "$N/Assets/Editor/PlayHarnessBuild.cs.meta"
rsync -a --delete "$M/ProjectSettings/" "$N/ProjectSettings/"
echo "### BUILD DONE"

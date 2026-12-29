#!/bin/bash
# Benchmark a committed revision without modifying the open project or its saves.
set -euo pipefail
cd "$(dirname "$0")/../.."
source Tools/CloneVerification/env.sh
runs=${COO_RUNS:-1}
if ! [[ $runs =~ ^[1-9][0-9]*$ ]]; then
    echo "COO_RUNS must be a positive integer" >&2
    exit 2
fi
if [[ ${COO_GROVE:-0} == 1 && ( ${COO_TRAVEL:-0} == 1 || ${COO_COMPARE:-0} == 1 ) ]]; then
    echo "Run the grove route separately from travel and paint comparisons" >&2
    exit 2
fi
rev=$(git rev-parse --verify "${1:-HEAD}^{commit}")
out=$(mktemp -d "${TMPDIR:-/tmp}/coo-frames.XXXXXXXX")
echo "Results in $out"
printf '%s\n' "$rev" > "$out/revision.txt"
mkdir "$out/project"
git archive "$rev" Assets Packages ProjectSettings | tar -x -C "$out/project"
touch "$out/project/.frame-study"
python3 Tools/FrameStudy/instrument.py "$out/project"
export COO_BUILD_OUT="$out/Study.app"
export COO_BUILD_PRODUCT='Caves of Ooo Frame Study'
"$COO_UNITY" -batchmode -nographics -quit -projectPath "$out/project" \
    -executeMethod PlayHarnessBuild.Mac -logFile "$out/build.log"
bin=$(find "$COO_BUILD_OUT/Contents/MacOS" -maxdepth 1 -type f | head -1)
for ((i=1; i<=runs; ++i)); do
    export COO_STUDY="$out/run-$i"
    mkdir "$COO_STUDY"
    "$bin" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "$out/player-$i.log"
    test -f "$COO_STUDY/done"
    if [ "${COO_COMPARE:-0}" = 1 ]; then
        python3 Tools/FrameStudy/report.py --check-paint "$out/player-$i.log" "$COO_STUDY"
    elif [[ ${COO_GROVE:-0} == 1 ]]; then
        python3 Tools/FrameStudy/grove_report.py "$COO_STUDY"
    else
        python3 Tools/FrameStudy/report.py "$COO_STUDY"
    fi
done
if [[ ${COO_GROVE:-0} == 1 ]]; then
    python3 Tools/FrameStudy/grove_report.py "$out"/run-* > "$out/summary.csv"
elif [ "${COO_COMPARE:-0}" != 1 ]; then
    python3 Tools/FrameStudy/report.py --csv "$out"/run-* > "$out/summary.csv"
    echo "Pooled timings in $out/summary.csv"
fi

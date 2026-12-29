#!/bin/bash
set -eu
r="$1"
while kill -0 53690 2>/dev/null; do sleep 2; done
bash "$r/mirror.sh" "$r"
bash "$r/build.sh" release
bash "$r/check.sh" release "$(cat "$r/filter")"

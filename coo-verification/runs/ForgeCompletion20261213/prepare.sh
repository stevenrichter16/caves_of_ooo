#!/bin/bash
set -euo pipefail
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone4)
r="$HOME/coo-verification/runs/ForgeCompletion20261213"
s=$(mktemp -d "$r/archive.XXXXXX")
git archive bfcca7cdd Assets Packages ProjectSettings | tar -xf - -C "$s"
for d in Assets Packages ProjectSettings; do rsync -a --delete "$s/$d/" "$n/$d/"; done
rm -rf "$s"

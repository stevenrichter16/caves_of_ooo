#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/FieldFixesDec13"
source Tools/CloneVerification/env.sh
n=$(coo_need_clone "$1")
base="$HOME/coo-verification/runs/WorkshopShift20261213/verified-source-9718571e6"
for d in Assets Packages ProjectSettings; do rsync -a --delete --exclude 'InitTestScene*' "$base/$d/" "$n/$d/"; done
rsync -a --files-from="$r/owned-files" ./ "$n/"

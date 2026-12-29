#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/TakeOne20261214"
source Tools/CloneVerification/env.sh
for i in {1..55}; do if ! coo_busy "$COO_CLONES/clone4"; then break; fi; sleep 1; done
n=$(coo_need_clone clone4)
rsync -a --checksum --files-from="$r/owned" ./ "$n/"
while IFS= read -r f; do cmp "$f" "$n/$f"; done < "$r/owned"
bash "$r/build.sh" final
bash "$r/finish-play.sh" > "$r/outcome-live.log" 2>&1 &
traveler_pid=$!
bash "$r/check.sh" final-wide "$(cat "$r/wide-filter")"
wait "$traveler_pid"

set -eu
q="$HOME/coo-verification/runs/TimberReader20261214"
bash "$q/sync.sh" "$q/owned"
bash "$q/build.sh" release
bash "$q/check.sh" release "$(cat "$q/suite")"

source "$HOME/coo-verification/runs/SumpholdSignals20261217/sync.sh"
export DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib"
ulimit -n 16384
set +e
COO_RESULTS="$r"
coo_unity_run "$n" "$2" "$1"

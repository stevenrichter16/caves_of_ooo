set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone4)
r="$HOME/coo-verification/runs/Sandstone20261217"
rsync -a Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Sandstone.cs "$n/Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Sandstone.cs"
export DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib"
ulimit -n 16384
set +e
COO_RESULTS="$r"
coo_unity_run "$n" "FlatPixelSoddenTravelTests.SandstoneEveryDamage" "stages-red"

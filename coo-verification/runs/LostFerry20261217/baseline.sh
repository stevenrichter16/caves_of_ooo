set -eu
source "$HOME/coo-verification/runs/LostFerry20261217/sync.sh"
files='Assets/Scripts/Presentation/Rendering/FlatPixelSharedStorageCatalog.cs Assets/Scripts/Presentation/Rendering/PeatWorksPalette.Copse.cs Assets/Scripts/Presentation/Rendering/PeatWorksRelief.Copse.cs Assets/Scripts/Presentation/Rendering/PeatWorksRelief.cs'
for f in $files;do git show "ce43cb6b5:$f" > "$n/$f";done
trap 'for f in $files; do cp "$f" "$n/$f";done' EXIT
export DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib"
ulimit -n 16384
COO_RESULTS="$r"
coo_unity_run "$n" 'CavesOfOoo.Tests.FlatPixelHollowLogTests.SelectedBodyAndAuthorizedPortraitUseFullSquareAcrossContexts' 'baseline'

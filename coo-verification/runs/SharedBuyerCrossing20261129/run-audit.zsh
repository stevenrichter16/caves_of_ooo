set -eu
work=/Users/steven/coo-verification/runs/SharedBuyerCrossing20261129
project=/Users/steven/coo-verification/mac-82f5cc2df-20261127
name=CodexSharedBuyerAudit
script="$project/Assets/Editor/$name.cs"
test ! -e "$project/Temp/UnityLockfile"
test ! -e "$script"
cp "$work/$name.cs" "$script"
trap 'rm -f "$script" "$script.meta"' EXIT
/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$project" -buildTarget StandaloneOSX -executeMethod "$name.$1" -logFile "$work/$1.log"

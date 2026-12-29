set -eu
base=/Users/steven/coo-verification/mac-82f5cc2df-20261127
run_dir=/Users/steven/coo-verification/runs/TradeRepeatMoss20261130
harness="$base/Assets/Editor/CodexRepeatMossAudit.cs"
test ! -e "$harness"
cp "$run_dir/CodexRepeatMossAudit.cs" "$harness"
trap 'mv "$harness" "$run_dir/staged-audit.cs"; if [[ -f "$harness.meta" ]]; then mv "$harness.meta" "$run_dir/staged-audit.cs.meta"; fi' EXIT
ulimit -n 16384
/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -projectPath "$base" -buildTarget StandaloneOSX -executeMethod CodexRepeatMossAudit.Verify -quit -logFile "$run_dir/audit.log"

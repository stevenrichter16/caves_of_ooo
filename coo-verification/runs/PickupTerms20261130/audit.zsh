set -eu
run_dir=/Users/steven/coo-verification/runs/PickupTerms20261130
project_dir=/Users/steven/coo-verification/mac-82f5cc2df-20261127
source="$project_dir/Assets/Editor/CodexPickupTermsAudit.cs"
test ! -e "$source"
cp "$run_dir/CodexPickupTermsAudit.cs" "$source"
trap 'mv "$source" "$run_dir/staged-audit.cs"; if [[ -f "$source.meta" ]]; then mv "$source.meta" "$run_dir/staged-audit.cs.meta"; fi' EXIT
ulimit -n 16384
/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -projectPath "$project_dir" -buildTarget StandaloneOSX -executeMethod CodexPickupTermsAudit.Verify -quit -logFile "$run_dir/audit.log"

set -eu
d=$HOME/coo-verification/clone4
l=$d/Temp/UnityLockfile
if [ -f "$l" ];then
 if pgrep -f "[U]nity.app/Contents/MacOS/Unity .*projectPath $d"|grep . || lsof -t "$l" |grep . || test -s "$l";then exit 1;fi
 mv "$l" "$HOME/coo-verification/runs/PlacedCraftWith20261216/$1.lock"
fi

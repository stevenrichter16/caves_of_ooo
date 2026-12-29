set -euo pipefail
u=$HOME/coo-verification/runs/CombatGuest20261216
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
while ! grep -q "drops out" "$u/shadow-return.log" 2>/dev/null;do sleep 1;done
while pgrep -f '/Contents/MacOS/Wellmeet Keeper Field -batchmode -logFile /Users/steven/coo-verification/runs/CombatGuest20261216/' >/dev/null;do sleep 2;done
bash "$u/mirror.sh" "$u"
bash "$u/build.sh" reviewed
bash "$u/plus.sh" reviewed check |tee "$u/reviewed-run.log"

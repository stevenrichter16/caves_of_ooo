set -eu
m="$HOME/coo-verification/runs/HousingVisits20261217"
for i in {1..120};do
 if test -e "$m/focus.xml" && ! test -e "$HOME/coo-verification/clone4/Temp/UnityLockfile";then
  head -2 "$m/focus.xml" |grep -q 'failed="0"'
  bash "$m/suite.sh" labelred
  head -2 "$m/labelred.xml" |grep -q 'failed="2"'
  python3 "$m/pair.py" Assets/Scripts/Gameplay/Installations/HeldFixtureReader.cs
  bash "$m/suite.sh" labelgreen
  head -2 "$m/labelgreen.xml" |grep -q 'failed="0"'
  bash "$m/build.sh" labeled
  bash "$m/suite.sh" focus2
  exit 0
 fi
 sleep 1
done
exit 3

set -eu
m="$HOME/coo-verification/runs/HousingTrail20261217"
for i in {1..160};do
 if test -e "$m/focus.xml" && ! test -e "$HOME/coo-verification/clone4/Temp/UnityLockfile";then
  head -2 "$m/focus.xml" |grep -q 'failed="0"'
  bash "$m/suite.sh" latered
  head -2 "$m/latered.xml" |grep -q 'failed="4"'
  python3 "$m/backing.py" Assets/Scripts/Gameplay/Installations/{HeldPlaces,HeldFixtureActions}.cs
  bash "$m/suite.sh" lategreen
  head -2 "$m/lategreen.xml" |grep -q 'failed="0"'
  bash "$m/build.sh" verified
  bash "$m/suite.sh" focus2
  exit 0
 fi
 sleep 1
done
exit 3

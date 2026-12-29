set -eu
m="$HOME/coo-verification/runs/HousingTrail20261217"
fx=Assets/Scripts/Gameplay/Installations/HeldFixtureActions.cs
bash "$m/suite.sh" guardred
head -2 "$m/guardred.xml" |grep -q 'failed="1"'
python3 "$m/lookxml.py" guardred|grep -F 'new neighbor'|grep -F 'Expected: False'
sed -i '' 's/if (check.RequiresApproach)/if (check.RequiresApproach || currentPlacement.RequiresApproach)/' "$fx"
bash "$m/suite.sh" guardgreen
head -2 "$m/guardgreen.xml"|grep -q 'passed="21"'
bash "$m/build.sh" guard
bash "$m/suite.sh" focus3

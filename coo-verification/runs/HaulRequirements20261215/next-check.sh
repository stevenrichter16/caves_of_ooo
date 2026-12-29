set -eu
w=$HOME/coo-verification/runs/HaulRequirements20261215
for k in {1..180};do if test -f "$w/verified.xml" && test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile";then break;fi;sleep 1;done
test -f "$w/verified.xml";test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$w/mirror.sh" "$w";bash "$w/check.sh" guardred 'RejectedIgnitionRefundsOnlyItsOwnFuel' > "$w/guardred-brief" 2>&1||:
head -3 "$w/guardred-brief"|cut -c1-163
test -f "$w/guardred.xml";grep -q 'failed="1"' "$w/guardred.xml"
python3 "$w/guard.py"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile";bash "$w/mirror.sh" "$w"
bash "$w/check.sh" full "$(cat "$w/combined")|DensityTorchLightTests|DensityTorchAdversarialTests|VesselOilTorchTests|MachineTorchReadoutTests" >"$w/full-brief" 2>&1 || :
head -5 "$w/full-brief"|cut -c1-163;test -f "$w/full.xml";grep -q 'failed="0"' "$w/full.xml"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile";test -s "$w/release-save-compatibility.json"
bash "$w/build.sh" guard

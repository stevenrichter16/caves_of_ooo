set -eu
d=$(dirname "$0")
while [ ! -f "$d/clock-PaleMatriarch-0-wait-save/695fef41bc834d999e7a4958fff9038e/Quick.sav.gz" ]; do
  if ls "$d/clock-PaleMatriarch-0-wait-save/"*/Quick.sav.gz >/dev/null 2>&1; then break; fi
  sleep 2
done
while pgrep -f '^/.*/GroundRecipeEvidence.app/Contents/MacOS/Wellmeet Keeper Field -batchmode' >/dev/null;do sleep 1;done
bash "$d/build.sh" quiet
python3 "$d/quiet.py" quiet PaleStalker-6-step PaleStalker-6-wait PaleMatriarch-6-step PaleMatriarch-6-wait PaleStalker-0-step PaleStalker-0-wait PaleMatriarch-0-step PaleMatriarch-0-wait >"$d/quiet.log" 2>&1
python3 "$d/recheck.py"

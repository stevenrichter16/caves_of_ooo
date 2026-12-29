set -eu
cd "$HOME/coo-verification/runs/HousingRefit20261217"
sed -e "s/'tightcorner'/'advice'/g;s/'return'/'return-final'/g;s/'restored'/'repaired'/g;s/assert 'north panel' in text/assert 'north panel' in text and 'Enter to place' not in text/;s/assert 'northeast door' in text/assert 'northeast door' in text and 'Enter to place' not in text/" replayrefit.py > finalrefit.py
sed -e 's/live-traveler-/checked-traveler-/g' live-traveler.py > checked.py
python3 -B -u finalrefit.py > matched.txt 2>&1
python3 -B -u openfirst.py > openfirst.txt 2>&1
python3 -B -u checked.py > checked.txt 2>&1
python3 -B -u - <<'PY' > pad.txt 2>&1
from controls import *
w='pad'
openbuild(w,button='heldbutton')
t=samplebuild(w,'pad DpadUp;heldbutton','north',1,14)
assert 'A to place' not in t and 'B to finish' in t
t=samplebuild(w,'pad DpadRight','aim',0,14)
assert 'A to place' in t
samplebuild(w,'pad East','cancel',0,14)
closebuild(w)
PY
cat checked.txt

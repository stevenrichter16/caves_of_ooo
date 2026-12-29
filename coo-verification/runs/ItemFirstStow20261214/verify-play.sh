set -eu
r="$HOME/coo-verification/runs/ItemFirstStow20261214"
python3 -u "$r/stow-play.py" sill-key ../PackedLoanReturns20261214/bought-satchel 'spare iron key' satchel > "$r/sill-key.log" 2>&1
python3 -u "$r/stow-play.py" peat-box two-held-boxes 'dried meat' box > "$r/peat-box.log" 2>&1
python3 -u "$r/stow-play.py" peat-chest two-held-boxes 'dried meat' chest > "$r/peat-chest.log" 2>&1
python3 -u "$r/check-final-save.py" > "$r/compat.log" 2>&1

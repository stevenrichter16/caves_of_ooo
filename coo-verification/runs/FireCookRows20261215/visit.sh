set -eu
cd "$(dirname "$0")"
label="$1"
python3 -u - "$label" >"$label.log" 2>&1 <<'PY' || { tail -8 "$label.log"|cut -c1-236;exit 1; }
import sys
prefix=sys.argv[1]
from hot import *
verify(prefix+'-bulb','hearthbulb')
remaining(prefix+'-fish',prefix+'-bulb-cooked')
keep(prefix+'-back',prefix+'-fish-both')
verify(prefix+'-alt','lake perch')
PY
tail -4 "$label.log"|cut -c1-186
bash playchecks.sh save "$label"
python3 recheck.py

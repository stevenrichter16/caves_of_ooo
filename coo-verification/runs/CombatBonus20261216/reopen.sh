#!/bin/bash
set -eu
d=$(dirname "$0")
reload(){
 local label="$1"
 python3 "$d/charging.py" "reload-${label}:reload:${label}-save" >"$d/reload-$label.log" 2>&1 || { tail -7 "$d/reload-$label.log" |cut -c1-225;exit 1; }
 grep -F "reloaded ${label}-save" "$d/reload-$label.log"
}
for i in $(seq 1 80);do if [ -s "$d/traveler.log" ] && grep -q 'Verified original save' "$d/traveler.log";then break;fi;sleep 1;done
grep -q 'Verified original save' "$d/traveler.log"
python3 "$d/recheck.py"
for label in live-charge live-back live-slam live-pound live-alone;do reload "$label";done
for i in 1 2 3 4 5 6;do
 if [ "$(df -k "$d"|tail -1|awk '{print $4}')" -lt 650000 ];then echo 'low disk';exit 8;fi
 l="bonus-$i"
 if [ $((i%2)) = 1 ];then what=back:behind;else what=charge:north;fi
 python3 "$d/bonus.py" "${l}:$what" > "$d/$l.log" 2>&1
 if python3 - "$d/$l/result.txt" <<'PY'
import sys,re
from pathlib import Path
s=Path(sys.argv[1]).read_text()
print(' '.join(x[5:] for x in s.splitlines() if x.startswith('log:') and ('damage' in x or 'killed' in x or ' XP.' in x)),flush=True)
m=re.search(r'\((\d+) HP remaining\)\n(?:log: .+?\n){0,4}?log: sari-snake takes (\d+) (?:extra Backstab|momentum) damage.\nlog: sari-snake is killed by you!\nlog: You gain 42 XP.',s)
assert m and m[1]==m[2] and s.count('You gain 42 XP.')==1
PY
 then reload "$l";echo "$l" >"$d/lethal.label";break;fi
done
python3 "$d/recheck.py"

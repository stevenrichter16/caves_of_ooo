set -eu
cd "$(dirname "$0")"
for i in {1..110}; do if grep -q 'COO_BUILD_RESULT: Succeeded' measured-build.log; then break; fi; sleep 1; done
grep 'COO_BUILD_RESULT: Succeeded' measured-build.log
python3 -u verify.py >live.log 2>&1 || tail -7 live.log
python3 -u - <<'PY' >matched.log 2>&1
from water import *
for w,src,c in [('new-one','field-ignited','one'),('new-all','field-ignited','all'),('new-cart',lit,'douse')]:
 inspect(w,src,c)
PY
python3 -u check-final-save.py >compat.log 2>&1
tail -2 compat.log

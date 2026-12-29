set -eu
r="$HOME/coo-verification/runs/UnstakeCordSnare20261214"; v="$r/verified"
for i in $(seq 1 240);do if test -f "$r/reviewed-build.log" && rg -q 'COO_BUILD_RESULT: Succeeded' "$r/reviewed-build.log";then break;fi;sleep 1;done
rg -q 'COO_BUILD_RESULT: Succeeded' "$r/reviewed-build.log"
python3 -u "$v/field-snare.py" > "$v/play.log" 2>&1
python3 -u "$v/capacity.py" > "$v/capacity.log" 2>&1
python3 -u "$v/check-final-save.py" > "$v/compat.log" 2>&1

set -eu
cd "$(dirname "$0")"
for i in {1..115}; do
 if test -s proof-build.log && rg -q 'COO_BUILD_RESULT: Succeeded' proof-build.log && test ! -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs"; then break; fi
 if test -s final-summary && rg -q 'FAIL Glowmaw_' final-summary; then head -6 final-summary|cut -c1-145;exit 1;fi
 sleep 2
done
rg 'COO_BUILD_RESULT: Succeeded' proof-build.log
python3 natural.py fixedwalk > fixed-natural.log 2>&1 || { tail -7 fixed-natural.log|cut -c1-185;exit 1; }
python3 divider.py new sealed gap open > new-wall.log 2>&1 || { tail -7 new-wall.log|cut -c1-185;exit 1; }
cat new-{sealed,gap,open}/ceiling.txt
python3 reload.py new-sealed new-open new-gap fixedwalk > reload.log 2>&1 || { tail -8 reload.log|cut -c1-187;exit 1; }
python3 traveler-final.py > traveler.log 2>&1 || { tail -5 traveler.log|cut -c1-212;exit 1; }
tail -1 traveler.log
python3 recheck.py

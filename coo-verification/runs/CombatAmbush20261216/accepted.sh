set -eu
cd "$(dirname "$0")"
for i in {1..160};do
 if test -s verified-build.log && rg -q 'COO_BUILD_RESULT: Succeeded' verified-build.log && test ! -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then break;fi
 if test -s verified-summary && rg -q 'FAIL Glowmaw_' verified-summary;then head -6 verified-summary|cut -c1-154;exit 1;fi
 sleep 2
done
rg 'COO_BUILD_RESULT: Succeeded' verified-build.log
python3 natural.py earned > earned.log 2>&1 || { tail -6 earned.log |cut -c1-162;exit 1; }
python3 divider.py last sealed gap open > last-wall.log 2>&1 || { tail -6 last-wall.log |cut -c1-162;exit 1; }
python3 reload.py last-sealed last-open last-gap earned > continued.log 2>&1 || { tail -8 continued.log|cut -c1-170;exit 1; }
python3 traveler-verified.py > checked-traveler.log 2>&1 || { tail -5 checked-traveler.log|cut -c1-197;exit 1; }
tail -1 checked-traveler.log
python3 recheck.py
python3 checks.py earned last fresh > results
tail -8 results |cut -c1-176

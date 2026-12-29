set -e
cd "$HOME/coo-verification/runs/CraftWith20261216"
for i in {1..525};do
 if test -s verified.xml && grep -q 'result="Failed' verified.xml;then python3 lookxml.py product;exit 1;fi
 if test -s verified-build.log && grep -q 'COO_BUILD_RESULT: Succeeded errors=0' verified-build.log && ! test -f "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then
  python3 -u last-pass.py > last-pass.log 2>&1 || { tail -6 last-pass.log;exit 1; }
  tail -2 last-pass.log
  python3 live-traveler.py
  python3 recheck.py
  exit
 fi
 sleep 1
done
exit 1

set -e
for j in {1..390};do
 if test -s release-ui.xml && grep -q 'result="Failed' release-ui.xml;then python3 lookxml.py release-ui;exit 1;fi
 if test -s release-ui-build.log && grep -q 'COO_BUILD_RESULT: Succeeded errors=0' release-ui-build.log && ! test -f "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then
  python3 -u last-ui.py > final-ui.log 2>&1 || { tail -8 final-ui.log;exit 1; }
  tail -2 final-ui.log
  python3 repeat-traveler.py
  python3 recheck.py
  exit
 fi
 sleep 1
done
exit 1

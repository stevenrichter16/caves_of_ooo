set -e
for j in {1..390};do
 if test -s release.xml && grep -q 'result="Failed' release.xml;then python3 lookxml.py release;exit 1;fi
 if test -s release-build.log && grep -q 'COO_BUILD_RESULT: Succeeded errors=0' release-build.log && ! test -f "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then
  python3 -u bag-play.py > bag.log 2>&1 || { tail -8 bag.log;exit 1; }
  tail -2 bag.log
  python3 live-traveler.py
  python3 recheck.py
  exit
 fi
 sleep 1
done
exit 1

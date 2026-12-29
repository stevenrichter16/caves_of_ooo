set -eu
while ! [ -e proof.log ]; do sleep 2;done
grep -q 'COO_BUILD_RESULT: Succeeded' clean-build.log
python3 -u final-coating.py >final-play.log 2>&1
if grep -E 'ÍÍÍ|═══' final-play.log;then exit 4;fi
tail -4 final-play.log |cut -c1-180
python3 -u release-copy.py >release-copy.log 2>&1
tail -2 release-copy.log|cut -c1-165

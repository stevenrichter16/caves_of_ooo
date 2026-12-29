set -eu
cd "$(dirname "$0")"
for i in {1..280};do grep -q 'COO_BUILD_RESULT: Succeeded' run-reader && break;sleep 1;done
grep 'COO_BUILD_RESULT: Succeeded' run-reader
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 -u follow.py >reader-play.log 2>&1||{ tail -9 reader-play.log|cut -c1-223;exit 1;}
tail -3 reader-play.log|cut -c1-177
python3 -u last-copy.py >last-copy.log 2>&1||{ tail -8 last-copy.log|cut -c1-161;exit 2;}
tail -1 last-copy.log|cut -c1-163
python3 -u beam.py >beam.log 2>&1||{ tail -8 beam.log|cut -c1-153;exit 3;}
tail -4 beam.log|cut -c1-182

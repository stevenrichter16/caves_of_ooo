set -eu
cd "$(dirname "$0")"
for i in {1..320};do if grep -q '4 save hashes match' records-live;then break;fi;sleep 1;done
grep -q '4 save hashes match' records-live && python3 recover.py > recover.log 2>&1
tail -6 recover.log|cut -c1-162

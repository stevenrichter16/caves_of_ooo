set -eu
for i in {1..90};do
 if test -e release-save-compatibility.json;then break;fi
 sleep 2
done
test -f release-save-compatibility.json
python3 -u inspectwater.py >inspectwater.log 2>&1 || { tail -9 inspectwater.log;exit 1; }
tail -7 inspectwater.log |cut -c1-240

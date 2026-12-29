set -eu
cd "$(dirname "$0")"
for i in {1..100};do if test -s after-next/retreat.obs && test "$(wc -l < records-after |tr -d ' ')" -ge 11; then break;fi;sleep 1;done
test -s after-next/retreat.obs
for role in thaw center clear field gate diag;do
 if ! python3 again.py "$role" > again-$role.log 2>&1;then echo "Check $role";tail -4 again-$role.log|cut -c1-160;else echo "$role PASS";fi
done
python3 traveler-verified.py > traveler.log 2>&1 || { tail -4 traveler.log|cut -c1-170;exit 1; }
tail -1 traveler.log|cut -c1-174
python3 recheck.py

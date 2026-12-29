set -eu
cd "$(dirname "$0")"
for i in {1..210};do
 if grep -q '4 save hashes match' verified.log;then break;fi
 sleep 2
done
grep -q '4 save hashes match' verified.log
python3 verify.py controller legacy > controller.log 2>&1 && tail -1 controller.log |cut -c1-140 || tail -4 controller.log|cut -c1-160
if test -d controller-save;then
 python3 reload.py controller > controller-reload.log 2>&1 && tail -1 controller-reload.log|cut -c1-140 || tail -4 controller-reload.log|cut -c1-162
fi
python3 pack.py >pack.log 2>&1 && tail -2 pack.log|cut -c1-166 || tail -4 pack.log|cut -c1-171
python3 recheck.py

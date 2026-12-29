set -eu
cd "$(dirname "$0")"
for n in {1..150}; do
 if test -f suppers-compat.log && grep -q 'Verified original save' suppers-compat.log;then break;fi
 sleep 1
done
grep -q 'Verified original save' suppers-compat.log || exit 1
python3 -u detail.py >decide.log 2>&1 || { tail -7 decide.log|cut -c1-218;exit 1; }
python3 -u coalsfood.py >camp-and-cart.log 2>&1 || { tail -7 camp-and-cart.log|cut -c1-254;exit 1; }
python3 recheck.py
tail -5 camp-and-cart.log |cut -c1-210

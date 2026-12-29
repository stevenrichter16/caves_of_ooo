set -eu
d=$(dirname "$0")
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 "$d/recheck.py"
p=$1; shift
for k in "$@";do
 python3 "$d/paid.py" "$p" "$k" > "$d/$p-$k.log" 2>&1 || { tail -8 "$d/$p-$k.log"|cut -c1-185;continue; }
 echo "played $p-$k"
done
python3 "$d/recheck.py"

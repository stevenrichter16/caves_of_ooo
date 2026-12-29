set -eu
d=$(dirname "$0")
p=$1;shift
python3 "$d/recheck.py"
for i in "$@";do
 python3 "$d/outfit.py" "$p-$i" "$i" > "$d/$p-$i.log" 2>&1 || { tail -6 "$d/$p-$i.log"|cut -c1-132;continue; }
 tail -1 "$d/$p-$i.log"|cut -c1-146
done
python3 "$d/recheck.py"

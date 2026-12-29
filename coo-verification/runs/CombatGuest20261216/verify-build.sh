set -eu
while ! grep -q 'COO_BUILD_RESULT: Succeeded' reviewed-build.log;do if grep -Eq 'error CS|COO_BUILD_RESULT: Failed' reviewed-build.log;then exit 2;fi; sleep 2;done
for i in 1 2 3;do
 a="stand-$i"
 python3 stand.py "$a" > "$a.log"
 if grep -q RESOLVED "$a.log";then
    echo "$a" > victorious
    cat "$a/thanks.labels.txt" | head -7
    python3 controlled.py stand-kept reload "$a-saved" > stand-kept.log
    tail -1 stand-kept.log |cut -c1-198
    break
 fi
done
python3 controlled.py retained-empty reload live-empty-saved > retained-empty.log
sed 's/live-traveler/new-traveler/g' live-traveler.py > new-traveler.py
python3 new-traveler.py > new-traveler.log
tail -1 new-traveler.log |cut -c1-172
test -f victorious
python3 recheck.py

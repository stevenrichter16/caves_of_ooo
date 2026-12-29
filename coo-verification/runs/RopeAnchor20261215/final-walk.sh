set -eu
while ps -p 9180 -o command= |grep -q 'ash-draw.py';do sleep 1;done
while ps -axo command|grep -q '^/.*/Contents/MacOS/Wellmeet Keeper Field -batchmode';do sleep 1;done
python3 -u verifyrope.py proof ledge up pack before-beside paired-one unpaired-three > proof.log 2>&1
python3 -u last-copy.py >last-copy.log 2>&1
python3 -u branch-check.py >verified.log 2>&1
tail -1 verified.log
cat last-copy.log

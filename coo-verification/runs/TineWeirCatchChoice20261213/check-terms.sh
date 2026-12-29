#!/bin/bash
set -eu
t="$HOME/coo-verification/runs/TineWeirCatchChoice20261213"
for ((i=0;i<120;i++)); do if rg -q 'COO_BUILD_RESULT: Succeeded' "$t/terms-build.log"; then break; fi; sleep 1; done
rg -q 'COO_BUILD_RESULT: Succeeded' "$t/terms-build.log"
q="$t/terms-play.py"
for spec in 'terms-first at-elder' 'terms-active working-concern'; do
  read -r who save <<< "$spec"
  python3 "$q" start "$who" "$save"
  python3 "$q" keys "$who" "wait 0.6;tap C;wait 1;tap C;tap A;tap C;wait 2;tap D;wait 6;labels explanation"
  rg -q 'inn pays extra' "$t/$who/explanation.labels.txt"
  rg -q 'usual price' "$t/$who/explanation.labels.txt"
  if [ "$who" = terms-active ]; then
    python3 "$q" keys "$who" 'tap A;wait 1;tap Escape;tap F5;wait 0.5;quit'
    python3 "$q" archive terms-booked
    python3 "$t/brief.py" "$t/terms-booked"
  else
    python3 "$q" keys "$who" 'tap Escape;quit'
  fi
done
for spec in 'terms-gap gapped-at-inn' 'terms-fixed repaired-at-inn'; do
  read -r who save <<< "$spec"
  python3 "$q" start "$who" "$save"
  python3 "$q" keys "$who" 'wait 0.5;tap C;wait 1;tap C;tap D;tap C;wait 2;tap G;wait 0.3;tap Tab;rep 10 Down;tap Enter;wait 0.4;labels price;tap Y;wait 0.3;tap Escape;tap F5;wait 0.45;quit'
  python3 "$q" archive "$who-sold"
  python3 "$t/brief.py" "$t/$who-sold"
done

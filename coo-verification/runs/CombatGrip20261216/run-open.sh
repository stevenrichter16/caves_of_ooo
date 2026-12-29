set -eu
d="$HOME/coo-verification/runs/CombatGrip20261216"
for i in 1 2 3 4 5 6 7 8;do
 w=open$i
 python3 "$d/openstep.py" "play:$w:before:step" > "$d/$w.log" 2>&1 || { tail -8 "$d/$w.log";exit 1; }
 cat "$d/$w/action.order"
 if grep -q '2300 player=36,10/11 grip=///' "$d/$w/action.order";then echo "$w">"$d/free-step";elif grep -q '2290 player=37,9/11 grip=12619/4/2290/False' "$d/$w/action.order";then echo "$w">"$d/open-failed";fi
 if [ -s "$d/free-step" ] && [ -s "$d/open-failed" ];then break;fi
done
if [ -s "$d/free-step" ];then bash "$d/cases-grip.sh" loadgame:re-escape:$(cat "$d/free-step");fi
if [ -s "$d/open-failed" ];then bash "$d/cases-grip.sh" loadgame:re-open:$(cat "$d/open-failed"):Numpad1;fi
bash "$d/cases-grip.sh" loadgame:re-zap-open:zap:Numpad1

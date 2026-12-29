#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatGrip20261216"
for a in 1 2 3 4 5 6 7 8;do
 bash "$d/cases-grip.sh" play:walk$a:before:step
 if grep -q '2290 player=37,9/11 grip=12619/4/2290/False' "$d/walk$a/action.order";then
    echo walk$a > "$d/failed-step"
 elif grep -q '2300 player=36,9/11 grip=///' "$d/walk$a/action.order";then
    echo walk$a > "$d/free-step"
 fi
 if [ -s "$d/failed-step" ] && [ -s "$d/free-step" ];then break;fi
done
for spec in loadgame:re-jet:jet loadgame:re-zap:zap:Numpad4 loadgame:re-blocked:blocked loadgame:re-cancel:cancel loadgame:re-wait:wait loadgame:re-haul:haul;do
 if [ -d "$d/$(echo "$spec"|cut -d: -f3)-save" ];then
    bash "$d/cases-grip.sh" "$spec" || continue
 fi
done
if [ -s "$d/failed-step" ];then bash "$d/cases-grip.sh" loadgame:re-failure:$(cat "$d/failed-step"):Numpad4;fi
if [ -s "$d/free-step" ];then bash "$d/cases-grip.sh" loadgame:re-escape:$(cat "$d/free-step");fi
python3 "$d/traveler-final.py" > "$d/compatibility.log" 2>&1 || { tail -6 "$d/compatibility.log"|cut -c1-180;exit 1; }
tail -1 "$d/compatibility.log"|cut -c1-180

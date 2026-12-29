#!/bin/bash
set -eu
cd "$(dirname "$0")"
python3 recheck.py
check(){
 type=$1
 id=$2
 echo "Testing $id"
 python3 -u saltplay.py "$@" >"$id.log" 2>&1 || { tail -14 "$id.log" |cut -c1-230; exit 1; }
 grep -e '^FOOD' -e "^$id-" -e '^MENU' -e 'need 1\|Need 1' "$id.log" |tail -5|cut -c1-195 || :
}
check start road-salt pale-salt
check eat field-meal road-salt-result
check back field-after field-meal-eaten
check start field-fish 'lake perch'
check raw field-raw
check read field-one ../SecondBowlPerchSale20261130/caught pale-salt 'salt perch'
check read field-low ../FireCookRows20261215/earlier-near 'lake perch' 'salt perch'
check read field-glacier ../VentDirection20261215/trial-opening 'glacier salt' 'salt perch'
bash playchecks.sh save final
python3 recheck.py

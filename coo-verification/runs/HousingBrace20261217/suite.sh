set -eu
m=$HOME/coo-verification/runs/HousingBrace20261217
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter="(HousingDoor|HousingPanel|HousingBrace|HousingRoom)"
if [[ "$1" == release* || "$1" == focus* ]];then
filter='(HousingDoor|HousingPanel|HousingBrace|RouteWorkTools|WorldMenuLayout|WorldToolRows|PileSummary|WorldInteractionSystem|DoorNative|DoorBrace|DoorPartTests|CampFixtureBump|HeldFixtureBump|WorldActionMenu|CampKitVerbs)'
fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -6|cut -c1-233;exit 1;fi

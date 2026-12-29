set -eu
m=$HOME/coo-verification/runs/HousingPlan20261217
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter='(HousingPlan|ProvisionerConsignmentTests|MerchantStapleLineTests)'
if [[ "$1" = focus* ]];then
filter='(Housing|Provisioner|MerchantStock|MerchantStaple|Consignment|TraderRestock|TradeSystem|TradeUI|TradePart|ItemCategor|InventoryItemGroup|InventoryScreenData|InventoryItemIcon|InventoryStack|CashTrade|TradePrice|InventoryDecision|InventoryAction|ItemExamine|ExamineDocument|UseGuide|StateReader|TradeExamine|PackableFixture|WorldInteractionSystem|CampKitVerbs|SaveSystemTests)'
fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -8|cut -c1-233;exit 1;fi

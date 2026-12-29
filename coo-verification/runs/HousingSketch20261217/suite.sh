set -eu
m=$HOME/coo-verification/runs/HousingSketch20261217
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter='(ShelterSiteTests|BarterScreenTests)'
if [[ "$1" = stock* ]];then filter="(ProvisionerConsignmentTests|MerchantStapleLineTests)";fi
if [[ "$1" = load* ]]; then filter="(BarterScreen|TradeLedgerPresentation|ProvisionerConsignmentTests)";fi
if [[ "$1" = focus* ]];then
filter='(ShelterSiteTests|WorksiteBoxProcessing|HealthOnScreen|StorageLabel|CampFireQol|WorldActionMenu|LiquidSettling|BrineDistillation|MaterialProcess|BoxWork|PlacedCraft|PackRecipe|PickupUI|StoredTool|Housing|Provisioner|MerchantStock|MerchantStaple|Consignment|TraderRestock|TradeSystem|BarterDeal|BarterScreen|TradeLedgerPresentation|TradeUI|TradePart|ItemCategor|InventoryItemGroup|InventoryScreenData|InventoryItemIcon|InventoryStack|CashTrade|TradePrice|InventoryDecision|InventoryAction|ItemExamine|ExamineDocument|UseGuide|StateReader|TradeExamine|PackableFixture|WorldInteractionSystem|CampKitVerbs|SaveSystemTests)'
fi
if [[ "$1" = names* ]];then filter='(Shelter(Site|Sketch)Tests|WorksiteBoxProcessing|StorageLabel|WorldActionMenu|PickupUI|HealthOnScreen|WorldInteraction|HeldFixture|WorldMenuLayout|CampBox|CampFireQol)';fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -8|cut -c1-233;exit 1;fi

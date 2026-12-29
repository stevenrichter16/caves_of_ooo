#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
k="$1"
for ((i=0;i<60;i++));do if ! coo_busy "$COO_CLONES/clone4";then break;fi;sleep 1;done
d=$(coo_need_clone clone4)
while IFS= read -r f;do cp "$f" "$d/$f";done < "$k/owned"
bash "$k/build.sh" news
bash "$k/check.sh" full 'SettlementConversationTests;W1ContentTests;GameAuditHandover;SettlementSiteSystemTests;VillageRepairManual;VillageOven;SettlementRepairDocument;ConcernConversationTests;WellKeeperPurification;SettlementRepairTests;LanternSite;WardOil'

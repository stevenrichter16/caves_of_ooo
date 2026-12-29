#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
c=$(coo_need_clone clone4)
for f in Assets/Resources/Content/{Blueprints/Objects.json,Conversations/Villagers.json,Conversations/Wardens.json,Data/Concerns/QuietsDoor.json,Data/Concerns/Sill.json,Data/MaterialProcesses.json} Assets/Scripts/Gameplay/{Alchemy/AlchemyStillPart.cs,Inventory/PackRecipeRequirements.cs,Preparation/MaterialProcessInputPart.cs,Preparation/MaterialProcessMisses.cs,Preparation/MaterialProcessPayloadPolicies.cs,Preparation/MaterialProcessPlan.cs,Preparation/MaterialProcessRegistry.cs,Save/SaveSystem.cs} Assets/Tests/EditMode/Gameplay/Concerns/W1ContentTests.cs; do
 cp "$f" "$c/$f"
done
for f in Assets/Scripts/Gameplay/{Concerns/ConcernConversation.cs,Concerns/ConcernConversation.InkSupply.cs,Concerns/ConcernConversation.MaterialSupply.cs,Conversations/ConversationActions.cs,Interaction/WorldMenuLayout.cs} Assets/Tests/EditMode/Gameplay/Concerns/W2ContentTests.cs; do
 cp "$f" "$c/$f"
done

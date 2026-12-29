#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone3)
r="$HOME/coo-verification/runs/WritingVialReturn20261213"
for p in Assets/Tests/EditMode/Gameplay/Items/TonicExamineServiceTests.cs Assets/Tests/EditMode/Gameplay/World/SecondExplorationServicesTests.cs; do cp "$p" "$n/$p"; done
bash "$r/request-check.sh" vial-final-checks 'TonicExamineServiceTests;SecondExplorationServicesTests;DensityLiquidVesselTests;BrewingAdversarialTests;BrewReagentsCommandTests;BrewReagentsBatchCommandTests;ItemUtility35CompanionTests;ThrowableTonicTests;ThrowPayloadPersistenceTests;WritingInk;InkNoteTests;CareVessel'

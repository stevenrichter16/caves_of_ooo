# Who gets paid for Wellmeet’s filter sand?

This control records the contract before the replacement carriage was added. The follow-up follows the same original parcel after the clan and carrier agree to the new terms. [Worker’s delivery](replacement-carriage.md)

Parrit accepted the original six-pound consignment from the traveler after the traveler retrieved it from the salt-carrier. The traveler received twelve drams and one fire clay. The carrier kept her original 100 drams. While she held the parcel beside Parrit, its delivery row told the traveler to fetch it from the pan.

## Controlled setup

Two independent managed runs loaded a read-only copy of the seed-65 Working F5 at tick 1220, game `7e8359bca95f4502a1ea8698e1d2096d`. Its compressed SHA-256 matched the archive at `db8966f3b97fd31dbaf8e17e747257452de6439c74eb4c1042403e377fef2bd5`. Each run generated the pan at (8,17) and then Wellmeet at (8,16) using the calibrated zone hashes. The game placed parcel `regional:65:wellmeet-filters:source` at (3,3) and merchant Parrit Westcloth, entity 16552, at (36,4). [Common save](campaign-salt-working.sav.gz) · [Source and stock survey](filter-work-survey.md)

The setup applied the production recruitment effect directly to the original guest, `concernguest:firsttent.clan:host`. It placed player 2705 on the parcel for pickup and then positioned the player at (35,5) and the carrier at (36,5) beside Parrit. The setup refreshed normal zone context and field of view. It bypassed recruitment rolls, travel, hazards and turn scheduling. The existing escort report separately records earning and using Recruit. [Ordinary recruitment](escort-field.json.gz)

## Commands and outcomes

The player took the original ground object with `PickupCommand`. The control selected the actual companion Give and Retrieve rows by parcel identity, executed each through the inventory transaction service and inspected the merchant’s action list at each change of custody. The acceptance and delivery attempts used the production request commands. Both runs produced the same results. [Companion transfers](../../../../Assets/Scripts/Gameplay/AI/CompanionManagementActions.cs) · [Request actions](../../../../Assets/Scripts/Gameplay/World/RegionalRequestPart.cs)

| Action | Owner of the original parcel | Observed result |
| --- | --- | --- |
| Take the parcel before accepting the request | Traveler | Parrit’s request cue was Available. |
| Give the parcel to the carrier | Carrier | The cue disappeared. The traveler could read the terms. An attempt to accept returned false. |
| Retrieve, accept, then give the parcel back | Carrier | The request was active. Parrit’s disabled delivery row said “Bring the original parcel from (8,17). Pays 12 drams and one fire clay.” The parcel was beside him in the carrier’s pack. |
| Attempt delivery as the traveler, then as the carrier | Carrier | Both commands returned false. The carrier received no request actions when queried as the actor. Both purses and Parrit’s stock stayed unchanged. |
| Retrieve and deliver as the traveler | Spent | The enabled row named the cargo, payment and two silver sand for trade. Delivery completed the request. A repeat attempt returned false. |

| Account | Before handover | After handover | After repeat attempt |
| --- | ---: | ---: | ---: |
| Traveler’s drams | 75 | 87 | 87 |
| Traveler’s fire clay | 0 | 1 | 1 |
| Carrier’s drams | 100 | 100 | 100 |
| Carrier’s fire clay | 0 | 0 | 0 |
| Parrit’s silver sand | 1 | 3 | 3 |
| Parrit’s drams | 500 | 500 | 500 |

The carrier’s willingness to take paid work remains unmeasured. The Give command channeled the player’s decision to transfer the parcel. Her recruitment and carriage established neither a job offer nor an acceptance from her. The existing keyboard tests cover a confirmed companion transfer, the regional tests cover a player delivery, and an earlier standalone trip delivered to Parrit after four nearby hostiles were removed during setup. This control joins those two custody paths without measuring expedition safety or duration. [Pack input tests](../../../../Assets/Tests/EditMode/Presentation/Input/CompanionManagementInputTests.cs) · [Regional outcome tests](../../../../Assets/Tests/EditMode/Gameplay/Storylets/RegionalSituationOutcomeTests.cs) · [Earlier standalone handover](../../../Verification/MachineSystems/WellmeetFilterDelivery20261201/README.md)

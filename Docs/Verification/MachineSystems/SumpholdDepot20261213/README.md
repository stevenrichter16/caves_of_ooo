# Is it worth unloading before a freight job?

Brinna Lowbank has a stranded oil consignment one world cell east of Sumphold. A traveler at the boatyard can go straight to work, leave something in the public crate, or try to acquire a camp box. What would make a second stop worthwhile?

Both regional recovery offers now show the original parcel’s weight, available pack space and the reward before acceptance. With a light pack, go directly. If the parcel will exceed the hard limit, the offer says how much room to free. It distinguishes needing more Strength to lift a parcel from being unable to walk under its weight. The offer remains open in each case. A traveler already holding the exact parcel sees that it is in their pack. Loose oil and loose filter sand cannot fulfill these recovery jobs.

## A real delivery from the boatyard

This private, seed-65 traveler started beside public crate 23282 at (65,19) with 6 drams and a 27/150 lb pack. Two one-pound timber boards were inside the crate. Quartermaster Nerrel Rillpost asked 91 drams for a camp box at 42% trade performance. The traveler could open and use the crate immediately. The same old save was used for both walks.

| Choice | Pack when collecting the 6 lb sack | Arrival back at Brinna | Consequence |
| --- | --- | --- | --- |
| Carry the peat-packing mallet head | 33 lb | Tick 9330 | Head still in the pack |
| Store the head at the boatyard | 30 lb | Tick 9330 | Returned to the crate for the same head at tick 9620 |

Both travelers picked up the exact sealed sack at (30,3) in the eastern cell and turned it in to Brinna, back in town at (36,4). Her ward-oil stock rose from one to three. The traveler’s silver sand rose from one to two and their money from 6 to 21 drams, including the three-dram bonus for preserving both marked banks. One traveler took six more points of damage on the journey. Wildlife varied between runs. The observations establish the travel time and payment in these two runs. [Crate and stored head](boatyard-crate.png)

Returning for the three-pound mallet head took 290 extra ticks. Keeping it in the light pack was the better choice for this job. The crate could remain a depot if the traveler wanted the tool there for later use. The comparison used ordinary storage access and did not require moving the crate or buying a camp box.

## When a depot does help

For a capacity control, the same two-item stack of dried meat was raised to 61 on private save copies. This supplied 118 lb and changed one decoded save byte per copy. At 145/150 lb, Brinna’s offer correctly said the traveler needed one more pound of room. They accepted anyway, went to the bank and tried to take the sack. Pickup refused and the original parcel stayed on the ground.

From a matching 145 lb start, the traveler stored the existing three-pound mallet head before visiting Brinna. The offer showed eight pounds free. They picked up the sack at 148/150 lb and earned the same payment. Fresh Continue retained 21 drams, two silver sand, three ward oil on Brinna’s shelf and the exact head in the boatyard crate. This controlled load demonstrates when the depot is useful. The ordinary traveler had plenty of room and earned their payment without using it. [Nearly full pack](one-pound-short.png) · [Offer with a light pack](room-to-carry.png) · [Checkpoint results](outcomes.json)

## Verification

The public crate, two existing boards, mallet head, buyer, goods and services came from the saved world. No public crate or camp box was bought, built or hauled during the comparison. On the final copy the traveler released the accepted job while holding the original sealed sack, saw that Brinna recognized it in their pack, accepted again and collected one payment. A fresh Continue kept the payment and merchant stock. Parrit Westcloth’s actual Wellmeet offer showed a six-pound filter-sand parcel and 12 drams plus fire clay. This used the previously retained Wellmeet comparison save with four hostiles removed at the market. Strength limits and bank-damage outcomes have native test coverage. [Wellmeet offer](wellmeet-offer.png) The full native Mac delivery on this pass was in Sumphold. Earlier saves can retain the wording originally stamped on an examined sack or in a historical note. Current offers calculate pack room from the traveler at the moment of inspection.

All six new native cases failed against the former offer. The final targeted run passed all 328 tests. Two independent copies of older traveler saves loaded and saved again, preserving their inventory, progress and equipment effects. All four production save files matched the existing verified backup. The design, final source and recorded play received independent review. This run used Unity 6000.3.4f1 and a native Mac player. It measured game ticks, not frame-time performance.

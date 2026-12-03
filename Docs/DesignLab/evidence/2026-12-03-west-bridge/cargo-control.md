# Where Mira stands when the deck comes up

Once Mira has collected the perch, removing the deck can strand her on the west bank with the fish and seven drams still held for the job. After she reaches the east bank the same removal lets her finish. The ordinary span-removal action already has this consequence.

Four saved moments came from the signed Mac west-bridge trip. The original fish, box, order, buyer and porter were present in each. The earlier trip had placed a solid slab on the northern bridge lane. Leaving that slab where it was made the deck’s existing clear-crossing rule refuse removal in all four cases. With the deck intact, Mira carried perch 71588 to Sella in every case, earned six drams and left one dram payable to the traveler. [Original signed trip and save hashes](../../../Verification/MachineSystems/MorrowfastSharedBridge20261130/README.md)

| Moment | Result of clearing the supplied slab and trying to remove the bridge |
| --- | --- |
| Booked, tick 9120. Fish in the west-bank box. | The deck came up. After 80 porter actions Mira was at (21,14). The fish was still reserved in the box, and the seven drams stayed in escrow. Reloading and choosing the buyer’s normal cancel action left the fish in the box and refunded Sella from 193 to 200 drams. |
| Collected, tick 9230. Mira at (22,14), still west of the deck. | The deck came up. After 80 porter actions Mira still held the same fish on the west bank. Her route read as blocked, all seven drams were held and Sella’s pre-pickup cancellation was unavailable. A binary reload retained that state. |
| On the deck, tick 9250. Mira at (24,14). | Mira’s own presence prevented removal even after the supplied slab was cleared. She finished delivery in 30 porter actions. |
| Across, tick 9280. Mira at (27,14). | The deck came up, and the fish reached Sella in 27 porter actions, the same count as the intact control. The buyer held the fish, Mira held six drams and one was available for collection. |

These twelve controlled runs used the production removal, courier, settlement and save/load code. Each fork loaded the archived save after verifying its published hash. The harness put the traveler on the bank for the removal attempt, then returned them to their saved position. Only Mira received idle callbacks; other actors and the clock were stationary. Every branch's deck, worker position, fish custody and payment were recovered after a binary round trip. The 80 actions bound the observation. They do not establish that every means of recovering the fish is exhausted. [All forks and reloaded states](cargo-control.json.gz)

For the proposed camp-timber choice, waiting until the current delivery crosses is a real alternative. A salvage preview would need to distinguish a reserved fish, an approaching worker, an occupied deck and an already completed crossing. A new one-way removal that can strand a loaded worker would also need a practical response at the actual site.

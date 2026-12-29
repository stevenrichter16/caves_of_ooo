from note import *
assert len(records('release'))==360 and set(records('release').values())=={'Passed'}
assert len(records('final'))==303 and set(records('final').values())=={'Passed'}
assert (p/'final-save-compatibility.json').is_file()
record(['full','light','continued','dry','gravel'],'''# Will this harvest fit?

The first time I gathered at the wet seam with the hand sieve I learned too late that the packet stayed behind. Leaving it there to dry is useful. A full pack should never block that choice. Could a traveler decide what to put down before using the deposit?

The C menu now states the current weight fit, or how many pounds to free and where the excess packet will land. The wet seam names the condition of the clay. Sill preserves the choice between lighter sand and a whole gravel packet. No confirmation or extra action. The transaction still checks the real load when the player gathers.

## Two loads at Morrowfast

* Continued two branches of the same earned visit at (58,11), tick 19250. The heavier pack was two pounds short. The lighter one had put down hand bellows and a watering grimoire. Back left both inventories and clocks unchanged.
* Both travelers chose Gather southwest. At 19260 the first had left packet 17125 on the seam at (57,12). Continue there showed 24% moisture, a pickup and no second gathering action. The lighter pack held packet 17125 instead. Both retained the same sieve. These are separate loads of a single save.
* A second Morrowfast stop at (58,12) showed the three-pound dry heap to the north. Back was free. Gathering at 3660 put dry spoil 15346 in the pack at 3670. The later wording pass added compass directions for overflow. It preserved this fit message.

## Sill and Cinderhold

Sill's old exposed-bank save gained its existing one-time recipe book on first load. Used that migrated baseline for the comparison. At (42,17) a soot gremlin occupied the target. C south, Everything here, Settling pocket showed both options. Back kept the same inventory and tick 1520. Choosing the two-pound gravel produced exactly packet 12318 at 1530. The gremlin missed. A new Continue preserved that packet and neither choice was still available. No extra sand was granted. Cinderhold's solid pump drops the washings at the traveler's feet. Checked that distinct destination natively, without a new visit.

## Scope and verification

The four guaranteed screenable mixtures use the chosen output and the existing harvest landing rule. Only disclosed, reachable, single-packet sources with a valid mixture qualify. No loot roll, new object, promise about future capacity or reservation at preview. No new weight prediction for variable yields, remains, loose quarry sweepings, individual sand or ordinary timber. A changed load must still govern the actual transfer.

Six expected failures and six controls before the change. All 360 focused cases passed. After a source review, added the unit-stack guard, shortened the Sill hint and named the landing direction. The overlapping final set passed 303/303 including exact fit, one pound short, unlimited capacity, altered stock, unavailable sources and the four actual yields. Independent design, source and recorded-play review. Private GameBootstrap on Apple M5, Unity 6000.3.4f1. No performance benchmark, full regression or new public package. An isolated traveler copy retained tick 24337, HP 11/43, location, money, inventory and tracked effects. Four production file hashes matched. Local evidence is in ~/coo-verification/runs/GatherPacket20261215.

A useful preview can make an inconvenient outcome deliberate. Keep the calculation beside the transfer rule and revisit if the product ever gains variable weight or a different drop location.''',
'**December 15 • Room for a harvest.** The same seam left one recoverable packet southwest or put it in the lighter pack. Sill gravel spent the shared sand choice and survived Continue. All 360 initial and 303 overlapping final checks passed. Private player only.',
'**December 15 • Predict the landing of known mixtures.** A load hint uses the selected packet and actual overflow cell. It leaves the finite harvest available at any load.',
'**Gathering for regional processing.** A traveler can leave wet spoil on the seam to dry or make room first. Sill shows the heavier alternative before it spends the sand. Four known packets share the rule.',
'Compare the steam condenser in the pack with C at two visible vents. Do two tiles draw from one supply or two? Keep individual vessel identity and access from either face.',
'Choose whether to carry a whole packet',
'The wet seam warns how much room to make and where to find the packet if you leave it. Dry spoil, the wash basket and whole bank gravel share the same capacity check.')

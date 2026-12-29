from note import *
assert len(records('final'))==318 and set(records('final').values())=={'Passed'}
assert len(records('release'))==514 and sum(v=='Failed' for v in records('release').values())==3
assert all(records('final').get(k)=='Passed' for k,v in records('release').items() if v=='Failed')
assert (p/'release-save-compatibility.json').is_file()
record(['wet','dry','examine','screen','continued'],'''# Morrowfast • What does the packet need?

At the allotment, a wet packet had no screening action even though Examine told the player to use it. Dry spoil asked for both a sieve and more room. Which would actually help? A traveler carrying a sieve ought to be able to tell that drying alone would work. A traveler without one needs to know about both. A capacity warning on an already carried packet would send either traveler on a wasted trip.

## What changed

A disabled Screen row now explains how to dry the packet and whether a working hand sieve is missing. Examine gives the yield before the tool is found. Kept the original two destinations where available. Comparing actual weights showed that replacing a carried packet with both grades adds no load. Taking material from a box is a separate calculation. No automatic drying or new processing command was needed.

Only a sole live wet effect on an otherwise admissible packet qualifies. The menu never pays with a wet packet. Stacks only suggest ground drying. The four declared mixtures are rain-loosened spoil, dry spoil, Sill bank gravel and iron washings. Quarry sweepings use a separate recipe with the same screening requirement. Knotflax winnowing, edited contents, invalid moisture and extra effects do not gain this advice.

## GameBootstrap on a private Mac player

* From the same 3660 stop at (58,12), C west gathered wet clay and grit and C north took dry spoil on separate loads. Both cost one turn. Selecting the unavailable row kept the packet, inventory and clock at 3670. The dry alternative only needed the sieve.
* An earlier traveler carrying hand sieve 7203 dropped the bellows and watering grimoire before gathering packet 17125 at 19260. Waiting 29 turns with it packed beside the public catch-cloth left it wet. The frame collects rain. It gave no drying action. A separate visit found an unlit campfire with no fuel.
* On the ground at (58,11) the same packet dried within 28 waits. The player took just that packet from the pile at 19550. Continue offered both destinations. Screening into the pack cost one action and kept the load at 27 lb. Another fresh Continue at 19560 kept two fire clay in 17126, one coarse grit in 17128 and the same sieve. Ground drying was played. Hot campfire drying was tested natively. Leaving grit, trading and forging were not played here.
* The initial gameplay pass covered collection through sorting. The final shorter copy was checked from pre-change saves, including both refusals, the wet reader, actual screening and fresh Continue. Independent design, source and recorded-play reviews completed. Review caught the need to scope the weight statement to carried packets.

## Checks

Six expected failures and five controls before the change. The first larger run passed 511/514. Three new tests selected both destinations instead of the pack command. Narrowed that selection and used the real hot field campfire action in all five packet tests. The overlapping final run passed 318/318 including those three cases. Apple M5, Unity 6000.3.4f1. Focused checks only, no performance benchmark or public release. An isolated copy of the traveler's save retained tick 24337, 11/43 HP, inventory, money, location and the tracked temper effects. All four production file hashes matched.

The important distinction is where the packet sits. Recheck the advice if a carried packet ever dries passively or a new recipe changes carried weight. Local run evidence is in ~/coo-verification/runs/ClayScreening20261215.''',
'**December 15 • Morrowfast screening.** The damp packet explains drying and a missing sieve separately. Ground drying, pickup, screening and fresh Continue kept both products and the sieve. The final 318 focused checks include the corrected destination tests. Private player only.',
'**December 15 • Packet readiness.** The manifest reader can diagnose one active wet effect without changing what a transaction accepts. Carried screening preserves mass. Stored outputs still require room.',
'**Morrowfast • Screen a known mixture.** Wet and dry gathering now lead to distinct tool and drying advice across five packet types. A hot field campfire dried all five natively. Ground drying and actual separation were played.',
'Before spending a finite deposit, check whether the traveler can tell where the packet will land. At the Morrowfast seam compare a full pack with the lighter load. Check dry spoil, Sill gravel and Cinderhold washings too.',
'Spot a wet packet before looking for another tool',
'The packet lists the real obstacles. Taking dry spoil saved the drying step. Waiting with clay packed beside a rain collector left it wet. Ground drying made the same packet usable with the carried sieve.')

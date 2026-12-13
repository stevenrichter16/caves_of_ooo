# Two destinations for Gantry’s grain

Elveth Westcloth offers hospitality at Gantry’s torn guest-cloth. She says the guest bowl is low. The exchange in the same town already buys two sheaves of emberwheat. Both jobs can now use the grain the player carries back from the northern field.

## The choice

On an older seed-65 save, the traveler harvested one sheaf apiece from two ripe cells at (4,3) and (3,3), then walked back to Gantry. At the host’s side the pack held two sheaves and two dried meat. The player had 50 drams, 9 XP and neutral Tent-Right reputation. The original Mac player showed **0 of 4** and offered no food handover. These same four items each have the ordinary meal capability. Requiring a roast would have added a step to food the traveler could already eat.

The host now names examples at first contact and when an existing guest-cloth job is reopened. Her offer shows the exact portions the traveler would spend. Four apples still suffice. The offer uses carried food and rechecks the quoted stacks, current site and job before taking them. Raw meat, unsafe food, marked freight and medicinal items stay out of the bill. Giving away a prepared meal spends the item without applying its effect to the traveler.

## Mac comparison

Both branches started from private copies of the same accepted job at tick 1300 with the pole down. The traveler could keep the two rations by taking the sheaves to Vellin Mosswick. His existing exchange took the original grain stack 9375, paid six drams and one healing tonic, and left dried meat stack 2707 untouched. After a fresh Continue at tick 1430 the grain was on Vellin’s shelf, the traveler had 56 drams and all three tonics, and the bowl was still unfilled.

At Elveth’s side the updated offer showed **4 of 4** and named both foods. Confirming it removed the two sheaves and two dried meat at tick 1300. One ordinary wait let the town register the full guest bowl and raised Tent-Right reputation from 0 to 2. The guest pole still needed repair. Elveth quoted 40 XP, which moved the traveler from 9 to 49 XP on collection. A fresh Continue at tick 1320 kept the full bowl, 49 XP, 50 drams and 2 reputation. Speaking to Elveth again offered neither payment nor another handover.

## Verification and limits

The original runtime failed three focused cases for the mixed bill, the labelled prepared meal and the replaced stack. Five controls passed, including the four-apple route. The final selection passed 178 of 178 cases, including the two earlier quest suites, the new food cases, eligible older meal values, acid contamination, cargo reservations and report replay. The private standalone Mac build succeeded with four warnings. The matched exchange branch used the preceding Mac player. No world items or currency were supplied for these branches. Independent reviews checked the final source, rendered offers and saved outcomes. A separate decode of the settlement’s condition list found it empty at handover, then containing precisely Gantry.GuestBowlFilled after the wait and after Continue. The twelve pinned older fixture files matched their original hashes.

The town records a filled bowl through its existing place condition. This playtest verified its saved flag and reward. It did not exercise an NPC eating the food. The host’s general greeting still mentions shade with the pole down, independently of the new handover. Review that greeting and the hospitality rule together before changing either.

The comparison turned on whether the traveler valued cash and a tonic now or the host’s job, XP and local standing. An exact offer matters when the host could take food the player intended to eat. A future visit where the player repeatedly drops a favorite provision to keep it out of the offer would justify a selection control.

[Saved outcomes and native results](observations.json) · [Harvest](harvest.png) · [Grain exchange](exchange.png) · [Food handover](portions.png) · [Report](report.png)

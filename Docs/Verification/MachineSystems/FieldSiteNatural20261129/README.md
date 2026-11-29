# A Stump snake investigates the stocked box

In the Stump fishing area, an existing sari-snake can investigate an installed camp box containing lake perch when the player has assigned a nearby camp guard frame. The snake takes up the investigation on an ordinary idle turn. It needs sight of the box and a short path to dry striking distance. Each original local snake and physical box can enter this encounter once. A release or relocation cancels the investigation and keeps that history. No extra snake appears.

## Ordinary play

The seed 65 run began from the previously earned guard assignment at tick 9080. The traveler walked to the trap, collected two lake perch from the weir, and selected **Put in camp box** from the pack. Box `71584` held the exact stack `71586` at tick 9110 and had 14 HP. The original snake `urqu:-1:s2` kept pursuing the traveler. The other two snakes stayed beyond sight of the box.

The traveler climbed to the world map, drank a carried healing tonic, descended one map tile east, and walked back into the original zone from its east boundary. At tick 9660 the traveler stood at `(79,12)` with 29 HP. The same snake stayed near the box and searched for six turns at the last place it saw the traveler. On its next idle turn, tick 9730, it chose the box. The following ordinary wait let it bite from `(46,13)`. This contact was outside the original west frame’s reach at `(43,13)`. The box lost 1 HP, both perch stayed in it, and the snake survived. The site recorded one completed strike. The player recovered no drop from this branch.

## Matched coverage and recovery

Fresh title-screen Continue restored the live investigation at tick 9730. In that private copy the playtest harness passed the native placement check and repositioned only the exact frame `71585`, from `(43,13)` to `(47,13)`. The frame, player, snake, stock, and tick were otherwise unchanged. This isolates the contact geometry. Ordinary Move would release the active assignment, as tested separately.

One ordinary wait completed the same snake’s strike attempt. The east frame stopped it. Box `71584` kept all 14 HP and the exact two perch. Native death left corpse `73595` at the dry contact `(46,13)`, with the original snake as source and frame `71585` as killer. The interception awarded no player experience. Ordinary movement took the traveler from the boundary back to `(47,13)`. The traveler selected the corpse from the objects on the neighboring cell and used **Harvest**. That action consumed the corpse and put one venom gland `73596` in the pack.

Saving at tick 10070 and using fresh title-screen Continue preserved 29 player HP and 28 XP, the exact two perch, the 14 HP box, the completed interception, the harvested corpse’s absence, and the one carried gland. The bay and box use their ordinary live rules. There is no claim of full site certification, defense against aerial threats, away encounters, or a profitable exposed site. The oldest matched contact trial still covers a deliberately supplied response and different approach.

## Checks

On the unchanged base runtime, the final seven-case test fixture had four expected failures at the missing reservation and three passing controls. The candidate passed 318 of 319 focused native cases, with the opt-in save-contract generator ignored. All seven new cases passed, including actual dry-contact pathing beside water, player pursuit taking priority, empty and unsupported targets, a surviving attacker, release and reassignment, and a native idle callback that takes the turn first. Independent review checked the source, raw gameplay receipts and private native save hashes. The verified play used Unity Editor 6000.3.4f1 on Apple Silicon. The standalone Mac build remains `c216af284`.

[Stocked box](01-stocked-box.png) · [Exact corpse harvest](02-recover-from-exact-snake.png) · [Recovered gland](03-gland-recovered.png) · [Gland after Continue](04-recovered-continue.png) · [Observations and archive hashes](observations.json)

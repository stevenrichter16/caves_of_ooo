# Brinna works while the traveler watches

In Cinderhold, a traveler who sells fire-moss to Brinna can see her use it before asking to trade. An upright weaponsmith with a due daily lot can spend one idle action at a ready, fixed forge within two clear squares. Brinna's authored counter is two squares from the public forge. Held quench material takes priority. An outstanding quench delivery still reserves its place ahead of ore. The existing sale, pickup and shop-opening rules share the same saved lot.

## Two waits at the counter

These runs started from the same private level 4 save at tick 7500. The traveler stood at (56,7) beside Brinna (55,7). The earlier Cinderhold trial supplied the district and starting conditions. The traveler had harvested the three fire-moss in the yard and sold that stack to Brinna for seven drams. No goods, funds or routes were added in this comparison.

After two waits, the previous player still showed three moss and only the ordinary long sword at tick 7520. In the updated player, the action starting at 7510 produced the message “Brinna Lowbank, weaponsmith finishes a flame-quenched long sword for the shop.” The saved stack 30805 went from three to two. New sword 30807 had one burning temper. Ordinary sword 30705 and the traveler's two choir-iron stayed where they were. A fresh Continue and then opening trade kept the exact same stock. The game log and visible-entity readout recorded the work. The isolated world screenshot displayed only the hotbar. The trade screen rendered the finished blade. [Brinna’s special and ordinary swords](smiths-shelf.png)

The special cost 57 drams. The traveler had 12 and could keep their equipment or sell the camp still for 48. In the purchase branch they sold the still, bought sword 30807 and continued with that sword and three drams. No hit or ignition roll was attempted. [Selling the camp still](selling-still.png)

## When the smith is elsewhere

In another play from the original sale, Brinna left the workshop before the lot came due. By 7700 she was at (31,16). Fresh Continue kept all three moss and the older lot. In a different Cinderhold save, Brinna was seated on a bed away from the forge. Waiting kept the one earned pump ore in her possession. Opening trade used her usual consignment service and produced the +6 fungal-edge blade. The traveler kept 50 drams, and another Continue kept the exact blade on the shelf. [Ore counter](ore-counter.png)

## Checks and limits

Two native cases failed on the previous runtime. All 274 selected final cases passed. Controls cover missing, distant and obstructed forges, sitting, a frozen worker, the last blocked stun action, quench priority and repeat shop visits. Independent source and recorded-play reviewers checked the result. Each of the traveler's version-8 pre-forge and post-quench saves matched its own isolated resave for pack item identities and counts (31 and 30), position, health, purse and sword state. The second kept all three temper effects. The checks ran on an Apple M5 with Unity 6000.3.4f1. The full suite and off-zone production were outside the run. [Compared saved state](observations.json)

# Before taking the whole bush or hive

## What exactly will Harvest take?

The bush said the fruit could be gathered. The hive mentioned wax and honey. Both disappeared after a single action. A visitor deciding whether to leave a patch for later had to spend it to discover that consequence. At the same locations in the earlier player, one trial gave three berries and another gave one honeycomb. The next rolls can differ. Naming a guaranteed quantity would be misleading.

Show the possible quantity and what disappears when Harvest is highlighted. F1 repeats it. Examine also explains where overflow goes. Keep the current single action and the world’s actual harvest rule. No confirmation, new growth cycle or extra roll. Giving the warning after taking the patch would be too late. If it got in the way of choosing the action, shorten the warning rather than add another screen.

## Player comparison

An earlier controlled Workshop checkpoint supplied the character and equipment, including high HP. From (15,15) at 4260 the private GameBootstrap player walked to the sources on separate branches. Before any change these steps reached (11,10) at 4310 beside bush 2116 and (15,18) at 4290 beside hive 2117. Both had only the plain Harvest label and flavor in Examine and F1. Separate attempts from the LooseFood checkpoint ended in death before reaching the sources. No results are attributed to those attempts.

The first revision got the C hint and structured Examine right but F1 still lacked the cost because that reader had no viewer. The final player used the same older saves. Cancel, reading details and saving all kept the original source, time and location.

- The bush northwest offered one to three wild berries. At 4320 the bush was gone and the traveler held two berries. Continue kept the fruit and bare ground. Eating one left one berry and restored two HP in this trial.
- The hive southeast offered one or two honeycombs. At 4300 the hive was gone and the pack held a single comb. Separate fresh Continues from that pickup let the traveler eat it for three HP in this trial or use it as a sticky coating. Both actions spent the same single comb and a turn. The coating action revealed a separate wording problem. The log said “You are covered in honey-covered” and then described the player as “the creature.” That reader remains open.

The previous comparisons are in ~/coo-verification/runs/DewRinse20261215/forage-path.log and forage-reader.log. The first revision and final play are in ~/coo-verification/runs/WildHarvest20261215/baseline.log and final-wild.log. The live comparison is about visible ranges and source consumption, not equal random yields on replay.

## Shared rule and limits

The VisibleForage tag on a source blueprint opts a public harvest into the existing preview. Reading the definition also covers objects already saved before that tag existed. Require the original product and a disclosed, current ground object. Read the amount and chance from the live part. Never create a product to make the forecast.

Berry bush, beehive, mushroom ring, mendleaf, saltbriar, grove-red growth, stoneburr, frost lichen and the Cinderhold fire-moss patch opt in. Hidden caches, loose bones, mineral seams, timber, cultivated crops, fixed work sites and seasonal replacements have different or undisclosed terms. Existing guidance about remains, claims, load and cutting still applies where relevant.

The old behavior failed 20 of 42 focused cases. The first revision passed 245 checks. After the F1 correction, all 454 focused cases passed. All nine variants used the live action in native tests with normal capacity and zero capacity, checking source removal, no second yield and the landing cell of excess items. Other checks include hidden sources, a substituted product, absent viewer, bad range, altered odds and containers. Only berry and honey had new private gameplay checks. Overflow was checked in native tests.

Separate existing traveler-copy Continue and resave matched tick 24337, HP 11/43, location, drams, inventory IDs and stored effects. The four production hashes still matched. No save migration. Independent design, source and gameplay review. Unity 6000.3.4f1 on Apple M5, private player only. The last build reported four warnings and no errors. No full regression, public package, Intel or frame-time claim. The practical lesson is to check the quick details screen separately from full Examine.

[Berry bush · one to three berries, and the bush is gone](berry-bush.png) · [F1 · read the likely yield without gathering](field-notes.png) · [Wild hive · one or two combs, with overflow on the ground](wild-hive.png) · [Harvested honeycomb · eat it or use it as a sticky coating](honeycomb.png)

# Watering a garden beside Sella’s dressing shelter

The traveler saved a seed from a harvested sumpsieve. With a single measure of clean water left, could they tell when watering would help and when to save it? The original watering menu named the flask and its cost. On an almost fully watered crop it offered the same action as on dry soil.

Highlighting a water vessel now shows how many additional growing rounds that measure will cover. If the soil already holds enough for harvest, the row says so and still lets the traveler water. Examine shows how much of the remaining growth the bed’s moisture covers. Both read the crop’s actual stage length, progress and water. Ten saved world ticks make one growing round. The preview advances no time and assumes no future rain.

## Two choices at the same bed

Two isolated Mac runs started at tick 7060 with the same seedling, a flask containing two measures, and eight measures of brine left in the other flask.

| Choice | What the player saw and did | Result at tick 7540 |
| --- | --- | --- |
| Water early | The highlighted flask offered two additional growing rounds. The traveler spent one measure immediately and a second when five more rounds were needed. | Ripe sumpsieve, empty water flask, 42 HP |
| Wait | The traveler kept both measures. When the soil dried, the flask offered seven growing rounds, enough for harvest. They spent one. | Same ripe crop, one measure of clean water left, 42 HP |

A local shower contributed to both paths. Ripening at the same time is an observation for this weather and this crop. The difference in remaining water paid for the next planting’s first dose. [Early top-up](early-top-up.png) · [Watering the dry sprout](last-watering.png)

## From carried timber to a town sale

1. The old seed-65 traveler started in Sella’s dressing shelter with one previously harvested pad, its seed, two timber, a camp still, a lit torch, one clean water and twelve brine. They made a wooden hoe from both timber, walked five squares, set the still west of them and tilled a new bed to the east at (35,12). Planting through C consumed seed 23318.
2. After using the original water, the traveler dropped the burning torch beside the still. Each of two distillations spent four brine and five fuel for two clean water. The torch also burned normally. The first garden crop yielded two pads and one seed into the pack. Planting that seed in the same bed grew a second crop, watered from the same flask. Both crops experienced a shower. [Distillation menu](distil-water.png)
3. The traveler left the second harvest on the ground and took the three packed pads to Sumphold. These were the original pad and the two from the first garden harvest. The elder paid three drams for all three. Fresh Continue kept the elder’s stock and the traveler’s six drams. Returning to camp and picking up all three ground items recovered two pads and one seed. [Ground pickup on return](recovered-harvest.png)
4. A controlled full-pack comparison used the same ripe save with 61 additional dried meats, bringing it from 28 to exactly 150 pounds. Choosing **harvest into your pack** reported zero packed and three left. Two pads and one seed remained on the bed through a fresh Continue. The ordinary garden runs used the traveler’s earned materials. No storage-box transfer was exercised.

The direct alternatives remain the [previous one-dram Sumphold pad sale](../SumpsievePadMarket20261213/README.md) and the [two-dram western seamleaf sale to Sella](../SeamleafHarvestTrade20261213/README.md). Neither requires tending a garden. Seed, timing and market figures above are specific to the sumpsieve trip.

## Verification

Private standalone GameBootstrap, ordinary keyboard input, Unity 6000.3.4f1 on Apple M5. The farm and capacity checks ran in an isolated profile. Two separate traveler save copies also opened and resaved with their original positions, health, money, inventory and effects. Four original save files matched their existing timestamped backup. No save-format changes. No frame-rate or other platform measurements.

All 363 final focused native cases passed, including regional crops, elapsed growth, hand watering, brine distillation and the camp still. Five quote cases failed against the original menu. Independent source review found the first draft could display a malformed clock or show a sprout’s progress under the seed label. Eight more native cases failed on that draft. The final readers and the growth clock share validation. A legacy timing control verifies the first real watering action starts the clock without retroactive growth. An independent recorded-play review checked torch fuel, both showers, the exact pad stack sold, both sides of the watering decision, and pack overflow. [Selected save observations](outcomes.json)

# Deadfall • Drowned Copse

[Both crossings, combat and the harvest](Deadfall.mp4) · [Two independent Combat Momentum levels](Levels.mp4)

Real foreground gameplay, with the two first arrivals and the clock staged on an isolated seed 65 save. The comparisons show the same locations at the same zoom and tick, first on d645aebd7 and then on Deadfall. Video crops, captions, holds and cuts make the 1440 × 900 play sessions easier to follow on a phone. The two walks start from separate copies of the same character.

## The knoll at (17,0)

![The original flooded woodland above the new walk to the knoll](line.png)

The narrow planks turn west over the water. The player picked up salvaged timber at (28,5). A sari-snake crossed the planks and two Maw-Toads came up from the other end. The player fought on top, drank a healing tonic, descended the west steps at (21,6) and walked south onto dry ground. The reverse crossing came back down the front steps to (40,12). The timber was still in the pack after Continue.

## The stage at (18,3)

![The original pools above the new timber stage with a dry way round](cove.png)

The player set down two dried meat, two sheaves and a grimoire to make room. The stage held a real hatchet at (42,6) and a bundle of timber at (38,6). A pursuing snake came up the steps. Two dagger counters and bleeding ended that encounter. F3 showed 20 points in Melee and Short Blades. The player saved on top at (38,7).

![The dead tree before and after the chop on the low lane](Cut.png)

After Continue, the player went down the east steps at (47,7), walked around the bank and used the recovered hatchet to chop the tree at (43,10). The two pieces of wood stacked with the first for three in the pack. Nothing was lent, inventory capacity stayed at 22 lb and no enemy was added.

![The player on top and underneath at the same coordinates](TwoFloors.png)

The player went through the opening into the water beneath the old hatchet position. Look showed the shallows and Tab showed the split planks at the same coordinates. Continue restored the player underneath at (42,6). The way out to the south was still open. The player came back up the front steps with 41 HP. The water here is ordinary shallow water. Trestle’s damaging bog mire belongs to the Causeway.

![The work stage at night with the clock advanced into rain](Night.png)

## A permanent level for the type and another for the class

![Melee reaches level one first, Short Blades catches up and both remain after Continue](Levels.png)

During the longer knoll walk, both dagger and fist contributed to Melee. At 60 points in Melee there were 50 in Short Blades and 10 in Unarmed. After leaving the knoll, Melee crossed 100 first, with Short Blades at 98. A later dagger counter raised Short Blades to level 1. These are normal combat rolls using the existing Momentum rules.

| F3 reading | Melee | Short Blades | Unarmed |
| --- | --- | --- | --- |
| After the counter at tick 40,970 | 1 + 15/100 | 1 + 5/100 | 0 |
| 56 ordinary waits later | 1 + 10/100 | 1 + 0/100 | 0 |
| 108 total waits, tick 42,050 | 1 + 0/100 | 1 + 0/100 | 0 |
| After Continue | 1 + 0/100 | 1 + 0/100 | 0 |

F3 still showed +1 penetration on average and +4 percentage points on eligible Short Blades afflictions. No clock jump was used for the decay comparison.

## Checks

- Both initial tests failed on the original flat layout. The first raised version passed its tests but the side steps could end on tiny islands. A new ground-only check exposed a failure on each seed. Dry tongues now join both landings to the lower lane, with the upper route excluded from that check. The first deck also obscured too much water. Its smaller successor has a projecting side walk, lighter cut edges, timber chips and a brighter axe head.
- All 382 targeted tests passed. The final five-seed checks counted 38 of 38 eligible ordinary sites with 801 walkable cells above plain water and 17 dry cave entrances. The seeds were 1, 17, 64, 65 and 777. Reversible movement checks cover the stairs, all upper cells, exits, focal point, cave entrances and stock before and after removing a low tree. Both example routes also passed real movement tests after loading with a snake occupying the first foot. Attempts to block the approach and top with a permanent wall failed.
- Five Continue comparisons matched by visible row including entity ID. The old flat visit retained 2,125 rows. The initial stage, looted deck, channel and later knoll visit matched 2,212, 2,214, 2,213 and 2,193 rows respectively. These comparisons cover visible state. Inventory, floor selection and F3 were checked separately in play.
- Only fresh ordinary wilderness gets these layouts. Named places and districts keep their own builders. Structural planks are protected. Loose items do not restock. Weather, lighting and sight still share some state between levels.

## Desktop performance

One matched pair at ticks 39,660 and 39,700, then three eastward steps from (40,12). These are map pass timings, not whole frame times. Terrain, population and the combat rolls differ. The small timing change during movement is inconclusive.

| Map pass | Previous tile writes | Deadfall tile writes | Previous ms | Deadfall ms |
| --- | ---: | ---: | ---: | ---: |
| Knoll arrival | 7,700 | 8,474 | 10.51 | 13.37 |
| Stage arrival | 7,614 | 8,480 | 7.58 | 9.51 |
| Mean per eastward step | 453 | 426 | 4.90 | 4.95 |

Both arrivals uploaded fog once. Neither three-step walk uploaded fog. Movement still checked 2,000 cells each step. The stage hatchet pickup wrote 415 tiles. The tree harvest wrote 392. Both checked 2,000 cells as creatures also took turns. The three inventory drops and UI return together cost one full pass with 8,400 writes. The F3 round trip produced no map pass. Idle windows after pickups, harvest and nightfall also recorded no passes or fog uploads. The new upper art uses the zone sheet, and the water reuses the existing atlas slots. The pre-existing ComputeBuffer warning appeared on quit. A long memory soak remains unverified.

# Portico • Ruin Field

[Watch the crossing and return](Portico.mp4)

Both pictures in the top row show the earlier game. The lower row shows the new courts. These are crops of the desktop player. The camera, world seed, arrival order and clock match within each column.

![Two streets before and after](streets.png)

## Where to go

- Seed 65, Beating (19,12). The broken court is west of the central room. Step west from (28,15) or north from (25,17). Look for the single turquoise keystone. [Full west comparison](court.png)
- Seed 65, Beating (13,14). The twin arches stand east of the central room. Cross from (46,21) to (55,21) or reverse the walk. The street stays open around the building. [Full east comparison](room.png)

The stone vault shelters only the dark paving at the back. The remaining top is exposed. Use Look on the upper floor to check cover. A roof interrupts glare exposure and protects against overhead dives. It does not cure existing thirst, stop a bite or prevent pursuit up the stairs. A tied bundle of dried meat can be taken once. The worn sun in the paving is part of the floor.

## Recorded play


I used an isolated desktop player in the foreground. First arrivals and the clock were staged. All climbing, pursuit, combat, pickup and movement after arrival used normal inputs. The video crops real gameplay for a phone and holds some frames. No personal saves were used.

**Twin arches.** In both the baseline and the final player I entered the west street at tick 39,660 and the east street at 39,700. From the east arrival I evaded a dive, crossed the west stair and picked up the ration at (52,19). The stack went from two to three. The snake followed me across the mosaic. I stepped out at (56,21) at 26 HP. The night view on that same street uses tick 45,670. Continuing from inside the vault restored the pursuit and the missing ration. The second escape ended at the same spot with a counterattack for four damage.

![Climb under pursuit, stand in the vault, descend to the street](crossing.png)

![Look before pickup and after Continue](shade.png)

**Single arch.** I set the night clock to 45,670 on another visit. The first approach hit the old sandstone wall. A sky-sari killed me there. I reloaded, drank a healing tonic, took the open street one row north and dodged two dives. After taking the ration at (24,13), I killed a pursuing sari-snake with a 14-damage dagger strike. A counterattack hit the sky-sari on the way down. I reached (25,18) with 24 HP. F3 showed 10 Melee and 10 Short Blades after the snake, then 20 in both after the second hit and Continue.

![Night climb, fight under the arch and south exit](night.png)

## Verification

- The first two examples failed on the flat baseline. The first placement window missed the arcade. Widening the search along the street preserved the brush and collapsed masonry. In the first build, stair art hid a snake. Moving the entire structure behind ground actors then brought brush over the arches. Only the two stair feet now render below ground actors. The vaults use the visibility of the cells they shelter. Structure and ration art are cached in the local sheet and released on zone change.
- Of 64 ordinary populated Ruin Fields across seeds 1, 17, 64, 65 and 777, 39 gained a refuge. There were 17 broken courts and 22 arcades. The other 25 stayed flat. Checks on the raised sites covered 20 cave entrances, cardinal movement in both directions, every usable tile, stair approaches and all four street exits before and after removing the food. New foundations occupy only previously reachable bare sand outside the roads, approaches and original rooms.
- Permanent blockers are refused on the walk and at the landings. A creature can still occupy one stair. Enemies can follow and can temporarily contest both. The player cannot dismantle the last support. Under the saved roof, the full exposure interval left a bareheaded player clear. On the next unroofed tile it caused Parched. Overhead protection used the dive cover check. The recorded dives missed while I was moving. A direct dive onto the roof remains unfilmed.
- Matched all visible rows on Continue for the stocked character under the arcade (1,677), the street below the single arch (1,382), and the original pre-change flat visit (1,795). A repeated arrival at the single arch matched 1,667 rows. Combat rolls can differ after loading.
- All 677 targeted checks passed. The final rendering, movement and Portico run covered 267 cases. A separate run covered 410 more across neighboring formations, visibility, glare, shade, combat and momentum. This was a targeted regression set.

## Desktop rendering costs

These are individual runs of the desktop player. Timing is noisy. Draws include the rest of the visible world.

| Matched event | Earlier writes | Portico writes | Earlier ms | Portico ms | Fog uploads |
|---|---:|---:|---:|---:|---:|
| West arrival | 5,205 | 5,249 | 47.59 | 44.25 | 1 each |
| East arrival | 5,669 | 5,735 | 12.55 | 13.61 | 1 each |
| Three east steps, mean per step | 549 | 549 | 11.33 | 8.81 | 3 each in total |

Both walks still check 2,000 cells per movement turn. The east pickup wrote 289 tiles with no fog upload. Staging night on the east street cost 6,123 writes and no fog upload. The Look round trip after loading and subsequent idle sample made no map passes or fog uploads. Loading the new masonry cost extra writes. There is no clear timing improvement. Unity still logs the existing ComputeBuffer disposal warning on quit.

The local comparison runs were soffitBefore, soffitSun, soffitBack, soffitMoon, soffitHome and soffitFlat. Earlier soffitTrial and soffitGold show the rejected layering. The private test player and input driver remain outside this repository.

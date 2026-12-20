# Sheafgate

[Watch the two walks, recovery stop and viper fight](Sheafgate.mp4)

The first frame of each comparison is the earlier visit. The second is the same location and camera after the change. Both already had the recent Spread ground art.

## Old Road (10,2)

![The north approach before and after](road.png)

The crate at the south turnout is the original spill. The north side is where carts can stop for repairs. Keeping the two aprons apart lets a driver take the narrow branch all the way to the north exit. On foot the same gap forces a choice. Stay above the lane in the workshop or come down and risk the viper for a dose of antidote.

The western shop has three entrances. The plank floor by the timber bin joins a strip of flagstones and the little brick tool bay. The iron tyre stays fastened to the bin when the last piece of wood leaves. Refilling it with something other than timber shows a parcel. The eastern rest stop has a medicine shelf, a woven resting area with a bed and chair, a barrel, a torch and a provision basket. Each apron has two side stairs and a recessed front stair.

![The timber bin before and after taking the wood](wheel.png)
![Taking the antidote from the first step](shelf.png)

## Hedgerow (11,2)

![The bee orchard before and after](honey.png)

A clover bank turns a corner beside the original hive and its three berry bushes. Cross the standing hedge to reach the honey basket or come up from the shrine side. The narrow eastern beds project over the walking track. Someone carrying comb can descend into the field to the south or continue along the new row of hives. The lower path stays open.

![Harvesting a hive leaves the others intact](comb.png)
![At the same crossing above and below the boards](crossing.png)

## Where the plans fit

Both sites are fresh visits on seed 65. The wheelwright needs an existing roadside spill and a clear northern branch. The hive bank needs a particular relationship between a berry patch, a hive, the hedge and the worn track. Every landing, exit and cave approach must still work after population. Older visits keep the landscape that was saved.

The two northern aprons share 110 raised cells including the workshop walls. The bank has 54. Across seeds 1, 17, 64, 65 and 777, the survey checked 46 ordinary hedges and 46 roads assigned a spill. Two gained these layouts, 30 had earlier upper routes and 60 were flat. Only seed 65 produced the two new layouts in this sample. The site rules are deliberately narrow. The other addresses still need individual review.

## What happened in the player

The isolated Mac player ran in the foreground at 1440 × 900 with desktop zoom. Captures are crops. The video samples motion at 24 fps, pauses on outcomes and skips some menus and repositioning. I staged the seed, arrivals and starting positions, and advanced the clock to tick 39,660 for the daylight comparison and 45,330 for the late light check. Ordinary input drove the walks, combat, use, rest and inventory changes. Both vipers were part of the population. Their positions varied between runs.

* In an early version, a dagger hit on the road drew a viper to the western stair of the first-aid stop. By the time the player reached (40,7), health had dropped from 40 to 12 and the shelf was still several steps away. The new stop puts it immediately north of the landing at (39,7).
* I walked up from (19,6), entered the workshop, took timber, left via the east doorway and the front stair, crossed the road and took the antidote from the first landing. The shelf emptied. The bed offered sleep when standing on it. A short rest advanced time by 60 ticks. I descended via the eastern steps.
* I came up from the northwest of the bee orchard and gathered two honeycombs at (24,6). I saved at (24,7), crossed the high boards from west to east, descended and walked north beneath the boards at x27.
* Continue reopened at (24,7) with the timber, antidote and two honeycombs. I went down the south stair and back up, then down on the shrine side. Back at the road I used the workshop's eastern stair, checked the empty bin and walked through the south doorway. The original cargo crate held one coin worth five drams. I climbed from the south to the resting mat and extinguished the torch. Relighting required a fire.
* On the southern verge a thrown dagger dealt three damage to a viper. It pursued the player, bit and inflicted poison. Drinking the dose from the upper shelf cleared the poison and returned a tonic flask. The earlier fight informed the shelf position. In this fight I was already carrying the dose.

![Game log excerpts for rest, honeycomb, the original cargo and the cure](actions.png)

## Persistence and rendering

The new upper visit matched all 1,773 recorded scene rows after a new process and Continue. Both previously visited maps loaded with their earlier flat layouts. Old Road matched 2,114 recorded rows and Hedgerow 2,075, including entity IDs. These comparisons cover recorded scene rows. No personal save was opened.

| Same seed and route | Before, writes / ms | Final, writes / ms |
|---|---:|---:|
| Hedgerow arrival | 6,382 / 19.69 | 6,522 / 25.86 |
| Old Road arrival | 6,439 / 5.63 | 6,803 / 12.94 |
| Four steps from (40,12), mean | 241 / 3.32 | 252 / 4.20 |
| Inventory return | 6,439 / 4.62 | 6,439 / 5.75 |

One run per build. Each arrival uploaded fog once. Movement still checked 2,000 cells per step. The four steps and the inventory return made no fog uploads. The new geometry increased arrival work and movement writes. These timings include concurrent computer load. Removing the timber checked 100 cells and made 228 writes. Taking the dose checked 87 and made 202. Harvesting the hive still checked 2,000 and made 599. None of those actions uploaded fog. Two 145-frame arrival idles and the 148 and 149 frames after the timber and hive changes made no paints or uploads.

The bin test uses the same sheet for timber, empty and other stock, including mixed contents, and checks disposal. Both the earlier and new players logged the existing ComputeBuffer disposal warning at quit. A long-running memory soak, every season and the remaining flat addresses are still untested.

## Automated checks

The workshop pass passed 55 of 55 tests. The revised landing and material states passed 32 of 32. Final regression passed 236 of 236, including the earlier crossings, kitchen safety and art suites. Across these three runs, 249 distinct tests passed. Each new stair was used in both directions. Occupying its foot temporarily left an alternative route. The tests checked a removed corner wall, separate remaining walls, the standing hedge, the low cargo, shade, harvest, support protection and post-load access.

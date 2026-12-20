# Waypost · two crossings in the northern Spread

[Watch the walks](Waypost.mp4) · [Farm comparison from Holloway](../Holloway/README.md)

## Rooms seen from above

![Old storefront above the new room, same position on the Old Road](comparison.png)

The first design in this pair was rejected. In the replacement the northern wall turns around the bed. The south doorway lines up with the crossing. The passage between the two side doors leads from the walk up to the cistern. Floors change from flags to oak and rush by the bed. Removing a wall changes the collision and the joins. Inventory lives in the room, independent of the floor and the roof.

![Tonic, chair and cistern](use.png)

Seed 65, fresh wilderness at (12,0) and (7,1). These are crops from the desktop game at normal zoom in a 1440 × 900 window. The opening comparison is enlarged twofold. Earlier views are above the revisions. The isolated test player used a copy of the same origin save, a staged daylight clock, controlled arrivals and selected starting positions. The storm, layout, paving, repair fault, stock and local wildlife came from the game. The pursuit used a staged snake. The film cuts between walks and omits the long trip to the gate.

The shared renderer uses the live town wall atlas. Wall connections use the four disclosed high neighbors. One high floor can change without altering its wall, its roof panel or the ground below. Peaked silhouettes, signs and simulated stock have been removed from this system. Old rooms keep their saved parts and cover.

![Barn, kitchen, timber store, sorting room and two summit shelters](rooms.png)

The barn leaves an opening by the water. The orchard's oven sits beside a brick aisle. The sorting room needs a straight carry east from the produce crate to Pell. The first wall plan blocked that route. The east entry now faces the work aisle. The summit layouts keep nine covered work cells and leave a way around the crate. An early version closed the end of the forest shelf. The final wall turns inward and stops short of the stair. I walked from (54,19) into cover at (54,16) and back on the north summit, then from (32,22) to (32,19) and back in the forest. The cover check switched on inside and off on both returns.

## Hedgerow · a reason to fetch wood

![Timber wicket before and after](wicket.png)

The hinge job at (9,5) used to show a gray plus. Sagging rails now mark the buckled hinge. A braced gate sits level and an open gate leaves a gap.

![Ten, eight, five and two hit points followed by bare ground](hits.png)

The standing gate has a separate wear state. Four blows in this run took it from 10 HP to 8, 5, 2 and finally down. I walked through the opening. The first build displayed the right image when selected directly but a hit failed to refresh the stationary gate. A change of damage band now marks the affected cell. The first hit checked 36 cells, wrote seven tiles and did not upload fog. The 12 frames cover the three hinge positions and four wear bands on one cached sheet.

![The high timber shed above the eastern trail](shed.png)

A broken wicket, lockbox, cross-trail hedge and haul barrel together make a place for a timber store. The shed's north wall fits just inside the long hedge. A fifth bay would have trapped a ground square beside the existing strongbox at (66,9), so the finished store has four bays. The supplies, boards, crate, roof panels and walls are separate objects. The two loads are real pieces of salvaged timber. The existing hatchet, barrel and strongbox stay below. The elevated boards step over the hedge and trail. The ground trail underneath stays open.

![Two board stacks taken separately, leaving the crate and floor intact](take.png)

After clearing both loads I walked south over the hedge to the barrel. From the lower east approach I passed under the deck to (60,12), then walked 61 ordinary steps to (9,4). The repair offered exactly the two timbers in the pack and consumed them. I opened the gate and walked south through it. During that trip a scrabbler killed a dog elsewhere in the zone. This pass does not adjust wildlife combat.

![Bent, braced, opened and crossed in rain](hinges.png)

## Old Road · a place to stop at a fork

![Old Road before and after](road.png)

A traveler can come off the northbound lane to find cover, a healing tonic, an empty waterskin and a cistern. Four flights connect the aid post, lower road, basket and berry beds. The two bridges turn a corner over different branches of the junction. Both roads keep their original paving all the way across. The lower wagon loop, original crate, sign, berry bush, steam vents, fallen beam, road spill and western cave stay on their own squares.

The templates look for actual occupants and geometry on fresh generation. The road needs a three-wide junction with spare land at its bend. The joiner needs a real hinge repair elsewhere in the enclosure. If the ground route, stairs or service access fail, the generator discards the new construction. Existing visits keep their original geography.

![First bush harvested, second bush still standing](berries.png)

I climbed in from the west, took the healing tonic, sat and stood in the chair, drank at the well, exited through the southern opening and walked over both lanes. One bush yielded three berries. I descended by the eastern stairs, checked both other stairways and walked below both spans from staged approaches.

![Dagger hit and pursuit under the crossing](pursuit.png)

A dagger hit the staged sari-snake for five damage on the low road. The snake followed from (35,12) to (39,12) below the deck. The dagger stayed on the low road at (35,12).

## Persistence and cost

- In the isolated player I saved above the trail at (63,12), exited, then used Continue. All 2,037 surveyed rows matched. I walked out past the depleted store, returned to the still-open gate and passed through. The aid station still had its furniture and the removed tonic stayed gone. A separate pre-Waypost visit to the flat road retained all 2,049 surveyed rows. In a third run, loading the saved former storefront retained 2,016 rows. Its former sign and pitched roof disappeared. The original one-wall footprint remained, with no replacement furniture or replenished timber. The comparison covers surveyed rows only.
- Matched samples in the two new locations compare the earlier storefront build to the room build. Neither painted the map during idle checks totaling 289 and 288 frames. Across four steps both checked 2,000 cells per move, with four fog uploads over 316 changed fog cells. Mean writes were 290 and 288, with measured pass times of 4.25 and 3.53 ms. The older flat comparison used 245 writes and 4.20 ms. Returning from inventory required 6,364 writes, zero fog uploads and 5.15 and 3.95 ms. Travel required a full paint in each case. The yard used 6,615 and 6,606 writes at 30.06 and 23.67 ms. The road used 6,632 and 6,640 writes at 12.03 and 9.93 ms. One paired run cannot establish a speed improvement. The pre-existing ComputeBuffer disposal warning on player exit remains. No long memory soak or full seasonal sweep.
- Generation at seeds 1, 17, 64, 65 and 777 found two suitable junctions in 46 roads and one suitable job in 32 hedgerows. Each road adds 134 high cells with four stairs. The timber crossing adds 33 with two stairs. These are conditional plans. The remaining addresses still need separate review.
- The wider Unity EditMode run passed 255 of 257. Both failures came from a rectangular test fixture choosing the fifth panel as the center, then walking south into a new wall after loading. The revised test finds the square with four covered neighbors, removes its roof and the board directly south, and verifies the player lands on that exact still-covered square after Continue. The rerun passed 58 of 58. Together the latest results cover 257 distinct passing cases. They include both sides of the stairs, temporary obstruction, attempts to wall off landings, removed panels and flooring, separate occupants, room joins at fog boundaries, wall destruction in the movement tests, storage and the route to the produce buyer.

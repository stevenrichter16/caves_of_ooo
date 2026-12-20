# Bridleway

The two sites share a rule. Climb once to reach supplies, cross a busy lane above the traffic and come back down to a different job. The lower road, wildlife and original supplies stay in place.

[Watch the two walks](Bridleway.mp4)

## The kitchen garden in Hedgerow (8,2)

The grain beds sit on the north side of the field track. The short western span crosses a standing hedge beside the original crate. The south arm crosses the track to two berry bushes. The east flight by the berries faces the turn for the cook and oven. The other way down leads to the southern fields. The cave descent stays at (10,13).

![The field kitchen and the same ground with the garden](garden.png)

## The south fork in Old Road (9,2)

The original drovers’ trough offers drinking water. The ground pass first gave it a stone rim and split reed, and the hitching post a timber rail and iron ring. A damaged post loses wood in stages. The generic prop atlas was painting over both sprites. The replacement applies only when the Spread catalog accepts the actual visible fixture.

![The post and spring before and after the ground pass](spring.png)

The cart turnout now leads to a loading shed. Eleven separate stone wall blocks, a hinged door, three floors and three removable pieces of cover enclose a torch and a barrel of lamp oil. A high crossing runs east over all three paving rows to the water stop. The apron below the spring is clear, so a traveller can take the empty skin down to the water. The third stair opens onto grass south of the fork.

![The road junction before and after the yard went in](road.png)

## What worked in play

These are cropped frames from the isolated Mac player at desktop zoom on a 1440 × 900 canvas. The private driver loaded the same seed 65 origin, set daylight, selected the map and staged the starting positions. The player then used ordinary movement, inventory and interaction keys. The video samples movement at 24 frames per second, skips some positioning and menus, and pauses briefly on the results.

* From (34,19) on Old Road I climbed the western stair, entered through the south door and took the flask of lantern oil. I crossed to the east, took the empty waterskin at (47,16), descended to the trough and filled it to 3/3. I went back up and down the broad southern steps, then walked north under the bridge at x43.
* In Hedgerow I climbed from the west, gathered one emberwheat sheaf at (43,7), descended the far eastern stair and returned over the farm lane. I picked wild berries on the south bank and saved at (43,15) on the upper level. After Continue I used the southern stair in both directions, came down toward the kitchen, and cooked the sheaf. The pack contained toasted emberwheat and wild berries. The cook was alive and at full health on this visit. I walked onto the cave descent from (13,13).
* In a separate fight I staged one sari-snake on the cart track at (33,19). The throw dealt five damage. The snake pursued the player up the stair, then followed from (40,19) to (44,19) on the crossing. The player ended at (46,19), with the original dagger still on the ground.

![Upper and lower movement at the same bridge](fork.png)
![Taking the lamp oil changes the barrel](cargo.png)
![The ripe row before and after gathering](sheaf.png)
![Harvesting one bush leaves the other](orchard.png)
![The oven and living cook at the foot of the bank](cook.png)
![Water and cooking receipts](receipts.png)
![The existing cave descent is still reachable](cave.png)
![A staged snake follows across the freight road](pursuit.png)

## Scope and checks

* The first EditMode run passed 71 of 71 cases. The regression run after the Sill update passed 186 of 186, for 227 distinct passing tests across the two runs. Across seeds 1, 17, 64, 65 and 777 the survey found two new crossings, three earlier upper routes and 29 flat sites in 34 Hedgerow and Old Road maps.
* Seed 65 first visits have 78 upper cells in Hedgerow and 69 at the Old Road yard. Both require specific work already present in the populated map. The other 29 flat sites in the five-seed sample need different plans. The arch at (8,7) and the Concord town site at (9,14) are excluded.
* The player loaded the pre-change road save, then revisited the farm. All 2,085 recorded road rows and 2,069 farm rows matched the earlier visits, including IDs. The new upper save matched all 1,256 recorded rows on Continue. These surveys cover the recorded scene rows only.
* The removed fungal platform is absent from the build. A fresh visit to Fruiting Wall (6,0) walked east onto grass at (64,18). The [clearing in rain](clearing.png) and the pre-existing source artwork remain. No old player world was opened.

## Rendering counters

The before, ground and final samples each used one entry per zone, four steps on the same road from (40,12) and inventory open and close. The final build includes the concurrent Sill update on main. Timings include differences in system load. The two earlier comparison images show the baseline above the new scene.

| Measurement | Before | Ground art | With crossings |
|---|---:|---:|---:|
| Hedgerow arrival, writes / ms | 6,375 / 19.14 | 6,375 / 28.56 | 6,575 / 29.03 |
| Road arrival, writes / ms | 6,401 / 5.07 | 6,401 / 8.48 | 6,585 / 11.07 |
| Movement, mean writes / ms | 302 / 3.69 | 305 / 5.20 | 310 / 3.66 |
| Inventory return, writes / ms | 6,502 / 4.57 | 6,506 / 8.08 | 6,506 / 4.22 |

All movement samples checked 2,000 cells per step with four fog uploads in total. Inventory return took one full pass and no fog upload. Each arrival uploaded fog once. The new routes increased arrival work. Emptying the barrel needed one incremental pass over 92 cells with 142 writes and no fog upload. Harvesting the wheat still checked 2,000 cells and made 1,036 writes with no fog upload. No paints or fog uploads occurred over the two 145-frame idle samples or the 157 idle frames after the harvest. The timings are too variable to infer a speedup. Continue monitoring arrival and harvest cost.

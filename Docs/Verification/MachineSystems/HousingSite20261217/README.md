# Try a plan in the clearing

## Can I finish with what I have?

In the pack, choose a trail hut or workroom drawing and **Try plan here**. Arrows or the D-pad shift the outline. Enter or A turns it clockwise. Click the direction, Rotate or Back buttons for the same actions. Esc or B returns to the drawing’s actions. The gold square follows your position relative to the plan. North stays up. Turning the four by four keeps all four corners fixed.

The left side shows what belongs on each square and what you can see there now. **Here** counts matching personal fittings and usable-looking stretches of stone along a planned wall. **Pack** counts loose pieces. **Need** shows the remaining materials. A question mark means unseen squares could change the answer. The paper's ordinary packing list and shop order still price a fresh room.

![Ten walls are already in position. Five more in the pack complete the wall supply.](north.png)

## Same stock, three entrances

In a private copy of the [workroom trial](../HousingBenchPlan20261217/README.md), the traveler resumed at 34,13 in Overworld.12.9.0 with 80 of 90 lb, five loose panels, door, box, bench and paper. There was an older hut nearby. The earlier purchasing trial used a controlled budget and pack limit. No further materials or cash were supplied here.

At tick 5590 a fresh room would need ten more panels weighing 10 lb. At this site the **north** and **east** doors both left all ten standing panels where they belonged. The outside step was visible and open at either entrance. A one-square shift east reduced the count to five in the north-facing trial. Restoring the outline brought it back to ten. Turning and shifting, backing out and saving took no turns. After Continue, all 24 surveyed fittings in the area and the 20 direct pack identities still matched.

The initial idea was to avoid a bush on the eastern edge. Actual C placement accepted a panel on that bush at 37,14 in the earlier clearing, taking one turn. A bush alone is a poor reason to shift a building. A more useful comparison came from rotating the layout toward a standing wall.

![A panel occupies the south doorway. The preview suggests moving it.](south.png)

**South** matched nine panels and left the proposed door blocked. With five panels still packed, the headline was one short. Taking up the panel at 34,15 and walking back to the center took three turns. The revised preview showed the open outside step and six panels in the pack. No shopping trip.

![The same drawing after lifting the obstructing wall.](recovered.png)

## The build still has to work

Continued at 5620 with the gap open. Installed the south door first, then five panels. C offered the bench but refused the final wall at 36,14 from inside, outside and diagonally. Lifting the next panel alone did not help. Lifting the adjoining corner too let the traveler close the east wall, replace the corner, then finish beside the open doorway. The order matters because placing a wall must preserve a visible way around it. This took extra work. The preview checks supplies and visible conflicts, and does not solve the placement sequence.

Installed the bench north of center and box to the east. C and Examine both reported enclosed walls with open sky. At 5910 the south build had taken 32 turns from the matched start including the failed approaches and refit. The old hut stayed in place. All ten original panels remained in the workshop. Panel 17617 moved from 34,15 to 34,11 and 17618 moved from 35,15 to 36,14. The eight parts from the starting pack were all present. The paper stayed in the pack.

![Hand-built room with its bench, box and southern exit.](finished.png)

Continued with a virtual controller. The closed south door hid its outside step. Opened it, walked out to 34,16, came back to center and checked again at 5980. The step now read open. All 18 planned parts counted in both cases. Closed the door, returned to center, saved at 6010 and compared the stored identities and coordinates. They still matched. In earlier trials on the first preview build, north and east each showed 18 with their matching closed doors, then an open outside step once opened.

![After Continue, the door is counted without revealing the square beyond it.](closed.png)

## Scope and review

At the Sill counter the small plan turned four ways at tick 5290. The final version explicitly directed the player to try a clearing outside town. It gave no stone credit there. The controls were exercised with keyboard, pointer and a virtual gamepad. Some automation attempts needed correction to match a button by its text prefix and to confirm a controller selection instead of looking for a keyboard shortcut. No simulated placement bypass was used.

The initial native run had 22 missing-action failures and one passing control, then 23 passes. Review exposed temporary hazards adding a replacement part, torn awnings losing their credit, open thresholds counting as landings, and non-bare door sites. The south play trial also exposed an unhelpful shopping suggestion. Seven additional tests failed on the first version. Final focused EditMode run passed 1,817 of 1,817 including all 30 site cases in 88.9 seconds of test time on the local Apple Silicon Mac. Independent source and recorded-play review found no remaining blocker. Stone credit, hidden occupants above rock, torn cloth, edge cases on missing papers and temporary coatings were exercised natively. The outdoor stone build itself predates this preview.

The view reads up to 25 layout squares and the outside step. It never reserves anything, reads a box inventory on the ground, installs fixtures or saves a plan instance. The separate traveler copy resumed and resaved at tick 24337 with HP 11/43, 32 sampled inventory identities and the three effects on sword 2075 retained. All four protected source hashes matched. Private build only. Full regression, public Mac, custom drafting, automated route checks, guest access and commissions remain separate.

The next improvement should help when the materials are sufficient but the order of placement fails. Explain the visible detour rule at a refusal before suggesting any panel to lift. Only recommend an exact change if it can be verified without consulting concealed occupants.

## Finishing the last wall

Which part of the job has to stay open? From the same resumed gap at 5620, tried leaving the door out, lifting two pieces early, and moving one panel directly. The priority was a usable exit with the same materials. These are further ordinary-control trials of the runtime above.

At 35,14 the last wall square lay immediately east. With the south door installed and open, C offered a bench. With the door still packed, C offered a bench and a door. Neither list offered a wall. **Build with panels** from the pack showed the passage warning. Across these trials, leaving out the door alone did not solve the problem.

| Corner still in place | Same target after lifting the panel immediately south of the traveler |
| --- | --- |
| ![Moving the southeast corner north is refused in red](move-blocked.png) | ![With room beside the door, the move now shows green](move-open.png) |

Use C toward the southeast corner, then **Manage fitting → Move**. The red target refused confirmation without spending a turn. Cancel, take up the panel directly south, then try moving the corner north again. The green move kept the corner panel's identity, 17659, and took one turn. Place a panel in the empty corner. Fill the square beside the door last. Those four actions closed the gap from 5740 to 5780. The doorway stayed open until the bench and box were in.

| Sequence from the same gap at 5620 | Last tick | Turns to the same closed workshop |
| --- | ---: | ---: |
| Door first, test several approaches, take up two panels, replace by hand | 5910 | 29 |
| Lift two panels early, finish the east side, replace both, fit the door | 5860 | 24 |
| Door first, lift one panel, move the corner, fill both remaining squares | 5840 | 22 |

The difference includes walking, door timing and approach attempts. It is specific to these sequences. A separate Continue and resave kept each of the last two layouts. Both showed 18 in place, the same object identities, positions by kind and carried items as the first completed trial. Individual panels traded positions. No new carry limit, recipe or movement exception was used. Independent review checked the comparison.

The current C list can still hide a refused wall when the bench fits. Give a short explanation when a **visible** gap would lose its way around. A failed placement alone does not establish the visible cause. A reservation, concealed hazard or protected landing may also refuse a wall. An exact panel suggestion needs independent visible evidence that it helps. One usable kit should stay directly selectable.

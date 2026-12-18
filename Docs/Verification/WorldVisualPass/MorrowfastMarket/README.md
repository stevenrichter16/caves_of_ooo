# Morrowfast • the way round the cistern

December 18, 2026 • Named Grovelands settlement at (3,6). This is a presentation pass on an existing town. Its five buildings, door cells, approaches, inhabitants and trading rules stay in place. The [original walk study](../CinderholdYard/morrow-plan.png) shows why the pavement forks.

## On foot

![The north approach and market, before above and after below](square.png)

The two guards frame the oath arch. Paving leads south to the cistern and the green canopy. Cart tracks swing below the well, then turn toward Sella’s red canopy. Worn grass leads around the back instead. Those surface marks have no effect on speed or pathfinding.

[Cross the bridge](walk.gif) • [Pass under the arch](arch.gif) • [West bank before and after](bridge.png) • [Inside the Dry Hem](guesthouse.png) • [Sella in heavy rain](sella.png)

These are cropped captures from the foreground Unity Mac test player. The scene and first clock were controlled. Seed 65, tick 39660 on arrival, daytime at 4140. The clock advanced through ordinary movement, including into heavy rain. The comparison stills show matching positions at 1440 × 900. NPCs can wander between trials. The short loops condense a sequence of real inputs. The earlier plan is a diagram.

- From (38,10) walked between Nemm and Hesta to (40,1) in 11 steps. A first attempt hid both posts when standing under the hanging knot. Now only the occupied piece yields to the actor. Invisible anchors, replacement art and removed owners withdraw the old pieces.
- From the west bank at (21,14) crossed the actual bridge, passed Pell and turned below the cistern to reach (48,20) in 33 steps. From a fresh Continue walked south of the handcart to the same place in 37. Both approaches reached Sella at (47,20) and showed the pickup terms. The traveler had no qualifying delivery. No purchase or contract was completed.
- Opened and entered the guesthouse, duty room, archive and kitchen. On the original tour Mossfoot got in the way on the way to the rope shop. Replayed the shop separately from the bank, opened the door, entered, left, closed it and opened and closed Inventory. No combat was forced in this town.

## A real change to the square

![Removing the cistern while its bucket stays behind](cistern.png)

In an isolated copy used the ordinary remove action on the rain cistern at (40,14). Its entire sixteen-cell body disappeared. The nearby bucket and both stalls remained. Saved, exited and used Continue. All 2,000 cell records and all 982 visible survey records matched immediately after loading. Walked five steps north through the former basin from (40,15) to (40,10). No player save or release build was opened.

Only fixed tile indices and the list of dependent squares are cached for each large piece. The game checks the current owner, position, visible anchor and actual blocking cells. A wall behind the western planter or the inn barrel stays solid when the stock is gone. Water in the cistern has two small animated sections. Fog does not retain a hidden owner.

## Checks and limits

- Of 727 targeted Unity EditMode cases, 726 passed on the broad run and one old guesthouse assertion failed. It expected an unseen creature to be named. Updated the test to require anonymity until the threat is actually visible and to check refusal at no cost both times. Rest behavior is unchanged. The focused rerun passed 28 of 28, including the corrected guesthouse case. Coverage includes the 27 new tests, live owner removal, hidden and displaced art, the arch crossing, wall lighting, door movement, persistence, the bridge and nearby regions.
- No paints or fog uploads in 107 idle frames. The removal triggered one local pass over 51 cells with 64 writes and zero fog uploads. Opening and returning from inventory still causes a full refresh.
- In the matched 1440 × 900 comparison, the old and first new square took 6,380 and 432 layer writes per paint on the direct walk, 6,403 and 457 on the return lane. Recorded paint means were 31.16 and 3.92 ms, 32.39 and 4.18 ms respectively. These figures measure a particular renderer pass, not frame rate. Enabling the shared fog path adds a fog upload per moving paint. Both versions still inspect 2,000 cells on each full walking paint.
- Later runs added furniture. The display changed to 3024 × 1710 during one of those walks, so its timing is excluded from that comparison. The final isolated build repeated the north gate and direct approach after fixing the masonry under mounted goods. See oWall. The final direct walk averaged 434 writes and 3.81 ms per paint across 33 full paints. Separate timing for the final arch approach averaged 543 writes at 3.87 ms. These runs included extra pauses for captures.
- No exception in the six market and doorway runs. Existing ComputeBuffer disposal warning on player exit. No long memory soak, night tour or combat trial here. The town has no alternative generated street plans. The two [proposed field plans](../../../DesignLab/BiomeLayouts/spread-fields.png) are a different effort.
- Local verification under ~/coo-verification/runs/SoddenShale20261217. Baselines castMorrow, castMBack, oDoorsOld and oRopeOld. First comparison oLookSquare and oLookBack. Expanded art oTownSquare, oTownBack, oTownRooms, oTownRope, oTownRemove and oTownReturn. Runtime and tests used clone4 only.

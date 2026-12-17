# Can I stand here during a dive?

C and Examine at your nearby fitting describe your square. Look describes the square under the cursor. In a three-by-three workroom, an intact shade awning on the center square covers the whole floor. One step from the north landing into the doorway takes you outside its reach. Walls alone leave the sky open. A damaged awning can still block glare.

## Why carry the cloth?

In a controlled Sill yard the same saved traveler had 28 HP and two actions before a sky-sari landed. An awning was in the pack. The sky-sari and cloth were supplied. Ordinary AI chose the traveler and committed the dive. Both branches began from the same saved mark, then used ordinary controls.

| Two waits | Set the awning one square south, then wait |
| --- | --- |
| ![The bird strikes for 28 damage and kills the test traveler.](exposed.png) | ![The dive breaks off at the cover and the traveler keeps 28 HP.](covered.png) |

This was an open yard. The bird was not spawned inside the house. Walking clear of the marked square remains a lighter alternative. The placement costs one turn and the cloth weighs 16 lb. One trial hit the right arm and a repeat hit the body. Both exposed travelers died. Neither covered traveler took damage. The existing attack rule is unchanged.

## Walking the boundary

The [rock-backed workshop](../HousingRoom20261217/README.md) used supplied stock and a supplied stone face. Two snakes were moved away in the earlier setup. One cloth was supplied here. A bare workroom showed the walls and open sky. Centering the cloth then covered all nine floor squares. Opening the door kept that footprint. The first version failed to explain the exposed threshold. After the fix both readers there showed open sky. Looking inward showed protection one step away. Stepping back in changed the close reading too.

| Look at a diagonal floor square | Stand in the doorway and check the wall | Check the bench under damaged cloth |
| --- | --- | --- |
| ![The northwest square is within the awning.](corner.png) | ![The open door square is outside the awning.](doorway.png) | ![Shade remains but a dive can reach the traveler.](torn.png) |

The open workshop still made one steam condenser from spike 17601 and clay 15341. The other clay stayed in box 17597. After Continue the player canceled a move, then used the controller to move awning 17625 east one square. The west row lost cover and the other six squares kept it. Taking it up cleared the footprint. A fresh Continue retained one packed awning and condenser 17626. On a separate copy a supplied BrokenEffect kept shade and removed protection, including after Continue.

## Rules and evidence

The square underfoot uses the live dive rule. Look requires disclosure of the source and the target. One visible torn cloth and a second unseen intact cloth give the same remote description as the torn cloth alone. Attack and condition information, fire timings and ground hazards take priority. An ordinary open yard needs no extra line. An enclosure never sets IsInterior. Distance still determines a canopy’s reach. An extended radius of two crossed a wall in a native case. That radius was supplied for the test.

[Receipts, counts, selected traces and saved inventory checks](receipt.txt) cover 1,416 focused EditMode passes, including 18 new cases. Seven of the first eleven failed before implementation. Independent review added overlap and hazard cases that both failed before correction. A three-case run caught the open doorway omission and exposed that two older oil checks depended on registry order. Both now load and restore shipped liquid definitions and require the duration and slippery warning. The three passed alone and in the wider selection. Independent review covered source and the recorded comparison. The threshold text was replayed after that pilot.

Private GameBootstrap on an Apple M5 used Unity 6000.3.4f1, a separate save path and an input driver. World frames and interface captures are separate. A copied existing traveler retained tick 24337, HP 11/43, 32 carried entries and the three effects on the tempered sword after Continue and resave. All four original file hashes matched. No save format change, public package, Intel run, performance benchmark or full regression. Raw records are in ~/coo-verification/runs/HousingCover20261217. The useful next check is what a builder can see **before** placing a piece. Travel, named homes and worker access remain open.

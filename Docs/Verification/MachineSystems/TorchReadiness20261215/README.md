# When can I light this torch?

In Cinderhold, is another turn of drying useful or should I move closer to the fire? A traveler with a damp torch needs to know whether moisture, access, or the source of flame is the obstacle. A dry-first rule would add a wasted turn. A single wet warning for everything had hidden two different thresholds.

Both torches and wickrush candles now describe the actual ignition limit. More than 35% moisture prevents lighting. More than 20% increases incoming shock. Other wet objects get the applicable general effects. The Light action explains range, fuel, thawing, or how to hold or set down a packed light. It keeps working fire-moss and lamp options available. A quoted source cannot silently become another tool. An interrupted action cannot charge a strike or undo an independent strike.

## What the traveler saw

- [Before](before.png), the 27% loose torch claimed it doused flame. Light looked available, then refused after selection. The same old checkpoint, at (36,11), had a burning campfire at (34,11).
- [At 57%](soaked.png), Examine gives the 35% target. This separate branch used the earlier supplied awning. It demonstrates the instructions, not an attempted wet ignition.
- [At 27%](blocked.png), Light now explains the missing flame on highlight. Enter stayed in the menu. Returning to play and saving kept tick 7540, 10 HP, 42 fuel, 27% and the same torch on the ground.
- [One step west](ready.png) brought the traveler to (35,11) between the fire and the torch. The torch was still at (36,11), now at 26%. The player chose Light from the east cell. Walking cost one turn, then lighting cost one more. The torch dried and began burning fuel.
- [Fresh Continue](continued.png) at tick 7560 kept the exact lit torch, 41.7 fuel, 441.5 temperature and the Extinguish option. Examine estimated about 140 turns left.

The alternative was to keep drying or bring a portable source. A useful hint let the traveler skip further drying. The earlier trial also showed why merely changing the text was insufficient. Lighting a loose torch had not charged its turn. The actual Light row now declares one turn.

## Checks and limits

The broad focused run passed 582 of 583 cases. After correcting the visibility setup in the sole failing test, all 190 cases in the overlapping rerun passed, including that exact case. The player code was unchanged.

The first 23 new readiness cases failed on the earlier behavior. Review exposed two additional faults, a competing debit and a changed ignition source. The test for a disappearing free fire initially placed the coals in an unseen cell. Its corrected fixture explicitly verifies that the menu offers free fire before removing the coals. Striker substitutions, exact thresholds, candle, held light, frozen and empty cases are native checks. The live action used a loose torch, not a flint or candle.

Independent source and recorded-play review found no remaining blocker. A private Mac GameBootstrap player on Apple M5 used the December 1 Cinderhold approach and the earlier rain branch. A separate copy of the traveler's current save continued and saved at 24337 with the same 32 inventory entries, HP, location, purse and three existing equipment effects. Four original file hashes matched. No save schema change, public build, performance benchmark or full regression in this pass.

Private receipts are in `~/coo-verification/runs/TorchReadiness20261215`. See prior.log, verified.log, final.xml, proof.xml and final-save-compatibility.json. Use the same comparison for other previews. Check the turn clock as well as the visible result.

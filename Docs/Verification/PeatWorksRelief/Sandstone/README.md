# Sandstone beneath the ferry

December 17, 2026 · Mac desktop player · 1440 × 900 · World 2

## Reading the stone

The traveler keeps the same coat and movement when descending from the wetland. The cave floor has broad bands of silt with small flakes. Layered, irregular faces are natural sandstone. Squared blocks are harder masonry. Rubble stays low and passable, and the taller stone spike still blocks movement. The timber ladder leads up. The darker stair opening leads down.

This treatment uses the ordinary shallow cave check under the Sodden biome, including its exclusions for authored locations, lairs and superseded zones. The surface's stored map and clock are unchanged. Only disclosed terrain receives remembered colors. A vein, a chest, wall condition or a cast shadow needs a visible source. The chest shares its body with the accepted mimic disguise and locked chest. No artwork selects an action, alters collision or adds a light source.

## What the player did

| Views | Check |
| --- | --- |
| [Arrival](Arrival.png) · [Ladder](Ladder.png) | Loaded a private version 8 copy at 63,13 below the landing. Stepped north. The ladder reappeared under the bank and the traveler remained distinct from the rubble. |
| [First chip](Chipped.png) · [Last blow](LastBlow.png) | From 64,16 the first blow east took the block from 40 to 39 HP. The crack widened in the last quarter of its health. At 1 HP the block was still solid. First chip compares two frames of the updated player. |
| [Opening](Opening.png) | The fortieth strike left rubble. Walking onto it exposed the chest and a seam beyond. Broke the second block directly south, then moved south and southeast. |
| [Chamber](Vault.png) · [Harvest](Harvest.png) | At 66,18 chose Harvest to the east. Received two pieces of glow-quartz. The closer vein cleared and the other stayed in view. |
| [Continue](Continued.png) · [Return](Returned.png) | Quit and continued in the chamber. Both gaps remained passable and the harvested seam was empty. Climbed back to the bank, fought a bandfrog and descended again to 63,13 at tick 10130. |

The old and revised players took the same route from the same checkpoint. All eleven paired surveys of visible objects matched from the first step through the harvest.


## Five stages of damage

![Seven views for each wall, from intact stone to rubble](Stages.png)

Each row follows the same wall over successive blows in the Mac player. The HP labels come from the wall at the time of the screenshot. Both materials show the first chip, a fork at 75% HP, a split to the base at 50%, a crumbling cap at 25% and a ragged core at 10%. A heavy blow can skip stages. The wall blocks passage until destruction. The shape of the crack stays consistent as it grows.

[Before saving and after Continue](Persistence.png) shows the natural sandstone wall at 61,9. The wall retained its split at 15/30 HP in both frames. In a separate run the traveler broke that same wall and walked onto its rubble. Only the existing destructible HP is saved. A surviving wall now refreshes on impact even if the player stands still. Examine uses the same visible state, and remembered stone hides damage.

## Verification and limits

- Two strike tests caught missing redraws when standing still. Two more caught missing transitions at 30/40 and 22/30 HP before the extra stages. Tests now step through every positive whole HP value for each material, check movement blocking and compare the portraits.
- The final focused run had 313 passes, zero failures and one skip. The broader run on the same code had 1,435 passes, zero failures, three inconclusive results and one skip. These runs overlap. The allocation counter missed a known allocation, so it could not validate those checks.
- Unity 6000.3.4f1 built the isolated Mac player with four warnings and zero errors. On an Apple M5 with 32 GB, the 11 full environment redraws averaged 5.48 ms (peak 6.10), down from 15.32 ms (peak 17.29) on the same walk. Incremental updates rose from 55 averaging 0.039 ms to 78 averaging 0.326 ms (peak 0.766). These are short samples of environment drawing alone. They do not measure the full frame or GPU.
- In the private test the traveler descended another floor via 40,12. Three connected walls there retained 22, 15 and 3 HP across a round trip upstairs. Authored locations, other regions and other kinds of wall retain their art. Dark remembered terrain still has abrupt edges in a few places. The normal save and installed player were left alone.

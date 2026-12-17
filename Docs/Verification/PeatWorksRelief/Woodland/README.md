# The flooded wood and nearby silhouettes

December 17, 2026 · Desktop Unity Mac player · World 2 · 1440 × 900

## What changed

The two-step cue now follows the visible non-player actor, storage or liquid container, or equippable item selected by C. It is a hint about the object. It does not discover contents, identify allies or enemies, promise reach, or change the actions. A cell gets one cue, including diagonals. Focus brackets take priority.

[Three designs in play](approaches.png) compare the same two creatures and the same landing without advancing time. The player chose the silhouette. The full ground ring could read as feet and a floating line could be mistaken for a health bar. The renderer samples the alpha of the displayed frame, clamps neighboring samples to that sprite, and draws only a translucent outer pixel. A covered item underfoot, unsupported shader, packed sprite or incompatible scale gets a ground ellipse instead. Walking actors lend their pose. Replacing a body reuses the same cue slot.

The Drowned Copse uses the existing water bank masks, 12 snag designs, broken reflections, pale bark, a connected acid rim, distinct frogs and the traveler's hood. This applies to ordinary Sodden copse sites that pass the existing location checks. No terrain generation or collision changes. No new save fields. Brighter material edges and nearby outlines are separate signals.

## What I played

Captured in the foreground in a private verification app and save directory. The earlier comparison used a2dcc3554. A controlled landing and a copied fight checkpoint keep the important subjects in the same positions. The walk north and east used real movement. The outcome of a second walk can vary. One trial lost a bandfrog to a greatdew before the traveler reached the pond.

| Comparison | Observation |
| --- | --- |
| [Landing](dock.png) | Sumphold 66,18 at tick 7680. Eight old marks became two outlines for the crate and cutter. No cue on the boat frame or duckboards. One step east cleared both on this run. |
| [Two foes](frogs.png) · [Second attack](hit.png) | Continue at 5,23 at tick 9030. The maw-toad and bandfrog were aligned vertically. The first eastward attack left both outlines intact. The second killed the toad. Only the bandfrog retained a nearby outline. The separate action brackets could still point at the remains. |
| [Dawn](wood.png) | From the previous run's post-pickup save, east four, north one, wait twelve turns, north three. Reached Overworld.16.5.0 at 26,24, tick 8430. The woodland still has a regular planted spacing in places. |
| [Acid](acid.png) · [Full view](beam.png) | At 36,18 the three marked reeds and five marked acid cells became unmarked. C northwest still allowed skimming the crust. The pool at 37,17 held 60 measures before and after. On a separate walk C east at 39,21 offered hauling the fallen beam or cutting it up. Cutting gave two timber and allowed movement onto 40,21. |
| [Tree removed](tree.png) | From 21,21, C north then H gave two timber. The wood cleared above the water and the traveler entered 21,20 on the following turn. |
| [Hatchet pickup](pickup.png) | Dropped a hatchet at 66,18 and stepped east. Continued that save at 67,18. The hatchet had its own rim. Returning to its cell produced the underfoot ellipse. G removed it. F5 and Continue at tick 7730 kept hatchet 7420 in the pack, the crate and cutter visible, and the ground clear. |

## Checks and limits

* The old broad filter failed all 13 new exclusions. The revised 29 initial proximity tests passed. All six first woodland tests failed before the new artwork and passed after it. A later beam test failed on the old vertical glyph. The broad suite had 2,374 passes, four unavailable allocation checks and five brine failures. After restricting the overlays to preserve the existing brine artwork and fallback marks, all 117 focused checks passed, including the five that had failed. The full suite was not repeated after that change. The foreground captures predate only that final adjustment.
* In the environment drawing pass only, 15 full updates along the same eastward leg averaged 46.92 ms before and 8.43 ms on the final run. Two 1,063-cell updates at ticks 8290 and 8300 took 62.01 and 59.76 ms on the first art pass. Sharing the freshly resolved cells during large repaints brought them to 17.46 and 16.66 ms here. Unsubmitted neighbors still resolve separately. These are small samples on an Apple M5 with 32 GB, with other work in progress. They exclude the main cell pass and GPU time. No whole-frame, other-hardware or phone performance claim.
* Continued copied version 8 checkpoints. The regular save was never opened. The private Mac build reported four warnings. The optional cloud symbol upload had no credentials. No public build replaced.
* At the eastern ferry camp 64,12 a woven basket still had a green U body. At 64,11 the ordinary focus brackets took priority. The basket could be picked up. Keep the portable basket, the mooring post, the ferry slate, the bedroll, and the water-covered stair for the next comparison. The sign currently looks like a bone and the descending stair like a yellow arrow.

Local full-resolution pairs, player logs, render timings and test files are under `~/coo-verification/runs/FloodedWood20261217`. Open `Woodland.html` there. The controlled marker comparison and the build-only selector are outside the runtime source.

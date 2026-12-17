# Within two steps · Sumphold and the east marsh

## What changed

Two short pale arcs mark the base of nearby objects in the desktop pixel view. Move one step east from the landing. The crate and cutter leave the two-step square. The frame of the boat still has its marks. The gold offer stays with its speaker.

The cue means **you can inspect something here**. A reed clump may offer only Examine alongside ground actions. A sealed consignment can be picked up. The cue gives no advice about locks, hidden cargo, danger, who owns an item or whether you have the right tool. Closing the distance, selecting the target and carrying out the action use the existing controls and rules.

* Check the player’s square plus two steps in all eight directions. This includes a target two diagonals away. Follow the same visible target as C and exclude the player. One mark per occupied tile avoids disclosing the size of a pile. The stronger context brackets take precedence on their tile.
* Leave plain grass, floor, sand, road and empty space clear. A real crop, prepared bed or other functional layer can change that. A board that can be broken and an inspectable plant both count. The denser line of marks on planks is the busiest case observed.
* Recheck visible, explored, current owners during normal play and Look. Clear on menu entry, zone change or disabled input. No interaction events, inventory scans, per-item sprites or extra colliders. The pool holds at most 25 sprites on one shared 16 × 24 texture. Existing animation, threat, interaction range and save data are unchanged.
* On the Peat Works district and the east oil route, a pale crust surrounds cold blue brine. Water runs dark between red peat and gold sedge. Copper bends have bright ferrules. Edges join only like, visible neighbors at the same fill band. A full pool, one to twelve measures and a drained bed have different surfaces. A film on an exhausted bed leaves tiny beads on the cracks. Mixtures, charge and occupied cells keep independent cues. No fluid, terrain generation or collision changes.

## What I played

Foreground Unity Mac players in a separate product and save directory. World 2, copied version 8 checkpoints, 1440 × 900. The landing uses a controlled arrangement. The oil-route supplies, plant, viper and bog were present on the walk. Before and after pairs start at the same position and game tick. NPC movement and combat rolls can vary.

| Stop | Observations |
| --- | --- |
| [Landing before](landing-before.png) · [after](landing-after.png) | At 66,18 tick 7680 the crate and cutter at 64,19 and 64,20 both light up, along with the frame at 66,19 and breakable planks. One step east removes both western marks. C hides the cues. Esc restores them. |
| [Viper before](viper-before.png) · [after](viper-after.png) | At 5,12 tick 7930 the viper two rows above and reedfrog two across and one down are marked. On approach the viper missed and Rejoinder killed it for 8. After withdrawing, the ground loot had a mark. |
| [East bank before](salt-before.png) · [after](salt-after.png) | At 16,2 tick 8150 the pair of 90-measure brine cells and the greatdew are in range. Copper three steps away is unmarked. |
| [Sack before](sack-before.png) · [after](sack-after.png) | Moved six east. The cue at 22,3 remained when standing on the sack. G picked up the sealed lamp-oil consignment. The cue vanished. F5 and Continue at tick 8230 kept it gone. |
| [Bog before](bog-before.png) · [after](bog-after.png) | At 26,2 tick 8250 the two 70-measure peat cells and the pipe are in range. I stepped onto the lower cell and back. The actor stayed in front. |
| [Damp cut before](spent-before.png) · [after](spent-after.png) | Controlled liquid tests on the copy only. Changed one pool from 70 to 6 to 0, then removed its residual coating. Also mixed the upper pool with oil, removed the lower bog and then the pipe. The surviving object kept its cue. |

I also stepped into brine and back out, tested 12 measures, a drained bed, a residual coating, oil mixed with brine and removal on the copy. In that same session I walked up to the greatdew. C northwest warned of four turns trapped and acid. I chose Break four times in the real menu. The plant had 7, 5 and then [3 HP left](plant-standing.png). The [fourth strike](plant-cleared.png) removed the plant and the mark. C northwest then offered Examine and Build unlit campfire on the unmarked grass. These two pictures show successive turns in the updated game.

## Verification

* The first 11 proximity cases and five material cases went from failing to passing. The expanded run covered 2,303 cases, with 2,299 passed, zero failed, one skipped and three inconclusive. Four allocation checks could not detect their known positive control. No allocation conclusion from those tests.
* After refining the residual film, all 311 focused checks passed, including the separate damp, dry and charged cases. Other coverage includes the full 25-cell square, movement to and from the boundary, overlapping items, stale owners, disabled cues, hidden cells, graph changes, materials, actor priority and quest markers. The wider run preceded that last damp-film refinement.
* The regular save and save format are unchanged. The private Mac build finished with zero errors and four warnings. I checked the exact source and test files against the isolated verification copy and verified the temporary player settings and driver were removed from the clone. The interactive gallery is in `Bank.html` in the private run folder.

## Limits and next work

The northern boundary leads to Overworld.16.5.0. At dawn the traveler returned to the simpler silhouette, with repeated snags in open water. I walked to the acid shelf at 36,19. The nearest pools and reeds had cues, and C northwest opened the reeds. That flooded stand is a strong candidate for the next art pass. Preserve the difference between ordinary water, acid and mire.

Six full environment draws on the viper walk averaged 5.82 ms before and 6.00 ms after, maxima 5.88 and 6.34 ms. On the walk north two stationary updates at ticks 8290 and 8300 each resolved 1,063 cells and made 12,732 tilemap writes, taking 59.98 and 60.68 ms without a recorded collection. The regional transition at 8410 took 55.82 ms with two collections. Full passes share main-layer resolutions. The incremental path expands the dirty set and independently resolves it. Profile that path before changing it. These are environment pass timings on an Apple M5 with 32 GB of memory, excluding UI cue work and the rest of the frame. This did not establish the cause of every combat spike or a performance improvement.

No personal saves or regular application used. No phone or Deck pass. The full gallery, harness logs and separate saves are in `~/coo-verification/runs/EastbankGlass20261217`.

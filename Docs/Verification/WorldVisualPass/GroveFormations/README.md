# Where the Choir grows

Seed 65, December 18. In the [grove-edge sign](../../../../Lore/Codex/11_ChoirGroveSign.md), a visitor is invited to drink at the seep and warned about the red growth. Walking past those little marks used to be easy. The [object descriptions](../../../../Assets/Resources/Content/Blueprints/Objects.json) also give the columns pale skin with violet veins, and describe the shape of worn things half reclaimed by the compost. These are the visual cues for this pass. No new rules about the Choir or the effects of eating anything.

The [formation builder](../../../../Assets/Scripts/Gameplay/World/Generation/Builders/GrovelandsFormationBuilder.cs) places the grove, composting field and rows of fruiting bodies. The grove follows an ellipse with gaps for walkers, a sign near the edge and a finite seep in the middle. The composting field grows in broken lines. The renderer follows those placements. The previous work on orchard boughs, moss, leaf cover and connected vine walls remains in place.

## Desktop comparison

All captures come from real 1440 × 900 Unity standalone sessions using private save copies in the foreground. Camera placement, travel between test areas and clock jumps were controlled. The game chose the weather from the clock and map seed. Searches, drinking, harvesting, walking, combat and saving used game inputs. Wider pairs compare the same location, view and tick. Minor differences in rain, chance rolls and creature movement are expected.

### Walking through the grove

- **[In the rain, (6,3)](gate.png)** and **[a second grove, (6,4)](new.png)**. Before above, after below, ordinary zoom. Four profiles of mycelial columns bend in different directions. The red growth has three plump lobes. The [grove sign](sign.png) has a cut face, a shoot and roots. Compare [the clearing after rain](night.png) to see how the plants sit beside the paths.
- **[Columns, before and after](roots.png)**. The aqua glint climbs a seam in the violet tissue. Disabled light leaves it cold. At one third of structure health or less the trunk splits. Those last two states are covered in renderer tests.
- **[The spring, before and after](well.png)**. A thin wet bank meets the ground. Water flows through the filaments while there is stock. Drinking from (31,13) took the water from 40 to 39. Using the final measure leaves a still pool in the renderer test. The world keeps its own rules for the underlying water.
- **[Movement at rest](pulse.gif)** and [still frame](clear.png). Two close views in the same dry interval, real time, 32 frames sampled at 10 fps. No player turns or water spent during capture. Both use the existing tile animation path and day/night palette.
- **[Combat](fight.png)**. I attacked the sari-snake directly north with a dagger. It took 8 damage. Look for the outline before the hit and the remaining space between the snake and the nearest column.

### Using the plants

- **[Composting field, (6,2)](row.png)**. Compare the rows at normal zoom. Each remnant joins only the visible row to its left or right. The fragments of shell, cord and leather sit inside the lip. Earlier versions repeated a dark rectangle or missed a pixel at a join.
- **[Pocket, (64,15)](stash.png)**. Old appearance, new pocket, after searching. This search yielded nothing. The pouch means unsearched, with no promise of loot. The intact compost strand continues through its former position.
- **[Sourmantle](caps.png)**. Old appearance, new caps, after gathering three into the pack. The seed at (48,2) remains. The ripe plant at (49,4) is gone. A harvested bed returns to the underlying soil. The seed, sprout and mature graphics for both grove crops are tested on dry and wet earth.
- **[Grove-red, (6,3)](gather.png)**. I took one at (24,8). Grass now shows beneath it. An earlier run yielded two.
- **[Wine-leaf sundew, (6,4)](recoil.png)**. The raised burgundy spoons distinguish the trap from the planted choirwick beside it. Stepping south onto (36,15) rooted the traveler for three turns and cost 5 HP. The player covers the plant while standing on it. Two choirwick from (39,17) went into the pack on another action and acid cost 4 more HP.

### Reproduction and limits

Use the isolated foreground player in the Dec 17 SoddenShale verification directory. Baseline `briarFinal` at 0e5548ad6 ran `ribOld`, `ribDryOld`, `ribCropOld`. The new `ribFinal` ran `ribKeep`, `ribDry`, `ribCrop`. The input histories, screenshots, scene lists, clocks and counters are in those directories. First and third walks start from `briarPicked` at (41,7) in (6,2), tick 19220. Both dry comparisons start from a private save made by the earlier build at (31,14) in (6,3), tick 30070. All 1,369 sorted survey entries including identities matched on Continue. No personal save was used. No release build was replaced.

The ordinary-zoom grove views in rain matched 1,210 and 1,831 scene records respectively, ignoring transient entity IDs. The two dry runs matched at all nine shared survey points. A wandering shambler and mosshulk changed position in some other rain samples. Locations and clocks were matched, not every random outcome. We visited the ford in (7,3) without testing every bank or every exit. No settlement or underground pass is implied.

### Renderer verification

The nine new failing checks in `ribFirst` passed after the first pass. Looking at the screen revealed two crop glyphs, a beam that still read as a dash and a missed join. Four more cases in `ribRefine` caught these. The beam test moves the object and checks that it leaves no old image. The five failing Greatdew assertions were reproduced independently on the baseline (`ribBase`). In (18,8) those tests now check the exact local Dew slot and portrait coordinates. Other locations still require their original source. Final `ribCheck` passed 187/187. The broader `ribGate` includes the focused cases and passed 722/722, with none skipped. The private player build logged four warnings and no errors.

The new tiles share one palette and the existing animation path. Harvest now retains its ground cache and still rechecks visibility, geometry and tint. A pending full reset takes precedence. The renderer continues to examine 2,000 cells on the paid actions below. Inventory clears the underlying maps, so leaving it still requires a full refresh. Each figure is a sample of zone painting, excluding other costs such as the GPU. Pairs read from the previous version to this one.

| In-game event | Writes | Paint time (ms) | Fog uploads |
|---|---:|---:|---:|
| Walk east | 538 → 540 | 4.66 → 5.59 | 1 → 1 |
| Return from inventory | 5,681 → 5,685 | 4.76 → 5.91 | 0 → 0 |
| Search pocket | 307 → 311 | 3.45 → 4.14 | 0 → 0 |
| Arrive in (6,3) | 3,854 → 3,854 | 6.72 → 6.93 | 1 → 1 |
| Harvest grove-red | 4,559 → 211 | 3.84 → 4.00 | 0 → 0 |
| Harvest sourmantle | 4,955 → 239 | 3.30 → 3.98 | 0 → 0 |
| Step on sundew | 410 → 407 | 4.41 → 4.95 | 1 → 1 |

There were zero zone paints and zero fog uploads over 530 idle frames in the rain, 405 at the spring and 513 at the columns in the dry interval. The two harvest actions submitted about 95% fewer writes. Neither completed its paint faster in the single samples. Unchanged cells still cost time to evaluate. This is no evidence of a frame-rate gain. The Unity ComputeBuffer disposal warning at shutdown is present in both players. No long-duration memory or GPU measurement was made.

The new save also reopened at (31,14) with 39 measures and all 1,369 records matching. The two circuit tests below started with 1,510 matching records and finished with one shambler differing in the survey.

Five circuits at (64,14) in (6,2) in each build, from the same save on the same Mac. Each circuit covered six walking steps, one wait and one inventory visit. The measured section started after arrival. The previous player averaged 4.91 ms per paint and the new one averaged 5.32 ms. Full paints went from 35 to 35, local paints from 5 to 5 and fog uploads from 30 to 30. The following medians come from the 40 paint records per player in `ribBenchA` and `ribBenchB`.

| Action | Median writes | Median paint time (ms) |
|---|---:|---:|
| Step | 527 → 523 | 5.34 → 5.70 |
| Wait | 22 → 28 | 2.28 → 2.76 |
| Return to world | 6178 → 6174 | 5.22 → 5.55 |

### What still catches the eye

The [Tendril Fen crossing](ford.png) still has a sharp transition from teal to turf. Look at the banks and the two tendrils over water at (20,3) and (61,8) before changing anything about water globally. Check the fungi against a longer Fruiting Wall. Both views here are ordinary zoom in (7,3). Do not change the crossing footprint.

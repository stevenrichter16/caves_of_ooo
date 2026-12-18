# Under a starapple tree · High Sun

## Trial plan · December 18

Compare the same old Grovelands clearing in seed 65 at 55,10. There is a green fruit tree immediately north of the traveler but its small crown provides no shelter. The district already has sari-snakes. UrquPressure only supplies sky-saris to the Stump and Beating. Relying on divers alone would give people little reason to notice a change here.

Try a real physical canopy on living summer fruit trees. The leaves should interrupt a distant idle enemy's first visual search under the tree. Allow close detection within three steps. Preserve an established pursuit, attacks, nonvisual senses, ordinary sight, player targeting and movement. Apply it to other possible quarry. Rain and the existing overhead rule should agree about the boundary. Preserve the line between true shelter and thin awning shade. Check other seasons, changed owners, overlapping providers, fog and removal. Do not introduce a second season clock, refreshable resource or mandatory job.

## Performance plan

Use local lookups, bounded neighbor checks, existing dirty joins and cached pixel animation frames. No additional full map passes or per-frame tree hunts. Compare the same camera, seed, clock and movement with the retained player. Check the original rain mask, fog uploads, idle, local removal and inventory return. Visually check actor and cursor layers, including partial disclosure.

## What happened in the clearing

![Small green tree and the same starapple with a broad crown over the traveler](leaves-canopy.png)

Look for pale green apples and a patch of dappled ground. Within a step of the trunk, including diagonals, Look tells you whether you have cover. An ordinary hostile that relies on a fresh visual search can see you at three steps. At four or more you can watch from the leaves. This works for other single-cell quarry too. Direct sight, aimed attacks, sound and close combat retain their usual rules. Creatures already pursuing a target can follow it into cover.

![One encounter in rain. The snake approaches when the traveler steps out and follows them back into the leaves.](leaves.gif)

At 55,10 in Overworld.1.1.0, the sari-snake at 55,15 had a clear line of sight and a range of six. A covered wait left it idle. A brief step out and back between its decisions also went unnoticed. On the next exit it acquired the traveler at 55,11. It closed from row 15 to 12, followed the retreat to row 11, and hit the traveler in the feet for 3 damage plus bleeding. A dagger counterattack killed it. The clip joins short captures from the final covered wait through the bite and counterattack. Snake placement, clock, rain and a hatchet for the other branch were controlled. Decisions, movement, attacks, inventory and saves ran in the real desktop game.

![The dry patch disappears and the next tree remains after the chop](leaves-rain.png)

The regular hatchet command put three salvaged timber in the pack. After chopping, a fresh snake with the same starting position and seed acquired the stationary traveler by its second wait. Without the chop, the traveler stayed undetected over the same two waits. The extra turn spent chopping means this compares two states ten ticks apart in the same shower.

![One turn ends High Sun. A red starapple is ready in Gathering](leaves-fruit.png)

On the other branch a normal wait crossed from 19,190 to 19,200. Cover ended and the original shake action appeared. Leaving the living tree allows the normal annual fruit cycle and any eligible Stillness nest. No new inventory, save field, random timer or repeated yield.

## Implementation boundary

The fruiting root supplies a physical state independent of whether the player knows about it. Look, the connected sprites and the rain mask also require a visible owner. The physical check visits at most nine cells. Both presentation paths reuse a small buffer and stamp only indexed fruiting roots. The tree has six connected crown slices and nine ground slices, each in three poses. A neighbor with an occupant keeps its own silhouette. Only a plain summer tree with a marked harvest cell and no extra footprint, attached light, container or haul can use the local removal path. The world renderer already refreshes the eight surrounding cells.

Dive protection uses the same overhead test as intact awnings. A native test marks a target before the leaves appear and checks that the pending dive breaks off, the next dive is refused, and stepping out exposes the traveler. No wild sky-sari sighting in the grove is implied. We have not tested a naturally arriving snake, an entire pack, deliberate predator ambushes, every exceptional sense or all overlaps in live play.

## Evidence and limits

Foreground, 1440 × 900, old private seed 65 at 55,10. The comparison used the same early slot, seasonal clock and eight steps west and back, first at normal zoom and then two zoom steps closer. Stills are paired crops from the game. A harsher rectangular fringe appeared in the first close view and again in the first dusk test. The outer grass now follows the grove floor while the crown and inner shade change with the light. Checked again at day phases 3,680, 7,670 and 9,360 of 12,000. The snake clip used the earlier daytime pass, before the dusk fringe and harvest refresh changes. The current stills use the final build.

The private runs sit under SoddenShale20261217. The old slot is orchardLegacySave. Compare canBefore to canLeafWalk, canHunt to canCut, and canLast to canLastCut. The final local test player is canLeaf. The same saved and resumed surveys matched after sorting by cell and entity, including IDs, blueprints, visible condition, liquid quantities, coatings and top visible object. These surveys only cover visible cells. Inventory and the game display were checked separately.

| Continue case | Before and after | Rows |
|---|---|---|
| Summer rain, living tree | canGold/pre to canLast/start | 1,518 |
| Same storm, three timber in inventory | canLeafWalk/stump to canLastCut/start | 1,517 |
| Gathering, ripe fruit | canLast/ripe to canApple/start | 1,518 |

After the last Continue, shaking put one physical starapple on grass at 56,10. A later High Sun still showed bare ground where the other tree had been removed. The separate independent walks had different distant wanderer positions. The comparison above pairs each save with its own Continue. No personal save was opened.

### Render observations

| Operation | Prior observation | Final observation |
|---|---|---|
| Stationary, dry | 121 frames, no map or fog updates | 121 frames, no map or fog updates |
| Stationary, rain | No matched pre-feature sample | 120 frames, no map or fog updates |
| Eight steps | 8 full passes, 334 writes and 3.37 ms per pass | 8 full passes, 339 writes and 4.00 ms per pass |
| Return from inventory | One full pass, 5,769 writes and 2.68 ms | One full pass, 5,784 writes and 2.89 ms |
| Same rainy hatchet action | First canopy version, 2,000 cells, 4,933 writes, 4.09 ms | 60 cells, 50 writes, 1.66 ms |
| High Sun into Gathering | First canopy version, 91 cells, 184 writes | 91 cells, 184 writes, 2.49 ms |

Both walks visited 1,314 fog cells with eight uploads. The other measured operations had zero fog uploads. These are individual short samples on a busy machine. The drop in local work is clear. Walking and inventory still use full passes and were slower in this sample. This does not establish a general speedup. The earlier and later test players logged the existing ComputeBuffer disposal warning on exit. No long memory soak or full regression run.

[Private field guide with the six-second clip](https://ooo-turning-year-7cf4.stevenaaaaaa.chatgpt.site/#leaves) · version 17. Superseded private player bundles from this study went to Trash. The Stillness Mac release predates leaf cover.


### Checks

Three new tests first failed against the old behavior. Then 68 passed. Adding rain, sound and a dive already in flight brought this to 88. A separate local harvest test failed before the refresh change. The final 90 focused cases also passed in the broader 597-case run with no failures or inconclusive results. These are overlapping runs. The private logs are canRed, canCore, canShade, canLocalRed, canLocalGreen and canWide. Earlier build-only probe and test compilation errors were corrected before counting any passes.

### Canopy for Mac

Built the desktop app from main `2c5062a1a` in the isolated verification copy. Before packaging, checked the runtime scripts, content data, shaders, scenes and build settings against the index. No extra scripts or differences in the checked inputs. Restored the isolated copy's unrelated work afterward. The build succeeded with no errors and four warnings also present in Stillness. Private logs and the input audit are in MacCanopy.

The 351 MiB Canopy app on the Desktop includes leaf cover and the earlier mire crossing. Its ad hoc signature passed strict recursive verification. The executable has arm64 and x86_64 slices. The managed game assembly includes the seasonal parts and excludes the private play driver. Its SHA-256 is `af451e20fa0c9b5d5513222a19f860a3bc1f27e3b1760bea05cec3e8a41e90e5`.

Company, product and bundle identifier match Stillness. SaveSystem uses the same persistent folder. All play and Continue comparisons were in the isolated player. The personal application and save were not opened for these checks.

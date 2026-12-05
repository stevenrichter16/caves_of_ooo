# How to read the Spread

On the surface, press **Shift+,** to open the map. Each square covers one 80 × 25 surface chunk. Press **L** and move the cursor to read every environmental factor in that square. **V** switches between the regional detail and the compact 20 × 20 world. To go down, close Look, move the traveler to the chosen square and press **Shift+.**. **F1** opens the controls and symbol legend.

| Mark | What earns it in this pilot |
| --- | --- |
| Waves | A reach of the regional watercourse runs through the chunk. |
| Reeds | At least 160 of the 2,000 ground tiles are wetland outside the river channel. A meadow with one puddle earns neither water mark. |
| Pine | At least 32 trees. |
| Furrows | At least 40 crop-row tiles. A smaller stand of crops can still grow here. |
| Twin tracks | The planned road or a public paved approach runs through the chunk. A world-map descent can land some distance from it. |
| Span | Road and river intersect in a ford with dry passable paving. |

Marks have fixed reading positions. A pine in the lower left says that a wood is present somewhere in the chunk. The ground supplies its location. Up to three marks fit. Crossings and roads have first priority because they affect whether a traveler can stay on firm footing. Look lists every qualifying factor. On the pilot ground map, approaching or inspecting a visible well, oven or stair can add its name to **Seen here** for that character. The regional survey never searches ground entities for hidden sites, wildlife or treasure.

## What the seed owns

Sill stays at (10,10) and Gantry at (7,8). The pilot covers eligible Spread cells in the rectangle (7,8) through (10,11). Other biomes and cells claimed by a separate settlement, lair or point of interest keep their established generators. The watershed and trade road are drawn across eligible cells first. Each shared edge has one crossing position and width on both sides. Regional moisture and cover place the belts of wet ground, trees and crops. Ground generation consumes the same plan as Look, even if the far end is visited first. Opening the map creates no ground zones.

Sill's civic court, market square, oven and settling site serve existing quests and village activity. Houses give the approaches room. The river reaches the village's southern meadow and can bend within it. Ordinary optional cave entrances retain their connection to the level below. Gantry's exchange, wayboard and trading frontages retain their town plan. The road meets the actual paved edges of that plan, including its narrow southern approach. The pilot ends at its charted watershed and town approaches. New worlds beyond this rectangle still use their existing geography.

## Save boundary

Ordinary new worlds record regional-generation version 1 on the saved world entity. Loading a world with no version selects its original generators, including for cells first visited after Continue. Cached ground, character landmark memories and the active travel position use the ordinary save system. A separate verification profile was used for each journey. The standalone pilot has a distinct macOS bundle ID, product name and save directory.

The protected blind-play archive was loaded read-only in a separate process. The original character had 44 HP at turn 41,400 in Gantry, with 28 cached zones and the legacy geography. A second load and in-memory save/Continue kept all 83 inspected stair and connection records. The original Sill stair at (48,20) still led to the same tile below. The archived and live quicksaves matched the checksums recorded at outing 50. The companion campaign's own notes still give its paused resume point. [Outing 50 checksums](../../BlindPlay/runs/01-newcomer/attempt-01/checkpoints/050-fiftieth-outing/SHA256SUMS) · [Companion resume point](../../DL-024.md)

## Verification

The eight-seed census used 11, 64, 83, 101, 107, 119, 317 and 2057. Reading the generated ground gave 127 eligible chunks and 27 combinations of factors. Every label matched its physical threshold. A separate managed search found a literal one-puddle example on seed 10 at (7,9). Of 2,000 surface tiles, only (19,18) was wet, from a small peat bog. The cell advertised fields and road and earned neither water symbol. A second pass added the two play seeds and checked both physical tiles of 266 planned road and river edge connections. Each pair had the expected water or continuous, dry paving. The probes loaded the shipping objects catalog. Optional loot-table warnings in the standalone probes limit those results to terrain.

An initial seam test caught three disagreements where the new road met Gantry. The road now matches the town's actual paving width at each entrance. A 128-seed plan test considers legal cardinal connections from Sill to Gantry and verifies that the Sill departure edge can change. A movement test on seeds 101, 107 and 119 physically steps along connected paving from Sill's square to Gantry's wayboard, including actual zone transitions. Four other seeds exercise dry fords and Sill's downstream current tags. Existing settlement and exploration coverage passed 49 cases. [Original seam failures](verification/gantry-edge-before.xml.gz) · [Ground movement and crossings](verification/trade-road.xml.gz) · [Settlement and exploration tests](verification/settlement-and-exploration.xml.gz)

A native test found one new bog tile after Continue. The larger reproduction compared the material of every ground tile in two pilot chunks across visit order and save/Continue on positive seeds 1–125. Before the fix, 27 seeds differed. A crate could use the live session's entity allocator while its floor used the generating world's allocator. The duplicate ID invalidated the local site, and the generation retry rerolled its small bog patches and pipes. Giving the crate and its contents their generating world's allocator preserved all existing integrity checks. All 125 seeds then reproduced their ground after Continue. [Before the fix](verification/continue-125-red.xml.gz) · [After the fix](verification/continue-125-green.xml.gz)

The final gameplay and Mac player source is `a3e5410cd8e9b760ae78e35515e04de4b68fd178`. The universal Mac player passed its code-signature check and opened to character selection on this machine with its own name and save directory. [Standalone launch](verification/mac-start.png) · [Final managed terrain and Look cases](verification/managed-regional.xml.gz)

In the broader managed checks, nine older claimed-supplies cases failed with identical assertions on the preceding and final revisions. Those cases include historical exploration-version and fixed-cache expectations. They remain open outside this pilot. The new two-factory regression fails on the former code and passes on the published code. [Earlier comparison](verification/container-source-before.xml.gz) · [Post-fix comparison](verification/container-source-after.xml.gz)

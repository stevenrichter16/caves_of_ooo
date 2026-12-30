# W15 · Landing on the hood

[1× projected loop](Projection.apng) · [Recorded CR5 crops](Reference.png) · [Paired 1× projections](Projection.png) · [3× detail](Projection-3.png) · [Without lighting or rim](Quiet.png)

**Source study only.** The frog should land cheek first, with both eyes just above the hood. In shots 7 and 16 the pale strip below the eyes still suggested a tongue. I lowered the eyes with the body, folded the rear knee and gave the chin a broad dark edge. The face stays closed as it lifts. In my informed review the chin reads better, especially straight down. The trailing knee can still look like a separate hook on the diagonal.

**Reading order.** The loop shows CR5 above the proposal, facing south, southeast, southwest and south on a deeper bend. The stills use the same order down the page, CR5 first in each pair. Columns sample −25, 0, 55, 90, 140, 195, 256 and 360 ms. Only the [reference](Reference.png) contains gameplay, with one row per route. All comparisons use flat ground, approximate light and a simulated rim. The loop follows the recorded clock at 60 samples per second with a final hold.

## Contact test

| Capture | CR5 at onset | Proposed at onset | Proposed through the hold | Lift begins |
| --- | --- | --- | --- | --- |
| South, shot 7 | Edges meet | 5 pixels overlap | 6 edge contacts | 75 ms |
| Southeast, shot 16 | 3 overlap | 9 overlap | 3 overlap | 83 ms |
| Southwest | 2 overlap | 7 overlap | 3 overlap | 67 ms |
| South repeat, step 10 | 1 empty row | 5 edge contacts | **2 empty rows** | 75 ms |

The repeat still separates at 42 ms. The chin reaches row 30. Row 31 must stay transparent. Both releases clear the traveler. Of the [diagonal trials](Trials.png), the first tuck pinched the waist, the broad hip crossed 15 hypothetical neighbor pixels, and the shortest leg resembled a tail. The columns run from CR5 through those three trials to the proposal.

[Source strip](Source.png) · [Silhouette and values](Structure-3.png) · [Editable helper](landing.py) · [Four cels per skin](Cels.png)

Apply `landing.frames(waders, name, centered_body, take)` with the existing 32 × 32 body. Only take zero, cels 8, 11, 18 and 19 changed on the common, marsh and night skins. All other 228 Magpie and Reedfrog drawings matched. No production files changed.

## Reproduce

Run `python3 -B study.py "$PROJECT"` here with Pillow and the pilot checkout at CR5 `5e65468bc`. The supplied [trace](Trace.csv) and reference come from the rainy Peat Works in Overworld.16.8.0 at 1280 × 800, scale 1, world 65, tick 3610, roll seed 2. The frog at (34, 6) attacked (34, 7), (35, 7) and (33, 7). [Reference extraction](reference.py) is optional.

The [moving mask](Motion.csv) pivots the Hurt sprite at the feet (8, 24) using recorded translations and poison phases. [Registration](Registration.csv) compares projected CR5 colors with the captures. [Base checks](Base.csv) cover eight upright traveler masks. All four recorded placements cleared the union of ten C bodies reflected both ways in the other seven cells. The [wider sweep](Corners.csv) needs the existing occupied-cell restrictions for some shifts. Live crowding, weather, performance, recognition at speed and user approval remain open.

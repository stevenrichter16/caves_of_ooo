# Verification on D5

[Tests by run](Tests.csv) · [Failures and skips](Exceptions.csv) · [XML and calibration sources](Tests.zip) · [Source checks](Preserved.csv) · [A restoration](OriginalA/README.md) · [Independent attack review](../Studies/Readback/README.md)

D5 is the committed presentation and source change `1c3007a6ce2f594773fbe8a0d4ed228a304a6f93`. Reproduction and observations used separate disposable projects. All supplied recordings are silent. Play them at original size before opening enlarged crops. Capture overhead makes these films unsuitable for benchmarking.

## Source and import

Run `python3 -B Tools/Live16x24/Wildlife/Profiles/render.py --check` from the pilot. It verified five native bodies, the Peat Works relief in the regional palette and the strike atlas. The sky, lichen and throat sources are 16 × 16. The two other sources are 16 × 24. The 320 × 224 sheet stores 66 occupied 32 × 32 cells. It adds room for reach without changing the pixel pitch. The first six rows are ten drawings per body, including both Maw-Toad forms. Row seven has six flight drawings.

Rebuilding `Tools/Live16x24/Wildlife/build.py` into an empty temporary folder reproduced 40 PNG files and the manifest byte for byte against both the live project and the original A14 checkpoint. This covers the original 100 idle entries and the 50 added in C. The user has parked further idle work. Active attacks make no changes to those sheets. No experimental enlarged wildlife assets were introduced.

Only presentation, generated assets, source and tests changed between the A restoration and D5. The renderer listens for existing combat decisions. The five staged actors use the normal resolver. Staging picks their positions and roll seed. The paid captures instead use game input, with the usual turn costs and independent rolls. A passive animal can be staged to demonstrate a reaction without becoming hostile during play.

## EditMode

| Run | Result | What it tells us |
| --- | --- | --- |
| Original Maw-Toad and first D registration | One failure in each | The test expected the healthy body when the traveling toad had 1 HP. The original build reproduced the failure. The corrected fixture checks the injured pose and the healed return. |
| D3 trajectory | 128 passed | Includes the flight, cue and ownership changes. |
| D4 profiles | 492 passed, one skipped | Earlier sprite, attack and presentation checks. |
| D5 wide | 844 passed, one skipped, zero failed | Includes wildlife idle coverage, strike registrations, hits and misses, reaction, outline, flying threats and surrounding fauna. |
| D5 warm | 114 passed, zero skipped | Independent event counter and calibration, map authority, actor readout, spread-hunt and other warm queries. |

The warm run overlaps some earlier fixtures. The unreliable runtime byte counter could not see a deliberate allocation in the wide run. Its result stays skipped. The separate profiler used current-thread GC.Alloc event counts. Four measurements each saw 0 / 1 / 32 events for empty, one and many controls, then zero measured events, followed by 1 / 0 for the trailing controls. This applies to the measured 100 readout updates and 1,024 map checks per region. It makes no claim about every gameplay frame.

The test archive preserves the initial failures and later reports. Local home and disposable checkout paths in the XML have been shortened. The clone-only diagnostic source is outside the shipping runtime.

## Field checks

The [ten control attacks](OriginalA/README.md) include the fixed front-facing Gin Frog and original angled Pricklebrow Gecko. [Field lineups](../Comparison/Residents.png) match each D subject at tick 3610 in the corresponding map. An [alternate pair](../Comparison/Neighbors.png) shows the other lizard and swamp toad from the same maps. A second Singer was in the world list but outside the unobstructed play area. It is excluded.

The reported contact order is relative to each strike. On the first 20 staged cardinal hits, the attacking actor, the HP change and the Hurt pose first appeared together on sample 18. On 15 west, north and south misses the traveler stayed uninjured. The [timeline](../Studies/Readback/Timing.csv) identifies a sampling gap on one south miss. A static overlap check alone missed the animation defects in [the independent review](../Studies/Readback/README.md).

## Eight directions and a missing sample

[Hit grid](../Comparison/Hit.png) · [Miss grid](../Comparison/Miss.png) · [All 83 actions](../After/Directions.csv) · [Individual phase times](Cadence.csv) · [Advance clearance](MissClearance.csv)

All 83 staged inputs submitted a single attack. The first 80 cover a hit and a miss for each of five creatures at eight offsets. The common toad added three actions. In the resulting 7,636 submitted samples, all 42 damaging actions changed HP with a visible Hurt on the first attack frame. None of the 41 zero-loss actions showed Hurt. The median time back to the original body was 308.31 ms, with a 300.00–341.75 ms range. The clock uses the visible drawing and placement together. Two consecutive high recovery positions can use the same drawing at different offsets.

One southward Glasspane miss jumped from 24.99 to 108.34 ms in the capture. It missed the 60–106 ms drawing. The [same route replay](SampleGap-4x.png) sampled that drawing at 66.8 ms. The [two traces](Repeat.zip) and [sheet index](SampleGap.csv) retain both observations. At 80 ms on the sheet, the first recording has no close sample. The first replay row remains marked incomplete. The second run accounts for the missing pose.

Across 409 sampled miss frames in the first three phases, including the repeat, the projected native body allowed two clear pixels to the standing hood and at least one after a cardinal outline expansion. The cue also retained a pixel of clearance. The estimate uses the measured transform and source alpha. Its scope ends at the start of settling, when the original feet can meet an adjacent tile edge. It cannot establish visual contact at another angle or guarantee clearance from a displaced traveler.

## Frame times

[Measured route](Timing/Timing.md) · [All windows](Timing/Windows.csv) · [Direct strikes](Timing/Contacts.csv)

The five resident windows averaged 119.90 FPS on each build. D0 exceeded 1/60 s on three of 7,198 frames and D5 on two of 7,197. The staged west route had four late intervals of 895 before, and three of 899 after. The first Sky-Sari strike rose from 32.84 to 41.42 ms. Combat resolution accounted for 20.16 and 23.26 ms respectively. The next four D5 trigger frames took 7.75–8.31 ms. The first hit remains a risk to a consistent 60 FPS. One launch per route and build cannot establish the cause. The D5 direct route overlapped part of a separate CPU-only trace analysis. No second player, Unity build or video capture ran in these timing windows.

## Loading during an attack

[Save report](Saves/Saves.md) · [Rendered owners](Saves/Owners.png) · [Warnings](Saves/Warnings.png) · [Save digests](Saves/Checks.csv) · [Paint samples](Saves/Paint.csv)

Ten disposable saves covered five cases in each direction. All ten loaded within their originating build and then in the other build. Each import was saved and loaded again. The 98 paint observations include the ordinary residents, an eagle warning at tick 3630 and the last warning at 3640. A traveler stepping clear after reload experienced one miss and no damage. Input returned at 3650. The save format and combat rules were untouched.

A separate attempt to run in batch mode produced a 640 × 480 screen. The harness rejected it before staging and the report excludes it. All transfers in the report use the ordinary 1280 × 800 player and private save roots.

## Standard route at 1920 × 1080

[All 13 scenarios and raw timings](Standard/Standard.md) · [Action-level intervals](Standard/Events.csv)

The five quiet views in D5 had no late intervals in 1,201 frames. In motion, 34 of 40 steps exceeded 1/60 s on D5 versus 39 on D0. All 20 wading steps missed the deadline. Median movement time fell from 24.72 to 17.10 ms in this pair but the slowest step increased from 38.37 to 48.14 ms. Both builds missed six of ten paid weapon turns. All five repeated direct hits in each build met budget. The first direct strike measured 33.37 ms before and 24.83 ms after, the opposite direction of the D-specific route. Repeat on fresh processes before attributing a change to any drawing.

The second, untimed run compared the normal incremental path with a full repaint at 20 wades, 20 walks, 12 door toggles and 16 strides. The verifier matched all 2,580,000 tilemap cells across 68 comparisons. This measures internal paint parity, separate from visual quality and performance.

The first-hit investigation should isolate the cold calls around combat setup, damage, audio and recovery. Record at the call site so the first compilation of the called method remains inside the measurement. Never manufacture a hit to hide the cost. The other recurring lead is unrelated moves in remote zones creating dirty coordinates on the visible map. Count distinct affected cells and actual moves before considering a renderer filter. No simulation work has been skipped.

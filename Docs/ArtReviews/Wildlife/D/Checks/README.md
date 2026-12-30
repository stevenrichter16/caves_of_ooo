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

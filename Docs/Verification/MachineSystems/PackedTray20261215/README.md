# Gathering after leaving a steam vent

The tray held two vent scales. Lifting it had already charged the vent. Why did the traveler need to set it down again just to get the material out? Even with two pounds free, the [old pack menu](before.png) offered placement and no Gather.

A traveler staying by the vent can [gather in place](placed.png) and keep collecting. Someone moving camp can [gather from the packed tray](packed.png), even where there is nothing to catch. Both menus spend one turn gathering. Lifting the tray is a separate turn. The material now available in the pack can be [pressed into heat-proofing](scale.png). The test stopped at that offer.

## What happened in play

A private GameBootstrap player continued the December 1 tray trial in Overworld.10.11.0. That fixture supplied elapsed production and constrained the pack. The loaded tray, vent, existing two scales and inventory were carried forward. No changes were made to the material, position or capacity for this test. Dropping the spare empty tray through inventory freed eight pounds at 3620.

| Path | Tick | Observation |
| --- | --- | --- |
| Gather south, leaving the tray in place | 3630 | Stack 2734 grew from two to four, tray 2134 stayed at (15,14) empty. |
| Instead, take up the loaded tray | 3630 | Held two scales. At 554/554 lb Gather was unavailable. |
| Drop the two-pound watering grimoire, walk three steps north | 3660 | At (15,10) the menu offered Gather for two, even where Set down predicted no catch. Back kept both contents and time. |
| Gather from the pack, save and Continue in a fresh process | 3670 | Original stack 2734 held four. Tray 2134 remained packed, empty and without a second Gather. |

Both paths left the spent vent 2105 at zero with its last update at 3610. The portable tray kept its pickup time of 3620 and zero progress. The old pack menu made the player select an unavailable row to see the capacity remedy. This is a separate presentation finding.

## Boundaries and checks

Both trap and tray now check the exact loose fixture, active traveler and direct possession in one place. Unloading uses only the recorded element. A different nearby source, an invalid saved element or elapsed time cannot supply a new catch. The amount that fits is quoted before the action. A late change to the original tray cancels collection without rolling back independent changes. The remaining material keeps its element until emptied. No new save fields.

After correcting an inaccessible test helper, 24 new native cases failed on the missing offer. All 35 narrow checks and 517 focused checks then passed, with overlap. The final run took 65.9 seconds of test time on Apple M5, Unity 6000.3.4f1. Coverage includes all seven sources and all four outputs, a different element after travel, trade restrictions, partial loads, stale choices, interrupted merges, callbacks and the existing trap paths. Partial collection from the pack was tested natively. The live trial gathered both units. This was neither a natural production trial nor a whole-runtime regression or hardware benchmark.

Independent design, source and recorded-play reviews complete. An isolated copy of the normal traveler continued and resaved at tick 24337 with the same position, HP, 705 drams, 32 inventory entries and three effects on item 2075. The four original files matched their starting hashes. Private receipts are under `~/coo-verification/runs/PackedTray20261215`, particularly `original.log`, `walk.log`, `station.log`, `release.xml` and `release-save-compatibility.json`. See gallery sheet 30.

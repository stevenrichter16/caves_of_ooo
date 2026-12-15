# Air out wet gear from the pack

December 15, 2026 · Apple M5 · Unity 6000.3.4f1 · private Mac player

The torch says it is wet. What can I do with the awning beside me? The [original menu](before.png) offered only inspection, comparison, equipping, labelling and dropping. The west awning already had the right action. Directions alone would still make the traveler leave the pack and find the same torch among the awning's choices.

[Air out](pack.png) now names the available surface and direction, the current and resulting moisture, and the turn cost. It keeps the selected item in the pack. The [surface menu](cloth.png) still lets a traveler choose between wet items. Both paths use that surface's existing rule.

## A natural shower beside a supplied awning

Reused the [original private trial](../AwningDrying20261201/README.md). The traveler had bought and soaked the torch, entered a shower and set down the supplied awning. No weather or clock edits in this comparison. Played through GameBootstrap by key input, saving and continuing in separate launches.

| Action | Result |
| --- | --- |
| Select the torch at (40,12), then Back | Still 72% at 7430. Awning 28406 west at (39,12). |
| Air out from the pack, or C west on a separate copy | One action to 7440 and 57% in either case. One drying entry on the awning. Same torch, 42 fuel, 24/42 HP and awning placement. |
| Fresh Continue from the pack branch, then two more actions | 57% on load, then 42%, then [27% at 7460](third.png). |
| Step east on a separate branch | No Air out at (41,12), two cells away. |
| Fresh Continue from 7460 | [27%, 42 fuel, flame out](continued.png). The same torch, 5af19e50c1904d1bae18f0978a67e61a, stayed in the pack. This checkpoint precedes the step east. |

The player could see what the next turn bought. At 27% the generic wet description still says it douses flame, although the torch refuses moisture above 35%. Check that description separately. This trial did not relight the torch or prove complete drying in play.

## Boundaries

The pack looks at the four adjacent squares. The selected single item must be genuinely carried, wet and unfrozen. A fair-weather shelf removes at most 25 points. A standing shade awning or repaired Gantry guest-cloth removes at most 15 in a shower. The same dry footing, visible surface, weather window, exact item and placement checks apply before payment and commit. The selected item's menu keeps its own commands so a wet tool can still offer its usual work. Heat drying by a fire has separate rules and is outside this change.

Twelve missing-action cases failed first and the fair-weather awning control passed. 457/457 focused EditMode cases passed, including distinct wet tools and awnings, competing bellows work, hidden sources, weather changes, dry, frozen and stacked exceptions, late interruptions, and removing the final dampness. Independent source and recorded-play reviews completed. The shelf and guest-cloth comparisons are native coverage. No whole-runtime or performance claim. A separate copy of the current traveler continued and saved with the same position, tick 24337, 11/43 HP, drams, 32 inventory entries and three original sword effects. All four production hashes matched. Logs, XML and private checkpoints are in ~/coo-verification/runs/AirOutFromPack20261215. Gallery sheet 32. Private build only.

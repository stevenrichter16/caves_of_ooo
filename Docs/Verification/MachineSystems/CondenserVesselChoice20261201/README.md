# Choose which flask catches the steam

The condenser uses the exact flask selected at the vent. It shows
the vessel's text label or named color mark and the change in fill.
Identical choices get numbers. The pack and live tool reader use the
same names as the vent menu.

## Reproduce the missing choice

The test started from the archived settling tray trial at tick 3610.
It supplied a condenser and two empty liquid flasks with different
marks. The tray and natural vents at `(14,16)` and `(15,16)` came
from the earlier trial. The old signed app took two ordinary steps
to `(15,15)`. Its C menu for vent 2106 showed only one empty flask,
though ten were eligible, and gave no label for the destination.
The other fill levels remained separate. The private save at tick
3630 held both exact marked flasks, empty. Inspecting the menu
initialized no vent stock. The first candidate showed all the
vessels and produced a 19-row interaction menu. The follow-up puts
three or more condensation choices in one group.
[Previous vent menu](old-condense-options.png)

## Follow two catches from one vent

The revised Mac opened the same private save. The vent menu offered
one Condense water row for 12 destinations. The picker put the Cyan
mark and Garden water labels first. The eight plain empty flasks
kept individual numbered choices. F1 showed the selected flask,
its fill change and the shared cost. Returning kept the selection.
[Vent menu](vent-short-menu.png) · [Flask picker](named-flask-picker.png) ·
[Action reader](exact-flask-reader.png)

| Tick | Observed result |
| --- | --- |
| 3630 | Both marked flasks in the pack were empty. Vent 2106 showed a steam cloud and used the supply on adjacent vent 2105. |
| 3640 | One paid action put one water in Garden water flask 2734. Cyan-marked flask 2735 stayed empty. Three of four catches remained on vent 2105. Fresh Continue kept the exact flasks and balance. |
| 3650 | The traveler turned to the existing settling tray 2134 and gathered scale 2737. Two of four catches remained on the same vent. [Gathered scale](tray-scale.png) |
| 3660 | The pack's ordinary press action spent the scale. Existing flask 2235 held one heat-proofing coat. The two marked flasks and vent stock kept their values. A second fresh Continue kept the coat and water. |

These are different uses of the same natural supply. The traveler
kept one measure of water for later and used the other catch to
make a heat-proofing coat. Health and position stayed the same.
The earlier field proof shows the coat being applied to clothing.
[Garment treatment](../SettlingTrayCue20261127/README.md)

## Native checks

Both new native cases first failed because the vent menu offered one
choice where the pack held two eligible vessels. The cases cover
different markings and identical displayed text with different colors.
A third case reproduced an ungrouped menu after both choices were
restored. All 500 final focused checks passed across field tools, brine
distillation, labels, settling trays, scrapers, crop watering, field
proofing and neighboring world menus. Independent source and gameplay
review checked exact selection, custody, shared stock and Continue.

The final signed universal app used source `2aae2eff968ca8058ec638fced2026b6ef5b636d`.
The build took 22.53 seconds and reported zero errors and four existing
warnings. Interactive play ran on an Apple M5. The full regression,
physical Intel play and Steam Deck play remain open.

Each of the three closed runs verified all 866 normal save files,
both preferences, its starting archive and retained apps byte for byte.

[Decoded checkpoints and build state](observations.json)

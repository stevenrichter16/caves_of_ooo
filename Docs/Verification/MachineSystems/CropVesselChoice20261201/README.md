# Choose carried water at a dry crop

The watering menu and result show the chosen vessel's text label or
named color mark. The selected action still spends one clean-water
measure and leaves the vessel in the pack.

## Walk to the same emberwheat

The older signed Mac opened a private copy of the fair-weather
Morrowfast allotment from the [natural rain trial](../NaturalCropRain20261127/README.md).
The copy supplied two labeled flasks with one clean water each. It
retained the original soil, young crop and weather. This trial used a
separate save from the steam test.

One ordinary east step took the player to `(62,10)` at tick 620.
At `(62,11)`, choosing the emberwheat from the harvested goods and
bed opened its watering menu. Both old rows read “water with liquid
flask (1 of 1).” The same crop held zero moisture and growth, and
both flasks still held one water.
[Previous watering menu](old-equal-water.png)

## Spend one water and keep the reserve

The new signed Mac opened the same tick-620 save. Garden water and
Cyan mark appeared beside their own one-measure watering choices.
F1 named the selected Garden water flask and showed the dry state.
Closing the reader kept the same selection.
[Marked choices](named-bed-water.png) · [Reader](exact-bed-reader.png)

One paid action emptied Garden water flask 7206 and kept Cyan flask
7207 at one measure. The game named Garden water in the result. The
same emberwheat 7205 at `(62,11)` showed wet soil. At tick 630 the
crop held 39 moisture and one growth unit. Fresh Continue preserved
the crop, both physical flasks and their labels. One ordinary wait
advanced to tick 640, two growth units and 38 moisture. It spent no
water from the reserve. The bed's rain window stayed unused and the
player stayed at 40 HP. [Result after one action](wet-bed-after-watering.png)

The earlier shower fed this bed without an inventory action. This
fair-weather replay shows the carried-water choice while it is dry.
Vessels with the same displayed name, label and fill still have the
same watering caption.

## Verification

Two native menu cases first failed on generic flask and drawgourd
names. All 238 focused Unity checks passed after the change, covering
exact selection, watering, saved growth, labels and field tools.
Independent source and gameplay review confirmed the result.

The signed universal Mac package used source `30521a0c4d0cb7045f3d0d359cf3d5a95da9b2f8`.
It built in 21.44 seconds with zero errors and four existing warnings.
Interactive play ran on Apple M5. The two closed sessions checked all
866 normal saves, both preferences, starting fixtures and retained apps.
The full regression, physical Intel play and Steam Deck play remain open.

[Decoded checkpoints and build state](observations.json)

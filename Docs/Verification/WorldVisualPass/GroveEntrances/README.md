# The ground outside two Grovelands lairs • December 18

A lair occupies its own map location. The rule that kept ordinary Grovelands artwork off special sites also left the entire visible entrance room in green text. Both locations still had real vine walls, grass and stairs.

The renderer now accepts the actual ground floor of a generated Grovelands lair. It checks the current map, zone instance, generation record, biome and depth. A name on the map, a replacement zone with the same address, a legacy record without a known generation history or a floor underground does not qualify. No change to rooms, movement, generation, saving, combat or other biomes.

| (1,0) | (7,0) |
| --- | --- |
| ![Same room before and after](entrance.png) | ![Second location before and after](second.png) |

[Walk toward the stairs](walk.gif) · [Continue from the older player](kept.png)

These are foreground captures from the isolated seed 65 player, 1440×900, with controlled arrivals and a clock set to tick 51660. The upper image is the old view. The lower image uses the same saved world and viewpoint. Four steps east reached the stairs at each location. In the second room a shambler wound up for a tendril lash, struck and recovered. The traveler still had 41 HP. All five paired surveys matched, with 232, 233, 233, 161 and 155 records. A cold Continue from the previous build restored the traveler at (44,12) tick 51700, with all 233 surveyed records matching. Stepping west worked.

The stairs themselves are still a faint green arrow. Give them readable steps in a later pass. Check visibility through fog and after walking away. Neither the underground levels nor other biomes get coverage credit here.

## Cost at ordinary desktop zoom

The first room went from 1,579 writes in 1.67 ms to 1,015 writes in 7.40 ms on entry. Inventory return went from 4.17 to 2.21 ms. Four steps averaged 1,852 writes in 1.95 ms before and 256 in 2.36 ms after. At the second entrance they averaged 1,216 in 1.36 ms before and 175 in 1.65 ms after. Walks still checked 2,000 cells per turn. The new fog uploaded on arrival and movement, never on inventory return or the 2.4-second idle sample. Both idle samples recorded zero world redraws. These are single comparisons against the text fallback. Less writing did not make the new art faster. The existing buffer disposal warning on quit remains.

## Checks

Both seed 65 entrance checks failed on the original rule and passed with the change. A separate case covered an unverified entrance. Of 1,202 Unity checks, 1,193 passed, six regional fixture checks failed and three allocation checks were inconclusive.

I then ran the full 68-case regional fixture group with the two runtime files restored to 32efbfc09 in the private test copy. All results and failure messages matched. Five checks expect a flat ground texture under a fixture where the painter submits the Peat Works relief. The sixth expects a water glyph over peat and gets no glyph. Check the actual water cue in play before changing any of those expectations. No tests were disabled.

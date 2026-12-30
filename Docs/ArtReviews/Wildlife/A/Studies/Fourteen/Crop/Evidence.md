# The grazer and the two wheat rows

[Matched setups](Setup.png) · [Corrected field](Crop.png) · [Feeding in play](Feeding.png) · [Turn samples](Meals.csv)

**Moving the grazer one cell left restored the wheat.** Both A14 tests left the reserve standing and harvested only the intended row. The crop changed from golden heads to a cut bed after the second paid wait. The clock advanced from 3610 to 3630.

| Trial | Animal · food · reserve | Before staging | Clover Tug, pose 10 | After two waits |
| --- | --- | --- | --- | --- |
| A13 · 79e8bd43e | (28,14) · (29,14) · (26,14) | [Tilled ground](A13Site.png) | [Stacked rows](A13Ripe.png) | [Cut marks](A13Cut.png) |
| A14 · e9de244d3 | (27,14) · (28,14) · (25,14) | [Open grass](A14Site.png) | [Two ripe rows](A14Ripe.png) | [Only the reserve remains ripe](A14Cut.png) |

**Why the first scene failed.** The seed 65 terrain inventory recorded Grass and CropRow at (29,14). The first probe placed a RipeCropRow over that CropRow. The renderer rejects two rows in one cell. Use A13 for transfer logic only. The corrected setup put both rows on grass. Its target used Peat Works relief through harvest.

**What the player sees.** During Clover Tug, the green tip brushes the standing crop. The heads stay high. In the ordinary trial, sheet frame 262 shows A Vole Underfoot, pose 10. The real harvest replaces the heads with stubble in both cases. These are informed observations. No user approval is implied.

## A14 turn checks

Standalone Unity at 1280×800, camera scale 1, seed 65, Overworld.11.3.0. The traveler stood at (23,14) for both grazer trials. Animals and food were staged. An ordinary trial left gesture selection to the game. Times show the first recorded frame of each paid turn measured from the sample that sent the first wait. They include capture cost.

| Trial | Animal cell | Starting idle | Paid turns in ms | Outcome |
| --- | --- | --- | --- | --- |
| 01g | 27,14 | Forced Clover Tug | 28 / 731 | One harvest. Reserve intact. |
| 01o | 27,14 | Ordinary A Vole Underfoot | 11 / 670 | One harvest. Reserve intact. |
| 02g | 23,12 | Forced Cricket pounce | 12 | Magpie targeted. Meat untouched. |
| 02o | 23,12 | Ordinary Tail for a pillow | 20 | Magpie targeted. Meat untouched. |
| 02a | 36,10 | Forced Cricket pounce | 33 / 927 / 1841 | Two bites. Meat removed. |
| 02b | 36,10 | Ordinary Dig for grubs | 12 / 930 / 1844 | Two bites. Meat removed. |
| 02c | 43,13 | Ordinary Wash behind the ears | 13 / 927 / 1838 | Two bites. Meat removed. |
| 02d | 43,13 | Forced Cricket pounce | 16 / 927 / 1837 | Two bites. Meat removed. |

The first two hunter setups failed to trigger feeding. Both hunters targeted a Magpie and left the meat in place. At the other two sites, the hunter bit twice before the meat disappeared on turn three. All 16 first and last meal captures matched the corresponding pixels in the full camera.

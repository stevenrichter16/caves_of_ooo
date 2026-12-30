# The wet Riverwarden

The player needs to recognize the same low jaw after leaving a grip, following one cell west and seizing again. A large blue R lost both face and jaws.

This technical review uses the AR4 recorded player on `656bd1f33`, seed 64, zone Overworld.2.1.0, 1280 × 800 at normal zoom, initial tick 3610. [Recorded samples](Frames.csv) list the submitted tile and the owner's position independently. They include the earlier ABaseSThree control, which never crossed the cell boundary in its own release take. The combat rolls were independent.

| Sample | Tick | State |
| --- | --- | --- |
| 76 | 3640 | First hit for 14. The caiman still has its art while gripping at 71,13. |
| 100 | 3650 | The traveler tears free. The animal follows to 70,13, becomes coated with water and gets drenched. Its new tile is a glyph. The step starts 16 pixels to the right of the destination. |
| 115 | 3650 | The motion has settled at 70,13. The glyph remains. |
| 125 | 3660 | A second hit for 19 and a new grip. The coating ends while the blue glyph persists. |
| 157 | 3670 | The traveler tears free and the Riverwarden moves to 69,13. The glyph remains after the step settles at sample 170. |

All 133 samples from 100 through 232 retain a visible, explored, topmost Riverwarden with the same identity. The missing body persists for 2.142 seconds between those sample times, including 32 samples in the second grip. No recorded sample has both a grip and a separate follow-through.

## Why this happens

The water coat calls `LiquidCoveredEffect.RefreshWaterCoupling`. A separate `WetEffect` supplies `&B` and can outlast the coat. In AR4, `FlatPixelWildFaunaCatalog.TryResolve` rejected this active tint. A glyph still had a legitimate owner. The identity check in `FieldBehaviorArt.Sheet` therefore had no native body to match.

The correction in `0f433d7c3` limits admission to the canonical Riverwarden with its own valid active WetEffect as the actual source of the blue tint. The native path retains the Render color cue. The separate status refresh requests repaint on drying. The test should reject a different blue effect, preserve OldRiverwarden and verify a new attack or grip after moving.

These records establish the earlier defect. The reviewed control could not establish a wet crossing. Test the new player with the same cell transition before claiming a correction.

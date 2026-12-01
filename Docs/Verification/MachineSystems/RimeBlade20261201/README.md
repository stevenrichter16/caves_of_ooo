# A field blade shaves rime from visible cold terrain

An adjacent natural frost vent or ice sheet offers one rime flake to a
sound flexible blade. The action keeps the blade, takes one turn, and
makes noise. A scraper uses the same deposit and can reach two cells
from its pack menu. Use a scraper for hot scale. Only steady natural
cold supplies rime flakes.

## Mac playtest

The private run used an existing seed 65 traveler with an equipped dagger
and no supplied items. The old Mac build walked diagonally from the
natural vent at `(62,13)` to the dry shoulder at `(63,14)`. The same
vent offered no blade action. The new build loaded that exact save.
The original Continue applied the standard starter recipe book migration.

| Player action | Saved result |
| --- | --- |
| Examine the visible frost vent and close the reader | Tick 9830, 27/42 HP. The reader shows the blade option and cold-proofing use. No stock is created. |
| Shave with the equipped dagger | Tick 9840. One rime flake `72085` enters the pack. Dagger `2703` stays equipped. The other end of the vent group holds the sole stock record `72050`, with two of three catches remaining. The action makes noise. |
| Press the exact flake from the pack | Tick 9850. Flask `10242` goes from two to three coats. The flake is spent and the water flask still holds one measure. |
| Coat the worn cloak | Tick 9860. The flask returns to two coats. Cloak `2705` gives +35 cold resistance with 100 worn turns remaining. Fresh Continue keeps the effect, vessels, blade, and source stock. |

The flask already held two coats made from frost lichen. This replay
shows one flake adding exactly one coat to that stock. The prior lichen
and dry-route comparison remains the protection and avoidance baseline.
The new Mac trial used a frost vent. Natural sheet ice, the shared
scraper catch, broken blades, and interruption are covered by native
tests.

Four added cases failed on the old code because the new action was
absent. The final focused run passed 287 cases. Independent source and
gameplay reviews agreed on exact stock, tool, output and custody. The
universal Mac build of `97d1566f0` took 21 seconds with no errors and
four warnings. It was played on Apple silicon. Both runs stopped and
verified 866 normal save files, both preference files, the input saves
and retained apps.

[Frost vent Examine](01-frost-vent-examine.png) · [Shave quote](02-shave-quote.png) · [Coated cloak](03-cold-proofed-cloak.png) · [Exact observations](observations.json)

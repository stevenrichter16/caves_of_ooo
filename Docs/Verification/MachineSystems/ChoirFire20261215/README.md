# A cooking fire on Choir ground

A traveler has a cold campfire and one fire-moss. Two actions cost the last piece. How can the traveler tell which one will anger the Rot Choir?

Choose **Light coals** to cook. Choosing **Set campfire ablaze** instead can start a spreading fire. The action now says how much standing the traveler will lose if the object catches fire, before they spend anything. There is no extra confirmation. The same warning appears when using fire-moss or a torch from the pack, or choosing between sources at the fire.

## Two visits to the same camp

The private Mac player continued the Grovelands trip at (28,2) in Overworld.2.6.0 at tick 3650. The earlier trip had a supplied hatchet. Campfire 15346 to the north held 20 fuel. Both choices used the same single fire-moss, 7133. Backing out first preserved the turn, standing, moss and cold hearth. Each confirmed action took one turn.

| Choice | Standing after use | Fuel after use | On a fresh Continue and one wait |
| --- | --- | --- | --- |
| [Light coals](01-coals.png) | −18 | 19.5 | The coals stayed hot. Fuel fell to 19. Standing stayed at −18. |
| [Set campfire ablaze](02-blaze.png) | −58, Disliked | 18.625 | The fire kept burning. Fuel fell to 16.875. Standing stayed at −58. |

[Fire-moss in the pack](03-pack.png) showed the same warning and produced the same blaze. At a different camp in Overworld.10.11.0, setting the eastern fire ablaze took one of three fire-moss, gave the spread warning alone and left standing at zero.

For a controlled comparison a copy exchanged the hatchet and grimoire for a lit torch and raw meat. Choosing the [torch in the Ignite menu](04-torch.png) for a blaze cost one fuel and 40 standing. Lighting the coals left all 50 torch fuel and standing intact. Both visits cooked one meat on the next turn, kept the moss and ended at tick 3670. The useful distinction is the risk and cost of spreading fire. Either fire can cook.

## Coverage and limits

The two object actions use the existing grove and player checks. The warning respects the standing floor, including a loss of five at −195. A vetoed attempt costs no standing. Surface heat, ordinary kindling and fire spreading from another object have separate rules. No burn, faction, save or payment behavior changed. The baseline showed only a spread warning. Adding a warning to every source of heat would have discouraged safe cooking.

Nine expected failures and 112 passing controls preceded the fix. All 892 focused Unity EditMode cases passed, including a sweep of 51 distinct eligible object blueprints, visibility, non-player ignition, cancellation, mixed sources, terrain, propagation and the reputation floor. The private GameBootstrap player exercised the camp choices with normal inputs. We did not observe a spreading chain in that walk or play every object. An isolated copy of the traveler's save retained tick 24337, location, 11/43 health, 705 drams, 32 inventory entries and the three recorded temper effects. Four production file hashes matched. No full regression, public build or performance measurement.

The pack warning exposed a second issue. It advised lighting the coals, but the pack offered only the blaze. Both fire-moss and the supplied torch reproduced this. Check the striker as well and preserve the exact selected source. When offering a safer choice, make it reachable from the same menu.

Local records are in `~/coo-verification/runs/ChoirFire20261215`, including the matched visits, offsite control, native results and traveler comparison. Gallery sheet 71 contains the four views above.

Independent source and recorded-play review found no blocking issue. The warning fit all three menus. The pack text is small. No injury or full burn duration was tested.

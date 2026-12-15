# Light the cooking coals from the pack

When you select fire-moss or a lit torch, **Light coals** now appears above **Set campfire ablaze** at a nearby cold campfire with fuel. A dry striker with a strike left and a lit wickrush candle also work. Each row names the direction and the hearth. Choose the one you want. Lighting coals takes one action and starts the fuel already in the fire.

The [previous fire warning](../ChoirFire20261215/README.md) suggested the safe choice, but the inventory menu left the player to find it somewhere else. Direct the heat to the selected hearth from the item itself. A nearby flame remains available from **C**. The player can still choose to spend their own supply.

## What happened in the private Mac player

Each comparison started with the unmodified checkpoint or the disclosed control below. Backing out kept the turn, supplies and cold hearth. Committing once advanced 10 ticks.

| Selection | Result |
| --- | --- |
| [One fire-moss](01-moss.png) | At (28,2) in the Grovelands, the last moss lit the northern coals. Hearth 15346 went from 20 fuel to 19.5 and showed about 39 turns. Standing stayed at −18. |
| [A carried torch](02-torch.png) | The same hearth lit. All 50 torch fuel and the moss remained. Repeating from the same starting state with moss selected consumed that moss and left the torch alone. |
| [A flint striker](03-striker.png) | Beside a second, already hot fire, the eastern campfire lit. Striker 2297 went from 12 strikes to 11. All three moss remained. Hearth 2738 showed 9.5 fuel at tick 4290. |
| [Cooking after Continue](04-meal.png) | The torch visit resumed at tick 3660 with the coals still hot. The lighting action was gone. One raw meat became one cooked meat by 3670. Walking south and back north left 18 fuel and about 36 turns at 3690. |

The Grovelands checkpoint came from a trip with a previously supplied hatchet. The torch and raw meat comparison replaced two carried items on a separate private copy. The flint visit used an older high-capacity, high-health workshop control in Overworld.10.11.0. These visits demonstrate use, cancellation and return. They do not demonstrate earning the supplied items or waiting out the entire fire.

## Implementation and checks

Only the pack asks for this additional list. Within the nine local cells, the selected item reuses the hearth's explicit choices and the same payment and rollback. The command keeps the target, direction, origin and quoted source. A changed target or missing supply must never redirect spending. No new saved fields, rule for spread or separate heat calculation.

The first run had 26 expected failures and 60 passing controls. One subsequent test put two identical torches together, which formed a single stack. Equipping one before adding the other made the two-source test exercise independent torches. The single-torch rule is unchanged. The late interruption case also checks that losing the selected flame preserves an unrelated injury. Native tests cover the field campfire, camp hearth, spread cooking coals and the glade's finite campfire. They include damp coals, hidden, empty, hot and displaced targets, different sources, cancellation and no duplicate choices in C. Candle and equipped variants have native coverage. All 1,629 focused Unity EditMode tests passed.

An isolated Continue and resave of the traveler's copy retained tick 24337, location, 11/43 health, 705 drams, 32 inventory entries and the three recorded temper effects. The four original file hashes matched. Independent source and recorded-play reviews found no blocker. The pack lettering is small at the captured resolution. No full regression, public build or performance measurement.

Local receipts are in `~/coo-verification/runs/PackCoals20261215`. Sheet 72 shows the three pack choices and the post-Continue cooking action. When advice names an alternative, check that the player can take it without leaving the menu.

# Craft with supplies in a placed camp box

December 16 · Overworld.12.9.0 · Private Mac player

Could someone with a full pack see what fire clay makes, pick one of two separate pieces and actually use it where it sits? The earlier box menu offered two jobs. Opening the box lost that clue and the traveler could not take the clay at capacity. Keeping only that shortcut would suit a returning player who knows what to make. Automatically taking materials would fail at the weight limit.

## What changed

Open your placed camp box, highlight a free ingredient, then press Left or click **Craft with** on its row. The box uses the same recipe references as the pack. **At box** appears for eligible work. Choose the product, check the materials and destination, then choose **Make**. Left and Right change the destination. Back returns to the same item. Take, Take one, Read and Store keep their controls. Finish a pending transfer before making a tool.

The exact selected primary or secondary ingredient must participate in payment. The work uses the existing camp box command and eight bench recipes for seven tools. Single and pooled costs keep their identities. The ordinary C shortcut remains. Other matches here are previews. The feature does not transfer goods, grant recipe knowledge, combine pack and box stock, or authorize a visitor. Separate direct actions such as cooking from the box still exist.

| Evidence | Result |
| --- | --- |
| [Before](01-before.png) | The open box had no recipe option. Attempting Take gave a weight refusal at 19/19 lb on c930a8698. |
| [Select the second clay](02-selected.png) | The new control sits beside the chosen unit. The pack is already full. |
| [Send to camp box](03-confirm.png) | Pack showed a 2 lb refusal. Confirming it and backing out spent nothing. A virtual controller reopened the same unit and made the condenser. |
| [Fresh Continue](04-continue.png) | The same box holds the tool, the untouched clay, both fish and the flask. The weight warning is for taking the selected fish. |
| [Send to pack](05-carry.png) | On the normal capacity branch a mouse opened the same kind of ingredient. A tonic flask stayed preview-only. F1 and Back preserved the nozzle choice. Clicking Make used both clay and the spike and carried one nozzle at 21/150 lb. |

Both branches started at (40,12) at tick 4300 beside the western box, southern bench and eastern hearth. The [earlier fixture](../BenchBoxTools20261216/README.md) supplied stock including one spike, a bench kit and the second clay. The low capacity was controlled. In the first branch spike 17601 and selected clay 17602 became condenser 17603. Clay 15341 stayed. In the other branch the same inputs and 15341 became nozzle 17603. They are separate saves. The normal turn advanced to 4310 in each. Fresh Continue in a new process matched each recorded pack and box exactly. See [observations](observations.txt).

A sari-snake hit the traveler for 6 during the first craft. The turn is real. This is a reason to try a wall at a future workshop. The snake shared the eastern hearth cell, so use a suitable earlier, empty approach for placement. Do not put a panel on the snake. A useful follow-up would compare the same approach with an unblocked path and verify the player can still reach the box and bench. A movable wall is no promise of security.

## Checks and limits

- Initially 25 failing action cases. Three intermediate tests were offering a merged-away clay. The corrected fixture preserves three distinct physical units and checks membership before selection. Added three stale-view cases. All 28 new cases passed in 1,156 focused EditMode passes with no skips. Coverage includes eight jobs with each input, two destination states, selected units in a pool, spare stock, quantity, owner, visibility, reservation, bench movement, capacity and a pending pickup. The changed viewer case uses an invalid viewer. It does not demonstrate two valid co-located actors.
- Bounded independent design review identified secondary selection as the main risk. Source review caught invalidated visibility and Back after changes. Rechecked both fixes and obtained independent recorded-play review. Live play exercised two products, the blocked Pack branch and a preview. No other production path or controller hardware claim.
- Apple M5, Unity 6000.3.4f1, private player with scripted keyboard, mouse and controller. Build reported zero errors and four warnings. The player logged a compute buffer disposal warning on exit. No full regression, performance benchmark, new public app or player-built house.
- A separate isolated traveler Continue and resave preserved turn 24337, location, HP, drams, worn items, carried inventory and recorded temper effects. All four protected production files matched their prior hashes. The production save was never the playtest destination.

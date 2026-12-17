# Build a corner from your pack

Select a whole timber wall panel and choose **Build with panels**. The count includes the selected piece and the spare panels that match it. Use the mouse, arrow keys or controller to aim on any of the eight squares beside you. Green means the piece fits. Click, press Enter or press A to set it down for one turn. The cursor stays on the last square. Choose another square, or press Escape or B to finish. C still works for a single placement.

| Place the northwest panel and point north | Add north and west, then finish |
| --- | --- |
| ![A green outline marks the next square. Fourteen panels remain.](next.png) | ![Three pieces form a corner and block sight.](corner.png) |

## A repair where order matters

In this field workshop, the traveler could walk out through the missing northwest corner. The direct replacement would have cut off a visible way around the wall. Lifting the adjoining north piece made space for the corner. With the door closed the final piece still failed. That attempt kept the panel and cost no turn. C at the same square agreed. Opening the adjacent door exposed a path, and the piece fit.

| Last panel with door closed | Same location with door open | Both pieces back in place |
| --- | --- | --- |
| ![A red outline shows the refusal at 44,11.](closed.png) | ![Green at 44,11 after opening the door and refitting the corner.](open.png) | ![The last placement finished the run and the door can close.](fitted.png) |

The first driver expected the second placement to succeed at tick 4910. The refusal exposed a useful difference between the two layouts. Repeating from the same saved gap, the traveler opened the door first, lifted the north piece, placed both with a single cursor, then closed the door. The room again had 15 standing panels and a closed door at 4940. A new Continue confirmed the wall reading. The current refusal describes access in general. Showing a useful local suggestion is still open. Opening a door alone did not fix the original corner.

## Scope and checks

* The private test copy came from the [workshop comparison](../HousingRoom20261217/README.md). It had supplied kits and two relocated snakes. GameBootstrap used scripted keyboard, virtual controller and mouse events. The run compared the same initial 15 panels with three controls. These were controlled layouts.
* The first selected piece went northwest. The keyboard run placed three pieces in three turns. Confirming underfoot, canceling and confirming on a filled square spent nothing. Continue retained the same three pieces. The north panel stopped movement, came back up and went down with ID 17605 and its own installation count advanced to two. The recovered panel and spares could build together.
* Holding the controller confirmation for 0.7 seconds placed one piece per press. The first mouse run failed even with a valid east square. Using one mouse source for both position and clicks fixed it. A repeated click east cost nothing. The southeast click placed the second piece. The cursor shows the name in the visible header because the focus display omits the summary.
* The placement list pins physical pieces in the pack. It compares their state, including labels, and disregards prior installation count only for equivalence. Every order uses the original set-down transaction. Damage to a panel, a changed label, changed custody, unavailable stock or displacement can invalidate the run. The player still confirms every piece. After a turn, net HP loss or a visible adjacent hostile stops the cursor. A distant miss or damage fully healed in the same turn may leave it active. Tests cover interruptions and identity edge cases. No live combat is claimed for this cursor.
* Independent review caught stale health and counts, plus a risk of disclosing unseen enemies. The checks now use the latest health, all remaining pieces and visible adjacent creatures. The final review compared the source and recorded inputs. The separate growing-bed check compares the entire fixture catalog with the blueprints and exercises loose and standing behavior for all 14, including doors and panels. Its old fixed count had stopped at 12.
* [Results and physical IDs](receipt.txt) include 1,081 focused passes, 22 new placement cases, the original failures and the saved comparisons. An isolated copy of the current traveler retained tick 24337, health 11/43, 32 pack entries and three temper effects after Continue and resave. All four original save hashes matched. No new saved fields. Unity 6000.3.4f1 on Apple M5, private player only. No public rebuild, Intel run, performance benchmark or full regression. Local traces are in ~/coo-verification/runs/HousingBuild20261217.

# A workshop with two boxes

Can I take the layout I worked out at home to a new site without hauling my private supplies along? Turning the standard drawing puts the door on the right side. It cannot give me two boxes. A second box changes where I can leave finished goods. That was the reason to keep this sketch.

## Try it

1. Carry a workroom plan. Stand next to your working camp bench inside a finished 5 by 5 timber room. Select the plan in your pack and choose **Try plan here**. Align the outline with your walls.
2. Choose **Trace room** with T, controller X or the button. Check the doorway and boxes. **Save sketch** writes the back. Cancel keeps the previous drawing. **Flip** with Tab or Y returns to the print.
3. Choose **Order parts** on the drawing in a provisioner’s trade screen, or just use supplies you have. At another clearing the sketch is a guide. Each piece still has to fit, be available and be placed. Use the other side if one box will do.

## What changed in play

In the earlier clearing in Overworld.12.9.0 the traveler at (34,13) had a bench to the north, a door south and a box east. I made another box from four timber, put it west and stored a lake perch in the east box. The south-facing print recognized 18 pieces and flagged a blocked floor. The sketch recognized 19. Canceling, tracing again with the pointer, saving and flipping kept tick 5860. After fresh Continue, controller Y showed the original, X offered to replace the sketch and B canceled. The closed door kept the outside step unseen.

![Reviewing the actual two-box layout before writing on the back](review.png)

I supplied a second set of 19 loose parts, a spike and fire clay in this private branch and raised the hard limit from 90 to 180 lb. The traveler carried 101 lb. The new spot was eight squares west in the **same zone**. With no parts standing it called for 15 panels, a door, a bench and two boxes. The exit was clear. The field preview spent nothing.

![Carried pieces matched the sketch at a clear site](field.png)

From tick 6020 to 6370, 35 turns including movement and closing the door, I placed each piece with C. The second workshop at (26,13) matched all 19 relative positions with different physical items. The first house and the older trail hut stayed standing.

![Second room with the south doorway open and the traveler between the boxes](workshop.png)

After Continue I put the spike and clay into the new east box. I chose **Box west** with the pointer and confirmed. Both ingredients left the east box and exactly one steam condenser appeared in the west box at 6380. I resumed, opened it, walked back through both doors and checked the original fish. At 6560 the same perch remained in box 17656. The new condenser 17693 stayed in box 17690. The separate field proof checks the saved identities, coordinates and custody. No storage contents were copied.

![The workbench previews both ingredients and the destination before spending a turn](condenser.png)

## Buying from the same drawing

On another branch I took the sheet to Yevven Reedfall in Sill. With 306 drams and no loose parts the shop offered 11 panels, one door, one box and a bench for 461. The printed side was four panels short. The sketch needed one more box too. Editing the partial offer and backing out left stock and money unchanged.

A second visit used the supplied set and higher limit. I sold two empty boxes at 17 each and kept the other components. With three available at 42% trade performance, the printed side quoted 91 drams and 12 lb. The sketch quoted 182 and 24 lb. Previously the shop could count several separate boxes but mark only the first one. The confirmation listed two, and fresh Continue kept 158 drams and boxes 17713 and 17689 with the traveler. The merchant retained box 17690 and 663 drams. These are separate histories from the workshop trial.

![An order for two boxes when three are available](order.png)

## Limits and checks

- An adjacent bench and the carried sheet reuse the existing placement view. The forge already has a long menu. Ordering, using the front or building by hand needs no tracing. The sketch saves a versioned grid alone. A changed sheet, missing or moved pieces, lost access, hidden corners, gaps or a broken only bench prevent saving. One door, visible personal timber walls and supported fittings only. The trial covered the 5 by 5 layout. No arbitrary footprint, rock tracing, automatic installation, roof or porter access.
- A loaded spare matters only when empty boxes cannot fill the remaining places. In play I took up both boxes. The sketch warned about the loaded one. The print could use the empty one. The same count handles torn awnings in native tests. Check the pieces still needed on site before choosing extras, even when totals on paper agree.
- Private GameBootstrap on Apple M5. Keyboard, pointer and virtual gamepad. The initial 27 failing sketch cases included a comparison whose buyer also needed more money. Corrected the test funds. Two more on-site warning failures reproduced after review. Final focused EditMode run passed 1,851 of 1,851, including mixed supplies, stock replenishment, buyback, cancellation and a layout change with matching counts. The final warning revision was replayed with both boxes and the receipt was resumed in that build. No full regression, performance benchmark, Intel trial or public package.
- Independent review of source and recorded play. The separate traveler copy resumed and resaved at 24337 with 11/43 HP, 32 carried entries, equipment, position, money and the sword’s three temper effects preserved. Four protected files matched their earlier hashes. Local inputs, logs, test XML, comparison and replay scripts are under ~/coo-verification/runs/HousingSketch20261217.

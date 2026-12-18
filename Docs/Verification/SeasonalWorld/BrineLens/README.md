# The Brine Lens in High Sun

December 18. Mac desktop, private seed 65. The release on the desktop is still Rainfall.

![The lifted plate, the hard layer and the scrape marks](brine-states.png)

## The choice at the bank

At the middle pool in the Beating, a flat plate on the north lip yields one brine crust to a scraper on a dry day. Taking it spends the deposit. Leave the plate in place until dry High Sun and its top layer lifts. Peel one flake without a tool. The lower one stays put for the scraper. If you leave the top alone it settles in wet weather or outside High Sun. A second visit in another year can expose an **untouched** plate again. It can never refill a harvested one.

The rim is solid salt already on land. It does not take liquid from the pool or refill it. The separate pool stock that supplies a tray or scraper remains separate. This is ordinary conductive brine crust, unsuitable for trade. It is distinct from Pale Salt. There is no new obstruction, mandatory trip or survival requirement.

![Four moments at the same pool](brine.gif)

## What was wrong

An old study of this spot offered an apparently working scrape and then did nothing. In the old player I walked east then south from 40,13, dodging the sky-sari. At 41,14 I stood on dry ground east of the deposit. The menu at 40,14 offered a scrape. Enter left the turn at 2760, the flake in place and no crust in the pack.

Two private diagnostic builds traced the menu through the command, tool and output checks. The flake was valid. This fixture had a 22 lb hard limit and carried exactly 22 lb. The 240 lb figure on the sidebar was the separate soft limit. The item transfer refused to overfill the pack. The menu never explained why. Neither probe ships.

![The action and its reason, cropped from the same menu](brine-space.png)

The menu now explains a missing scraper or insufficient space before spending anything. Trying the disabled row with a full pack left the clock and stock unchanged. I dropped two emberwheat sheaves. With 2 lb free, the same row worked. Jumping forward to High Sun left bare grooves and no harvest. An ordinary scrape needs only 1 lb of room.

## Real actions and Continue

The same old private save supplied a scraper. The game clock was set for the seasonal comparisons. All harvesting, inventory actions, combat, saving and loading used the game controls.

* I saved with room in the pack and loaded that branch. All 2,475 surveyed entries matched. During dry High Sun I dropped the scraper, selected **Peel loose brine crust**, and took one crust at tick 16330. Scrape then explained the missing tool.
* I saved, quit and used Continue. All 2,476 surveyed entries matched. I separately checked the hard flake and its menu because the survey includes the underlying render glyph, not the complete state of the Part.
* I died to a sky-sari on the first attempt to retrieve the tool. After loading again I drank a healing tonic, got its empty flask back and picked the scraper out of the pile. I scraped at tick 16350 and took damage from both the snake and sky-sari. Two crusts stacked. The pool still held 90 measures.
* I pressed one into the empty tonic flask for one coat of shock-proofing. I saved and quit again with one crust, a filled flask and 7 HP. Continue matched all 2,475 surveyed entries. The flask offered **coat buckler (worn)**. The combat log confirmed 100 turns of wear, then the character died from bleeding. A load followed by a controlled jump to tick 52320, the next High Sun, left the rim empty.

![Use a brine crust in the returned flask](brine-press.png)

![Coat the worn buckler](brine-coat.png)

## Boundaries and tests

The existing BrineRimStockPart owns the lifted, wet, hard and spent states. A saved Peeled flag is independent of the old Spent flag, which takes precedence. It uses the existing weather windows, paid action transaction, stack receipt and clock. A stale command, a missing tool or a full pack cannot remove stock. Both steps take one action apiece. No new global simulation or per-frame weather query runs. The glint plays on one cached six-pose tile. Its sprites, tile and texture are released with the regional renderer. Clock changes dirty the visible rim only when its displayed state changes.

The first gameplay run failed four new checks on the old implementation. The first corrected gameplay run passed 65 cases including the press and distillation tests. The drawing test covers the dry season boundary, idle step, hidden plate, remaining layer, spent plate and replacement by ordinary salt. Two ground reuse tests first measured zero unchanged tiles reused for a declared action on the Brine Lens and Peat Works fixtures. Their corrected baseline treats an unseen tile as fog rather than assuming an empty tilemap.

## Repeat on the final player

![Flourishing on the left and High Sun on the right at the same time of day](brine-then-now.png)

The final Mac harness was built in the verification clone. I kept the mixed combat walk above and also ran a controlled comparison with two nearby attackers moved out of the way. At the same daylight fraction (40 percent), same camera, same standing place and dry weather, the plate lay low in Flourishing at 4320 and lifted in High Sun at 16320. The close-ups join these moments, one hand action and one scrape. The last two paid turns gave two crusts with all 90 measures still in the pool. A separate daylight check in the first build showed the grooves at dawn. No extra drawing was added to other salt plates or the protected site.

I loaded the flask branch on the final player, moved the two attackers away and applied the coat. I saved the surviving character, quit and continued. All 2,475 surveyed entries matched. The buckler's Examine screenshot was byte-identical before and after loading. It listed +35 shock resistance and 100 remaining turns of wear. I did not test an electric attack in this encounter.

![The applied coat after Continue](brine-buckler.png)

## Desktop rendering

The clock compares the actual rim state at weather boundaries, including a dry-to-dry season change. No trigger is needed while the rim stays spent. The player still pays for a full visibility and geometry check after a declared world action. For the existing regional ground renderer, unchanged cells can now keep the floor they already have. The renderer checks the previous owner of the tile, base color, tile identity and final treatment. Pending bulk edits, mode or zone changes, wall layout invalidation and returning from a paused view keep the reset path.

Measurements from foreground 1440 × 900 verification players. Writes count environment layer operations reported by the game, not every GPU operation. The movement row is the mean of two full passes.

| Same private save and controls | Before ground reuse | After ground reuse |
|---|---|---|
| Idle after one zoom step | 121 frames, 0 writes, 0 fog uploads | 118 frames, 0 writes, 0 fog uploads |
| East, south | 510 writes per pass, 14.88 ms, 2 fog uploads in all | 510 writes per pass, 17.55 ms, 2 fog uploads in all |
| Scrape after freeing two pounds | 6,299 writes, 363 reuses, 15.71 ms, 0 fog uploads | 397 writes, 2,329 reuses, 14.79 ms, 0 fog uploads |
| Glint while idle | 250 frames, 0 writes, 0 fog uploads | 248 frames, 0 writes, 0 fog uploads |

The scrape saved 5,902 environment writes on this route. These samples do not establish a frame-rate gain. Several roaming actors picked different paths. I compared the initial world view and the 115 × 115 crop around the harvested flake after the scrape. Their RGB pixels matched. The wider views after movement differed. Cancelling the menu without acting produced zero world writes and fog uploads in 84 frames on the first build. A controlled year jump and two actions on the final close-up walk exercised the seasonal state and removal. Peeling and scraping used 401 and 403 writes, both with zero fog uploads. Full passes still visit 2,000 cells. Unity's existing ComputeBuffer disposal warning remains at player shutdown.

## Reproduction record

[Gameplay](../../../../Assets/Scripts/Gameplay/World/BrineRimStockPart.cs) · [gameplay tests](../../../../Assets/Tests/EditMode/Gameplay/World/BrineRimStockTests.cs) · [render tests](../../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.OuterFlats.cs)

The final targeted Unity run passed 1,191 tests with no failures. Three existing regional lookup allocation checks were inconclusive. It covered brine, proofing, scrapers, calendar, rain, clay, cooking fire art and the Beating and Sodden renderers. This was not a whole-project regression. The private evidence folder SoddenShale20261217 holds saltOld, saltTrace, saltTraceB, saltPlay, saltLift, saltBack, saltKeep, saltPerf, saltPhoto, saltGear, saltWorn, the saltGold player and saltReg.xml. Private phone guide version 5 includes the small H.264 clip and GIF.

The exposed rim is one existing authored location. The broader salt-basin waterline, glassmaking sand, annual variation, wildlife, smith demand and timing trials remain open.

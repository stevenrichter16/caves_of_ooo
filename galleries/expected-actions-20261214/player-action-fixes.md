# Caves of Ooo · 102 player action fixes

December 14–15, 2026. Each number matches the original list. Some examples illustrate choices. The playtest records linked in the HTML edition describe the exact setups and limits.

## In the fieldcraft-and-rest Mac build

- **1. Wellmeet’s letter**
  - **Before** — A visiting oath-keeper could take the report meant for the person who hired you.
  - **Fix** — The receiving host names the original client. Only that client settles the commission.
  - **Example** — After delivering the letter to Dovrek, report to Varrik at Wellmeet. The visitor can still explain the visit.

- **2. Healing from a bag**
  - **Before** — A stored tonic was usable, but a healing pad beside it had to be unpacked.
  - **Fix** — Apply one pad inside a carried container and leave the rest there.
  - **Example** — In the field satchel, one knitmoss pad took the traveler from 11 to 15 HP.

- **3. Finding containers and supplies**
  - **Before** — The field satchel was under Miscellaneous. Some items with two uses were hard to find in a filtered pack.
  - **Fix** — Filters recognize all relevant uses without repeating items in the full list.
  - **Example** — Look under Containers for a satchel or camp box. Find packaged lamp oil under Materials as well as Reagents.

- **4. First conversations at the archives**
  - **Before** — Opening questions assumed you already knew about the stones and the archivists’ plans.
  - **Fix** — Start with the work you can see and let the archivist explain it.
  - **Example** — Ask Hollin how a map can be kept from getting lost. He introduces memory-marble.

- **5. Stored remedies**
  - **Before** — A remedy that worked loose in the pack could become unusable inside a satchel.
  - **Fix** — Use one dose in place and see what it treats. The usual cost and empty-bottle rules still apply.
  - **Example** — Apply a stored sumpsieve pad for marsh-gas poisoning without withdrawing it first.

- **6. Keys in carried storage**
  - **Before** — Unlock could miss a matching key tucked into an accessible bag.
  - **Fix** — Locks check accessible carried storage and leave the key where it was.
  - **Example** — Open an iron strongbox with the spare iron key inside a field satchel. The key stays there after Continue.

- **7. Selling to a shop with little cash**
  - **Before** — All quoted a sale the merchant couldn’t afford. You found out after confirming.
  - **Fix** — The quantity picker shows how many units the buyer can pay for.
  - **Example** — Ostrel has 8 drams. At 3 per bog sap he can buy two of your four, leaving him 2 drams.

- **8. Taking part of a stack**
  - **Before** — A stack on the ground or in a crate could be too heavy even when a single piece fit.
  - **Fix** — Take one and leave the rest in place.
  - **Example** — With 3 lb free, take one 2 lb dried meat from a 4 lb pair.

- **9. Reading a book on the ground**
  - **Before** — You had to pick up an accessible recipe book before reading it.
  - **Fix** — Read it directly with C. Learning the recipes doesn’t require keeping the book.
  - **Example** — At Cinderhold, read the dropped God Recipe Book and leave it on the ground.

- **10. Repair instructions**
  - **Before** — A well manual and an oven guide described themselves as a one-pound item.
  - **Fix** — Read repair instructions names the material, whom to see or where to work, and the lasting result.
  - **Example** — Read the well manual before setting out and bring silver sand to Dovrin. You keep the manual.

- **11. Pickup weight**
  - **Before** — The pickup list said a load was too heavy while F1 said you could carry it.
  - **Fix** — The detailed view accounts for your current load and the quantity that fits.
  - **Example** — At 19/22 lb, the full pair of dried meats is 1 lb too heavy. One fits.

- **12. Asking about finished repairs**
  - **Before** — An elder could explain how to rebuild something you had already fixed.
  - **Fix** — Ask about its current condition. The answer uses the saved state of that village.
  - **Example** — After Dovrin repairs Sill’s well, ask how the water is holding up.

- **13. Knotflax cord costs**
  - **Before** — The two one-coil uses were separated by costlier recipes, and the danger of a snare was easy to miss.
  - **Fix** — The reader groups uses by cost and warns who can get caught.
  - **Example** — Two coils can make a cast net. A well line or a snare takes one, and your own snare can catch you.

- **14. Recovering an unused snare**
  - **Before** — An intact snare you set offered only Examine.
  - **Fix** — Unstake the unused snare to recover the coil you put into it.
  - **Example** — At Morrowfast, setting a loop reduced two coils to one. Removing it after Continue restored the pair.

- **15. Eating food where it lies**
  - **Before** — A full pack could prevent you from eating food within reach.
  - **Fix** — Eat one here consumes a portion without requiring room to carry it.
  - **Example** — At 21/22 lb, eat a 2 lb dried meat on the ground.

- **16. Returning packed rentals**
  - **Before** — A quartermaster could say you had no loans because the borrowed item was in a bag.
  - **Fix** — Both conversation and C can return an accessible rental directly.
  - **Example** — Return Tine’s packed hand sieve to Ossik at Tally and collect 3 Ink.

- **17. Putting an item away**
  - **Before** — You had to leave the selected item, open a bag and find the item again.
  - **Fix** — The selected item offers compatible carried containers.
  - **Example** — Select your spare iron key and put it straight into the field satchel.

- **18. Drinking and eating from storage**
  - **Before** — A flask let you pour or transfer water but offered no sip. Stored food also needed a direct single-portion action.
  - **Fix** — Drink one measure from a single fresh-water flask or eat one stored portion in place.
  - **Example** — A sip from a 4/4 tonic flask leaves 3/4 and relieves one layer of parch.

- **19. Occupied furniture**
  - **Before** — A chair could tell you to step onto it before admitting someone else was sitting there.
  - **Fix** — The menu checks occupancy and explains when you need to move.
  - **Example** — Beside an occupied Sill chair, you see “That chair is already in use” before taking a step.

- **20. Inspecting rentals**
  - **Before** — Choosing a loan spent Ink immediately, and F1 didn’t show the item.
  - **Fix** — Select it or press F1 to inspect the actual loan. Only Rent charges you.
  - **Example** — At Tally, inspect the tool and back out. The traveler still has 39 Ink and the same row selected.

- **21. Putting out a built fire**
  - **Before** — Pouring an entire flask onto a built campfire could leave a puddle and a burning fire.
  - **Fix** — Put out spends only what the fire needs. Cool explains a partial dose.
  - **Example** — At the tested fire, 8 of 12 measures put it out. The traveler kept 4 water and the hearth kept its fuel.

- **22. Watering from the pack**
  - **Before** — The plant offered a dose, but the flask offered generic pours and the skin lacked a matching shortcut.
  - **Fix** — The vessel lists reachable crops, direction, water cost and extra growing time.
  - **Example** — Choose the sumpsieve east of you. One of two measures is enough to reach harvest, leaving a drink.

- **23. Reading nearby timber yields**
  - **Before** — The hatchet described a one-timber branch even when the tree beside you yielded three.
  - **Fix** — Its instructions show a reachable source’s yield and warn about stored contents.
  - **Example** — Near a tree you see three timber. Near a loaded hollow log you learn its contents will spill.

- **24. Grit and slippery ground**
  - **Before** — The pack quoted the same cost on dry ground and slippery ice without telling you which needed grit.
  - **Fix** — Preview slip risk and how long existing footing lasts before using more.
  - **Example** — With one silver sand left, see that the ice west of you has three slippery turns remaining.

- **25. Harvesting remains**
  - **Before** — Harvest didn’t say what you might recover or whether a failed attempt would destroy the remains.
  - **Fix** — The action previews the material, range, odds and what gets consumed.
  - **Example** — A reedfrog has an 80% chance of yielding one or two frog oils. The body is spent either way.

- **26. Mining on Choir ground**
  - **Before** — A vein mentioned local law without saying what digging would cost.
  - **Fix** — Harvest shows the actual standing loss and respects the minimum.
  - **Example** — A protected iron vein warns of a 15-point Rot Choir loss before you dig.

- **27. Collecting rain**
  - **Before** — The frame could supply water, but selecting the vessel didn’t offer the same choice.
  - **Fix** — Use Catch from the vessel and see the amount, resulting level and shared reserve.
  - **Example** — A flask with one space takes one of three measures at Morrowfast, leaving two in the frame.

- **28. Choosing between similar creatures**
  - **Before** — Two nearby sari-snakes produced identical choices. A failed action could announce Wet too early.
  - **Fix** — Water and fire-clay choices show direction. The effect waits for a successful payment.
  - **Example** — Choose the southeast snake rather than guessing between it and the one directly south.

- **29. Emptying a packed fish trap**
  - **Before** — A trap held a fish but directed you to set it down, even when placement was unavailable.
  - **Fix** — Take an existing catch from the carried trap.
  - **Example** — At the Stump, remove the lake perch without finding another stretch of fishable shore.

- **30. Collecting from a packed tray**
  - **Before** — Lifting a tray charged the vent, yet collecting its contents required placing it again.
  - **Fix** — Gather the settled material from the pack without drawing a second time.
  - **Example** — Recover the two vent scales already in the tray and leave the vent’s remaining supply alone.

- **31. Disabled item actions**
  - **Before** — Highlighting a blocked action said only “unavailable.” You had to try it to find out why.
  - **Fix** — The highlighted row explains the immediate problem and what to do.
  - **Example** — At 554/554 lb, the tray says to make room and confirms the material will stay inside.

- **32. Airing out wet gear**
  - **Before** — A wet item’s menu gave no way to use the drying surface beside you.
  - **Fix** — Select the item to air it under an awning, on guest-cloth or on a drying shelf.
  - **Example** — Use the wet torch’s menu beside an awning. It stays in your pack.

- **33. Damp lights**
  - **Before** — One warning confused moisture that raises shock risk with moisture that prevents lighting.
  - **Fix** — The reader distinguishes the two thresholds. An interrupted attempt preserves the flint strike.
  - **Example** — A 27% damp torch can still light. At 57% it tells you to dry it to 35% or less.

- **34. Drying at a hearth**
  - **Before** — The fire could dry an item, but the same item couldn’t choose the fire.
  - **Fix** — Dry carried gear from either end with the same preview and interruption rules.
  - **Example** — At Cinderhold the torch went from 27% to 2% moisture in one turn and kept its 42 fuel.

- **35. Planting from a seed**
  - **Before** — Plant here looked usable on untilled ground. A failed attempt revealed the missing preparation.
  - **Fix** — The seed shows suitable beds by direction and checks the chosen bed again before spending it.
  - **Example** — Select a sumpsieve seed, see which adjacent bed is prepared and plant there.

- **36. Leaving a trail mark**
  - **Before** — All seven note choices could disappear without explaining why grit still worked.
  - **Fix** — One disabled marking action explains the obstruction while keeping Scatter grit available.
  - **Example** — Pick up the torch lying on the grass or step onto a clear square to leave a note.

- **37. Rain after replanting**
  - **Before** — A replacement seedling could look watered because the old crop had received the shower.
  - **Fix** — The reader separates the bed’s rain history from the new plant’s moisture.
  - **Example** — Replant during the same shower. A dry seedling now shows that it still needs water.

- **38. Choosing a scraper deposit**
  - **Before** — An exhausted nearby vent could hide another reachable deposit from the scraper menu.
  - **Fix** — Choose any visible deposit in reach. Multiple faces of one supply count once.
  - **Example** — At the Workshop, select hot ash northeast of you after the steam vent runs dry.

- **39. Working on surface films**
  - **Before** — Cleaning up oil was listed as spreading material. Several different effects shared the same heading.
  - **Fix** — The ground menu distinguishes cleanup, freezing and electrical discharge.
  - **Example** — On a brine film, see what pith, frost lichen and spark-root would each do before choosing.

- **40. Waiting for fish**
  - **Before** — A nearly ready shoal still said to come back in a day.
  - **Fix** — The bank and net use the last cast to estimate when fish rings might return.
  - **Example** — At Tine the near-return cue justified one wait. Rings appeared and casting became available.

- **41. Splitting the rinse cost**
  - **Before** — Two measures in one bottle worked, but one measure in each of two bottles didn’t. Transfer destinations looked identical.
  - **Fix** — The rinse can spend two accessible measures across vessels. Transfers identify destinations.
  - **Example** — Use the last clean water in two flasks without pouring them together first.

- **42. Planting on flooded ground**
  - **Before** — Seeds that needed no hoe could bypass the water check and grow through a pool.
  - **Fix** — Ordinary seeds require suitable ground and point to the bank when flooded. Damp soil still works.
  - **Example** — Step out of the pool to plant emberwheat. The refused attempt keeps the seed.

- **43. Placing several camp kits**
  - **Before** — Make camp promised equipment you weren’t carrying and reported failures for spare trays.
  - **Fix** — The preview uses your actual kits, nearby sources and available spaces. Spares stay packed.
  - **Example** — With two trays and one suitable spot, set down one and carry the spare onward.

- **44. Screening wet material**
  - **Before** — A wet packet offered no screening action, and dry spoil could suggest you needed space you already had.
  - **Fix** — The reader distinguishes drying, missing tools and actual carrying requirements.
  - **Example** — With a sieve already packed, dry the wet clay and grit. Looking for another sieve won’t help.

- **45. Gathering a whole packet**
  - **Before** — You found out a packet was too heavy only after it landed on the ground.
  - **Fix** — Preview its full weight and excess. You may still gather it and leave it there.
  - **Example** — At the wet seam, see you are 2 lb short and decide whether to put down the bellows first.

- **46. Condenser duplicates**
  - **Before** — The pack could show 24 choices where a single vent showed 12, obscuring which stock you would spend.
  - **Fix** — Each supply and receiving vessel gets one choice. Separate supplies show directions.
  - **Example** — Choose the flask marked Garden water and take one measure. The shared stock has 3/4 left.

- **47. Fire capacity and lamp oil**
  - **Before** — A nearly full fire offered far more fuel than it could hold. Packaged lamp oil was incorrectly unavailable.
  - **Fix** — The preview shows useful fuel, overflow and extra flame time. Packaged oil works.
  - **Example** — With 29.5/30 fuel, one timber adds only 0.5 and wastes 9.5. You can save it for later.

- **48. Feeding a particular fire**
  - **Before** — The fire accepted supplies that had no Feed action in the pack. Older timber could also be refused.
  - **Fix** — Choose a visible hearth from the fuel item and preview its actual gain. Older timber qualifies.
  - **Example** — Select resin and feed the fire you want instead of spreading a coating.

- **49. Storing things in a hollow log**
  - **Before** — The log could accept an item through its own menu, but the selected item couldn’t find the adjacent log.
  - **Fix** — Pack items list accessible storage within reach, including solid containers you can’t stand on.
  - **Example** — Put a rough field haft into the hollow log east of you without reopening the log menu.

- **50. Harvesting from the tool**
  - **Before** — A hatchet could tell you about local timber but still made you leave the pack to collect it.
  - **Fix** — The carried tool offers the same harvest as the wood itself, with the same costs and yield.
  - **Example** — Select the tree for timber and keep the hollow log intact as a cache.

- **51. Sundew danger and roots**
  - **Before** — A visible greatdew gave little warning about stepping on it. Once caught, movement could fail silently.
  - **Fix** — Preview the contact risk. A blocked step explains the remaining hold and what you can still do.
  - **Example** — While rooted, trying to walk doesn’t advance the timer. Wait or use a suitable item.

- **52. Reading a wet surface**
  - **Before** — Examine repeated the same ground condition under two headings, making extra information harder to find.
  - **Fix** — Show the surface once and keep distinct details about what you can do there.
  - **Example** — Compare the west peat bog’s water with the northwest mire without reading the same line twice.

- **53. Corrosion during a hold**
  - **Before** — A greatdew could coat you in acid, but the ordinary acid rinse was missing because the effect came from the plant.
  - **Fix** — Two clean water and one action can stop direct corrosion. The rinse leaves the hold and existing injuries alone.
  - **Example** — Use two of four water while caught. The acid stops hurting you, but you still have to get free.

- **54. Wild food yields**
  - **Before** — You could lose an entire bush or hive before learning what it might produce.
  - **Fix** — Harvest previews the possible yield and whether the source will disappear.
  - **Example** — A bush offers one to three berries. In the recorded walk it gave two and disappeared.

- **55. Liquid contact messages**
  - **Before** — Applying a coating could call you “the creature,” repeat the result or report it before the action succeeded.
  - **Fix** — The log identifies the recipient and reports the paid result once, with clearer breaks between turns.
  - **Example** — Use honeycomb on yourself. The log makes clear that you became sticky.

- **56. Finding shade in the Beating**
  - **Before** — Open sand and sheltered sand looked identical in the ground reader.
  - **Fix** — Check whether a particular square protects against midday glare before walking onto it.
  - **Example** — At the cistern, compare the sand next to the wall with exposed sand farther out.

- **57. Water left in a cistern**
  - **Before** — A fill preview told you what fit in the vessel, not how much the source held.
  - **Fix** — C and Examine show finite reserves, distinguish a blocked draw from an empty source and leave endless wells unnumbered.
  - **Example** — A cistern counts down from three to two to one to empty as you drink.

- **58. Reading terrain in the log**
  - **Before** — Long terrain descriptions could split across pages, and different pages claimed the same range.
  - **Fix** — F2 keeps related lines together and describes the range you’re actually reading.
  - **Example** — Reopen a long terrain entry at the Beating wall and read the description without hunting for its first line.

- **59. Relighting after dousing**
  - **Before** — A wet hearth let a neighboring flame relight its fuel but could hide usable ignition supplies.
  - **Fix** — Relight offers the eligible carried supplies as well as a nearby flame. Surface moisture remains separate.
  - **Example** — After dousing a spreading fire, relight the cooking coals with a striker instead of waiting for the surface to dry.

- **60. The abandoned ferry and frog oil**
  - **Before** — A slate suggested an unavailable ferry service and a healing use for oil. The Peat Works strainer failed with the proper inputs.
  - **Fix** — The slates describe the former crossing and give usable clues. The strainer accepts the two oil supplies.
  - **Example** — Bring two reedfrog oil gourds to Peat Works and strain them into lamp oil.

- **61. Stairs and connected ropes**
  - **Before** — You could mark an exit on the stairs but couldn’t take the stairs from that menu.
  - **Fix** — The underfoot menu offers travel. From beside the stairs it explains where to stand.
  - **Example** — Stand on the stairs, press C then period, and choose the direction of travel.

- **62. Clearing a plant barrier**
  - **Before** — An obstructing vine wall could hide behind the description of reeds. Breaking it could leave stone debris.
  - **Fix** — A carried hatchet offers a cut directly. Clearing the obstruction preserves the terrain underneath.
  - **Example** — Clear the vines on the way to a chest without burning the bank.

- **63. Lighting a tar surface**
  - **Before** — The same surface ignition cost fuel from the pack but could be free through C. Lighting the seep was easy to confuse with lighting its coating.
  - **Fix** — The surface action costs one fuel from either menu. The seep itself remains a separate target.
  - **Example** — Choose the coating for a short burn with smoke and embers, or choose the seep itself.

- **64. Rope anchors and landings**
  - **Before** — An old anchor with no destination looked like a crossing that just needed more cord.
  - **Fix** — Check for a matching landing before quoting materials. Working ropes lead to their own landing.
  - **Example** — An old pin tells you to use the stairs. A valid pair with one of two cords tells you to bring one more.

- **65. Measuring puddles**
  - **Before** — You needed a suitable vessel and the Fill menu to discover how much liquid was present.
  - **Fix** — C and Examine show the amount independently of steam, ice and other surface effects.
  - **Example** — On hot ash, steam can hang over a puddle that still contains one measure of water.

- **66. Hauling requirements**
  - **Before** — When Haul was missing, you couldn’t tell whether weight, grip or the object itself was the problem.
  - **Fix** — See the requirements and the real change in Speed for your current setup, including a cargo sled.
  - **Example** — A traveler with Strength 16 hauling a 110 lb coffer saw Speed drop from 100 to 56.

- **67. Dry brush as kindling**
  - **Before** — Breaking brush left bare ground. Burning it where it grew didn’t help an empty campfire elsewhere.
  - **Fix** — Gather a portable handful and feed it to a fire. An empty hearth explains the option.
  - **Example** — Carry a 1 lb handful back to camp for up to five fuel, then light the coals separately.

- **68. Fallen beams**
  - **Before** — A hatchet worked on a living tree but did nothing to an obvious piece of loose roof timber.
  - **Fix** — Salvage two timber or keep the beam intact for hauling.
  - **Example** — In the Grovelands, cut up the 60 lb beam instead of dragging it away.

- **69. Finds on compost rows**
  - **Before** — C called both a visible plant and a searchable find a pile. Their useful actions were buried in another menu.
  - **Fix** — The first menu offers the visible object’s action and keeps hidden occupants private.
  - **Example** — Harvest the mendleaf to the west or search the pockets to the east. A search can come up empty.

- **70. Carrying a loaded basket**
  - **Before** — You could store items in a loose woven basket but couldn’t pick it up.
  - **Fix** — Take the basket with its contents if the combined weight fits. Stored coins are credited once.
  - **Example** — Put two mendleaf sprigs beside the honeycomb and carry the entire basket away.

- **71. Fire and Choir standing**
  - **Before** — Lighting safe cooking coals and starting a spreading blaze could look equally harmless.
  - **Fix** — The spreading-fire choice warns of the standing cost before you commit.
  - **Example** — In the tested area, starting a blaze cost 40 standing. Lighting the coals left standing intact.

- **72. Starting coals from a carried supply**
  - **Before** — A carried ignition source could offer to set the campfire ablaze while the safer cooking option was elsewhere.
  - **Fix** — The selected supply now offers Light coals for a nearby fueled hearth.
  - **Example** — Select fire-moss in your pack and light the east hearth for cooking.

- **73. Campfires and field devices**
  - **Before** — You could put a hush strip under a fire or build a campfire on top of the strip.
  - **Fix** — Both placement paths keep the two objects on separate ground.
  - **Example** — Recover the strip before building on its square, or place the fire next to it.

- **74. Portable camp fittings**
  - **Before** — A settling tray could occupy the same square as a cold campfire and make the fire harder to reach.
  - **Fix** — Placement checks for existing fires and field devices, even while the fire is cold.
  - **Example** — Set the tray beside a steam vent on a free square and keep the hearth accessible.

- **75. What Break destroys**
  - **Before** — Break appeared beside harvesting actions without explaining whether you would get the same materials.
  - **Fix** — The hint warns about lost harvests and spilled contents before you commit.
  - **Example** — A tree offers three timber through Chop. Break won’t give you those three timber.

- **76. Shrine offerings**
  - **Before** — Donate concealed both the price and the benefit. Spending money and receiving the blessing could get out of step.
  - **Fix** — Show the price, shortfall and effect. Charge only when the new Stoneskin layer applies.
  - **Example** — A traveler with 2 drams sees they need 3 more for a 5-dram blessing that reduces damage by one per hit for 150 turns.

- **77. A stack of lit torches**
  - **Before** — The fire recognized a single lit torch but could omit two stacked torches.
  - **Fix** — A compatible stack provides one ignition choice without manual splitting.
  - **Example** — Carry a pair of lit torches to cold coals and select the torch entry once.

- **78. Reading inside open containers**
  - **Before** — A document was readable loose or in the pack, but in an open sack you had to take it first.
  - **Fix** — Read the selected document without moving it or making room in your pack.
  - **Example** — Consult the tally at the hedge and leave it in the sack.

- **79. Cooking choices**
  - **Before** — The old action could look identical for one perch and two. With several foods it didn’t show the useful quantities up front.
  - **Fix** — One stack gets a direct action with its count. Multiple foods share an expandable Cook action listing each quantity.
  - **Example** — Two perch show “cook [lake perch x2]”. Add another cookable food and you see “cook >>”.

- **80. Cooking at zero flame turns**
  - **Before** — A permanent cooking fire could show zero flame turns, making it look unusable.
  - **Fix** — The reader explicitly says when cooking heat remains despite the timer.
  - **Example** — At Sumphold, cook at the permanent fire without spending torch fuel on a needless relight.

- **81. Timber from a wrecked cart**
  - **Before** — A wooden wreck offered a strap and Break, but no timber action. The choice could cost you the leather.
  - **Fix** — Salvage two timber with a carried hatchet. A warning appears if a strap remains.
  - **Example** — Take the strap first, then dismantle the cart for the wood.

- **82. How long a rest takes**
  - **Before** — The labels didn’t say whether a short sleep or waiting for the next light change was quicker.
  - **Fix** — Both choices show their duration and identify the next period of daylight.
  - **Example** — At the drover’s camp, a short sleep was about an hour and Height was four hours away. Just before Height the order reversed.

## Newer on main, after the Mac build

- **83. Reaching a covered fire**
  - **Before** — A book or crop on the hearth square pushed fire actions into Everything here.
  - **Fix** — The underfoot menu includes a direct way to reach the installed fire while keeping pickup available.
  - **Example** — Leave the watering grimoire on the ground and still reach Rest at the fire.

- **84. Choosing a flask for heat-proofing**
  - **Before** — Ten eligible empty flasks could look identical, so it was easy to fill the one reserved for another job.
  - **Fix** — The selection uses personal labels and distinguishing numbers when a choice is needed.
  - **Example** — Press ember-fruit into a spare bottle and keep Garden water empty for the condenser.

- **85. Identifying bottles before pickup**
  - **Before** — Two bottles with the same fill level looked alike on the ground despite different contents and labels.
  - **Fix** — Pickup and Everything here show the liquid, fullness and personal mark.
  - **Example** — Distinguish a 1/12 water flask labeled Garden water from a 1/12 heat-proofing flask marked cyan.

- **86. Curing perch from the salt**
  - **Before** — The fish mentioned curing, but pale-salt offered no way to do it. Missing ingredients were unclear.
  - **Fix** — Start from either ingredient, choose the pair, and see what is missing.
  - **Example** — With pale-salt and one fresh lake perch, learn that you need one more. A fresh cutlass perch can complete the pair.

- **87. Seven trail notes**
  - **Before** — Seven separate sand notes crowded out other ground actions.
  - **Fix** — One expandable trail action keeps all seven messages available while leaving other choices visible.
  - **Example** — At a cave landing, open the note list or choose Scatter grit directly.

- **88. Light versus ignition**
  - **Before** — A packed torch could still be lit, leaving it unclear whether it illuminated the area or used fuel.
  - **Fix** — The reader separates light, fuel use and ignition, and gives an estimated remaining time.
  - **Example** — A lit torch in the pack can start a fire but won’t illuminate your camp from inside the bag.

- **89. Choosing a drinking vessel**
  - **Before** — A water source omitted levels for some carriers, and the result could call a shell a waterskin.
  - **Fix** — The choice, preview and result use the actual carrier’s name and level.
  - **Example** — Choose the 1/2 sunbladder shell for the last measure in a puddle and see it reach 2/2.

- **90. Casting between ponds**
  - **Before** — The pack offered two identical lake-perch actions when two ponds were in reach.
  - **Fix** — The cast net names the direction when you have a choice.
  - **Example** — Cast into Tine’s southern pond and leave the northern shoal for later.

- **91. Naming the light that changed**
  - **Before** — Lighting or putting out a wickrush candle could produce a message about a torch.
  - **Fix** — Actions and results use the selected light’s name and personal mark.
  - **Example** — With a torch in your pack, light the candle west of you. The message names the candle.

- **92. Reviewing cave soundings**
  - **Before** — Reading the survey log returned you to the pack, which covered the results.
  - **Fix** — The saved reports open over the pack without making another sound.
  - **Example** — Compare an eastern reading with a later southeast reading without striking the rod again.

- **93. A disturbed communal nest**
  - **Before** — The warning still suggested a fresh encounter after the group had already emerged.
  - **Fix** — The nest remembers the disturbance and explains whether another group can emerge without revealing nearby creatures.
  - **Example** — Return to the Ginmere hollow after all 16 pricklebrows emerged. The original group can still be active.

- **94. Gathering underfoot**
  - **Before** — Skim worked beside a deposit but vanished when you stepped onto its square.
  - **Fix** — Skim and Shave use the same visible reach checks beside you and underfoot.
  - **Example** — Press C then period to skim crust where you stand. The tested pool kept all 60 measures of mire.

- **95. Examining an obstacle**
  - **Before** — A visible stalagmite could say only “Type Object.”
  - **Fix** — When no useful description exists, Examine explains the visible obstruction.
  - **Example** — Read that a Ginmere stalagmite blocks movement on foot before choosing a detour.

- **96. Remembering an empty container**
  - **Before** — After taking the last item, you had no record of seeing the container empty.
  - **Fix** — C and Examine remember the last check. They reveal no later changes you haven’t witnessed.
  - **Example** — Take the last glacier salt from the basket. On return you see “Empty when you last checked.”

- **97. Hazards on the way to stairs**
  - **Before** — Automatic travel could enter a visible active nest despite a nearby safe bypass.
  - **Fix** — The approach accounts for visible hazards that can still affect this traveler while allowing harmless or spent triggers.
  - **Example** — At Ginmere, ask for the stairs. The traveler goes around the live nest and reaches the same landing.

- **98. Examining gas**
  - **Before** — Inspecting a cloud over mire could describe the ground instead. A general warning didn’t show whether the cloud was growing.
  - **Fix** — Examine identifies the gas, its current density and its contact risks separately from the surface.
  - **Example** — A density of 60 fell to 59 after waiting in one trial and rose to 117 in another. A lower number alone doesn’t mean safe.

- **99. Planting under camp gear**
  - **Before** — A cleared garden bed still offered planting while a camp still covered it.
  - **Fix** — New seeds and transplants check for occupying equipment and explain how to free the bed.
  - **Example** — Use the empty plot for a still between crops. Lift it when you’re ready to replant.

- **100. Feedback on a blocked step**
  - **Before** — Walking into visible rock could do nothing and say nothing.
  - **Fix** — A refused move names the visible blocker once without revealing hidden ways around it.
  - **Example** — Try to walk onto the Grovelands sinkhole rim twice. The log explains the obstruction once.

- **101. Choosing a transplant bed**
  - **Before** — Destination coordinates forced you to work out which bed was relative to you and which was relative to the crop.
  - **Fix** — The destination is named from the traveler’s position, and the same plant keeps its state.
  - **Example** — With a plant east of you, choose the southeast bed. The moved sumpsieve retained 38 moist growing rounds after Continue.

- **102. Choosing water or mire**
  - **Before** — An empty flask listed map coordinates for nearby liquids, forcing you to translate them into directions.
  - **Fix** — The pack and C identify the reachable edge and preview the amount that will remain.
  - **Example** — Choose four water west and leave 66, or take four bog mire northwest and leave 56. The other supply stays untouched.

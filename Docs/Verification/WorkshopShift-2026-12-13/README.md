# Overnight workshop and fishing playtest

The Mac playtest used a copy of the earlier Livelihood Night save in a separate save folder. Keys were queued into the running game's Input System. The screenshots are frames from the player. Test results and captures for this shift are under `~/coo-verification/runs/WorkshopShift20261213/`.

## A returning weaponsmith recognizes spark-root

The earlier save held the two-reagent catalogue. After Continue, Ostrel Mosswick and the workshop porter were in Cinderhold. Speaking to the same smith offered pickup of fire-moss, frost lichen or spark-root. The booking was unavailable with the player's empty load. This frame establishes the updated offer on an existing character. [Returning smith](01-returning-smith.png)

Two native regression cases failed on the original code. Both earlier catalogue formats now support booking spark-root, and the restored porter brings it to the smith. A separate test saves while the porter carries two frost lichen, restores the town and walks the restored porter to delivery. It checks both inventories, outstanding cargo, seller payment and a second attempt to collect. All 17 targeted workshop and loading-verge cases passed.

## A saved porter finds the smith at home

Started from the retained November 30 playtest schedule, which had one harvested fire-moss in the box at (66,12). That earlier setup placed the traveler near Brinna shortly before dawn. This run advanced time with ordinary wait and movement inputs. Brinna booked the porter. At tick 8550 the porter was carrying one fire-moss, with two drams held for the seller. I saved, quit the player, launched a fresh process and chose Continue.

Brinna left the workshop. At tick 8930 the box still reported the porter carrying the same lot, and the porter was visible on the road. I followed west to find Brinna at home at (19,19), with the porter beside her. Her payment action raised the player's purse from five to seven drams. Opening trade showed a new flame-quenched long sword on the special shelf, and space for three new pickup units. The player still held the other two fire-moss. [The box reports the delivery](02-porter-after-continue.png) · [Brinna's shelf after payment](03-paid-and-on-the-shelf.png)

## A catch survives moving a trap

In a copy of an earned Stump fishing save, the trap at (45,12) in Overworld.2.5.0 held a lake perch. I took it up with the fitting menu, lost 17 HP to a sky-sari, saved, and traveled overland. I set the same trap beside a different basin at (40,15) in Overworld.1.2.0. Examine showed one lake perch still inside. Both basins in this playtest produced lake perch. The screenshot also caught a bad tip about northern waters being safe. [The relocated catch](04-relocated-catch.png)

Three native cases cover moving to water with a different species. After a half day there, the trap held two fish from the first basin and one from the second. The save round-trip retained all three. Collection into the pack, a partly full pack, and a camp box retained the correct quantities of each species. A box with only one free slot refused the mixed catch. The new cases failed before the fix. All 55 fishing cases passed afterward.

## Speaking to a buyer at home

At (20,19) in the delivered Cinderhold save, I pressed C and west toward Brinna on her straw bed. Her pickup, chat and other services opened immediately. Choosing Everything here still let me select her bed. The two screenshots from this check are in the local run under `buyer-home/speak-at-home.png` and `buyer-home/access-the-bed.png`. Four input cases cover a chair, bed, loose goods sharing the cell, and a hidden speaker. The first two reproduced the original detour through the pile picker.

## Reading water before committing the trap

In Overworld.1.2.0 the traveler saw a shadow, moved south, and the sky-sari struck empty ground. The old save had the world-wide UrquActive story flag. Its northern basin still had sari. The trap now explains how to evade that dive. In a new Mac process I reopened this shore, pointed C toward the water and read “fish rings (lake perch).” This lets the traveler decide whether the water holds the catch they want. Thin water also names the fish. Empty, frozen, hidden and undersized pools give no species away. Reading creates no fish or stock ledger. [Identify a catch from the water](05-fish-rings.png)

The three new shore checks first failed. All 160 selected fishing, wildlife, merchant and interaction cases passed after the changes, including the ordinary quiet northern basin and a world-wide manifestation reaching it.

## A porter takes part of a stack

The retained November 30 Cinderhold save had three harvested fire-moss in the installed Workshop yard box. In a copy, I gave Brinna two units of starting stock. From the saved position I walked to her and booked one unit for two drams. Her quote showed six steps to pickup, twelve loaded, a four-dram fare paid by the buyer, and two fire-moss to stay in the box. After 22 ordinary waits, she confirmed receipt of one unit. I collected two drams (five to seven), walked back, opened the same box at (66,12) and saw fire-moss ×2. [Booking the partial load](06-one-unit-pickup.png). The delivered receipt and the open box are in the local run under `partial-play/delivered-one.png` and `partial-play/leftover-moss.png`.

Three native cases first failed on the old exact-stack rule. The new cases check booking, cancellation, the daily agreement, a completely full box, and saves both before and after the physical split. A fourth limits the porter's remaining carry capacity and changes the stack after the quote. The old command was refused and the fresh one carried exactly one. The first related regression selection passed 119/119; the follow-up selection passed 66/66, with overlap.

## A plank supplies Tine's kitchen for a day

I continued the November 30 field-stakes save beside the gapped weir. The character had a hatchet, two rough field hafts and two salvaged timber. The menu offered both repairs. I spent one timber on the temporary patch. It now lasts one game day (1,200 clock ticks). The four-timber town project still holds two days and the lasting repair still has no expiry. Active patches from older saves keep their saved expiry.

At tick 3920, Dovrin was sitting in the inn at (15,7). His shelf had one roasted lake perch for 12 drams. After the weir gapped again, at tick 4250 the same unsold fish remained on the shelf. The shop explained that the last lot had already been supplied and the weir needed fixing again. The shelf check used ordinary inputs on the Mac, including the repair and the waits. One of three delivery-boundary cases failed before the change. All 149 selected repair, trade and settlement cases passed afterward. [The inn's fish while the patch holds](07-tines-roast-perch.png)

The older save also exposed a separate issue. Dovrin's greeting lacked the request for fresh fish after the weir gapped. The meal on the shelf and the missing request are distinct observations.

## A fisher can sell a mixed catch at Tine

I reopened the same unmodified save beside Dovrin at tick 4250. This time he asked for fresh lake perch or cutlass perch before I opened his shop. Continue now restores a town's shortage buyers without refreshing their money or shelves. Dovrin still had the cooked fish from the earlier lot.

For the sale I used a separate copy with two fresh fish of each kind placed in the pack. I offered two cutlass perch and one lake perch in a single deal. Dovrin paid the quoted 15 drams, the purse went from 22 to 37, and one lake perch stayed with the traveler. Both species count against the same demand. Repairing the weir ends the premium for both. A frozen fish blade and an already roasted meal keep their ordinary trade value. [Dovrin receives the mixed catch](08-dovrin-buys-the-catch.png)

The returning-buyer and mixed-catch cases each failed before their respective fixes. All 71 cases in the combined settlement demand, barter and return check passed.

## A survey camp uses timber and rough field hafts in the same repair

I loaded the November 15 Drowned Ledger save in a private copy with four salvaged timber and three rough field hafts added to the pack. I walked from (39,11) to (69,6), beside Tovren Vask at (70,6). His greeting named both kinds. One sale paid 19 drams for the seven pieces. The crew used four timber and two hafts, and the spare haft appeared on the merchant's shelf. My purse rose from 30 to 49.

I saved, quit, reopened the Mac player and examined Tovren. The survey line was holding for about two more game days, and his ledger showed one delivery and one repair. The permanent oak repair remains a separate option. The new mixed-material test failed before the change. All 92 selected demand, barter and weir cases passed afterward. I also corrected the rack greeting, which had claimed Tovren did not trade in coin immediately before he paid me. [The survey line after Continue](09-survey-line-after-continue.png)

Dovrin was also labeled “afflicted” simply because he was sitting on a chair. The interaction menu, Look and Examine now share the same heading. A voluntary activity reads as an activity, poisoning still reads as an affliction, and a character doing both shows both under Status. I checked his chair-side interaction again at tick 4250. The targeted reproduction failed first and the subsequent 371-case combined check passed.

## The supplier chooses what the smith can actually use

In a private copy of the earlier trip I left the three harvested fire-moss in the box and added two sound frost lichen and one whose reagent had been altered. I also put three unusable lichen on Brinna's shelf. Altered chemistry was a test setup. The booking, physical walk, payment and stock rotation all happened in the playable Mac app.

Brinna offered a choice of the fire-moss or the two usable lichen. The porter carried those two lichen six steps to pickup and twelve steps back, with a four-dram fare to the buyer. I collected five drams. Her shelf then quoted one unit of room and said the next blade would use frost lichen. At tick 8600 I examined that frost-quenched long sword for sale at 57 drams. It listed a 40% chance to freeze on a damaging hit, subject to resistance. I examined the blade without buying it. [The resulting sword on Brinna's shelf](10-frost-sword-from-sound-lichen.png)

Usable and altered reagents now stay in separate stacks in either insertion order and when transferred between containers. The smith counts stock that can actually produce the promised effect. Initial tests reproduced both the intake and stacking errors. The related stack checks also exposed prepared food merging with an otherwise similar tonic, which the shared comparison now distinguishes.

## Town projects use what the traveler actually sold

A survey or weir project now sets aside units during the same transaction that pays for them. Previously it searched the buyer's entire pack after the sale. That could consume an older, protected length of timber while leaving the delivered timber on the shelf. Both the direct sale and the barter quantity picker reproduced the problem. The new cases cover a delivery spread over a nearly full stack and a new stack, a mixed sale, and a failed exchange that returns the goods and money. The project and barter selection passed 125/125. A combined workshop, transfer and project selection passed 270/270. The protected-stock case was verified in native tests. The earlier mixed sale to Tovren was observed in the standalone game.

## From a Stump trap to supper in Morrowfast

I collected one lake perch from the traveler's own mended trap and carried it back to the west bridge. The return cost one healing tonic and the traveler reached town with one hit point. At tick 8900 I booked a five-dram sale. The quote showed nine steps to pickup, twenty-eight steps carrying the fish, and a six-dram fare paid by Sella. At tick 9450 Sella received the fish and cooked it at the Second Bowl. By tick 9650 Edden Brack had taken the roasted lake perch. Collecting from Sella took the traveler from 15 to 20 drams. Her next order was available to inspect and requested more fish. [Collecting the payment](11-sella-pays-for-earned-catch.png)

The bridge, eligible camp boxes and the kitchen now accept fresh lake perch and fresh cutlass perch. Sella cooks the actual fish that arrived and a resident can take the corresponding dish. Existing orders and payments survive the expanded menu. An altered catch with an incompatible cooking result is refused before the porter can take it. The cutlass orders, stock, kitchen and save round-trip passed native checks. The actual delivery above used lake perch. The expanded selection passed 128/128 and the final reader and pickup selection passed 102/102; those selections overlap.

## Two fish from one basin, two uses

I started a private copy of the traveler beside a naturally generated Stump basin at (40,12) in Overworld.4.4.0 with their own mended trap, full health and one supplied frost lichen. The pack held no fish. I set the trap beside the pool, read that cutlass perch were due, left the area and came back a game day later. The trap yielded two cutlass perch. I brought both to Morrowfast and spent the frost lichen to freeze one. The resulting hand weapon showed 1d4 damage, +1 penetration and the Cutting and Cold attributes. [The blade made from the catch](12-earned-cutlass-fish-blade.png)

At the west bridge Mira booked the other fish for five drams. The quote gave seven steps to pickup and twenty-eight loaded, with a six-dram fare paid by Sella. I watched Sella cook the cutlass and Edden take the roasted cutlass. I collected the payment from Sella, going from 20 to 25 drams and keeping the blade. The original trap message only said “2 fish.” Catch receipts now name each species and the number that actually went into the pack or camp box. Partial takes report what remains. Five new expectations reproduced the old message. The combined fishing, quarry and regional-order suite passed 196/196.

## The same blade becomes supper

I took the blade to the Second Bowl stove where Sella had just cooked the other half of my catch. The stove could cook fish but offered no way to thaw mine. Town stoves that provide cooking heat now also thaw frozen fish and dry wet gear. On the same saved traveler I thawed the blade, cooked the resulting cutlass perch and ate it. Each step used the regular game controls. The stove change and its neighboring cooking and fishing checks passed 166/166. [The thaw action beside Sella’s stove](13-thaw-at-second-bowl.png)

## From a shallow ore cache to the pruning-post smith

A shallow cache at (40,13) in Overworld.6.5.1 generated with glow-quartz, salt-bearing sweepings and iron-bearing washings. For this private test I supplied a hand sieve and placed the traveler near the cave entrance with no ore. I took just the washings. One pass through the sieve put one choir-iron ore and one silver sand in the pack. I carried both out of the mine and south to Cinderhold, fought a sari-snake en route and found Brinna sitting at home. I read her request, accepted it and handed her the recovered ore. The traveler went from 20 to 44 drams, received one fire clay and kept the sand and sieve. Brinna took the ore into her trade stock. [The untouched contents of the cache](14-sorted-quarry-cache.png)

Fresh shallow caches can contain these washings. Existing caches retain their actual contents. Quarry and regional request checks passed 196/196. A later set of 318 checks passed 313, including the three new receipts for screening into a pack, beside a box and into a box. Five seasonal allotment checks failed in the larger run. Investigation continues separately.

## Why the seasonal allotment disappeared in a second world

The five failures came from containers being built with a previous world's item factory. I found two different objects with the same numeric identity in the new field. The allotment correctly declined to change that field; its rain frames and seasonal stems consequently never appeared. The world generator now creates containers, their rolled contents and fallback coins from the factory of the world being built. A two-world test failed before the fix. All 368 selected checks passed afterward, including the original five, foreign-world ownership refusals, the quarry and the processing receipts. This changes new generation. It does not rewrite existing saves.

## A porter follows the traveler's walk to a shop

I reopened the isolated Stump save with the two cutlass perch from my trap and brought them to Morrowfast. At (27,15) beside the west bridge loading point I opened the route journal, started recording, walked 29 steps around the north side of the market, marked (38,13) as required and finished beside the Second Bowl. I named the route “kitchen lane” using the ordinary naming screen. Directions for this test came from inspecting legal paths in a separate copy of the same town. I walked and marked the route myself in the Mac player.

I returned to the bridge. Sella offered ten drams either way. The ordinary quote was 9 steps to pickup and 28 loaded, with a 6-dram fare. My survey quoted 12 to pickup and 29 loaded, with a 7-dram fare. Sella paid the fare. I booked the survey, watched Mira lift the fish, saved while she carried them, quit and continued in a new process. She walked through my marked (38,13) square at tick 11910. At the kitchen I briefly blocked her lane; she waited with the fish and delivered once I stepped aside. Sella received two cutlass and I collected the ten drams once, going from 20 to 30. [Both quoted walks at the west bridge](15-choose-the-kitchen-lane.png)

The same route selection is available for one-off camp box pickups. A longer walk changes the buyer’s fare. The copy agreed at booking survives editing or deleting the player’s original. Native checks cover the required stop becoming blocked, a stale quote, actual payment and Continue with a split parcel in Mira’s pack. The final merchant, kitchen and recorded-freight selection passed 129/129. Daily schedules still book the ordinary walk.

## Two mornings on the same workshop walk

At Workshop yard I recorded a 14-step walk from (65,12) beside my camp box to (55,8) beside Brinna. I marked (63,11) as a required visit. At her counter I chose “schedule daily pickup … via yard lane” at a minimum of two drams per unit. The isolated starting save held three fire-moss in the box and Brinna already had two units of quenching stock. At tick 7440 I saved, quit and continued in a fresh process.

On day 8 Brinna reserved one fire-moss and two drams. The order named the agreed route and said two moss would stay in the box. The porter arrived beside her at (55,8) and I collected the two drams. On day 9 the agreement initially said “The workshop still has stock to use.” Opening trade allowed the shop to use one of its ingredients. The porter then delivered one more on the same agreement. I collected the two drams again (five to seven to nine). [Second delivery and next collection date](16-second-yard-delivery.png)

The 90 selected merchant pickup and recorded-route checks passed. They cover two independent walks under a single contract, deleting the journal entry, a changed receiving position, a blocked road, and the longer daily distance. The playtest also exposed the standing shop's dependence on a trade visit for fresh demand.

## The shop makes room for a third delivery on its own

I continued the day 9 save with one fire-moss left in the box and stayed beside Brinna without opening trade. The first day 10 check came shortly before the next sword was due. On the next check I saw Brinna finish a flame-quenched long sword and reserve two drams for the remaining moss. The same porter followed yard lane. While the porter was carrying it, I stopped the standing order. The last delivery still arrived and paid out, bringing the traveler's purse from nine drams to eleven. [Brinna finishes the sword and books the porter](17-smith-works-without-opening-trade.png)

A loaded weaponsmith with a standing collection now uses the same daily stock rules as a shop visit. Finishing a blade consumes one usable reagent. A currently open trade or a hostile encounter can defer the work. Multiple missed windows yield at most one blade on that check. Two tests reproduced the missing unattended production; 131 related tests passed after the change.

## The flooded mine has something worth recovering

I continued the quarry character in Cinderhold with 44 drams, a hand sieve and one measure of fire clay. The pump needed two measures for a temporary patch. I walked to the released salvage crate at (65,7), took its dry clay spoil, and left its iron spike. I sieved the spoil for two measures of clay and left the coarse grit on the ground. Back at the pump the wash basket was still underwater. I used two measures on the sheared collar. The water dropped below the landing and the basket became reachable. [The repaired pump and the newly reachable wash basket](18-pump-lowers-the-water.png)

I took the sack, saved, quit and chose Continue in a fresh Mac process. The basket still read empty. I screened the sack with the same hand sieve and packed one choir-iron ore and one silver sand. The traveler's purse still held 44 drams. The original pump and quarry remained where they were. The release also gives the basket its own collection message, including where the sack lands when the pack is full.

Five native cases initially failed. A further check caught the harvest system dropping the contents of a mixed-material packet. The corrected packet travels through ordinary harvesting, stacking and sieving. Related selections passed 251/251 and 179/179, with overlap. The final receipt selection passed 47/47. Native checks also cover a lasting repair, sealing the seep, allowing the crew to bail, the exact expiry of a temporary patch, full packs and an already-generated older pump. The temporary patch was the route played here.

## Nell can cross the town boundary ahead of the traveler

I opened the retained western allotment save from November 29. Nell was already carrying one of two earned hearthbulbs for Pell. At the edge of the field I told her to go ahead and stepped west. Nell took the other lane into Morrowfast with the bulb. My character stayed on the farm with 50 drams. I saved at (77,22), quit, and chose Continue in a new Mac process. When I eventually crossed, Nell was already on the town side. A mosshulk hit the traveler on the return walk, taking health from 40 to 7. [Nell crosses while the traveler stays in the field](19-nell-leaves-the-field.png)

I reached the counter at (21,15) and watched Nell finish her walk. Pell paid eight drams once, bringing me to 58. I sent Nell on to the Dry Hem with the same bulb. She picked it up, I opened the door, and she roasted it after I stepped away from her usual place beside the stove. I took the serving and ate it. It restored three health and granted 20 cold resistance for 100 player turns. The difficulty she had when I stood beside the stove is the next kitchen case.

Two new native cases failed before the change. The field and route selection passed 14/14. The wider regression passed 212 cases with one explicit test skipped. It covers an obstructed landing, changing the instruction back to an escort, saving with the traveler and loaded porter in different zones, and avoiding a second active copy of Nell. At this checkpoint the town leg waits for town to become active.

## A cook can use another side of the stove

On the first kitchen run I held (33,11) beside the stove and Nell waited even after I opened the guesthouse door. Stepping one square west allowed her to cook. I replayed the delivery from an earlier earned sale after changing the choice of working space. This time I stayed at (33,11). Nell walked to the west side at (32,10), roasted the one paid bulb and left the serving for me. [Collecting the meal while still standing south of the stove](20-another-side-of-the-stove.png)

Cooking checks for a reachable, safe square directly beside the stove inside the same room. Closing the door or obstructing every working side still holds the delivery. The new case failed on the fixed-position implementation. The final cooking, settlement and courier selection passed 89/89.

## Working the field while Nell gets a head start

After Nell crossed, I walked to a dry knotflax bundle, harvested two cord, saved, quit and chose Continue. A mosshulk killed the traveler on the direct way back. I loaded the field save and took the overland route into Morrowfast. I entered the town square with 50 drams. Nell finished the delivery within ten more walking turns and I found her at the produce counter. In this run the money reached my purse before I reached Pell. That exposed the need for him to hold an absent seller’s payment.

The head start uses elapsed game ticks and the porter’s movement cost once on town entry. Tests observed two to three steps after twenty ticks, arrival beside the counter after a long absence, and no progress at an obstructed entrance. Nell still had the exact bulb in all three cases until an ordinary turn could complete the handoff. The field selection passed 47/47. The wider selection passed 122 with one skipped.

## The field porter can finish before the seller and leave the money at the counter

I continued the farm save holding the two knotflax cord and 50 drams. I let 35 turns pass on the world map, entered Morrowfast from the square and walked west. My purse still held 50 when I reached the counter. Nell was already there with the delivery complete. I saved beside it, quit, and started the Mac player again. Continue showed “collect 8 drams for your hearthbulb.” I collected once and had 58. I reopened the counter and the collection row was gone. [The eight drams held for the seller after Continue](21-pell-keeps-your-payment.png)

Before the fix the distant seller received money immediately, and a full purse prevented Nell from handing over a real bulb. Both cases failed natively. The corrected counter can hold the already-funded payment for the seller in either circumstance, even if the crop moves on to the kitchen. A seller beside the delivery with room in their purse is paid immediately. The field run passed 11/11, and the broader courier, cooking and settlement selection passed 126/126.

## Returning miners can add a new batch to their old salt

I went back to the first natural ore cache and took the salt-bearing sweepings I had left behind. The sieve offered the expected recipe, but my older pale-salt stack prevented the action from finishing. I kept this exact save. After the fix, I chose Continue and used the same packet and hand sieve. The packet supplied one pale-salt and two silver sand. The existing salt increased to two and the sand to four. I still had 44 drams. [The successful sieve receipt beneath the original refusal](22-recovered-quarry-sweepings.png)

The saved pale-salt predated the tag used by regional salt traders. Loading restores that property to pale-salt. The stack keeps its identity and quantity. The native reproduction failed before the change; the final mining, material and market selection passed 167/167.

## Cinderhold quarry leftovers can fund Wellmeet's scales

I surfaced from the mine with four silver sand, one coarse grit, two pale-salt and 44 drams. I traveled overland to Wellmeet and found Elveth Waterkept in the quartermaster's hall. She offered one salt for four measures of ballast while the town's weighing pan was cracked. I chose three sand and the grit and took one pale-salt. The goods on either side were worth 23. Elveth started with thirteen pale-salt on the shelf. [The mixed barter offer](23-quarry-ballast-for-salt.png)

The crew tied two ballast bags across the counterweight. The scales worked again. The iron helmet on Elveth's shelf dropped from 72 to 70 and her remaining twelve pale-salt were 22 each. I had one silver sand, three pale-salt and 44 drams. I dismissed the crew announcement, saved, quit, and chose Continue in another Mac process. The quantities and repaired prices persisted. [The crew hangs the salt pan level](24-wellmeet-crew-trues-the-scales.png)

On the first playtest a full delivery was worth six and the cheapest thing on the shelf cost 23. I added a way for the finite demand to quote against an actual good the buyer stocks. A short delivery earns its share and any surplus fetches the normal rate. The crew's temporary repair lasts 1,800 game ticks. The direct two-unit patch and lasting repair remain alternatives. Play covered the complete barter. Native tests covered a short delivery, mixed stacks, empty shelves, the direct repair and a trader with no cash. The final combined market and mining selection passed 167/167.

## A shade awning can turn a sky-sari's dive

A sky-sari followed the quarry traveler into Wellmeet's roofed hall. The bird could mark an indoor target and dive through the roof. Roofed cells and the footprint of an intact, standing shade awning now block that aerial attack. An ordinary ground attack can still reach a sheltered traveler or NPC.

I used a private controlled start on open Beating sand with a hostile sky-sari six cells away and a shade awning in my pack. At (5,7) the bird cast its shadow over me. I pitched the awning at (4,7), stayed still, saved, quit and chose Continue. On the next wait the bird broke off at the canopy. I still had 32 HP. Repeating from the initial save and waiting in the open instead produced a critical hit for 32 and killed the traveler. [The sky-sari breaks off its dive after Continue](25-awning-turns-a-dive.png)

Four native cases reproduced marking a target through a roof, launching from cover, landing through a roof, and striking through a newly raised canopy. The final sky-sari, shelter and cue selection passed 144/144. The comparison above used real turns and the ordinary set-down action. The starting position, awning and hostile bird were supplied for the comparison.

## Mixed offers show what each marked item contributes

The first Wellmeet deal showed a unit value of five beside both materials while the offer itself totaled 23. F1 also understated the grit by one. The ledger now shows the value of the marked quantity on each line. For unmarked goods it previews one unit at the remaining rate. F1 uses the same offer and its order of addition.

I loaded the saved traveler back at Elveth's counter, marked three sand and one grit, and requested one pale-salt. The two selling lines showed 17 and 6. The payout and salt both showed 23. I selected the grit and its detail strip also showed six. The native reader initially quoted five for that line; the corrected trade, camp and mining selection passed 149/149. [The marked lines add up to the offer](26-mixed-barter-line-values.png)

## A sieve can stay at a quarry camp

I set an empty camp box on open ground. Opening it selected the first item I could store. I deposited the hand sieve and the salt-bearing packet recovered from the ore cache, closed the box and pressed C toward it. Selecting the screening row showed both yields and the discarded weight before I spent the packet. One action put one pale-salt and two silver sand in my pack. After saving, quitting and choosing Continue, the sieve was still in the box. This comparison supplied the camp box and starting position. The packet came from the earlier mine playtest. [The camp work preview](27-quarry-work-at-camp.png)

The menu initially clipped its output estimate. The revised row fits on one line and puts the quantities in its selection details. The storage and worksite selection passed 131/131, including withdrawal, locking, porter reservations and rejection of a packet in another container.

## A Stump catch can become a road supper

I took the two cutlass perch caught earlier and one pale-salt to the Recipes tab. Reading the recipe book revealed the salt cure. The recipe showed both fish and the salt in green, identified the fish it would spend, and made one 1 lb meal without a fire. The tab stayed open. The pack action produced the same item. In a separate run I saved the finished supper, quit, chose Continue and waited for the snakes to injure the traveler. Eating it raised HP from 27 to 39 before the following snake bite and bleeding. The fish, salt and finished meal were each spent once. The frost lichen stayed in my pack. [Ingredients, effect and weight at the point of choice](28-two-perch-road-supper.png)

The two fresh species can be mixed. Selecting a lake perch prefers another lake perch so a cutlass catch can be kept for a blade. Seven native cases began red. The final crafting, requirements, companion food, freight and icon selection passed 198/198. The art check found that cutlass and frozen perch shared a ground frame. The fresh cutlass, frozen blade, two roasts and wrapped ration now each have their own ground and inventory frames.

## Send the workshop ahead

I took up the box with the hand sieve and quarry sweepings still inside and carried it to Ossik Pennel at Cinderhold. He listed both contents and quoted 7 drams for 21 lb, due at the Last Counter in three days. I accepted, saved and left with 37 of my original 44 drams. The world map reported one parcel. After three days of travel and ordinary wait turns, Veldra Drav handed over the sealed box at (13,21). Collecting cost nothing. [Ossik’s quote and manifest](29-concord-packed-workshop.png)

I saved, quit and chose Continue, then traveled one map cell west into the Beating. I set the box down on sand beside the road at (45,16). The sieve and its packet were still together. Screening produced one pale-salt and two silver sand without taking the sieve out. [Using the delivered contents at a new camp](30-work-at-the-far-post.png)

The cart now accepts a loaded camp box or base chest under the same custody, contents and capacity checks as a field satchel. The original native comparison passed for the satchel and failed for both larger containers. The updated freight and food selection passed 78/78. Coverage includes substituting an identically weighted piece after a quote, whole-load capacity at collection and collecting twice. The game still offers ordinary trade for empty containers.

## Aid a porter on the road

I started this controlled Cinderhold run with one salt-cured perch and a wounded workshop porter. Brinna booked three fire-moss from the Workshop yard. I caught her porter on the return at (64,10), carrying her goods, and fed him the fish through the ordinary interaction menu. His health rose from 9/28 to 21/28. After saving, quitting and choosing Continue he still had 21/28. He finished delivery while I was away from the counter. Brinna confirmed receipt and handed over 7 drams, taking the purse from 5 to 12. The wound and meal were arranged for this run. The booking, travel, food consumption, delivery and payment all went through the game. [Meeting the injured porter](31-feed-a-working-porter.png)

Both a local porter hired by the player and a buyer's porter on the player's active order can take appropriate first aid or food. A delivery reservation protects a meal promised to somebody else. An old health ceiling of 999 made healthy porters appear injured. Existing saves now restore their correct ceiling while preserving actual injuries and earned increases. Six native health comparisons originally failed. The health and save selection passed 251/251, the initial two porter types and care checks passed 171/171, and the final overlapping order, care, and recipe selection passed 124/124.

## Pitch shelter for somebody else

From the same controlled Beating save, a sky-sari had marked a workshop porter standing one cell east of me. The porter had 28 HP. On the first run I pitched my awning one cell west. The porter took a diagonal step under the cloth on his own turn. I saved and quit while the bird was still overhead. After Continue the bird landed on empty sand, and examining the porter showed 28/28. In the open comparison I waited three turns. The porter stayed at (6,7) and the sky-sari killed him in one 28-damage dive. [The sheltered porter after the dive](32-porter-under-the-awning.png)

This is a one-step response to an actual shadow over the creature itself. Free adjacent roof or awning cover must be reachable by ordinary movement. A creature respects a stay order, immobilization and an occupied or hazardous refuge. The ordinary goal resumes afterward. Two RED worker cases first stayed in place. The final shelter, creature and delivery selection passed 181/181. The traveler, bird, portable awning and marked worker were arranged for the comparison. The traveler pitched the awning and both actors took ordinary game turns.

## A borrowed sieve can pay for a real repair

Cinderhold and Tally quartermasters now lend one ordinary working hand sieve and one scraper. The counter quotes the ink deposit and refund before the loan. The tools stay off the sale shelf while reserved for lending. A rented tool keeps its normal capabilities. The traveler can bring it back for the agreed refund or pay the desk's purchase price to keep it. Opening the conversation again never replaces an outstanding tool. Each counter can give directions to local material, including a way to gather without a sieve.

I visited Silven Rosset with 50 ink and 12 drams, on the existing Cinderhold save after Brinna paid her porter order. He offered the sieve for 8 ink with 4 back. I rented it, saved, quit and continued. The local crate was empty on this older save, so I walked four map cells west to the allotments. I gathered dry spoil beside the wells, used the borrowed sieve, and packed two fire clay and a coarse grit. Both clay measures went into the leaking well. Its action changed from patching the lining to drawing water. I filled my flask and brought the tool back. The desk offered 4 ink back or the option to buy it for 29 drams. I returned it, sat at 46 ink and the original 12 drams, and saw the sieve on the rack again. [Silven's actual offers](33-borrow-field-tools.png)

Both town counters failed the initial work-tool comparison. The final rental, town, screening and scraper selection passed 311/311, including a regular retail copy of the same tool alongside the loan, the empty rack while it was out, and the two towns' different directions. The allotment route and the working sieve were played in Cinderhold. The Tally scraper and the optional directions were verified by native cases.

## What a buyer actually paid

The traveler now keeps the twelve most recent purchases, sales, barter deals and delivery payments they personally collected. Press R or click Receipts at a counter. Away from a shop, use F4 → Trade receipts, or Character → Route journal with a controller. The entry retains the day, person, place and terms of the exchange. Looking at stock, a refused offer and a distant porter delivering goods write no receipt. Older saves start collecting receipts with their next trade.

At Cinderhold I sold the grit left from the well repair to Silven Drav for 1 dram. I paid him 3 drams for a measure of fire clay. I saved, quit and checked the same two entries from the world map after Continue. Going through Gantry to Sill, I bought a knotflax seed from Dovrin for 10 and sold him that clay for 1. The two prices remained legible together. The trip cost me 2 drams on the clay alone. [Both settlements in the traveler's journal](34-two-towns-one-lot.png)

The initial native tests failed on a cash purchase and a buyer's combined delivery payment. The final selection passed 104/104, including partial sales, barter without invented cash, declined deals, cumulative payment collected once, twelve-entry retention and reading old receipts after a trader's name and funds change. The receipt reader was played from the keyboard at the counter and on the map. Controller selection uses the existing route-journal entry.

## Leave supper for a working porter

At my Cinderhold camp box I stored one salt-cured perch and two pieces of dried meat beside the three fire-moss for Brinna. Through the box menu I set aside the fish for her workshop porter and saved and quit. After Continue I could still withdraw the offer. I booked the delivery and followed him. He picked up the three fire-moss, took a turn to eat the fish, and recovered 9 HP. The box held both pieces of dried meat. It also recorded who ate there and on which day. I saved and quit again, read the same note after Continue, and met Brinna. She received the moss and paid 7 drams. The route journal recorded my collection at her counter. [The box, the dated note and the witnessed meal](35-porter-takes-his-own-supper.png)

For this comparison the porter began wounded at 9/28 and the traveler began with the fish. Storage, permission, booking, eating, delivery, collection and the two reloads were played through the ordinary game. Permission is specific to one serving, worker and box placement. A healthy worker walks past. A worker on another person's job has no permission. A meal in a booked parcel stays with the parcel. The initial command checks caught the missing offer. The first playable build also revealed that assigning permission needed to declare its time cost for the interaction menu.

The menu, delivery and transaction selection passed 177/177. A separate selection passed 123/123, including a direct comparison with a porter hired by the player. That worker ate one serving from a two-piece stack and delivered the untouched clay parcel. The tests overlap.

## From two lengths of cord to supper at the Second Bowl

I arrived at a knotflax patch with no cord, fish or trap. I harvested two lengths, wove a cast net, and walked north into the Stump. From the bank, the rings showed where I could land a lake perch immediately. After the cast the fish went deep. I saved, quit and used Continue. The same water still refused a second cast. Fifteen steps east, a different pool yielded a second perch. [Choosing the first cast](36-cast-at-a-rising-shoal.png)

At Morrowfast, Sella bought the two perch for 4 drams. I stayed to see where they went. Sella cooked perch at her outside stove and Edden Brack collected a roasted perch from the counter. The trip began on a private midgame save. I gathered the cord, made the tool, caught the fish, traveled, sold them, and waited for supper using ordinary controls. [Sella cooks the catch and Edden collects supper](37-the-fisher-feeds-morrowfast.png)

Cast nets and set traps draw from the same finite pond. A cast makes the fish dive for one game day. A trap can reach them during that period. The initial recipe and tool tests failed before implementation, and the first playable recipe pass exposed a missing output check. The fishing and crafting selection passed 69/69. After matching the map rings to the deep-water state, the trap and cast comparison passed 57/57, including fishing just before and at a full day. These selections overlap.

## The fishing village has a fishable lake

Tine is described as a fishing village. Its weir and inn already worked, but its lake used ordinary puddle entities and refused the same net and traps that worked in the Stump. I brought my woven net from Morrowfast, walked down to the water between the duckboards and landed one ordinary lake perch. After saving, quitting and choosing Continue, the catch was in my pack and the lake still said the shoal was deep. The water at this shore now reads “lake water.” [The same shore after Continue](38-tine-lake-after-continue.png)

Existing saves use the lake's original footprint and the surviving water at each cell. Well-apron puddles, water poured on the ground, and a missing water cell supply no extra fish. Casts and traps draw from one connected lake. A village returning early after settlement changes keeps its stock while fish are still scarce or too deep to net. Once a wild pond has recovered, the stock alone no longer keeps its zone in memory. The existing communal weir still supplies the inn on its own repair terms.

The first test failed on the Eastern Cove shore. The final 174 native cases passed across fishing, the three village lake shapes, returning to a worked pond and rendering the water. The Northern Inlet was played on the Mac.

## A borrowed net at Tine

Ostrel Wethand lent me one cast net for 3 ink and quoted 1 ink back. His directions pointed me to the duckboards, explained the rings, and mentioned that the inn buys fresh fish when its weir has a gap. I left my own net on the floor to ensure I really worked with his. I carried the borrowed net to the other side of the same lake. The shoal stayed deep until a full day had passed. When the rings returned, his net landed one fish. After saving, I returned the net, recovered 1 ink and picked up my original. [The quartermaster's terms](39-tine-net-rental.png)

I carried both Tine catches to Kesset Driftbent's inn. With the weir gapped, she paid 10 drams for the pair, compared with 4 for the pair I previously sold to Sella in Morrowfast. I kept the ink cost of borrowing separate from my earnings in drams. [Both sales in the same traveler's journal](40-two-inns-perch-prices.png)

The native comparison initially failed on Tine's missing fishing rack. The final selection passed 110/110, including a private tool kept alongside a rental, a retail copy sold separately, out-of-stock handling, return and the other two towns' work-tool racks.

## Inventory pictures that match the gear

The full regression found eight portable items and storage fixtures that showed the fallback icon. The inventory now has dedicated pictures for the braced pump intake, camp guard frame, clay flask, tonic flask, writing ink vial, wooden hoe, God Recipe Book and well steward's sale box. A cast net has its own knotted mesh silhouette. The same net can be seen on the borrower's pack and trade rows in the Mac player.

I compared the icon pixels by item name before and after generation. All 405 previously indexed entries other than the cast net kept their pictures and frame numbers. A second generator run reproduced the same atlas and index. Five of the eleven initial icon checks failed. All 39 cases in the final icon, tool and world-art selection passed.

## Ask Sella before deciding where to sell

I brought one lake perch from Tine to Sella at the Second Bowl. The previous delivery had run out while I was away. I saw Vennit take a roast from her counter. When I asked what she would pay, Sella quoted 2 drams for my perch at the counter and a maximum of 5 for a pickup from the west bridge. I took the immediate 2 drams. The pickup is an alternative for that same fish. Its booking screen calculates the walk and confirms the exact terms. [Sella's quote with the fish still in my pack](41-sella-counter-and-pickup.png)

The reply reads the fish in the traveler's pack, the kitchen's actual needs, the buyer's purse and the porter's current run. A waiting payment is mentioned when applicable. The new native check first failed because the question was missing. The final 44 kitchen cases passed, with poor-purse and affordable-fare cases rechecked in the wider 143-case selection.

## Compare two actual prices before selling

I walked the next Tine perch to Kesset. The trade screen showed her current 5-dram offer beside my last sale of one perch for 2 drams to Sella in Morrowfast. I chose the 5 drams. Old written receipts still read as before. Known prices start with the next completed sale or purchase, record the quantity actually traded and stay with the traveler. Separate purchase and sale entries prevent a retail price from being mistaken for what a buyer pays. Barter baskets have a receipt of their own and supply no cash price for an individual ingredient. [Compare the offer while the fish is still yours](42-prices-before-selling.png)

At the same inn the three fish on the shelf cost 34 drams. I chose two in the ordinary purchase window, paid 23 and left the third for sale. After quitting the Mac player and choosing Continue, the traveler had 48 drams and two fish. Kesset had one left for 12. Selecting her fish recalled my purchase of two for 23. Selecting mine recalled my sale of one for 5. The quantity picker starts at one and also accepts typed quantities, arrows, the pointer and All. Goods that cannot be divided retain their whole-item purchase.

The initial personal-price case failed on an absent observation. The initial two quantity cases could only buy the whole stack. The final counter, barter and reader selection passed 61/61. A further 159/159 covered equipment, torches, kitchen prices and repeated sales. Buying and selling are checked separately across a save round-trip. A seller changing the size of the lot before confirmation cancels the exchange.

## Light for the copyists and the traveler

The Sill provisioner, Yevven Reedfall, sold me one torch for 7 drams and three bottles of lamp oil for 41. That spent the 48 drams left from the earlier fish trades. I walked back to Quillhold with the purchases in my pack. The scribe took exactly the three bottles. On the next ordinary turn the copy-room objective completed. I reported the work and received 50 XP and 3 blots of ink. The goods and money in this leg all came from the running game.

I extinguished the still-full torch directly from my pack. At the east copying desk I equipped it and chose “light torch from the desk lamp.” My next turn used some of the torch’s own fuel. After saving, quitting and choosing Continue in a new Mac process, the equipped torch was lit with 49.7 of 50 fuel and about 166 turns left. The same equipment preview that previously showed only weight now fits the remaining flame and fuel. [The working copy-room wick](43-light-from-the-copying-desk.png) · [The torch after Continue](44-the-travelers-torch.png)

Dark desks offer no flame. Extinguishing the room before using an old offer cancels it. The native checks also cover a loose torch, the Slip drain lamp, and the other desk in the hall. The Slip comparison was automated. The Quillhold trade, conversation, equipment, lighting and Continue used ordinary player actions.

## The promised reward and the oil already in your pack

The conversation and the active quest journal now show the payment offered for a town job. The copy-room journal showed 3 blots of ink and 50 XP before I handed anything over. Other town jobs use the same reader for coins, named items and experience. The reporting choice now says “Collect reward.” [The active job and its payment](45-copy-room-payment-in-journal.png)

On a separate branch of the same earned save, I supplied the traveler with a clay flask containing two measures of oil, a tonic flask containing one and a separate flask holding four water. The scribe’s offer named both oil flasks and the amount from each. I agreed, walked one step, saw the objective complete, saved, quit and chose Continue in a new Mac process. Both oil vessels stayed in the pack. The pour menu offered exactly four water from the remaining vessel. The same handover is available for the Slip lamps. The 165-case automated selection passed, including a second vessel whose contents change after the quote. The earlier trip from Sill used bottles bought in play. [The exact offer from the scribe](46-two-flasks-one-copy-room.png)

## Supper over a player-built campfire

I built a free campfire through the ordinary cell menu, fed it one of the supplied timbers and used my torch to light it. On the next look it had 9.5 fuel and about 19 turns of flame. I cooked the two lake perch from the earlier trade. The menu then showed 9 fuel and about 18 turns. Save, Quit and Continue preserved both numbers and both roasts. Eighteen ordinary wait turns used the last fuel. The same reader showed zero fuel and zero turns. Before this fix a field campfire could report a flame without spending fuel or switching on its light. A native comparison loads an older lit fire and checks light and fuel through its last turn. The combined camp, map and content selection had 403 passes and six inconclusive terrain allocation checks. [The coals after cooking the fish](47-two-perch-over-a-built-campfire.png)

## Sumphold's two spare boards can become a garden

Adding the wooden hoe recipe to salvaged timber had silently removed the boatyard's public freight. The yard accepted a board only if shaping a haft was its entire recipe list, its price was exactly three, and its parts matched an old count. It now asks whether the two ordinary boards can fit in the public crate using the same rules as other deposits. Quest goods, loaded containers, oversized loads and unusable stacks stay ineligible. A previously visited or looted crate keeps its saved contents.

I resumed the Quillhold traveler independently of the campfire setup, with zero drams and no timber. I walked to Sumphold and inspected both yards. The west crate was empty. At the east boat frame, I took one board and opened the crate to see the second still inside. I took that board too and made a wooden hoe. After Save, Quit and Continue the hoe was in my pack and the crate was empty. One world-map cell west, the packed road offered no tilling. I stepped onto grass, tilled a bed with the new hoe and planted my hearthbulb seed. [Taking a single board](48-one-board-left-in-sumphold.png) · [The planted bed](49-a-bed-from-the-yard-timber.png)

The initial native comparison failed to find any public cargo. All 100 cases in the final boatyard, hauling and storage selection passed, including both seed layouts, dragging a loaded crate, optional destruction, unchanged older saves and keeping a new label capability on the timber.

# Finch on the road

**Blind merchant playthrough · 26–27 December 2026 UTC · `claude/systemic-depth`**

The game supported a wandering supplier with four camps. The clearest evidence came from going back. A camp provisioned a kitchen twice, two residents ate fish from the first delivery, and a shipment to a smith changed which weapon Finch could buy and use in a fight. Finch used three of the sites again after a trip away. The fourth became a place to leave something for a stranger.

We supplied the ambition. This run can show how someone already interested in trade might find and combine systems. It cannot establish whether the game would have suggested that ambition. The game provided a full recipe reference and optional lessons. What stands out is how Finch combined them with local observations. The biggest gap was roadside hospitality. A host had very little evidence of where a guest might pass or why no one came.

| Question | Evidence |
| --- | --- |
| Did the player maintain multiple bases? | Three walled shelters and an open fishery in four different surface areas. One bedroll remained at each site at the end. Two empty delivery boxes elsewhere. |
| Did towns actually use anything? | Yes. A smith consumed one unit of delivered fire moss on restock. Two residents ate the two roasts sold to a kitchen. A second delivery replenished it. |
| Was this a repeatable trade business? | 43 shop deals in 11 areas, two completed porter collections, a steward sale and a produce sale. Across those transactions Finch spent **55 drams more than came in**. The totals include loot sales and purchases of gear and building materials. |
| Did hospitality work? | Finch advertised services. No guest receipt in the run. On a copy I moved the box and injured a passing porter. The traveler ate, healed and left a receipt. |
| What did one player accomplish? | Day 8, level 6, 45/45 HP, missing a hand, 438 drams. No death or reload. Fifteen closed commitments, one refusal, four completed lessons and no open commitments. |

**Where to start** · [Eleven boxes](#eleven-boxes-four-uses) · [Cinderhold](#did-the-smith-actually-use-finchs-delivery) · [The fish route](#a-camp-that-supplied-the-second-bowl-twice) · [Hospitality](#why-were-there-no-guests) · [Accounting](#what-paid-for-the-journey) · [Resale](#did-finch-actually-resell-goods) · [Salt](#was-it-worth-carrying-salt) · [Changes](#what-changed-after-the-build) · [Next test](#what-to-test-next)

## What counted as evidence

One fresh agent was asked to become a nomadic merchant, supply towns with resources and keep multiple shelters. Finch chose the starting character, what counted as success and how to get there. It received no outside merchant tips, quest list, addresses, building instructions, other players’ notes, privileged state, restarts for better results or feedback from the investigation. I left the proposed quest aside. This was a direct game playthrough, separate from the closed player-simulator experiments and from [the three open starts](Blind-Play-2026-12-26.md).

The Mac player was built with Unity 6000.3.4f1 at [d0f40ff32](https://github.com/stevenrichter16/caves_of_ooo/commit/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9) plus an isolated recorder. Seed 685662119. The player received ordinary 1280 × 800 game views, could revisit them and keep a notebook. The recorder let the investigator check before/after results separately. I kept that build fixed for the entire journey. Evidence numbers refer to the private input and view sequence. A decision could send one to eight keys together, with only the last image returned. A value in the record need not have been visible or noticed. The ability to reread prior screens and a large notebook favor recall. Long input sequences make sudden danger harder to react to. This measures possible play under these conditions. One motivated agent cannot estimate human discovery rates.

I checked 28,118 tracked game, package and settings files against that revision before the instrumented build. Finch chose Bombardier, citing the starting Ego of 22. The first to last request took 4 h 12 min 13 s. There were 2,486 groups of inputs, 11,620 key actions and 4,654 inputs that advanced the world clock. The initial view, the key groups and 13 extra looks produced 2,500 distinct frame numbers. The 22 requests to revisit frames are excluded. Finch made 29 notebook entries. The audit checked sequence continuity, the submitted keys, key down and up, stable reads, every returned image against its recorded hash, the last save and a clean exit. None of those checks establishes what the agent perceived.

### What the game taught

**What blind meant here.** The game itself offered substantial help. Finch [received the normal starter book](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Docs/CRAFTING-FROM-THE-PACK.md#L5-L24) and [read it](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Items/RecipeBookPart.cs#L128-L143) at 123, before accepting the workbench lesson. That listed all ordinary recipes, including ones with missing ingredients. At 129 a grimoire taught Conjure Rain. At 175 the notebook already contained the requirements for a camp box, door, roll and wall. Recipe discovery by trial was never necessary. Identifying a second method, sourcing the goods and repurposing a craft in another town still took player choices.

Early on, the journal pointed northwest to a trader three tiles away (94). Finch accepted *Your first exchange* (95–114), *From book to workbench* (188–2149), *Your first planting* (2155–2241) and *A place to rest* (2624–2777). The first bedroll was already in place at 2593. The list included *Hire a local porter*. Finch read its directions to the Gleaners’ district at 6676 without starting it. Later shipments also had local notices and dialogue. These distinctions matter when judging what the player discovered unaided.

The clearest example of applying an idea elsewhere was economic. A buyer valued a box more than the timber used to build it. Finch used that to solve a problem in another town. Nobody had asked Finch to make boxes for a mine. The weakest opportunity was hospitality. Even a host who explicitly set the terms, stocked supplies and came back could learn very little from an empty guest book.

## What made travel worth doing

* **Clay in the glade, 307–649.** A local notice pointed to a sale box. Finch brought fire clay from the cellar, offered one, watched the steward collect it, collected 16 drams, used the steward's materials to repair the well and drank. One local chain with payment and use.
* **Stock and upkeep in Sill, 675–1917.** Crops toasted in the glade crossed town lines in a barter. Two dried meats went to the provisioner as part of the first shelter purchase. Its available servings went from four to six. After Finch rebuilt the oven, the same farmer's toasted grain stock changed from zero before repair to three on the next observation. Residents remarked on bread. The investigator could verify the stock change. The player didn't open that farmer's trade window to see it then. The player used a blank book to teach the farmer upkeep.
* **A two-way errand, 3375–4642.** Nerrit Vell explicitly named Sill's provisioner and offered an easier alternative. Finch chose the oil, bartered away two gas grenades and a recipe, and brought those same three bottles back to Quillhold. The counter acknowledged a change to the next consignment. Payment was 50 XP and three Ink. Finch bought a blank grimoire for 35 drams there, took it back to Sill and used the same book to teach the warden lantern maintenance. The return trip repeated an idea learned with the farmer. Both residents offered the method in dialogue.
* **Food as cargo and medicine, 2539–4339.** Six gladroot from near the hut went to Orven Kett with prepared foods for a sheaf and 34 drams. Finch patched Orven's pan, sourced another raw sheaf, returned with both and claspbean pulp, paid two drams, planted while waiting and collected the field meal. It stopped bleeding after a fight and healed 30 to 33 HP. Ordinary sales, repairing the kitchen and paying for a batch were three different actions.
* **Gantry, 4899–5035.** The first merchant with a yellow marker offered ordinary conversation. Finch traded three claspbean pulp, a venom gland and one dram for an iron key. At least two of those three portions had to come from the home harvest. Finch recorded seeing no quest. A separate host accepted four dried meats collected at three locations for the guest bowl. Although that met the request, Finch made a peg from timber, took off a cloak, hung it for shade and rested there, healing 35 to 43 HP. The game can mention a full bowl. The cloth provided a working public rest site. Only the latter was personally used.

## A home, a road and a memorial

Finch planned small secure shelters by 175. At (12,9) they crafted eleven panels, installed them around a 2 × 2 interior with a hinged door, set down a box and named the camp Home, then wove a bedroll. Examination at 2497 said the walls enclosed the space and the sky remained open. A viper initially prevented rest even with the door closed. After the fight the bed restored 22 to 42 HP at 2628. A return from Turnbank at 4367 led to another rest for nine HP and a new planting. Actual reuse matters more here than map pins.

Finch asked the provisioner about roadside food and guards (857–861). A one-dram meal offer at Home was confirmed by examination (2596). The box stood inside the walls. A passerby outside was too far away to use it. Nor was the saved walk from Home a public freight road. After discarding a recording interrupted by world travel, Finch walked two crossings and kept a 124-step route to Quillhold (2968–3281). This demonstrates navigation and route recording. It doesn't establish that a porter could follow it.

Kesset Ternfold, the recruited villager, carried a second camp box and a guard frame. At Turnbank a marlback scrabbler struck three times with a hatchet, taking the companion from 20 to 17 to 8 to zero HP (4308–4310). All landed inside the same seven-step move after closing a sign. A merchant with the same name died separately at 4714. Finch recovered the exact box and frame, carried the body home, placed it with the dagger, cloak, gloves and cap, named the site Peat edge, extended and assigned the guard, planted gladroot and called rain (4346–4452). The notebook identifies the purpose as burial. The simulation recorded storage, four of eight approaches covered and cultivation. It supplied no evidence of a recognized burial or a defense against an intruder. This counts as a player-created memorial.

The naming scope was easy to miss. The memorial box was five tiles east of the original box. Choosing Peat edge at the new box (4421–4422) renamed both boxes and the original bedroll (4466). Each item within eight tiles of another links the two, even across walls. Those boxes were one named camp. The name alone cannot establish a second shelter.

## What sold

### Eleven boxes, four uses

The first recipe Finch found was expensive. The [Field supplies page](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Resources/Content/Data/Tinkering/Materials_V1.json#L54-L58) called for ten timber, three sealbark slats, one cord and a cutting tool (150). Finch bought the first box in Sill. Much later the [inventory menu for salvaged timber](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Preparation/PreparationRecipePart.cs#L164-L170) offered a box for **four timber** (2378). On a return to the original recipe, 17 timber still left it unavailable (2398). At 2828 Finch wrote down both routes and the intention to try the cheaper one. The first attempt worked (2939–2940).

I checked every box that entered the pack, the timber removed at each craft, the items handed over in trade and the placed boxes in the last save. I excluded a separate wooden chest at Dig site. Finch bought one and made ten. Each craft cost four timber. In particular, the two sales did not spend the box kept for Dig site.

| Where those boxes went | Count | Evidence |
| --- | ---: | --- |
| Camp storage | 4 | The purchased box (909) inside the first hut. Boxes made at 4557, 10110 and 10658 ended up at Dig site, the falls and Lookout. |
| Memorial | 1 | The first box made (2940) went to Kesset and came back home with the companion's belongings. |
| Sale or barter | 4 | Two made at 5713–5714 went to the warden. Two made at 7043–7044 went to the smith. |
| Collection points | 2 | The box made at 6702 eventually dispatched the moss. The one made at 10552 dispatched the fish. Both remained placed and empty. |

There were clues. At 5037 Finch already estimated a shop would pay 24 for a box. At 5712 and 7042 the Storage page showed [base worth rising](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Preparation/PreparationRecipePart.cs#L196-L211) from 12 for the timber to 40 for the box. The actual deal depended on the counter. Finch wrote down a plan to sell boxes and food in Cinderhold **before going there** (6843). That makes a stronger case for applying a lesson than a plausible story reconstructed after the sale. The recipe page itself could have reminded Finch of the idea.

### What the warden paid

At the merchant camp Finch harvested nine timber, made two more boxes and kept a third for travel. At the same counter the warden offered one dram per timber, 23 per box and eight for a healing tonic (5602–5735). The receipt for 54 matched the actual purse and the two new box identities in the warden's inventory. No evidence of a buyer setting one down. In Sill, Finch made a cargo sled and paid 209 drams plus goods for a camp bench, hinged door, food and a seed. Crafting had a local price advantage even before any travel. That is a reason to manufacture, without evidence that hauling these goods further would improve the margin.

## Adapting the second shelter

The box crafted near home at 4557 reached the Spread at (7,6). Finch tried a workroom plan from Sill (5918), set the box and bench in the drawn positions and cut 15 panels. The plan's **Add** label kept appearing where a panel was missing. The pack's construction tool indicated an access problem south of the player (6098). The regular menu at a southwest gap offered a bench and a bedroll without the panel or a reason (6218). The player took up the box and bench, removed four sections of hedge and rearranged the walls. The record identifies changes that preceded success. It cannot isolate which obstruction mattered at every attempted placement.

Twenty-one placements and six removals left 15 panels. A north door, the box and a working bench made all 18 planned pieces (6299). An additional bedroll (6307) made the completed workshop impossible to sketch (6315). The plan tool could copy an existing room, but only if it contained a short list of fittings. The paper still showed all planned pieces built.

The second camp, Dig site, contained the same box that had been kept out of the warden sale, the same copy of *The oath of the cloth* bought at Gantry, and two servings of dried meat bought in Sill (6334, 6359, 6363). Finch set a free meal for an injured traveler (6372), planted a second garden, cast rain and went below ground. Both named sites now stood in separate places. The book was an unprompted response to what the player had read about hospitality. A guest getting the benefit is a separate question.

## Workshop, freight and a town pump

Dig site paid off quickly. After another expedition Finch gathered two gladroot and two grain, toasted the grain and rested in the new bed, 39 to 43 HP (6612–6645). Both foods were in the next Cinderhold sale. The player also tested the load frame described as fitting a compatible box. Neither the portable camp box nor an ordinary wooden chest took the sled (6653–6844). A fallen beam did (7871–7903).

Finch turned eight timber into two more boxes. Both exact boxes, worth 46 together, plus ten drams bought two iron spikes, an oak haft and a leather binding (7072–7076). Those very parts went into Cinderhold's pump (7195). This is a particularly useful example of the design goal. The smith didn't request camping equipment to repair a pump. A price difference noticed elsewhere let the player finance a different problem with local raw materials.

A first box of three fire moss just over the boundary left the smith's pickup action disabled (7113–7156). Finch found the notice at the well, moved the same loaded box onto the marked patch **inside Cinderhold**, and booked one collection (7244–7379). The order reserved 11 for the seller and eight for transport. A separate 50-dram payment and 2,200 XP were for the pump. Counting that payment as a successful freight delivery would reverse the result.

After the pump repair Finch took the released tool apart, added a purchased binding to the head and field haft, and forged a cinderhook axe (7539–7592). It worked in combat. The old hatchet became an iron blank, then a spike, then part of a sieve. When Finch tried a tree (7702) the new axe could not cut timber. Striking a tree until it broke and using a harvest action are different operations. At a choir iron vein the player saw the local standing cost and reported looking for lawful supply elsewhere (7907).

## A courier, a cook and six bulbs

At the west allotment Finch repaired the well, rope and gate, harvested, replanted and made rain. A dry clay seam called itself both soft and firm (8148). A different bank supplied the clay. After a spore shambler fight Nell Barrow was away from her post. Three attempts from different sides to send a hearthbulb through her failed (8222, 8227, 8399). The warning listed several possible causes.

A private copy of the nearby save from 8271, when Finch was downstairs, still had Nell at (58,6). With the field active and the seller back at the same spot, the walk to her exit needed 36 steps. The local limit was 32. Her pack was empty. From her work post the walk was 30 and the option was available. This reproduced the blockage close in time, without determining every condition on the original three turns.

Finch mapped a 45-step walk to Pell, personally crossed at row 14, and sold one raw bulb for eight drams (8402–8471). Nell's job uses row 22. There is no evidence that Finch tried to assign that walk to her. Finch then sent **Mira Reed** to pick up the bulb and cook it (8480–8589). She did. Finch retrieved the roast (8691), sold three raw bulbs in a mixed sale and cooked the remaining two. Three roasts went into a basket. This is tangible delegation at the receiving end despite a failed dispatch at the growing end. Leaving food in a basket alone establishes no use by residents.

Finch bought another hatchet (8752). Under Cinderhold the only matching key in hand was still the spare from Gantry. It opened two different strongboxes, yielding 85 drams and equipment (9095–9131). Some of the crops grown at home had bought access to a resource underground, thousands of inputs later.

## Did the smith actually use Finch's delivery?

**Yes.** The porter was on the way at 8942. On the return visit the order was delivered, the payment was available and Finch took exactly 11 drams (9529–9565). The new rack had a flame-quenched long sword and a sounding rod (9588). Finch read the 40% ignition chance on a damaging hit and traded in an iron spike and tongueless bell from a strongbox, an ordinary long sword and ten drams for the blade (9592–9596). Finch equipped it alongside the axe (9611) and independently linked the new blade to the moss.

I checked two consecutive ordinary travel saves on the original version. At tick 44,735 the smith had the delivered stack of three, an ordinary sword and no flame sword. At 45,325, on [entering the zone](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Presentation/Input/InputHandler.cs#L1416-L1425), the same stack had two left. The ordinary sword was still there. A new generation of stock contained the exact sword Finch later bought. The [daily check](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L542-L559), [workshop selection](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L608-L622) and [one-unit debit](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L693-L727) explain the timing.

For a separate control I loaded four disposable copies of the earlier save, advanced the game clock by 590 ticks, placed the actor at the entry tile and invoked the ordinary arrival stock update. I varied whether the smith still held that stack and whether the local pump was repaired or fouled. The alternate sealing condition was absent. These were controlled checks of the economy. They did not replay the inputs or repeat the playthrough.

| Inputs at the same arrival | New weapon | Extra rod |
| --- | --- | --- |
| No moss, fouled pump | Mace | No |
| No moss, repaired pump | Mace | Yes |
| Moss, fouled pump | Flame-quenched sword | No |
| Moss, repaired pump | Flame-quenched sword | Yes |

Repeating the update at the same tick spent nothing more. The same 11 drams remained due in all four cases. The [project check](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L243-L252) and the quench affect different goods. The player saw the result of a stock update. We have no observation of a smith physically forging the blade or of Finch identifying the rod's cause.

## A camp that supplied the Second Bowl twice

Sella Kettle told Finch she bought perch and mentioned the west bridge (8603–8605). In Sill the trap said the run would end before the next catch. Finch picked it up and set that same trap at the falls on the Stump (2,5), where it predicted a catch at dusk (9949–10092).

An awning gave cover from dives. A nearby sky-sari still prevented rest. Finch moved the bedroll three columns west and slept. At dark the trap held one lake perch. Collecting it still exposed Finch to a nine-point melee hit. The axe killed the bird. Further rest yielded two more fish. Finch left the bed, a stocked box and the working trap at **Home**, took the awning away and carried the three fish to Morrowfast (10212–10320). This was an open fishing camp.

**First sale.** Finch lit a campfire, lost 40 standing with the Rot Choir for lighting a fire in the grove, cooked the three fish and later caught fire (10400–10413). The bundled inputs skipped the individual ignition prompt, so we cannot tell how a player reading each action would have responded to its warning. Asked the price of fish, Sella repeated her empty-pack answer despite the cooked fish (10451). The deal pane did price them. Two were worth six drams. With a gland and a flask the sale paid ten (10474–10479). Finch put the last cooked fish in a barrel in Tally much later.

**The town ate them.** The same two servings were on Sella's shelf immediately after sale and at the next return. Her counter showed zero served in both travel saves. At tick 84,170 the log reported Vennit Rusk and Edden Brack taking one roasted perch each (10535). Finch named both in the notebook. A later save showed two meals served, one on each resident's record. The [kitchen accepts ready food](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/MerchantKitchenPart.cs#L169-L188), and [residents consume real portions](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/SettlementMealPatronPart.cs#L191-L259). They act while the district is active. The records support consumption upon return, with no claim of continuous offscreen activity.

**Second sale.** Finch went back to the falls, rested again and brought two new raw fish. An attempt to send them directly at the bridge failed. The sign described another method. Finch made a fresh box, put it at the indicated spot, deposited the fish, walked to Sella and commissioned Mira to collect them (10535–10587). Sella covered the seven-dram fare. She received both fish, cooked one and paid Finch ten (10699–10705). One raw fish and one roast remained in a later save. The new pair earned more than the earlier pair, but preparation, kitchen need and sale method also changed. There is no isolated price effect here.

The refusal was real. A reconstruction from the ordinary return save at 84,060 reproduced both residents eating and the refusal at 84,190. I moved the player through the recorded positions with ordinary turn processing. This did not replay the renderer or every key. The courier could reach the post in nine steps. A loaded path back needed 36 against a 32-step limit. With the seller still in place five additional turns made the path 30. A separate change of position in the same state allowed a legal approach on the opposite side. The [old planner](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/MerchantPickupPart.cs#L421-L452) tried alternate sides for boxes only. The [public post message](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/MerchantPickupHandoff.cs#L84-L104) gave a list of possible reasons. No evidence shows that Finch knew which applied.

## What the sword was good for

In Tally Finch paid 25 to clear the Sill farmer's debt, earning ten back, 40 XP and three points of Concord standing (10802–10812). The saved condition was set. The [price rule](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Resources/Content/Data/PlaceConditions.json#L259-L265) is a factor of 0.98. Rounding and other modifiers can mask it.

In a copy of the ordinary save on return to Sill at tick 87,190 I held Finch, the provisioner, stock and trade performance (0.63) constant. Turning only `Sill.FarmerDebtCleared` off and back on changed the asking price for the bench from 166 to 169 and back to 166. The camp box went from 56 to 57 to 56. The offers for three salt and the book stayed at 32 and 14. Those comparisons were controlled quotes. Finch did not make three purchases.

A sky-sari in the desert severed Finch's left hand, dropping the axe and reducing HP from 43 to one (10845). Finch cast Calm, recovered the hand and axe, drank two tonics during the ensuing fight and killed a brittle hound with the **same flame-quenched sword** (10865, 10881). The two hits dealt nine and eleven. Neither showed ignition. We can trace production to use without claiming that the special property saved the character. Finch subsequently bartered both empty flasks, the hound's hide and other goods for a replacement tonic (10998).

## Lookout and the way home

Finch built the fourth site east of a desert cistern at (11,17). All 14 parts of the trail hut plan were present at 11145. The awning from the falls now stood inside the 11 panels and door. The bedroll was extra. Finch had read and sold one copy of *How they tell it in Sill* in Quillhold (3340–3392). A second copy from Tally (10833) traveled to Lookout. The grandmother in the story describes seven friends with one axe and remarks that no one shares an axe anymore. The same page appeared at 3353 and 11159. At 11223 Finch left that book, the cinderhook axe and two meals at Lookout. Finch cited the passage in the debrief. The free bed was an actual offer (11229). It conferred no right to take the axe. We have evidence for a role-play choice and a limit to what the world could do with it.

Finch harvested three pale salt at the shelf (11323, 11336) and sold it for 32 plus 14 for the Rite of the Still Heart in Sill (11367–11374). That salt was gathered locally. There was no purchase of the same goods at a lower price. The spare iron key opened another strongbox at the farms. Its gear went to the glade warden for a tonic and eight drams (11413–11446). Two fire clay went into the [public tray](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Resources/Content/Blueprints/Objects.json#L30396-L30411). The separate delivery shelf stayed empty. Count this as storage.

At Peat edge Finch replanted four plots, cast rain, and put the severed hand with Kesset and the companion's belongings (11577). Two gladroot and a waterskin joined the remaining dried meat inside the hut. The old paid meal offer expired. Finch replaced it with free food, water and a bed (11609), checked the journal, rested until dusk and saved in the first hut (11634).

### What actually remained

I loaded a copy of the ordinary final save on the playthrough revision at tick 90,010. The saved fixtures, separate structures, shelf stock and money agreed with the action record. The original file compared byte for byte after exit.

| Site | Still there at the end | Evidence beyond construction |
| --- | --- | --- |
| Peat edge (12,9) | 11 panels, door, two boxes, bed, guard | Rest after returning, a garden, the memorial and three new free offers. |
| Dig site (7,6) | 15 panels, door, bench, bed, box | Garden produce and rest after going below ground. Its meal offer had expired. A detached chest held a torch and berries. |
| Home at the falls (2,5) | Bed, box and trap in the open | Five perch taken over two trips. The final trap readout reported another fish available. The offer cost one dram. |
| Lookout (11,17) | 11 panels, door, bed, box and shade awning | Cover at the doorway area, supplies and a free bed. No later return during play. |

Two more boxes at (6,6) and (3,6) were empty and their orders were delivered with no money left to collect. Three walks survived. Home Quill had 122 walking steps and two crossings, Dig Cinder 75 and one, and Nell Pell 44 and one. The total lengths including crossings were 124, 76 and 45. Finch still found the link between recording and hiring confusing. No evidence shows regular commerce on those three walks.

## Why were there no guests?

The first meal posting inside Peat edge ran from tick 8,760 to 32,760. I checked 13 distinct travel and final saves from 36,995 to 90,010. Each had four actors capable of roadside services among the loaded zones and scheduled workers, with only one carrying a journey at the instant checked. For each box I compared the zone and coordinates of the service with the full remaining **and** past steps of each such saved itinerary. There were 40 observations of postings, 19 inside their two-day window. None of those 19 shared a zone with the itinerary. These are repeat observations of a handful of offers. They do not cover every moment, especially the first meal's window.

Two saves did capture a route through Peat edge **after** expiry. Nell the road porter is distinct from Nell Barrow at the allotment. Her 166 recorded positions there used 83 different tiles on rows 22–24. The closest was 12 tiles away in maximum-axis distance. A [meal](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Installations/RoadsideVisitorPart.cs#L38-L62) requires passing beside the box with a need the service can meet. A [bed](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Installations/RoadsideHospitality.cs#L104-L144) requires standing **on** the roll at night. The [three-cell margin](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Installations/HeldPlaces.cs#L218-L232) forbids placing one on any of those three rows in a 25-row area. Even perfect information would not let Finch site a guest bed on that particular walk through this area.

### A controlled pass by a real box

I varied location and health on four disposable copies of the tick 72,650 save. I positioned the owner for the setup, supplied local visibility, withdrew the expired offer, used the game's pickup and placement actions in the roadside cases, posted the **same serving for free** in each case, then returned the owner to the original zone. The porter kept her existing itinerary. I advanced the ordinary offscreen schedule and in two copies reduced HP from 28 to 22 at step 157. This was a deliberate intervention. There is no evidence that the traveler would have been injured in normal play.

| Box | Healthy | Injured |
| --- | --- | --- |
| Inside hut (37,10) | No use | No use |
| Beside route (39,21) | Passed beside it without eating | Ate one dried meat, recovered six HP, left a receipt, resumed walking |

The positive case reached (38,22), used the service at 73,720 and progressed to (40,22) by 73,740. No purchase fee. A first check moving the box directly to (33,21) also fed a guest but failed a subsequent placement check. I excluded it and repeated the entire comparison on a legal square. The test proves a possible interaction, with no evidence yet about the frequency of suitable customers.

The original menu reported that single meal twice. The private meal slip and the public price receipt appeared side by side. The box and the worker showed one transaction.

## What paid for the journey

I matched the actor's purse on every input against the corresponding shop, exchange or source. For each of the 43 ordinary deals a counterparty's stock changed. There were 28 distinct partners in 11 areas. Two of the 17 mixed trades had no cash component.

| Source | Drams in | Drams out |
| --- | ---: | ---: |
| 17 sales and 9 purchases | 482 | 273 |
| 17 exchanges of goods for goods, sometimes with money | 90 | 399 |
| Clay box, raw bulb and two freight payouts | 45 | 0 |
| Coins collected | 250 | 0 |
| Work and other rewards | 225 | 0 |
| Kitchen, shrine and debt settlement | 0 | 32 |
| **Total** | **1,092** | **704** |

50 starting + 1,092 in − 704 out = **438**. The low was 12 after acquiring the first blank grimoire (1527). The peak was 502 after selling another sword (9624). The shop total alone was −100 (572 in, 672 out). The four additional supply payments were 16 + 8 + 11 + 10. I excluded two five-dram messages with no corresponding player credit (4732, 5613). I could reproduce that misleading message when another creature picked up gold. The precise actor on each of those turns is uncertain.

These numbers are cash flow. They exclude the residual value of buildings, equipment, remaining goods, effort and danger. Gains from selling loot and craft goods are mixed together. The data support paid supply work, crafting for exchange and reinvestment. They do not establish self-financing travel or profitable purchase and resale between towns.

### Did Finch actually resell goods?

I compared Finch’s pack and equipment with the other party’s stock immediately before and after each of the 43 trades. The counts match in both directions, including a swap of two different long swords. There were 42 increases in carried items or stacks (46 units) and 100 decreases (138 units). These are changes at the counter. They exclude coins, services and the four separate supply payments.

Only three single items acquired at a counter were continuously traceable to a later trade by Finch. I checked for the same item in the pack at every intervening input, including when the original shop split a new single item from a stack.

| Bought or received | Passed on to another counter | What the record supports |
| --- | --- | --- |
| Short form of the carriage contract (728) | In Sill, with a dagger and cash for a hatchet and seed (781) | Read and exchanged within one town. |
| *How they tell it in Sill* (3340) | In Quillhold, with a spoiled slip for five drams (3392) | Read and sold locally. Finch later acquired a different copy in Tally. |
| Speed tonic from a traveling merchant (9764) | At the desert camp, in a bundle for a healing tonic (10998) | One clear transfer between markets. |

The speed tonic is especially instructive. Finch examined it at 34 drams (9760) and paid 24 plus a gland, lichen and meat. After losing a hand and drinking both healing tonics, Finch was **13 short** of a replacement at the desert counter. The speed tonic was worth exactly **13 in barter** there (10995). It went into the deal. A purchase could preserve an option on the road. That does not show that the player bought it for resale, or that the exchange made money.

This is a conservative test. A split, a merge or turning an input into something else can break the identity trail. I would not infer that every other unit originated locally. The oil bottles, for example, crossed a boundary and fulfilled a request outside a shop.

### Where this test was thin

The player visited 22 distinct surface areas and eight underground areas. Of 2,500 returned views, 152 showed a trade pane. The recorder registered a trader or order holder on an explored, visible cell within two tiles in 68 distinct actor-and-area combinations across those views. That includes villagers. The counter reflects proximity, with no guarantee that the player saw or understood a price signal.

Both pickup counters received an order. I found no close encounter under that same rule with a specialized regional demand counter (`PlaceDemandPart`), even though the final save contained two in Tine. Finch spent only 11 returned views in that area. This is weak exposure to the specific regional premium system. It does not invalidate the measured kitchen demand or smith's response, which use different systems.

## Was it worth carrying salt?

At the desert camp the shop screen showed **0 / 17** pale-salt and a barter value of **10** with no unit label on that row (10930). On the way home Finch harvested three units, asked Nell the porter to [trade places](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/ClearAislePart.cs#L165-L233) to reach the Sill provisioner (11356–11357) and received 32 drams for three (11367–11373). The notebook compared that 32 with an estimate of 30 at the desert camp. This is evidence of price comparison. It does not show a completed purchase of salt or an understanding of how the prices arose.

On two copies of the earlier arrival save at tick 85,620 I held trade performance, time, starting inventory, merchants and world conditions constant. I placed the actor beside Vellin at the camp and then on the approach to the Sill counter, enabled local visibility and used the normal aisle exchange with the porter. I used the real transaction checks. I skipped travel, combat and all intervening choices. I chose the following bundle after inspecting quotes. It is an example of what was possible.

| What happened to one camp box and one knotflax seed | Cash at start | Load on the way to Sill | Cash at end |
| --- | ---: | ---: | ---: |
| Sell both in Sill | 324 | 129 lb | 355 |
| Barter both for three salt, sell that salt in Sill | 324 | 120 lb | 356 |

The desert counter asked for 10, 19 or **28** in goods for one, two or three salt. It took the box and seed for exactly 28 of trade value. No money changed hands there. The Sill counter offered 10, 21 or **32** drams. Its three-salt offer agreed with a separate copy of the real return save. The [local factor](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/RegionalValue.cs#L20-L51) was 0.5 at the camp and 1.25 at Sill. [Quantity, local conditions and rounding](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/TradeSystem.cs#L94-L171) all matter. With this stock and reputation the route was worth **one extra dram and nine pounds of freed capacity** against a direct sale. Both paths ended at 117 lb. Finch actually kept the box for the desert shelter.

This also exposed a limitation in using the price journal. The earlier pale-salt sale at Cinderhold belonged to a multi-item transaction (9513). The [price record](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Economy/BarterDeal.cs#L538-L558) correctly had no isolated cash sale to recall. The original screen did not explain the geographic effect. The revised screen gives a local clue without giving away another market’s terms.

### How this compares with earlier economy checks

The [December economy report](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Docs/OVERNIGHT-ECONOMY-REPORT-2026-12-11.md#L107-L123) already demonstrated two possibilities in controlled play. An artisan built boxes and sold one, and a fisher supplied the short kitchen. The earlier [material comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Docs/OVERNIGHT-ECONOMY-SESSION-2026-12-11.md#L444-L456) even flagged how unusual the gain on boxes was. Finch never received those results. What the investigation adds is that a player with a broad ambition reached both activities in one life, adapted the box trade to pay for a repair, tracked the diners and supplied the same kitchen by a second method. The trap came from a deal and changed locations. The settlement purchases, performance, clock and journey were different. The older prices and time estimates are poor baselines for measuring improvement here.

## What changed after the build

The player stayed on the same version from creation to the last save. Work on the branch continued separately. Some changes below grew out of the other open runs and follow-up checks. The examples give the reason for each change and what I could verify. They are not evidence that a fresh player will notice it.

| Sticking point | Change and check |
| --- | --- |
| A yellow mark led to a conversation with no apparent work. | [Talk can describe and settle an existing request](https://github.com/stevenrichter16/caves_of_ooo/commit/27d269d0e46430b69eaa4152b078bc2aae969cb1). In a separate start I asked at Gantry, backed out, accepted, and delivered two sheaves. The recipient kept both. Six drams and one tonic arrived once. [The speaker confirms the actual payment](https://github.com/stevenrichter16/caves_of_ooo/commit/ef383f5ddb7994f5da43e0df028e25011b96f53d), including when the reward lands on the ground. No quest was added. |
| A coin message could be mistaken for income. | [The receipt follows the right purse](https://github.com/stevenrichter16/caves_of_ooo/commit/4bc79e1135ac051649a63c6d6363c7dd33b88953). I checked pickups by another actor, hidden pickups, hoarded coins, failed transfers and recoverable physical goods. I left the two unconfirmed credits out of Finch's totals. |
| Two ways to make the same box were in different sections. A plan and a way to build were easy to confuse. | [A recipe can point to the other section](https://github.com/stevenrichter16/caves_of_ooo/commit/7884b22dd5b245e433ebf16cd7bb9ed7eb8c7bde). On a separate start the available recipe spent four timber and made one box. [Plans distinguish building from copying](https://github.com/stevenrichter16/caves_of_ooo/commit/348a37ba30a2c6cffc2b938843aa87d10dc4b3f6). [The target can explain a blocked approach](https://github.com/stevenrichter16/caves_of_ooo/commit/925b299cf199a2f95304f00ff82b609bc9da7760). [A personal bedroll can stay out of a workshop sketch](https://github.com/stevenrichter16/caves_of_ooo/commit/09bf2b866040d71b7585cf47771c1bfea91598bc), and [a rename shows the linked site](https://github.com/stevenrichter16/caves_of_ooo/commit/6f2944170e68f7758dbff5da69133d8a6c440a81). |
| The journal, sled, smith and actual collection rules suggested different ideas of a route. | [Walks and hired routes](https://github.com/stevenrichter16/caves_of_ooo/commit/c590753542d2a79e07b0b35b420fc132dbcddd14), [box requirements](https://github.com/stevenrichter16/caves_of_ooo/commit/222ee23c09ecc0c1258f0e47c9a05aa17dcf6d4e) and [where to look for the smith's collection mark](https://github.com/stevenrichter16/caves_of_ooo/commit/e83a68ff85697755ebad2c856b5bf35bf8ebc95e) are clearer. These changes do not turn any recorded walk into a freight contract. |
| Nell could remain away from work after a fight. A temporary blockage could disable a public dispatch. | [Nell can walk back after danger](https://github.com/stevenrichter16/caves_of_ooo/commit/f74a4cbb5dad6e43cbab6a300933d37e00650d45). A copy of the displaced state returned to a 30-step haul after six steps. In a different start, after visiting Morrowfast, I sent one bulb across and collected eight drams. [The bridge considers other legal approaches](https://github.com/stevenrichter16/caves_of_ooo/commit/2dc19e970eb41c96b49197e2e1840c8e3862fe2f) and names the blockage. The alternate approach delivered two fish, paid ten to the seller and seven to the porter. The same change lets Sella quote raw and roasted fish separately. |
| A custom axe was less useful than the old hatchet. The stock change was hard to trace. | [The fitted cinderhook head permits woodcutting](https://github.com/stevenrichter16/caves_of_ooo/commit/c50f13ef27f5f8df75c3811d5aa9641a08cf2701), including after reloading. [The counter distinguishes the workshop material from the extra mine stock](https://github.com/stevenrichter16/caves_of_ooo/commit/04b0e8fbbafbcf63c4b981e216f1e3bf89ac5ce8). I rendered the revised shop against a copy of the actual return save. |
| I found a further contradiction while checking equipment. | In two copies of Finch's saved game, the details for the cinderhook axe said nothing could be kept. [Examine now explains the different recoveries](https://github.com/stevenrichter16/caves_of_ooo/commit/150a25ce96681e4117e52ec5fc3103d6b58d87ee). A working forge can recover head and haft. Cutting the binding on a suitable weapon saves only the head. I checked the same axe after the change, including the costs. There is no evidence that Finch saw the old message or tried to salvage that axe. |
| Contradictions about clay, injuries and consumables made it easy to misread consequences. | [Wet and dry descriptions follow current conditions](https://github.com/stevenrichter16/caves_of_ooo/commit/c87fcd7485d40e9e8f4565ec743016994247ddb2). [The drink log names one dose](https://github.com/stevenrichter16/caves_of_ooo/commit/9d371c89cd1f64e178fd667d2510e2012a041510). [An injury appears once and healing distinguishes a lost hand](https://github.com/stevenrichter16/caves_of_ooo/commit/a23c8ef7b8be1f6fad8cfb23eeea054e2c3af2aa). [Calm explains intervening pools](https://github.com/stevenrichter16/caves_of_ooo/commit/3532588ccd9eb3155267c6a6208fc980c78000cb). These do not change the outcome of the desert fight. |
| A host could post a service without learning how a guest might qualify. | [A bed posting gives the night and location requirements](https://github.com/stevenrichter16/caves_of_ooo/commit/0b8bad225c1453c14085cc584c0635b27ee3d856). [One meal produces one priced entry](https://github.com/stevenrichter16/caves_of_ooo/commit/d294ac2bd027f13b4232c607ffacf01a44eb5796). In the controlled crossing I tested free and paid meals, a last serving, a remaining serving and a later water visit. Distinct services still appear. I did not change the paths or invent customers. |
| The final count and the cost of resting were hard to interpret. | [The journal separates lessons from commitments](https://github.com/stevenrichter16/caves_of_ooo/commit/0695eab44370c025be2f09e6a12e4bb1d5260287). [The momentum screen explains fading progress](https://github.com/stevenrichter16/caves_of_ooo/commit/873f6f68b3019906cca86d9b81347912401a0062). In this run melee progress fell from 62 at tick 86,270 to 37 at 87,850. Magic showed ten at 87,970. Both read zero by 90,010 after the long rest. I found no loss of earned levels. |
| Trade quantities and price differences could be hard to read. | [Whole stacks and single pieces are identified](https://github.com/stevenrichter16/caves_of_ooo/commit/f273d826cb64617d529749753596ae240e649a2a). [The weight follows the marked quantity, and a local clue explains salt value](https://github.com/stevenrichter16/caves_of_ooo/commit/7d513aca8711e7e9e16e1877635246b1d76b6968). I verified prices and load on the two counter screens. The rule, prices and available stock are unchanged. |

### How I checked the changes

The latest game code for this review is [150a25ce9](https://github.com/stevenrichter16/caves_of_ooo/commit/150a25ce96681e4117e52ec5fc3103d6b58d87ee). The build Finch played predates it. The screenshots, recording, saves and test harnesses remain local. The following are targeted Unity EditMode runs. They overlap, and adding the counts would overstate coverage.

* On the latest code, **1,463/1,463** passed together in 29 fixtures covering exchange, inventory, crafting and component recovery. The separate two-save inspection showed the new disassembly text on the same equipped axe. The three salt comparisons ran in their own process. An earlier check that loaded a saved world alongside pricing tests left a faction discount in effect in three unrelated cases. All three passed in a fresh process. I also corrected my own test that expected a partial-stack label while selecting the entire stack.
* Earlier checks included 1,248/1,248 around purses and pickup, 424/424 around existing work, 1,086/1,086 around placement and plans, 596/596 on stock changes, 682/682 around fish dispatch, injuries and nearby systems, 164/164 for lodging and 259/259 for the journal and momentum screens. For the meal receipt, a first attempt still failed on the last portion. The final check passed 127/127 including four controlled visits. A new note captures the name before the item is gone. Existing save records are retained.
* **One inherited issue remains in the separate save checks.** The suite covering roadside services, route binding and saved fields at the latest code reported 116 passed, one failed and one skipped. The [field rule](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Docs/MACHINE-ARCHITECTURE-SPEC.md#L76-L83) rejects [the offer’s stored zone](https://github.com/stevenrichter16/caves_of_ooo/blob/d0f40ff32df33dc6af433cf1d5d9e805f587ccc9/Assets/Scripts/Gameplay/Installations/RoadsideOfferPart.cs#L10-L36). I reproduced the same failure at the original play revision. The skipped test regenerates the reference file by explicit request. It stayed off. The zone guards against an offer applying in the wrong area. Existing saves loaded in the checks described here. Resolve the design of that location check separately with old saves and two identical coordinates in different areas before changing persistence. I left the rule and saved fields intact.

These examples establish specific changes in behavior or presentation. We have no blind replay on the revised code and no full-project pass claim.

## What to test next

**Protect the open solutions.** The most useful chain included two ways to make a box and a warden willing to pay for one. Much later Finch used the same idea to acquire repair parts, released a tool, assembled an axe and turned a redundant hatchet into part of a sieve. The pump and the quench also affected different products. Those links give a player room to set goals, improvise and check a theory. A scripted series of instructions to make a box would make this much weaker evidence of discovery. Keep the quest idea parked.

**Start with opportunities for a host.** For a small set of real journeys, count eligible travelers, observed crossings, legal places to put a service within reach, matches on need and price, attempts, rejections, use and onward progress. Count distinct workers, trips and repeated crossings separately, and distinguish active from offscreen visits. Check the morning, the dark and the two-day expiry. Do not require a sale to call an observation useful.

* If serviceable roads exist but players cannot find them, try an ordinary sign of past traffic, such as worn ground from actual footfalls. Show only local evidence. A road can be busy without anyone needing a meal.
* If real customers regularly pass too far from **any** legal site, try a short detour that a traveler could actually walk. First prove that the worker has a reason, a way in, time to return and a valid original job. Check a closed door, an occupied roll, a withdrawn offer, daylight, a missed appointment, a save and a zone crossing. Demand one stock debit, one settlement and one receipt on success, none on refusal, and a resumed journey. Avoid spawning a guest or giving strangers permission to use a private stash.
* If almost no one is traveling, look first at who has an economic or social reason to go to the other town. Measure crossings after adding one such reason before adjusting hospitality again. The four service-capable actors in the snapshots give no estimate of the world population.

**Keep a trading comparison separate.** Check whether goods carried from one town can repeatedly meet a visible need in the next after accounting for the alternative sale, travel, replenishment, load and risk. Record refusals and wrong destinations. Keep the three-salt result as a small control. Do not change prices on the strength of this one bundle.

**Then give a fresh player the vocation again.** Freeze the version. Withhold Finch's story, routes and the findings above. Ask later what they expected, which result surprised them and where they tried the idea again. Look for a voluntary second trip, a saved site put to another use and an observed change in the receiving town. Keep a separate open start for whether a player invents the vocation. A person playing the game is still needed to assess human understanding.

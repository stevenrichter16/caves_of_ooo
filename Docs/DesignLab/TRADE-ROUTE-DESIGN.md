# The roads people already know

**Autonomous intertown trade · Design proposal · 19 December 2026**

[Next-agent handoff](TRADE-ROUTE-HANDOFF.md) · [Composable architecture](TRADE-ROUTE-COMPOSITION.md) · [Road Wardens](TRADE-ROUTE-WARDENS.md) · [Cargo upgrades](TRADE-ROUTE-CARGO.md) · [Implementation plan](TRADE-ROUTE-IMPLEMENTATION.md) · [Route study and data](AUTONOMOUS-TRADE-ROUTES.md) · [Player freight](../TRADE-ROUTES.md) · [Local porters](../WORLD-LOCAL-PORTERS-AND-SHIPMENTS.md) · [Freight evidence](TRADE-ROUTE-REVIEW.md#cargo-review-and-resolution-checks)

Leaving Sill, you see a loaded porter turn west. Tally lies due south. The path under her feet is worn, and a post has been mended twice where the path turns. Follow her and you find out why. Four bands of water cut off the way south. In another world the porters go east.

A week later you recognize the same porter at the provisioner's counter. This time she's waiting. The salt from Wellmeet is overdue, so Tally has stopped buying rations. The people under the cloth know when the salt carrier left. The clerk at Marrowstye knows only that the order is late.

**The test of this design is whether those events can happen while the player spends the week underground.** The player can learn the road, travel with the people who know it, change their options or leave them alone. Nobody waits for the player to unlock trade.

This is a proposed game design. The [study](AUTONOMOUS-TRADE-ROUTES.md) measured physical trips in isolated generated worlds. The [84-iteration review](TRADE-ROUTE-84-REVIEW.md) explains which interactions still need proof. The schedules, commercial relationships, characters and incidents described here are proposed additions.

## What the player can put together

**A road can carry somebody with no cargo. A shop can fill an order without a caravan. A useful stop can exist before either arrives.** Start with things that work on their own. Let their physical state, access and consequences connect them, following the game's [systems design principles](../SYSTEMS-DESIGN-PRINCIPLES.md).

Imagine the player buys an empty flask for a journey. On the way home they leave it in a camp box and let a worker draw from a shallow pool. The worker opens a shortcut by filling the flask. Another traveler can now use the ground. The player still owns the filled flask and can take the mire to a still. No one needs to register a road improvement. [Ressa already demonstrates the local version](../TRADE-ROUTES.md#a-flask-stop-at-peat-works). Extend the opportunity to another worker and location through the same access and material rules.

| Start with something familiar | Put it to a second use | Take one piece away |
|---|---|---|
| A shop that buys ordinary lamp oil | Sell a suitable unit yourself, send it with a porter or fill an open order from another town. One satisfied need removes that opportunity for everyone. | No available porter leaves the counter open. An already booked unit keeps its agreed terms. |
| A roof, a cot and a box | Offer a bed, just a meal, a paid pickup or a dry handoff. A resident can use the room between visits. | Lock the workshop and keep the porch open. Taking back the dressing removes only that offer. |
| A smith with room for one more quench | Supply fire-moss, frost lichen or spark-root. The reagent changes the blade made with it. The player can use its effect in combat. | A contaminated reagent can fail the smith's test even if its label looks right. Other acceptable materials and the ordinary counter still work. |
| A known safe crossing | A courier, a returning guard and a searcher can all use it. A loaded carrier may have to walk farther. | A failed load check affects only travelers who need more support. The lighter searcher can still pass. |
| A hired watch at a narrow approach | A Road Warden hired by two merchants can warn a passing family about a predator in the grass. | Cancel tomorrow's oil shipment. The watch can still serve everyone using the approach. |
| A sighting of a missing worker | Tell a searcher. Watch them turn toward the last sighting, check the location and resume if the worker has moved. | Without a witness the search continues from the last known stop. Telling the story neither delivers the cargo nor pays the wage. |

The smith's [quench choices](../../Assets/Scripts/Gameplay/Economy/WorkshopQuenchStock.cs) and [Orven's response to a sighting](../Verification/MachineSystems/WaysideLivingPlayerWitness20261126/README.md) are existing examples. Applying them to distant work is proposed. Each new mechanic should have this kind of visible consequence beyond the route that first introduces it.

When examining an offer, show what is possible with the current actor and load, why another option is unavailable, and what would change. Inspecting or declining it leaves the world alone. Nobody gets paid, puts a lot aside, starts a repair or learns a hidden fact. Identify conditions that can only be checked on acceptance. A heavy pack might suggest splitting a lot, hiring a stronger carrier or following the long path. A favorable season can open extra work or a faster crossing without creating a routine chore.

[Network](#the-first-six-routes) · [Roads](#how-a-world-learns-its-roads) · [People](#who-travels) · [Wardens](#road-wardens) · [Trade](#what-keeps-the-goods-moving) · [Disruptions](#when-a-trip-goes-wrong) · [Player choices](#making-a-living-along-the-road) · [Factions](#whose-rules-apply) · [News](#how-news-travels) · [Example week](#seven-days-underground) · [Scope](#what-to-ship)

## The first six routes

Keep the places in [WorldMapAuthoring](../../Assets/Scripts/Gameplay/World/Map/WorldMapAuthoring.cs) fixed. Author the relationship, the goods and the reason for the journey. Let the seed choose the approach, crossing and eligible counter. One line is a repeating service including a journey home. An arrow below describes the movement of goods. Every surviving worker needs a way back.

```text
Cinderhold ── spikes ──► Gantry ◄── oil ── Sill ─── oil ───► Quillhold
                                            │   ◄── ink ────────┘
                                        dried meat
                                            ▼
                     Wellmeet ◄── meat ── Tally ─── salt ──► Marrowstye
                         └─────── salt ───►
```

| Order | Partners and world coordinates | First load and return | What the receiver does with it | Study median round trip |
|---|---|---|---|---:|
| 1 | Sill (10,10) ↔ Quillhold (14,9) | Provisioner sends lamp oil. Scribe sends ink. | Lamp supplies and paid copying. The provisioner supplies ink for shop records and local orders. | 6,950 ticks |
| 2 | Cinderhold (6,6) → Gantry (7,8) | Weaponsmith sends an iron spike. Return empty. | Exchange fills a specific repair or component order. | 2,040 |
| 3 | Sill → Gantry | Provisioner sends lamp oil. Return empty. | Exchange supplies an operating lamp, workbench or paying customer. | 6,280 |
| 4 | Sill → Tally (10,14) | Provisioner sends dried meat. Return empty. | Merchant reserves the received ration for the next Wellmeet exchange. | 3,620 |
| 5 | Tally ↔ Wellmeet (8,16) | Merchant sends that ration for pale salt. | Tent accepts food for its stores. The same carrier brings salt back to Tally. | 4,430 |
| 6 | Tally → Marrowstye (12,12) | Merchant sends the returned salt. Return empty. | The scribe receives it against a funded preservation order at Intake. | 5,310 |

**Why this order works.** Start with two paying counterparties on one circuit. Add a short one-way run to exercise the empty return. The second Gantry service introduces competition for one purse at Gantry and one oil supply at Sill. Open the southern three together once the entire chain can run. A shortage in one place can then be traced to a specific trip two towns away.

The [32-world trial](../Verification/TradeRouteStudy/dispatch.csv) completed 1,152 one-unit round trips with real steps, inventory transfers and wages. It used a single departure slot per game day in dependency order, static creatures, explicit replenishment and modeled local consumption. A day is 12,000 ticks. These timings give us a scale for the first schedule. They tell us little about live combat, queues or reliable delivery dates. The example speeds and commercial terms below need playtesting.

### Give every town a livelihood

Treat these as directions for writing orders. Require an actual supplier, qualifying stock and local use before enabling any of them.

| Place | Work that could sustain future traffic | What makes it specific to this place |
|---|---|---|
| Sill | Farm produce, rations, seeds and lamp supplies out. Tools, ink, salt and medicine in. | A good harvest frees food for export. Trouble at the well or oven changes the cost of producing a surplus. |
| Quillhold | Ink, copies and books out. Oil, food and writing materials in. | A dry return journey protects a valuable copy. A lit desk changes how much work can be done. |
| Cinderhold | Metal parts, tools and smithing out. Timber, leather, food and reagents in. | A commission can justify a guarded load of small, valuable pieces. |
| Gantry | Repairs, sorting and redistribution. | A clerk decides which waiting order gets the next few drams. An empty return has space a customer can buy. |
| Tally | Financing, grouping orders and forwarding imports. | A ration pledged to Wellmeet cannot also be sold to a hungry traveler. |
| Wellmeet | Salt and goods from the pans out. Food, water, vessels and textiles in. | Hospitality and barter can make a farther counter the better trading partner. |
| Marrowstye | Preservation work, reagents and records. | An order needs salt, an eligible subject and a paying client. Discrepancies in the records matter here. |
| Tine | Fish, cooked meals and tackle. Timber and salt in. | Read the existing state of the weir before promising a catch. |
| Sumphold | Peat and boatyard work. Metal, food and lamp supplies in. | A loaded boat part may require a firmer bank than a person can manage alone. |
| Posy and Morrowfast | Honeycomb and pilgrim supplies at Posy. Cord and workshop orders at Orrit's shop in Morrowfast. | Establish surplus and a safe path before adding more scheduled services. |

**Hold these routes back.** The [original survey](../Verification/TradeRouteStudy/survey.csv) found paths to Posy's inn from Gantry in 23 of 32 worlds and ordinary opening honeycomb in only 11. Tine–Quillhold had a walk in every world but lacked opening roast perch. Sumphold's selected merchant lacked timber for Tine. The Sill farmer reached Gantry in 27 worlds. Morrowfast–Cinderhold deserves the next trial, with attention to exposure on 31 initial walks and whether cord production can recur. Keep these as opportunities tied to local conditions.

## How a world learns its roads

### Before the first turn

1. Resolve real suppliers and consenting receivers by place and trade role. Find the available loading squares. A town can be fixed while its doorway or the usable bank differs.
2. Look for a connected walk through the likely chunks and their neighbors. Test each border at the matching square on the other side. Include the return load. An empty worker crossing a root mat proves very little about one carrying salt. For a hauled load, verify that the worker can pull the box around each bend, unload with permission and get away again. A yard where a carrier can turn is valuable. A road can be reliable on foot and impassable with a box.
3. Prefer reliable footing, public paths, working crossings, shelter and low exposure. Respect closed doors, restricted ground and dangerous materials. Record one usual way and, where possible, an alternative that avoids the vulnerable crossing. If every option is unsafe, record the last safe stop and the reason service is suspended.
4. Start an eligible worker on a stretch they could already have walked, carrying real goods from a funded order. This uses the service's first daily departure even if the worker returns early. Keep the same position, effort due and appointment after Continue. If the opening walk is unsafe, keep that booking at the loading point or explain the hold. Stagger the other services. An opening patrol likewise needs a real shift and a reachable post. Nobody earns backpay.
5. Give a familiar bend a recognizable landmark. Any opening scuffs, mended-looking posts or marks are cosmetic. They grant no actual repair, extra support, paid work, shortcut confirmation or quest credit. Let real traffic and work leave lasting traces in 47–49.
6. Keep this knowledge local. People can give directions to the next bend. The player learns the map by traveling, asking or acquiring a record through a supported discovery action. Surveying a route must leave discoveries, unrelated shops and other places as they would have been without trade.

**The road should teach something true.** In the original sample a direct southward run from Sill failed in all 32 worlds. Twenty-one used the west bank and eleven the east. Seed 1 went east and seed 64 west. In seed 64 a 193-step walk to Wellmeet's merchant crossed 30 exposed squares. Avoiding danger on the way to that desk left six. Choosing the quartermaster before making the agreement took 231 steps with no observed exposure. Let an NPC explain the longer walk in terms of the safe approach and the person willing to trade there.

The study cut total exposed visits from 5,230 to 30 at 2.4% more steps. Seven of 192 selected outward walks still had exposure. Three routes shared the same vulnerable approach at Sill in seeds 10 and 20. Wellmeet had another in seed 16. A better loading post, a guard or waiting for a clear approach could help multiple services at once. A sightline count is a warning, never a guarantee of safety.

### What changes a journey

| Situation | What the worker does | How the player can tell or help |
|---|---|---|
| River, broken crossing or deep liquid | Check both banks and the landing. Walk to the known crossing. If both are unusable, turn back or wait. | Follow the old markers, rebuild access, or eventually operate a staffed ferry with real capacity. |
| Soft peat, overloaded mire or mud | Check the actual weight carried and hauled, including equipment and containers. Repack at a permitted stop, take the long way or leave part of an order for another trip. | Travel light, improve the footing or run a pump where removing the liquid actually opens a path. |
| Oil, fire, gas or a spreading hazard | Reassess safe footing and exposure for this actor. Avoid lighting an unsafe area. Wait for safe passage or use an appropriate treatment. | Grit on a slick, a cleared spill or extinguished fire helps only when the movement and material rules agree. |
| Heat, rain, season or night | Seek shade in glare, prefer shelter and dry storage, leave at a better hour, carry suitable protection. | A roof, water and a reliable dry box can justify a longer stop. Show the cause of a delay. |
| Closed door or occupied landing | Use only the agreed door and only with current permission. Yield to someone already crossing. | A porch pickup can work while the workshop stays locked. No worker pushes the player off a tile. |
| Predator, hostile faction or ambush | Break off, retreat, defend, seek aid or request an escort. Prefer reports and current observations when resuming. | Follow tracks, protect a vulnerable approach or offer refuge. Danger can persist after the first encounter. |

[Regional weather](../../Assets/Scripts/Gameplay/World/RegionalWeather.cs) supplies seasonal rain windows in supported biomes. Pair these with actual crop, water, heat, visibility and ground rules. Rain alone does not create a flood. Likewise the existing [firm mire](../../Assets/Scripts/Gameplay/World/FirmMirePart.cs) has specific capacity and occupant rules. Preserve them when the bank changes under a worker. Broader mud, freight weather damage, ferries and bridges each need explicit support.

### Habit and change

A blocked square prompts a local sidestep. A failed crossing prompts an agreed detour or a wait for permission. A changed bank calls for another check when someone can see it or news arrives. A single wet afternoon should leave yesterday's waymarks useful. Abandon a known lethal approach immediately.

Imagine draining a wet cut between Sill and Tally. A scout gets through. For a first trial, let the cut become the usual way after two distinct loaded journeys confirm a material time or safety advantage on the same ground. Repeated sightings of one trip count once. If the pump runs dry, the old markers still lead around the water.

Actual passage can flatten grass. Let a stop leave camp refuse, a repair leave new timbers, a confirmed death lead to a memorial. Rain and regrowth soften disused tracks. Reserve wheel ruts for transport with wheels. Protect authored paths, farms, structures, occupied squares, quest objects and player changes. A road still works if the player never notices the tracks.

## Who travels

Start with one named, recurring worker per active service. Give each a home, a recognizable detail, an employer, a normal stop, actual equipment, a purse and a reason to want to come back alive. Use the same person, injuries, skills and inventory at the counter, on the road and out of sight. A porter can be known for taking the long dry way or for stopping at the same kitchen every return. Make these choices read from preferences and experience.

Treat the parties below as examples an author can assemble. Anyone with a suitable pack and an available work role can take a compatible job. Add permission to trade personal goods, a guard on a separate paid duty or a letter for a known recipient independently. A scribe can hire a local porter. A guard can bring a letter home without learning to sell books. Losing a contract ends the relevant duty while the person's knowledge, abilities and possessions persist.

| Traveling party | What a meeting offers | Rule that makes it distinct |
|---|---|---|
| Local porter | Directions, a small paid return load, news from one town over | Takes one assigned order, yields when hurt, respects pack room and local commitments. |
| Independent merchant with a guard | Ordinary roadside trade or a bid for a scarce ingredient | Shows free personal stock. The customer’s sealed cargo stays out of the trade window. |
| Concord factor, porters and escort | A documented consignment, guarantee or recovery job | Checks acceptance, duty and liability. Escorts cost money and guard a specific load. |
| Tent-Right family caravan | Barter, shelter and introductions at a protected stop | Plans around water, guest-right and the slowest member of the party. |
| Palimpsest scribe and assistant | A copied page, a reading, a reported discovery or a damaged text | Prioritizes dry storage and safe handoff. A report carries only what the speaker learned. |
| Seasonal provisioning party | Work for a kitchen, a surplus purchase or a change in seasonal fare | Farmers and gatherers travel when a real harvest frees stock and labor. |
| Pale Curation convoy | Salt, instruments, records and occasionally a sealed body | Tracks identity and custody separately. A discrepancy may justify stopping the entire handoff. |

Add parties after a lone porter can finish a trip. Members occupy real spaces and pass a narrow crossing in turn. If one lacks permission, let the others wait at a safe spot, split up under agreed terms or turn back. If the leader falls, only an authorized successor can change those terms. Every traveler keeps their own possessions, oaths, permissions and duties. A guard cannot also work a shift back in town. A hired companion keeps their current orders until explicitly reassigned. Defer wagons and large convoys until footprint, turning room, weight, storage and collisions work.

Two workers reaching the same empty landing together should settle who goes first the same way whether the player watches, travels ahead, rests or saves and returns. Respect normal tactical turns. Let one yield according to work priority, time waiting and a stable tie break. If somebody takes the square first, reassess. Preserve the effort already spent, including difficult footing.

A worker protects their life before meeting a deadline. Use the existing behavior and status checks for danger, blocked actions and injury. Let a hurt porter use a real dressing or offered meal, seek a bed, go home or ask for help. An absent or dead worker leaves a vacancy. A replacement has a new identity, equipment and wage agreement. A new hire never starts with the missing parcel.

### How much to take and how to move it

The [first six services](#the-first-six-routes) start with small consignments. One urgent measure of oil can go with a courier. Compatible orders can share a trip if the carrier can protect each lot, make both deadlines and return the equipment. Each buyer gets their own receipt. Cancel a second order before loading and only its unused space, goods, demand and funds become free. The worker and sled remain committed through the remaining work and safe return or an agreed release. The porter can still come home empty if the ink buyer withdraws.

**Invest in the equipment you use.** [Load frames and guards](TRADE-ROUTE-CARGO.md) fit both detachable sleds and eligible movable containers. A worker who changes boxes can keep the reinforced sled. A workshop can improve a box that travels with different haulers. Extra crossbars can support more goods. A frame on each object cannot double the same space. Even redundant parts weigh something. Show remaining weight and room for separate stacks without revealing private contents. Fitting options must leave ordinary actions like recovering a sled or withdrawing a board available.

**What a choice looks like.** Consider a paid timber order where the receiving yard also needs the freight box. In the [light box example](TRADE-ROUTE-CARGO.md#terrain-comparisons), 26 lb of timber and the reinforced equipment weigh 46 lb. Iron facing brings the total to 50 lb. A 48 lb crossing might justify a lighter build, another approach or a second trip. A worker with room in their pack could carry the timber and pull the empty box faster. The actual shelter crossing lies outside the recorded roads. This example tests the weight limit. A profitable freight job still needs proof.

Check the whole move, including the space behind the hauler. A person might pass a stair where a solid box would block access. At first, allow a long pull across a border only when the intervening ground is clear and needs no interaction. A trap at the edge demands a different approach. An interrupted effort costs time even if the load stays put.

**What protection buys.** A raider’s blow against the box may leave a guarded load intact. A thief looking for an unlocked lid presents a different problem. Timber sides cannot keep out water, cushion every fragile item or protect the person pulling the sled. A worker might choose a lock, a safer route or an escort depending on what has actually happened there. No invented damage to create demand for guards.

**When to decline.** Compare what each way delivers, the expected wait and the costs of workers, risk, repairs and equipment. An expensive sled can sit idle for a season. Show why the sponsor chose a courier, consolidated two jobs or waited. Keep hand delivery available whenever the terms permit it.

## Road Wardens

*“Wait here till Wren comes past. She walks as far as the turn. After that, you're on your own.”*

A [Road Warden](TRADE-ROUTE-WARDENS.md) takes responsibility for a **place during a shift**. An escort travels with a person or load. A fitted cargo guard takes the force of a blow to the structure it covers. A trader can use all three, or send a courier by a quieter road.

**Choose the ground.** In a seed where three routes share an approach to Sill, one patrol between two recognizable landmarks could serve all three. In another, a lone merchant might pay for a sentry by a difficult landing. Walk the actual section to establish what one person can reach and see. When traffic changes banks, the warden keeps the agreed beat until the parties change it. A washed-out approach can leave a post unreachable.

**Choose the hours.** Describe shifts in the world's [Dawn, Height, Dusk and Dark](../../Assets/Scripts/Gameplay/Turns/WorldClock.cs) bands. Allow time to eat, rest, reach the post, meet relief and get home. A courier leaving at Height might reach the turn before the watch ends. A slower hauler might need to leave at Dawn. Near the turn, either can look for the warden, ask a recent passerby, wait for company or take a detour. Nobody gains safe passage from a name on a board.

**On patrol.** Wardens ordinarily help peaceful travelers, including strangers on a detour. A guard treating a casualty may still earn pay while being too far away to help a second traveler. Let a warden warn someone, intervene against a threat they can see, call for help, guide a traveler to the boundary or fall back when hurt. Keep pursuit local and make the walk back matter.

A sworn enemy keeping the peace under the cloth can still refuse a job. Check willingness at hiring and renewal, then current peace, local law and evidence on each response. A merchant's accusation can prompt a closer look without turning a private rival into the guard's enemy. Paying for a watch confers no right to order an attack, open a box, enter a private yard or collect a toll.

**Who pays.** Anyone can offer a willing guard work. A town may budget for its busiest entrance. A merchant may cover just the return of a valuable load. Several traders can share the cost of the same shift. A farmer can hire the same person to watch a lane after harvest. Sponsors weigh reports they have received, recent losses, traffic, available workers and what they can afford. They can renew, recruit a replacement, share a watch or let it lapse without involving the player.

Show a single opening for one post and time, even if a player and a merchant group both offer to staff it. A second guard takes a separate opening. If the town authorizes three drams across both posts, the first three-dram hire uses the whole allowance even with ten drams in the treasury. Only a returned, unused share becomes available again under that allowance.

## What keeps the goods moving

### One circuit from order to use

1. A buyer has an unmet job, an eligible receiving place, space and money. Count the stock on hand and what is already coming. Start with a target of one outstanding unit per use.
2. A supplier protects retail staples, player reservations, special lots, essential local work and prior promises. Offer the surplus. At Sill leave enough accessible oil for the three-measure player project or provide separate earned export production. If only those three remain, hold the export.
3. On acceptance check that the exact parties, goods, terms and room still qualify. If the offer has changed, get fresh consent. Commit quantity, tender, wage, due window and liability. Reserve funds or actual barter goods, the work and any required equipment and space together. Count commitments made in the same deal before promising the last unit or dram twice. A carrier can accept one primary duty at a time. Reserve a paid return order separately and attach it to that trip.
4. At pickup, move the goods into the worker’s pack or the agreed box. The worker can have permission to haul a box without permission to open or sell it. At receipt, verify the worker, goods and buyer at the agreed place. For the first commercial deliveries, transfer only the agreed goods, release the supplier's price and the wage from escrow, and write one dated receipt together. The buyer can still refuse damaged or substituted goods under the agreed terms. Other services keep their own payment triggers.
5. Allow the next order when a real sale, work process or consumption creates room. A single flask cannot both be sold to the player and burned in an evening shift. A full shelf, expired offer, insufficient funds or lack of work produces a visible pause.

The smith illustrates the distinction. An idle worker who cannot reach a forge leaves the ore alone. A later ordinary counter visit may still use unreserved ore under the [existing workshop rules](../../Assets/Tests/EditMode/Gameplay/Economy/WorkshopQuenchMaterialTests.cs#L157). Protect a specifically promised piece until its release. Credit the work that actually used it.

### Money has to come back

The study priced an item at its base commerce value plus two drams per paid delivery. Wellmeet swapped one ration for one pale salt and Tally paid the round-trip wage. Keep those as **test terms**. The [retail rules](../../Assets/Scripts/Gameplay/Economy/TradeSystem.cs) gave the test porter a 55-dram ask and a one-dram bid on the same spike. Use a negotiated supply order with a maximum landed cost. Keep the existing player trade, bargaining, barter and faction rules intact.

A worked example in drams shows why simply sending goods both ways eventually fails.

| Transaction | Sill provisioner | Quillhold scribe | Porter | Total change |
|---|---:|---:|---:|---:|
| Quillhold receives oil worth 6 | +6 | −8 | +2 | 0 |
| Sill receives ink worth 10 | −12 | +10 | +2 | 0 |
| After one circuit | **−6** | **+2** | **+4** | **0** |

The whole network balances while one shop gets poorer. For a small controlled test, let the porter buy four drams of supplies at home and let the scribe spend two on a recurring provision order from Sill, delivered with the next load. That balances these purses only if both purchases are wanted, affordable and actually fulfilled. Account for their inputs and any added freight. In play, people may buy elsewhere, save money or go hungry. Never force-spend wages to make a chart balance.

- **Sill and Quillhold.** Trace oil and ink separately from materials and labor through paid use and replacement. NPC customers spend finite income from work. The [current oil action](../../Assets/Scripts/Gameplay/World/OilStrainingPart.cs#L87) requires the player. Two gourds valued at eight drams each make one oil valued at six. The [botanical ink desk](../../Assets/Scripts/Gameplay/World/BotanicalInkDeskPart.cs#L78) works in Marrowstye. Establish a lawful local producer or real supplier for each good at prices the work can sustain. A porter bringing only oil can conceal a failed ink business.
- **Gantry.** Sell a real repair or supply a worker from stock. Both imports share one purse. Honor existing promises first. Remember how long each eligible job has waited across departure windows. When Gantry earns ten drams, a fresh eight-dram oil order should not always beat yesterday's ten-dram spike order just by opening earlier. Let an older feasible order take its turn. Skip an impossible job and explain the delay. Apply the same rule at Sill when two buyers want one flask.
- **The south.** At trial prices Tally pays 9 for meat and its delivery, then 2 for the swap. It receives 12 for salt. Marrowstye pays 14 including delivery. That leaves Tally one dram before other costs. Require an actual preservation fee or funded local commission at Intake. Wellmeet must use the ration and produce or acquire new ordinary salt.
- **Patrol wages.** Reserve each sponsor's agreed share from a real purse. A quiet watch earns pay for time served even if no shipment passes. Return unused funds to their contributors under the terms. Count a shared shift once across the roads it serves. Keep wages and delivery fees separate. Never draw on Sill's disputed bridge money or resolve its watch lantern concern through a hire.
- **Money owed.** A refused handoff earns no delivery fee. Once a payment or refund is owed, keep it available for lawful collection if the recipient dies or cannot accept it. Do not spend it on a replacement hire. This applies equally to a completed delivery and an earned shift.
- **Prices.** Let shortages increase the next bid within the job's margin, or attract a second supplier. Surplus lowers bids or stops ordering. Limit changes per review. Reprice new orders only. Keep one owner for the modifier so a regional premium cannot be applied twice.
- **Limits.** No full-shop refill on caravan arrival. Existing scheduled staple production must be counted as a source. Keep separate accounts for fresh currency, external sales, wages, losses and consumption. No invisible subsidy. If ordinary trade requires an outside income source, name it, cap it and show it in the ledger before release.

The [economic controls](AUTONOMOUS-TRADE-ROUTES.md#when-the-trade-dries-up) are a warning. Most routes filled up after one unused delivery. With use and finite funds, Gantry afforded 28 spikes and 27 oil loads. Marrowstye afforded seven salt deliveries. Calling town restock every cycle added **528 drams per world**. A good simulation can explain a stoppage and recover through ordinary work without a visit.

### Why Tally stops buying

Begin with room to finance one unresolved exchange. Tally commits that allowance when it orders a ration and follows the actual ration to Wellmeet and the salt back. An empty shelf while the carrier is away gives no reason to buy another ration. A late return keeps the allowance tied up. Receipt of the salt or an authorized settlement of the loss closes the exchange. A cancellation before collection can release the unused commitment. If the salt arrives but Intake cannot pay, Tally also needs room for unsold salt before buying again.

At the chosen Wellmeet counter, establish the actual opening salt purse without a player visit. Leave enough for existing promises and the protected ballast exchange. Only the excess can trade. A player arriving or reopening a shop must never become the source of the next shipment. Continued barter needs real salt production or purchases.

### Protect the stories already in town

| Existing place or concern | What freight may change | What stays in the player's hands |
|---|---|---|
| [Quillhold](../../Assets/Resources/Content/Data/Concerns/Quillhold.json) | Before restoration, commercial oil can serve ordinary lamps or retail. After `Quillhold.DesksLit`, a funded extra evening batch can support more copying or ink work. | Three measures of bottled or settled oil, or the First Account reading, still resolve the authored concern. Preserve the grimoire benefit and three ink vials for the lit desks. An independently earned fourth vial may travel. Entry grants cannot supply exports. |
| [Sill](../../Assets/Resources/Content/Data/Concerns/Sill.json) | Observe the well, firebox and actual food output. Grain or meal orders may change. | The Bitter Well's filtration and Concord choices, oven repair, watch lantern and bridge-money dispute retain their own objectives. |
| [Gantry](../../Assets/Resources/Content/Data/Concerns/Gantry.json) | A clerk has reason to care about damaged seals and manifest discrepancies. | The Sixth Crate remains a choice about the count. Preserve the manifest-gated salt consignment and guest-cloth actions. |
| [Tally](../../Assets/Resources/Content/Data/Concerns/Tally.json) | Trading partners can discuss the farmer and the condition of the road. | An Outstanding Account still needs the player's reply or 25-dram settlement. A ration invoice cannot clear that debt. |
| [Wellmeet](../../Assets/Resources/Content/Data/Concerns/Wellmeet.json) | Use the consenting merchant or quartermaster's ordinary salt and the law at a protected stop. | Preserve Under the Cloth, its choices and the separate four-measure ballast demand. |
| [Marrowstye](../../Assets/Resources/Content/Data/Concerns/Marrowstye.json) and [Tine](../../Assets/Resources/Content/Data/Concerns/Tine.json) | Respect Intake records and weir-dependent stock. | Keep The Disused Wing, rebuilding or contracting for the weir and the scribe's final copy independent of freight. |

Observe [place conditions](../../Assets/Resources/Content/Data/PlaceConditions.json) and [demands](../../Assets/Resources/Content/Data/PlaceDemands.json) at the point of use. Preserve all special stock, project progress, temporary fixes, permanent benefits and alternate ways to finish. NPC business alone never starts a player quest, files a report on the player's behalf or earns the player skills, XP or reputation.

Keep [regional supply and recovery jobs](../../Assets/Scripts/Gameplay/World/RegionalSituations.cs) distinct too. Gantry wants two units of Emberwheat for its existing job. Delivering seeds or ordinary oil cannot meet it. Protect Orrit's and Cinderhold's iron orders and the actual stranded oil and filter-sand consignments at Sumphold and Wellmeet. A passing worker can tell the player about a problem without claiming the reward.

## When a trip goes wrong

An incident starts with a real cause and ends when a person or a business deals with it. Keep the state of the goods, the condition of the worker and what the town knows separate. A late worker can be alive and safe. A recovered parcel can belong to a dead worker's employer.

| Cause | Autonomous response | What the player might find |
|---|---|---|
| A landing is blocked or a bridge fails | Wait, verify a way around, return with the goods if necessary. Seek a repair or fund an alternate stop. | Travelers waiting at the bank, an old sign and a fresh request for timber or labor. |
| A worker is hurt or overdue | Take cover, use permitted supplies, send word. When a due window passes, the sponsor asks at the last known stop and may pay for a search. | A named person recovering at a real shelter, a family looking for news, a search already underway. |
| Repeated attacks or a nest near the road | Survivors report the location. Delay departures, travel together, hire a guard or suspend that crossing. | A merchant looking for protection, scavenged cargo or a quiet road whose traffic moved away. |
| Relief is late or the warden leaves injured | Once the outgoing guard leaves there is a gap. A sponsor who hears of it can seek a substitute. Someone still has to get there. | A porter waiting at the last shelter, an injured guard asking for a dressing or a paid opening for the rest of the shift. |
| The runners break or the box is shoved off a sled | Check the actual load. If it is too heavy, allow lawful unloading, repair in place or a replacement. Protect existing claims. | Fixing the runners leaves other faults intact. A frozen support may still need thawing. Its weight and the box's contents remain real. |
| A guarded box finally breaks | Leave surviving goods where they spill. Keep any that cannot be placed in a recoverable wreck or another durable holder. Search from the last confirmed sighting. | A detached sled, real salvage and a dispute over ownership. Finding the goods grants no automatic wage. |
| A carrier dies, is robbed or abandons a load | Drop the worker’s own possessions normally. Leave a separate freight box at its real position. Record the loss, preserve earned wages, release unused funds under the terms and organize recovery if affordable. | A body, witness, surviving guard, stolen lot or abandoned pack. Returning the parcel and reporting a death are separate acts. |
| A buyer dies or defaults, or a kitchen stops working | Hold the shipment, seek an authorized successor, renegotiate or return it. Pause dependent orders. | An unexpectedly cheap surplus at the origin, a new buyer or creditors asking who signed. |
| A harvest exceeds local demand | Offer a temporary cheaper lot, buy extra carrying room, preserve it or let it go unused. | A busy kitchen, seasonal work and a reason to choose the longer road home. |

If a box breaks during a handoff, account for the units it actually owned when broken. A bundle still in the worker's pack cannot also spill onto the road. A failed withdrawal cannot put goods back inside a vanished shell. The same goods, remaining claims and wreck should be there when the player returns, until someone moves or resolves them.

Use due windows that include normal rest and the known route. Distinguish **late**, **last seen**, **missing**, **confirmed lost**, **recovered** and **home** in conversation. A paid search consumes real time and labor. Give it a budget, a last confirmed location and an end condition. If the party comes home while a search is underway, recall the search when news reaches it. Never issue a second recovery award or leave an immortal search party.

**Failure is allowed.** A lost load can make a service less frequent, move business to another stop or close one line. Protect essential settlement services and authored outcomes from a chain of missed cosmetic or optional deliveries. An unvisited town should still be playable. A permanent obstruction may require a new source or leave a visible suspension. There is no guaranteed offscreen victory and no rescue quest assigned by default.

## Making a living along the road

A useful building earns traffic because of what someone can do there. Compare the service, price, time, risk and access with the next best stop. Keep the existing journey viable without a player business.

| Player choice | What an NPC requires | Evidence of value |
|---|---|---|
| Walk with a party, guide or escort it | A current agreement if payment is expected, a real threat and protection the employer recognizes | An arrival, a witnessed rescue, a wage under the terms or a refusal if the job has already ended. |
| Hire a Road Warden or join a pooled watch | Select a known section, shifts, duration and spending limit. See the proposed wage, your share, the remaining shortfall and whether anyone can take the job. | Buy a single shift or renew within the agreed cap. Check who served, what you paid and any refund. Stop future renewals while preserving work already booked. |
| Build a shelter, inn, well or kitchen | A reachable permitted resting place, usable cot or shade, clean water or an offered meal, and money to pay | A dated serving, a used bed, a guest's comment and the actual payment. A healthy passerby can keep walking. |
| Run a field clinic, alchemy bench or repair shop | Actual wounds or damage, an available worker, suitable ingredients, skill and time | A consumed dressing, medicine or component and a changed body or item. No repeated payment for the same treatment. |
| Fit a load frame, repair runners or reinforce a freight box | A permitted job, a sound worksite or field tools, actual materials, time and an agreed price | The same box can take more goods or survive a blow. A rival can perform the work if the player is away. A failed repair earns no completion fee. |
| Provide a loading yard | Legal room to stop, set down, approach the opposite side, re-grip, depart or transfer goods | A freight service can use a previously awkward approach. A foot courier can still walk past. |
| Grow food, extract clay or process materials with machinery | An installation that produces the agreed grade and enough free stock in a designated box | A named collection, remaining quantity, money owed and the customer who used the lot. A stopped machine means a smaller pickup. |
| Provide a trading post, guarded warehouse or return load | An accepted order, specific shelf, available room, access, a custodian and any promised guard on duty | The box actually empties or fills. The porter carries the additional weight and may refuse another load. |
| Change the road | A genuine improvement to footing, approach, shelter or crossing, including the ongoing cost of pumping or staffing | Look at turns taken, actual walking time, deliveries and later wear. No special reward for a prescribed build. |
| Compete, intercept or steal | A genuinely better offer, or direct interaction with a physical load and the people guarding it | Lost custom or a missing parcel, witnesses and consequences under the normal rules. No automatic knowledge of the culprit. |

**A small business worth trying first.** Keep [Ressa at Peat Works](HOUSING-DELIVERY.md) as the local example. She works beyond the [measured corridors](TRADE-ROUTE-REVIEW.md). The project has already demonstrated an authorized door for one pickup, an outside box and an offered healing serving or dressing when hurt. Place a second permitted box beside the actual Sill–Quillhold path for that seed. Let a different carrier with a funded order collect a limited quantity of suitable goods there. The order names the box, material, price, pickup interval, worker access, expiry and cancellation policy. A daily visit is a chance to trade. A worker earns a receipt only for the amount actually taken. No stock or closed access means no sale. A later overnight stay might earn one agreed return service.

Allow a porch box with the house locked, one guest door with the workshop shut, or a staffed counter. Permission to enter, sleep, eat, treat an injury, withdraw stock and deposit goods are separate. Revocation blocks future use and allows safe exit. Paid custody already in progress must be settled or returned. No opening private chests, claiming all nearby beds or treating the player's belongings as public reserves.

**Sell each service on its own terms.** A paid dressing uses one supply, applies one treatment and earns one payment together. A refused charge leaves the injury, supply and permission as they were. Ordinary free hospitality still works. A guest can stay overnight while the rest of the world continues normally. A nearby road watch cannot fulfill a warehouse's promise to guard stored goods. If that guard leaves, arrange relief or safe return of deposits.

**Take a relief shift yourself.** Check in at the post and act on ordinary player turns. Alert waiting and authorized assistance can earn pay. Sleeping on the same square, leaving to travel or being unable to serve ends that period of credit. A refused attempt to rest leaves the watch intact. Resume by actually checking in again. Time passing never makes your character patrol or fight for you.

**Supply the watch.** Offer meals, equipment and beds under their own agreements. A guardhouse can bid for a job when it has real staff and authority to offer their time. Close it and existing wages, equipment returns and safe departures still matter. Other providers and NPC hiring can keep the road working.

## Whose rules apply

Layer these policies onto the same people, movement, stock and payment rules. Check the actual employer, current territory, host, cargo and witnesses. A merchant's destination alone proves no affiliation.

Where the player takes a job, quote their pay separately from the NPC wage. Compare its value after supplies, risk and return travel with a real nearby purchase or the materials needed for a repair. A guard job could pay toward better equipment. A recovery job might yield the part that makes a workshop useful. Show the actual reward before acceptance and on receipt.

| Group | Rule to build on | What it could mean on the road |
|---|---|---|
| Saccharine Concord | Accounts, formal carriage, duties, restricted cargo and a defined end to guarantees | Factors price risk, pay for escorts and document a default. Apply the existing checks for unboxed spores, unsealed bodies and things that sing where that contract applies. A guarantee needs a payer and a recovery limit. |
| Tent-Right | Barter, water, cloth, guest-right and obligations to a stranger | A host may protect even an enemy guest. A carrier waits outside, seeks mediation or trades somewhere else. A third-day dispute is a story opportunity, subject to the actual hospitality rules. |
| Palimpsest | Reading, copying, records and the condition of a text | Pay for a dry room and safe passage. A copyist can carry news, a commissioned page or a lead on a book. Reading and learning still require the right action. |
| Rot Choir | Grove law and responsibility for digging or burning | A shortcut that calls for damaging a grove may be unacceptable. An employer can choose a longer path or seek permission. Attribute the act to whoever performed it. |
| Pale Curation | Intake, preservation and identity records | A salt shortage postpones paid work. A body with the wrong record triggers a custody dispute instead of an ordinary sale. Keep this business distinct from the Concord's exclusions. |

Keep the [existing Concord carriage](../../Assets/Scripts/Gameplay/Economy/ConcordCarriage.cs) agreement at its own posts with its own clauses, fees and guarantee. Tally's role as a trading hub does not grant it a carriage desk. Keep [Tent-Right oaths](../../Assets/Scripts/Gameplay/Factions/TentRightOath.cs) and [grove law](../../Assets/Scripts/Gameplay/Factions/GroveLaw.cs) scoped to the actor involved. A player can earn standing for a witnessed intervention. An NPC's decision cannot swear the player's oath or spend their reputation.

## How news travels

Give different people different pieces of the same story.

- **On the road**, a visible worker can tell you their intended stop, what they are willing to sell and the last danger they saw. An injured worker can identify a shelter. Protect private manifests.
- **At a watch post**, distinguish “Wren is due at Dusk” from “I saw Wren at the turn at Dusk.” A pay receipt confirms service. A report about an attack needs its own source. Keep private contributions and distant positions out of public notices.
- **At the counter**, show ordinary stock, expected goods, the last confirmed handoff and a reason for a hold. Let the player ask who saw the worker last. A public wayboard can offer one useful lead.
- **At home**, someone who knows the worker may ask about them. A delivered message can change a line in a family dispute without resolving an authored choice.
- **In the journal**, retain discovered facts with a source, date and confidence. Mark a correction alongside an old rumor. Avoid live tracking of anyone the player cannot see.

A clerk can say *“The salt was due yesterday. Nobody has signed for it.”* A traveler can later say *“I saw her under the west awning after the rain.”* The clerk learns that when someone brings word. Preserve both observations. Two people repeating the same sighting supply one source. A signed receipt supersedes an overdue notice even if the old story reaches town later.

If a warden dies beyond anyone's sight, protection ends there. A distant employer can act on a missed check-in while the cause remains unknown. A message, sound, map mark, public roster, refund or sudden call for a replacement must respect the same limits. A player close enough to hear fighting may have a lead without knowing who fell.

Use local witness records, [WorldRemarks](../../Assets/Scripts/Gameplay/World/WorldRemarks.cs), conversations and [House Drama](../HOUSE-DRAMA-SYSTEM.md) selectively. Reserve the ambient line budget for something recent and nearby. Give an event one identity across retellings, an expiry for stale leads and a separate record of who learned it. Hearsay starts a conversation. Confirmed evidence can support a consequence. Repeated visits, gossip loops and save reloads never multiply awards.

A worker can remember who helped them last winter. Their replacement learns only what reaches them. Let ordinary details fade over the years while retaining unresolved claims, reports still in transit and enough record of settled business to prevent a second payment, reward or counted passage. If another traveler has already completed an open job, close the offer when confirmation arrives.

## Seven days underground

*Illustrative playthrough once recovery, local demand and news are working. This is a proposed sequence, separate from the serial study.*

| Day | Events above ground | Evidence left behind |
|---:|---|---|
| 1 | Sill sends one dried ration around the west bank. Tally accepts it. | Sill has one less ration and a payment. Tally has the reserved unit. |
| 2 | Tally's carrier takes that unit to Wellmeet. The quartermaster accepts the swap. | The ration is in Wellmeet. The salt is in the returning carrier's pack. |
| 3 | A hostile near the return path wounds the carrier. She reaches a permitted shelter and uses a dressing. | One dressing is gone. The host has seen her. Tally has no salt to forward. |
| 4 | The return window passes. Tally holds the next ration purchase and requests news at the last confirmed stop. Marrowstye uses its final unreserved measure. | One search starts. A preservation job waits. The clerk knows the order is late. |
| 5 | Intake raises its next bid within the fee it can earn. A second supplier considers the price. A searcher reaches the shelter. | A new offer exists. The original salt remains with the worker. A backup offer alone creates no second order. |
| 6 | The searcher accompanies the worker home by a safer crossing. Tally accepts the salt and pays the wage once. | The search closes. Tally commits the salt to the onward order. Intake withdraws its backup request when confirmation reaches it. |
| 7 | Marrowstye receives the salt. The player returns to the surface and meets the bandaged carrier. | The job can proceed. The carrier, host and clerk each have a different truthful account. |

If the carrier had died on day three, the story would change at the pack. A searcher could bring it home, someone could steal it, or the town could buy a replacement after writing off the first load. The next day does not silently reset the story.

**Play the week again with wardens.** On day three the incoming warden sees the injured carrier reach the shelter. On the way home the warden tells Tally's merchant. When the search starts it has a better lead. Back above ground, the player can ask the warden about the sighting and hear from the searcher where the trail led. Delay the incoming guard until after the carrier passes and that witness may be absent. The sighting leaves the salt in the carrier's pack and the return wage unpaid.

## What to ship

**First playable test at 22.** Find a familiar porter already underway. Follow them from Sill to Quillhold, learn why they take the bend and see the oil accepted and the ink collected. Spend a week underground. On return, inspect changed stock and dated local receipts the viewer may see. Explain how the next oil and ink were produced, paid for and used. Withhold ink and verify an empty trip home. Leave the lamp concern untouched. The [circuit walkthrough](TRADE-ROUTE-ROADMAP.md#play-one-circuit) starts with one handoff at 19.

**Disruption test at 23–28.** Repeat with the ordinary route blocked. Find the same person adapting, waiting or returning. A witness can redirect someone already searching. Follow an interrupted shipment through a funded response or an explained vacancy.

**First network decision at 34.** Qualify all six services on foot without patrols or player visits. Identify ordinary, disrupted and unsupported openings before observing results. Aim for three distinct lines delivering by day seven in each ordinary opening. Count the barter line when salt reaches Tally. Check every service separately for continued deliveries, replacement stock, actual use and enough income to recur through the [longer trials](TRADE-ROUTE-IMPLEMENTATION.md#milestone-5--six-services). Include recognizable travelers, at least one discoverable turn per viable road, an explanation for delays limited to what the speaker knows and an ordinary way to help or ignore it.

**Independent watch.** Keep the [six-service decision at 34](TRADE-ROUTE-IMPLEMENTATION.md#milestone-5--six-services) independent of patrols. Compare the same approach with no watch, a funded shift, a late arrival and a replacement while the player is away. The [warden plan](TRADE-ROUTE-IMPLEMENTATION.md#road-wardens) should also prove a useful watch away from trade, such as a farm lane.

**Independent freight.** Require [separate evidence](TRADE-ROUTE-CARGO.md#commercial-acceptance) that upgraded equipment improves a recurring paid job over the best feasible alternative and that a stranding can resolve without the player. If hand carriage always wins, keep useful local hauling, repairs and workshop comparisons available while intertown hauling stays off.

**Where the two meet.** After C15 and W15, [test a hauler from another service](TRADE-ROUTE-84-REVIEW.md#one-end-to-end-test-of-composition) detouring onto a watched stretch during relief. A warden can assist without opening the locked box. Intervention might prevent a blow. The same blow against the same equipment has the same result whoever paid for the watch. Compare absent, present and delayed relief. Require this proof wherever the two could meet before enabling both. Cover the whole world if detours make overlap unpredictable.

**Expansion.** Add optional stops and agreements, distinctive parties, reports and long-term wear in that order. Morrowfast–Cinderhold must earn a place through repeatable supply, real demand, a safe approach and something distinctive for the player to learn or change. Remove the new customer or crossing and the original services still work where conditions allow. The [84-iteration roadmap](TRADE-ROUTE-ROADMAP.md) connects the three tracks.

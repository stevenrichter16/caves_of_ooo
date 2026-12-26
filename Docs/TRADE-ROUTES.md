# Trade routes

For the current game, see [how renewable trade works](DesignLab/TRADE-ROUTE-RENEWAL.md),
[how to participate](Verification/AutonomousTrade/README.md#play-it) and the
[ten-year results](Verification/AutonomousTrade/Renewal/Decade/README.md).

November 29, 2026. Architecture proposal for physical trade between
settlements and field fittings. The working foundations below describe
the current game. Each later milestone states what remains proposed.

For recurring trade that runs while the player is away, see the
[next-agent handoff](DesignLab/TRADE-ROUTE-HANDOFF.md),
[roadmap and dependencies](DesignLab/TRADE-ROUTE-ROADMAP.md),
[autonomous trade design](DesignLab/TRADE-ROUTE-DESIGN.md),
[composable architecture](DesignLab/TRADE-ROUTE-COMPOSITION.md),
[Road Wardens and shared patrol shifts](DesignLab/TRADE-ROUTE-WARDENS.md),
[sled and movable container upgrades](DesignLab/TRADE-ROUTE-CARGO.md),
[implementation plan for trade, cargo and patrols](DesignLab/TRADE-ROUTE-IMPLEMENTATION.md),
[84-iteration review and resolution checks](DesignLab/TRADE-ROUTE-84-REVIEW.md)
and [isolated six-route study](DesignLab/AUTONOMOUS-TRADE-ROUTES.md).

A traveler can also carry a fitting’s output to a supply customer in person. At the counter, the request shows how much of the order is already in the pack and what the customer pays on delivery. A piece of ore screened from Cinderhold pump washings earned 24 drams and one fire clay at Orrit’s rope shop. Ordinary trade offered six drams. [The same ore at the same counter](Verification/MachineSystems/PumpOreRequest20261213/README.md)

## What the player would do

Find a real customer, a valuable source or a useful place to leave supplies.
A peat cutter may need lining clay. A traveler might want dry food waiting
on the other side of a crossing. Walk the approaches, then decide what is
worth building. Use a dry detour, clear a shorter crossing, fit a guard at
the loading point, or stock an optional stop. Smaller lots, direct carrying,
ordinary shop trade and existing freight services stay useful choices.

A route gives each place a reason to revisit it. A stop has stock you can
inspect. A buyer comes from somewhere and takes the load somewhere useful.
You can see whether an improvement let the carrier take a shorter path,
whether a delay left the parcel at the last confirmed place, or whether the
sale added a specific item to a shop or paid for a repair. The most useful
route depends on the goods, the carrier, and the ground in that playthrough.

## What already works

A hurt porter can eat the traveler’s raw catch immediately or a stronger roasted serving. The camp box quotes the same healing range before the player sets a portion aside for a named worker. The worker carries on with the booked goods. [Mira’s catch and Sella’s payment](Verification/MachineSystems/MiraCatchChoice20261213/README.md)

Merchant pickup offers show the exact cargo, buyer and price on the
action. The selected offer shows the two estimated legs, who funds the
fare and where to collect after delivery. Daily offers show the current
lot and walk alongside the minimum per unit and first dawn check. The
porter rechecks at dispatch. Ressa’s distinct clay sale makes payment
available at pickup and shows both collection locations and any guard
requirement before booking.

For an installed camp box, the porter tries the nearest reachable side
first. If the loaded walk from there fails, they check other sides of
the same box. The quote keeps the chosen loading square and both legs
are checked again when the order is booked. A daily agreement quotes
its longer loaded allowance separately. The usual ground, access and
carrying limits apply to every route.

An installed box used for a booked merchant or Peat Works pickup shows
the seller where the goods are and whether payment is held or ready.
The same status is available at the merchant or the cutters' notice.
If the seller is standing on a visible loading square, the status asks
them to step aside. While a daily pickup is underway, the new price held
and any uncollected payment from earlier trips appear on separate lines.
Brinna and Sella release payment when they receive the goods. Ressa
releases it as soon as she takes the clay and the seller can collect at
the cutters' notice while Ressa walks back to the rig.

| Foundation | Verified scope | Where it fits |
| --- | --- | --- |
| Hired local freight | At Gleaners’, a real porter takes the selected box and its contents from an exact loading point to a receiving shelf. The quote fixes the fare and checks the worker’s actual capacity and a short walking route. Pickup and receipt release payment in stages. Travel away pauses the worker with the cargo and escrow intact. | Reuse booking, custody, carrier movement and settlement. The current service uses one active order at a loading marker and a bounded same-zone route. [Local hire](Verification/MachineSystems/LocalPorter20261125/README.md) · [Departure and return](Verification/MachineSystems/PorterAwayLifecycle20261126/README.md) |
| NPC shipments and search | A Wayside supplier paid a real porter. The exact clay reached Orven’s trade inventory. An overdue porter can be seen and reported. Orven actually turned back to check a reported location and resumed his search. | Reuse funded demand, witnessable carriers, receiver intake and overdue cases. Wayside is an authored local example. [Wayside cargo and receipt](Verification/MachineSystems/PorterCausalTrace20261125/README.md) · [Firsthand report](Verification/MachineSystems/WaysideLivingPlayerWitness20261126/README.md) |
| Field buyers and repair demand | At Gleaners’ and Peat Works, an actual buyer pays 16 drams once for a compatible measure of clay from the exact box. The worker walks both legs and the clay can serve the original repair. In Peat Works, the player can move the booked loading square beside the same still and box while preserving the order. | These are finite, local repair orders. Reuse exact stock, funding, destination and the option to carry the goods yourself. [Gleaners’ well](Verification/MachineSystems/GleanersPaidBuyer20261129/README.md) · [Peat Works payment and repair](Verification/MachineSystems/PeatWorksPaidClay20261129/README.md) · [Move the booked landing](Verification/MachineSystems/MoveBookedLanding20261129/README.md) |
| Real paths and equipment | A Peat Works pump opened a wet crossing and Ressa used it on both legs. At Gleaners’, grit on a loose oil film let a loaded porter take the previously blocked next step. The porter later delivered the same cargo. Ressa and local porters also have a scoped equipment handover at their posts. | Route work uses physical footing, obstacles, carrier capacity and live eligibility. Clothing and armor are real items with weight and slot costs. [Drained crossing](Verification/MachineSystems/PeatWorksOpenedCrossing20261129/README.md) · [Grit under a loaded porter](Verification/MachineSystems/PorterGritFooting20261128/README.md) · [Carrier equipment](Verification/MachineSystems/CarrierOutfitRecipeBook20261129/README.md) |
| Field production, loading and caches | Installed camp kit has placement and exact contents. A still can bake finite mire into useful stock. An owned trap and adjacent box can stage a catch in one action with the same debit as hand collection. Stump play kept one perch in the box through Continue. | The same box can serve as an ordinary cache. A booking or specific supply permission needs its own authority. The Stump ledge has no qualified local fish buyer yet. [Still and pickup draft](Verification/MachineSystems/PeatStillPickup20261129/README.md) · [Stump cache](Verification/MachineSystems/TrapToBox20261129/README.md) |
| Fitting defense | With an assigned frame, the Causeway intake can stop an existing maw-toad’s committed bite. A box’s frame can reach a required loading square, and a fitted spare can take over without clearing the site or the booked order. | Fitting coverage, the loading square, and the carrier’s travel safety must each be checked. Current defense receipts cover specific local contacts. Site-wide guarantees and away resolution remain to be qualified. [Causeway contact](Verification/MachineSystems/CausewayMawReaction20261129/README.md) · [Guard switch and pickup](Verification/MachineSystems/SwitchFieldGuard20261129/README.md) |
| Market supply and longer services | Farmers, armorers, weapon merchants and several other vendor profiles have staples and timed special lots. At Gantry, entering the manifest opened one scheduled Wellmeet pale-salt import in the existing shop. Established Concord freight transported a real sealed satchel between Cinderhold and the Last Counter on the saved clock. | Keep ordinary market stock, scheduled consignment, and physical carrier cargo distinct. Gantry proves a stock schedule driven by a project. Concord proves paid inter-post custody and collection. Neither is evidence of a visible carrier taking a player-designed inter-zone route. [Vendor profiles](../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs) · [Gantry import](Verification/MachineSystems/GantryCaravanStock20261128/README.md) · [Concord carriage](Verification/MachineSystems/PackedConcordFreight20261126/README.md) |

In newly generated Cinderhold, Brinna can pay a local porter to pick up
a stack of fire-moss from an owned camp box. The porter takes the exact
goods and leaves the fitting. Brinna's workshop can use a unit from
the delivered stack in its next daily weapon lot. The same buyer
accepts hand sales and the same moss can be used independently.
The route uses current local footing. A daily agreement can repeat
this same pickup from the agreed box. A scheduled visit requires
eligible stock, workshop room, funds and a currently usable local
route. The first eligible departure is at dawn. Missed days do
not accumulate, and the agreement only checks while the local
zone is active.
[Weapon merchant pickup](MACHINE-WEAPON-MERCHANT-SUPPLY.md#a-paid-pickup-from-a-camp-box)

Native Cinderhold play verified the first scheduled carriage, saved payout
and special-stock result. The stocked dawn retry exposed a 52-step return
that exceeded the old local cap of 32. Daily agreements can now look up
to 64 steps from the box to the buyer along the normal checked routes.
The agreed range is stored on the active delivery, so cancelling future
pickups lets the funded trip finish. One-off and public handoffs stay
within their usual range.

The Cinderhold noticeboard identifies one workshop loading verge.
A player can place their own camp box on the marked grass while the
bound buyer and porter are present in town. The square is west of the
well apron. The usual placement checks still apply. A saved agreement
keeps its original box placement identity until the seller rebooks.
[Native placement and a paid daily pickup](Verification/MachineSystems/CinderholdWorkshopVerge20261130/README.md)

A proposed receiving point would let a buyer and a carrier agree on a
stable local handoff. The booking must preview which point is staffed
or accepts authorized storage. If the receiver is absent or the walk is
unsafe, the order should state where it is waiting and why. A payment
requires real authorized receipt. Reuse the exact lot, saved agreement
and ordinary path checks at that point.
[Native Cinderhold trade and saved custody](Verification/MachineSystems/BrinnaDailyPickup20261130/README.md)

Sella at The Second Bowl buys lake perch through ordinary trade. With
raw stock and room for one serving, she takes it to the outdoor stove
and roasts it for her shop. The same clear-footing rules used by local
freight govern the approach. Obstruction leaves the fish in her stock.
Hand-carry links the Stump catch to the shop.

The west bridge loading point also accepts one carried stack of up to
three lake perch. The sign stands off the bridge lane on the east bank.
Sella sets aside the sale price and Mira Reed’s fare at handoff. The sign
holds the exact stack until Mira reaches it. Opening one safe lane is
enough for her to cross. If both lanes close, the load can wait, or the
seller can cancel and recover the fish at the sign before collection.
Mira delivers to Sella’s actual stock and returns by way of the loading
point if the direct homeward walk is too long. Sella releases payment
after receipt. The ordinary West Bank produce order shares Mira’s time
and keeps its own stock and payment. Direct fish sales remain available.
[Native west bridge handoff](Verification/MachineSystems/SecondBowlBridgeHandoff20261130/README.md)

### West bridge storage verge

An ordinary camp box can stand on the dry verge at (26,17), two steps
south of the public loading sign. The route lanes stay open. Placement
still checks the ground, clearance and camp limits. The sign and exact
local roles must be present for new placements and bookings.

Sella can quote one paid collection of up to three lake perch from the
placed box. The seller uses ordinary storage and speaks to Sella to book.
Mira's existing single order, fare, escrow and cargo reservations apply
to either source. While she works Pell's order, the box cannot be booked.
Cancellation at the public sign applies to its own handoff. The buyer
can cancel collection from either source. A change of footing between
booking and collection can still delay the same trip.

The player can also carry the fish to Sella or send it from the sign.
Stocking the box and arranging the trip are separate actions. The
Mac run quoted 41 steps, with Sella paying Mira seven drams. The fish
made one serving at the shop's stove. This is a one-off local purchase.
[Boxed perch, collection and payout](Verification/MachineSystems/SecondBowlCampBox20261130/README.md)

The gold mark southwest of Pell’s counter gives the player another place
to leave a box for Sella. Mira can carry the perch across the actual
bridge. The original sign and east-bank box keep their existing service.
For a west-bank box, if the closest loading stance has no eligible onward
walk, the quote tries other adjacent stances under the same limit of 32
steps per leg. Booking keeps the exact stance and the regular fare. When
Mira has delivered the fish, Pell’s separate offer can use her on the
east side to carry a hearthbulb west. Each buyer keeps their own budget,
goods and receipt.
[Two loads through the same bridge lane](Verification/MachineSystems/MorrowfastSharedBridge20261130/README.md)

#### A clear walk for boxed fish

Sella's existing local purchase gives the Stump catch a known use at
The Second Bowl. A traveler still has to carry a Stump catch to
Morrowfast before hand sale, public handoff or collection from a town
verge. Mira's local route starts inside Morrowfast. The fishing ledge
has no qualified buyer or carrier connection of its own.

At a permitted verge, a player can have one eligible stack in the box
and still leave Mira without a path. If one side of the box offers an
otherwise usable walk, Mira can quote it. An eligible offer takes
precedence over a refusal for a blocked approach. With no usable side,
the disabled row distinguishes the walk to the box from the walk
carrying the goods to the buyer. The public handoff and longer daily
return use their usual rules.

Sella offers two empty tonic flasks in a fresh shop and on a normal
low-stock refill. The authored shop table and the manual opening
stock agree. Old saves keep the shelf they already have until normal
restocking occurs.
[Blocked and reopened pickup, shop refill and purchase](Verification/MachineSystems/SecondBowlPickupReader20261201/README.md)

### Packing a one-measure bill

Screened clay can come in pairs. The Gleaners' steward needs one measure
to finish the well's material bill. Use **Pack one measure** on the empty
sale box. It takes one from a directly carried pair of fire clay or
prepared lining clay. The other measure stays in the pack. Book at the
loading marker, then collect payment there after the steward takes the
exact box. The player can also split a stack by hand or carry the
materials to the well for a direct repair.
[Native sale, return and water draw](Verification/MachineSystems/GleanersPackOne20261130/README.md)

**Different fittings can supply one bill.** The Peat Works strainer
produces ordinary bottled lamp oil. The Slip warden and Quillhold copyists
can combine those bottles with measured oil from one carried flask.
The player can also bring the whole bill in either form. Both settlements
use their existing lamp conditions when the physical bill is filled.

At Gleaners’, opening a wall cut a tested trip from 25 to 23 steps and its
fare from eight to seven drams. A hostile encounter on that trip killed the
porter and spilled the exact cargo. The six unearned drams were refunded.
A separate clear run completed delivery. This gives route work an actual
effect on both the quote and the walk, with a reason to assess the rest of
the route. [Gleaners’ crossing and loss](Verification/MachineSystems/PorterCrossing20261125/README.md)

## How the pieces fit

### Places and paths

A route connects specific places with a reason to use them. A buyer’s post,
a field box, a freight counter, and a service stop can join the same route.
Register the exact fitting or receiving point and its accessible standing
square. A route remembers intended stops and known crossings. Each carrier
finds its current walk between them under its own movement and load rules.
The route stays recognizable when a short path closes and the carrier takes
an agreed alternate. Two routes may share a bridge, a stop or a road. A
repair there changes the ground for everyone who can use the result.

Local hired freight already uses breadth-first search. The worker
considers cardinal steps in north, east, south, west order and finds a
clear approach within 32 steps. The ordinary booking counts each allowed
step equally. Its carrier checks the live route each loaded turn and can
find a detour. Each booking quotes a fare from its own length and the
same parcel weight. Roads and bridges get their value through the actual
movement they enable.
[Local route implementation](../Assets/Scripts/Gameplay/AI/LocalPorterPart.cs)

#### Terrain and route costs

Porter planning needs to distinguish what cannot be crossed, what may
harm the traveler, and what simply takes longer. Use the movement and
contact systems as the source of those distinctions. An intact deck gives
footing above water. Shallow mud that slows a loaded walker should add
time. Loose oil adds a slipping risk that grit can change. An ordinary
puddle, decoration or harmless terrain change has no extra cost unless
it affects that actor’s movement. A missing deck, sealed door or
insufficient clearance closes the step.

The first footing distinction uses existing movement and contact rules.
A short-lived, ownerless fresh-water film on firm ground takes the same
step as a dry square. Jet Blast can leave that film. A maintained source,
permanent water, an actual pool, or active charge still calls for the
existing safe approach. Loading spots that require a dry surface keep
their own placement check. Grit only helps when a slippery layer is
present.
[Loaded footing verification](Verification/MachineSystems/PorterShallowFooting20261129/README.md)

The local hire quote can show how long the clear walk takes at the
porter's current loaded pace. It uses the scheduler's Speed and the
same carry modifiers that apply at pickup. The route is still chosen by
steps. An armor piece's actual Speed modifier can affect walking time.
Boxed weight affects carrying room and fare. The walking estimate is in
normal-speed turns and covers the walking leg. Pickup, handover and any
pauses take their own time. The fare follows the agreed steps and load.
[Gleaners pace verification](Verification/MachineSystems/PorterPaceQuote20261129/README.md)

Safe rough ground can now carry a walking cost. A short patch of soft
peat appears south of the firm track at newly generated Peat Works.
The nearby track and duckboards remain open. A voluntary step onto
the peat takes 15 ticks at normal speed. Firm ground takes 10. The
same cost applies to a porter taking that step with cargo. Quotes
include the current visible footing along the quoted walk. The fare
and ordinary shortest-clear-walk fallback still use steps. Unknown
footing stays out of the quote.

#### Ressa’s clay pickup over soft peat

The two ways to book this local sale use the same existing 16-dram
payment and exact box. The standard walk follows the clear route. A
saved outbound walk can go around the softer ground and still reach
the same dry landing. Ressa chooses a clear return to the rig after
loading. The booking quote uses the porter’s existing walking
estimate for both legs. Visible footing adds its actual effort, rounded
at the end of each leg using Ressa’s current pace and the loaded pace for
the return. The estimate covers walking time. Pickup, stops and later
obstructions affect actual arrival.

The Mac baseline reached the generated six-square soft patch and
installed a supplied still and box on the dry south side. The player
put one supplied clay measure in the box and saved a firm approach.
Both offers paid 16 drams. The original quote showed 13 steps out for
the standard route and about 15 for the recorded approach, with 13
steps back on both. The new quote showed 14 and 16 walking turns out,
respectively, and 14 walking turns back. The saved approach used the
recorded west point and crossed some of the same soft peat. In matched
replays Ressa took the exact clay from the same box, returned with it
and paid once on each route.
[Mac playtest](Verification/MachineSystems/RessaSoftRoute20261201/README.md)

#### Where a route comes from

The paid local loading marker offers three route sources. The standard
hire remains the first choice and uses the existing live pathfinder. To
use your own walk, record it in the Route Journal from near the porter
to a square beside the receiving shelf. Return to the marker and choose
the named walk when its approach is clear. The route must fit this local
job's 32-step limit.

After walking the same standard delivery twice, a porter can offer that
remembered walk. The memory belongs to that porter and that post and
shelf. It records actual loaded steps and only learns on completed
deliveries. A guided booking saves a copy of the course with the order.
It can detour locally around an obstacle, keeps required visits in order,
and waits when it cannot recover the walk. Falling back to a standard
return is available when the player cancels. Orders booked in the earlier
faster-walk build can still finish under their original terms.

For the Peat Works clay order, record a walk from near Ressa to the exact
planned loading square. Choose the named approach when you book the sale.
Required visits stay part of the appointment and Ressa can rejoin around
small obstacles. Guard coverage, the reserved clay and the 16-dram payout
still apply. Ressa uses her standard route for the return. Moving a booked
loading square explicitly switches her to the standard approach to the
new spot while retaining the cargo, payment and deadline.

Qualify the change with intact versus missing bridge support, adjacent
harmless versus dangerous water, and a short slow approach versus a
longer easy one. Include light and heavy loads, a compatible protection
or treatment, and a mid-trip change. The reader, quote, and actual walk
should agree about what the change did.

Morrowfast’s western footbridge supports six cells over the river. An
intact deck lets a walker or loaded porter cross dry. The footing rule
reads the live bridge and leaves the underlying pools in place. Exposed
pools, independent spills, obstacles and other hazards still affect the
crossing. A partial view of the bridge cannot certify an unseen anchor.
The controlled clay-delivery fixture uses the existing local porter
service. An ordinary Morrowfast freight service is a separate slice.
[Bridge footing verification](Verification/MachineSystems/MorrowfastBridgeFooting20261129/README.md)

#### Registering and sharing a route

**Walk and record is the primary way to register a route.** Start recording
at the pickup, walk the intended course, and name and save it at the
drop-off. The recording continues across ordinary chunk boundaries and
keeps the course within each chunk. It can describe a path that bends
around a bank, doubles back to a gate, or follows a straight cleared lane.
The review shows the course and lets the player mark the few waypoints
that matter, such as a particular bridge or an authorized supply stop.
Those points are required only when the player marks them. A one-off
hire remains available without recording a route.

**Use ordinary pathfinding when the payer selects no saved route.** For
a same-zone job, the existing bounded breadth-first search finds the
shortest clear walk to the agreed handover. The porter starts each
recheck from their current position and follows the existing pause
policy if the way closes. For future cross-zone jobs, the default
planner first needs real, eligible chunk transitions, then plans each
local leg with the same fallback. Keep the unsaved-route option when
terrain-aware pathfinding is introduced.

Keep the observed walk and the ordered chunk transitions as the route’s
reference. The porter plans their own legal steps along that course.
If the display simplifies the walk, preserve the winding stretches
that make it useful and keep the actual traversed connection between
chunks. A gap caused by a teleport or other unrecorded passage needs
an explicit connection before it can be quoted as a continuous walk.
The recorded course expresses where the player wants to go. The route
quote checks what that carrier can do with their actual load and gear.

**Allow small safe detours automatically.** If a cart blocks the lane
or a creature occupies the route, the porter can skirt it and rejoin
the course ahead of the obstruction. They check the actual ground,
load clearance and observed danger. A local bypass must keep required
stops in order and respect the agreed crossing. If the only alternative
is a larger diversion, follow the permission agreed at booking. When
there is no safe allowed bypass, the porter waits somewhere safe or
returns with the parcel under the agreement. The delivery status shows
the last confirmed place, the known reason and what the porter is doing.

Clearing an obstruction or draining a flooded bank can make a more direct
course worth taking. The player can re-record just that stretch and
compare the revised route with the original using the same carrier and
load. Selecting a saved route at booking records its agreed version and
permissions with the shipment. Edits apply to later quotes. The player
and carrier can explicitly agree to revise a current shipment.

Choosing known endpoints at a counter, editing waypoints on a map and
naming landmarks in the world remain useful complementary options. They
can help adjust a recorded route or give instructions for a familiar
short job. Supplies at any stop still need their own access permission.

For the Morrowfast pilot, use the surveyed **Allotment to west-bank
counter** lane as the first route to record. Qualify a winding approach
across a boundary, a cart that the porter walks around, and a brief
wildlife obstruction. Include a comparison where the required crossing
closes and the carrier waits or returns with the same parcel. Save and
Continue during a detour and after a blocked crossing to verify the route
and order stay intact. Then compare a direct route the player opened.

Use **F4** or **Character → Route journal** to start a recording. Walk to
the destination. Open the journal at a stop to mark that visit as required.
At the destination, choose **Finish and name this route**. You can review
or remove a saved walk from the same journal. Continue restores the draft
or finished route. Repeated visits to a square keep their own marks.
[Route journal verification](Verification/MachineSystems/RouteJournal20261129/README.md)

The displayed step count includes walking and ordinary crossings. The
journal labels the map square separately from the local tile. A trip via
the world map interrupts the walk. You can still keep the record, but
a porter cannot follow a path with gaps.

The journal records successful walking inputs and stores both ends of an
ordinary chunk crossing before the transition autosave. If the matching
arrival is blocked, it records the actual landing and flags the gap. A
vault, lift or other relocation also leaves a gap where normal walking
stops. Waiting and refused steps add no points. The recording shows where
the player walked. Carrier quotes assess footing, load and eligibility
independently of the journal.

Wild sites come from the actual generated world. Candidate routes need
reachable entrances, room for their intended load, and a useful destination.
Different seeds can put a stop on a different bank or make another route a
better investment. Keep established settlement entrances and ordinary
travel intact. Vary crossings, movable obstacles, local materials, and
which improvements pay off. Compare a shorter wet crossing and a longer
dry leg for the actual traveler and load. A wet season can expose a finite
deposit and create a new pickup opportunity. Demand accepts compatible
results regardless of which tool made them possible.

At the offer, show known approaches, estimated travel, capacity and the
first known obstacle. At a field fitting, show stock, loading access and
observed defense coverage. Use a route list or map to keep discovered stops,
named carriers and the last confirmed event together. An overdue reader can
show where the carrier was last seen and when. Exact unseen creature
positions and undiscovered shortcuts stay unknown.

### Responsibilities and saved authority

| Responsibility | What it owns | What it reads or publishes |
| --- | --- | --- |
| Route and service points | Known places, allowed stops, route preferences and the current version of the plan | Reads world access. Quotes possible legs and the reason for a pause. Keeps computed paths disposable. |
| Carrier | Actual actor, gear, load allowance, movement, and the actor’s current needs and goals | Reads booked work. Walks, waits, seeks safety or uses an authorized stop through ordinary rules. |
| Source and receiver | Exact goods in physical custody, compatible grades, useful demand, finite budgets and storage capacity | Quote supply and acceptance. Commit only the actual transfer. A shop or project records the received unit. |
| Shipment | Agreed terms, reserved lot, escrow, expected date, last confirmed custody and phase | Advances only on a committed pickup, handover, return or loss. Publishes the receipt once. |
| Cache and resupply | Installed container, actual contents and player-granted access to selected supplies | Shares normal placement and transfer rules. A private cache can exist without a route. |
| Site protection | Exact enrolled assets, valid responses and a saved incident outcome | Reads physical coverage and presents a reason when coverage falls short. The route has its own movement and safety checks. |

The contract should be reusable across porter work and buyer collections.
Keep the current ledgers as the authority for existing bookings. Share the
small operations they repeat when a second live use establishes the same
rules. A map entry, NPC goal, merchant menu and shipment reader all read the
committed state of one order. The order owns the delivery clock and the
cargo has one physical custodian at a time.

### Cargo, payment and stock

The offer names the goods and quantity, the compatible grade, the source,
the receiving place, the carrier, the payment trigger and the return terms.
It shows the expected date if the agreement has one. Quote the route for
the actual load and gear. Heavy equipment may improve protection while
reducing available carrying weight. A smaller lot or another carrier can
make the same order workable.

Preserve existing payment terms. A local porter earns one dram at pickup
and the balance on delivery. Ressa’s pickup earns the full seller payout,
even if her return later fails. At Wayside, Orven takes the received clay
into his trade inventory after the porter has been paid at the shelf.
For recurring business, each new order needs finite available funds and
real demand from stock use, a project or a useful stock deficit.

Reserve one real lot and one real budget together. A route plan alone does
not reserve goods. At pickup, the original stock moves from the containing
object to the carrier, or into the existing freight service if that is the
chosen leg. At delivery, the exact receiver must accept it. A repair can
consume it once, a cook can use it in a meal, or a shop can add the real
units to sale stock. Keep merchant intake and retail sale receipts
distinct. Each payment follows its own agreed trigger. A scheduled special
lot is an independent supply rule. Use existing inventory transaction
boundaries to check participants when a transfer commits. A retry or
Continue can replay a reader, and committed outcomes are applied once.

Record a quote, booking, pickup and receipt as separate events. While the
order is active, a delay can attach to either leg and carry its current
reason. Cancellation before pickup releases the lot and unearned funds.
After pickup, a returning carrier, a recovered load or a confirmed loss
settles according to the agreed terms. A detour or loading-point change
keeps the original funding, custody and deadline unless the parties
explicitly book new terms.

### Optional stops and personal caches

A cache is ordinary storage at a memorable place. The player can leave a
spare tool, empty flask, treatment, or food for a trip they expect to make.
To serve a carrier, grant permission for a defined kind and quantity of
supplies at that exact stop for that worker or order. A carrier can only
take a useful, available unit within reach of its standing square. Commit
the supply debit and its effect together. Keep private holdings and booked
cargo out of the supply offer. Give the player a normal view of what is
left and keep manual use of their own stock. Town stops require an
authorized fixture under the local placement rules.

A working porter can now eat one meal the player set aside in their standing camp box. Open the box to store a healing meal, then use its interaction menu to choose the serving and worker. A hurt worker on an active delivery can spend a turn eating it from an adjacent cell. Moving the box or replacing the selected food invalidates the offer. Other contents remain private. A dated note at the box records what the worker took. The traveler can withdraw an unused offer. [Cinderhold playtest](Verification/WorkshopShift-2026-12-13/README.md#leave-supper-for-a-working-porter)

A traveler carrying a healing tonic can also treat an injured porter in
person and keep the empty flask for brewing. In Cinderhold, Brinna's
porter recovered 15 HP on his loaded return trip. After Continue he
delivered the fire-moss and the seller collected seven drams.
[First aid on the route](Verification/MachineSystems/CareVessel20261213/README.md)

Use stops when they change the route. A stop might let a worker treat a
slippery doorstep, reach a conventional supply they already use, or wait
in a better place while a crossing opens. Keep the route usable when a
carrier has sufficient supplies or can take a detour. A depleted stop can
change the live choice without making every settlement depend on constant
refills. Water should use actual actor exposure and finite relief. The
current Beating exposure clock tracks the player, and idle NPC well visits
end beside the water. A visible carrier thirst loop needs its own
qualification. A later medicine cache can reuse the finite dose and actual
HP change already verified when the player treated Kesset. Taking medicine from an authorized cache still needs separate proof. [Glare clock](../Assets/Scripts/Gameplay/World/BeatingGlareSystem.cs) · [Well visits](../Assets/Scripts/Gameplay/AI/Goals/VisitWaterSourceGoal.cs) · [Civilian treatment](Verification/MachineSystems/SillCivilianAid20261128/README.md)

### Delays, recovery and time away

An obstruction pauses or reroutes the carrier with custody intact. A moved
fitting or changed receiver requires a fresh check at the new standing
square. Payment follows the original contract. A lost carrier can leave
recoverable cargo in the world. The recipient checks an overdue report,
a firsthand sighting, a body or a recovered parcel. Seeing a carrier alive
can change where someone searches and leaves the delivery itself outstanding.

Loaded movement uses real turns and the same movement rules as other
actors. The first adjacent-zone trial should use one known crossing and one
exact handoff of actor and cargo between chunks. A saved crossing state
holds origin custody until destination entry commits. Check destination
access, then update both zone memberships under one crossing receipt. A
blocked entry keeps the original load with its carrier at the edge.
Continue restores the exact carrier and cargo once in their committed
place. Route observations read this state through what the player knows.

Existing local carriers can
pause while away even as the saved game clock advances a separate deadline.
Peat Works allows one game day for pickup. At Wayside an overdue date can
open a search. A later unattended route may advance only
through bounded, known legs on the saved game clock. Store the last
confirmed stop and event receipt. If relevant past conditions cannot be
established, hold the shipment at the last confirmed point. Work completed
while away needs the same custody, debit, receipt and interruption behavior
as loaded work. Long absences and repeated Continue cannot generate a backlog
of payouts or encounters. Use one active leg, bounded search, and relevant
route changes to limit simulation work.

Site protection covers the assets and threat responses that were qualified.
A creature must be present, able to detect a relevant cue and able to reach
a contact before the site resolves an encounter. Reliable protection should
preserve the covered fitting and reserved goods while the player explores.
A secure site can still have a blocked road. Physical loot comes from an
actual defeated creature and follows its ordinary drops.

For settlement character, retain local specialists and terms. Gantry’s
exchange, Tally’s Concord network, Sill’s provisioning, and Sumphold’s peat
work can create different reasons for a trip. The geography and material
culture guide which trades feel ordinary in each place. Local consent and
useful work still govern actual offers. Concord has defined carriage limits.
Tent-Right offers a precedent for guest water as hospitality. A buyer’s
trust could shape who offers regular business as a later optional rule.
[Travel and settlement geography](../Lore/History/02_Geography.md) · [Material culture](../Lore/History/08_MaterialCulture.md) · [Concord carriage contract](../Lore/Codex/06_ConcordCarriageContract.md) · [Tent-Right](../Lore/Factions/07_TentRight.md)

### Future proposal for Choir-backed dispatch

Let a relay send a deliberately entered signal to another discovered,
prepared station over an established branch of the Choir's substrate.
The Choir already responds quickly at individual nodes and deliberates
on much longer timescales. The proposed device gives a connected pair
of nodes a narrow, repeatable use. A station's reader shows the other
known station, whether it can be reached, and which messages it accepts.
Actual message transport between the devices remains a design proposal.
[Choir substrate and timescales](../Lore/Factions/01_RotChoir.md#iii-structure--how-the-choir-decides)

Make the threshold local. A small established branch could carry a few
preset signals. A stronger, stewarded link could carry a short dispatch
and a reply. A town's relationship with the Choir can influence whether
it hosts a relay and who may use it. Coverage follows the prepared
stations and their known link. A disconnected fitting can still post a
notice, hold cargo safely or send a message by runner. Once installed,
ordinary use should avoid a recurring upkeep chore.

Start with one staffed station, one fitting and a request to hold the
next pickup. The player sees a washed-out crossing, sends “hold the next
load,” and gets a reply when the receiver confirms the decision. The relay
receives a message on the sending action. A separate acknowledgement
records the recipient's response on a normal turn. Once a pickup has left,
the next report comes from a real witness or handover. Preserve the courier,
cargo, physical access and the option to tell someone in person. Do not
turn a connection into a source of unseen locations or protected knowledge.

Use a saved dispatch with two explicit endpoints, one known sender, a
report or request and its game tick, and a separate receipt for the reply.
The first comparison should cover a ready link, a missing link, a pickup
that already left, and Continue before the confirmation. Add geography,
permissions and local relay projects only where they create useful choices.

## First complete routes to qualify

### Gleaners’ supply-stop trial

Reference Glade’s loading post has a private supply space. The payer can
leave one carried grit for the current local delivery or reclaim it while
unused. The clay box, buyer’s stock and receiving shelf keep separate
custody. The permission expires with that order.

The first trial still requires a walkable route at booking. The supply
covers a slippery blockage that develops afterward. When the loaded porter
is near the post, try the ordinary route first. If it is blocked, consider
one adjacent slippery step. Spend the grit only
if that step opens a safe bounded walk to the receiving shelf. Applying
it costs the porter one action. On their next turn they recheck footing
and move through the usual rules. Empty, unauthorized, already passable
and still unsafe approaches preserve the supply and the booked cargo.
[Native supply-stop comparison](Verification/MachineSystems/PorterGritStop20261129/README.md)

### Morrowfast’s west-bank receiver

Pell sets aside eight drams for one raw hearthbulb for The Dry Hem.
The player can bring it to the counter at (22,14) or hand it to Mira Reed
on the west bank. Both choices fill the same order. Mira carries the exact
bulb in her pack and takes ordinary walking turns. The counter keeps the
eight drams reserved until she reaches it. When the approach is blocked,
Mira waits with the bulb. The seller can clear the way or take it back
without a fee. A delivered bulb enters the counter’s receiving stock.
[Direct sale and Continue](Verification/MachineSystems/WestBankProduceOrder20261129/README.md) · [Mira’s town delivery](Verification/MachineSystems/WestBankCourier20261129/README.md)

Nell Barrow works beside the original western allotment. Once the counter
is known, the player can give her one carried raw bulb. She walks to
the east edge with that unit in her pack. When she is ready, the player
crosses east beside her. The player takes (79,22) to (0,22) and Nell
takes (79,21) to (0,21). She then walks to Pell’s counter. Mira, Nell
and direct hand delivery share the same bulb order and eight drams.

After booking, speak to Nell again to tell her to go ahead. She crosses on her own turn with the bulb. You can change your mind while she is still in the field. If you follow later, time spent away gives her a head start. On entering town the game checks up to 32 actual steps along her agreed route, stopping at danger or an obstruction. The handoff takes an ordinary turn. If you meet her at Pell’s counter he pays you there. If Nell arrives first, or your purse is full, he keeps the eight drams for you to collect. [Nell leaves ahead of the traveler](Verification/WorkshopShift-2026-12-13/19-nell-leaves-the-field.png)

The exact landing must be open for Nell’s load. The player can still
enter town if Nell’s square is unsafe. She waits back in the field
with the same bulb and the offer remains reserved. The seller can
return, clear the landing and try again, or reclaim the bulb. The
crossing autosave includes her actual position on whichever side
she reached. [Allotment delivery](Verification/MachineSystems/WestBankFieldRun20261129/README.md)

At the allotment, Nell offers the ordinary search and any compatible
saved walk separately. A compatible walk begins within her short
approach distance, crosses the known eastern edge, and ends at the
west-bank counter. The booking copies the chosen walk. Required visits
stay in their recorded order, including repeats to one square. Nell
can take up to four ordinary steps around an obstruction to reach a
nearby point on the walk. A bypass must still visit the next required
square and keep the agreed crossing. If the player's edge cell is itself
required, this paired crossing cannot fulfill that walk. A missing safe
step keeps the same cargo in her pack.
[Saved-walk booking and detour](Verification/MachineSystems/WestBankSavedWalk20261129/README.md)

### The Dry Hem uses the paid bulb

After the sale, the seller can ask Nell or Mira to bring the bought bulb
to the guest warming stove. The runner walks to the counter, takes the
paid unit and carries it to the kitchen. If the guesthouse door is closed,
the runner waits with the bulb. The seller can open the door or ask for
the same raw bulb to go back to Pell’s counter. The original payment
stands either way.

At the working stove the runner cooks the bulb with the ordinary roast
recipe. The seller can take the single serving from the stove and eat it
for healing and temporary cold resistance. Counter stock, the runner’s
load and the serving belong to the same order. Farra’s supper provisions
remain available for their own use. This one purchase draws on Pell’s
original eight drams and makes one meal.
[Kitchen delivery and serving](Verification/MachineSystems/DryHemProduce20261129/README.md)

### A flask stop at Peat Works

Put one empty flask in a separate installed camp box beside a shallow
pool. During Ressa’s booked clay trip, the seller can give her permission
to draw from that specific visible pool. Ressa uses the box only if she
can stand beside both the box and the pool and open a quicker safe walk.
The draw takes one action. The bog mire stays in the same flask and the
next walk checks the exposed square again. The player can withdraw
permission, retrieve the flask or do the work directly. The dry route and
the original clay payment remain available.

The native trial placed the box on the dry inside bank. Ressa drained the
12-unit pool outward, then used the same exposed tile again carrying the
ordered clay. The player kept the filled flask and collected the original
16 drams. The purchased clay repaired the existing rig. A filled flask of
bog mire also matches the existing still’s clay input.
[Drained crossing used by Ressa](Verification/MachineSystems/PeatWorksOpenedCrossing20261129/README.md) · [Stocked stop and dry comparison](Verification/MachineSystems/PeatWorksSupply20261129/README.md)

### Route acceptance sequence

1. **One existing load and one optional stop.** The Gleaners’ trial
   verifies that a loaded worker can use one authorized dose on a blocked
   step and deliver the same parcel after Continue. The player can treat
   the step personally, use a dry alternative or carry the load. Qualify
   a naturally occurring blockage before relying on this intervention in
   a wider route.
2. **One adjacent-zone crossing.** Nell physically crosses between the
   western allotment and Morrowfast with the earned bulb in her pack.
   The same reserved cargo stays in the field if her exact landing is
   blocked, even when the player enters town. On a clear lane the
   counter takes the bulb and pays once. Both branches survive the
   transition autosave. A compatible selected journal walk follows its
   recorded stops and can take a bounded local detour. The seller can
   also tell Nell to cross ahead and meet her in town.
   [Western approach survey](Verification/MachineSystems/RouteCrossingSurvey20261129/README.md) · [Escorted delivery](Verification/MachineSystems/WestBankFieldRun20261129/README.md)

3. **A field-to-town lot.** At one fishing or processing site, connect an
   earned output to a consumer. The Stump trap already fills its adjacent
   box, and Morrowfast already cooks the fish. Qualify a buyer with a
   funded need and a real use for the output. Keep hand retrieval and
   carrying available. Verify the shipment through consumption or receipt
   into actual shop stock.
4. **A recurring route with a second use.** Connect a specific finite
   demand and funding source to one completed leg. Confirm new demand with
   the customer or through actual stock use. Let a second contract or a
   traveler benefit from one improvement. Compare a different generated
   layout or regional supply schedule before opening the route system widely.

For the first stop, compare no permission, an empty stop, a compatible
available unit, and a deliberately skipped stop. Record the carrier’s step,
inventory, exact cargo, stop contents, purse and receipt before and after.
Interrupt the transfer, close the edge, and Continue mid-leg. A completion
should show the same goods reaching a real use and the carrier taking the
next step for a reason the player can see.

### Recorded deliveries from a local loading spot to a shop

At the west bridge in Morrowfast, or beside a camp box accepted by the buyer, start recording at a square the porter can stand on to collect the goods. Walk to a square beside the buyer and finish the recording. Mark a visit as required if that specific stop matters. At the loading point or buyer's counter, a one-off pickup offers each currently usable saved walk alongside the ordinary route. The quote names the route, the empty and loaded distances, the payment and the buyer’s fare. Local porters walk cardinal steps, so a diagonal taken by the traveler can count as two.

The porter takes the ordinary approach to the agreed loading square, lifts the physical lot and follows a copy of the selected walk. They can take short safe detours between visits. A blocked required stop holds the shipment. At the final square the buyer must be close enough to receive the goods. Continue restores the porter’s progress, the reserved lot and the original escrow. For a recurring camp box pickup, speak to the buyer and choose the daily agreement naming your walk. One-off jobs allow up to 32 loaded steps and daily agreements allow 64. Each dispatch starts the agreed walk afresh. The buyer checks stock, funds, safe passage and their own presence at the receiving end before reserving another lot. The contract keeps the route you agreed even if you later delete it from the journal. [Morrowfast playtest and quotes](Verification/WorkshopShift-2026-12-13/README.md)

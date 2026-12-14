# Secure field sites and collection routes

Ressa can leave her 16-dram clay payment at the original Peat Works camp box. The seller can also collect from Ressa or the cutters’ notice. All three settle the same account. [Field payment playtest](Verification/MachineSystems/PeatBoxPayment20261213/README.md)

November 28, 2026. Design proposal in response to the player’s direction. A home or field installation can earn a dependable safety guarantee and become the source of real trade. A protected site and a viable route serve different purposes. Site investment keeps the belongings safe. Route work lets a buyer reach them and bring useful goods back to town.

## What the player would do

1. Find a reason to work a particular spot. At a Stump cascade, fish rings point to a live basin with shared stock. At a Sodden bank, a dry shelf beside a useful mire pocket could make a workshop worthwhile.
2. Put equipment near the source and choose a safe layout. The site reads **Defense 4 / 6** and identifies the exposed approach. Place a barrier, cover that approach with a suitable defense, or choose a position where the terrain already does part of the work. The place reads **Secure 6 / 6** once the actual arrangement meets the requirement. These numbers illustrate the rule. Tune them in play.
3. Choose how to use the output. Keep it for the next outing, carry it to town yourself, or agree to a named buyer’s finite order. The buyer tells you what they will take, when they might come, and what they will leave.
4. Walk the route or watch the buyer try it. A dry detour may already work. A shorter line might need a cleared obstruction, drained step, sound boards, or a safer crossing time. The buyer responds to the resulting ground and their real capacity.
5. Go elsewhere. When you return you can find actual stock, payment from a completed pickup, or a clear account of why a visit paused. If a local enemy committed an attack and the defense killed it, its recoverable remains are there to inspect and loot. An uneventful stretch is an ordinary outcome.

The player can use the same site for their own expeditions, one buyer, or neither. The recurring pleasure is returning to a specific place and seeing an outcome produced by that place, its equipment, and the people who used the route.

## Trade routes as a core mechanic

The [trade-route architecture](TRADE-ROUTES.md) covers shipment custody,
markets, personal caches, and the transition to inter-zone travel.

The player wants routes between towns, villages and field fittings to be a
lasting part of play. The starting point is a real destination that needs
goods. From there the player can choose how much to carry, who will carry
it and which approaches are worth improving. A short wet crossing, a dry
detour and a sheltered stop solve different local problems. The same route
can serve a merchant's shipment, the player's fitting and an ordinary
expedition when the path and permissions allow it.

| Place on a route | What it does | Example to qualify |
| --- | --- | --- |
| Town or village | Provides a real buyer, receiver or source of supplies. | Ressa receives exact clay at the Peat Works rig. A second route needs its own real customer and use for the stock. |
| Field fitting | Produces, processes or holds a finite load at a useful resource site. | A fish trap can stage its catch in a box. A paid run needs a buyer who can reach that box and use the fish. |
| Service stop | Lets an authorized traveler use a specific resource on the way. | A carrier takes a measured drink when thirsty. The water source loses the same amount and the carrier resumes the actual trip. |
| Personal cache | Gives the player supplies at a known physical place. | Leave food, a spare tool or an empty flask before a long return, then recover the same goods on the next expedition. |

Use physical installed objects, saved custody and existing needs. A box is
personal by default. The player can designate which supplies an agreed
carrier may draw from. Reserved cargo stays attached to its exact load.
Quotes show useful stops and the first concrete obstacle the carrier knows.
A depleted stop matters only when the carrier actually relied on it. The
carrier can use an existing alternative, wait with the load intact, or
return under the agreement. Routes with adequate supplies can skip stops.

Start with one loaded trip and one optional stop. Compare walking the
dry detour, improving the crossing, carrying the goods yourself, or
placing a cache for future use. Verify that the carrier actually stops,
uses the finite supply and resumes the delivery after Continue. The player
should be able to use the same stop in ordinary play. Cross-zone routes,
saved travel while away and recurring orders need their own verification.

The current glare clock applies exposure to the player. A carrier water
stop needs a verified source of carrier thirst and a real recovery action.
Choose a first stop whose benefit the live carrier already uses, or add
that missing need in a separate bounded change.

## Existing foundations

| Shipped foundation | Scope for this proposal |
| --- | --- |
| Installed camp kits have exact identity, placement, ownership markers, and save retention. Camp names and grouping are derived. | Protect named installed assets via an explicit site record. A camp name or nearby object does not enroll itself. [Install actions](../Assets/Scripts/Gameplay/Installations/HeldFixtureActions.cs) · [Retention](../Assets/Scripts/Gameplay/Installations/InstallationMarkerPart.cs) · [Camp readers](../Assets/Scripts/Gameplay/Installations/HeldFixtureReader.cs) |
| Fish traps and settling trays project bounded catches from exact shared sources on the world clock. They hold counts and materialize output through their current actions. | Add a narrow transfer to a real output container. It must use the same source debit and remaining held count as hand collection. [Fish trap](../Assets/Scripts/Gameplay/Items/FishTrapPart.cs) · [Settling tray](../Assets/Scripts/Gameplay/Items/SettlingTrayPart.cs) |
| Local porters can move an exact load along an active-zone route. Real loose grit helped a previously blocked porter continue, and the same box reached the receiver. | Reuse actual path, capacity, custody, pause, and handover rules. The existing porter job is specialized. Buyer visits and cross-zone travel require explicit new adapters. [Porter design and evidence](WORLD-LOCAL-PORTERS-AND-SHIPMENTS.md) · [Grit and delivery playtest](Verification/MachineSystems/PorterGritFooting20261128/README.md) |
| Normal death has a terminal guard and drops the actual actor’s allowable carried items. Structural hardness still permits damage, and burning can change items before destruction resolves. | Put site protection before hostile mutations. Reuse the death and custody paths so an encounter resolves once. [Death and drops](../Assets/Scripts/Gameplay/Combat/CombatSystem.cs#L1402) · [Damage](../Assets/Scripts/Gameplay/World/DestructionSystem.cs#L73) · [Fire](../Assets/Scripts/Gameplay/Effects/Concrete/BurningEffect.cs#L115) |
| Existing transactions can defer dram transfers. Regional turn-ins and merchant restocks can create authored payouts or replenish abstract stock. | Back each pickup with the buyer’s own funds or exact goods, an explicit limit on demand, and a real destination. A recurring buyer must have a different payment path from a one-time scripted job. [Transactions](../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs) · [Local order ledger](../Assets/Scripts/Gameplay/AI/LocalPorterLedgerPart.cs) |

## The protection guarantee

**Secure means a hostile attack or theft attempt causes zero loss to the enrolled machine, its installation, the enrolled containers, their contents, and the protected payout.** The named defensive pieces that provide the guarantee suffer zero wear from those attempts. The guarantee lasts indefinitely with zero upkeep and succeeds deterministically at the displayed threshold. Normal equipment, routes, and terrain beyond the protected assets have their own physical rules.

An enrolled site has a known, bounded threat profile. That profile defines which approaches and enemy capabilities count, and the required defense for each. The score shown to the player is the weakest eligible approach against its requirement. A closed, sound boundary can remove an approach only when the supported threat actually cannot use it. An open service gate still needs coverage. A wall, placement on genuinely difficult ground, and a defense overlooking a corridor can contribute different capabilities. Count each physical piece once per covered approach, cap repeated contributions, and allow different combinations to reach the same guarantee. Show one short reason for each contribution and missing condition.

The first profile supports a single local threat type and a small authored set of valid approaches. Further threats need deliberate admission and a balanced response. A saved site never silently attracts a stronger tier or loses certification because world time advanced. If an external change leaves its physical plan unrecognizable, put production and new appointments on **Safe hold** and preserve the registered assets and contents. A player who deliberately removes coverage sees the consequence before confirming. Below threshold, a site can still be used manually, and starting unattended work remains disabled until the player restores protection. The first version does not need an option to risk uninsured production.

Authorize protection for exact installed assets and exact directly enrolled storage. Nearby loose objects, unbooked ground loot, and anyone walking through remain ordinary. Confirm a new boundary after substantial relocation, and pause scheduled work before moving a machine with reserved stock. Put an agreed loading point at the protected edge when possible. Its lawful admission must preserve the same measured site coverage.

The placement preview must separately identify independent dangers such as existing fire or rising water. Preempt an attributable hostile strike, ignition or transfer before it launches. Keep a final gate at the protected mutation for splash, delayed fire, collapse, displacement, absorption, theft, and changes with missing hostile provenance. Existing fire spread can change the source to the burning object, so checking the original attacker alone misses that case. A supported non-hostile environmental action has its own validated path. Blocking collateral damage does not start an incident or kill its unrelated originator. The threat profile limits which attackers the system can resolve lethally. Unsupported effects trying to harm enrolled assets cannot bypass protection. Safe hold allows lawful owner withdrawal and cancellation while pausing further work and harmful mutation. Report discrepancies in invalid saves and preserve provable custody. [Heat propagation](../Assets/Scripts/Gameplay/Materials/MaterialSimSystem.cs#L149)

| Change | Consequence |
| --- | --- |
| The player knowingly removes an enrolled defense or moves the site. | Preview the new score and any reserved load. Pause and release affected work before the explicit change. Show the new certification state upon commit. |
| A hostile attempts to damage the defenses, machine or protected contents. | Guard the asset before the effect. Resolve a supported committed attack once. Preserve the certification and all enrolled state. |
| An independent environment change invalidates work or an unrecognized dependency appears. | Preserve existing commitments and assets in Safe hold. Show the first concrete reason. |
| The courier’s route alone becomes obstructed. | Pause that order. A route failure does not change protection or withdraw a payment. |

### A draft site starts with physical roles

Stand on a dry spot next to your installed machine and beside the box you
want a visitor to use. Choose **Plan pickup here** on the machine. The
preview names the exact box and where the visitor would stand. The saved
draft records the machine, storage and approach point through the ordinary
installations. Nothing moves when you make the plan. You can keep using
the machine and storage normally.

Start with your installed intake or camp still, an installed camp box
within two cells, and a visible, dry loading cell within normal
interaction reach of the box. A still can have a draft while cold.
The draft gets no protection from its name or proximity to a frame. It reserves no
stock and schedules no buyer. Each placement has an installation identity,
cell and serial. Packing up, moving, handing over or destroying a member
invalidates its planned role. Redo the plan to admit a replacement. A nearby
box or a spare carried kit cannot silently take its place. The owner can
clear the draft without moving anything.

The draft lives outside the existing guard assignment and wildlife
behavior. A field site supplies the same exact role references to later
defense and pickup decisions. It does not supply permission to move goods
or a site-wide defense score. The eventual survey still needs a clear
boundary and a supported response for every admitted approach. The site
also needs a real carrier path before booking a pickup.

### Survey the box and loading spot

The intake's pickup survey reads the exact box and loading ground saved in
the draft. The box counts coverage from its own assigned frame. An intake
frame stays committed to the intake until the player reassigns it. The
loading read lists the open steps immediately north, east, south and west
of the recorded spot. Examine Details shows which visible steps are blocked
and which are out of sight.

Local entries use the same footing rule as porter work. A loose slippery
film can become usable with ordinary grit. A pool, live hazard or solid
obstruction may close an entry. The named loading ground still needs to
stay dry. This survey covers the visible space around the box and the last
step into the loading spot. A carrier still needs a checked route from town
and the ability to use the exact site.

Highlight a pump outlet to see if the pool would close a visible approach
or cover your recorded loading square. At a guarded mire intake, the
same choice previews changes to the observed dry bite positions that the
assigned frame can cover. A new pool can remove a bite position or block
the line of a longer spar. This lets the player choose where to send the
mire while keeping an approach open. The forecast uses the existing pool,
footing and contact rules. The box, route, and intake still have their own
physical requirements and weather can change conditions later.

### Fit a longer guard spar

A frame that covers only one side can still be useful beside a narrow bank.
For an open bank, fit one sound salvaged timber from the pack to the standing
camp guard frame. The player spends one action. The spar reaches up to two
cells while keeping the same stopping strength. It stays fitted when the
frame moves or goes back into the pack. Any assignment still follows its
existing placement rules.

The second cell needs clear, dry ground between the frame and the attack.
The approach follows the same single line as the existing contact check,
read from the contact toward the frame. The coverage preview flags an unseen
intermediate cell. The actual response checks the world at the time of the
strike. The fitting applies to the existing single grounded contact and its
local attack cause. A coverage result for the intake alone leaves the storage,
loading approach and wider site guarantee open.

### Change an assigned frame

Set a second frame on a reachable pad beside an owned box or braced intake.
At the fitting, **Switch guard frame** previews the replacement’s observed
coverage and takes one action. Both frames stay on their own pads. The same
site keeps its attack history and any current investigation. The swap gives
no new attack, stock or payout. A reserved pickup that requires a guard
accepts the change only if the new frame can reach its loading square.
Fitting the spare with a longer spar or moving it to a better pad may make
that possible. Deliberate release is still available when you want to pause
the pickup and keep its reservation.

At Peat Works, a longer spar on the spare increased coverage from two to
five of eight checked box approaches. It still reached the same loading
square. The assignment survived Continue and Ressa collected the same
clay. [Guard swap playtest](Verification/MachineSystems/SwitchFieldGuard20261129/README.md)

### How Secure is calculated

Start with one stable local threat profile. The first Stump trial would cover a small ground attacker that needs contact to bite a fixture. Give that profile an illustrative requirement of **6**. The profile describes what the attacker can reach, cross, and strike. It does not use the number of nearby enemies or their current alert state. Add other attack capabilities only when their approach and response can be evaluated honestly.

1. **Find the ways in.** From the edge of the small site footprint, trace actual routes to attack reach of the machine, loading area, storage, or defenses. Include gaps, side routes, and the loading gate in any position it normally uses. Only terrain that the threat truly cannot cross or attack through closes a route. A wall the enemy can bite is a point to cover. A pond is a barrier only for a threat that cannot cross it.
2. **Rate each reachable approach.** Add three contributions that apply to that specific approach: a lasting terrain constraint, a sound barrier the enemy must meet, and a ready defense that can reach the attacker before it harms the enrolled site. Use the best qualifying contribution in each role for the first pass. A single fence cannot earn both terrain and barrier credit, several identical defenses cannot all score for the same stop, and a defense aimed at another lane contributes zero here. A reachable approach with no credible stopping response stays below the minimum, with the reason displayed. The points are a rating of the arrangement, never a chance to win a roll.
3. **Use the weakest result.** For one threat, compare the lowest approach score to 6. When several profiles are supported, each must meet its own requirement on every reachable approach. Report the largest shortfall and which approach causes it. Permanently inaccessible edges are shown as **Blocked by terrain**. Maintain a lawful, physically usable loading position for any contract.

| Example approach | Terrain | Barrier | Ready response | Result |
| --- | ---: | ---: | ---: | --- |
| East, narrow approach with a wall in reach | 1 | 2 | 3 | 6 / 6 |
| South, loading gate in its normal open position | 1 | 0 | 3 | 4 / 6 |
| North, solid cliff this attacker cannot cross | — | — | — | Blocked by terrain |

The reader says **Defense 4 / 6 · South loading approach** and lists the three contributions when inspected. A preview can show what changes if the player moves the loading point outside the perimeter or positions a stronger response over the south lane. Once every reachable approach meets the requirement, the reader says **Secure**. These scores illustrate the model. The actual points and build costs should come from play.

Calculate when inspecting a proposed placement or changing a qualifying layout, barrier, defense, or lasting terrain feature. Cache the certified result against the exact enrolled configuration. Permanent coverage must remain ready without refueling, rearming, or a person standing watch. Temporary footing, borrowed help, luck, enemy absence, and the condition of the road beyond the site provide no permanent protection. A planned change that reduces coverage shows its effect before confirming. An unexpected change that invalidates a certified arrangement enters Safe hold and preserves the assets. As long as the configuration is certified, the hostile-loss guarantee is absolute.

**First wild trial.** Use the retained seed 65 Stump fishing site in `Overworld.2.5.0`. Its ordinary trap stands at `(45,12)`. The archive placement check accepts inland cells `(45,13)` and `(45,14)`. In actual play, the box at `(45,13)` could be set down and opened directly from the ledge `(44,12)`, which still reached the trap. Fresh Continue retained both fixtures and access. Use that live checkpoint for the first defense test. The `(45,14)` variant also placed, but the extra move exposed the player to a hit and the sky-sari killed the player on the placement turn. Both branches supplied one empty box. In the earlier unmodified layout, an actual sari-snake had a four-step computed route through two pool cells to a dry contact near the farther box. The water side requires coverage. Recheck the actor’s current approach for the nearer box before adding the native attack. The earlier seed 64 catch remains a backup. [Live box and trap access](Verification/MachineSystems/SecureStumpPlay20261128/README.md) · [Prior placement and path](Verification/MachineSystems/SecureStumpLayout20261128/observations.json) · [Seed 64 catch](Verification/MachineSystems/MorrowfastMendedTrap20261125/README.md)

**First contact trial.** In matched GameBootstrap play, one existing sari-snake took an ordinary step from the pool to the dry ledge, then attacked the stocked box on its next turn. A supplied response at strength 5 let one point of damage through. Raising only that same response to 6 kept the box and its fish intact and left one native corpse at the contact cell. The test explicitly assigned the actor and supplied the defensive fixture. The code only resolves that assigned contact. It establishes the difference the coverage calculation must enforce at a real strike. Player enrollment, physical scoring across all approaches, and recoverable drops still need their own trials. A snake pursuing the player past the site remains an ordinary threat to that player. The next coverage trial should use two physical layouts to produce the same result. [Matched contact playtest](Verification/MachineSystems/FieldSiteContact20261128/README.md) · [Placement and hazards](../Assets/Scripts/Gameplay/Installations/HeldPlaces.cs) · [Structural damage](../Assets/Scripts/Gameplay/World/DestructionSystem.cs)

**Bounded approach preview.** The reader surveys potential one-cell ground contacts from the edge of a seven-cell square around the assigned box. It uses observed solid, unbreakable terrain and the box itself to close steps. The diagonal rule distinguishes terrain that blocks entry from the Solid corners that block a native diagonal. Doorways, breakable walls, water and temporary occupants remain potential approaches. Traversal through water and committing a dry-contact strike are separate checks. Unseen cells are treated as possible passages without revealing their contents. Unseen contact cells and coverage from unseen responses earn no observed credit. The C menu and Examine overview show the covered count for checked approaches and name exposed directions. Examine Details shows the individual scores. Zero possible observed contacts earns no rating. In GameBootstrap, moving the assigned response from west to south changed which three directions reached 6. Both layouts left five at 0. Barrier points, player enrollment, and a site-wide Secure certification have separate acceptance gates. [Stump placement and reader checks](Verification/MachineSystems/FieldSiteCoverage20261128/README.md)

**Player-built response.** Use three ordinary sound salvage timbers to assemble one camp guard frame with the existing pack recipe and set-down actions. The frame uses plain field joinery, the same materials the surface settlements already use for sturdy, portable work. From an installed camp box, select one visible standing frame within two cells. The menu gives exact directions from the box. The box and frame share one assignment. Release it or reassign after taking up, moving, or handing over either endpoint. An invalid confirmation spends no materials or turn. Assignment makes the contact preview available even for an empty box. Threat admission, full protection and away work remain separate gates. [Surface material culture](../Lore/History/08_MaterialCulture.md#surface-recovered-world-villages-sill-and-kin--the-material-baseline)

**Before-work previews in both profiles.** Putting the same frame south of
the Causeway intake covers three of five observed dry contacts. Putting it
east covers two and leaves the earlier toad's southwest contact exposed.
Highlighting the assignment shows those counts and directions. Confirming
assigns the exact frame. C and Examine report both layouts and spend no
turns. They use the ground and the standing response the traveler can
observe. A hidden frame or unobserved ground remains uncertain. The
existing Stump path preview shares these readers and still considers the
routes a roaming snake can take. These are observed contacts before any
work, with no prediction of which creature will choose to attack.
[Two placement trials](Verification/MachineSystems/TwoFieldSitePreviews20261129/README.md)

### Attacks and loot

**Player-approved rule, November 28.** Choose a site for its materials, access, and nearby customers. Loot from a stopped attack is an occasional find. A location that attracts more attacks should never be the best way to make a workshop pay. Safe, quiet sites must offer a rewarding loop through their actual production and trade.

**First ordinary incident.** In the qualified Stump area, a surviving snake from the original local clutch can investigate a player-assigned box containing a real lake perch. It needs sight and a short physical route to dry strike reach. On its ordinary idle turn it commits to the investigation, then moves and strikes on later turns. Existing pursuit, flight and other idle duties take priority. Passing near a box by accident earns no attack. The first claim consumes that actor’s opportunity and that box’s local incident even if the attempt is interrupted. Shifting or releasing either fixture cancels the active investigation, while the box keeps the recorded outcome and can be reassigned normally. No additional wildlife comes from the box. The staged contact pilot and this local admission rule share the native strike and death paths.

In ordinary GameBootstrap play, the traveler added two perch from the nearby trap, left, and returned from the eastern zone edge. The original snake searched for the traveler for six active turns, then chose the box and struck from a contact the west frame could not cover. Fresh Continue restored the pending investigation. The matched branch repositioned only the exact frame to an eligible east spot through the test harness. The guard intercepted the same snake, preserved both fish, and left a real corpse. Returning on foot and harvesting that corpse yielded one venom gland. This qualifies one known ground contact and native recovery. Whole-site scoring, an economy comparison across exposed and quiet sites, and away attacks remain separate work. [Natural admission and matched recovery](Verification/MachineSystems/FieldSiteNatural20261129/README.md)

#### Which enemies attack, and when

Decide from **actual local residents, a reason to approach, and a reachable target**. The biome supplies habitats and their ordinary wildlife. The saved habitat and its living residents supply candidates for a particular site. The site’s saved threat profile describes the supported attack capabilities and coverage requirement even when the habitat is quiet. Certification and encounter selection use the same attack rules. Stronger defenses, valuable production, player level, and elapsed time confer zero extra recruitment.

**A building is no signal by itself.** A home, machine, loading shelf, or fitting can sit in a populated area indefinitely without attracting an incident. An attack requires a specific motive and evidence the creature can perceive through its supported senses. A real draw can disturb a resident’s feeding pocket. Water moved elsewhere, a dry stroke, and an idle pump leave that pocket quiet. A species that ignores that disturbance carries on as usual. A hungry animal has a plausible reason to investigate accessible food it can detect. Seeing a building alone supplies no reason. If an eligible animal neither sees the relevant cue nor receives a supported local sound, scent, or disturbance, its ordinary behavior continues. A sound or scent adapter needs its own physical propagation and limits before it can admit an attacker. Keep unobserved inventory, wealth, private plans, and the player’s location out of that decision.

The Stump pilot approximates a food cue with sight of the exact stocked camp box and a check for actual perch inside. This pilot has no scent or sealing model. Before offering general container or home attacks, qualify exposed food or a detectable residue at the source. An opaque or sealed store should follow its real visibility and material behavior.

1. **Something real prompts an attempt.** An actual food stock or a successful water draw in an occupied feeding pocket can give a creature a reason. Use a shared effect on the source or asset so equivalent physical work offers the same opportunity. Start the pump trial with a disturbance lasting 300 world ticks, one quarter of a game day, from the first successful draw. Repeated draws share that opportunity and leave its expiry in place. Dry cycles, empty stores, and merely reading or installing a machine create none.
2. **The creature acts on its own turn.** It must be a living, eligible local resident, able to perceive the cause and reach a valid attack position within its normal movement and attack rules. The first version checks actors in the same active chunk. Flight, existing combat, work, return orders, and lawful travel keep their ordinary priority. Pets, lawful visitors, passing wildlife with no motive, and a creature chasing the player past the site stay in their ordinary roles. A local ambusher can act only within its short reach. A roaming ground hunter can use a bounded path. Choose the first eligible resident in native turn order, then record that actor. If it can choose among equivalent targets, prefer the shortest legal approach and use the stable asset ID to settle ties.
3. **Investigate, then commit.** Save the exact resident, asset, cause, and stage when the creature claims the opportunity. The creature takes ordinary moves on later turns as needed. Recheck the target, cause, and route at each action. A creature may lose interest, be driven off, or return to ordinary duties. The site resolves danger and potential remains only when the exact creature begins a valid attack against the exact enrolled asset. A Secure site intercepts every supported committed attack before damage, theft or wear. A cancelled investigation leaves no remains.

**First limits.** Zero or one enemy per incident. Permit one pending incident per site and per local habitat, and at most one new claim in that habitat per full in-game day, measured from its last claim. Give each original resident and each enrolled site one lifetime claim in the first version. A claim spends both slots even if it is cancelled. Two machines in a habitat share that habitat’s limits. Save resident origin keys and spent site or habitat claims outside disposable zone and route caches. Packing, reassigning, splitting a site across a chunk edge, and reloading never refill them. Waiting can end the habitat cooldown and leaves spent claims intact. A stocked site can have a long quiet stretch or no incidents at all. Consider lifting the per-site limit only after real population turnover and a matched economy check support widening the rule. The current Stump pilot already has per-actor and per-box limits. The shared habitat limit and stable origin records are part of this proposal.

For the first two threat profiles, **one means one**. On reservation, bind one living creature to one asset and give the action the same chance to be interrupted as that creature’s other work. The maw-toad stays at its home cell and snaps. The sari-snake can move across water to reach a dry bite position. It can change its approach if a valid route remains within its action budget. Compare the real strike position against the layout when the creature commits. Nearby creatures join only through a supported group behavior of their own. A creature driven away through ordinary play leaves the site quieter and any certified protection stays in force.

The current Sodden code uses the generated **zone** as the habitat budget. Two intakes on different beds in that zone therefore share the rolling day limit today. That coarse boundary is a conservative starting point. Use persistent habitat records when the same pool or territory spans a chunk edge, and allow independent budgets for genuinely separate habitats after testing that case. The current Stump trial matches three specific original actor IDs and spends the extant actor’s chance on its saved Part. With two eligible boxes it can admit a second snake while the first investigates the other box. Before widening placement, move its claims to persistent habitat records and test cache regeneration and the return of an original manifestation. An actor ID allowlist is insufficient to preserve a spent claim when a native spawner can recreate an absent actor. Both pilots currently require a fitted frame for admission. General enrollment should provide the asset identity independently of the measured coverage so the same local threat can challenge either a covered or exposed manual setup.

| Site and profile | Cause and response | Quiet comparison |
| --- | --- | --- |
| **Stump cascade, stocked camp box.** The existing pilot admits the original local sari-snakes. | A snake notices the real perch, has sight of the box, and can reach dry bite contact within six steps. It finishes its normal pursuit first, investigates with ordinary moves, then makes one native bite. A frame covering the actual contact can intercept. | Empty box, unreachable contact, or a snake still pursuing the player gives no site attack. A ground frame leaves ordinary danger from sky-saris separate. |
| **Sodden pump, occupied feeding pocket.** The bounded pilot admits a registered original maw-toad in newly generated composed Sodden wilderness. | A committed draw by flask or pump disturbs that exact water. A toad takes its ordinary idle turn at its dry home and can snap at an assigned braced intake already in native bite reach. The frame responds if it can reach the contact. | A fitting placed beyond the resident’s reach or an idle pump gives no attack. Peat Works places a maw-toad in the far copse, beyond the existing northern pumping spot. A different bank in the same composed chunk can also provide a matched quiet trial. |

The Sodden trial needs a separate naturally occupied pocket, an installed fixture with exact ground identity, and a genuine bite position. The existing hand pump works from the pack. Use the toad’s established staying behavior and adjacent bite. Drowned Ledger already has a report of toads displacing survey stakes in an occupied cut. The exposed intake is a comparable fixture that could disturb the bank. Keep bandfrogs and reedfrogs in their ordinary roles. Future groups, aerial attacks or deliberate theft require their own eligible residents, cause, legal actions and verified coverage before admission. [Sodden placement](../Assets/Scripts/Gameplay/World/Generation/SoddenDistrictPlan.cs#L70) · [Peat Works pumping rules](../Assets/Scripts/Gameplay/World/SoddenWorksDrainage.cs) · [Hand pump](../Assets/Scripts/Gameplay/Items/DirectLiquidPumpPart.cs#L25) · [Bestiary](../sarisarinama_bestiary_design.md#chaunus-marinus--the-cane-toad--tururu--coo-the-maw-toad) · [Drowned Ledger concern](../Assets/Resources/Content/Data/Concerns/DrownedLedger.json)

**Working Causeway intake.** The seed 65 Causeway in `Overworld.19.7.0` has a native 60-unit mire pool at `(13,17)` and dry ground at `(13,18)`. On arrival, the original maw-toad stood at `(13,19)`, one cell from the brace site. The ordinary game allowed the brace to be set down and moved 20 units to the west outlet. The player took 12 from the resulting pool into a flask. The toad moved away during play, and a traveling sari-snake attacked the player. Neither chose the brace. A native test with the toad still at its initial position correctly omitted that occupied outlet. Add the disturbance and test a real commitment from a valid bite position before attributing any attack to this site. [Causeway game and source checks](Verification/MachineSystems/SoddenMountedIntake20261129/README.md)

**One native Causeway commitment.** The follow-up used the dry bank at `(14,18)` and its exact native bed to the north. At the same saved time, the first draw opened a real opportunity for the same maw-toad at its home `(13,19)`. A covering frame one cell from that contact kept the brace at 12 HP and left a native corpse. The same frame at `(16,19)` still fit the site but could not reach the contact. The brace fell to 9 HP and the toad stayed alive. The player approached with an earned pump and two crafted kits. A common controlled screen kept the player out of the toad's sight. Two pursuing snakes were excluded only in the matched continuations after the initial native investigation ended with the player's death. [Matched contact evidence](Verification/MachineSystems/CausewayMawReaction20261129/README.md)

A site reader should explain what the traveler can observe. A known profile can show **Dry-bank bite · southwest approach uncovered** before a draw. Visible tracks or an actual sighting can suggest the kind of creature involved. A witnessed turn toward the site can explain the active cause in ordinary language. A silent bank remains a useful discovery. The reader neither counts unseen residents nor promises a scheduled attack.

Responding can mean pausing, moving away, or resuming a feeding routine. Reserve a hostile incident only for the species and state where challenging the exact fixture is a plausible next action. The player's response can be to choose a quieter bank, work in a different part of the pool, use a portable tool, or cover the vulnerable approach. A peaceful installation needs no recurring threat to justify its purpose.

#### Later incidents involving groups

Expand only when a named behavior calls for it, using a small existing pack or crew and a supported reason. For example, a settled shore hunter may defend its bank alone, while a real organized group might attempt to seize a specific exposed crate. The leader can reserve one reachable target. A follower may join if it already belongs to the same group, can perceive the group’s action, and has a legal and distinct approach or a supported formation position. As a first group trial, cap participation at **two** including the leader. Take the smallest of the profile cap, eligible members and viable assignments. One incident spends one habitat claim and one claim for each participant it reserves. Members retain ordinary flight, injury and disengagement behavior. Do not replace an absent, driven-off, or dead participant mid-incident. The actual participants are saved before the first committed attack, and each participant’s approach, interception and remains resolve once. Records of an investigation can explain why a second creature withdrew or never reached the loading area.

Group admission needs a simultaneous coverage trial. A permanently reusable defense may cover two contacts only if its validated response can handle both within the native action order. Count limited response capacity once across simultaneous paths. Previously certified configurations keep their recorded guarantee. A group profile first appears as a known coverage option at appropriate sites, with a preview before the player accepts it. Ordinary route danger continues through the courier’s travel and overdue-search rules. Either layer can be resolved independently of the other.

#### Where the rules and state live

| Owner | Responsibility |
| --- | --- |
| Threat profile | Defines qualifying habitat and creature capabilities, physical cause, perception, action reach and supported response. A biome or machine supplies data and Parts. Shared selection and interception do the work. |
| Saved habitat and site records | Habitat owns the original resident roster, spent claims, and last claim tick. Site owns the enrolled targets, profile and layout revision. The incident binds those exact records to the actor, cause, approach and outcome. |
| Creature Part and shared actions | The creature chooses and advances at the end of its ordinary idle options, before the idle wait. Movement uses its native constraints. Commitment and interception share a guarded action with the damage, death and drop systems. Move, cancellation and death clear live references while retaining the receipt. |
| Reader and away reconciliation | The reader shows observed exposure and witnessed or otherwise known incidents. It supplies no hidden actor locations. Loaded and future away paths share the same incident and budgets. An away interval may reconcile at most one opportunity, with sufficient saved evidence of the actor, cause, approach and commitment. An uncertain event waits for live play. |

The Sodden hook runs after explicit return, home movement and idle duty requests. The Stump hook keeps its earlier order, after hostility and idle event handlers. The Sodden pilot records the first accepted generation roster, last habitat claim and spent resident in the saved world. The exact source keeps the draw tick. The attempt keeps that specific cause, so a later draw cannot revive a stale reservation. Unloaded work and alternate travel remain separate trials. [Current idle ordering](../Assets/Scripts/Gameplay/AI/Goals/BoredGoal.cs) · [Local selection](../Assets/Scripts/Gameplay/Installations/FieldSiteEncounters.cs)

Keep the first encounter roster finite. A site does not spawn prey or yield an encounter bounty or player experience. The recovered goods come from the actual slain entity’s supported drops. Qualify a first attacker with one eligible recoverable drop. Keep it at a safe interception point, separate from the harvest bin and paybox. Checkout and encounter resolution do not depend on picking up earlier remains. An actor that already reached a terminal state cannot die or drop a second time. Offer a quiet summary such as **One attack stopped. Machine and stock intact. Remains by the east approach.**

Before expanding the encounter roster, compare two similarly productive and accessible sites over the same game-time absence, one quiet and one exposed. Record output, paid pickups, and usable drops. The exposed site can yield a memorable find. If repeated drops make it the obvious economic choice, change which nearby threats commit to attacks or how they are replenished. Keep the zero-loss guarantee and the actual drops from enemies killed in committed attacks.

**Loaded retail comparison.** The same bake at the quiet and guarded Causeway banks made one measure of fire clay from eight mire and ten fuel. The corresponding Sumphold elder paid one dram for that measure in both branches. A single intercepted incident yielded two oils worth three drams each. The east approach took the same time and kept both travelers at 17 HP. A previous northern approach cost eight HP. This records the one-time loot premium and ordinary trade. It leaves the absent comparison and net recurring value open. Paying for actual material demand, as Ressa did for the Peat Works lining, gives a quiet site a stronger reason to keep working. [Native production, route and sale](Verification/MachineSystems/CausewayTradeComparison20261129/README.md)

## The route is a separate player project

Draw a real approach to the loading point and a real exit to the buyer’s destination. Quote the buyer’s available capacity, load, approximate trip, and any known obstruction. Start from actual locations and learned or walked paths. The initial version can use the existing bounded same-zone path. The route must be retested for that courier, that load, and current cells when it acts. A route note is a useful observation. An unseen route segment remains uncertain.

| The player notices | Ways to respond | What the game measures |
| --- | --- | --- |
| One finite pool cuts the short route to a working site. | Take the dry detour, draw into flasks or pump to a legal outlet, or later install a genuinely walkable raised crossing. | Footing and passability for the courier. A pump’s outlet can block a different part of the path. At Peat Works the existing pump visibly opened a step for the player, and the same outlet’s mire became clay and torch oil. A buyer crossing that step is a new qualification. [Actual pump and walk](Verification/MachineSystems/PeatPumpedMire20261128/README.md) |
| A loose oil film makes a short step unsafe. | Apply compatible grit, wait for the film to expire, or pick a dry path. | Real coating, grit duration, and whether the courier can cross while it lasts. A settled route should offer a lasting option so the player need not regrit on every visit. The prior matched porter test supplied the film and grit. |
| A tight approach blocks a person, or a load exceeds their capacity. | Move the obstruction, take a dry lane, split a smaller permitted order, or move the loading point. | Walkability for the actual actor and carry weight for the actual pack. Sled or cart clearance needs its own movement support. |
| A hunter is using the same lane or exposure is bad at that time. | Wait for a safer departure, use a different route, address the real local danger, or choose a different buyer and work site. | Actual observed danger and applicable actor tolerances. The report can say **Last seen by the bend**, and the decision reacts to the current world. |

Show outcomes in behavior. If the safe detour fits the terms, the buyer uses it. Once the shortcut passes the same footing check, the buyer can arrive sooner on the same order size and price. If neither way fits the current trip, the buyer waits or turns back and reports the observed reason. When an approach becomes viable, the outstanding order can proceed. A dry detour, a pump stroke, and a suitable raised crossing can all unlock the same successful service.

Site certification applies to the enrolled site. On the road a buyer may pause, detour, retreat when injured, or be attacked. Before pickup, goods stay under site control and money stays in buyer-side escrow. After a paid pickup, the buyer owns the load and its travel risk. If cargo is lost later, the receipt and actual remains follow the physical shipment. The merchant receives no stock that failed to arrive. A missing buyer or parcel can be an optional lead using the existing overdue-search and witness rules. Future orders wait for a real replacement, route, or renewed demand. There is no obligation to supervise each trip.

A useful corridor can serve other real walking trips when their endpoints and loads fit. A short crossing can shorten a buyer’s trip and leave time for another appointment within an agreed quota. A dependable lane might justify a larger contracted lot or a second collection site if someone actually wants the goods. Let the player earn those advantages from delivery capacity and observed outcomes. A project flag or higher defense score does not grant an unrelated route bonus.

Give sites different reasons to invest. A nearby lane on sound ground may already support small orders. A richer deposit beyond a wet crossing could earn the cost of an installed pump or a permanent walkable crossing. A remote site with no dependable buyer can still reward a traveler who hand-carries occasional high-value loads. The first route comparison should hold source, buyer, load and price constant so the difference is visible in travel. Later worlds can vary those conditions and reuse the same acceptance rules.

### First route trial at Gleaners’

**Exact landing trial.** The seller’s quote names one legal square beside
the post. The steward may take another way to that square. If a traveler,
pool or other obstacle blocks it, the clay stays in its reserved box and
the 16 drams stay in escrow. In play, a traveler occupied the square and
kept that state through Continue. Stepping clear let the same order
proceed. The steward checks the loaded route from that square before
transferring the box or releasing payment. Existing bookings with no
recorded stance use their prior adjacent pickup rule.
[Exact loading proof](Verification/MachineSystems/ExactBuyerLanding20261129/README.md)

This checks the same exact arrival that a field plan will need. The
verified Causeway roster has a ferry post and wildlife. A real buyer
and a place for the buyer to use the load still need to be established
there. The trial used the Gleaners’ steward and the cracked well.

**First funded purchase.** The steward now buys one compatible measure for
16 drams from a finite work account. The sale box has its own one-measure
intake. It uses the existing loading marker alongside the original public hire.
The buyer checks the loaded path from the actual pickup stance before
settling, walks back with the exact box, and hands over the two measures for
ordinary repair. The paid balance belongs to the seller even if the buyer
falls later. A displaced living buyer can resume its ordinary return once
safe. This slice covers a loaded-zone sale. A signed recurring collection
contract attached to a producing machine remains future work.
[Gleaners’ buyer playtest](Verification/MachineSystems/GleanersPaidBuyer20261129/README.md)

Use the existing Gleaners’ surface loading post and well-side frontage as the first buyer pilot. The district adds its own fittings beside the western cellar and the lined well, with a recorded walk between them. In the seed 64 player-hire trial, the same five-pound box and payer position quoted 25 steps with the worn wall intact. Partially damaging it changed nothing. Opening it changed the quote to 23 steps, and the loaded porter used the gap at `(28,17)`. A marlback killed him farther along. The exact clay survived in the spilled box and the unearned fare returned. A separate branch with three hostiles removed proved the same box could arrive by the short route and persist across Continue. Earlier ordinary play delivered clay via the intact route, then spent it to restore the well and draw water. The numbers are from player-paid freight. Quote both legs again for the actual buyer and current geometry. [District endpoints and wall](../Assets/Scripts/Gameplay/World/GleanersDistrict.cs) · [Public loading and receiving](../Assets/Scripts/Gameplay/World/GleanersReceivingSite.cs) · [Crossing and attack](Verification/MachineSystems/PorterCrossing20261125/README.md) · [Clay used at the well](Verification/MachineSystems/LocalPorter20261125/README.md)

Propose a local buyer with a finite water-service purse. When the well’s lining is cracked and the steward has one compatible measure in stock, the steward needs one more. Agree to buy that second measure from the player, walk from the well side to the post, pay there, and carry the exact boxed measure to a steward-owned receiving slot. It can belong to the steward’s actual inventory at the existing well-side frontage. Use a private sale lot and pay pocket at the post. The public shelf allows anybody to collect a box, so the purchase should never arrive there as loose public stock. The buyer can release the two measures for the actual repair through a lawful, explicit handover. Prove that ordinary repair spends them and restores water without requiring an autonomous repair job. When the well works or stock covers the repair, the order is unavailable. Preserve the separate player-paid hire and require actual handling and inventory capacity. Ordinary camp placement is refused here. Use the authorized public post for the trade proof and keep the first defense installation in eligible wild terrain. [Public shelf custody](../Assets/Scripts/Gameplay/Items/DeliveryStoragePart.cs) · [Placement classes](../Assets/Scripts/Gameplay/Installations/HeldPlaces.cs) · [Carrier limits and footing](../Assets/Scripts/Gameplay/AI/LocalPorterPart.cs)

Use matched intact and open route branches. Compare both directions, actual movement, and saved custody. The intact route should still work when clear. In a separate blocked control, a real obstruction or danger makes both acceptable paths unavailable. Verify no pickup debit, order duplication, or lost reservation while the buyer waits. If the buyer falls after payment, compare with the earlier freight incident: the paid purchase remains settled and the local cargo survives only as the ordinary physical spill allows. A quote or a computed path cannot establish these outcomes.

Implementation seam for the buyer trial: bind one purchase to the exact damaged well and close it before releasing repair stock. Recheck that the need still exists at pickup. A manual repair before pickup unwinds the booking and buyer escrow once. Use a separate finite work account because ordinary Villagers purses can be topped up even without shop stock. Use a private, nonstacking sale box with a one-measure intake policy. Existing one-measure freight recognizes the public shelf specifically. Reuse its payload, provenance, gross weight and route checks where applicable. Guard the box through the transfer and preserve the exact repair receipt. The path finder starts from the actor’s current cell, so preview or check the return from the actual post before settling. [Purse refill](../Assets/Scripts/Gameplay/Economy/TraderRestockSystem.cs) · [Parcel policy](../Assets/Scripts/Gameplay/Items/DeliveryStoragePart.cs) · [Currency and custody transaction](../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs)

Keep alternative anchors for a second pass. Orven’s Wayside kitchen already receives exact clay by porter and uses locally gathered claspbean in a real batch, which makes an eventual produce contract credible. Collection would need an admitted stand with two useful ways through. The pan requires Orven nearby and the native commission takes player-carried ingredients. Start with delivered produce entering real trade stock before testing direct kitchen intake. Gantry’s exact grain turn-ins support buyer demand, but the marked grain field is in another zone, normal camp placement refuses the POI, and the existing task credits an authored reward. Peat Works has a real drained shortcut and dry detour. Its generator’s eight-direction player route cannot certify the existing 32-step, cardinal carrier route. The Stump cascade has actual harvest and a downstream perch recipe, while the known stove is across zones at Morrowfast. [Wayside parcel](Verification/MachineSystems/PorterCausalTrace20261125/README.md) · [Wayside field meal](Verification/MachineSystems/KitchenOrdinaryContrast20261125/README.md) · [Gantry supply definition](../Assets/Scripts/Gameplay/World/RegionalSituations.cs) · [Peat route generation](../Assets/Scripts/Gameplay/World/SoddenWorksDrainage.cs)

### Candidate production pickup at Peat Works

**Bake into the linked box.** Set down the camp still and box, then plan
pickup from the square where the carrier will load. Stand beside both
fixtures and choose **Bake 1 fire clay into camp box**. One open box slot
receives the exact new measure. The same batch uses eight mire and ten
fuel and leaves any extra mire in the flask. Baking into the pack and
repairing the rig yourself remain available. Ask Ressa separately to
buy the boxed measure. A closed route can delay her after booking.
[Native clay bake and pickup](Verification/MachineSystems/PeatBoxBake20261130/README.md)

**Require a guard at loading.** After planning a pickup from a camp still,
choose **Require a guard at loading** on the still. The assigned frame must
be ready and able to reach the exact loading square from where it stands.
A closer frame or a fitted guard spar with a clear line can meet the same
requirement. Ressa still needs a usable route and enough room for the load.
The still and notice explain a guard hold. Releasing or losing coverage
before pickup makes Ressa wait. The clay and escrow stay with the live
booking until coverage is restored, the seller cancels, or the appointment
expires. A replacement frame can resume the trip from the same square.
The player can also arrange an ordinary pickup before booking or cancel
and change the terms. This checks readiness at the loading square for one
loaded appointment. Site-wide certification and away work are separate.

**See the effect before choosing a frame.** The linked box's assignment
choices say whether each candidate reaches the planned loading square.
The longer spar shows the same prediction for an assigned frame before
the player spends timber. Hidden loading ground or a hidden midpoint
leaves the result uncertain. Releasing a frame shows when it will pause a
booked pickup and keep the stock and payment in reserve. A frame farther
from the loading square can resume the same appointment after a spar is
fitted, provided there is a clear dry line to the square.

**Move a booked loading square.** If the agreed spot becomes obstructed,
stand on another dry square beside the same box and still. Choose **Move
booked loading square here** at the still. This moves the landing for
Ressa's pending order and keeps its clay, payment and deadline. If the
appointment requires a guard, the frame must also reach the new square.
Step aside and Ressa checks her route to the new spot and back. Cancel the
order first if you want to clear the plan or choose a different box. After
pickup, the clay is already in transit and the landing stays on the receipt.

**Outfit a carrier at their post.** Visit Ressa at the old rig or a
local porter at their loading post while they are free. Use Interact to
give them a piece of protective armor from the pack. The worker wears
the actual item in an open slot. The offer shows its armor, dodge and
remaining cargo allowance. Examining the worker nearby shows what they
wear. A fitted item uses the normal armor and weight rules and follows
the worker through save and load. Heavier gear can reduce the load they
can take. Armor is optional. Route checks still require usable ground,
and field fixtures still use their own independent protection checks.
Ressa's pickup quote now explains whether to clear the loading square,
open a short route, or prepare a compatible load. A booked pickup waits
when its loading square is occupied.

**A loaded buyer uses the original drained bend.** The traveler moved the
same stocked box and still to a north-side landing. A shorter player
return led the snakes through the bend and caused bleeding. A longer
return saved health. A snake still followed, and its death left Ressa
shaken. She kept the booking intact while pacing near the rig, then
crossed the opened cell outward and with both measures on the return.
The neighboring twelve-unit pool remained in place.
[Native crossing and loaded order](Verification/MachineSystems/PeatWorksOpenedCrossing20261129/README.md)

**Original wilderness sale verified in loaded play.** A traveler can
prepare the same order with an acquired still and heat, local mire and
a box crafted from the local drying frame. Ressa collected from the
middle-shed landing after the immediate snake threat cleared. Both
measures repaired the original rig. The 16-dram payment and installation
survived fresh Continue. Three original animals remained. Closing or
opening a route during the paid leg needs a separate playtest.
[Native middle-shed order](Verification/MachineSystems/PeatWorksWildOrder20261129/README.md)

**Finite shed pickup verified in controlled play.** Ressa buys one
compatible measure from the selected still's exact box for 16 drams. An
occupied landing pauses the same booking and keeps the escrow. She collects
only at the named square and leaves the box standing. The seller claims the
one payment from Ressa or the cutters' notice. If the traveler repairs the
rig independently after purchase, Ressa can keep the stock and the seller
still receives the payment. The earlier longer paths and the live pursuit
remain separate evidence. The short paid replay excluded the four pursuers.
[Native Peat Works clay purchase](Verification/MachineSystems/PeatWorksPaidClay20261129/README.md)

**Layout verified.** The installed still at (41,4) points to the box at
(40,3) and loading ground at (41,3). The traveler used separate mire from
the main cut and put the resulting fire clay into that exact box. Both
roles and the clay survived Continue. The draft works before lighting
the fire, and a reinstalled still requires a new confirmation.
The existing cardinal check read 28 steps to the unchanged loading
square with the southern detour. Moving twelve mire opened the
northern crossing and brought the check to 20 steps. A buyer's real
load and trip still need their own check.
[Native Peat Works layout](Verification/MachineSystems/PeatStillPickup20261129/README.md)

A traveler can make the needed storage locally. The existing drying
frame yields enough sound timber for one ordinary camp box. The pack
and Crafting Recipes both offer the work. Purchased storage follows the
same placement and contents rules.
[Camp box from local salvage](Verification/MachineSystems/CampBoxCraft20261129/README.md)

The abandoned rig needs two compatible measures of clay. Ressa, a
visiting Sumphold cutter, is present at a newly generated works and
explains the rig's existing bill. The first appointment assigns one
measure and a finite work purse for the other. The traveler can make
the second measure from local mire in a portable still or bring a
compatible measure. They can also bring both and repair the rig directly.
[Native visitor at the rig](Verification/MachineSystems/PeatWorksCutter20261129/README.md)

The earlier play verifies portable production and direct repair. The
next comparison can use the same order across the intact and drained
shallow crossing while wildlife remains active. The traveler can change
the ground, keep the dry detour, or set up closer to the buyer.
[Existing Peat Works playtest](Verification/MachineSystems/PeatWorksPortableClay20261128/README.md)

## Harvest, sale, and physical custody

### Store a trap catch at the fishing ledge

Place your trap and camp box next to each other. From a square within
reach of both, choose **Store fish in camp box** at the trap. It puts the
whole available catch in the named box for one action, using the same
pond stock as taking the catch by hand. If the box cannot fit the catch,
the fish stay in the trap. A box already reserved for a shipment is
unavailable for this transfer. You can still take fish into your pack or
carry them to a fire to roast.

The Stump ledge gives the trap and box a shared standing square. Its
existing stocked-box rule can react to a deposited perch. The current
proven kitchen is across zones at Morrowfast. A paid collection trial
still needs a local buyer and a checked walking route.
[Stump field cache playtest](Verification/MachineSystems/TrapToBox20261129/README.md)

- **Production.** Enroll one eligible installed machine, its exact source and receiving container. Limit admissible start, source draw, capacity, and total output per game-time interval. Held count and staged unclaimed output share the same capacity. A full receiver pauses before spending the source. A player and a buyer performing an equivalent take draw from the same ledger. Initial automation can be a small supported catch, then extend to another feed when it has a real receiver and consumer.
- **Quote.** Name the buyer, accepted material and grade, maximum weight and units, interval, minimum lot if any, method of payment, and visible pause conditions. Agree to one funded appointment first. Later standing terms can authorize one outstanding order at a time with a finite buy quota, a given receiving need, and a choice to reserve some output for personal use. Skipped visits do not stack into debt or draw past stock.
- **Reserve.** Fund one appointment, then reserve the exact lot when it is ready. Different participants may not consume, move, split or substitute a reserved unit through other actions. Show the reservation. Cancellation or expiry before pickup releases the lot and returns the unused escrow exactly once. Access grants apply to the named buyer and selected output only. Stock, owner payout, and recovered loot have different permissions even if shown at the same fixture.
- **Collect and settle.** At the admitted standing cell, revalidate buyer, route arrival, capacity, site revision, package and funds. Transfer the exact package to the buyer and payment into the protected on-site compartment as one transaction. For drams, use an on-site balance backed by the buyer’s debit and an exact withdrawal receipt. For barter, move the specified real item from escrow. A full paybox or vanished participant pauses before either transfer. The buyer cannot withdraw the player’s payout. The player may collect the sum when they choose.
- **Deliver.** The buyer physically carries the load to an admitted destination and transfers it once into real stock or a real consumer. Keep in-transit units out of ordinary restock, sale and consumption. A full, locked or missing destination retains the paid state and actual cargo for retry or a recoverable close. A new order evaluates market demand, destination capacity, real funds, and the outcome of the prior cargo. An abstract shelf refresh cannot count as this delivery or fund an unlimited loop.

The installation reader should offer **Assess defense**, **Certify site**, and **Pause work**. The collector conversation offers **Quote a pickup**, **Agree or revise** and **Cancel pending pickup**. At the site, the ordinary local actions show **Collect payment**, **Take available stock** and where to find any remains. Map and journal summaries show saved results and label unverified route conditions as last seen. Looking at a reader neither books work nor transfers anything.

### Possible mechanic — earning a regular buyer

Some buyers would offer standing orders only after they trust the player
to supply a fitting's output reliably. This could apply to goods the player
produces, harvests, or gathers at their fittings. Each buyer could explain
what would make them comfortable committing to regular pickups.

- Help with an existing need. A cutter might remember that the player supplied clay for a repair that got their rig working again.
- Build a record through trade. A provisioner might offer regular pickups after a couple of successful trial lots of fish of the agreed grade.
- Let the buyer judge the work firsthand. A buyer might accept an accompanied first trip once they see the loading spot, the goods, and a route they can use.

A buyer could accept several of these paths. Trust would make a standing
offer possible. Actual demand, price, fitting readiness, and route access
would govern each collection. Ordinary sales and self-hauling would remain
available where they already make sense. This is a design proposal.

## Saved state, events, and time

| Authority | Responsibility |
| --- | --- |
| Site anchor and saved site record | Exact owner, admitted footprint, orientation, defense certification and revision, enrolled fixture and compartment references, lifecycle. Existing marker retention keeps relevant physical objects. Binding is explicit and can be released. The name and map view read from the site. |
| Threat policy and incident receipt | Static defense requirements and ways to cover a supported approach. One exact attacker, attempt, and terminal outcome, with real remains linked until collected. Idempotent settlement across active and away paths. |
| Existing source ledger and output adapter | Shared finite source and held count, plus physical stock in an exact receiver. A projection is a read. Only one committed consume/materialize operation can change the physical balance. |
| Buyer order and route goal | Saved terms, reserved lot, escrow, deadlines, phase, payment and delivery flags, last witnessed position and pause reason. The movement goal reads the order and owns disposable path cache only. The old shipment ledger provides transaction patterns. |
| Shared action and transfer boundaries | Qualify a hostile attempt before harm, settle one incident, commit source draw, reserve payment, transfer cargo and payment, and record delivery. Revalidate exact sources and permissions before commit. Publish notifications afterward. |

Use the saved [world clock](../Assets/Scripts/Gameplay/Turns/WorldClock.cs). The current scheduler removes inactive zone actors. Phase one therefore demonstrates the actual buyer trip in a loaded zone. Away collection is a distinct implementation requirement for the full fantasy. Reconcile at most one eligible pickup and one limited attack opportunity per actual departure interval in the first version. For an away attack, the exact existing actor still has to reach a valid commitment through the supported approach rules. A long absence, a reload, or a clock jump cannot enqueue a backlog. Cap work and visit attempts together across both legs. Safety itself never expires.

Use the real elapsed travel steps and validate the site, source and path revisions for the effective times of the work. Present conditions cannot retroactively authorize a past catch or trip. If the route depended on grit that expired before passage, it was blocked. If a pond or route changed and later returned to its original state, reconcile at the saved change times where that history is available. Uncertain history, unresolved danger, or a blocked destination pauses at the last established position for a real on-map step. Keep cargo and payment under the existing receipts until the next lawful action.

Order transitions at the same tick deterministically. Commit due production before checking ready stock. Resolve a committed safety event before settlement. Apply at most one pickup receipt on that order. All paths check the same identity and revision. Refreshing readers, Continue, walking across an edge, or changing world time via rest does not replay events. Saved absences retain and reconcile finite state. Wall time is irrelevant.

## What needs to be built, in order

1. **Qualify a real site, route and consumer.** Use the Gleaners’ fittings, existing well demand and measured crossing for a first paid pickup with player-deposited stock. Admit one funded buyer and check both legs with that actor before implementation. Qualify wild installation separately. A Stump cascade with an existing fish trap is the first finite harvest candidate. A natural catch and real cooking use have prior play evidence. A same-zone provisioner and dry carrier approach still need qualification. [Stump catch](Verification/MachineSystems/MorrowfastMendedTrap20261125/README.md) · [Cooked perch](Verification/MachineSystems/RoastedLakePerch20261126/README.md)
2. **Ship one defense choice.** Admit one existing machine and one storage locker, display a score and exact reason, let two arrangements reach the same minimum, and stop one real attacker through the native action/death path. Compare equal and one point below. Ordinary exploration and loading access remain available.
3. **Produce one physical lot.** Use the existing shared source, pause when full, trace one exact output through retrieval, trade or existing cooking. Prove that the player and buyer cannot both claim it.
4. **Complete one buyer round trip.** One named buyer, one load, one finite payment, and one real destination. Compare the working detour and the opened shortcut. Also observe a return or wait when neither path fits, then a retry after the physical obstruction changes. Prove one payment at the loading point and one real destination receipt. Walk and carry the clay manually in a control.
5. **Support leaving and returning.** Explicitly model one safe unattended incident and one due pickup on a qualified path. Verify parity with the loaded version. Leave the area through normal travel, return to intact equipment, and recover a real payment and one set of remains after a fresh Continue. Verify interruption, a full paybox, a dead buyer, reserve cancellation, and a later lost in-transit load.
6. **Qualify a second environment.** Compare a catch site at a Stump shore and a Sodden bank where a pump, storage and still can justify a different route. Carry by hand or buy in town in one branch. Use a real collection agreement and improve one approach in another. Add a second supported adapter at the actual ownership, stock, or route seam it needs.

For each slice get a bounded source and design review before implementation. Put targeted Unity tests beside normal runtime entry points and verify actual GameBootstrap movement, player and NPC actions, readers, stock, interruption, and fresh Continue. Count spends and assets directly. Include exact thresholds, exempt visitors, unrelated enemies, each hostile mutation path, same-tick replay, owner removal, full storage, empty buyer purse, stranded courier, ordinary alternatives, and old saves without site records. Confirm protected camp contents stay intact after extended game-time travel. Verify bounds for many inactive sites, with exact measurements before opening wider generation. The acceptance experience is simple. You are able to leave without anxiety, and something visible and useful happens when the route works.

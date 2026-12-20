# Upgrading sleds and movable cargo containers

**Design proposal · 19 December 2026 · Proposed costs, ratings and examples require testing**

[Next-agent handoff](TRADE-ROUTE-HANDOFF.md) · [Trade design](TRADE-ROUTE-DESIGN.md) · [Composition](TRADE-ROUTE-COMPOSITION.md) · [Road Wardens](TRADE-ROUTE-WARDENS.md) · [Delivery sequence](TRADE-ROUTE-IMPLEMENTATION.md#delivery-sequence) · [Existing local sled](../MACHINE-CARGO-SLED.md)

**The player can reinforce a favorite sled, fit protective sides, then recover that same sled and use it under a different load.** A trader who always uses the same freight box can instead reinforce the box and keep those improvements when the sled goes elsewhere. Both upgrades work together. Neither requires a trade route, employment or a player-owned settlement.

A courier carries one urgent oil measure to Quillhold. A different worker has a bulk order, a heavy box and a choice of banks. A light frame could save a second journey. Iron guards could keep the box intact at the cost of a detour. A local smith can earn money making either fitting. A traveler with the right tools can do the work themselves.

**Three kinds of protection can coexist.** A guard fitted to the box or sled mitigates a qualifying impact. An escort travels with the party. A [Road Warden](TRADE-ROUTE-COMPOSITION.md#a-watch-without-a-shipment) patrols a section of road. Either person can intervene through ordinary actions. Their presence adds no armor to the box.

[Upgrade choices](#upgrade-choices) · [Ownership](#where-the-behavior-lives) · [Weight](#one-weight-calculation) · [Movement](#planning-and-moving-connected-loads) · [Damage](#physical-protection) · [Work and recovery](#fitting-repair-and-recovery) · [Trade](#autonomous-freight) · [Iterations](#delivery-order) · [Review evidence](TRADE-ROUTE-REVIEW.md#cargo-review-and-resolution-checks) · [Integration review](TRADE-ROUTE-84-REVIEW.md#movable-cargo-and-road-wardens)

## Upgrade choices

Give each eligible physical host two independent slots. **Load frame** improves how much cargo the supported container can safely hold. **Guard** protects the structure and its attached load from physical blows. The user can buy either first, improve it later or use both. A tier replaces the preceding rating. The following figures are totals at each tier.

| Slot and tier | Effect while working | Installed mass | Proposed materials for this step |
|---|---|---:|---|
| Plain | Original rating and damage rules | +0 lb | None |
| Frame I · lashed crossbars | +12 lb of goods | +2 lb | One salvaged timber and one knotflax cord |
| Frame II · braced frame | +24 lb of goods | +4 lb | Frame I in place, one more timber and one more cord |
| Guard I · timber sides | Reduce each eligible blow by 1 | +2 lb | Two salvaged timber |
| Guard II · iron facing | Reduce each eligible blow by 2 | +4 lb | Guard I in place and one choir-iron ore processed at a forge |

Treat material choices as recipes. Verify their processing, yield, mass, labor and availability before publishing. A supplier can sell a finished fitting. A change in materials can change its mass or effect through its definition. Use the ordinary [sled recipe](../../Assets/Resources/Content/Data/MaterialProcesses.json) as a precedent. Keep the plain sled useful and its existing recipe available.

**Where to put the investment**

- **On a sled.** Its crossbars and raised rails take the strain of a larger load. They increase the payload of one compatible container physically fitted above them. Its sides guard the runners and that container. Recover the sled and those fittings travel with it. Offer a plain, removable freight box for loose goods as a normal haulable container. The box can be loaded, opened, dragged, left behind or broken on its own.
- **On a movable container.** Reinforce the shell directly. The capacity and protection stay with that container whether it is hauled alone or mounted on compatible running gear. A future cart with integral storage uses this form.
- **On both.** Take the strongest working frame and the strongest covering guard independently for each target. Count the weight of *all* installed material. Equal offers favor the target’s own fitting. A better frame on the box and better guards on the sled work together. Two sets of rails cannot claim the same space twice. Show a redundant fitting and its cost before purchase.
- **With ordinary freight.** A timber beam can still benefit from the existing sled’s movement assistance. No storage appears on the beam. Foot couriers, hand delivery and the unmodified local haul remain viable.

## Where the behavior lives

The [existing sled](../../Assets/Scripts/Gameplay/Items/CargoSledPart.cs) is a six-pound support. It is carried or physically paired to one ground load using `CargoSledPart.Load` and `SledLoadPart.Sled`. The existing `PlainSled` check requires a six-pound base, no `HandlingPart` and no `ContainerPart`. Preserve those invariants. The mounted box owns its actual contents. There is no second copy on the sled or in a route manifest.

| Capability and physical owner | Responsibility | Boundary |
|---|---|---|
| Authored cargo profile | Stable key, slot types, compatible supports, payload maximum and supported hit responses | Opt in explicitly. Owners decide who can alter their equipment. |
| `CargoFittingsPart` on shell or support | Installed definitions, versions, material mass for recovery and fit revision | Save the work once per physical host. Derive effective ratings, protection and speed. |
| `CargoConnection` | Interpret physical attachment, condition and coverage through a host adapter | Use existing reciprocal links on a sled. An integral cart has a single identity. A grip is separate from a fitting. |
| Condition of each physical host | Save each distinct fault on the affected component, including broken runners on the support | Read freezing, other damage and attachment from their owners. Derive which functions still work. |
| `CargoCapacityRules` | Combine the storage owner’s mass and entry rules with physical support and committed space | Query actual contents and prospective changes. No private list of stock or reservations. |
| `CargoProtectionRules` | Select applicable protection for one typed impact at one target | Structural HP, hardness, vetoes and actual damage stay with existing owners. |
| `CargoAccessPolicy` | Check the actor’s grant and the requested action against current ownership, custody, claims and local rules | Preserve local vetoes, locks, expiry and disclosure. No global permission to operate all cargo. |
| `CargoWorkService` | Stage one build, refit, removal or repair using a worksite, provider, recipe and actual inputs | Self-service and commissioned work share physical checks. The provider owns its price and availability. |
| `HaulingConfiguration` | Snapshot the worker, occupied cells, grip, connected load, mass, clearances and condition for this choice | Rebuild on change. Use the same facts in movement, forecasting and recovery. |
| `FreightSelectionPolicy` on the requester’s side | Compare feasible ways to meet one or more authorized requests | The sponsor chooses. Scheduling, loading and payment retain their own authorities. |
| `CargoCustody` | Trace each actual lot, its holder, title and any incident through the owning order or property record | Read real inventories and world placement. A ledger cannot hold a second copy of an item. |

These are responsibilities. Start with the saved fittings Part and small operations at the existing owners. Add adapters only for real differences. Keep the clock independent of gear and cargo types. Suggested calls convey the boundaries.

```text
Inspect(load, support?, actor?, proposed change?) → rating, mass, entry room, reasons
CanAct(actor, principal, action, target, grant?)  → permitted, conditional or refused
QuoteFit(actor, host, fitting, materials, site)   → inputs, before/after, price, revision
StageFit(quote, transaction)                      → staged change or refusal
Cover(target, typed hit, current connection)      → chosen guard, eligible reduction
Compare(requests, offers, configurations, roads)  → ranked choices or hold
```

**Inspection is read-only.** Player menus, NPC bids and movement forecasts read existing state. They cannot create a site, reconcile work, change a grip, reserve space or fire item callbacks. A veto that can only be checked during execution makes the offer conditional. During an attempt, claim the participants first, run the required vetoes, then perform a pure final check. Repeated declined previews must leave saves, claims, stock and discovery unchanged. A private load can affect feasibility without disclosing its contents.

**Adding another carrier.** Bind a new cargo profile to the existing storage, motion, service and damage policies. Provide a support adapter only if the connection or movement differs. A sled, an independent handcart and a lockable hauled chest can reuse the same two fittings. Allow a host to expose one slot where only one benefit makes sense. A container limited only by entry count needs an authored payload policy before offering more pounds. Never silently impose a new limit on an existing unlimited container.

Prove the abstraction on the [Sumphold cargo crate](../../Assets/Scripts/Gameplay/World/Generation/Builders/SumpholdFurnishingBuilder.cs) with explicit authorization and a separately owned haulable freight box with different weight and access rules. The [works locker](../../Assets/Scripts/Gameplay/Exploration/SecondExplorationSites.cs) demonstrates a movable container whose stock and permissions must survive. Keep carried bags, equipment, rooted scenery, installations, creatures, sealed parcels, rented and quest objects outside automatic enrollment. A future owner can authorize a compatible variant explicitly.

### Combining effects

Each effect has one authority and a declared combination rule. Deduplicate offers by physical provider, slot and effect. Resolve ties consistently. Leave a failed optional effect out of the calculation and report the reason.

| Effect | Rule |
|---|---|
| Structural payload | Strongest compatible working frame, capped by the host. |
| Physical protection | Strongest guard actually covering this target and this impact. |
| Installed mass | Add every physical contribution once, including broken or redundant equipment. |
| Hauling assistance | Let the movement owner compute one speed adjustment under its own rule. |
| Restraint or weather cover | Evaluate the relevant secured lot or covered exposure separately. |
| Repair | Preserve each actual fault, required materials and provider permissions independently. |

Restraints and weather cover are examples for future extensions. A later padded lining, lock, cover or specialized runner needs a real effect, its own applicability and proof. Do not add a generic stacking engine in advance.

### Who may do what

Keep four facts separate. The **owner** holds title. The **custodian** or physical holder has the object. A **reservation** commits specific goods, space or equipment to an obligation. An **authorization** permits an actor to perform a particular action. A thief can possess goods without title. A paid worker can haul a locked box without permission to see inside.

Bind a grant to the principal, actor, action, identified objects or lot, quantity, place, purpose, expiry and revision as applicable. Evaluate it at choice and execution. Permit a worker to haul this box, fit this support, enter this loading yard or deposit these goods independently. Opening, consuming, selling, dismantling, subcontracting and using the owner’s tools each require their own authority. Revoke future work without erasing a receipt, current holder or right to a safe exit.

A warden who finds a stranded box can warn travelers, report the location or stand watch. Neither the patrol contract nor a sponsor's contribution permits opening, hauling, repairing or claiming it. Taking over recovery requires an explicit grant, a compatible duty and an actual transfer. Record any resulting gap in the watch independently of cargo custody.

[DragRules](../../Assets/Scripts/Gameplay/World/DragRules.cs#L126) rejects a locally reserved load. [Ordinary fitting](../../Assets/Scripts/Gameplay/Items/CargoSledPart.cs#L189) rejects protected items and uses player disclosure. Preserve those defaults. For an enrolled business, ask its authoritative policy about the exact permitted movement. Keep a refusal from an unrelated claim binding. Never remove flags or clear a mark to obtain access. Validate real local reach and knowledge for NPCs without requiring the player’s visible cells or revealing cargo.

### Attachment and condition

The connection has a stable identity and revision for as long as a particular pairing lasts. On a sled, validate both saved references, placement and uniqueness. [Existing pairing](../../Assets/Scripts/Gameplay/Items/CargoSledPart.cs#L164) checks co-location. A grip links a worker to a load. Dropping the grip leaves an attached sled under the box.

| Event | Consequence |
|---|---|
| Attach | Verify both endpoints, access, occupied cells and projected load. Establish one reciprocal pair in a single commit. |
| Disable or restore | Keep the physical link and mass. Recompute each contribution from its own conditions. A disabled support cannot lend its frame or assistance. A valid guard on the box remains effective. |
| Voluntarily detach | Check the residual load, reservations and destination first. Remove both ends together and return the same equipment. |
| Force apart | End physical benefits immediately. Invalidate that pairing and retain each real location. Returning to the same square cannot authorize reattachment. |
| Destroy an endpoint | Retire the link once. Preserve survivors, actual losses and recovery rights. |

A separated load may still have an old `SledLoadPart` that blocks a new fit. Retire only the proven obsolete relationship, checking the matching identity and revision at both ends. If one endpoint is unavailable, preserve a record that prevents its old link from reviving on load. An ambiguous live claimant causes a hold. A verified replacement support never inherits title to the missing one.

## One weight calculation

Ask four questions in order. Can the container accept these goods? Can it safely hold that much weight? Can this actor haul the complete assembly? Can the proposed step support it? Keep the answers separate. A parked crate can be too heavy for its present hauler. The player should see that warning before loading it.

```text
payload limit = min(host safe maximum, base allowance + best working frame)
payload used  = actual contents including all stack counts
gross mass    = shell + contents + shell fittings + attached support + support fittings
haul margin   = actor’s drag limit − gross mass
```

The host maximum limits the improvement. Never lower an existing base rating by enabling a profile. Use each entity once, including a cart that is its own support. Show pounds and entries independently. Forecast future room in a quote. Reserve it only in an accepted booking. A claim has no physical weight until its goods are present.

**Worked example.** The current Sumphold shell weighs 72 lb. Its [public cargo policy](../../Assets/Scripts/Gameplay/Items/PublicCargoStoragePart.cs) allows 24 lb and the crate has eight entries. For this example authorize a 48 lb safe maximum. The [ordinary haul limit](../../Assets/Scripts/Gameplay/World/DragRules.cs) for Strength 16 is 128 lb. Assume legal grip, enough entries and firm ground.

| Configuration | Goods allowed | Empty assembly | Goods this worker can haul | Gross at that load |
|---|---:|---:|---:|---:|
| Plain crate alone | 24 lb | 72 lb | 24 lb | 96 lb |
| Plain crate on plain sled | 24 lb | 78 lb | 24 lb | 102 lb |
| Frame I on the sled | 36 lb | 80 lb | 36 lb | 116 lb |
| Frame II on the sled | 48 lb | 82 lb | 46 lb | 128 lb |
| Frame II and Guard II on the sled | 48 lb | 86 lb | 42 lb | 128 lb |
| Frame II and Guard II on the crate alone | 48 lb | 80 lb | 48 lb | 128 lb |

A Strength 17 hauler can take all 48 lb with both sled improvements at 134 lb gross. The crate alone lacks sled assistance. The sound sled still halves only the hauling slowdown. Fitting armor can turn a possible trip into a two-trip job. A stronger worker or lighter container provides another solution.

### Existing checks to connect

1. Use [ContainerLoadPart](../../Assets/Scripts/Gameplay/Exploration/SecondExplorationObjects.cs) for bounded physical traversal. Preserve invalid-graph and overflow refusals. Count nested contents and stacks once. Forbid nesting upgraded external hosts in the first release. Keep the [fieldless Part assumption](../../Assets/Scripts/Gameplay/Inventory/InventoryItemGroups.cs) intact.
2. Feed installed mass into [HandlingService.GetWeight](../../Assets/Scripts/Gameplay/Items/HandlingService.cs) and [inventory weight](../../Assets/Scripts/Gameplay/Inventory/InventoryPart.cs). Compute the sled’s own fitted mass without following its reference back to the load. Its six-pound base stays unchanged. Check carried weight on installation, fitting, recovery and storage. Damaged or frozen fittings still weigh as much.
3. Keep `CargoLimit = 24` as the public crate’s baseline and preserve its opening stock tests. Use the effective rating for the readout, deposit refusal, final transaction check and every other authorized insertion or stack merge. Preserve [entry limits](../../Assets/Scripts/Gameplay/Items/ContainerPart.cs), lock, access, ownership and item restrictions. An unsupported writer must decline. Existing public storage excludes reserved cargo and requires active access. Give commercial custody its own authorized admission path before using a shipment box offscreen.
4. Replace assumptions about six pounds *added* in fit previews and eligibility with actual support mass. Check the load before fitting and the complete pair afterward. Keep lift, grip and drag limits. [DragSystem.ValidateLink](../../Assets/Scripts/Gameplay/World/DragSystem.cs) reconciles a speed penalty. Also recheck safety before a hauling step and after weight, condition or Strength changes. Apply or remove the recorded speed adjustment once.
5. Check clearance and legal steps for the hauler and the following load. [FirmMirePart](../../Assets/Scripts/Gameplay/World/FirmMirePart.cs) already combines carried and dragged mass for the creature. Project only the additional burden the rule has not counted. Moving a sled from pack to ground transfers its mass from one category to the other. Keep the existing safe-exit rule. Check both journey directions, including empty return gear.

### Every route into a container

[ContainerPart](../../Assets/Scripts/Gameplay/Items/ContainerPart.cs#L120) can merge stacks before admitting another entry. Get the storage owner’s decision before changing either stack. Check the proposed final contents, entry count after all merges, compatible mass, reserved room for other orders, locks and lot identity. Verify the same facts at the transaction boundary. A failed attempt reverses its own changes, including partial merges. Preserve independent damage, revocation and [committed changes of custody](#preserving-the-actual-goods).

Use that decision for player deposits, NPC loading, merchant pickup, machine output, stack merges, automatic fulfillment, container transfers, salvage and recovery. An adapter that cannot enforce it must refuse that insertion. A machine keeps its output or waits under its own policy. Restore a save as observed even if the box is now overloaded. Authorized withdrawals that reduce the excess remain available. Do not let new deposits consume the reserved room.

A quote forecasts weight and slots without claiming them. Include the shell and support revisions so a damaged or replaced frame invalidates a stale capacity estimate. A booking commits room on the specified leg. Count provisional uses of pounds, slots and merge space inside the caller's transaction, including nested operations. Refuse a conflicting stage if the owner cannot account for it. At pickup convert only that obligation’s reservation into occupancy in the same transaction. Never add a lot’s booked weight to its present weight. A cancellation releases the unused allocation once. Revalidate access, slots and mass independently for the return load.

## Planning and moving connected loads

### Find an arrival and a way out

A recorded road suggests a corridor. A usable freight plan needs the worker’s position, the load’s position, direction of approach or previous step, occupied footprint, grip, support, condition, mass and available maneuvering room. Include zone and `WalkLevel` for every cell. Check both sides of every crossing. Resolve only supported ground crossings initially. The box occupies the trailing cell and its validated sled can share that cell. A different box cannot.

Search for a legal loading arrangement, complete outward walk, stopping place with authorized access, handoff, turnaround and departure. Check the changed load, equipment and return terrain. Reversing the walking list points straight into the trailing solid box. Try a legal loop or a permitted set-down, walk around and re-grip. Charge real time, preserve custody and verify the new approach. If space runs out, change yards before booking, contract a lawful transfer, choose another configuration or wait. Improvements to turning space can attract business.

[Four recorded approaches](TRADE-ROUTE-REVIEW.md#crossing-evidence) turn on the edge where the existing rig requires alignment. Use each as a regression case. [RigRelocation](../../Assets/Scripts/Gameplay/World/RigRelocation.cs#L27) places the load on the receiving edge and the actor one tile farther in. It [restricts the ground](../../Assets/Scripts/Gameplay/World/RigRelocation.cs#L84) because it omits intermediate entry effects. Initially admit a combined crossing only when each intermediate square is plain and interaction-free for the participant passing through. If a trap, required stop, forced action or response needs the intermediate position, refuse and replan until a staged traversal can resolve that interaction there. Check the final cells separately and preserve every required visit.

For a crossing requiring multiple hauling actions, save each completed effort and remaining work. Recheck the arrangement and authority between actions and immediately before placement. Keep the group at its real source positions until that placement commits. An interruption preserves effort spent and any independent displacement or damage. Only a committed arrival advances the visit cursor.

### Commit movement together

Today [DragSystem.FollowInto](../../Assets/Scripts/Gameplay/World/DragSystem.cs#L403) calls [ForceMoveTo](../../Assets/Scripts/Gameplay/Turns/MovementSystem.cs#L229) for the box before moving the sled. A cell-entry reaction can therefore read a detached box during a successful pull. For connected movement, use one operation locally and at a boundary.

1. Resolve the actor, physical connection, current drag and authorized destination of every participant. Apply each participant's actual placement checks to the projected arrangement before removing anyone. Include vacated cells and every footprint. A worker may stand on a [protected approach](../../Assets/Scripts/Gameplay/World/Map/Zone.GrainBank.cs#L173) where the following solid crate cannot go.
2. Use the shared travel decision for competing work at the same time, with saved priority, waiting age and stable keys. Preserve ordinary tactical turns. Claim the affected cells and participants only for this action. Run permission and movement vetoes, then revalidate the complete arrangement and grant. Release claims on failure, interruption or completion. Keep equipment commitments separate from transient cell claims.
3. Commit all memberships, positions, grip, indices and connection state coherently. Verify the arrangement before publishing any observer event. Roll back a failed internal placement as a unit. [The existing pair transfer](../../Assets/Scripts/Gameplay/World/Map/Zone.cs#L342) shows the ordering for two entities. A separate sled requires a third participant. Do not reuse the rig’s installation marker or party transfer.
4. Publish movement, contact, noise and landing reactions once per eligible participant. Do not invoke ordinary follow again. Record actual displacement, paid effort or unpaid refusal, base energy and the highest applicable footing surcharge once per action, in view and away. Apply the hauling slowdown through speed. A hit at entry sees the real cover. A later shove, slip or death is a fresh consequence at the committed location.
5. Revalidate the grip, load, connection and authority after consequences. Preserve remaining energy or debt on activation changes. Any subsequent action reads the resulting world. A voluntary move must never suppress a genuine forced separation.

At C07 use the ordinary local turn and a box with and without a sled, with no shipment. Supply competing choices directly in a fixture if the shared travel decision is unavailable. At C14 repeat on the real timeline, reversing the registration order of two equally ready workers and saving between hauling efforts. With equal inputs, the same worker wins and pays the same energy. A player stepping into the landing first forces revalidation.

### Terrain comparisons

[The existing mire](../../Assets/Scripts/Gameplay/World/FirmMirePart.cs#L13) supports 48 lb in the appropriate state. Its [shelter](../../Assets/Scripts/Gameplay/World/Generation/SoddenDistrictPlan.cs#L11) is outside the recorded main paths. A 72 lb empty public crate cannot demonstrate a threshold there. Do not invent a crossing on the six routes or change that limit to make a test pass.

Use an illustrative **12 lb non-liftable freight box** with 16 lb base allowance, at least 28 lb safe capacity and room for two compatible stacks. With 26 lb of timber, a six-pound sled and Frame I, the load weighs **46 lb**. Adding Guard II brings it to **50 lb**. With no other carried burden, check dry support at 46, refusal of dry support at 50 and the existing safe-exit behavior. Compare both on firm ground. If equipped on a real route, verify a distinct legal alternative before predicting a detour. Bridges, drainage, lighter containers or reinforcement change route choice through their owning terrain rules.

## Physical protection

Protection should buy time to save the goods. Repeated strikes can still break a guarded box and spill its contents. Protection applies to the shell and, where physically covered, its support. A shell’s own guard does not wrap a separate sled underneath. A fitted sled’s raised sides cover its own runners and the compatible box above it while the connection is sound.

**Structural target.** Keep [DestructiblePart](../../Assets/Scripts/Gameplay/World/DestructiblePart.cs) as the sole owner of structural HP, base hardness and destruction. At the typed [structural damage path](../../Assets/Scripts/Gameplay/World/DestructionSystem.cs), let existing `TakeDamage` listeners finish. Revalidate target, fitting and pairing. For a qualifying positive physical hit, subtract base hardness and the single winning guard in the existing calculation, retaining the one-point minimum. Preserve a fully canceled hit at zero. Avoid mutating base hardness or a shared damage packet. Never apply the reduction again in another listener.

Start with explicit physical blows, including [bludgeoning](../../Assets/Scripts/Gameplay/Combat/Damage.cs). Add cutting or piercing when their source supplies a verified type. Pure heat, cold, acid, disintegration, mixed or untyped damage gets no new reduction in this first pass. Preserve raw structural damage and direct destruction rules. Review each physical source for a reliable type before including it. Armor gives no access rights, theft prevention, immunity to freezing or coverage to the hauler. Goods gain protection by remaining enclosed longer. Do not mitigate a separate attack on an exposed item using a former container.

**Support without structural HP.** The current sled blueprint has no `DestructiblePart`. Give enrolled supports an explicit physical strike action against the exposed running gear. Reuse the ordinary strike cost, reach, permission, attribution and rolled blow. Under the proposed rule, a single blow of 6 or more after the guard breaks the runners. A blow of 7 therefore breaks plain runners but leaves Guard II runners working. Compare a plain sled and a guarded one under identical rules. Keep legacy sleds outside the new damage model until enrolled. Never treat the support as a living combatant or manufacture HP for every container.

Save that fault on the running gear. [BrokenEffect](../../Assets/Scripts/Gameplay/Effects/Concrete/BrokenEffect.cs#L52) absorbs a second application, so a shared marker cannot distinguish broken runners from unrelated damage. Derive serviceability from all applicable faults and conditions. Repairing the runners clears only their own fault. Keep new breakage in fixtures until C09 and C10 prove repair, custody and recovery.

**One impact, one target.** A blow on the box damages that box. A deliberate strike on the runners can disable the sled. Do not replay a box hit on every attachment. Preserve genuine area effects on distinct targets. Resolve the same supported action in view and offscreen, or pause an unsupported encounter. Avoid random per-mile damage.

**Who learns of a loss.** Preserve the physical outcome and attribution. Filter immediate and deferred strike, [spill](../../Assets/Scripts/Gameplay/World/DestructionSystem.cs#L423) and recovery messages, sounds and effects by actual observers. A distant sponsor can know a delivery is overdue without knowing the cause. Leave a cached zone, break a box there and Continue. The saved log, map and roster reveal no unseen loss before evidence arrives. Repeat with an observer and compare actual debris and custody.

**Sample result.** On a 10 HP crate with zero hardness, two physical hits of 5 break a plain box. A Guard II box has 4 HP left after the same two hits. A fourth such hit breaks it. Honor destruction vetoes. On committed destruction follow the real spill at the correct level, mark the broken connection and reconcile every lot. A failed ground placement needs retained, recoverable custody. Never create replacements from a manifest. Fittings installed on the destroyed host are destroyed with it unless a defined salvage result replaces them. Leave each surviving host with its own fittings and record each loss once.

### What is actually protected

| Threat | Applicable response |
|---|---|
| Physical blow against box or runners | A compatible guard on the actual target, checked once. |
| Cutting or piercing attack | Only materials whose rules cover the verified attack type. |
| Theft or tampering | A lock, witness, escort, restricted access or secure transfer. |
| Heat, rain or immersion | Only actual fire resistance, waterproofing or shelter where supported. |
| A fragile load shifts on rough ground | Suitable padding or restraint if the goods and motion model support that consequence. |
| Attack against a worker | Personal protection, withdrawal, aid or an escort. |

Establish an attacker’s target and actual opportunity before pricing protection. A raider seeking access might strike the container. An attacker seeking to stop a haul might target exposed runners. An animal attacking the hauler need never hit the cargo. Awareness, reach, motive, time, damage type and the decision to withdraw still matter. Keep proposed threats disabled until backed by an action. A hostile sightline cannot stand in for a physical hit. Test a protected and plain version of the same incident with the same initial evidence. Include a safe trip on which protection costs weight and prevents no loss.

## Fitting, repair and recovery

**Player flow.** Examine the load or sled, choose *Fit crossbars* or *Fit guards*, inspect the before and after values, and confirm. Show missing materials and where to work. Use the same options for self-service, a purchased fitting or a quoted workshop job. Let the player inspect a stopped trader’s visible equipment while keeping private cargo hidden.

> **Sled with braced frame**
>
> Iron facing adds 2 lb over timber sides. It reduces each physical blow by 2 points. With this crate you can haul 42 lb of goods, down from 44 lb. The crate can still hold 48 lb.
>
> Unload 2 lb before this worker can leave.

This example assumes 44 lb loaded and a permitted inspection. A locked or undisclosed load can show the visible hardware and a general refusal without revealing weight, quantities or contents. Reuse [state readers](../../Assets/Scripts/Gameplay/Entities/StateReader.cs), [use guidance](../../Assets/Scripts/Gameplay/Entities/UseGuide.cs) and the existing [hauling readout](../../Assets/Scripts/Gameplay/Items/HandlingPart.cs).

[RouteWorkMenu.Rows](../../Assets/Scripts/Gameplay/Items/RouteWorkTools.cs#L32) clears the retained choices for its cache key. Scope each producer's quotes to its own Part, preserving the actual world target and pack context independently. In C05, C06 and C11 reverse Part registration. Verify that fitting, [recovering a sled](../../Assets/Scripts/Gameplay/Items/CargoSledPart.cs#L59) and [taking a board](../../Assets/Scripts/Gameplay/Items/PublicCargoStoragePart.cs#L39) each execute when current. A stale choice must refuse without invalidating an unrelated current offer.

### One service action

1. **Inspect.** Require a single identifiable host, permission to alter it, legal reach and service access, an appropriate station or tools and a stationary, released load. Accept a carried, unattached sled where permitted. Block work during a haul, unsettled transfer or conflicting lease. Require carrier and owner consent for a change to an assigned load. Keep locks and protected goods intact. Respect [assigned and protected objects](../../Assets/Scripts/Gameplay/Exploration/SecondExplorationActions.cs) under the [authority rules](#who-may-do-what).
2. **Quote.** Bind the exact host, paired entities, slot revision, inputs, worker, worksite, room, costs, permission and destination for any removed fitting. Show mass, safety, guard effect and speed. Offer a cheaper repair when appropriate. A new enhanced quote cannot inherit approval for an earlier job.
3. **Commit.** Follow [RouteWorkMenu](../../Assets/Scripts/Gameplay/Items/RouteWorkTools.cs) for a local action. Use the caller's [InventoryTransaction](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs) when present. Stage the materials or kit, authorized work, labor charge and receipt together. Replace the installed definition on the same host. Revalidate after callbacks. A stale quote consumes nothing. Allow longer jobs to reserve materials between actions without an open transaction.
4. **Publish.** Update weight, handling, danger estimate, displayed configuration and affected journeys after commit. Provide an itemized receipt. Show the installed frame and side guards on the actual carrier where visible. Keep the existing visual identity readable.
5. **Recover.** Recovering a sled returns that upgraded entity. Dismantling a fitting is a separate authorized action, returning only its defined salvage with somewhere to put it. A tier upgrade consumes the previous work in place. It never also returns an intact kit. Installation and removal cannot generate materials, fully heal the shell or reset a commercial claim.

### Repair with or without the player

[RepairablePart.Context](../../Assets/Scripts/Gameplay/Repairs/RepairablePart.cs#L136) expects a player. Its portable path expects equippable weapons or armor. [Public crate access](../../Assets/Scripts/Gameplay/Items/PublicCargoStoragePart.cs#L124) expects an active zone. [Sled fitting](../../Assets/Scripts/Gameplay/Items/CargoSledPart.cs#L189) uses player disclosure. Preserve those interaction rules. Extract the reusable physical decisions and give authorized NPC work its own entry point.

| Decision | Responsible system |
|---|---|
| Eligibility | The damaged component identifies a real repairable fault and usable position, tools and skill. |
| Recipe | A compatible recipe determines inputs, substitutes, labor and time. A runner might need real timber and binding. |
| Permission | The owner permits the named work. The sponsor agrees to a price, budget, provider and deadline. |
| Execution | One shared transaction claims the target and inputs, verifies the fault again, consumes materials, restores that function and settles actual completed work once. |
| Player interaction | A local menu offers self-service or a commission. Preserve player-only progress, discovery, presentation and rewards at their existing owners. |
| NPC choice | A worker with a valid turn and local knowledge can stop, request a repair, use an eligible provider, self-repair or wait. A paid provider can travel to a stranded load. |

Allow repair of a broken sled in place beneath an overloaded box, even when the worker’s pack is full. Apply runner damage and unrelated breakage in both orders. Continue and repair each separately, with and without freezing. Verify the same host remains disabled until all relevant blockers clear. Installing guards cannot heal structural HP or revive a destroyed shell. Thawing restores only the contributions whose conditions now pass. Never tag an NPC as the player or synthesize a visit.

C09 proves physical work without player involvement. C15 tests whether a sponsor can pay for recovery on the road. C16 lets the player compete as one more provider. Reject an outer payment after staging a repair. Preserve the original fault, materials, permission and balance. Resume before work and complete one paid repair with one receipt. A failed work order keeps its reason and agreed cancellation terms. Separate service charges from the freight wage.

### Losing a fitting mid-journey

Suppose the worker hauled 36 lb in a 24 lb box with Frame I on a sled. A strike breaks the runners. The support still weighs something. The box now exceeds its safe rating by 12 lb.

- Stop before further voluntary hauling. Reconcile grip and speed. Block deposits while overloaded and reject new assignments that depend on missing capacity. Retain the actual 36 lb, each claimant and every existing permission. No automatic spill, destruction, wage or completion.
- Allow lawful unloading even while above the rating. Transfer enough goods to another capable holder, repair the sled or restore valid support. A partial shipment still needs the buyer’s agreement. Keep an unavailable owner or inaccessible lock as a recoverable hold.
- Refuse a voluntary downgrade or sled removal that would strand excess stock. Explain the minimum to unload. A forced separation, shove or destruction still happens. Recheck both ends and remove remote benefits immediately. A separated sled stays recoverable. Permit safe **refitting** to rescue a stranded, already overweight load if the restored pair passes the original physical checks and the resulting rating. Requiring an already valid payload before rescue would deadlock the operation.
- Compare pre-break, overloaded, separated, repaired and resumed saves. Enforce one location, one mass contribution per item and one receipt per obligation. Losing the box can leave the same sled intact. Losing the support cannot erase the box.

### Preserving the actual goods

Track the lot through storage, loading, transit and delivery. A dropped, stolen or stranded lot may be recovered, returned, reassigned or physically destroyed. Keep a missing report distinct from proven destruction. The holder is the actual pack, container, ground cell or recoverable physical owner. Check legal title and any outstanding obligation separately. Delivery closes only the agreed transfer. A later recovery cannot reissue an already earned wage.

**Destruction during a transfer.** A [deposit](../../Assets/Scripts/Gameplay/Inventory/Commands/Disposition/PutInContainerCommand.cs#L176) can change membership before the outer transaction commits. The storage owner must settle custody before spilling. Honor destruction vetoes first. For an accepted destruction, cancel dependent pending moves and resolve the holder's last committed contents, including any partially merged quantities. If an independent relocation has already committed, exclude those units from [snapshot restoration](../../Assets/Scripts/Gameplay/Inventory/InventoryTransferSnapshot.cs#L83) and reconcile their actual holder and claim. Never put spilled goods back into a pack or restore a withdrawal to a vanished shell. Refuse a mutable transfer if its adapter cannot guarantee this ordering.

At C05, C10 and C12 extend the [staged crate cases](../../Assets/Tests/EditMode/Gameplay/Inventory/PublicCargoStorageTests.cs#L358). Destroy the source and destination separately during deposits and withdrawals. Include a partial merge, a destruction veto, a blocked spill and a failed outer commit. After rollback, recovery and Continue check original references, quantities, holder pointers, cell membership, claims and money. Every surviving unit has one reachable holder.

[SpillContents](../../Assets/Scripts/Gameplay/World/DestructionSystem.cs#L398) can skip a failed placement and [destruction then removes the container](../../Assets/Scripts/Gameplay/World/DestructionSystem.cs#L195). For participating hosts, prepare a durable fallback before discarding the shell. Honor an existing destruction veto. After commitment, transfer each surviving item exactly once to the real cell or to an accessible wreck or other durable holder at the recorded site. Move the original reference and its claim. Keep the holder saved and reachable for lawful recovery even if the preferred landing fails. Never recreate items from a receipt.

If the worker dies, drop only what the worker actually held. A box stays put. Race two permitted recoverers after Continue and require one winner. Bind the replacement worker to a fresh grant. Prove the original obligation remains uniquely payable or explicitly written off.

### Persistence and zone retention

[Zone unloading](../../Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs#L1355) already respects specific retention reasons. [InstallationMarkerPart](../../Assets/Scripts/Gameplay/Installations/InstallationMarkerPart.cs) is a precedent for consulting real owners. Keep a shared retention query for consequential world objects, independent of any trade route or installation tag. Keep zones with unresolved travelers, shipments, upgraded hosts, abandoned supports, dropped commercial lots, recoverable wrecks and paid storage obligations. Include both ends until a cross-zone transfer is durable. Check before settlement regeneration as well as explicit unload.

Rebuild retention reasons from saved owners after cells and references are restored. Track which owner needs which zone, why and for how long. Remove a reason after resolution or a confirmed handoff. Release a zone only when all reasons have cleared and all lasting changes will survive. Measure cache and save growth. Require exact round trips for compact persistence before replacing retention.

At C10 choose an otherwise evictable zone. [UnloadZone](../../Assets/Scripts/Gameplay/World/Map/ZoneManager.cs#L125) may return without removing it. Verify refusal and intact references while a wreck remains unresolved. Recover its last lot and remove or durably transfer every remaining reason to retain the zone. Verify actual eviction, regenerate and Continue. Neither original goods nor cleared wrecks should reappear. Keep claims, unpaid balances, pending reports and recovery references readable through history cleanup. A late retry must still be rejected after settled details are compacted.

Use versioned fitting definitions and saved choices. Missing fittings in old saves mean plain hardware. If a definition disappears, retain recorded material mass, disable uncertain benefits and allow safe service. Reconcile stale attachments and lot locations before deciding capacity or restoring the applied speed adjustment. Exercise [both save formats](TRADE-ROUTE-IMPLEMENTATION.md#save-and-continue) and preserve the older identity graph. Keep modified hosts distinct in stacking, commerce, dismantling and [material processing](../../Assets/Scripts/Gameplay/Preparation/MaterialProcessPayloadPolicies.cs). Reject unsupported transformations until they preserve installed work or explicitly settle it.

## Autonomous freight

### What the sponsor chooses

Start with the job, its actual supply and an eligible buyer with money and room. The [original service loads](TRADE-ROUTE-REVIEW.md#what-the-original-experiment-can-measure) weigh only 1–3 lb per unit. A courier should usually take one urgent oil measure on foot. An existing non-liftable box that must reach a worksite, compatible bulk orders or costly breakage can justify other choices.

1. Gather compatible orders, actual surplus, available staff, tools, carriers and routes. Consider personal inventory, a plain movable box, direct reinforcement, an attached sled with optional fittings, smaller trips, another worker, lawful transfer, a later departure and declining the work.
2. Reject options that violate ownership, access, cargo compatibility, safety, deadline, handling limits, available funds or capacity on any leg. Check the equipment’s return or authorized drop-off. A worker can leave a loaded box behind only with consent and safe storage.
3. Compare expected delivered units and net proceeds for the same obligations and time horizon. Include travel, loading, queues, labor, tolls, damage and recovery risk supported by local evidence, visits, return costs and the actual cost of ownership, hire or repair. Count each cost once. Check affordability today even if a purchase could repay itself later. Do not turn a forecast or depreciation estimate into a second cash transfer.
4. Prefer a stable feasible choice on close estimates. Keep first-eligible age across bids and departure windows. Let the resource owner compare older feasible requests before spending a shared budget or assigning a scarce sled. Bypass an impossible job with a recorded reason. Give an inspection reason such as *“The scribe needs one oil before dusk. Waiting for another order would miss it.”* No equipment, stock or wages appear merely because the choice would be profitable.
5. Re-evaluate on supply, price, permission, condition or route changes. Existing obligations keep their terms. A new buyer cannot silently inherit another buyer’s room, escrow or goods.

A known patrol window can influence departure time or the choice to hire an escort. Use dated local evidence, retain the load's actual travel time and recheck conditions on arrival. A warden cannot make a weak crossing bear more weight. Count only the sponsor's own committed contribution to a shared shift, once across all benefiting trips. Settle watch pay, escort hire and fitting costs separately.

### Sharing a trip

Combine only compatible goods, loading places, time windows, title restrictions, destinations and return commitments. Quote who pays shared costs and how cancellation affects remaining orders. Keep different owners’ stock distinguishable.

| Owner | Keeps through the trip | Release |
|---|---|---|
| Accepted duty | One worker interval and the shared equipment commitments | Safe return or explicit physical release of the relevant resource. A duty can outlast every sale. |
| Journey | Agreed stops, progress, route revision and return plan | Completion, lawful replacement or a documented stop. Actual position stays with each participant. |
| Each order | Its own lot, leg space, demand, terms, funding, wage, deadlines, liability and receipts | Cancel unused allocations and refund unearned amounts once. Resolve collected goods through receipt, return or documented loss. |

**Acceptance.** Claim equipment, authorized use, space, stock, demand, labor and funding together. A second buyer can book free room on the same trip through its booking owner. Count the common equipment once. [Repeated claims by one transaction](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs#L87) can succeed, so each owner must include its pending allocations or decline a conflicting stage. Include grant limits, escrow and receipt keys. Race nested and independent bookings for the last pound, sled, worker and spending allowance in both orders. Retry after outer rollback and Continue. Only a valid commitment survives.

**Partial cancellation.** Load A, cancel B before pickup, then offer the worker a conflicting watch and request the sled for another journey. Resume after Continue. Only B's unused allocation and unearned money return. Recheck A and the trip home on unchanged terms or seek renewed consent. Repeat with only an empty return left while the worker is away. Neither the worker nor equipment becomes free prematurely.

**Loading and receipt.** Transfer into the actual authorized holder. Follow the [shipment rules](TRADE-ROUTE-COMPOSITION.md#one-action-from-offer-to-receipt). A sale transfers only the named goods. A failed handoff earns nothing. Keep any already earned but uncollectible payment or outstanding refund once under its named beneficiary, including a dead payee or full wallet. On interruption preserve actual goods and claim history. Continuing on foot requires lawful transfer and a new feasibility check.

### Commercial acceptance

**Screen the job at C11.** For the [light box](#terrain-comparisons) compare 26 lb of [timber](../../Assets/Resources/Content/Blueprints/Objects.json#L49983) in stacks of 20 and 6. On firm ground with pack room, no other burden or speed clipping, and a working sled where used, [carried handling](../../Assets/Scripts/Gameplay/Inventory/InventoryPart.cs#L622) and the [haul rule](../../Assets/Scripts/Gameplay/World/DragSystem.cs#L250) predict these penalties. Verify them in play.

| Delivery arrangement | Hauled mass | Speed penalty |
|---|---:|---:|
| Pack the timber for a goods-only order | 0 lb | 0 |
| Pack the timber and haul the required empty box plus sled | 18 lb | 3 |
| Haul the timber in the box on a sled with Frame I | 46 lb | 9 |

Keep this as a capacity comparison where carrying the timber may win. If the builder also pays to relocate the non-liftable box, compare only alternatives that deliver it. Before pursuing a commercial advantage identify a recurring, funded need that might benefit from equipment.

Compare the same request, seed, available workers, budget and deadline with and without the equipment. Offer loose hand delivery whenever legal, including several trips or a stronger worker. If the box must travel too, test carrying goods in the pack while hauling a lighter box. For a sled-supported delivery, unload enough goods at the yard before recovering the sled. Keep supply, actual consumption, income and any equipment purchase finite. For consolidated work, withhold one upstream lot and cancel a different order after another sale. Verify only dependent obligations pause. Include a small order where a courier wins and an applicable attack where a fitting prevents a real break.

For each option record the number of feasible trips, actual route time, units delivered on time, lost units, price received, wages, equipment and repair expense, and net return to each paying business. A second supplier’s offer or a change in crossing support can reverse the choice. Include a run that removes the bulk customer. Its equipment should stop attracting work unless another real buyer needs it.

At C15 record one of three outcomes.

- **Qualifies.** At least one recurring paid job improves delivery or net return with upgraded equipment over the best feasible alternative. Show the calculation and actual outcomes over repeated departures, including repair and recovery. Require the full autonomous comparison below.
- **No advantage.** A complete, safe comparison favors the alternatives or shows no gain. Record the negative commercial result and keep intertown hauling off. Preserve local equipment and lawful work. Never inflate demand or grant free repairs.
- **Inconclusive.** Missing controls, an unverified crossing or an unproven recovery leave the relevant proof open. Preserve the first failing case.

## Delivery order

The [C01–C16 implementation table](TRADE-ROUTE-IMPLEMENTATION.md#cargo-upgrades-and-external-freight) owns the sequence and dependencies. Keep the [iteration cycle](TRADE-ROUTE-HANDOFF.md#how-to-close-one-iteration) and the baseline of 52 trade iterations. C01–C11 prove standalone equipment. C12 requires C11 and trade 19. C13–C14 use the travel proof at 16. C15 follows C14 and recovery at 28. C16 follows the C15 decision and workshop services at 38. With the local proofs and 38 in place, compare a player workshop, an NPC provider and declining the job in a local fixture even while intertown hauling is held. A positive C15 is required for live intertown freight.

### Acceptance scenarios

| Fixture | Required outcome |
|---|---|
| C01–C04 baseline, change of owner and support, then forced separation and Continue | Record grip, mass, condition, permissions and applied speed before and after each change. Check an unrelated box with no order and a protected ineligible host. Private contents stay private. |
| One upgraded sled under three loads, then an upgraded box alone | Benefits follow their physical owner. Extra frames cannot multiply the rating. All installed mass counts. |
| Broken support under excess goods, then separation or loss of a support | Stock remains real. Unload, repair or regain support lawfully. No remote bonus, automatic disposal or duplication. |
| C07 and C13 with an admissible worker step and forbidden trailing crate | Refuse before movement. Check grip, noise, registration, callbacks and every participant's cell. Compare a legal move and a subsequent forced shove. |
| C14 after an initial paid effort, one interruption per run | Test a shove, injury or death, newly occupied landing, lost grip and veto. Continue between efforts. Preserve spent effort and real positions, including forced changes. Recheck the unblocked crossing and resolve contact, cover and cost once. |
| Unauthorized operator, then authorized relief worker | Refusal changes nothing. A valid replacement can recover without obtaining ownership or sale rights. |
| Worker killed while hauling, or shell destroyed over an obstructed tile | Every original lot is traceable to one holder or confirmed loss. Continue while recovery is pending and race two claimants. |
| Save during service, regenerate a settlement and reload after leaving | Exact identities, work state, equipment, grants and obligations survive. Resolved retention reasons can clear. |
| Paid shipment, lost provider and 100 days underground | Record equipment choices, actual deliveries, costs, failures and recoveries. Eligible autonomous work continues without player intervention. An impossible job holds safely and resumes when its cause clears. |

Compare plain, frame, guard and both on two unrelated profiles. Measure units and weight delivered per day, waiting, effort, hits, repairs, spills, losses, costs and return. Require visible, offscreen and resumed outcomes to agree on equivalent decisions. Preserve an independent six-service foot run. C01–C16 must remain testable without a patrol contract.

### When freight and patrols meet

Whichever track qualifies last at C15 or W15 records the [joint comparison](TRADE-ROUTE-84-REVIEW.md#one-end-to-end-test-of-composition) before enabling both wherever travelers can physically meet. Include other sponsors, detours and stranded nonpayers. If overlap cannot be bounded by area, qualify the combination for the world. Preserve independent releases where safe.

Compare the same legal load with no watch, timely service and delayed relief. At a forced stop, Continue during handover with damaged runners and a locked box. A Warden can help without opening it. Repair requires a separate grant. Delay the incident report. Compare identical hits against identical equipment across staffing cases. Then change only the fitting with cargo legal in both versions. Record overweight refusal separately. A Warden can prevent an attack through real intervention. Disable new bookings and hiring mid-trip and account for remaining commitments, people, goods, gear and payments through safe release.

**Regression anchors.** Extend [local sled](../../Assets/Tests/EditMode/Gameplay/World/CargoSledTests.cs), [public storage](../../Assets/Tests/EditMode/Gameplay/Inventory/PublicCargoStorageTests.cs), [drag weight and edges](../../Assets/Tests/EditMode/Gameplay/World/DragWeightAndEdgesTests.cs), [structural strikes](../../Assets/Tests/EditMode/Gameplay/Combat/StructuralStrikeTests.cs), [destruction](../../Assets/Tests/EditMode/Gameplay/World/DestructionAdversarialTests.cs) and [rig relocation](../../Assets/Tests/EditMode/Gameplay/Repairs/MachineRigRelocationTests.cs). All proposed effects, prices and timing still need gameplay verification.

# Overnight economy session — 2026-12-11

**Start** 2026-12-11T05:25:46Z (23:25 CST 2026-12-10). **Deadline** 13:25:46Z.
**Base** `bfd6cc705` on `origin/main`, 0 ahead / 0 behind. 87 pre-existing dirty
tracked files to preserve (do not stage).

Verification runs in the independent clone at `~/coo-verification/clone` via
`/private/tmp/claude-501/s/497676767005/scratchpad/run.sh <filter> <name>`.
Never test in the owner's open Editor.

## Status board

| # | objective | state |
|---|---|---|
| 0 | baselines, repo state | done |
| 5A | real trap purchase, corrected fishing receipts | done |
| 5B | restored-world shortage verification | pending |
| 5C | does Choir standing reach neighbour prices? | measured: it does not |
| 5D | pricing edge cases incl. bulk per-unit minimum | pending |
| 6 | downstream consumption (headline) | **implemented, 30/30 green** |
| 7 | affordable livelihood entry | pending |
| 8 | second specialized buyer | pending |
| 9 | Fen discovery + lasting benefit | pending |
| 10 | regional relationship | pending |
| 11 | economic usability | pending |
| 12 | ECO-04 renewable integrity | pending |
| 13 | crafting profitability | pending |
| 14 | live play verification | pending |

## Log

- 05:25Z start. No upstream work past `bfd6cc705`.

### 05:25–06:45Z — baselines, 5A, 5C, and the headline

**5A, measured not inferred** — `FishingLivelihoodReceiptsTests`
(`Assets/Tests/EditMode/Gameplay/Economy/`). Orrit's mended trap is **bought**
through `TradeSystem.BuyFromTrader` in the real seed-64 Morrowfast:

| term | value |
|---|---:|
| generic `CampFishTrap` blueprint worth (what the old bench printed) | 55 |
| Orrit's staged mended trap | 12 |
| player trade performance (Ego 16) | 0.35 |
| Stillcord standing / place modifier | 1.00 / 1.00 |
| quoted and actually paid | **35** |
| share of the 50-dram starting purse | **70%** |

Payback, against the *short-kitchen* price rather than the counter rate:

| lot | counter | short kitchen | deliveries to clear the trap |
|---:|---:|---:|---:|
| 1 | 1 | 5 | 7 |
| 2 | 3 | 10 | 4 |
| 3 | 5 | 15 | 3 |
| 4 | 7 | 20 | 2 |

Ego moves the entry cost more than anything else: 86 drams at Ego 10 (172% of
the purse, unaffordable), 35 at Ego 16, 20 at Ego 24. Standing never moves it
for a Stillcord trader at neutral.

**5C, the sketch was wrong** — `TradeSystem.GetFactionModifier` reads only the
*trader's own* faction standing and nothing propagates between factions, so Rot
Choir standing cannot change a Morrowfast or Cinderhold price. Pinned by
`ChoirStandingLeavesEveryOtherCountersPricesAlone`. What Choir standing *does*
change is hostility: four dug veins (−15 each) reach Disliked, which is below
the −10 hostility threshold, so the grove turns on you — and the blood offering
still works, because every Choir speaker carries `SpeaksToHostiles`
(`WhatChoirStandingActuallyChanges`). Doc correction still to write.

**§6 downstream consumption — implemented.**
`Assets/Scripts/Gameplay/Economy/SettlementMealPatronPart.cs`: a resident who
eats at one of their settlement's counters. One meal a day at most, taken in
person; they set out only when food is coming (`!kitchen.IsOutOfStock()`), walk
the ordinary idle route (`FindPath.ToContact`, the same search the well visitor
uses), take exactly one cooked dish off the counter's own shelf, pay its own
worth if they carry drams, and are fed by the common table if they do not.
Nothing is minted — the coin is a resident's finite purse, and the only renewal
on either side is the existing `TraderRestockSystem` floor. They eat only while
the zone is loaded and at most one meal is ever pending, so you arrive and
*watch* the table clear instead of finding it mysteriously empty.

Wired at Morrowfast through `MorrowfastContent.EnsureSecondBowlPatrons`, which
is idempotent and also back-fills a settlement saved before either the kitchen
or the patrons existed: Vennit the clerk, Orrit the rope mender (the one with a
purse), Farra the gardener and Edden the returned traveler. Not the two
watchkeepers, who hold the archway, and not Pell, who has his own stove.

Measured, two cycles, **no player buy-back at all**:

```
cycle  step                               raw  cooked  eaten  her purse  player
    1  delivered 3 perch for 15             3       0      0        179      15
    1  after 66 ordinary town turns         0       0      3        179      15
    2  delivered 3 perch for 15             3       0      3        156      30
    2  after 1180 ordinary town turns       0       0      6        161      30
6 perch delivered; 6 meals eaten by residents; the player bought back 0.
the player is up 30 drams; Sella went from 200 to 161. Orrit paid 5 of it.
```

One delivery feeds the town for a day (cycle 2 waited 1180 turns for the next
sitting), and four residents eating once a day is demand for ~4 fish a day
against a pond that returns 1 — so the kitchen is short whenever you come back.
Fishing is now limited by the ecology, not by demand.

`MerchantKitchenPart` gained a `Served` counter and a reader line, which is
where the player sees it: *"Neighbours have taken 3 meals here."*

**Regression, 06:40–07:20Z.** 1856 economy-area EditMode cases
(`Economy|Trade|Barter|Merchant|Kitchen|Choir|Morrowfast|FishTrap|Fishing|Settlement|WestBank|Provisioner`):
**1802 passed, 49 failed, 0 compile errors.** All 49 failures are the whole of
`ProvisionerConsignmentTests`, and they are **pre-existing**: with HEAD's copies
of every file I touched restored into the clone, the same suite still reports
51 total / 2 passed / 49 failed, byte for byte. Separately,
`FinalPipelineLeavesReciprocalTravelAndReachableEldersAndMerchants(729490642)`
failed once inside a large combined run and passes in isolation both with and
without this change — order-dependent static state, not this work. So this
change has no regression across the economy surface.

**Pre-existing defect worth its own pass:** `ProvisionerConsignmentTests`,
49 cases, about the provisioner's guaranteed lines, oil supply, satchel shells
and hearth consignments. That is early-game shop stock, so it may well matter to
this session's objectives. Recorded here rather than fixed in the same commit as
the kitchen work.

**Bench facts found on the way** (all measured, none assumed):
- The porter takes a stack of at most `MerchantPickupPart.MaxUnits`; a full fish
  trap holds `FishTrapPart.MaxHeld` = 4. A four-fish lot is one fish too many
  for one booking, and the post's own row says so.
- A quote needs the porter's clear walk to the loading point, so the next lot
  cannot be booked while the courier is still standing at the buyer's elbow. In
  play the world keeps ticking and it walks home; a bench that stops ticking the
  courier the instant the delivery lands will see "no booking" and should not
  read that as a defect. Pinned four ways by
  `ASecondLotCanBeBookedOnceTheCourierIsHome`.
- The farthest resident (Orrit, 30 steps) only eats when the nearer three are
  already fed, so a second lot *in the same day* is what reaches the far corner
  of the settlement. Pinned by `TheResidentWithAPurseActuallyPaysForTheirMeal`.
- A resident who sets out now keeps going while the kitchen has anything at all,
  and waits a turn at the counter between dishes. Before that, one gap in the
  stream sent a distant neighbour home on a 30-step round trip and the far side
  of the village never ate.
- Neither `LakePerch` nor `RoastedLakePerch` declares a `Stacker` in
  `Objects.json`, yet a perch stack of 4 works, so the part comes from an
  inherited blueprint. The patron's stacked-meal commit guard is therefore
  defensive and unexercised by current content.

### 06:00–06:58Z — §7, a trap you can make instead of buy

The measured entry cost was the problem: 35 drams for Orrit's mended trap, 70%
of the starting purse, before the player has any way to earn. There is now a
second trap, made rather than bought, through the systems that already exist.

**`WovenFishTrap`** — a fyke of knotflax cord. Three coils weave one through the
ordinary preparation-recipe verb (`weave_fish_trap`, the same system that makes
the field satchel out of two coils): no station, no tool, no merchant. It is a
real camp kit of its own kind (`camp-woven-fishtrap`), sets down on the same
`ShoreGround` beside the same fishable ponds, and **holds two fish where the
wicker weir holds four** — which is the whole difference between the trap you
can make and the trap you must buy. `FishTrapPart.Capacity` is now an instance
field defaulting to the old `MaxHeld`, so the wicker trap is unchanged and an
old save loads at four.

Measured at Morrowfast (`Receipts_TheThreeWaysIntoFishing`):

| route | drams | holds | where the cost falls |
|---|---:|---:|---|
| buy Orrit's mended wicker trap | 35 | 4 | drams, all at once |
| buy three coils from Orrit and weave it | 26 | 2 | drams, rather fewer |
| gather three coils and weave it | **0** | 2 | a detour and an evening |

Orrit stocks exactly three coils, so the shop route is there for a player who
would rather pay than walk. Gathering is free, which is the point: the
gatherer's livelihood now pays for the fisher's.

Guards, all measured:
- Two coils will not weave a trap and nothing is spent (`TwoCoilsIsNotEnoughForATrap_Counter`).
- Weaving is not an arbitrage: three coils sell for 3 and the trap they become
  sells for 3 (`WeavingCordIntoATrapIsNotAWayToMakeMoney`).
- One pond, two trap types, one supply: a wicker and a woven trap on the same
  pond of 7 took 4 and 2 in ten days and left 1
  (`AWovenTrapAndAWickerTrapShareTheOnePond`). More gear does not make more fish.
- The woven trap fills at two and says so, and the two fish come out of the
  pond's own stock (`TheWovenTrapFishesTheSameWaterAndFillsAtTwo`).

Discoverability without docs: the cord's own carried-item reader now says
*"Three coils weave a fish trap that holds two fish, where a bought wicker weir
holds four: set it on the shore of a fishable pond and come back for the
catch,"* alongside the existing lines about where to gather knotflax. The recipe
also appears in the pack recipe reference under field supplies, like every other.

**Second acquisition path, designed and not implemented:** renting or borrowing
Orrit's trap against a deposit. The tree's rental system is Ink-based and
weapon-shaped (`RentalSystem`, `RentalPart`, a Quartermaster dialogue), and
bending a livelihood tool onto a content-granted currency would undercut the
drams economy this session is about. Repairing a damaged trap found in the world
is the better second path and needs a broken trap placed somewhere with a reason
to look; not attempted tonight.

### §11, at the counter

A player standing at a short kitchen with fish in hand could not see the gap
between the counter rate and a delivery. Sella's reader now names both for the
lot actually carried: *"You carry 4 lake perch: 7 drams over the counter, up to
20 delivered."* The ceiling is the lot's own worth, which is what
`ShortageOffer` caps at; the exact payable figure still comes from the booking
row, because the porter's fare comes out of the same purse. No promise is made
that the booking cannot keep.

### 06:55–07:10Z — §14, the expedition, walked

`GatheredTrapExpeditionTests` plays the whole free route through the real verbs
and the real clock: real generated world at seed 64, real zones, real sources,
`FindPath` + `MovementSystem.TryMove` for every step, the authored harvest and
"gather into pack" rows, the real recipe, the real set-down verb, 1200 ordinary
turns at the water, the real take verb, the real loading post, the real porter
and a real payment. Nothing is given to the player and nothing is bought.

It is a **controlled bench, not a session played at a keyboard**: the player is
placed at each zone's ordinary arrival edge rather than travelling the overworld,
and the harness takes the turns. Labelled as such in the file.

```
step                                               turns  coils  fish  drams
arrived at the allotment (Overworld.2.6.0)            0      0     0     50
harvest (dry knotflax bundle)                        17      2     0     50
gather into pack (knotflax crop)                     22      4     0     50
wove the trap (weave fish trap · 3 knotflax cord)    23      1     0     50
carried it to Overworld.2.5.0, standing 8,13         23      1     0     50
set the trap down (set down east), holds 2           24      1     0     50
waited 1200 turns and took the catch               1225      1     2     50
walked to Sella Kettle                             1253      1     2     50
booked it: "send 2 lake perch to Sella Kettle (10 drams)"  1276
the porter carried it in (41 of his own turns)     1317      1     0     50
collected the payment                              1339      1     0     60
```

**Receipt:** 1339 turns (1.1 game days), of which 1200 were waiting on the trap.
0 drams spent, 10 earned, purse 50 → 60. The same two perch over her counter
would have paid **3**. One coil is left over and the trap is still standing.

The geography is tight and was not arranged: the cord allotment is one world
step west of Morrowfast (`Overworld.2.6.0`), the nearest fishable pond one step
north-west (`Overworld.2.5.0`), and the town is where the fish sells.

**Accessibility, measured** (`TheAllotmentHoldsEnoughCordForATrapOnFoot…`): from
the zone's eastern arrival edge, 16 turns of walking reach 4 coils — a dry
knotflax bundle (2, harvest) and a ripe knotflax crop (2, gather into pack). A
third crop is still at seed stage and offers only "clear young crop (no yield)",
which is honest. A trap needs 3.

**What this says about the two routes:**

| route | capital | fish a day | drams a day, delivered |
|---|---:|---:|---:|
| woven trap, gathered cord | 0 | 2 | 10 |
| Orrit's mended wicker trap | 35 | 4 | 20 |

The bought trap pays itself back in two whole deliveries and then doubles the
rate, which is the balance §7 asks for: the free route is a real livelihood and
the purchase is still worth making.

**Honesty bound — GUI play not achieved.** §14 asks for a session at the
keyboard. The owner's Editor is running (PID 2477) and must not be used for
tests; computer-use has no granted applications, and this project's own prior
experience (memory `live-editor-play-capture`, 2026-11-19) is that Unity's Input
System ignores injected and background key presses unless Unity is frontmost,
which needs full-screen control, which needs the owner present to approve. One
request will be made later in the session alongside the Mac build; if it goes
unanswered this stands as "play not achieved", and everything above remains a
controlled bench.

### Corrections landed

- `Receipts_FromAStumpCatchToTheSecondBowl` no longer divides by 55. It now
  names 55 as the generic camp trap's blueprint worth "which no counter
  charges", cites the measured 35-dram retail of Morrowfast's mended trap, and
  reports **whole** deliveries to recover the purchase (5A).
- `FlatPixelHarvestProducts` asserted timber's recipe tokens as `shape_haft`
  after an earlier slice added `make_wooden_hoe`; it had been failing on main.

### 07:12–07:30Z — 5D, the pricing sweep

`EarlyEconomyAccountingTests`: **15 of 15 pass on main**. The four failures I
noted earlier came from a stale, partial assembly (a run that executed the wrong
test class and whose log held CS0103 errors), not from the game. The ECO-01
clamp and the ECO-02 per-unit minimum hold.

The per-unit minimum's bulk question, answered against the actual blueprints
rather than by argument: of 25 stackable blueprints, **none** pays more than
half its worth at the worst trade performance. The minimum only binds for
value-2 goods (CoarseGrit, PreparedLiningClay), where a full stack of 20 fetches
20 of 40 instead of 14. The coupling worth knowing is that a **value-1**
stackable would sell at its full worth and ignore haggling entirely, because
`min(count, worth)` equals the lot's worth there; no such blueprint exists today.

### 07:30Z — §8 and §10, Tine's inn while the weir is gapped

Tine (`Overworld.13.7.0`) already ships a **fishing weir that is out of order**:
"The weir's stakes have rotted at the waterline; the perch go round it"
(`PlaceSites.json`, stage Fouled, severity 1). Nothing in the economy had
noticed. Now its innkeeper does.

**`PlaceDemands.json` + `PlaceDemandPart`**: a settlement whose own installation
is broken has one counter that buys what the installation used to supply, at the
lot's full local worth, until the installation is mended. Authored as data, so
no price rule anywhere names a particular item, and a malformed catalogue
installs no premium at all (four cases pin that).

Measured at Tine, seed 64, ordinary performance 0.35:

| lot | worth | ordinary counter | Tine's inn | paid |
|---:|---:|---:|---:|---:|
| 1 perch | 5 | 1 | 5 | 5 |
| 2 perch | 10 | 3 | 10 | 10 |
| 3 perch | 15 | 5 | 15 | 15 |
| 4 perch | 20 | 7 | 20 | 20 |

The reader says why, in the counter's own words: *"The weir is gapped, so the inn
has no fish of its own. Buys lake perch at what it is worth here, by the lot,
while that lasts."* After a lasting repair it says: *"The mended weir keeps the
inn in fish, so perch fetch only the counter rate here now."*

Bounds, all measured:
- **Finite and self-ending.** Mending the weir drops the quote from 15 to 5 and
  `IsShort()` goes false. No timer, no quest, no deterioration if nobody comes.
- **No arbitrage.** Buying a perch from the same short inn costs 14 and selling
  it back pays 5.
- **Capped at the purse** and at the lot's worth: purse 4 → 7 (the ordinary
  price, the demand adds nothing), purse 19 → 19, purse 200 → 20.
- **Nothing else is touched.** Dried meat, cord, timber and even *roasted* perch
  all quote below their worth at the same counter.
- **Local.** Exactly one of Tine's ten counters carries it, and no counter at
  Morrowfast does.
- **Survives save/load** with the lots it has taken in.
- Removing the one line in `TradeSystem.GetSellPrice` fails three of the tests,
  so they are not vacuous.

**The regional relationship this makes real (§10).** Every lake perch in the
world comes out of Stump country (`SprayPool` is the only `FishWater`
blueprint, and only Stump builders place it). Tine is a Spread lakeside village
whose own weir is down. So fish carried from a Stump pond to Tine's inn fetch
2.9× what any ordinary counter pays — and if the player ever mends the weir, that
trade closes and the fisher must carry to Morrowfast's Second Bowl instead. Two
settlements now want the same catch for different reasons, and one of them can
be put beyond needing it.

**Second relationship identified, not implemented:** Cinderhold's mine pump is
broken and its smith already has a stock project bound to it, so the pump's
repair materials (2 IronSpikeComponent + oak + a leather binding) are a
Beating-to-Cinderhold supply run with a shop-stock consequence already wired at
the far end. It needs no new system, only the demand row and a verified bill.

**Open follow-on:** mending the weir currently only ends a premium; it should
also *give* the inn fish (one perch a day onto its shelf, capped), which would
close the loop into the kitchen and patron systems already shipped. Designed,
not built.

### 07:46–07:53Z — the general store had no stock at all

While sweeping the economy suites I kept seeing `ProvisionerConsignmentTests`
fail 49 of its 52 cases on main, reproduced on HEAD without any of my changes.
Every failure died in the same place: `MerchantStockService.Reconcile` returned
false for an ordinary provisioner.

The cause, found by probing each gate in turn and then reading the deferral
diag: a consignment fills each staple line as **one stack**, and a guard added
on 2026-11-23 throws when a line's floor is above one but the good does not
stack that far. `ProvisionerStock` asks for **two tonic flasks** — a liquid
vessel, which deliberately does not stack. The throw voids the whole
consignment, so from 2026-11-23 until tonight **the provisioner, the first shop
most players meet, had no managed shelf at all**: no flask, no waterskin, no
dried meat, no torch, no lamp oil, no satchel. Not in tests, and not in play.

Fixed by authoring one tonic flask instead of two, which is all a line can hold,
and then pinning the general rule so it cannot come back quietly:

| profile | staple | floor | stacks to |
|---|---|---:|---:|
| FarmerStock | CandyCarrotSeed | 3 | 99 |
| FarmerStock | EmberwheatSeed | 2 | 99 |
| ProvisionerStock | DriedMeat | 2 | 99 |
| ProvisionerStock | LampOil | 3 | 99 |
| WeaponsmithStock | IronSpikeComponent | 2 | 99 |

and a counter-check that four unstackable staples are still authored at one, so
the gate is not vacuous. A fresh provisioner now stocks all nine lines: flask 1,
tonic flask 1, waterskin 1, dried meat 2, starapple 1, torch 1, carrot seed 1,
lamp oil 3, satchel 1. The deferral diag now carries the exception's own message
and the profile id, because `{"reason":"InvalidOperationException"}` told a
debugger nothing.

Put the floor back to two and the new test names the exact fault while the shelf
refuses to build, so the fix is the one digit it claims to be.

`MerchantStapleLine|ProvisionerConsignment`: **54 of 54 pass**, up from 3 of 52.

### 07:54–08:00Z — §13, what every recipe does to the material's worth

Measured from the real blueprints rather than argued about. Material worth is the
input's Commerce value times the units a recipe takes; product worth is the
product's own.

| recipe | material | n | worth in | product | worth out | delta |
|---|---|---:|---:|---|---:|---:|
| shape_haft | SalvagedTimber | 1 | 3 | FieldHaftComponent | 3 | 0 |
| make_camp_guard | SalvagedTimber | 3 | 9 | CampGuard | 9 | 0 |
| make_camp_pump_intake | SalvagedTimber | 1 | 3 | CampPumpIntake | 0 | −3 |
| **make_camp_box** | SalvagedTimber | 4 | 12 | CampBox | **40** | **+28** |
| make_field_satchel | KnotflaxCord | 2 | 6 | FieldSatchel | 8 | +2 |
| make_wooden_chest | SalvagedTimber | 6 | 18 | BaseChest | 0 | −18 |
| make_wooden_hoe | SalvagedTimber | 2 | 6 | WoodenHoe | 0 | −6 |
| weave_fish_trap | KnotflaxCord | 3 | 9 | WovenFishTrap | 10 | +1 |
| make_tonic_flask | FireClay | 1 | 1 | TonicFlask | 3 | +2 |
| make_clay_flask | FireClay | 2 | 2 | ClayFlask | 5 | +3 |
| braid_binding | KnotflaxCord | 1 | 3 | PlainCordBindingComponent | 3 | 0 |
| **shape_head** | Tepuibone | 1 | **30** | TepuiboneHeadComponent | 5 | **−25** |
| bandage | KnotflaxCord | 1 | 3 | KnotflaxBandage | 2 | −1 |
| concentrate_mendleaf | MendleafSprig | 2 | 12 | ConcentratedMendleaf | 6 | −6 |
| detox_grove_red | GroveRed | 1 | 18 | CleansedGrovePulp | 12 | −6 |

Five gain, four lose, three break even, three make something no counter buys.
**The shape of that is right** and I did not retune it: the losers are
consumables and tools whose point is the use (a bandage stops bleeding; a hoe
tills; a chest holds), and the gainers gain little. Nothing here is a resale
machine.

**What was wrong was that the player could not know.** A recipe row said "Uses 1
knotflax cord" and nothing about the fact that the coil is worth more than the
bandage, or that a wooden hoe is worth nothing at any counter. So the rows now
carry one computed sentence:

- `bandage: 1 cord, stops bleeding only` → *Uses 1 knotflax cord. Worth less
  prepared: 3 drams of material become 2.*
- `weave fish trap · 3 knotflax cord` → *Worth more prepared: 9 drams of
  material become 10.*
- `make wooden hoe · 2 timber` → *No counter buys this one: make it to use, not
  to sell.*

It is computed from the same Commerce values the table reads, so it cannot drift
from the content, and it says *worth*, not price, because a counter pays a
fraction of either — the §5A lesson about the trap that "cost 55".

**Two observations recorded, not acted on:**

1. **CampBox is the one outlier at +28** (4 timber worth 12 → a box worth 40).
   Timber comes from trees, which are everywhere, so "chop, build a box, sell
   it" pays about 14 drams a box at ordinary performance — more per hour than
   the fishing routes measured tonight. It is bounded by purses (a trader floors
   at 100 drams per restock), by the box's weight of 12 and by travel, so it is
   not unlimited; and an artisan livelihood paying well is what §3 asks for. But
   it sits oddly beside `make_wooden_chest`, which spends 6 timber on a chest
   worth nothing at all. If the owner wants those two reconciled, the honest fix
   is a value pass on the two storage fixtures, not a change to the recipes, and
   it would change an authored purchase price (a camp box retails at 115), so I
   left it for a decision rather than quietly retuning it.
2. **shape_head burns a 30-dram tepuibone into a 5-dram part.** The row already
   names the payoff ("1d3/−1PV"), and now also names the cost. Whether a 1d3
   cudgel head is worth a tepuibone is a weapon-balance question, not an
   economy one.

### 08:00–08:04Z — §12 / ECO-04, the trap's yield curve and the time accounting

One untouched pond, seed 64, both traps set down through the real verb. A catch
period is 600 turns; a day is 1200. The pond this seed gave held 7.

| elapsed | wicker weir (holds 4) | woven trap (holds 2) |
|---|---:|---:|
| ¼ day | 0 | 0 |
| ½ day | 1 | 1 |
| 1 day | 2 | 2 |
| 2 days | 4 | 2 |
| 4 days | 4 | 2 |

Reading a trap changes nothing: the pond still projected 7 of 7 afterwards.

**Attention pays nothing.** One trap was brought up to date six times across two
days, as though the player stood on the bank; another, on its own pond, was left
alone with its zone not even loaded and read once at the end. Both held 4. Time
fills a trap, not attention.

**But a shared pond is first come, first served** — and this is worth the
owner's attention. My first version of that comparison put both traps on the
*same* pond, and the watched one took 4 while the one left alone got 3: the pond
of 7 was emptied, and the trap that was read first claimed the fish. That is the
finite supply working as designed, not an accounting slip, and it means a fisher
with two traps on one pond should haul the one they care about first. Nothing in
the game says so; the reader names the water and the next fish but not the
competition.

**A full trap banks no time.** Three idle days after filling, the next fish still
costs a whole period from the moment you empty it. Deliberate, and now pinned
with the figure.

**Save and load at four stages changes nothing:**

| stage | held | part period | restored held | restored part period |
|---|---:|---:|---:|---:|
| half a period in | 0 | 300 | 0 | 300 |
| one fish, half a period | 1 | 300 | 1 | 300 |
| full | 4 | 0 | 4 | 0 |
| emptied, pond spent | 0 | 0 | 0 | 0 |

A spent pond gives a standing trap nothing until something regrows, and one
regrowth period later it offers exactly one fish, which the trap then takes. No
fish is minted by a reload and none is lost.

### 07:32–07:45Z — 5B, the restored world

Recorded in the commit `93e553cf5` and summarised here: the whole session goes
through `GameSessionState` and every figure afterwards comes from the entities
that came back. Cook's purse 200 before and after, player's 50, shelf 0, out of
stock, order Ready, loading point and porter present, four patrons, and the
counter's reader identical to the character. A booking made in the restored
world quoted 15 and paid 15 after 39 restored porter turns, with three perch on
the restored shelf and the fare out of her own restored purse. Thirteen ordinary
restored town turns later the neighbours had eaten both dishes and the shortage
had reopened.

The one thing that would not work at first was my own bench:
`MaterialReactionResolver.Factory` was unset, so `CookingService` failed closed
with `no_factory` and she never cooked. Diagnosed by printing the restored
stove, the perch's custody and the kitchen's own fields, not by guessing.

### 08:10–08:55Z — §14's contrasting route: the gatherer-artisan, no fishing at all

Same seed, same world, same starting purse, and never a pond. The player buys a
cutting tool, chops two trees at the allotment one world step west of
Morrowfast, builds a camp box out of the timber and sells it to the mender.

| step | turn | timber | drams |
|---|---:|---:|---:|
| arrived at the allotment | 0 | 0 | 50 |
| bought a hatchet for 35 | 1 | 0 | 15 |
| chop for timber (3) | 79 | 3 | 15 |
| chop for timber (3) | 83 | 6 | 15 |
| built the camp box | 84 | 2 | 15 |
| carried it to Orrit Coilstitch | 97 | 2 | 15 |
| sold the box | 98 | 2 | **29** |

The row the artisan sees, with tonight's §13 sentence on it:
*[make camp box · 4 timber] Uses 4 salvaged timber. Worth more prepared: 12
drams of material become 40.*

**98 turns — a twelfth of a game day — for 14 drams.** The same six timber sold
unworked over the same counter would have fetched 6. The hatchet pays for itself
in three boxes and then keeps cutting; 66 timber sources stand in that one zone.

**And the gate I found on the way.** Every timber source refuses an ordinary chop
without a cutting tool — "Salvaging timber requires a sound hatchet in your pack
or hand" — and the only tool on the nearby mender's shelf that cuts wood was a
**pair** of daggers. A lot is bought whole, so it cost 58 drams against a
starting purse of 50: measured by actually attempting the purchase, not
inferred. The whole timber livelihood was shut to a new character by eight
drams. His shelf now also carries one hatchet at 35 — the same price as the
mended fish trap beside it — in both places his stock is authored (the opening
shelf in `MorrowfastContent` and the `MorrowfastMenderStock` table that
restocks him), which is what the existing tripwire test was there to catch.

### The two livelihoods side by side

At ordinary neutral performance 0.35, no regional premium:

| what you carry in | worth | counter pays |
|---|---:|---:|
| 2 lake perch (woven trap) | 10 | 3 |
| 4 lake perch (wicker weir) | 20 | 7 |
| 4 salvaged timber, unworked | 12 | 4 |
| **1 camp box (4 timber)** | 40 | **14** |
| 3 knotflax cord, unworked | 9 | 3 |
| 1 woven fish trap (3 cord) | 10 | 3 |

| route | up front | elapsed | active turns | earned | where |
|---|---:|---:|---:|---:|---|
| gathered trap, delivered | 0 | 1339 turns (1.1 days) | ~139 | 10 | Morrowfast kitchen |
| gathered trap, over the counter | 0 | same | same | 3 | any counter |
| the same catch at Tine while its weir is gapped | 0 | plus the carry | — | 10 | Tine's inn |
| hatchet and one camp box | 35 | 98 turns (0.08 days) | 98 | 14 | Morrowfast mender |

The fishing route's elapsed time is mostly the trap working while the player is
elsewhere, which is the point of it; the artisan route is all active turns. So
they are not competing for the same minute, and a player doing both is strictly
better off — which is what §3 asked for.

### 08:55–09:20Z — §8's second specialized buyer: the Drowned Ledger's quartermaster

Tine's inn buys fish because its weir is gapped. The second buyer runs the
relationship the other way: **the Sodden has no sound timber, and the Spread has
66 trees in a single zone.** The Drowned Ledger is a survey camp whose line is
out, and whose own repair text says why — "You drive oak down past the soft peat
into the firm." Its stakes keep bending. So its quartermaster buys salvaged
timber at the lot's full worth while the line is out.

Measured at seed 64, performance 0.35, against an ordinary counter in the same
settlement (its own innkeeper):

| lot | worth | the inn pays | the quartermaster pays |
|---:|---:|---:|---:|
| 1 | 3 | 1 | **3** |
| 2 | 6 | 2 | **6** |
| 3 | 9 | 3 | **9** |
| 4 | 12 | 4 | **12** |

Three times the ordinary rate, and the demand is one more authored row (the
catalogue now holds two), not code.
Mending the line drops the quote for four timber from 12 to 4 and the reader
changes to say why. The round trip is a loss at every size — the camp pays 12
for four timber and asks 35 for the same lot — so neither premium can be farmed
by buying the goods back, which is structural rather than patched: a demand pays
at most the lot's *worth*, and buying costs worth divided by performance.

**Which traders could host a demand at all.** Probed, not guessed: the five
places that own a repairable site are Tine (Weir), the Drowned Ledger
(SurveyLine), Cinderhold (Pump), Gantry (GuestPole) and Wellmeet (Scales), and
every one of them staffs a full counter list (elder 120, merchant 500,
quartermaster 150, innkeeper 250, villagers 100, plus a weaponsmith 300 at
Cinderhold).

**The second relationship I identified and did not implement, with the reason.**
Cinderhold's flooded lower level stops its mine, and its smith's consignments
already gain a sounding rod when the pump runs, so an iron demand there looked
obvious. It fails the supply test: nothing a player can gather or craft produces
`IronSpikeComponent`, the smith *sells* the repair iron (the elder's own pitch
says so), and a demand for goods the player can only buy at 2.9× worth and sell
back at 1× worth is a trap, not a livelihood. The same test killed an oak-haft
demand at the Ledger: `shape_haft` makes a *field* haft worth 3, not the oak
haft worth 8, so there is no production route. Recorded rather than shipped.

### §15 — the economic receipts, consolidated

Every figure below is one of four kinds, marked: **[M]** measured in a real
transaction or a real action through the game's own systems; **[C]** a controlled
experiment (a fixture state set deliberately, then measured); **[A]** analysis
over authored data without running the game; **[P]** actual play through the
input path — of which there is **none** tonight, and that is stated plainly.

**The character.** Ordinary `Player` blueprint, Ego 16 → trade performance
**0.35** [M], 40 hitpoints, starting purse **50 drams** [M], neutral standing
with every faction. Seed **64** throughout.

**Money.** Fishing route: 0 spent, 10 earned [M]. Artisan route: 35 spent on a
hatchet, 14 earned on one box, purse 50 → 29 [M]. No money was granted to a
player entity in any receipt; the starting purse is the blueprint's own.

**Purchases.** One hatchet at 35 [M] (and the refused dagger pair at 58 [M]).
Three knotflax cords are *gatherable*, so the woven trap's cash cost is 0 [M];
bought instead, the three cords cost 26 [M].

**Sales.** Two perch to a short kitchen, 10 [M]. One camp box to the mender, 14
[M]. Four perch to Tine's short inn, 20 [C]. Four timber to the Drowned Ledger's
short quartermaster, 12 [C]. The same lots at ordinary counters: 3, 4, 7, 4 [C].

**Materials.** 3 knotflax cord → 1 woven trap [M]. 6 salvaged timber → 1 camp box
+ 2 left over [M]. The full fifteen-recipe worth table is §13 above [A].

**Equipment.** One hatchet, kept [M]. One woven trap (capacity 2) or one bought
wicker trap (capacity 4) [M].

**Travel.** Fishing: Morrowfast → the allotment → a pond → back, 1339 turns in
all [M]. Artisan: 79 turns to the first tree, 13 to carry the box to the counter
[M]. Tine and the Drowned Ledger were reached by their own zone addresses in
controlled fixtures, not walked [C].

**Active time versus passive production.** Fishing: ~139 active turns, 1200 turns
of the trap working unattended [M]. Artisan: 98 turns, all active [M]. The trap
yield curve — ¼ day 0, ½ day 1, 1 day 2, 2 days 4 (wicker) — is [C].

**In-game time.** 1.1 game days for the fishing receipt, 0.08 for the artisan
[M]. One day is 1200 turns; a trap period is 600 [A].

**Injuries.** The choir-iron offering cost 8 of 40 hitpoints [M]. No combat in
either livelihood receipt; no healing, no protection flag, no injuries otherwise.

**Relationships.** The blood offering paid +5 Choir regard [M]; mining the vein
would cost −15 [A]. No standing changed in either livelihood receipt [M].

**Infrastructure.** Nothing was mended in the receipts. Mending Tine's weir drops
a four-perch lot from 20 to 7 [C]; mending the Ledger's line drops four timber
from 12 to 4 [C]; both are the consequence, in the player's favour or not.

**Purchases avoided.** The woven trap avoids a 35-dram purchase [M]. The
provisioner fix restores nine staple lines that had been unbuyable — flask,
tonic flask, waterskin, 2 dried meat, starapple, torch, carrot seed, 3 lamp oil,
satchel [C].

**Remaining stock.** After the fishing receipt: one woven trap, set, with 0 fish
banked and a pond holding 5 of 7 [M]. After the artisan receipt: one hatchet, 2
salvaged timber [M].

### 10:00–10:40Z — the close: cold-eye pass, final sweep, build

**Cold-eye review (CLAUDE.md Q1–Q4) over tonight's slices.**
- *Q1 symmetry.* `TradeUI.MoneyLine` is deliberately asymmetric — one purse while
  buying, two while selling — because the buying side's number is already the one
  you spend against. Written into its doc comment so the next reader does not
  "fix" it.
- *Q2 cross-feature consistency.* Both demand rows carry identical fields and
  both readers end on the same shape of sentence; the catalogue test now asserts
  each row by place, table, site and blueprint rather than counting them.
- *Q3 counter-check completeness.* One gap found and closed: Tine's demand had a
  save/load counter-check and the Ledger's did not, although a demand is attached
  by stock table at restock and nothing would have noticed if only the first
  survived. `TheCampsDemandSurvivesASaveAndLoadToo` now pins it (17/17).
- *Q4 doc-vs-impl drift.* One line in this document still said the demand
  catalogue held one row. Corrected.

**Final sweep.** 3522 tests over the economy and its neighbours: 3513 passed, 4
failed, and all four reproduce on the base commit `bfd6cc705` — verified by
syncing a detached worktree of the base into the clone and re-running those two
classes (38 tests, same 4 failures). An unfiltered run of everything was
attempted first and did not finish in 84 minutes; it was stopped to free the
clone for the build.

**Build.** Rebuilt at the final milestone: `Succeeded errors=0 warnings=4
seconds=37.6`, 553 MB, smoke-launched to "DONE. Zone has 2717 entities" with
zero errors in `Player.log`, then closed. The first attempt failed because the
clone sync deletes the clone-only build entry point; recorded in the report
rather than hidden.

### 10:40–11:05Z — the trap reader says when two traps share one water

The §12 yield curve turned up a confusion I recorded and then fixed: two traps on
one pond of seven came up four and three, and nothing told the player they were
competing. The pond's own state was already legible ("the pond looks thin"), but
not *attributable* — which reads as a bug in the trap.

The trap's reader now names it:

    one trap on the pond:   Holds 0 fish. The pond looks full of fish. The next fish is due around Dusk.
    two on the pond:        … full of fish. Another trap works this same water. The next fish is …
    three on the pond:      … full of fish. 2 other traps work this same water. The next fish is …

A trap on a different pond does not count, measured on a second independent pond
in the same zone. The clause is reader-only — it scans standing traps when
somebody examines one, never per tick — and no catch behaviour changed: the
ecology was already right, only silent.

### 11:05–11:35Z — §9's lasting benefit: the mended weir feeds the inn it supplies

Tonight's Tine premium created a problem worth fixing in the same night. The inn
pays travellers full worth for perch **because its weir is gapped**; mending the
weir ends the premium. So, as shipped at 07:31Z, helping that settlement cost
the player money and gave nothing back — exactly the shape §9 warned about from
the other side ("avoid automatically refunding every financial sacrifice" — and
equally, do not make helping a pure loss).

The machinery already existed: `MerchantStockService.ProjectSupply` binds a
merchant's future consignments to a repaired settlement site. Tine's inn now has
a profile of its own — Tine only, no staple lines, no choices, so its ordinary
shelf is still its loot table's business — and one addition:

    weir out:          Mend the fishing weir to put the inn's own fish into future consignments.
    just mended:       Weir mended: the inn's own perch joins the next consignment.
    next consignment:  Weir supply included: a roast perch in each new consignment.
    the inn's consignment now holds: roasted lake perch

**The choice is now legible on both sides**, measured separately:

| | weir gapped | weir mended |
|---|---|---|
| four perch carried in | pays **20** | pays 7 |
| the inn's own shelf | no fish of its own | **a roast perch in every new lot** |

A patched weir earns nothing lasting (only `StableRepair` or better counts), an
inn anywhere else gets nothing from Tine's weir and takes no scheduled
consignment at all, the lot already on the shelf is not retrofitted, and three
further lots still carry exactly one perch each — not a growing pile.

### 11:35–11:55Z — §12's full and obstructed storage, and what it turned up

The collect rows promise two things in words that nothing had measured: "Moves as
many fish as you can carry to your pack" and "The fish stay in the trap if the
box is full."

| the pack | carried | left in the trap | on the ground | pond |
|---|---:|---:|---:|---:|
| room for two, four fish waiting | 2 | 2 | 0 | unchanged by the transfer |
| room for none, two fish waiting | **1** | 1 | 0 | unchanged |

Custody holds in both cases: every fish is in the trap, the pack or nowhere else,
and the pond is never charged twice for a transfer. Taking the rest once there is
room brings all four out.

**The finding, recorded rather than changed:** a pack with *no* room still takes
one fish. That means the action never dead-ends on a full pack — which looks
deliberate — but it overfills the pack by one item and no text anywhere says so.
Changing it is the owner's call: made strict, a loaded player could not empty a
trap at all; left as it is, the carry limit has a one-item exception nobody has
written down.

### 11:55–12:20Z — the tally nothing wrote, the record that said nothing, and a missing icon

Three defects from tonight's own work, found by asking the questions CLAUDE.md's
cold eye asks rather than by a test failing.

**1. `PlaceDemandPart.Lots` had no writer.** The reader's sentence "Has taken 3
lots from travellers." could never appear in the game: the field was declared,
read, saved and loaded, and no production code ever incremented it. A completed
sale of the wanted goods under the premium now counts one lot, and nothing else
does — not cord sold at the same counter, not perch sold after the weir is
mended. What the counter already owes a traveller is not forgotten when the weir
is mended, which is the point of the sentence:

    after three lots: The weir is gapped, so the inn has no fish of its own. Buys
      lake perch at what it is worth here, by the lot, while that lasts. Has taken
      3 lots from travellers.
    after mending: The mended weir keeps the inn in fish, so perch fetch only the
      counter rate here now. Has taken 3 lots from travellers.

**2. A sale's record did not say a shortage had moved the price.** CLAUDE.md's
observability rule is that every gate emits a record; a premium that silently
triples a price is exactly the thing a future "why did this counter pay 20 and
not 7?" needs. The existing `trade/Sold` record now carries it:

    {"itemName":"lake perch (x2)","itemId":"2697","price":10,"dramsAfter":60,"perf":0.35,"shortage":true}

and `"shortage":false` once the weir is mended. No new record and no new channel,
so nothing floods: it rides the committed-sale path only, not the quote path the
trade screen walks every frame.

**3. The woven trap had no inventory icon.** `EveryPortableBlueprintAndStorageOwnerHasAnIcon`
listed nine blueprints without one; eight of those fail identically on the base
commit (A/B'd), and the ninth was mine. It now maps to the wicker trap's frame —
deliberate reuse of approved art, the same way its world body reuses the trap's,
not a new sprite. Recorded as owed: a trap woven of cord should eventually have
an icon of its own.

### 12:20Z — a finding I am not acting on: the saved-part golden is 53 parts behind

`Docs/MACHINE-ARCHITECTURE-SPEC.md` C1/S1 keeps a golden file of every Part and
its saved fields, at `Assets/Tests/EditMode/Gameplay/Save/SavedPartContract.txt`.
Its header says `# parts=422`. A regeneration run in the clone produces **475**.

Nothing is broken: the gate that matters — "every golden Part and field still
exists unchanged" — is green, so no save surface has been removed or retyped.
What has happened is that the file has stopped *documenting* new parts. The 53
missing ones include tonight's two (`PlaceDemandPart`,
`SettlementMealPatronPart`) and 51 from earlier work, most of them the machine
and camp program (`AnvilWorkPart`, `CampPumpIntakePart`, `CargoSledPart`,
`CartHarnessPart`, `BrineRimStockPart`, `AIMiddayShadePart` and the rest).

I am leaving it alone deliberately. Regenerating is one command, but it would
enshrine 51 parts of someone else's work in a commit of mine, and the spec says
regeneration is for additions the owner knows about. The owner's command is:

    COO_REGENERATE_SAVED_PART_CONTRACT=1 <unity> -runTests \
      -testFilter SavedPartContractTests   # writes the golden, 422 -> 475

### 12:40–13:05Z — the gatherer's receipt, the third lifestyle measured

§3 names several livelihoods; I had measured two. This is the third, on the same
seed and the same world: a player who owns no tools, buys nothing and kills
nothing. The test assumes nothing about what there is to gather — it surveys four
real zones and asks each source what a bare-handed player may do with it.

**What the opening region gives bare hands** (seed 64, four zones):

| source | count | yields | worth | bare hands |
|---|---:|---|---:|---|
| Tree | 62 | salvaged timber | 3 | nothing — `Harvest[missing-hatchet]` |
| HollowLog | 3 | salvaged timber | 3 | Open |
| CompostCache | 3 | **gold coin** | 1 | Harvest |
| RepairClayBank | 1 | fire clay | 1 | Harvest |
| DryClaySpoilHeap | 1 | dry clay spoil | 4 | Harvest |
| RepairCordBundle | 1 | knotflax cord | 3 | Harvest |
| MushroomRing | 2 | mushroom | 3 | Harvest |
| LateKnotflaxStand / RainClaySeam / RainFallenSealbark / RepairTimberPile | 4 | seed heads, spoil, slat, timber | 0–4 | Examine only |

**11 sources yield to bare hands; 66 hold something and will not give it up
without a tool.**

**The expedition:** 5 gathering actions, 202 turns, **7 drams net** — 0.03 per
turn. 166 of those turns were walking, which is as much this harness's doing as
the game's (it drops the player at the zone's east edge and the sources lie
west), so read the rate as a floor.

**The finding.** The most abundant thing bare hands can harvest is the compost
cache, and what it yields cannot be sold: "You can't trade gold coin (x3)". That
is EC2 working as designed — coins were made `NoTrade` to stop a dram-minting
round trip — but the consequence is that a gatherer's richest bare-hands yield is
worth nothing to them. `KnotflaxSeedHeads` is worth 0 as well.

**The three lifestyles side by side**, all on seed 64:

| lifestyle | outlay | measured return | per turn |
|---|---:|---|---:|
| artisan (hatchet) | 35 | 14 drams in 98 turns, one camp box | 0.14 |
| fisher (mended trap) | 35 | one perch per 600 turns, 4 held; 5–12 a lot at a short counter | — |
| gatherer (nothing) | 0 | 7 drams in 202 turns | 0.03 |

So **the tool is the livelihood**: 35 drams out of a 50-dram opening purse turns
0.03 a turn into 0.14, and opens 66 timber sources that bare hands cannot touch.
Bare-handed gathering is the way back from a spent purse, not a lifestyle — about
five trips to afford a hatchet. That reads as credible progression rather than a
defect, but it is now measured instead of assumed, and the unsellable compost
yield is worth the owner's attention.

**Corrected before publishing:** my own first draft of this receipt printed "77
sources are open to bare hands" about a zone holding eleven, because it counted
Examine and Break as gathering. The counting now requires a row that actually
puts the yield within reach, and the test says so where the mistake was made.

### 13:05Z — the coin asymmetry, read in the source, and why I stopped short of fixing it

Chasing the gatherer's unsellable harvest into the code found the real shape of
it. A gold coin is **currency on two of the three paths that can acquire one**:

- `PickupCommand.cs:165` — `bool gold = … BlueprintName == "GoldCoin"` →
  `credit = quantity * 5`, deferred into the transaction, coin never packed.
- `TakeFromContainerCommand.cs:195` — the same, five drams a coin.
- `HarvestablePart.cs:328-344` — the packing loop calls
  `inventory.AddCraftedUnitWithinCapacity(item, …)` for every product, coins
  included. No credit, so the coin lands in the pack, and it is `NoTrade`.

So the same coin is worth five drams if you find it on the ground or in a crate,
and nothing at all if you harvest it out of a compost cache. Three caches in the
allotment hold the gatherer's richest bare-hands yield, and all of it is dead
weight.

**I did not fix it, deliberately.** Crediting currency inside that packing loop
has to join the loop's rollback (`restore`, `receipt`, `droppedItems`,
`DeferCurrencyCredit`), and getting that wrong mints drams on a refused or
rolled-back harvest — the exact bug class EC2 was opened to close. With under two
hours left and nobody awake to review it, a careful fix in the most
transaction-heavy path I touched tonight is the wrong risk. It is written up as
the top remaining item with the three file:line references above.

**A third fact that settles it: the cache is a lottery.** A second attempt wrote
the fix's RED test properly — harvest a cache in the real allotment, expect the
coin on the ground and five drams for picking it up. It went red on the wrong
line, because the harvest said *"You harvest compost find, but find nothing worth
keeping."* `CompostCache` rolls a yield chance below 100, which is why the
expedition's first cache gave nothing and three caches produced three coins. So
a deterministic test of the credit needs control of that roll, which I did not
have time to build honestly. I removed the test rather than commit a red one.

**An experiment that failed and is worth recording:** I wrote a test to pin
today's behaviour (harvest pays nothing, pickup pays five). It failed in a way
that was not the defect: the pickup refused with no message, and adding the test
made the gathering expedition in the *same* file earn nothing. That smells like
static gathering-claim state shared between tests (`LocalGatheringClaims`)
rather than a product bug, so the pin would need its own isolation to be honest.
I removed it rather than ship a test whose failure mode I had not understood, and
rather than spend the remaining time on test-order coupling. The receipt in
`Receipts_TheGathererExpedition` already shows the defect in play: three coins in
the pack and "You can't trade gold coin (x3)" at the counter.

---

### 13:05–13:20Z — the coin fix, attempted properly, and reverted

Having written the finding up, I went back and did it the right way round, because
the obstacle turned out to be solvable: `HarvestablePart.YieldChance` is a public
field, so a test can set the cache's roll to 100 and stop the lottery deciding a
credit test. That is a controlled setup and the test says so on the line where it
happens.

**RED, on the right line:** `compost find: yields 1-3 x GoldCoin at 60%` →
"You harvest compost find: 1 x GoldCoin." → **1 coin packed, 0 on the ground,
purse unchanged at 50.**

**The fix I tried:** in the packing loop, divert a coin to the ground where a drop
cell exists (`IsLooseCurrency(item, dropCell)`), so the audited pickup path does
the paying, plus a message that reads sensibly when nothing was packed. No new
currency code, no new rollback: the loop already drops what a pack cannot take.

**GREEN:** "You harvest compost find: 2 x GoldCoin, left on the ground." → 0
packed, 2 on the ground, step onto them, `InventorySystem.Pickup` → **purse 50 →
60.** Ten drams where the player used to get dead weight. (`PerformAction` is the
wrong entry point for a loose coin, by the way: a coin publishes no action row.
`InventorySystem.Pickup` is what the key press reaches.)

**Then the wide sweep said no.** `ActualCacheRollConsumesOnlyCacheAndRevealsExistingNativeRow(True)`
fails with it: that test expects the compost row underneath the cache to be
revealed, and my coin now sits in that cell. That is an existing, deliberate
expectation about what a cache leaves behind — not a stale assertion for me to
rewrite at 01:20 with nobody awake.

**So I reverted the production change** (`HarvestablePart.cs` is byte-identical to
HEAD again) and kept the test, marked `[Ignore]` with the whole story in its
reason, so the next person starts from a written-down RED instead of from this
paragraph. The same wide filter also showed eight failures in suites I had not run
before (SpawnRing3D import, campfire flavour, bounded stock distribution, the
vessel matrix, stack-value rounding). I am not claiming those are pre-existing on
evidence I do not have — what I can say is that my change is reverted, so the tree
those suites run against is exactly HEAD's.

## Where to pick this up

Everything below is current as of the last commit of the session. Nothing is
half-applied: every commit is self-contained, pushed, and remotely confirmed.

**Read first:** `Docs/OVERNIGHT-ECONOMY-REPORT-2026-12-11.md` — the twelve-part
morning report, with the measurements, the commit table and the honest limits.
This file is the working log behind it, in time order.

**The state of the tree.** `main` at the session's head. The 87 pre-existing
modified tracked files and the untracked `ArtSource` clutter are untouched. The
Mac app at `/Users/steven/coo-builds/overnight-economy-2026-12-11/CavesOfOoo.app`
was built after the last runtime commit and smoke-launched clean; the three
commits after it are tests and documentation only.

**How to verify anything here.** The clone runner, never the owner's Editor:

    /private/tmp/claude-501/s/497676767005/scratchpad/run.sh "<filter>" <name>

(that scratchpad is session-local and will be cleaned up; the durable equivalent
is `Tools/CloneVerification/` plus `/Users/steven/coo-verification/clone`.) The
last full economy sweep was 3943 tests, 3933 passed, 4 failed — and those four
fail identically on the base commit `bfd6cc705`, A/B'd in a detached worktree.

**The four pre-existing failures**, so nobody rediscovers them:
`RealInventoryApplyTreatsOnceAndPaysOneActionOnlyAfterCommit("valid")` and three
cases of `ActualNativeOwnersCarryUsefulContextWithoutInventedHarvestStock`
(Overworld.11.9, 12.10, 11.11).

**The next three things I would do, in order.**

1. **The harvested coin** (`HarvestablePart.cs:328-344`). The recommended fix is
   in the report: leave a coin yield on the ground where the branch already
   exists, so the audited pickup path pays for it; guard it on a drop cell
   existing. A deterministic test needs control of the cache's yield roll —
   `CompostCache` rolls below 100, which is what defeated my second attempt.
2. **A GUI play session.** Everything in this log is measured through real
   commands in the real world, but nothing was played at a keyboard: the owner's
   Editor was running all night and must not be driven, and computer-use had no
   granted applications. The fishing and artisan routes are the two to play.
3. **A second settlement for the meal patrons.** `SettlementMealPatronPart` is
   generic and attached by data; Morrowfast is the only place that uses it. Tine
   or the Drowned Ledger would prove the system travels.

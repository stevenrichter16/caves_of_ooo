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

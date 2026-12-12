# Overnight economy session — morning report
**2026-12-11, 05:25Z to 13:25Z. Base `bfd6cc705`, head `4869d538d` — nineteen
commits, every one pushed to `origin/main` and confirmed remotely.**

Working notes, measurements and the per-objective detail live in
[the session doc](OVERNIGHT-ECONOMY-SESSION-2026-12-11.md). This file is the
report the brief asked for, in its order.

---

## 1. Everything implemented

Nineteen commits, all pushed to `origin/main` and confirmed remotely
(`git rev-list --left-right --count origin/main...main` = `0 0` after each).

| commit | what it does | brief |
|---|---|---|
| `012db6576` | **Settlement residents eat what you deliver.** Four Morrowfast patrons walk to Sella's counter and eat one dish a day, so a delivered shortage is consumed and reopens on its own. | §6 |
| `cefae656f` | Removes the audit's claim that Choir standing improves neighbouring prices. It cannot: `GetFactionModifier` reads only the trader's own faction. | §5C |
| `4a235d89a` | **A fish trap you can weave** from three knotflax cords — holds 2 where the bought trap holds 4. Free entry into the fishing livelihood. | §7 |
| `cdeb9db93` | The short counter names both prices for the fish already in your pack. | §11 |
| `edbc9de4e` | The free route walked end to end, and the cycle bench's 55-dram figure corrected to the real 35. | §14, §5A |
| `00137b51d` | **Tine's inn buys lake perch at full worth while its weir is gapped** — a data-driven settlement demand, ended by mending the weir. | §8, §10 |
| `93e553cf5` | The whole shortage trade through a real save and reload. | §5B |
| `ddb0734d5` | **The general store stocks again.** Its whole consignment had been voided since 2026-11-23 by a two-flask staple line that cannot stack. | bug |
| `1a8bff008` | **Every recipe row says which way the material's worth runs** — "Worth more prepared: 12 drams of material become 40." | §13 |
| `f8d563f4b` | The trap yield curve, and proof that watching a trap does not fill it. | §12 |
| `4a2087405` | **One hatchet on the mender's shelf.** Every timber source refuses an ordinary chop without a cutting tool, and his only one was a pair of daggers at 58 against a starting purse of 50. | §7, §14 |
| `26a583880` | **The choir-iron seam names the Choir's gift**, not just buying and the law. | §9 |
| `5e5d4969b` | **The Drowned Ledger's quartermaster buys salvaged timber** while its survey line is out — the second specialized buyer, and the Sodden↔Spread supply relationship. | §8, §10 |
| `ffda89466` | The trade screen's sell side names what the counter can pay. | §11 |
| `c267de4b0` | This report, and the save/load counter-check the cold-eye pass found missing. | §19 |
| `0fecdce4f` | **The trap reader says when two traps share one water.** | §12, §11 |
| `f60d3cfed` | **Mending Tine's weir puts the inn's own roast perch in every new consignment** — so helping the settlement is a trade, not a donation. | §9 |
| `2e5f071a9` | The adversarial sweep the demand system was owed: 20 probes across six bug classes. | §16 |
| `4869d538d` | Full and obstructed storage measured, and the one-fish exception it turned up. | §12 |
| `499f5f51f` | The report's closing numbers. | §19 |
| `956b67e62` | **Three defects from tonight's own work:** the demand's lot tally had no writer, a sale's record did not say a shortage moved the price, and the woven trap had no inventory icon. | §16 |
| `(last)` | **The gatherer's receipt**: the third lifestyle measured — 11 bare-hands sources against 66 that need a tool, 7 drams in 202 turns, and a compost yield no counter takes. | §3, §14 |

## 2. What the player can now do

- **Fish without buying anything.** Gather three knotflax cords, weave a trap,
  set it on a pond, come back a day later with two perch. Nothing is spent.
- **Sell those perch for what they are worth, twice over.** Morrowfast's cook
  pays a shortage premium when her shelf is bare, and Tine's inn pays full lot
  worth while its weir is gapped — 20 drams for four perch instead of 7.
  *(Corrected 2026-12-12: this line said 10. Verified by
  `TimberCampNeedTests.TinesStandingShortageIsNotFinite`: 4 lake perch, sold over
  the counter to Perret Reedfall, innkeeper at Tine, weir gapped, her purse 250,
  an ordinary character's trade performance: worth 20, paid 20. The 10 is a
  different sale: a booked delivery to Morrowfast's short kitchen.)*
- **Watch the shortage reopen.** The settlement's own residents eat the dish, so
  the premium comes back without the player buying anything back.
- **Chop and build instead.** Buy a hatchet for 35, fell two trees, build a camp
  box, sell it for 14 — and see on the recipe row, before committing the
  material, that 12 drams of timber become 40.
- **Carry timber into the mire.** The Drowned Ledger pays 12 for four timber that
  an ordinary counter buys at 4.
- **See the counter's purse before walking to it**, and see both prices for goods
  already in the pack.
- **Learn at the seam that the grove's keepers give iron for blood**, which no
  text in the game said before.
- **See a counter remember what it owes them**: "Has taken 3 lots from
  travellers" — a sentence that could not appear before tonight's last fix,
  because nothing ever wrote the tally.
- **See why a pond is thinning**: a trap's reader now says "Another trap works
  this same water" when two of them share one pond.
- **Mend Tine's weir and keep something for it.** The premium ends, but the inn
  then carries a roast perch of its own in every new consignment — so helping the
  settlement is a trade, not a donation.

## 3. Where and how to try it

Seed 64 throughout.

| to try | go |
|---|---|
| the woven trap | gather knotflax cord anywhere in the Spread; the pack's prepare menu, "weave fish trap · 3 cord" |
| a pond | `Overworld.2.5.0`, `1.4.0`, `4.4.0` or `5.5.0` — four to eight fish each |
| the kitchen shortage | Morrowfast `Overworld.3.6.0`: Sella Kettle at 47,20, stove at 49,21 |
| the loading post | the west-bank verge at 26,15, one world step west |
| Tine's short inn | `Overworld.13.7.0`, Perret Reedfall; the weir is at 37,15, stage Fouled |
| the survey camp | the Drowned Ledger `Overworld.17.5.0`, Dremma Vesk the quartermaster |
| the hatchet | Orrit Coilstitch at Morrowfast, 35 drams |
| timber | `Overworld.2.6.0`, 66 sources |
| the choir-iron seam | the Grovelands vein staged by the iron jobs; examine it |

## 4. Before and after, measured

| | before | after |
|---|---|---|
| cheapest entry to fishing | 35 drams (a trap you must buy) | **0** (gather three cords and weave) |
| four perch at an ordinary counter | 7 | 7 |
| four perch at Tine while the weir is gapped | 7 | **20** |
| four timber at an ordinary counter | 4 | 4 |
| four timber at the Drowned Ledger, line out | 4 | **12** |
| a shortage, once supplied | stayed supplied for ever | **reopens** as residents eat |
| mending Tine's weir | ended the premium, gave nothing | ends the premium, **and the inn stocks roast perch for good** |
| the general store's shelf | **empty** (whole consignment voided) | 9 lines stocked |
| cheapest wood-cutting tool at Morrowfast | 58 (a pair, bought whole) | **35** |
| what a recipe row told you about worth | nothing | which way it runs, and by how much |
| what the sell screen told you about the counter's purse | nothing | "50 drams · they hold 2" |
| what the choir-iron seam named | buying, and the law | buying, the law, **and the gift** |
| the audit's trap payback figure | 55 drams of trap, "never pays back" | **35**, and it does |

## 5. The two playthroughs

**The fishing expedition** (controlled bench driving real verbs and the real
clock; no spawned fish, no gifted money, no time jumps): 1339 turns ≈ 1.1 game
days, **0 drams spent, 10 earned**. Gathered three cords, wove a trap, walked to
a pond, set it, left, came back, took two perch, carried them to Morrowfast,
found the cook's shelf bare, used the loading post and the porter. The same two
perch over an ordinary counter would have paid 3.

**The contrasting artisan** (same world, same purse, never a pond): **98 turns
for 14 drams** — buy a hatchet 35, fell two trees, build a camp box, sell it.
The hatchet pays for itself in three boxes. The same six timber sold unworked
would have fetched 6.

Those are not competing for the same minute: the trap's 1339 turns are mostly it
working while the player is elsewhere, and the artisan's 98 are all active. A
player doing both is strictly better off.

**Failures and confusions, recorded as they happened:** every tree refused the
first chop ("requires a sound hatchet"); the mender's only cutting tool was
unaffordable, which is what prompted the content change; the first trap set-down
failed three times because a trap stands on the shore, not in the water; two
traps on one pond returned 4 and 3, not 4 and 4, because they compete for the
same seven fish, and nothing in the reader says so.

## 6. Which activities are worth doing

At performance 0.35 (Ego 16, neutral standing):

| | up front | earns | per active turn |
|---|---:|---:|---|
| camp box from felled timber | 35 once | 14 a box | **0.14** |
| timber carried to the short survey camp | 35 once | 12 per 4 | 0.06 |
| perch delivered to a short kitchen | 0 | 10 | 0.07 |
| perch to Tine while its weir is gapped | 0 | 20 per 4 | 0.05 |
| perch over an ordinary counter | 0 | 3 per 2 | 0.02 |
| cord or timber sold unworked | 0 | 3–4 | 0.03 |
| **bare-handed gathering, no tools at all** | 0 | 7 a trip | **0.03** |

The artisan route earns fastest per turn and needs 35 drams first. The trap route
earns while you do something else and needs nothing. Both beat selling raw
material, which is the shape the brief asked for.

**The tool is the livelihood.** Measured on the same seed: a player who owns
nothing gathers 7 drams in 202 turns, because 11 sources in the opening region
yield to bare hands and **66 will not give up what they hold without a tool**.
Spending 35 of the opening 50 turns that 0.03 a turn into 0.14 and opens all 66.
So bare-handed gathering is the way back from a spent purse — about five trips to
afford a hatchet — not a lifestyle of its own. That reads as credible progression
rather than a defect, but one thing in it does not: the most abundant bare-hands
yield is the compost cache, and what it gives cannot be sold at all
("You can't trade gold coin (x3)"). That is EC2's `NoTrade` on coins working as
designed; the consequence for a gatherer was not measured until tonight.

## 7. Screenshots and clips

**None captured, and this is the session's main gap.** The owner's Unity Editor
is open and must not be driven; computer-use reports no granted applications, so
no keyboard reaches a running game. A Mac app was built and smoke-launched (clean
bootstrap, 2694 entities, zero errors in `Player.log`) and then closed, but no
playable keyboard session and no images were achieved. Everything in this report
is measured through real verbs, the real clock and real trade calls in an
independent Unity, not through a GUI play session.

## 7a. How the eating behaves for unloaded settlements

§6 asked for one authoritative clock and bounded processing away from the player,
and this is what it does. The patrons are driven by the ordinary `AIBoredEvent`
while their zone is loaded, so there is **no global NPC simulation and no
per-tick world scan at all**. Hunger, though, is read from `WorldClock.CurrentTick`,
so a player who leaves Morrowfast for three days and returns finds all four
residents hungry and each eats **once**, soon after arrival.

That is the bounded shape on purpose: the shortage does not deepen while you are
away, and it cannot drain a shelf by a week's worth of meals in one visit. The
honest limit is the other side of the same coin — a settlement does not consume
anything while nobody is watching, so a delivery made and then left behind for a
week is still on the shelf when you come back. Nothing deteriorates, which is
what the brief asked for.

## 8. Test results and what is still uncertain

Every slice ran in the independent clone (`/Users/steven/coo-verification/clone`),
never in the owner's Editor.

- **Closing sweep over the whole economy and world-economy surface: 3943 tests,
  3933 passed, 4 failed — and all four fail identically on the base commit
  `bfd6cc705` with none of tonight's work present.** That A/B was run, not
  assumed: a detached worktree at the base was synced into the clone and the two
  classes re-run (38 tests, the same 4 failures). They are
  `SoddenPreparationInputTests…("valid")` and three
  `SpreadLandscapeVarietyTests.ActualNativeOwnersCarryUsefulContextWithoutInventedHarvestStock`
  cases, which assert that terrain mints nothing harvestable while also requiring
  trees — and a tree carries `Harvestable` for timber, so that test cannot pass
  as written. Nothing tonight touches trees or terrain.
- An **unfiltered** run of every EditMode test was attempted and **did not finish
  in 84 minutes**; it was stopped to free the clone for the final build. The
  regression evidence above therefore covers the economy and its neighbours
  thoroughly and the graphics/density corpus only where my filters reached it.
- PlaceDemand 17/17 · MerchantStapleLine + ProvisionerConsignment 54/54 (was
  3/52) · RecipeResaleWorth 4/4 · TrapTimingReceipts 4/4 · ChoirOfferingAccess
  13/13 · RestoredWorldDelivery 3/3 · TimberArtisan 3/3 ·
  Morrowfast|TimberArtisan|GatheredTrap 488/488 ·
  PlaceDemand|PlaceSite|DrownedLedger|Settlement|Restock|Repair 1210/1210 ·
  CounterPurchasingPower|Trade 263/263.
- **Adversarial sweep on the new demand system** (CLAUDE.md's dedicated gate, which
  this system triggers on six of its taxonomy surfaces): 20 probes, 0 bugs found —
  nulls and negative lots through every public entry, eight malformed or
  unplaceable catalogues, a hand-moved part, a part whose fields were edited away
  from the authored row, purse draining, a stale quote cashed after the mend, a
  patched versus mended site, a placeless zone, a missing site record, repeated
  zone entry, a counter carried to another settlement, a forged lot tally through
  a reload, and the reader from the wrong zone. Honesty bound: 0 bugs does not
  prove the system correct, only that these classes are covered and now have
  regression targets. The probes are non-vacuous — several assert the exact
  premium (20 for four perch) before and after the thing they break.
- Three slices were **mutation-checked**: removing the `TradeSystem` demand hook
  fails 3 of 13 demand tests; putting the tonic-flask floor back to 2 fails the
  staple-line tests; removing the vein's new clause fails the seam test.
- Pre-existing failures, A/B'd against HEAD without my changes and failing there
  too: four in `DensityLairRewardBudget`/`DensityLootCensus`, one
  `DensityLiquidVessel` vessel matrix, one `DensityAuthoredExamineCoverage`
  (Campfire), four `DensityArtImportScope` log-assert cases, one
  `SoddenPreparationInputTests…("valid")`, and one order-dependent
  `CathedralCompositionAdversarialTests` case.
- **Uncertain:** no GUI play session, so nothing here is verified through the
  real input path; the patrons' eating was verified over 13 restored turns and
  two cycles, not over a long session; the shared-pond competition is measured
  but unexplained to the player.

## 9. Commits and remote verification

Listed in §1. Every push was followed by
`git rev-list --left-right --count origin/main...main` returning `0 0`. Nothing
was force-pushed. Staging was by explicit path with `.meta` files for every new
file. The working tree still carries exactly the 87 pre-existing modified
tracked files it started with, and its untracked `ArtSource` clutter, untouched;
no save, preference, approved art or existing build other than this session's own
was altered. The owner's Unity Editor was never driven: all 60-odd test runs and
both builds went through the independent clone at
`/Users/steven/coo-verification/clone`.

## 10. The Mac build

`/Users/steven/coo-builds/overnight-economy-2026-12-11/CavesOfOoo.app`

**Rebuilt at 11:35Z, after the last runtime commit of the session.**
Development build for StandaloneOSX out of the verification clone:
`Succeeded errors=0 warnings=4 seconds=20.1`, 553 MB on disk, one enabled scene
(`Assets/Scenes/Main/SampleScene.unity`).

Smoke-launched and closed: the bootstrap reached "DONE. Zone has 2690 entities"
with **zero errors or exceptions** in `~/Library/Logs/DefaultCompany/caves-of-ooo/Player.log`.
The owner's own Editor was still running, untouched, throughout.
No keyboard play (see §7). An earlier build of the same path, made at 08:0xZ
before the last six commits, was replaced by this one; no other existing build
was touched.

The build entry point lives only in the clone
(`Assets/Editor/OvernightEconomyBuild.cs`) and is deliberately not in the owner's
tree. Note for whoever repeats this: the clone sync deletes it, so it has to be
re-placed before each build — the first attempt tonight failed on exactly that
("executeMethod class could not be found") and is recorded rather than hidden.

## 11. Remaining work, in priority order

1. **A harvested coin pays nothing; the same coin picked up pays five.** This is
   the sharpest defect of the night and I left it for you on purpose. A gold coin
   is currency on two of the three acquisition paths — `PickupCommand.cs:165` and
   `TakeFromContainerCommand.cs:195` both credit `quantity * 5` drams and never
   pack it — but `HarvestablePart.cs:328-344` packs every product through
   `AddCraftedUnitWithinCapacity`, coins included. Coins are `NoTrade` (EC2, so
   that selling them cannot mint drams), so a harvested coin is dead weight: the
   gatherer's richest bare-hands yield, three caches of it in the allotment,
   worth nothing. The fix has to credit inside that packing loop's rollback or a
   refused harvest mints drams. The receipt showing it in play is
   `Receipts_TheGathererExpedition`. Two honest attempts at the test are written
   up in the session log; the second found a third fact worth having: the cache
   rolls a yield chance below 100 ("You harvest compost find, but find nothing
   worth keeping"), so a deterministic test of the credit needs control of that
   roll — which `HarvestablePart.YieldChance` being public solves. **I then wrote
   that test and tried the fix.** Leaving a coin on the ground in the packing loop
   (the branch is already there for a full pack) made it pass: 2 coins, purse 50 →
   60, ten drams where the player used to get dead weight. But it fails
   `ActualCacheRollConsumesOnlyCacheAndRevealsExistingNativeRow(True)`, which
   expects the compost row revealed in the cell the coin now occupies — a
   deliberate existing expectation, not a stale assertion for me to rewrite
   unsupervised. **So I reverted the change and kept the test**, marked `[Ignore]`
   with the whole story in its reason:
   `HarvestedCoinCreditTests.Receipts_AHarvestedCoinIsWorthWhatAFoundCoinIsWorth`.
   Whoever picks it up starts from a written-down RED. The smaller of the two ways
   out is probably to drop the coin on the harvester's cell rather than the
   source's.
2. **A real GUI play session** of the fishing and artisan routes, with
   screenshots. Everything else is measured; this is the one claim I cannot make.
3. ~~A full pack still takes one fish.~~ **Wrong, corrected 2026-12-12.** The
   test set the limit to 1 on an empty pack; a perch weighs 1, so there was room
   for exactly one and it took exactly one. It also counted stacks, not units.
   Measured properly (`TrapTimingReceiptsTests`, both traps): carried weight equal
   to the limit takes nothing and changes nothing ("You cannot carry any more
   fish."); room for one takes one and says how many stay; a camp box beside the
   trap takes the whole catch. The implementation was right.
4. **Storage-fixture worth.** A camp box is worth 40 and a base chest 0, while
   the chest retails at 115. One of those two numbers is wrong.
5. `shape_head` burns a 30-dram tepuibone into a 5-dram part. Either the recipe
   or the part is mispriced.
6. A fourth choir-iron route (reclaimed dead iron) if the owner wants it — the
   six feasibility questions are answered in the Fen doc, and the archive brace
   is a protected barrier that must not be dismantled for it.
7. The woven trap borrows the wicker trap's inventory icon; it should have one of
   its own when art resumes. Eight other blueprints have no icon at all, all
   pre-existing.
8. **The saved-part golden is 53 parts behind** (`SavedPartContract.txt` says 422,
   the code has 475). Nothing is broken — the "nothing was removed or retyped"
   gate is green — but the file has stopped documenting new parts, including 51
   from the machine and camp program and tonight's two. One command regenerates
   it; I left it alone because it would enshrine other agents' work in a commit
   of mine. The command is in the session log.
9. Three unstackable staples elsewhere are authored at one; a future floor above
   one on any of them would void that consignment the same way.

## 12. A candid assessment

The early economy was not short of mechanics; it was short of **reasons to
carry something somewhere**. Tonight added two counters that pay full worth
because something of theirs is broken, and that is the first time the map's
geography has been worth money: fish from a pond the inn cannot reach, timber
from a zone with 66 trees into a mire with none. The demand pays at most the
lot's worth, so it rewards production and is arbitrage-proof by construction
rather than by patch — that is the part I am most confident will survive
contact with a player.

The honest weaknesses: the premiums are small in absolute drams (10 to 20), so
they read as "worth the detour" rather than "worth building a run around", and
the second buyer needed a supply chain that already existed — two other
candidates had to be rejected because nothing the player can make feeds them,
which says the crafting tree is thinner than the trade system. The woven trap
is the change I would defend hardest: it turns the first livelihood from a
35-dram purchase into an afternoon's gathering, and it keeps the bought trap
worth buying by holding half as much.

The two bugs found were worth the night on their own: a general store whose
whole consignment had been silently voided for nearly three weeks, and a timber
livelihood shut to every new character by eight drams.

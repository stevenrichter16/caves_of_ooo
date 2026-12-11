# A fourth way to choir-iron at the Fen — design sketch

**Status: the discovery fix is implemented (2026-12-11); the reclamation route is
still design only.** The vein now names the Choir's gift as well as buying and
the law — §4's "cheaper fix", which the sketch itself said deserved doing
whether or not reclamation is ever built. Everything in §2, §3 and §6 remains a
sketch. Written alongside the
Second Bowl kitchen-order experiment (`Docs/ECONOMY-SYSTEM.md`, and the
December 6 early-game economy audit), which is in the tree and tested.

The audit asked for one believable *legal* source of choir-iron that costs time,
a favour or a detour, without flattening the existing choice.

**Corrected 2026-12-10.** The first draft of this sketch called itself a *third*
option and treated Choir standing as the gate on the Choir's gifts. Both were
wrong. There are already **three** legal routes, because the blood offering is
one of them, and it has no standing requirement whatsoever.

**Corrected again 2026-12-11.** The second draft kept one claim that is also not
in the code: that sparing the grove is worth better prices "everywhere the
Choir's neighbours trade". It is not. `TradeSystem.GetFactionModifier` reads the
standing of **the faction the trader in front of you belongs to**, and nothing
propagates between factions, so Rot Choir standing cannot move a Morrowfast or
Cinderhold price by a single dram. See §5, rewritten.

Both corrections, and everything behavioural below, are pinned by
`Assets/Tests/EditMode/Gameplay/Economy/ChoirOfferingAccessTests.cs`
(11 cases, green) rather than asserted.

---

## 1. What the three existing routes actually cost

Both iron jobs (`RegionalSituations.cs:46-49`) want **one** choir-iron ore for
**24 drams + fire clay**: `morrowfast-iron` for Orrit Coilstitch's repairs, and
`cinderhold-iron` for the pruning-post smith. The vein is staged in a Grovelands
zone as a `ChoirIronVein` — solid, `MineralVein`-tagged, `Harvestable` for 1–2
`ChoirIron` at 100% chance.

| route | cost | reliable? | grove | Choir standing |
|---|---|---|---|---|
| **Buy it** | 49 drams at Liked, 52 at Neutral (ore value 18, `ceil(18 × 0.95 / 0.35)`) | **no** — only two shelves in the game stock it | untouched | unchanged |
| **Mine it** | free, one action | **yes** — 100% harvest, 1–2 ore | cut | **−15** (`GroveLaw.DigRepLoss`) |
| **Offer blood** | 8 health of 40 (`BloodPercent` 20) | **no** — 45% that the shelf holds ore | untouched | **+5** (`ChoirOffering.Regard`) |

Four things follow that the sketch has to respect.

**Buying is a loss, and it is not even dependable.** You pay 49–52 to earn 24.
Worse, nobody is reliably selling: exactly two stock tables in the game carry
`ChoirIron` — `ChoirStock` at 45% and `ArcanistStock` at 30% — and the Choir does
not sell at all (EC3), which leaves one arcanist with a 130-dram purse and a
30% chance. "Buy it" is therefore *shop until someone has one*, not a purchase
you can plan.

**Mining is nearly free and genuinely cheap in standing.** −15 against the
Choir's thresholds (`PlayerReputation`: Liked +50, Disliked −50) means four digs
before the Choir dislikes you. The law is act-based and never forgets, but one
job's worth of digging barely registers.

**The blood offering is already the legal, grove-sparing route — and it is
unconditional.** `ChoirOffering.CanOffer` gates on exactly two things: the
speaker is Choir, and its shelf is not empty. Standing is never consulted.
Nor does hostility close the door: every Choir speaker with a conversation
(`ChoirTendril`, `Mogu`, `Grib`, `Nam`, `Sien`, `Sopp`, `EncasedElder`) carries
`SpeaksToHostiles`, which `ConversationManager` honours on canon grounds — the
Choir does not do enmity. A player the Choir *hates* can still walk up, bleed,
and be given the shelf. The only refusals are an empty shelf and a walker with
too little health to spare (`too_weak`, which changes nothing).

**But the offering cannot be aimed.** You do not ask for iron; you give blood and
receive *whatever the shelf holds*, and only the tendril's table can hold ore at
all. The five shrine keepers run `GnomeStock` — reagents, a mushroom, an iron
spike, berries — and never the ore. So the grove-sparing route that exists is a
lottery ticket bought with health.

So the real gap is not "a legal route" and not "a route that spares the grove".
Both exist. The gap is that **mining is the only route a player can rely on**,
which is why mining wins by default.

---

## 2. The source: dead iron, not a living seam

The distinction the sketch needs is already written into the content, in two
examine texts nobody wrote to be read together.

The vein: *"Dark ore that rings like a struck bell when chipped. The Rot Choir
prizes it."*

The archive brace (`LibraryChoirIronWall`): *"Dull iron ribs bind the stone
courses. Their rivets are set deep; **no filament grows in the seams**."* Its
`Material.MaterialID` is `ChoirIron`. It is `Indestructible` and carries
`SealedLibraryBarrier`.

That is the whole design. The Choir's objection is not to the metal, it is to
cutting what the filament lives in. Choir-iron already bound into stone, with
nothing growing in it, is dead metal — and salvaging dead metal breaks no law
the grove-edge sign states. `GroveLaw.OnDig` agrees without being changed: it
charges only for harvesting a `MineralVein`, and a brace is not a vein.

So the legal source is **built choir-iron, reclaimed** — ribs out of a sealed
archive a long way off the road, rather than ore out of a seam at the Fen.

## 3. What it costs

**A detour, not a purchase.** The archive is its own site, reached by travelling
there and dealing with whatever holds it. That is the time cost, and it is a
real one: the vein is standing in front of you and the archive is not.

**A favour, because the brace will not simply come out.** It is
`Indestructible`, so no amount of swinging takes a rib. What is missing is
leave and the means — and the Choir's way of giving is already established and
is not commerce. `ChoirOffering`: *"you cannot buy anything from the Choir — you
can only give yourself"*; the tendril's price is a fifth of your health and it
returns +5 regard. A keeper who gives *leave to take dead iron* asks for
participation rather than blood: carry something back the other way, since the
detour passes a place the Choir cannot reach itself.

**Nothing from the grove, nothing from the purse, and no blood.** That is the
point. It costs the thing an early player has most of (legs) and least of
(patience), and spends none of the three things the other routes spend.

| route | cost | reliable? | grove | Choir standing |
|---|---|---|---|---|
| **Reclaim it** | a detour and a return errand | **yes, by design** | untouched | unchanged, and the keeper now knows you |

### Why it is still worth the travel, given the offering exists

This is the question the first draft failed to ask, and it has four answers.

1. **It is the only legal route you can aim.** Buying is 30% at one arcanist;
   the offering is 45% at one tendril. Reclamation would be the first way to
   *decide* to have choir-iron without cutting a seam. For a player who has
   taken the job and wants to finish it this week, that is the whole difference.
2. **It spends time, not health.** Eight health of forty is a real risk in a
   Grovelands zone, and the offering refuses outright below that line — exactly
   when a wounded player most wants the job done. A detour is payable at any
   health.
3. **The offering takes the whole shelf, which a player may not want.** `Offer`
   empties the tendril: codex, ink, reagents and all. That is correct for its
   fiction and it also means the ore comes with a bill the player did not
   choose. Reclamation would take one thing.
4. **It is repeatable in a legible way.** Both iron jobs want one ore each. The
   offering's shelf refills on the trader restock cycle, so a second ore means a
   second roll of 45% on a shelf that may not have refreshed. A reclaimed brace
   is a *place*: finite, but a known one you can go back to.

What it must not become is a better offering. If reclamation also paid regard,
it would dominate the offering outright. It should pay **one certain ore and
nothing else**, and leave standing to the blood.

## 4. How the player learns about it

At the vein, because that is where the choice is being made. The vein's examine
text already carries the second half of this:

> A nearby request can also be supplied with iron brought or bought elsewhere.
> Digging here incurs the Choir's law.

It names buying and it names the penalty. It names neither the Choir's own
gift nor the keeper. One added clause — that the grove's keepers give to those
who give, and know where iron lies that is already dead — puts all four routes
in front of a player standing at the seam with a pick, which is the moment the
decision happens.

The blood offering deserves that mention whether or not reclamation is ever
built. It is in the game, it is legal, it spares the grove, and nothing at the
vein tells the player it exists — which is its own discovery defect, and a
cheaper one to fix than this whole sketch.

The keeper's own line then carries the detail, gated on the iron situation being
active, so it does not clutter her conversation otherwise. This is the same
shape as Sella's reader in the kitchen experiment: the offer is legible at the
place you would act, not only inside the confirmation.

Discovery is the gate, not the payout. If a playtester cannot find this from the
vein, the fix is the vein's text — not more ore and not more drams.

## 5. What sparing the grove visibly earns later

**First, a correction the tests forced.** The earlier draft said a walker *in
good standing* could give blood and receive the shelf, and concluded that
sparing the grove protects access to the Choir's gifts. It does not. Access is
unconditional — Hated walkers are served, and every Choir speaker is tagged to
talk to hostiles (`TheOfferingIsOpenAtEveryStanding`,
`EveryChoirSpeakerWithAConversationTalksToHostiles`). Any design that leans on
"keep your standing or lose the gifts" is leaning on something that is not in
the code, and that canon is against: the singers have not minded anything for a
long time.

So what sparing the grove earns has to be stated more narrowly, and all of it is
already wired:

- **Not prices.** The first two drafts said sparing the grove was worth better
  prices wherever the Choir's neighbours trade. That was wrong, and it was the
  load-bearing claim. `TradeSystem.GetFactionModifier(trader)` reads the standing
  of the faction *that trader* belongs to, and no faction's standing propagates
  to another, so Rot Choir regard reaches a price only at a Rot Choir trader —
  and the Choir keeps no shop (EC3; `ChoirOffering.CanOffer` requires
  `KeepsNoShop`). Measured at a weaponsmith, a tinker, a villager and an
  innkeeper, at Hated, Neutral and Loved Rot Choir standing: every buy and sell
  price identical, to the dram
  (`ChoirStandingLeavesEveryOtherCountersPricesAlone`). The 0.95/1.10 swing is a
  real mechanism keyed to the trader's own people; it is not a Choir payoff.
- **What it does buy is safe passage.** Standing *is* the player's feeling toward
  the Choir, and `FactionManager.HOSTILE_THRESHOLD` is −10, well above the −50
  that counts as Disliked. So four cut veins do not make the singers grumble:
  they make the whole faction hostile on Choir ground, where the player has to
  walk to reach the seam at all. That is the consequence to put in front of the
  player (`WhatChoirStandingActuallyChanges`). The offering survives it, which is
  the point of §3.
- **The arithmetic bites.** One dig is −15; one offering is +5. A single cut at
  the Fen undoes three offerings. That is the sentence to put in front of the
  player, and it is already true in code.
- **The thresholds are reachable in both directions.** From 0, four digs cross
  into Disliked; ten offerings reach Liked. Both are a handful of sessions, so
  the ledger is something a player can feel moving.
- **The fiction, which is not nothing.** Being disliked by a faction that
  refuses to act on it is a particular kind of consequence, and the right one
  here. But it is a *reading*, not a lever, and the design must not promise a
  lever.

If the Choir's gifts are ever meant to narrow for a walker who cuts the grove,
that is a new rule with its own canon problem — not an existing payoff this
sketch can spend.

## 6. What this deliberately does not do

- **It does not make mining worse.** −15 stays. The fourth route earns its place
  by being certain, not by the others being penalised further.
- **It does not make buying cheaper.** Paying 49 to earn 24 stays a bad trade.
  Its reason to exist is that it needs no travel at all: it is the option for a
  player who has drams and no time, which is a different player than this
  sketch serves.
- **It does not touch the blood offering.** No standing gate, no HP change, no
  new entry on `ChoirStock`. The offering stays the generous, unaimed one, and
  reclamation stays the deliberate, narrow one.
- **It does not pay Choir standing.** Deliberate: see §3. Regard is what blood
  buys.
- **It does not add a shop.** The Choir sells nothing (EC3) and that holds.
- **It does not need a new currency, item or reward table.** Every figure above
  is one already in the tree.

## 7. Open questions before any RED test

1. **Which archive.** `LibraryChoirIronWall` is a sealed-library barrier; where
   those sites sit relative to the two iron jobs decides whether the detour is a
   detour or an expedition. Needs a real reachability pass from both recipient
   zones before any of this is promised.
2. **What the return errand is.** "Carry something back" is a shape, not
   content. It should be something the Choir plausibly cannot reach and the
   player plausibly can, and it should be finite.
3. **Whether reclaiming is harvest or construction.** Taking a rib from an
   `Indestructible` barrier is not an existing verb. The honest options are a
   keeper's tool as a gated harvest, or treating it as salvage through the
   existing material-processing path. This is the largest unknown and the reason
   this stays design-stage.
4. **Whether the yield should be one ore or two.** The vein gives 1–2. A detour
   this long giving one ore may read as worse than mining even to a player who
   cares; giving three would make the grove the cheap option and collapse the
   choice the other way. §3 argues for exactly one, on the grounds that
   certainty is what the route sells.
5. **Whether the arcanist should be told about it.** `ArcanistStock` already
   carries the ore at 30%, and an arcanist is the one person in the game who
   sells it. If reclamation exists, a line from the arcanist pointing at the
   archive is cheaper discovery than a new keeper conversation — and it is in
   character for someone who deals in sealed libraries.

## 8. How these claims were checked

Every number above is read from the tree, not remembered. The behavioural ones
are pinned by `ChoirOfferingAccessTests.cs`:

| claim | how |
|---|---|
| the offering ignores standing | `TheOfferingIsOpenAtEveryStanding`, all five attitudes, Hated included |
| hostility does not silence the Choir | `EveryChoirSpeakerWithAConversationTalksToHostiles` enumerates every Choir blueprint with a `ConversationPart` |
| 8 health of 40, +5 regard | `TheOfferingCostsAFifthOfHealthAndPaysFiveRegard` |
| health, not reputation, is the real gate | `AWalkerTooWeakToGiveIsRefusedAndKeepsEverything` |
| the ore is a chance on two shelves only | `TheOreIsAChanceOnTwoShelvesAndNotOnTheKeepers`, read through `LootTableRegistry` |
| Choir standing moves no other counter's prices | `ChoirStandingLeavesEveryOtherCountersPricesAlone`, four trader blueprints × three standings, buy and sell |
| four digs make the grove hostile, and the offering survives it | `WhatChoirStandingActuallyChanges`, 0 to 11 veins against `FactionManager.IsHostile` and `ChoirOffering.CanOffer` |

The 24-dram reward comes from `RegionalSituations.cs:46-49`. The earlier
"49 at Liked, 52 at Neutral" ore price is withdrawn: those were two standings of
the *selling trader's own* faction, which has nothing to do with the Choir, and
quoting them here implied a Choir price effect that does not exist. The reachability of any actual archive — open question 1 — is still
unmeasured, and is the reason this remains a sketch.


---

## 7. What was built on 2026-12-11, and the six questions answered

### Built: the seam names all three routes

`RegionalSituations.VeinAdvice` is what the iron situation appends to the vein's
own text. It named buying and it named the Choir's law, and said nothing about
the Choir's gift — so the one legal, grove-sparing route in the game was
invisible at the exact moment a player stands at the seam deciding. It now ends:

> The grove's own speakers sell nothing, but one will give what its shelf holds
> to anyone who offers blood, whatever it thinks of them.

Three clauses, each of them true of the code: the Choir sells nothing (EC3),
the gift is *whatever the shelf holds* rather than the ore, and standing is not a
gate (`ChoirOffering.CanOffer` consults only faction and shelf). It promises no
ore, and a test refuses the words that would.

Measured at the same seed, trade performance 0.35, a walker of 40 health:

| route | what it costs | can you aim it? | grove | standing |
|---|---|---|---|---|
| buy | 52 drams, at a 30% shelf | no | untouched | unchanged |
| mine | one action | **yes** | cut | −15 |
| offer blood | 8 health, 45% shelf | no | untouched | +5 |

The offering was then actually performed: health 40 → 32, Choir regard 0 → 5,
and the shelf it emptied held exactly what was on it. Buying still costs 52 to
finish a job that pays 24.

### The six questions §9 asked, before any reclamation route is built

1. **Does the archive brace already have an owner and a meaning?** Yes.
   `LibraryChoirIronWall` is `Indestructible`, carries `SealedLibraryBarrier`,
   and its examine text ("no filament grows in the seams") is the whole
   justification for calling it dead metal. It is a *barrier*, and the brief is
   explicit: do not dismantle a protected barrier to make a proposal work. So
   reclamation cannot take the barrier's own ribs. It would need its own
   staged, non-barrier brace in that site — which is content, not a tweak.
2. **Would it flatten the existing choice?** Only if it also paid regard. One
   certain ore and nothing else keeps the blood offering the only route that
   buys standing, and keeps mining the only free one.
3. **What does it cost that the others do not?** Time, and only time: a detour
   plus a return errand. That is the gap in the current set, where the one
   reliable route costs the grove.
4. **Is it discoverable without documentation?** Not yet. The vein now names
   three routes; a fourth would need the keeper's own line, gated on the iron
   situation being active, and that line does not exist.
5. **What stops it repeating into a supply?** A brace is a place with a finite
   number of ribs, and both iron jobs want one ore each. It must not restock.
6. **Does anything in the world already do this job?** Partly — the two iron
   jobs are themselves the demand, and `RegionalSituations` already stages
   cargo, rewards and readers for errands of exactly this shape. A reclamation
   route should be another situation, not a new system.

**Recommendation.** Build it only if the owner wants a fourth route; the
discovery defect that made mining win by default is now fixed, which was the
cheap half of the problem. If it is built, it belongs in `RegionalSituations`
with its own staged brace, one certain ore, no regard, and a keeper's line.

### A lasting benefit for helping a community — what already exists

§9 also asked for one tangible lasting benefit. The machinery is already there
and is worth naming so it is not reinvented: `MerchantStockService.ProjectSupply`
binds a merchant's future consignments to a repaired settlement site, so mending
the oven adds baking to the farmer's shelf for good, supplying the copy-room
lamps adds drying books to the scribe's, and restoring Cinderhold's mine work
adds sounding rods to the smith's. `ProjectBenefit` prints the unmet/ready/
included line on the trade screen.

Tine's weir had no such consequence at all before tonight, which is why its inn
now pays for fish while the weir is gapped and stops when it is mended
(`PlaceDemands.json`). The premium ending *is* the consequence; the matching
"and now the inn has its own fish" half is designed and not built — see the
session doc.

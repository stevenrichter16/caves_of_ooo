# A third way to choir-iron at the Fen — design sketch

**Status: design only.** Nothing here is implemented. Written alongside the
Second Bowl kitchen-order experiment (`Docs/ECONOMY-SYSTEM.md`, and the
December 6 early-game economy audit), which is in the tree and tested.

The audit asked for one believable *legal* source of choir-iron that costs time,
a favour or a detour, without flattening the existing choice.

---

## 1. What the two existing choices actually cost

Both iron jobs (`RegionalSituations.cs:46-49`) want **one** choir-iron ore for
**24 drams + fire clay**: `morrowfast-iron` for Orrit Coilstitch's repairs, and
`cinderhold-iron` for the pruning-post smith. The vein is staged in a Grovelands
zone as a `ChoirIronVein` — solid, `MineralVein`-tagged, `Harvestable` for 1–2
`ChoirIron` at 100% chance.

| | cost | grove | Choir standing | reward |
|---|---|---|---|---|
| **Buy it** | 49 drams at Liked, 52 at Neutral (ore value 18, `ceil(18 × 0.95 / 0.35)`) | untouched | unchanged | 24 drams + fire clay |
| **Mine it** | free, one action | cut | **−15** (`GroveLaw.DigRepLoss`) | 24 drams + fire clay, and 1–2 ore so sometimes a spare |

Two things follow that the sketch has to respect.

**Buying is a loss.** You pay 49–52 to earn 24. Nobody does this for the money;
it is something you do because you do not want to cut the grove, and the audit
is right that it reads as a tax on scruples rather than a choice.

**Mining is nearly free and genuinely cheap in standing.** −15 against the
Choir's thresholds (`PlayerReputation`: Liked +50, Disliked −50) means four digs
before the Choir dislikes you. The law is act-based and never forgets, but one
job's worth of digging barely registers. So the current choice is lopsided: mine
unless you have a specific reason not to.

The third way therefore cannot just be "a cheaper way to be nice". It has to be
the option that pays you something the other two do not, in a currency the Fen
actually uses.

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

**Nothing from the grove and nothing from the purse.** That is the point. The
third option is the one that costs you the thing an early player has most of
(legs) and least of (patience), and spends neither of the two things the other
options spend.

| | cost | grove | Choir standing |
|---|---|---|---|
| **Reclaim it** | a detour and a return errand | untouched | **unchanged, and the keeper now knows you** |

## 4. How the player learns about it

At the vein, because that is where the choice is being made. The vein's examine
text already carries the second half of this:

> A nearby request can also be supplied with iron brought or bought elsewhere.
> Digging here incurs the Choir's law.

It names buying and it names the penalty. It does not name the keeper. One added
clause — that the grove's keepers know where iron lies that is already dead —
puts all three options in front of a player standing at the seam with a pick,
which is the moment the decision happens.

The keeper's own line then carries the detail, gated on the iron situation being
active, so it does not clutter her conversation otherwise. This is the same
shape as Sella's reader in the kitchen experiment: the offer is legible at the
place you would act, not only inside the confirmation.

Discovery is the gate, not the payout. If a playtester cannot find this from the
vein, the fix is the vein's text — not more ore and not more drams.

## 5. What sparing the grove visibly earns later

Choir standing is the payoff, and it is already wired to concrete things, so
this needs no new reward hook:

- **The Choir's shelf holds the very ore the job wants.** `ChoirStock` carries
  `ChoirIron` at 45%. A walker in good standing can give blood to a keeper and
  receive what it holds (`ChoirOffering`, +5 regard, a fifth of max health). The
  grove you did not cut is the grove that keeps handing you iron.
- **The arithmetic bites.** One dig is −15; one offering is +5. A single cut at
  the Fen undoes three offerings. That is the sentence to put in front of the
  player, and it is already true in code.
- **Standing moves prices everywhere the Choir's neighbours trade.** Liked 0.95
  against Disliked 1.10 is a 16% swing — on this very ore, the difference
  between 49 and 57 drams.
- **The thresholds are reachable in both directions.** From 0, four digs cross
  into Disliked; ten offerings reach Liked. Both are a handful of sessions, so
  the ledger is something a player can feel moving.

## 6. What this deliberately does not do

- **It does not make mining worse.** −15 stays. The third option earns its place
  by paying standing, not by the others being penalised further.
- **It does not make buying cheaper.** Paying 49 to earn 24 stays a bad trade.
  Its reason to exist is that it needs no travel at all: it is the option for a
  player who has drams and no time, which is a different player than this
  sketch serves.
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
   choice the other way.

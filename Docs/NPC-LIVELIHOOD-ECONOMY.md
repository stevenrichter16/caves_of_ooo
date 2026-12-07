# NPC livelihoods and specialised buyers

Living design for the "Specialized NPC Economy and Livelihood Development" campaign (owner direction, December 2026).
Branch: `lab/designer-capability-2026-12-01`. Companion to [ECONOMY-SYSTEM.md](ECONOMY-SYSTEM.md).

**Owner's rule:** every phase must be a worthwhile loop by itself, even if nothing after it is built.

## Status

| Phase | State |
|---|---|
| 1 Specialised purchasing | in progress |
| 2 Production and consumption | not started |
| 3 Commercial relationships | not started |
| 4 Settlement and world conditions | not started |
| 5 Regional economies and individuals | not started |

## What was found first

| Question | Answer (source read on e361b754b) |
|---|---|
| Where do all sale prices come from? | `TradeSystem.GetSellPrice(item, performance, trader, count)`. Shop, deal screen, F1 details and courier pickups all call it. One seam. |
| Ordinary perch price | 5 drams of worth at 35% performance: 1 for one, **7 for four**. Confirmed. |
| Trap and armour figures | DL-060: trap 35 drams. DL-061: leather armour 86. Both are quotes at about 35% performance. |
| Who is where? (generated seeds 64, 65, 224401440) | Every settlement except Morrowfast has an innkeeper and a scribe. Sill and Cinderhold have weaponsmiths. Sill has all three trades and is one step from the start. |
| Where are fish? | Only the Stump's cascade basins. **Cinderhold is one map step from them**; Morrowfast, Posy and Gantry are close. |
| Does anyone already use what players sell? | Yes, three. Smiths turn one sold fire-moss a day into a flame-quenched sword. Sella Kettle (Second Bowl, Morrowfast) cooks perch at a real stove. Mira Reed carries up to three perch to her from the west bridge. All are kept and built on. |
| Is there settlement state to connect to? | Yes. Tine's weir already decides whether the perch "go round it". Quillhold's desks and Sill's oven and well have persistent states too. |
| What does a trader's purse do? | Topped up to 100 drams every 300 ticks on arrival. An existing currency source; this campaign does not enlarge it. |

Existing defects found, not caused by this work and not silently rewritten:
- A sale always pays at least 1 dram, so selling very cheap goods one at a time beats selling the stack.
- At Ego 32 or more with a Loved faction, some goods can be bought and resold elsewhere at a profit.

## Architecture

- **`LivelihoodPart`** goes on any trader: a data ID and the last day its stock was used. No occupation is hard-coded.
- **`Content/Data/Livelihoods.json`** holds the needs: goods, target, use per day, extra rate, and what the person says.
- **Demand is not a counter.** It is the target less what that person really holds (and what a booked courier is bringing). Nothing resets on leaving, reloading or reopening a menu.
- **Goods are really bought.** They sit in the trader's pack, and can be bought back at the normal shop price.
- **Stock goes down for a reason.** Kitchens and desks use a set amount each game day, at most four days' worth at once. The smith's moss goes into the smith's existing sword work.
- **Quotes stay in `TradeSystem`.** Ego, reputation, place and regional prices all still apply.

### The rate

`better rate = ordinary rate + extra`, never above the good's full worth, and never above `0.765 / performance`.

That last cap is the cheapest the same player could buy the good anywhere (Loved 0.85 × the best place discount, rounded down to 0.90).
So no specialist price can be fed by a shop. An already higher ordinary price is never lowered.

A stack is priced as one sum and rounded down once, so splitting never pays more. In a composed deal, all lines share the same need.

| Performance | One perch | Four perch | Six perch (four wanted) | Six at an ordinary merchant |
|---|---|---|---|---|
| 35% | 3 | 14 | 17 | 10 |
| 49% | 4 | 16 | 21 | 14 |
| 63% | 4 | 19 | 25 | 18 |

## Phase 1: who wants what

| Who | Wants | Up to | Uses | Extra |
|---|---|---|---|---|
| Innkeepers (16 towns) | lake perch, raw meat or mushrooms, for one pot | 4 | 2 a day | +35% of worth |
| Sella, Second Bowl | lake perch | 4 | 2 a day, leaving one for her own cooking | +35% |
| Weaponsmiths | fire-moss | 3 | 1 a day, in the existing sword work | +25% |
| Weaponsmiths | salvaged timber or knotflax cord | 4 | 1 a day, leaving one for repairs | +40% |
| Scribes | sootroot pulp, pitchpod resin or wax | 4 | 1 a day | +40% |

**Why this is worth playing alone.** A fisher learns that the same catch is worth nearly double to the right person, but only four at a time, so a round of towns beats one counter. A hunter's meat competes for the same pot. Food sold is food not eaten on the road. General merchants still take everything at any time.

**How it is learned.** The person says what they are short of when greeted, and answers "What are you short of?" with the actual sum. The trade screen names the need, marks wanted goods, and shows how many units get the better rate before anything is sold.

### Self-critique before building

| Risk | Response |
|---|---|
| A quest board in disguise | No accept, no deadline, no tracker. A need is a fact about their pack. |
| Every innkeeper the same | True in phase 1. Differences belong to phases 4 and 5; the data allows them now. |
| Sums too small to care about | Four perch is two fifths of a trap. Phase 3 must add things money does not buy. Watch whether players return by choice. |
| Used-up stock just vanishes | It is declared use, with a saved record, until phase 2 makes it visible meals. |
| The daily pickup agreement at Cinderhold would pause once the smith has enough moss | Its agreed minimum stays the ordinary price. |
| Sleeping to refill demand | Two units a day; a room costs 10 drams. |

### Independent review (source reading, before play)

| Finding | Change |
|---|---|
| The Cinderhold smith would use up the timber kept for repairs; Sella's fish could vanish before she cooked | Daily use leaves one unit back (`KeepBack`) |
| One raw meat at +25% still paid 1 dram, the usual price, under a "better rate" label | Kitchens pay +35%, so one unit always shows a gain at ordinary Ego. Four perch pay 14, not the 12 first guessed. Below that Ego the screen says to sell a few together |
| The sale dialog opened at one unit, hiding the value of the batch | It opens at the wanted amount |
| Deal mode did not show how many units were wanted | It does now |
| After sleeping at the inn, the innkeeper gave yesterday's answer | Stock is settled each time the greeting is shown |
| Some innkeepers begin with mushrooms | Left alone: they do hold them, so they want less |
| A chair plus a seated innkeeper opened a "pile of items" instead of chat | A cell whose only creature can be spoken with resolves to that creature, not a pile |
| "4 mushroom" | "4 mushrooms" through plural names on each good |
| The shortage line read like a different speaker after narrated greetings | The line is quoted when the greeting ends in a quoted sentence |

### Discoverability: the wanted indicator

A trader teaches the player what they want. When you hear it the first time — in the greeting, in the "What are you short of?" answer or when you open the trade screen — the goods are tagged in your own pack. Each wanted row carries a gold pip on its icon and the text "Innkeepers pay more for this when they are short." in its detail line. On the trade screen a wanted row reads "Wanted ×N" where N is the number that still gets the better rate, with a gold pip on its icon. The marker is per-listener: your pack says what YOU have heard, not everything anyone has ever said.

### Automated checks (before play)

- `LivelihoodTests`: 31 cases. Four mutants were each caught: demand that never falls, daily use that repeats on every call, the price cap removed, one need paid twice in a deal.
- Wide economy, conversation and settlement gate: 1,482 cases, 1,476 pass.
- The 6 failures are not from this work. The same 6 fail on the commit before it (1,451 cases, 1,445 pass): `QuillholdCompositionAdversarialTests.PalimpsestScribesKeepActualRenewingInkStockAndItsFactoryGate` (2 cases) and `TineCompositionTests.FinalNativePipelineKeepsOneRealCopyServiceAndAllDryArrivals` (4 cases) find two scribes when run after other suites, and pass when run alone. Some earlier suite leaves state behind. Not yet traced; left alone.
- One expectation changed on purpose: Sella's bridge order for one perch now reads "(3 drams)", not "(1 dram)".

### Play, phase one

Three players ran on this build (09b33f70f), each in a disposable Mac user-home.

**Directed check (full knowledge).** Saw the innkeeper and the scribe in Sill; found the smith on the map but lost them in the dawn wandering before chat. Both traders greeted with the shortage line. The question "What are you short of?" gave live sums: "4 lake perch: 15 drams (usually 8)" and "4 sootroot pulp: 10 drams (usually 5)" (the mushroom singular was flagged and fixed). The trade screen showed "Pays more for 4 more of: …" and a "Wanted" tag on every matching row. Two single mushrooms sold at 2 drams each against the ordinary 1, with the green split line in the sale dialog and the demand count moving 4 → 3 → 2. Buying a mushroom at 7 to sell at 2 loses, as designed. Save → quit → Continue kept the demand at 2. ([frames](Docs/DesignLab/evidence/DL-067-trade-check))

**Fishing newcomer (no knowledge).** Walked around the Gleaners' well and Sill looking for a way to fish. The pond, reeds, the river and a "settling pocket" on the bank had no fishing action — only examine, fill and build-campfire. Spoke to the well steward about the well; opened a world-map "$" sign expecting a merchant and found a warden who did offer trade, but with no fish and no fishing tackle. By the end they were trying to sell starter seeds. **The pack mark was not seen**, because they never got close enough to a kitchen trader to be told what one wants. Fishing is not yet a thing the world explains how to start.

**Preexisting defects surfaced by the directed check.** Seated-NPC pile fixed (see Files). Townsfolk wandering lanes at Dawn and going indoors at Dark makes a specific trader hard to find; not phase one's scope. A sari-snake and a soot gremlin killed named townsfolk (apothecary, scribe, well steward); not phase one's scope.


Works through normal play for three trades; conserves goods and drams; survives save and load; exploit-tested; played by people who were not told the answer.

# Caves of Ooo — Early-game economy audit

**Investigation date:** December 6, 2026  
**Published to main:** December 9, 2026  
**Status:** Independent, read-only historical investigation; recommendations and proposed experiments, not implementation instructions or claims of completed changes.  
**Audited branch:** `lab/designer-capability-2026-12-01`  
**Audited checkpoint:** [b3feab94ff646ae6a9dba704282581d0ae33a218](https://github.com/stevenrichter16/caves_of_ooo/commit/b3feab94ff646ae6a9dba704282581d0ae33a218)

The audit was conducted independently of the active building campaign. Publication of this document does not merge the lab branch or change gameplay. The analysis below describes the pinned lab source and recorded play, not a fresh audit of main as of publication.

## 1. Executive assessment

The early-game economy is already producing desirable emergent behavior. Travelers are beginning to make decisions based on values, safety, relationships, equipment needs, and future plans rather than exclusively maximizing money.

However, there is a potentially significant imbalance between **earning a living and progressing a character**. Fishing can provide food, gathering can supply materials, and settlement work can build relationships. If exploration and combat are overwhelmingly better at converting time into equipment, experience, wealth, and access to new content, other livelihoods risk becoming supplementary activities rather than meaningful playstyles.

The aim should not be to make every activity equally profitable. It should be to make different activities produce meaningfully different forms of prosperity.

| Observed benchmark | Value |
| --- | ---: |
| Mended fish trap | 35 drams |
| Individual perch sale at ordinary performance | 1 dram |
| Leather armor | 86 drams |
| Fen's ore purchase | 49 drams |
| Ore delivery reward | 24 drams + one fire clay |
| Fen's purchase-to-delivery cash loss | 25 drams before clay and other benefits |
| Goods offered by Kit toward armor | 47 drams |

Primary evidence: [DL-060 — The trap Lark bought for armor money](https://github.com/stevenrichter16/caves_of_ooo/blob/a20e7d07bd99a404a90e0b331c8609fc9fe19647/Docs/DesignLab/evidence/DL-060/README.md) and [DL-061 — What Kit brought home from the grove](https://github.com/stevenrichter16/caves_of_ooo/blob/da6e72e6e/Docs/DesignLab/evidence/DL-061/README.md).

Kit actually acquired the desired armor through 47 drams in goods and 39 drams in cash, without completing the ore job or damaging the grove. This provides an alternative progression benchmark, though the outing included a tonic expenditure and a death followed by loading a save.

The evidence comes from simulated observers and directed native controls. It establishes specific choices and transactions, not human population-level preferences or representative average returns.

## 2. Underlying pricing model

Pinned source: [TradeSystem.cs](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Assets/Scripts/Gameplay/Economy/TradeSystem.cs#L47-L131), [RegionalValue.cs](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Assets/Scripts/Gameplay/Economy/RegionalValue.cs), and [BarterDeal.cs](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Assets/Scripts/Gameplay/Economy/BarterDeal.cs).

Trade performance begins at 35%, increases seven percentage points per Ego modifier, and is bounded between 5% and 95%.

Faction standing changes prices: loved 0.85, liked 0.95, neutral 1.0, disliked 1.10. Settlement conditions can also influence prices. Regional scarcity scales the underlying value of eligible goods; the current RegionalValue implementation specifically handles salt.

For a positively valued item or stack, with base value V, count n, trade performance P, regional multiplier R and effective faction/place price modifier M:

- Purchase price = ceil(V × n × R × M / P).
- Sale price = max(1, floor(V × n × R × P / M)).

Working-site markets clamp their combined effective price modifier to at least P.

Ignoring rounding and other modifiers, immediate resale recovery is P squared.

| Trade performance | Purchase price recovered on resale |
| ---: | ---: |
| 21% | 4.41% |
| 35% | 12.25% |
| 49% | 24.01% |
| 56% | 31.36% |
| 70% | 49.00% |
| 84% | 70.56% |
| 95% | 90.25% |

This explains why Lark sold a fish for one dram and saw it offered back for 15. Ego is not merely a small merchant discount: it changes which activities are commercially viable. A martial character and a socially specialized character effectively participate in different economies.

## 3. Fishing: deeper economic analysis

### Production constraints

Pinned sources: [FishTrapPart.cs](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Assets/Scripts/Gameplay/Items/FishTrapPart.cs), [FishStockPart.cs](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Assets/Scripts/Gameplay/Items/FishStockPart.cs), and [machine design, section 3n](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/MACHINE-INVENTED-USES.md).

| Property | Value |
| --- | ---: |
| Observed trap price | 35 drams |
| Raw perch base value | 5 |
| Maximum catch rate | 2 fish/day |
| Trap storage | 4 fish |
| Initial pond capacity | 4–8 fish |
| Pond regeneration | 1 fish/day |
| Bait | None |
| Fuel | None |
| Sustainable yield per pond | At most 1 fish/day |

Multiple traps on the same pond share its population. Buying additional traps does not indefinitely multiply production. This is desirable ecological design: geography, routes, maintenance and stewardship matter. The temporary catch rate of two fish per day must not be mistaken for sustainable production.

### Batch pricing

DL-060 measured individual sales. The count-aware pricing code multiplies base value by the stack quantity before rounding. At neutral standing and 35% performance:

| Quantity | Individual transactions | One batch |
| ---: | ---: | ---: |
| 1 | 1 | 1 |
| 2 | 2 | 3 |
| 3 | 3 | 5 |
| 4 | 4 | 7 |
| 8 | 8 | 14 |
| 20 | 20 | 35 |

Four perch together yield 75% more revenue than four individual sales. Lark's observed sale was correct but is not representative of efficient commercial fishing. These batch quotes are analytical results from the source, not independently replayed Unity transactions.

### Investment recovery and build sensitivity

Lark started with 51 drams and retained 16 after purchasing the trap. Selling individual fish requires 35 catches to recover the purchase. Selling in batches of four requires 20 fish, or at least roughly 12–16 days from a single initially stocked pond.

Buying the 86-dram armor afterward requires another 70 drams, or 40 fish in four-fish batches. The optimistic lower bound is 32–36 game days from a single pond with an initial capacity of 4–8.

Compare that with Kit's armor acquisition during a gathering/exploration outing.

The following model assumes neutral local pricing, a trap base value inferred as 12 and perch base value of 5:

| Trade performance | Trap price | Four-fish batch revenue | Fish to recover trap, whole batches |
| ---: | ---: | ---: | ---: |
| 21% | 58 | 4 | 60 |
| 35% | 35 | 7 | 20 |
| 56% | 22 | 11 | 8 |
| 70% | 18 | 14 | 8 |
| 95% | 13 | 19 | 4 |

Extreme performance levels are sensitivity scenarios, not established attainable starting builds. A 21% character with Lark's starting purse could not buy the trap without first earning more.

General calculation: for batch size n, sale revenue S, per-trip equivalent expense C and trap cost T, net batch proceeds are S − C. If positive, required fish are n × ceil(T / (S − C)). With initial pond stock K, an optimistic lower bound on days for F fish is ceil(max(F/2, F−K)). It omits missed collections, initial timing details, lazy reconciliation effects, travel, discovery, injury and other interruptions. It is not a guarantee of actual catch timing.

### Provisioning

The [roasted perch verification](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/Verification/MachineSystems/RoastedLakePerch20261126/README.md) records that raw and roasted perch both weigh one pound and have a base value of five drams. Raw perch heals 2d4, averaging 5 HP. Roasted perch heals 2d4+2, averaging 7 HP. Four fish thus provide an average of 20 HP raw or 28 HP roasted, a 40% improvement. Roasted perch can also [heal injured companions](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/Verification/MachineSystems/SharedRoastedPerch20261126/README.md).

However, [RestSystem.cs](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Assets/Scripts/Gameplay/Settlements/RestSystem.cs) supports full healing at safe, usable resting locations, normally advancing the clock by only 60 ticks. This limits food's incremental value primarily to situations where rest is inconvenient or unavailable.

Lark cooked a perch at the Second Bowl to recover three HP lost fetching it. This demonstrates a useful interaction, but also that retrieval risk can consume the catch's benefit. Reed kept a raw fish and expressed interest in checking the trap when passing the Stump, not making a dedicated trip to sell fish. Future visits were stated intentions, not observed behavior.

**Verdict:** Fishing is more convincing as supplemental expedition provisioning than as a primary early-game livelihood. Preserve the ecology; examine acquisition cost, geographical access, commercial destinations and downstream utility.

## 4. Settlement work: Fen's economic sacrifice

Fen deliberately preserved the grove and fulfilled a promise despite a monetary loss.

| Transaction | Cash change | Purse |
| --- | ---: | ---: |
| Starting purse | — | 42 |
| Sell two iron spikes | +5 | 47 |
| Sell spare dagger | +3 | 50 |
| Buy choir-iron | −49 | 1 |
| Deliver ore | +24 | 25 |
| Receive fire clay | Material reward | 25 |

The purse declined by 17 drams, but Fen surrendered eight drams' worth of possessions. The complete change in liquidatable wealth from the purchase-to-delivery exchange is therefore −25 drams plus the value of the fire clay, before travel costs.

| Alternative | Return and tradeoff |
| --- | --- |
| Buy ore for 49, deliver | −25 drams + clay; grove preserved |
| Deliver already-owned ore | +24 drams + clay; consumes ore |
| Sell already-owned ore | +6 drams; job remains open |
| Mine two ore, deliver one | +24 drams + clay + spare ore; harms Rot Choir standing |
| Postpone or release job | No immediate income; preserves cash, goods and health |

Earlier [Cinderhold reward verification](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/Verification/MachineSystems/RegionalIronRewards20261126/README.md) established a two-ore mining yield, a 24-dram reward plus clay and an iron spike costing 22 drams. The [Morrowfast carried-ore comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/Verification/MachineSystems/MorrowfastCarriedOre20261126/README.md) established an 18-dram job premium over the six-dram resale offer for the same already-owned ore, plus fire clay.

Fire clay's replacement cost is distinct from its market value. Producing one clay at a heated still can require eight mire and ten fuel; clay is also used in lasting settlement projects such as [Cinderhold's seep sealing](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/MACHINE-CINDERHOLD-PROJECT-SUPPLY.md). A player pursuing those projects can avoid gathering, fuel consumption, access to processing equipment and exposure to hazards by using the reward.

Preserve Fen's ability to knowingly accept an economically unfavorable choice. Increasing the reward merely because buying the input produces a loss would undermine that choice. Instead, expand distinct legal/ecological ways to source ore so the choice is not limited to damaging the grove or paying retail.

### Ego and contract economics

Assuming neutral pricing and an inferred ore base value of 17:

| Performance | Ore purchase | Cash reward | Cash margin before clay |
| ---: | ---: | ---: | ---: |
| 21% | 81 | 24 | −57 |
| 35% | 49 | 24 | −25 |
| 56% | 31 | 24 | −7 |
| 70% | 25 | 24 | −1 |
| 95% | 18 | 24 | +6 |

A socially specialized traveler could potentially preserve the grove without incurring Fen's cash sacrifice. Attainability of these performance levels during early progression remains unverified.

## 5. Gathering, exploration and combat

### Gathering and salvage

Kit began with 42 drams and obtained goods including a bead, honeycomb and brine. At the armor purchase, 42 cash plus 47 in barter goods represented 89 drams of purchasing power. Kit exchanged 39 cash and the 47-dram goods for armor, retaining three drams.

The 47 drams represent goods offered, not proven newly acquired gathering profit. Exact inventory attribution is required to separate prior possessions from newly gathered salvage. Kit also consumed a tonic and died before reloading, so this is not evidence of a safe repeatable route.

Gathering's advantages are low capital requirements for accessible loose resources, immediate returns, multiple uses for materials, overlap with other objectives and freedom to abandon poor sources.

Lark's acid crust drew a zero-dram offer. Low market value is acceptable when the resource has discoverable useful processing, magical or other purposes. Otherwise it risks becoming meaningless inventory clutter.

### Exploration

Exploration provides equipment, containers, settlements, merchant discovery, resources, crafting stations, quest opportunities, shortcuts and future income sources. Even expeditions with little immediate wealth can improve subsequent decisions. Discovering a fishable pool and a workable approach, or a legal source of ore, creates reusable knowledge.

The concern is the breadth of simultaneous rewards compared with specialized livelihoods.

### Combat

The [loot design](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/DENSITY-LOOT-COMPLETION.md) supports equipment and material drops alongside combat experience. Combat can produce direct monetary loot, equipment, XP and access to dangerous locations.

Risk counterbalances these benefits: Kit's death and a subsequent cave-bear encounter costing 29 HP demonstrate real danger. However, a strong combat build may reduce the cost of each encounter as its equipment and abilities improve. Investigate whether this compounds returns while fishing and gathering remain constrained by static production rates. The audit does not establish encounter-weighted combat income or causation.

## 6. Crafting and production

Evaluate crafting as both income and avoided expenditure. An illustrative item with base value 30 at neutral 35% trade performance sells at retail for 86 and yields 10 on resale. If its ingredients could otherwise sell for six drams, crafting for resale provides four drams of margin before labor, fuel and travel; crafting for needed personal use avoids up to 80 drams of net expenditure. This assumes the purchase would otherwise actually occur and is not an assertion that leather armor has such a recipe.

Crafting may be extremely beneficial for personal progression while weak as commercial manufacture.

Existing productive systems already provide a substantial foundation:

| Activity | Economic application |
| --- | --- |
| Fishing and cooking | Healing and companion care |
| Mire processing | Water, oil, fire clay |
| Settling trays | Renewable elemental reagents |
| Forge work | Equipment modifications and repair components |
| Cultivation | Consumables and crafting supplies |
| Ink production | Grimoire upkeep, rentals, scribe work |
| Material reclamation | Useful components |
| Camp installations | Production during other expeditions |

See the pinned [machine design](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/MACHINE-INVENTED-USES.md) and [economy design](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/ECONOMY-SYSTEM.md).

The opportunity is to give outputs meaningful destinations rather than add machines indiscriminately. Gathering mire, processing clay, selling surplus and contributing the remainder to a settlement should belong to one interconnected economy. Personal-use artisans should become less dependent on retail merchants; commercial artisans should build relationships with consumers that genuinely need their products.

## 7. Trading and regional specialization

RegionalValue scales salt from 0.5 near the flats to 2.0 far away (0.15 per zone, capped at 2.0). A fourfold underlying regional value difference does not imply profitability.

With neutral faction and place modifiers, ignoring rounding, a route is profitable when P² × (destination regional multiplier / source regional multiplier) > 1. At maximum regional disparity, performance must exceed 50% before costs.

Using a salt base value of 12, consistent with the economy design's example:

| Performance | Buy near flats | Sell far away | Gross profit/unit |
| ---: | ---: | ---: | ---: |
| 21% | 29 | 5 | −24 |
| 35% | 18 | 8 | −10 |
| 49% | 13 | 11 | −2 |
| 56% | 11 | 13 | +2 |
| 70% | 9 | 16 | +7 |
| 95% | 7 | 22 | +15 |

Ten individually quoted units at 70% yield approximately 70 drams of gross margin versus a 100-dram loss at 35%. Batch rounding changes the totals; actual stock, funds, tender, travel, danger and other expenses must be accounted for.

Retain the specialization, but support informed decisions: historical price observations, conversations about demand, and commercial work not requiring speculative cargo purchases. Trade should reward knowing the world as well as character attributes.

## 8. Comparing livelihoods and opportunity costs

This is a qualitative assessment, not measured comparative performance across generated worlds.

| Activity | Cash potential | Utility | Growth | Risk | Startup cost |
| --- | --- | --- | --- | --- | --- |
| Fishing | Low | Moderate | Limited | Moderate | Moderate/high early |
| Gathering | Moderate | High | Limited | Moderate | Low |
| Crafting | Low/moderate | High | Moderate | Lower during processing | Moderate |
| Exploration | High | Very high | Very high | High | Low |
| Trading (high Ego) | High | Moderate | Limited direct | Moderate | High |
| Settlement work | High potential | High | High | Variable | Variable |
| Combat | High potential | Very high | Very high | Very high | Moderate |

At baseline prices a 35-dram trap costs about 41% of leather armor, more than an ore job's cash reward and more than the observed 22-dram iron spike. A player with 500 drams and an established camp faces a different choice from a player with 42 drams and poor protection. The trap may be appropriate mid-game infrastructure but expensive entry into a livelihood.

### Fishing trip costs

For a four-fish batch selling for seven drams:

| Equivalent expense per collection/sale | Net proceeds | Fish to recover trap |
| ---: | ---: | ---: |
| 0 | 7 | 20 |
| 1 | 6 | 24 |
| 3 | 4 | 36 |
| 5 | 2 | 72 |
| 7 | 0 | Never |

These are sensitivity scenarios, not observed average trip costs. At three drams of costs, 36 fish require at least roughly 28–32 days from one initially stocked pond. A single healing consumable could wipe out several collections' profit. Integrating collections with other productive journeys is much more promising than dedicated single-fish trips.

## 9. Progression across different builds

- **Martial scavenger:** combat loot, salvage and contracts; stronger equipment opens valuable areas and may reduce costs. Low Ego may weaken sale proceeds; encounters can consume more than they yield.
- **Merchant and negotiator:** trade routes, shortages and supply work; better margins, cheaper tools and more valuable salvage. Requires capital, available stock, safe transport and solvent buyers.
- **Forager and provisioner:** consumables, renewable resources and avoided purchases; production can overlap other activities. Geography, weak cash returns and free resting constrain value.
- **Artisan and engineer:** equipment independence, material conversion and infrastructure; avoids retail and unlocks new resource uses. Tools, recipes, ingredients and fuel are barriers; resale may understate utility.
- **Scholar and grimoire practitioner:** reagent production, knowledge, ink and magical problem-solving; can substitute abilities for gear or direct combat. Books, ink and materials can impose recurring costs.
- **Settlement benefactor:** durable improvements, relationships, services and rewards; makes locations more useful. Projects can require resources upfront without strong cash returns.

Merchants and martial scavengers have especially clear purchasing-power progression. Other builds need equally clear routes toward independence, knowledge, safer travel, mobility, infrastructure and access, not necessarily comparable cash returns.

## 10. Defects versus balance judgments

### Confirmed behavior and historical corrections

| Finding | Classification |
| --- | --- |
| One perch sells for one dram at 35% | Intended pricing |
| Four perch quote seven as a stack | Intended count-aware pricing |
| Shared pond stock caps production | Intended ecology |
| Fen loses money purchasing contract input | Valid economic choice |
| Amai's old offer took HP before revealing terms | Historical interaction defect addressed in DL-061 |
| Smith omitted existing saleable ore when referring elsewhere | Historical information defect addressed in DL-062 |
| Customers struggled to reach counters | Demonstrated usability problem; partially addressed in DL-064 |
| Accidental settlement departures | Navigation problem; DL-065 adds departure feedback |
| Refused trap pickup could commit stock changes | Historical transactional defect previously corrected |

Later evidence: [DL-062](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/DesignLab/evidence/DL-062/README.md), [DL-063](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/DesignLab/evidence/DL-063/README.md), [DL-064](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/DesignLab/evidence/DL-064/README.md), [DL-065](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/DesignLab/evidence/DL-065/README.md), and [shared stock pickup verification](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/Verification/MachineSystems/SharedStockPickup20261127/README.md).

DL-063 shows Kit sacrificing the last cash and goods to fuel a personal fire, whereas a source-informed comparison cooked at an existing village kitchen without that expenditure. Some apparent economic friction is navigation or information friction; do not compensate for it simply by increasing rewards.

### ECO-01 — Same-market arbitrage (source-supported candidate)

Working-site markets clamp the combined reputation/local modifier to prevent a reversed spread. Ordinary markets do not receive that same clamp in the audited code. At 95% trade performance and loved faction standing (modifier 0.85), a base-value-30 item can theoretically be bought for ceil(30 × 0.85 / 0.95) = 27 and sold for floor(30 × 0.95 / 0.85) = 33. Potential six-dram margin per cycle contradicts the economy design's stated no-profit principle for immediate same-place resale.

Prioritize targeted reproduction at an ordinary non-working-site merchant. This is source-supported arithmetic, not a demonstrated exploitable gameplay configuration. Confirm attainable stats, faction standing, stock, tender and transaction behavior before calling it a confirmed exploit.

### ECO-02 — Minimum-price transaction splitting (source-supported candidate)

At sufficiently low performance the one-dram minimum per sale can make splitting advantageous. At 5% performance four perch together quote one dram, versus four drams when sold individually. Check low-value resources and large stacks, including barter lines. Economic results should not depend on how many redundant confirmation menus a player tolerates. Conversely, the ordinary 35% fish batch advantage is also a rounding consequence to consider. Preserve legitimate trade while addressing unintended partition incentives.

### ECO-03 — Batch-price transparency (usability candidate)

DL-060 does not establish that players understand how stack size changes effective unit prices. Existing count-aware calculations should be verified through the reader and transaction preview before introducing a new pricing system.

### ECO-04 — Pond regeneration and visitation timing (test candidate)

Test lazy time reconciliation: half-day versus two-day collection schedules, multiple traps sharing one pond, loaded versus unloaded zones, and equivalent saved histories. Distinguish legitimate storage/stock constraints from time-accounting discrepancies. No defect was proven here.

### Balance judgments, not established defects

Long fishing capital recovery, narrow manufacture resale margins, strong Ego specialization, unprofitable purchased-input jobs, free-rest competition with food, exploration/combat reward breadth and restricted fishing geography are design concerns. Several are desirable constraints whose effects need testing rather than removal.

## 11. Recommendations

Improve relationships between existing systems before globally adjusting prices or introducing large new systems.

### Priority 1 — Specialized buyers with actual uses and finite demand

An innkeeper lacking ingredients could offer 12 drams for four perch while a general counter offers seven. When the kitchen's need is satisfied, the premium disappears until stock is consumed or distributed. Do not implement unlimited permanent premiums.

| Consumer | Potential demand |
| --- | --- |
| Innkeeper | Fish, meat, vegetables, fuel |
| Smith | Ore, charcoal, bindings |
| Scribe | Ink, pulp, resin |
| Herbalist | Mushrooms, herbs, reagents |
| Steward | Repair materials |
| Caravan provisioner | Food, oil, water supplies |

The fisher and forager supply real inputs; the innkeeper prepares meals; travelers and companions use them. Procurement should correspond to finite demand, actual stock, funds and material use. General traders remain convenient.

The existing [MerchantPickupSchedule.cs](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Assets/Scripts/Gameplay/Economy/MerchantPickupSchedule.cs) supports scheduled collection, minimum prices, stock checks and buyer funds. Investigate extension of existing transaction and pickup systems rather than a parallel economy.

### Priority 2 — Affordable entry into livelihoods

Retain the 35-dram reliable commercial trap while investigating less capable alternatives:

- Improvised trap: candidate equivalent material cost of 8–15 drams; lower capacity or durability.
- Borrowed/rented trap: candidate 3–6 drams; temporary access.
- Permanent mended trap: 35 drams; reliable reusable installation.
- Settlement fishing rights: earned through work, restricted location or collection terms.

These are tuning hypotheses. Enable trial before heavy commitment and strengthen gathering, crafting, rental and relationships.

### Priority 3 — Reward infrastructure, not repetitive harvesting

A home camp can connect a fishery, grove, clay field and settlement. Its hearth, storage and processors make productive travel more valuable. Learning a timber source makes hearth operation easier; the fishery provisions companions; merchant relationships enable recurring collection; restoring settlements opens new tools and services.

Each investment should increase the usefulness of the existing network. Prefer this spatial, persistent progression to a conventional profession XP grind.

### Priority 4 — Distinct progression rewards

| Lifestyle | Progression |
| --- | --- |
| Fishing | Field provisions, better tools, water knowledge |
| Gathering | Resource knowledge, routes, specialized materials |
| Crafting | Recipes, tools, equipment independence |
| Exploration | Maps, shortcuts, discoveries, access |
| Trading | Commercial relationships, terms, supply networks |
| Settlement work | Services, relationships, durable infrastructure |
| Combat | XP, abilities, gear, dangerous-area access |

Selectively award character XP for significant accomplishments, not endlessly repeated harvesting.

The [Tine weir contract verification](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/Verification/MachineSystems/TineWeirContractDay20261127/README.md) provides precedent: 45 drams paid, one-day work, 15 drams and 60 XP upon reporting, and four perch stocked at each of two merchants. A 30-dram net cash sacrifice creates a lasting world improvement and progression.

### Priority 5 — Tangible nonmonetary benefits

Preserving the grove could grant access to natural materials, shelter, useful advice, alternative barter or permission to collect resources; damaging it could jeopardize those opportunities. These are proposals, not currently verified consequences. Do not automatically refund Fen's sacrifice.

The [Cinderhold project supply example](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/MACHINE-CINDERHOLD-PROJECT-SUPPLY.md) already describes lasting work expanding future paid stock of a sounding rod. Extend that pattern to make the way a traveler lives affect opportunities.

The [Sumphold-to-Sill verification](https://github.com/stevenrichter16/caves_of_ooo/blob/b3feab94ff646ae6a9dba704282581d0ae33a218/Docs/Verification/MachineSystems/SillEarnedSandFiltration20261126/README.md) provides another precedent: a reward material from oil recovery was used for a lasting filtration repair.

### Priority 6 — Regional variation

Candidate regional relationships, subject to verification against lore and actual sources:

| Region | Potential exports | Potential demand |
| --- | --- | --- |
| Spread | Timber, seeds, food | Metalworking supplies |
| Stump | Fish, wetland reagents | Fuel, dry provisions |
| Sodden | Mire derivatives, clay | Tools, vessels |
| Beating | Salt, minerals | Water, provisions |
| Choir territories | Biological materials | Culturally acceptable exchange goods |
| Industrial settlements | Tools, components | Ore, fuel, food |

Not every opportunity should be distance-based arbitrage. A damaged workshop might pay a finite premium for repair inputs; after restoration, its demand disappears and productive capabilities improve. Shortages and their resolution create economically meaningful world events.

## 12. Proposed fishing balance experiment

Do not immediately increase perch's universal Commerce value: that also changes retail prices and other trade calculations. Compare four independent variants with ordinary baseline performance and full four-fish batches.

| Variant | Trap cost | Four-fish revenue | Fish to recover cost | Optimistic minimum days |
| --- | ---: | ---: | ---: | ---: |
| Current ordinary market | 35 | 7 | 20 | 12–16 |
| Cheaper starter trap | 15 | 7 | 12 | 6–8 |
| Specialized buyer | 35 | 12 | 12 | 6–8 |
| Both | 15 | 12 | 8 | 4 |

These are idealized lower bounds, not guaranteed returns. Premium demand can run out, and lower starter trap capacity or output requires recalculating timing. Travel costs and missed catches further extend payback.

Fishing need not match a successful 47-dram salvage outing. It needs a believable payoff and a reason to develop infrastructure, geography knowledge and relationships while maintaining ecological constraints.

## 13. Independent economic playtest campaign

Most December 6 observers played related seed-84 histories, some from supplied states. That is useful for controlled comparison but not representative balance.

Propose six profiles across three seeds: fisher, non-destructive gatherer, artisan, merchant, settlement benefactor and exploration/combat adventurer. Evaluate each at day 3, 10 and 30, giving 18 starting runs and 54 profile-seed-horizon observations. Record build attributes, starting capital and conditions. Separate cold discovery from guided verification and keep failed/dead/reloaded histories visible.

Measurement checklist:

- Starting/ending drams and liquidatable inventory value.
- Equipment acquired/equipped and experience/abilities gained.
- Healing supplies produced and consumed.
- Materials acquired, processed and spent.
- Travel, injuries, deaths and reloads.
- Faction and relationship changes.
- Settlements permanently improved.
- Renewable infrastructure established.
- Useful locations and knowledge discovered.
- Outstanding promises and obligations.
- Purchases avoided through self-sufficiency.
- World time, active player time and passive production time.

World time drives regeneration, production, restocks and settlement work. Active time measures travel, navigation and actions. Idle production time overlaps other activities. Do not treat 20 days of trap production as 20 days standing at the pond; nor consider repeated safe waiting equivalent to engaging play.

Acceptance questions: Can a noncombat character progress? Does specialization change decisions? Do players voluntarily revisit installations and buyers? Are relationship and preservation benefits worth real sacrifices? Does combat risk appropriately counter its rewards as characters grow stronger? Which paths work as primary lifestyles rather than only supplemental income?

## 14. Priorities

| Priority | Recommendation | Benefit |
| --- | --- | --- |
| P0 | Reproduce same-market arbitrage candidate | Economic integrity |
| P1 | Investigate splitting and batch-price clarity | Remove artificial transaction incentives |
| P1 | Finite consumer-specific demand | Connect production and settlements |
| P1 | Affordable entry into livelihoods | Early specialization |
| P1 | Durable nonmonetary progression | Peaceful lifestyles |
| P2 | Camp-based production networks | Long-term investment |
| P2 | Regional trade specialization | Merchant characters |
| P2 | Food versus free-rest balance | Provisioning |
| P2 | Matched multibuild playtests | Representative balance evidence |

## 15. Final assessment

The promising aspect of the economy is the emerging relationship between materials, capabilities, geography, commitments and persistent conditions, not simply currency.

Lark eating the fish rather than selling it is a good outcome. Fen knowingly losing money to preserve the grove is a good outcome. Kit funding armor through gathering and exchanging goods is a good outcome.

The next major objective is to ensure these choices become sustainable, distinct lifestyles rather than isolated interesting transactions.

A wealthy merchant can prosper through money, trade relationships and routes. A self-sufficient traveler can prosper through reliable camps and supplies. An artisan can prosper through tools, recipes and production facilities. An adventurer can prosper through equipment, abilities and access to dangerous resources. A settlement benefactor can prosper through relationships, restored infrastructure and useful services.

The wilderness traveler should not have to become the merchant, the artisan should not have to become the adventurer, and the benefactor should not feel restoring a community was a mistake simply because killing enemies would have earned more money. All should feel prosperous for fundamentally different reasons.

This does not require equal profitability. It requires meaningful progression.

## Scope and limitations

The investigation was read-only and pinned to the lab checkpoint identified above. Relevant source files, design documents, transaction journals and recorded play evidence were inspected. No new Unity playtests were executed and no gameplay files, issues, or active lab campaign state were changed as part of the investigation.

Some attempted direct blueprint and recipe catalog lookups were unavailable; documented item values and explicitly identified inferred values were used instead. Comprehensive recipe-profit calculations, encounter-weighted combat returns, starting-build attribute distributions and actual long-duration fishing returns remain unverified. Numerical scenarios are analytical models, not new gameplay measurements. Balance recommendations are proposals, not claims of implemented changes.

The repository version of the audit preserves the findings, calculations and recommendations in static Markdown rather than the original chat's interactive graphics and calculator.

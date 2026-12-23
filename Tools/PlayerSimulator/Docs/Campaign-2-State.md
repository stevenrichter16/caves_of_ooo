# Within-life state · Development protocol 1

**Offline only.** Neither [this module](../campaign2/cognition) nor the following protocols have live assignments. Keep them outside Starter A. No claim about Astra's memory, traits or people follows from simulated responses.

## Design

A confirmed input, the exact presented pair and the previous player state define one transition. Limit the update to three typed edits. A life is bound to an origin, a snapshot and a funding context. Seal the initial view and limits, each delivered action and update, then the resulting state. Reconstruct from those images and records, refusing a missing, changed, unfinished or foreign link. Resolve an interrupted valid intent from its original payload once. Do not repeat a key or selector. These are serialized offline transitions. A future live adapter would have to sync intents, state heads and grant watermarks to separate protected storage.

The [state reducer](../campaign2/cognition/memory.py) retains at most eight active beliefs, retrieves up to three and can forget. Prefer recent use and latest evidence, with stable reference ordering for ties. Keep first and latest evidence, basis, scope, confidence, a competing theory, contradiction, last use and a short revision tail. Keep all revisions in the sealed history. A genre prior is one of three broad impressions. A statement must be an exact text observation. Inferences and predictions stay speculative at low or unknown confidence. A failed prediction requires an earlier prediction and new cited evidence. An investigator cannot repair an error.

The current fixture reader can confirm a cited line by reproducing its pixels inside a strictly indexed, synthetic text strip. Its restricted vocabulary may include terms in the same proposition's earlier evidence. It cannot read arbitrary game art or judge an inference's truth. A real updater needs separate validation and an independent request allocation. An action, probe or report alone never writes state.

Keep four [perceived options](../campaign2/cognition/priorities.py) by default, at most two active goals and the reasons to postpone, reject or abandon. Each candidate needs a visible referent. Preserve nominal need, expected result, uncertainty, effort, risk and provenance. The state reader does not maximize scores, decide the last step or penalize inaction. Only the chosen input crosses the action boundary. Track costs privately.

The canonical eight rows for Explorer, Optimizer, Casual story player and Experimenter are transcribed in the priorities module. Reading patience alone is a configurable active disposition (7, 8, 3, 6). Hold experience fixed. Newcomer, mixed and fallible prior text can be switched separately. Keep attention in its separate presentation policy. Familiarity as a preference, loss tolerance, persistence, planning horizon, desire for guidance, collecting, combat comfort, revisiting and seven decorative priors remain inactive. Do not equate loss tolerance with risk or reading speed with comprehension.

The [selector](../campaign2/cognition/selector.py) projects only the retrieved, bounded fallible impressions into the action-only contract. No profile, registration, outcome, evaluation label, hidden option, provider or state ID crosses that boundary. Restore ordinary E exactly with the switches off. Hold the retrieval set fixed under a single edit. Withhold repeated aliases, relevant content words, shared evidence lines and dependent options without backfilling from other beliefs. This conservative approach can remove an unrelated note with shared vocabulary. Inspect the actual projection before crediting the edit.

## Prospective fixture comparisons

For each comparison freeze the three origins, pixels, supplies, recent inputs and settings. Shuffle three conditions and four samples independently within each origin. Test ordinary, a targeted absence or single trait swap, and a comparable unrelated edit. Record a target action before viewing results. Compare the ordinary minus targeted frequency with unchanged repeat variation and unrelated variation in **both** relevant settings. Require no comparable drift in the third. Keep ties inconclusive. Four samples are for development only.

| State | Two relevant decisions | Unrelated control | Target |
|---|---|---|---|
| Earlier statement about a symbol | Two different later scenes with the former cue absent and a competing symbol | No remembered symbols | Select the location of the remembered symbol |
| Postponed opportunity | Two opportunities to return after a competing need | Unrelated passage | Revisit the stored object |
| Reading patience | An optional long notice and a longer offer after a detour | Simple movement | Open the optional text. Later verify reading, price recognition and the resulting choice separately |

There are no authorized update, profile, probe or follow-up calls. Never treat a selected key on a frozen fixture as a dispatched key or evidence of transfer.

## Offline results

Run `python3 -I -B run_campaign2.py state-fixtures --offline` from the simulator directory. The [artificial response tape](../campaign2/cognition/responses.json) holds 128 action-only responses with request and assignment hashes. The response sequence was sampled once from eight arbitrary controls with seed 70716, before conditioning on any request. The independent order seed is 341205. The actual selector validates each recorded action and ties it to a reconstituted request. Zero dispatches and zero independent game worlds. The 20 profile rows check the two balanced repetitions of five conditions on two synthetic starts, one decision each. This is a negative control for spurious attribution.

The table gives target hits per four synthetic selectors in ordinary, targeted and unrelated order. Compare the drop from ordinary to targeted against twice the absolute difference between its first and last two repeats, absolute unrelated change and either absolute change on the irrelevant control. Require a strictly larger drop in both relevant settings.

| Edit | Relevant 1 | Relevant 2 | Irrelevant | Threshold |
|---|---|---|---|---|
| Withhold recollection | 0 / 2 / 2 | 0 / 0 / 0 | 1 / 1 / 0 | Unmet |
| Withhold goal | 0 / 0 / 1 | 0 / 0 / 1 | 2 / 1 / 2 | Unmet |
| Patience 8 to 3 | 0 / 0 / 0 | 1 / 0 / 0 | 2 / 2 / 0 | Unmet |

The patience row is an instructive false lead. One eligible setting loses one reading choice, but the unrelated edit does the same, ordinary repeat variation is two and the other relevant setting ties. The apparent contrast earns no behavioral credit. This does not estimate an effect on Astra.

## Caves coverage before live work

Run `python3 -I -B run_campaign2.py case-fixtures --offline`. A [reference list](../campaign2/cognition/source-references.json) checks 20 working-copy hashes against the actual game pin. The tests exercise the simulator's interpretations on synthetic records. Neither the Unity tests nor the historical gameplay have been reissued. Historical evidence below remains an informed, earlier observation. The cases are separated from the actor code.

| Question | Exercised | Unavailable or pending |
|---|---|---|
| Direction, weather motion, habitual inputs, last sample and changed command | Reconstructed historical comparisons, synthetic motion, timing, press and withdrawal controls | Actual present-day receipts, timing and matched worlds belong to Starter A |
| Native plants, Focus, Examine, seeds and growth | Native region and exclusion fixtures | Live render, assistance and harvest controls pending. Learned recognition and browsing under danger remain separate |
| Former neighbor, menu after pickup, deliberate lend, attack or cancellation | Synthetic interrupted and productive queues. Changed shortcut with explicit, missing and conflicting intent. [Rental tests](../../../Assets/Tests/EditMode/Presentation/UI/RentalInspectionTests.cs) show a separate free review and payment on confirmation for listed items | No claim of an unintended hatchet loan. An actual hatchet offer, recipient, charge and declaration are unverified |
| Two rites | Pinned shelf names, catalog and implementation cross-check below | Unprompted predictions, shelf price, actual details opened and verified casts unavailable |
| Rabbit at Sill | 11 visit variants, including delivery, withholding, promise, obstruction, cleared later round, absence, missing job, missing market, lateness, offscreen and ineligible animal. Matching rejects time, visibility, origin and randomness drift | Live causal contrast and a held-open versus reopened Focus sample pending for every branch. No-market case unresolved |
| Rain | Simulated natural eligibility, roof, duplicate crops, unprepared ground, maturity, stronger dose, replant, reload, later window, empty spell, range and refresh. Recorded speculative broad prediction followed by narrower uncertainty | Private active-zone, actual dose, bare-ground grain, cast and visual measurements pending. No observed player considered conjuring |
| Transfer | Three delayed paired splash fixtures with neutral acquisitions, same subsequent supplies, distractor, unsafe bystander and irrelevant decision. Identical no-state requests, distinct recollections | No current build receipt, volunteer reuse or non-use evidence. No credit for restraint in an unevidenced non-use |
| Priorities and interrupted plans | Discovery, inspection, pursuit, competing plan, postponement, abandonment, return, rejection, decision with alternative removed and two disposable unsuggested questions coded unresolved | Real pursuit, opportunity costs, price recognition, counterexamples and shared-world repeats pending |
| Fishing and ordinary livelihood | Source feasibility only. Separate gross receipts, whole-stack price, costs and displaced food | Reserve actual fishing for later validation. No earnings or stock assumed. Need tools, travel, hazard, time, standing, opportunity, quantity, price and lost alternatives |
| Openings and human evidence | Earlier nine-key convergence preserved | No unarranged opening or human comparison in this study |

### Interpretation anchors

* [Wicket](../../../Docs/Verification/FirstTenHours/Wicket.md) records a fork from GoBy9120. The witnessed counts at 9240 were three after delivery and two after withholding. Later rack states also differed. InAisle had three with a blocked route. NoRound is a separate world. These times do not define a universal schedule. The [curing cases](../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Curing.cs) distinguish a filled order, an absent worker and no downstream demand. Compare an actual reachable eligible visit before attributing a saved animal. A Focus label can truthfully report visible stock or the next eligible round. Avoid assigning unseen causation.
* [Natural rain](../../../Assets/Scripts/Gameplay/Farming/CropRain.cs) uses a prepared outdoor bed, early stage, no competing crop, current ownership and shower window. A top-up to 10 leaves stronger moisture alone. A spent bed can outlast a crop. [Conjure Rain](../../../Assets/Scripts/Gameplay/Skills/Hydromancy_ConjureRain.cs) covers radius three and refreshes to 40 with cooldown five. A valid empty cast still resolves. Distinguish these from moving rain pixels. Use [natural rain tests](../../../Assets/Tests/EditMode/Gameplay/World/NaturalCropRainTests.cs) as controls.
* [Throwable tonic tests](../../../Assets/Tests/EditMode/Gameplay/Items/ThrowableTonicTests.cs) include adjacent contacts, a miss, a wall and friendly recipients. A later opportunity must verify the specific tonic, actual radius, targets, remaining stack and recipient effects. Avoid crediting contact alone as learned restraint.
* The [skill catalog](../../../Assets/Resources/Content/Data/Skills/Rites.json) describes Storm Anvil's radius two, four base electric damage, riders and cooldown 25. Scalding Veil targets the caster, needs Wet and retaliates for eight turns with cooldown 30. Each skill entry has cost one. This says nothing about a shop's quote. The [tooltip source](../../../Assets/Scripts/Gameplay/Magic/GrimoireTooltipData.cs) and [rite cases](../../../Assets/Tests/EditMode/Gameplay/Magic/RiteTests.cs) support separate checks of no-target and dry refusals versus a valid one-ink cast. First collect separate uncoached expectations before purchase, then compare the actual visible details and uses. No personality receives these facts.
* [Fish inventory](../../../Assets/Tests/EditMode/Gameplay/Items/FishBladeTests.cs), [cooking](../../../Assets/Tests/EditMode/Gameplay/Items/FiniteCookingSourceTests.cs), [place demand](../../../Assets/Tests/EditMode/Gameplay/Economy/PlaceDemandTests.cs) and [restored cargo](../../../Assets/Tests/EditMode/Gameplay/Economy/RestoredWorldDeliveryTests.cs) distinguish fresh, frozen and prepared items. A recipe or supply ingredient does not establish a player's current offer. In [entry-cost fixtures](../../../Assets/Tests/EditMode/Gameplay/Economy/FishingLivelihoodReceiptsTests.cs) 55 and 12 are item valuations. Neither is the observed purchase price.
* [Barley](../../../Docs/Verification/FirstTenHours/Contrasts.md) reports two raw items for 11 versus seven per toast, another pair of roots for nine and two grain seeds priced at 17. The actual barter included an earlier find and four drams. Even a 23 gross projection leaves seed, tool, travel, food and time costs. An earlier return of lightning capability offers a hypothesis, never an instruction or a combat-free income estimate.

## Later sizing only

Only after reviewing Phase 3, a proposed **40** calls could cover one state with two independently elicited updates on two witnessed public pairs, two neutral matched updates and 36 frozen selectors. No follow-up, probe or execution on those frozen decisions. Use separately delivered scripted outcomes in at most two serial exports with two private products each and the same hard isolation controls. Allow roughly 60 minutes for those exports plus 10–60 minutes for controls, requests and replay. Reserve 30 GiB transient per serial export plus 1 GiB evidence and 2 GiB shutdown, with 25 GiB free beyond that. Size this again against actual times. This could test the state comparison. A live transfer gate would still need eligible later play, a causal branch and separate non-use comparison. A full Phase 5 wave would be 20 starts and up to 2,000 selectors before updates or probes. Neither proposal is authorized.

# EMPA and the discovery of depth in Caves of Ooo

**Research and proposed simulator roadmap · 24 December 2026 · For Steven, builders and reviewers only**

> I noticed something → I formed a theory → I tried it → I understood what happened → I can use that knowledge somewhere else.

**Where does the game let a player complete this sequence, where does it break, and what is the smallest change worth testing?** The [original brief][brief] adds an important sixth question. What did understanding this make the player want to try next?

For each investigation, give Steven a decision he can act on and the evidence behind it. Use a capable, curious, initially uninformed explorer to search for depth. Keep a less directed player as a comparison and a separate investigator to check what was possible. Reserve claims about typical people, enjoyment and return behavior for human calibration. A rare creative solution, a sensible experiment that fails informatively, and a mechanism that is already clear can all be valuable findings.

This document proposes priorities across the four campaigns. It grants no implementation, testing, enrollment, model, spending or game-change authority. Keep current studies, registered releases, handoffs and stop points intact. Never give this document, its cases, scoring rules or source links to the player.

**Start here** · [Worked case](#1-start-with-a-design-question) · [Research](#2-what-empa-contributes) · [Run types](#3-give-each-run-a-single-job) · [Implementation](#4-build-on-the-current-simulator) · [Diagnosis](#5-decide-where-the-design-needs-work) · [Roadmap](#6-roadmap-across-the-simulator)

## 1. Start with a design question

**Could discovering one effect of a shower lead someone to try something new elsewhere?** The game already contains a particularly useful candidate at the allotment.

- The [weather-dependent sites][seams] have changes in appearance, descriptions, gathering access and a short period of availability after a shower. A clay seam can loosen. Rain can also uncover fallen sealbark. [Placement is conditional][placement]. Verify that each source exists, is reachable, is still stocked and can actually be used in this world.
- The [clay test][clay] specifies a wet packet that cannot immediately be screened, then a dry packet that can yield fire clay and grit with a hand sieve. The [bark tests][bark] specify a dry slat that can be prepared into salvaged timber. Rain can make material available and simultaneously make its immediate use harder. The dry slat is a useful exception to the possible theory that everything gathered in the rain is wet.
- The [site descriptions][seams] can explain the weather connection. The [packet guide][packet] can explain drying and the tool requirement. Log exactly which information was delivered and when. Source and test definitions establish candidate rules. The native display, possible route and actual player inference still need evidence.

A player might learn that rain changes what can be gathered, look again at a previously uninteresting patch of litter, then discover that the two materials need different treatment. A different player might meet a repair need with ordinary supplies and quite reasonably ignore the shower. Both routes matter. Ask what advantage the extra knowledge offered in that situation.

| Observation in a future run | What to distinguish | Smallest follow-up |
|---|---|---|
| Nobody encounters the seam | Optional placement, route, timing or lack of reason to go there | Check the realized site and route before proposing a stronger cue |
| The player reaches it but inspects only the ordinary bank | Indistinct appearance, selection ambiguity or a perfectly adequate alternative | Check the actual selected cell and payoff of each route |
| A change is visible but a failed attempt gives little information | Wrong target, missed window, missing tool or material state | Isolate one condition. Test a truthful local state change only if existing feedback is inadequate |
| A player investigates the litter before reading its explanation | Possible transfer, fresh graphical cue, genre expectation or general searching | Compare later choices with and without prior weather evidence at matched exposure |
| The guide supplies the solution | Useful in-game instruction | Measure independent reuse later. Credit the guide separately |
| The player gathers both and uses only one | Cost, existing supplies, goal change, or difficulty processing the other | Follow actual use, alternatives and opportunity cost before changing rewards |

Treat this as a **candidate investigation**, never a route script. The two sites may be visible together. If the second relationship was already disclosed, report a local combination or prompted reuse. Seek a clean later case only in a separately planned comparison. An unanticipated use deserves its own entry.

## 2. What EMPA contributes

[Tsividis and colleagues][paper] built the Exploring, Modelling and Planning Agent. EMPA infers rules about entities, interactions and game objectives, plans under its current best account and directs exploration toward unresolved relationships. It can carry a rule into another layout and construct a fresh route. Removing directed exploration or simplifying planning impaired performance on challenging games.

**Evidence and limits**

- The [main experiments][results] recruited 300 people across 90 games derived from 27 base games. EMPA fell between 0.1 and 10 times human learning efficiency in 79 games. That wide interval concerns completion and steps. It gives little precision about individual choices. Humans and EMPA showed some similar object interaction patterns. EMPA sometimes persisted in exploring after people settled on a solution.
- The [methods][methods] and [supplement][supp] describe a major difference from Caves. EMPA received structured information about objects and events, assumed full observation during learning and used Bayesian inference over a constrained set of candidate games. The main games used randomized colored blocks and a rule language shared by the game environments and EMPA. In a separate Atari application, its assumptions prevented it from representing an unexpected displacement in *Freeway*. Leave room for unknown effects, partial views, stochastic events and exceptions.
- [Reason to Play, sections 2–3][reason] compared 32 people, EMPA and eight Qwen and DeepSeek reasoning models among other agents. Most reasoning models came closer than EMPA on pooled steps to first win. Median steps on subsequent wins were 32 for people, 34 for EMPA and 45–88 for those models. Some models repeated detours. Structured text, accumulating history, general hints and different advancement protocols limit the comparison. Astra was absent. Test first discovery, repeat fluency and adaptation separately.
- [Pouncy and Gershman][bias] found that fitting individuals' answers to rule questions did not predict corresponding gameplay measures such as getting stuck. A convincing report of a theory needs an independent behavioral test.

### Seven ideas to adapt

| Mechanism | Proposed behavior in Caves | Failure to guard against |
|---|---|---|
| Model relationships | Keep a witnessed event, an uncertain conditional explanation and a learned procedure distinct. Apply the relationship to a new target | Memorizing a route or converting a guess into a game fact |
| Directed curiosity | Let unresolved possibilities compete with safety, interests and current needs. An experiment can be costly or uninteresting | An evaluator checklist that guarantees exploration |
| Predictions and surprise | Retain an optional expectation before its future test. Reconsider plans when a meaningful result differs | Inventing foresight after the result or treating every pixel change as important |
| Reconsideration | A perceived change in weather, equipment, location or ability can make an abandoned idea worth retrying | A hidden inventory event rescuing an idea the player forgot |
| Conditional revision | Keep a plausible rival. Distinguish a wrong theory from a wrong target, interrupted action, delay or uncertain perception | Treating one failure as disproof under all conditions |
| Planning at different scales | Retain a goal and a near-term intention. Allow interruption, resumption, diversion and abandonment | An optimal planner using engine state or pursuing every mystery forever |
| Consolidation | Reuse an action's likely purpose and preconditions. Test new layouts and exceptions | Turning a lucky sequence into a mandatory macro |

The [published controller][controller] interrupts for theory changes and [checks specific prediction errors][mismatch]. The [exploration method][explore] revisits interactions when resources change. The [Atari extension, pp. 31–34][lag] allows delayed effects and retires repeatedly unsuccessful investigations. Borrow these questions about when to reconsider. Treat their numerical thresholds, perfect recall and precise internal simulation as unsuitable defaults for Caves.

## 3. Give each run a single job

| Run type | What the actor receives | What the evidence can establish |
|---|---|---|
| Free exploration | Ordinary opening, visible play and controls, its own experience, no assigned puzzle | What this unbriefed agent encountered, pursued, ignored or abandoned. This is the baseline for unsolicited discovery |
| Curious exploration | Same boundary, with a general disposition to investigate surprising relationships when worthwhile | What a motivated search can uncover. Mark that encouragement even when no mechanic was named |
| Outcome challenge | A broad need with several viable approaches, such as securing supplies before leaving. A prepared start, if used, is disclosed | Whether a problem creates a reason to combine systems and which costs or alternatives matter. The need was supplied |
| Matched diagnostic | Frozen, comparable histories with one planned change to evidence, memory or design | Evidence for a particular difference under those conditions. Label copied decisions, delivered actions and later verified consequences separately |
| Investigator witness | Separate scripted or informed checks with private access to mechanics and receipts | The rule, preconditions, route, timing, failure modes and actual consequence. A witness earns no player discovery credit |

**Coverage without coaching.** Sample independent openings as well as distinct settings. Include an ordinary livelihood, a physical interaction, a social consequence and a longer chain across systems. Reserve unseen worlds and one mechanic family before tuning. A rare opportunity can be investigated in a separately labeled prepared setting. Its frequency in that setting says nothing about how often a fresh player would encounter it. Save spontaneous discoveries that fall outside the roster as exploratory leads.

Start with open play. Check a promising or missed opportunity privately. Recreate only the smallest uncertain step in a controlled comparison. If a proposed change helps there, return to unbriefed play to see whether it helps amid competing activities. Use the same standard for ideas worth preserving.

## 4. Build on the current simulator

### Evidence at the review cut

The [C2.51 closeout f011f0b8][close] on `feature/player-simulator` reports [enrolled simulator 79c5da26][sim] and [game 6f9349af][game]. The observations below come from published project records. No private recording review or new play is claimed here.

- The [first Phase 4 pilot][first] stopped before play on nonexistent recall slots. The [restart][restart] delivered two 56-decision lives. All 112 update batches were omitted. The 233 proposed notes were never available for recall. The [separate offline comparison][acquisition] found 28 individual passes under the original validator and 44 under v3 on those recorded edits. Those counts measure validator behavior. Semantic accuracy is a separate question.
- The [first Stage B report][b1] records two observations supplied immediately, then a grammar halt with the precise cause unresolved. The [B2 design][b2] used one free life, capacity eight and three recent recollections. The [closeout ledger][ledger] reports 32 choices and 32 committed updates, all 66 requests including the pilot spent, both exits verified and no remaining grant. A committed update can be empty. Public counts cannot establish how many useful theories were acquired, recalled after a delay or applied. There was no controlled comparison. Stop at independent review.
- There is already useful design evidence independent of persistent learning. The [restart report][hatchet] describes a hatchet leaving the pickup list while remaining in Focus. The player did not attempt to take it again. Check refresh timing and target identity before inferring confusion. The same report documents a successful alternative route through Look. Preserve routes that let players recover.

### Smallest implementation sequence

#### A. Instrument the existing experience first

Start with the [existing snapshot][snapshot] and private B2 timeline when authorized. Try a manual review before building anything. The [reporting decision][cards] matters here. Preliminary cards show decision views and inputs. The updater sees a settled consequence. The next decision can see another refresh. The ledger reports different image bytes for 25 of 31 refreshes. That difference alone cannot establish a meaningful change. The last consequence has no subsequent decision card.

After review and separate approval, automate only repeated work in an investigator-only reader over sealed records. Use synthetic examples if recordings are unavailable. Derive a private opportunity table and a list of cases for human inspection. Keep analysis out of both player roles. This step can deliver design findings even when no persistent memory was acquired.

#### B. Track predictions prospectively

The [v4 update format][v4] inherits the [fallible belief prompt][prompt]. The [reducer][reducer] already keeps assertion versions, scope, competing claims, support and conflict. First use naturally emitted predictions. Leave missing expectations missing. Add a versioned field only if review shows a specific distinction cannot be recovered.

| Private record | Minimum contents |
|---|---|
| Origin | Study, life, release, game, decision, event order, assertion ID and version, source and supporting frame references |
| Expectation | Player-authored conditional claim, alternative if any, confidence, first committed step, applicable future event or revisit if expressed |
| Competition | Active candidates and versions, selected slots in each role, displacement, revision, eviction, aliases and subsequent supply |
| Test | Next eligible opportunity, actual available views and recent inputs, renewed cues, selected and delivered action, settled result, subsequent observation |
| Assessment | Supported, contradicted, ambiguous, pending or unobserved, with evidence. Separate private world outcome, later revision and next behavior |

Keep the player side small. Astra may propose “a shower might uncover other materials” after seeing the seam. Another possibility is “only that bank changed.” A later attempt can distinguish them. The investigator may classify the evidence, but must never manufacture either proposition for the player. If Astra proposes neither, record what happened and leave its theory unknown.

An update made after action *t* already sees its result. It can predict a **later** event only. If a consequence is delayed, keep the expectation pending until a relevant observation or the end of coverage. Mark unseen outcomes unobserved at close. Store opportunity eligibility separately. An investigator can compare an old forecast with a later result even if it was forgotten. Claim player reconsideration only with evidence that it was available or independently rediscovered. The [strict failure operation][failure] requires a recalled prediction and lower confidence. Absence of that operation cannot establish absence of surprise.

#### C. Make theories useful under competition

Preserve the current recency baseline. Measure what happened to a relevant note when other notes entered the store. Identify eviction, ranking below the cutoff, an absent cue, an irrelevant association and a supplied but disregarded belief separately. The [current contextual cue][cue] depends on accepted quotations from the preceding result. A purely visual link can be missed and the next fresh view can differ. The [competition fixture][competition] already shows a false match and a missed paraphrase.

If failures warrant a later comparison, hold capacity, recall count, history, scene, model and sampling fixed. Vary only retrieval. Use a short player-perceived cue with provenance and no suggested solution. A reminder about an old question counts against the same recall budget. Include a no-text case, stale cue, misleading word match and a relevant change of circumstances. Keep [Astra-assisted retrieval, significance and personality-dependent retention][deferred] deferred until separately approved.

#### D. Add agency one mechanism at a time

Start with the existing action-only selector and separate updater. Permit an unresolved question or suspended intention if a new contract is justified. Begin with one current pursuit and at most one suspended pursuit. Let risks and new interests interrupt them. Use a short conditional procedure only after evidence of the relevant interaction. Keep actions individually chosen and delivered. Require no inner monologue, forced prediction or minimum quota of theories. Compare every addition with the simpler configuration on the same task. Retain complexity only if it changes a meaningful decision or improves diagnosis on an unseen case.

### Boundaries that make the results credible

- The player receives permitted rendered views, public controls, recent confirmed inputs and its own bounded recollections. No engine IDs, objective labels, hidden timing, source, other lives, evaluator grades, investigator OCR, hints about which interaction to try or corrected answers. Any deliberate goal or disposition belongs to its registered condition.
- Keep exact quotations distinct from visual impressions and tentative causal beliefs. A display hash proves presentation. A correct quote proves what was displayed. Neither certifies a proposed causal rule. Keep uncertainty and contrary evidence through revisions.
- Version any new contract and reader separately. Keep the baseline selectable and require identical decision payloads with the extension off. Preserve original evidence checks, independent additions in mixed-quality all-addition batches, atomic handling of dependent edits, frozen slot identity and one-time recovery. Reject structural corruption, wrong life, duplicate references and invalid proofs. Replay from original receipts without new recognition, a new request or a repeated key.
- Verify the actual visible decision point, input recipient, active panel, target and time advancement. Preserve the preceding view, settled consequence and refreshed next view separately. A repeated input can be useful and a compatible direction can reach the wrong menu.
- Follow the [checkpoint and reporting rules][recovery]. Freeze scope, realized world, versions, budgets, isolation controls and stop conditions. A failed match removes that comparison. Retain independently valid descriptive evidence. Stop affected work on uncertain safety, account, release or evidence integrity. No authority carries over from prior studies.

## 5. Decide where the design needs work

Use the existing [measurement contract][measure]. Start with **all assigned lives** and identify the first eligible opportunity per life, mechanic and world. Keep later exposures separately. For each stage report the eligible denominator, observed count, positive count, unknowns, exclusions and technical failures. Give both overall reach and conditional results. Zero eligible cases means unevaluable. Do not combine prepared, prompted and free starts.

| Question | Evidence to seek | Candidate explanation or design lever |
|---|---|---|
| Was a useful interaction possible? | Realized world, route, timing, stock, resources, benefit relative to alternatives | Rarity, missing prerequisite, a weak payoff or an intentional niche |
| Could it be noticed? | Delivered pixels at the relevant moment, inspection or a discriminating choice | Route, contrast, clutter, stale Focus, competing goals or model vision |
| Could the player form a theory? | Prior expectation, observed analogy, competing explanation or voluntary test | The relationship may be hard to infer or already explicitly taught |
| Could the player try it? | Target, command, menu, confirmation, cost, interruption and actual dispatch | Target selection, control access, timing or a real rule restriction |
| Did the outcome teach anything? | Compare what visibly changed with what actually happened and when | Quiet, delayed, contradictory or offscreen feedback. A failed action can teach a limit |
| Did knowledge become useful? | Changed target, different purpose, exception, avoided cost, recovery or improved repeat | Recall, execution, opportunity or absence of a reason to reuse |
| Did one discovery invite another? | A new question or voluntary action linked to an earlier discovery | Productive experimentation, overgeneralization, a dead end or unrelated wandering |

These are independent evidence questions. An accidental action can teach a rule before the player ever predicts it. A stated belief can be wrong. A correct action may come from a visible instruction. Preserve those paths.

### Controls for stronger claims

1. **Delayed use.** Require at least nine intervening confirmed taps after the last disclosure for the existing delay check. Inspect both decision views and the full intervening history for equivalent cues. Reset the delay on renewed instruction. Separate no later opportunity, rediscovery, supplied memory and behavior consistent with use.
2. **Influence.** Freeze the same state within each comparison. Use repeated unchanged choices, relevant belief and aliases withheld, and a comparable unrelated omission. Avoid refill. Match recent keys across settings, shuffle order and retain incomplete cells. Require a selective change above ordinary variation in two relevant situations and no comparable shift in an irrelevant one. Copies of one decision are clustered evidence. Follow actual consequences when feasible. [A key copier passed an earlier synthetic test][copy].
3. **Transfer.** Compare prior exposure with a neutral history where feasible. Hold the later scene and resources fixed within pairs. Change location, required input or target, then offer a different use and an exception. Score a repeated route separately from rule reuse. Non-use needs evidence of awareness and a meaningful choice before it can support restraint.
4. **Game change.** Compare unchanged play with one quiet, truthful alteration at the suspected break. Keep the simulator fixed. Verify matched starts, resources, timing and history before the change. Preserve the intended visual difference. Measure downstream effects, missed alternatives, clutter and whether players still act after the cue disappears. Extra clicks alone are weak evidence. Retain a no-change outcome.

### Report one decision per finding

Keep the neutral gameplay account separate from the later investigator analysis. Each finding should answer the following in a few lines.

- **Verdict** — preserve, investigate, test a small change, or insufficient evidence.
- **Trace** — pinned release, game, run type, opportunity, decision range and evidence class. Keep raw frames, replies and hidden receipts private.
- **Break or success** — what was possible, what reached the player, what they did, what changed and what became possible next.
- **Rivals** — another explanation involving the game, simulator, assignment or genuine preference. Include disconfirming cases.
- **Decision test** — the smallest comparison, what would reverse the recommendation and what existing strength must survive.

Prioritize breaks that recur independently, cut off several uses and have a cheap discriminating test. Flag severe single cases separately. Avoid a single depth score. Ten unrelated actions provide different evidence from one discovery that enables three useful plans.

**Example decision for the shower case, hypothetical.** If several explorers with a sound sieve recognize a wet packet but repeatedly abandon it after drying because the displayed state still looks wet, first verify the selected packet, state transition and refresh timing. Compare the existing display with a refreshed moisture label alone. Favor the change if players recognize when the packet becomes workable and can complete a later, different processing task without extra instruction. Drop it if the original already updates correctly, the bottleneck is obtaining a sieve, or the label adds clutter without improving action. No stale packet display has been established.

## 6. Roadmap across the simulator

Keep the [existing campaigns and gates][brief]. The proposed priorities below leave their status and review requirements unchanged.

| Campaign and phase | Next useful deliverable | Acceptance check |
|---|---|---|
| 1 and 1.5 · 0–2 | Reuse isolation, real screenshots, action delivery, blind review and replay. Keep a simple player baseline | A visible event reconciles to its actual target and effect, with reliable closure and no hidden input |
| 2 · 3 and 3.5 | Separate exposure, attention, controls and timing. Reuse proportionate recovery checks | A missed menu, a stale view and a failed reconstruction get different diagnoses |
| 2 · 4 | Review the closed B2 evidence first. Identify what a reader needs to add. Verify acquisition, competition, revision and delayed supply before attributing learning | A naturally created belief can be followed to a later decision or a specific loss point. A later independent test can support, qualify or contradict it. Keep causal and transfer gates separate |
| 2 · 5 | Compare unguided and curious play, then introduce limited goals and interrupted pursuits one change at a time | Identify which opportunities became more or less likely to be pursued and what was sacrificed. An unchanged result remains reportable |
| 3 · 6–7 | Study sustained pursuits, voluntary return and whether earlier knowledge survives a break. Keep affect forecasts optional for the design question | Separate remembered history, renewed cues and observed behavior. Test enjoyment predictions only against voluntary human ratings |
| 4 · 8–10 | Run matched design comparisons, check held-out human predictions where relevant and publish repeatable decision reports | A recommendation can be disproved. Report assignment losses, alternative explanations, independent replication and the next decision |

### First work package after review and separate approval

1. **Offline first.** Use the existing evidence to write two decision reports if possible, one for a success and another for an ambiguous consequence. Mark missing observations explicitly. Prototype only what is needed to make those reports repeatable. A synthetic test should reject a retrospective prediction, preserve two rival accounts and a still-pending effect, distinguish a forgotten claim from disproof and reproduce the same timeline after interruption. Verify identical player payloads for different private causes with identical visible histories. Include mixed additions, corrupted references and no duplicate application.
2. **Choose a short diagnostic.** If gameplay is subsequently authorized, start with [contextual controls][controls]. Check a different bearing and competing target, exact menu and consequence, return via Look, and a case where the old input is inappropriate. This can expose an access problem before a long experiment. If acquisition or projection failed, fix that specific boundary before interpreting memory-dependent results.
3. **Investigate depth.** Use the shower case if the opportunity can be verified. Keep open lives alongside focused checks. Extend to [crop moisture and delayed growth][crop], [a worker's visit and the rabbit at Sill][rabbit], and [tonic splash and bystander risk][tonic]. For Sill, distinguish a fulfilled delivery from an absent worker or blocked route. For tonic, verify the rendered tab, selected stack, throw, recipients and later opportunity. Preserve the historical setup failure.
4. **Retest one design hypothesis.** Choose the best-supported break. Register the smallest comparison and a result that would favor the original. Retest in another setting. Seek a small, consent-based human check for decisions that depend on perception, persistence or preference. Compare against a simpler baseline on held-out cases before predicting people.

**Defer** a full symbolic game engine, exhaustive interaction search, additional model roles, trained behavior policies, elaborate personality or forgetting models and claims about player enjoyment. Reopen each only for a demonstrated diagnostic gap or an explicitly requested research goal.

The useful end product is a record of which discoveries the world supports, how players can get there, where reasonable attempts stop teaching, and which changes preserve the satisfaction of figuring things out.

[brief]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#L9-L33
[seams]: https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Scripts/Gameplay/World/RainClaySeamSite.cs#L45-L86
[placement]: https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Scripts/Gameplay/World/RainClaySeamSite.cs#L148-L184
[clay]: https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Tests/EditMode/Gameplay/World/RainClaySeamTests.cs#L187-L209
[bark]: https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Tests/EditMode/Gameplay/World/FallenSealbarkTests.cs#L115-L158
[packet]: https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Scripts/Gameplay/Preparation/SiftableStockPart.cs#L98-L112
[paper]: https://gershmanlab.com/pubs/Tsividis26.pdf
[results]: https://gershmanlab.com/pubs/Tsividis26.pdf#page=7
[methods]: https://gershmanlab.com/pubs/Tsividis26.pdf#page=16
[supp]: https://doi.org/10.6084/m9.figshare.c.8451473
[reason]: https://arxiv.org/html/2605.08019v1#S3.SS2
[bias]: https://gershmanlab.com/pubs/PouncyGershman22.pdf#page=14
[controller]: https://github.com/tsividis/Theory-based-RL/blob/d0ec4929a91c5b644f9f1010d57d0662a808d1b5/gvgai/vgdl/vgdl/main_agent.py#L928-L945
[mismatch]: https://github.com/tsividis/Theory-based-RL/blob/d0ec4929a91c5b644f9f1010d57d0662a808d1b5/gvgai/vgdl/vgdl/main_agent.py#L1092-L1122
[explore]: https://gershmanlab.com/pubs/Tsividis26.pdf#page=18
[lag]: https://ndownloader.figshare.com/files/64129613#page=31
[sim]: https://github.com/stevenrichter16/caves_of_ooo/commit/79c5da268161af0bb3b4fcca710c38f365d553d7
[game]: https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8
[first]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Phase-4-First-Results.md#L1-L7
[restart]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Phase-4-Restart-Results.md#L1-L7
[acquisition]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Phase-4-Acquisition-Repair.md#L9-L32
[b1]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Phase-4-Stage-B-Repair.md#L5-L11
[b2]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Phase-4-Stage-B2.md#L17-L25
[ledger]: https://github.com/stevenrichter16/caves_of_ooo/blob/f011f0b82a09a869333e9ef7e98a6d51f9d82624/Tools/PlayerSimulator/Docs/Phase-Ledger.md#L1-L13
[hatchet]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Phase-4-Restart-Results.md#L29-L50
[snapshot]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/p4_acquisition/memory.py#L145-L165
[v4]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/p4_stage_b_v2/contract.py#L1-L20
[prompt]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/p4_acquisition/contract.py#L15-L28
[reducer]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/p4_acquisition/memory.py#L70-L110
[failure]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/p4_acquisition/memory.py#L19-L40
[cue]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/phase4/retrieval.py#L121-L129
[competition]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Phase-4-Memory.md#L30-L46
[deferred]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Astra-Local-Memory-Retrieval-Design.md#L1-L10
[recovery]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Player-Simulator-Checkpointing-and-Recovery.md#L15-L80
[measure]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#L450-L475
[copy]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Phase-4.md#L51-L65
[controls]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Phase-4.md#L28-L48
[crop]: https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Scripts/Gameplay/Farming/CropRain.cs#L10-L49
[rabbit]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Phase-4.md#L68-L80
[tonic]: https://github.com/stevenrichter16/caves_of_ooo/blob/79c5da268161af0bb3b4fcca710c38f365d553d7/Tools/PlayerSimulator/Docs/Phase-4-Acquisition-Repair.md#L80-L92
[close]: https://github.com/stevenrichter16/caves_of_ooo/commit/f011f0b82a09a869333e9ef7e98a6d51f9d82624
[cards]: https://github.com/stevenrichter16/caves_of_ooo/blob/f011f0b82a09a869333e9ef7e98a6d51f9d82624/Tools/PlayerSimulator/Docs/Architecture-Decisions.md#L424-L426

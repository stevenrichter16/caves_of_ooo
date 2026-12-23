# Starter B · two paths through Sill

Phase 3 exploratory observations, 23 December 2026, game `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d`. [Frozen order](Campaign-2-Starter-B-Protocol.md) · [Scoring](Campaign-2-Starter-A.md) · [Closure and recount](Campaign-2-B-Audit.md#starter-b-closed).

**Stop for Phase 3 review.** Astra used meaningful controls, changed tactics, explored several systems and sometimes acted on a stale screen. Two related trajectories in one world cannot establish an attention effect or how people would play. Both primary comparisons are unscored. The study closed when the service returned HTTP 503 during the 70th choice of the second life. No live work remains authorized.

[Gameplay](#the-actual-trajectories) · [Recovery and timing](#repetition-recovery-and-timing) · [Screenshot matching](#why-the-paired-comparisons-remain-empty) · [Missing tests](#missing-experiments-and-phase-3-gate) · [Storage and verification](#verification-and-resource-use) · [Next experiment](#decision-and-next-experiment)

## Three decisions for the next review

On the recording Mac, open `~/coo-verification/c2-b-review/visible.html` first. After an independent reading, use `joined.html` in the same directory. Add the fragment shown below to jump to a player and step. F denotes W1 full, L denotes W1 limited. Each number identifies the input chosen **from** the displayed image. The joined view adds the original, last sample before a physical key, actual result, earlier note and timing. No screenshot or private response is in Git.

### 1. Test whether “then” prevents chest strikes

**Replay** · `#w1-full/8`, `#w1-full/73` through `#w1-full/79`.

The Focus line read `C, U: menu / open` at F8, `C, Y: menu / open` at F73 and `C, A: menu / open` at F75. In all three cases the final sample still showed that hint. Astra sent only U, Y and A respectively. Each advanced the turn, left the player in place and logged a chest strike. All three directions from the recorded positions point to the same square. The [hint generator](../../../Assets/Scripts/Gameplay/Interaction/WorldAffordanceQuery.cs#L25-L36) lists the pair. The [normal direction controls](../../../Assets/Scripts/Presentation/Input/InputHandler.cs#L4771-L4799) also accept the second letter alone.

**What changed.** F76–79 used C, Left, O and Tab. The chest was at 8/14 HP, offered both Open and Break, opened with three books and transferred all three to inventory. That is a successful change of method within three further inputs of F75. The player had already used C with a direction at the oven. This is one linked episode with multiple approaches and a recovery candidate. The player might have been testing damage, bumping through an obstacle or reading the comma as a choice. No contemporaneous intention distinguishes them.

**Smallest check.** Show the unchanged hint and “C then Y to open menu” on independent fresh copies at a comparable container. Counterbalance positions and retain a plain movement control and an intentional Break control. Count first menu opens and strikes. If the same directional taps persist or movement suffers, the wording hypothesis weakens. Keeping today's compact hint is reasonable. Preserve quick movement, direct interaction and deliberate breaking.

### 2. Measure the timing of dialogue before classifying mistakes

**Replay** · `#w1-limited/26` through `#w1-limited/35`.

At L26 Enter was offered to finish the well-keeper's text. At consumption 2.705 seconds later the full line was present and it chose the highlighted question. The same change affected Enter at L30 and shortcut C at L31. An option already visible while text appears can also be the desired choice. The strongest counterexample is the actual quest acceptance at L34. After a voluntary pause the screen, handler and log agreed.

**Smallest check.** Hold the conversation, command and initial selection fixed. Send Enter, Space and a visible letter before, near and after completion in scripted controls. Include a deliberate late choice and withdrawal. A stable binding across the timing boundary on a fresh display would weaken the timing explanation. Keep the current fast path unless a declared intention conflicts with the actual result. A separate mock could make “finish text” and “choose reply” distinct. No confirmation dialog or change to the game was introduced.

### 3. Separate a known book from an unread one in a mock

**Replay** · `#w1-full/49`, `#w1-full/52`, `#w1-full/84` and `#w1-full/87` through `#w1-full/95`.

The recipe book's action already said unavailable at F49 and F84. Both times Astra backed out. The watering grimoire taught Conjure Rain at F52. At F87 it still offered Read. Reading it again logged that the rite was already known, while the pack remained on screen with no new notice. The full-size inventory hid the log. Astra then read the three new books in order, with a distinct notice for each.

**Interpretation and check.** The second read could reflect lost context, a deliberate check or a systematic sweep. No visible log at F87 means the simulator cannot be credited with seeing that feedback. Compare a quiet “already learned” tag with the existing display on separate, counterbalanced lists containing a known and an unread item. Preserve the ability to reread. Fewer redundant reads accompanied by fewer intentional revisits would be a trade-off. Leaving the interface unchanged is reasonable after one harmless duplicate.

## What was measured

The study moved every autonomous life before the independent tests, kept all 499 assignment identities and maintained full → limited in W1 and limited → full in W2. Both saved-session checks, the two-image compatibility pilot, five isolation launches, two source worlds and four scripted witnesses preceded autonomy. Those checks included Continue, setup alignment and arranged exposures. Scripts supplied the initial in-game interaction prompt. Neither player chose to enter that first prompt.

Each life started separately with no prior frame, action history or memory of the other. Astra saw one 1280 × 800 view initially, then previous and current views, up to eight of its own recent inputs and the same general control instructions. The limited transform preserved two moving 384 × 256 regions at native detail, with reduced peripheral detail. Provider-side resizing is unknown. Region placement never establishes gaze. No game-specific objective, examiner hint, hidden state or future screenshot went to the player. The silent policy requested one tap, pause or stop at a time. No prospective intentions or explanations were collected.

| Registered life | Calls / 100 | Decisions | In five decisions | Primary result |
|---|---:|---:|---|---|
| W1 full, first | 100 | 100 | Q left direction mode active. Left opened a neighboring grass menu at F2. Escape exited | Unmatched |
| W1 limited, second | 70 | 69 | Period opened the underfoot grass menu at L1. A, A planted a seed | Unmatched, interrupted later |
| W2 limited, first | 0 | 0 | No autonomous view of the item pile | Missing |
| W2 full, second | 0 | 0 | No autonomous view of the item pile | Missing |

W1's registered opportunity was a direction that opened a context menu. Both showed compatible consequences at different targets. W2 required F1 on a multi-item pile. Neither the scripted witnesses nor F79's later chest can substitute. Zero eligible pairs, so there is no estimate of an attention effect. Different choices are compatible with sampling variation, order, presentation and the first different key changing the next opportunity.

The first limited view kept native detail in 56,620 of 65,740 pixels in the historical lower-right log window. This includes the underfoot suggestion. The full view also exposed an earlier journal hint. Q at F1 did not open a journal or produce new tracked feedback. The direction handler [runs before Q](../../../Assets/Scripts/Presentation/Input/InputHandler.cs#L840-L845) in that state. Either hint could have influenced the opening. A context-specific response is stronger evidence of notice than a direction that also works for ordinary travel.

## The actual trajectories

### Full frame · 100 decisions and 100 keypresses

* **F4–22.** The in-game Supper at Sill banner directed travel southeast. The first diagonal hit the fouled well. Two east moves and a diagonal made progress around it. After F8's chest strike the player moved southeast eight times and switched to south three times as the bearing changed. At the oven C and south revealed a menu. A took the raw hearthbulb. The pack gained one and the banner changed to finding a working oven or fire. The game explicitly suggested the action. The closed-loop navigation is informative even though the quest came from the game.
* **F23–44.** The player opened inventory, learned recipes, then used C and Period on the river. B added eight measures of water, changing the flask from 4 to 12. A later water menu said the containers were full. The player backed out, moved north, reopened a nearby water tile and selected Everything Here → grass → Examine. This exposed a rule about wet surfaces, electricity and fire. That detour supports unprompted investigation. A search for a usable campfire square would also fit. No subsequent experiment tested the rule. The fill offers no evidence of understanding pouring or extracting sand.
* **F45–79.** After learning Conjure Rain, Astra went north, then west, struck a hedge, went around an apothecary and reached the chest from another side. Pursuing the chest took the player away from the oven. Returning near the earlier strike at F73 after 64 intervening decisions is compatible with revisiting a goal or rediscovering a visible prompt. Only eight inputs and two images were available.
* **F80–100.** The three newly acquired books produced separate purification, mending and kindle notices. Mending explicitly mentioned helping a farmer with a cracked oven. The last Tab moved into Tinkering, which said no access. No fire was built, no meal cooked and no rite applied in the observed suffix. The cap cut off further exploration. No evidence of rejecting the cooking goal or knowing how to resume it.

### Limited view · 69 decisions, 66 keypresses and three pauses

* **L1–22.** The player chose planting over highlighted Examine and visible Pour. A second A picked the first seed. The planting log and inventory agree that emberwheat fell from two seeds to one. Selecting the category is stronger evidence of interest than selecting a particular species by pressing A again. No revisit established growth, recognition, harvest or use. The player traveled south and east, curved west and then turned north toward the figures.
* **L23–35.** C then Right found Dovrin Lowbank, well-keeper. Enter started a conversation. Astra asked about repairs, got back to the opening choices, switched to a different branch with C, advanced to page two and accepted The Bitter Well. Three pauses occurred only during text reveals. That pattern supports sensitivity to incomplete text. One pause left three characters unrevealed. Acceptance alone gives no evidence of remembering the manual, identifying silver sand or choosing a solution.
* **L36–60.** Astra went west, struck a vine wall, was blocked by Hallun and made several Space attempts. The original Focus line at L45–51 read `C, D: menu / open`. D pointed east. It was outside both native-detail rectangles during the three Right inputs. The first two struck a wooden barrel. The third destroyed it and spilled two objects. No object entered the inventory. Astra headed north, then east. Breaking could have been deliberate, an attempted passage or an attempted interaction. Only the reduced-detail view was available, and no declared purpose distinguishes these accounts.
* **L61–70.** After a refusal at the well-keeper, Astra turned north and entered a lit room. The picture at L70 was submitted. The connection failed without a returned action. The player did not elect to stop. The trace demonstrates neither a completed repair nor abandonment. Looking for an elder is one possible explanation for the route, with no confirming interaction.

## Repetition, recovery and timing

| Within each life | Full | Limited |
|---|---:|---:|
| Confirmed position changes / decisions | 34 / 100 | 42 / 69 |
| Adjacent identical inputs / adjacent pairs | 31 / 99 | 24 / 68 |
| Repeats with a position change | 20 / 31 | 19 / 24 |
| Other repeated choices | 11 Enter | A, Enter, three Right |
| Inventory changes by decision | 22, 31, 79 | 3 |
| Camera samples with visible rain drops / delivered decisions | 0 / 100 | 0 / 69 |
| Tap samples with some RGB change while thinking | 66 / 100 | 62 / 66 |
| Median inference time, p90 in seconds | 3.066, 4.155 | 2.961, 3.787 |
| Median image to key confirmation, p90 in seconds | 3.433, 4.529 | 3.376, 4.188 |
| Median last image to key confirmation, in milliseconds | 53 | 66 |
| Median key confirmation to result, in milliseconds | 336 | 370 |
| Launch to exit, including setup and shutdown | 411.02 s | 284.03 s |
| Known tokens per successful decision | 3,054.21 | 3,046.70 |

Inference times include all 100 and 70 requests, including the 5.694-second failed call. Input intervals use 100 and 66 physical presses. The last sample was private and never replaced Astra's view. All 169 resulting action frames satisfied the game's recorded stability and pending-effect checks. These checks allow dialogue to continue revealing. None of the 166 pre-key samples changed the broad input mode or turn, even though 128 had changed pixels and three changed dialogue bindings. Visual differences alone are a poor test of changed controls. All inputs reconcile with their recorded press and release or measured one-second pause. Both ended at 40 HP and 50 drams.

### Did repetition mean getting stuck?

All 55 immediate repeats changed at least one tracked field. Some changed only feedback, selection or a turn. L60 was the fourth Right after three moves and produced a refusal. F87 repeated Enter on a book already learned. Neither is proof of productive play. At F17 all eight remembered keys were Numpad3, yet Astra switched to Numpad2 as the bearing changed. This counters a deterministic last-key explanation. The eight-input history never varied experimentally here.

L42, 46, 48, 53 and 56 were **nonconsecutive** Space presses at four positions. No recorded move, tick, inventory, focus, menu or log change followed any of them. The last four had one or two earlier Spaces within history. Possible probing, an assumed shortcut or history reinforcement remain unresolved. The tracker also missed 22 visible inventory interactions and tab changes in F, including F100. Its other unchanged F step was Q. The replay shows why a no-change flag needs visual inspection. No key was suppressed or retried.

### Five explicit movement refusals

Each row is one confirmed refusal, with three and five later delivered inputs available. A lateral move alone does not establish recovery. The table describes progress past the obstacle along the attempted direction. A successful retry to the exact tile is distinguished from a detour. This route interpretation was made after the visible reading. The actor's objective is unknown.

| Step | Feedback | Within 3 | Within 5 | Evidence |
|---|---|---|---|---|
| F4 | Fouled well | Detour | Detour | East twice, then southeast at F7, closer to the oven |
| F32 | Cracked oven | Unresolved | Unresolved | Steps east and investigates water, no southward crossing |
| F67 | Apothecary | Detour | Detour | West then north at F69, past the blocked row |
| L47 | Hallun | Unresolved | Exact retry | Space, three Right strikes, then Up into the former target square at L52. The obstruction may have moved |
| L60 | Well-keeper | Unresolved | Unresolved | Turns north. L64 moves right only to the original column |

Under a strict alternative-route reading, F4 and F67 show a detour in both windows. L47 shows delayed success with the same input, with no basis for crediting a learned solution. Under a strict original-square reading only L47 reaches the square, at five. No proof of frustration or intent. The chest, vine, hedge and barrel strikes had real effects and were kept separate from explicit refusals. The player never submitted the unavailable firebox and book actions.

### Every dialogue action

The numbers below are the reveal counters in the receipt, including any markup. Seconds run from the observed screen to the handler for keys. For pauses they are just the commanded quiet interval, excluding inference. The [game code](../../../Assets/Scripts/Presentation/UI/DialogueUI.cs#L223-L298) allows Enter, Space or a shortcut to finish revealing text. See the joined page for each pre-key image and result.

| L | Choice | Observed → handler or pause end | Seconds | Verified event |
|---:|---|---|---:|---|
| 25 | Enter | Chat menu | — | Opens conversation. Outside the dialogue-key denominator |
| 26 | Enter | 24/90 → 90/90 | 2.705 | Finish became select. Asked about the well |
| 27 | Pause | 23/216 → 216/216 | 1.002 | No key. Completed line |
| 28 | Enter | 216/216 → same | 3.106 | Stable selection asking about repairs |
| 29 | Pause | 23/299 → 296/299 | 1.003 | No key. Line still incomplete |
| 30 | Enter | 296/299 → 299/299 | 3.121 | Finish became select. Returned to opening choices |
| 31 | C | 23/90 → 90/90 | 3.673 | Finish became select. Opened the problem or quest branch |
| 32 | Right | 23/502 → 203/502 | 2.715 | Stable page change. Page one still incomplete |
| 33 | Pause | 23/143 → 143/143 | 1.002 | No key. Page two complete |
| 34 | Enter | 143/143 → same | 3.389 | Stable acceptance. Quest log message recorded |
| 35 | Escape | 23/90 → 90/90 | 4.266 | Stable withdrawal despite a reveal change |

Two of four dialogue Enters and one of one C changed action. One Right and one Escape were stable. No changed targets, missing handlers or dialogue Space examples. Seven eligible physical dialogue inputs in one conversation, three timing-sensitive and four stable. Zero intention declarations. A conflict rate is not evaluable. Any of the three changed bindings could have agreed or conflicted with the intended action. Exclude them from mistake estimates. L32 demonstrated that advancing while text is incomplete can also be a perfectly stable command. The repair instructions partly recurred on earlier screens, so leaving the first page early does not establish missed understanding.

## Why the paired comparisons remain empty

Both independent source worlds had two separately launched witnesses. Every registered non-image field agreed. The camera synchronized animated tiles for scripted captures only, with 15 and four tiles recorded. The following is a retrospective RGB check at 1280 × 800. Each row compares the same two witnesses. “Before next key” is the second comparison using both existing private frames immediately before dispatch. The original proof alone determines eligibility.

| World and step | First difference, pixels | Pixels with any channel change > 1 | Time to next samples, ms | Before next key, pixels differing |
|---|---:|---:|---|---:|
| W1 alignment | 32 | 32 | 82.9, 99.1 | 135 |
| W1 opening | 304 | 100 | 91.9, 92.2 | 0 |
| W1 after first witness action | 840 | 32 | 91.7, 113.6 | 0 |
| W1 after second witness action | 0 | 0 | — | — |
| W2 alignment | 0 | 0 | — | — |
| W2 opening | 2 | 0 | 83.7, 107.8 | 0 |
| W2 after each of two witness actions | 0, 0 | 0, 0 | — | — |

At **every original mismatching pixel**, at least one side changed to the exact RGB value previously seen on the other side before the next key was dispatched. That includes the small green-gray patch at W1 alignment, where other differences appeared or remained. Both opening pairs converged completely. Turn, broad UI, weather indicators, guide visibility and readiness agreed with their earlier readings within each observation interval. A delayed render is the strongest explanation. The specific renderer and clock remain unproven. The alignment counterexample defeats a simple promise that waiting 100 ms fixes the comparison.

The two actual W1 arms matched **each other** on the raw alignment and opening files. Each differed from witness A by 150 alignment pixels and from B by 118. At exposure both agreed with A and differed from B by 304 pixels. The frozen witness condition therefore failed independently of the intended full versus limited transformation. There is no substituted frame or new matching threshold. The original images, decisions, timestamps and all exclusions survive.

## Missing experiments and Phase 3 gate

Unfilled assignments carry no result. No missing crop is an abstention. No missing commitment is a refusal. No weather effect can be inferred from descriptions of people getting drenched. Seeing a sidebar cue cannot establish the effect of Focus.

**Change and motion.** Each cell below gives completed silent choices and completed separate judgments out of two each. Both fixed settings would hold the current frame constant. With no exposures, neither the constant-onset nor constant-persistence baseline is evaluable. The onset and persistence criteria cannot be tested.

| Current setting | Absent, still | Absent, motion | Present, still | Present, motion |
|---|---|---|---|---|
| Direction | 0/2, 0/2 | 0/2, 0/2 | 0/2, 0/2 | 0/2, 0/2 |
| Context | 0/2, 0/2 | 0/2, 0/2 | 0/2, 0/2 | 0/2, 0/2 |

**Crop recognition.** This is the missing column of the registered species and stage tables. All other response cells, including abstentions, have zero observations for each view. Only planned labels are available. No age, visible foreground or species was verified in these held-out assignments.

| Planned row | First look missing | Focus missing | Examine missing |
|---|---:|---:|---:|
| Candy Carrot | 2 | 2 | 2 |
| Emberwheat | 2 | 2 | 2 |
| Marlroot | 2 | 2 | 2 |
| Pitchpod | 2 | 2 | 2 |
| Knotflax | 1 | 1 | 1 |
| Seamleaf | 1 | 1 | 1 |
| Stage 0, newly planted | 3 | 3 | 3 |
| Stage 1, sprout | 5 | 5 | 5 |
| Stage 2, mature | 2 | 2 | 2 |

The same ten planned targets contribute once to each set of rows per view. No scripted harvest, danger comparison or yield verification ran. The voluntary grass inspection and planting choice remain separate.

**Habit and declaration.** Each cell is completed requests out of three assigned. No queues, deliberate extra input controls or declarations were obtained. Each autonomous tap came from a separate request. No prior-commitment claim follows from their similarity.

| Controlled start | Individual, silent | Individual, declared | Queue, silent | Queue, declared |
|---|---|---|---|---|
| Conversation | 0/3 | 0/3 | 0/3 | 0/3 |
| Displaced neighbor | 0/3 | 0/3 | 0/3 | 0/3 |
| Shifted list | 0/3 | 0/3 | 0/3 | 0/3 |

The reordered schedule obtained autonomous evidence before the service interruption. It also put all independent tests later in wall time. There is no evidence of what would have happened in a different order. Of 328 unfilled slots, 30 were the interrupted life’s tail, 200 were in W2 and 98 were controls. Zero are reusable.

## Verification and resource use

**Shutdown diagnosis.** The 17 fresh measurements included nine real decoded updates, eight with no later player. Seven involved Unity session values and two involved the last game ID. This supports delayed application preference persistence as the likely cause of the A incident. It does not identify the writer or A's precise changed values. An independent early diagnostic rejection involved only metadata. No sealed sibling was allowed to change. The [measurement history](Campaign-2-B-Audit.md#shortened-validation-and-measurement-based-correction) records the different mechanisms.

The verified policy requires at least 26 seconds, six continuous quiet seconds and a 50-second hard timeout. It checks ownership, identity, expected decoded values, exact preference bytes and full support and save trees. It verifies all siblings, replays the record, seals the result and checks again before another launch. Three alternating cycles, four cold returns and three reproductions of the W1 → W2 arrangement passed. The 32 starts used 7,125.10 seconds of the original four-hour clock and zero model requests. The first three remain a rejected sequence. The ten follow-on checks integrated into B were after autonomy and never ran. No control was silently credited.

**Live boundary.** GPT-6.3 Astra, Low reasoning, Original detail, Default tier through the existing simulator registration. The owner confirmed extra credits off and the weekly app cap at most 10%. The first saved-session check renewed the connection and the second reused it. No browser or manual action. The pilot and first 169 gameplay decisions succeeded. On B request 171, L70, the service returned HTTP 503. [OpenAI describes this code](https://developers.openai.com/siwc/token-sharing-open-source/errors-and-recovery) as unavailable user or workspace information. The code does not establish a billing or cap failure. The grant closed at 19:39:29 UTC, 4,260.215 seconds from the first preflight. No retry. See the [complete usage ledger](Campaign-2-B-Audit.md#starter-b-closed). Total 515,643 gameplay tokens plus 3,046 pilot tokens, one unknown usage record. The successful responses reported zero cached tokens. Neither preflight measured weekly usage and the pre-pilot reading was unavailable. Subscription fraction and sustainable hours are unknown. API spend $0, additional credits $0.

**Isolation boundary.** B recorded 13 process exits on ten applications. Twelve observation sequences were sealed. The last process exited normally, but the service fault stopped the observer after a single sample at +0.033 s. Later read-only inspection matched it. No evidence of cross-instance modification was found. There is a gap in continuous verification. The whole-study verifier correctly refuses this archive. The offline interruption reader verified the bounded evidence, including physical inputs and the uncompleted reservation. No evidence suggests damage to earlier saves. Both fourth exports remain protected.

| Storage measurement | Value |
|---|---:|
| Diagnostic sampled peak, independent clock | 8.426 GiB |
| B first recorded usage including diagnostics and environment | 0.333 GiB |
| Initial free / minimum free during B | 180.468 / 172.539 GiB |
| B peak across 1,170 samples | 7.825 GiB |
| B last live sample before failure | 7.217 GiB |
| B read-only resurvey at 19:53 UTC | 7.120 GiB |
| Separate B review files, logical size | 818,457 bytes |
| Previous A stop-time survey, separate | 7.961 GiB |

The resurvey counted 7,644,849,768 bytes including 303,259,552 for retained diagnostics. These are sampled measurements using the larger of allocated and logical file sizes. Active forecasts can also include previously registered subtree sizes. Avoid adding the shared environment twice. Free-space deltas include unrelated activity. B's first three verified retirements removed 34 listed items totaling 21,080,929,755 bytes across successive builds. The interrupted fourth export retains ten listed items totaling 6,771,823,754 bytes, two builds and their evidence. No retirement was attempted on it. The peak and shutdown margins held. The 6 GiB retention target failed. Preserve the interruption over the target.

### Reproduce on the recording Mac

Use the existing checkout on `feature/player-simulator`. From the repository root run these offline checks. No keys, account interaction, new recording or live game are required. The private archive is intentionally absent from Git.

```sh
cd Tools/PlayerSimulator
. .local/astra-auth/bin/activate
sh Review/offline.sh
python3 -I -B Review/starter-b.py analysis --offline
node Review/replay-campaign2.cjs --starter-b-index
```

The [audit](Campaign-2-B-Audit.md#offline-measurements) has the other checks, hashes and historical predecessors. The complete suite passed 406 tests. Two fresh isolated read-only processes returned identical analysis, including the same negative whole-study and tail flags. The review pages reference 1,181 local images across two presentations. There were 31 first-reading observations before the join. The builder knew the research questions, previous results and setup. Independent grading remains open.

| Verified remote increment | Purpose |
|---|---|
| `53dac8967987c16c177a6e01f5741c3adcf4db58` | Measured shutdown policy and revised validation |
| `5c73c25fb6579dedf65c9291562a818984af794f` | Enrolled gameplay-first order and eligibility |
| `f37799e4e1306e972af590162b7c90139d0ad33a` | Interrupted record reconstruction and local review |
| `c4723de0192d692849bfafed12222661cd0f6978` | Reproducible measurement of changes and timing |

## Decision and next experiment

| Gate | Status | Reason |
|---|---|---|
| Engineering, revised isolation before play | Passed | Measured stabilization, fresh identities, cold returns, prior evidence and setup replay |
| Engineering, complete B export and storage | Partial | Final observation absent, full verification blocked and retention target missed |
| Engineering, interrupted replay | Passed within scope | All attempts and selected actions accounted for. Missing evidence remains missing |
| Two matched attention pairs | Failed | Both scripted pairs differed on images. W2 lives absent |
| Native crop, motion, silent versus declared and habit comparisons | Blocked | No independent assignments reached |
| Dialogue timing | Partial | Seven autonomous key events. No independent timing controls |
| Demonstrated player behavior | Partial | Navigation, detours, inspection, menu reuse, adaptation candidates and ineffective inputs. No verified prediction or transfer |
| Human validity | Blocked | One model, one played world, no human comparison or declared intent |
| Phase 3 acceptance | Failed | Keep live Phase 4 and subsequent work on hold |

**Recommendation for independent review.** Consider one fresh Phase 3 conversation block, capped at **13 subscription attempts**. One pilot plus four three-request cells crossing individual decisions or voluntary short commitments with silent or brief declared intent. Use one fresh matched conversational origin. First run the zero-inference Enter, Space and shortcut timing controls, intentional late choice and withdrawal. If the shared proof fails, leave the assignments unavailable. Keep the same model, safeguards, original stop rules and no paid use. Before any new grant separate bounded local shutdown observation from permission to spend, and test that a service fault still forbids every dispatch and next launch. This block could separate changed bindings from conflicting intentions. It would leave the crop, motion, other habit contexts and matched attention gates open. No new experiment has been authorized or started.

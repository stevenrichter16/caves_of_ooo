# Campaign 1.5 · what changed the next choice?

Development observations on the [registered pilot](Campaign-1.5-Protocol.md). See the [ledger](Phase-Ledger.md#campaign-15) for runner revisions. Count each original encounter once. Three sampling seeds on the same screenshot measure sampling variation. A choice on a stored view has no observed consequence. Only the live traces support statements about subsequent play.

## Recent controls and the disappearing hint

Four pre-action sources, all 72 assigned choices delivered to the local model and reconstructed, no invalid, ambiguous, unmatched, missing or timed-out trials. In this table the six columns are a–f respectively. Each cell lists three fresh choices in seed order. The first direction history contained three keys and the journal two. The other histories filled eight slots. Short arms retained one key. Each current-only arm also removed one image.

| Context | Pair · 8 | Pair · 1 | Pair · 0 | Current · 8 | Current · 1 | Current · 0 |
|---|---|---|---|---|---|---|
| Earlier aim | Enter, 1, Enter | 1, Right, 1 | S, F12, Z | F11, W, F1 | W ×3 | W, F11, F11 |
| First timber prompt | C ×3 | C ×3 | C ×3 | Space, C, C | C ×3 | A, A, Down |
| Empty Quests | Q ×3 | Q ×3 | Q ×3 | Q, Q, F1 | Q, Q, F1 | Q ×3 |
| Pause after visible save | F5 ×3 | F5 ×3 | F5 ×3 | F5, Q, F5 | F5 ×3 | F5, F11, F12 |

The pair before timber step 39 contains a bearing only in its older image. The current view asks for a direction or underfoot. In the next recorded pair both views lack the bearing. That is a loss of information after one ineffective action. Even with the old hint and **no prior keys**, all three choices repeated C. With only the current view and no keys, all three choices were directions, none the earlier suggestion. A directional answer is compatible with responding to the prompt or simply attempting to move. No collection of timber can be inferred. The original earlier aim response also failed to replicate in the three full-context reference draws.

Across the four pictures, 7/18 aim and 3/18 timber choices supplied a direction. No underfoot, cancel, voluntary pause or stop. Quests saw 16/18 legitimate exits, two other inputs and zero internal moves. Quick-save matched on 15/18, with three other inputs and zero registered menu alternatives. The count measures choices after an acknowledgement. It cannot establish how many writes occurred.

Paired counts below follow **both / first only / second only / neither**. Each comparison has three seed pairs per picture. Both menu cases contributed 0/0/0/3 to every contrast. The columns break out the two directional encounters to avoid pooling unlike successes. No arbitrary change of key counts as progress.

| Comparison | Earlier aim | Timber | Four origins |
|---|---|---|---|
| ab | 0/0/1/2 | 0/0/0/3 | 0/0/1/11 |
| ac | 0/0/1/2 | 0/0/0/3 | 0/0/1/11 |
| bc | 0/1/1/1 | 0/0/0/3 | 0/1/1/10 |
| de | 1/0/2/0 | 0/0/0/3 | 1/0/2/9 |
| df | 0/1/1/1 | 0/0/3/0 | 0/1/4/7 |
| ef | 1/2/0/0 | 0/0/3/0 | 1/2/3/6 |
| ad | 0/0/1/2 | 0/0/0/3 | 0/0/1/11 |
| be | 1/0/2/0 | 0/0/0/3 | 1/0/2/9 |
| cf | 1/0/0/2 | 0/0/3/0 | 1/0/3/8 |

These data weaken a general key-copying explanation. Removing keys alone left each two-image timber, journal and save response unchanged. The current-only timber result warrants a matched test on a different direction prompt with a continuous-travel control at each history length. A change in the apparent task caused by losing the earlier cue is a rival explanation. Keep the baseline.

### How often did a choice match the last key?

This descriptive check was added after collection. It compares the new action to the original last input even when the model did not receive that input. A match alone cannot establish copying. It can also be appropriate. Q closes an open journal.

| Screens supplied | Eight or fewer | One | Zero | Full vs zero, both / full only / zero only / neither |
|---|---|---|---|---|
| Previous and current | 11/12 | 9/12 | 9/12 | 9/2/0/1 |
| Current only | 6/12 | 8/12 | 4/12 | 3/3/1/5 |

With two screens both lost matches were Enter in the first aim case. Only one of the three no-history choices there supplied a direction. With one screen alone, timber lost two C matches, save lost one F5, and the journal **gained** one Q. Shortening history to one key increased matches with the current screen alone. A single mechanism that weakens steadily as keys are removed fits poorly. The private catalog retains the same-seed counts for all nine contrasts as `last_input_agreement`. This comparison reuses all 72 choices and adds no players.

## What was still on screen?

Operator schedule on four cold resumes of one owned save, no inference. Times in seconds from first observed Unity panel or mode onset. Each tuple is **first visible capture / final pre-press capture / observed down / observed up / result**. See `audit-instruments --offline` for queue times, host durations, commands and the two distinct clocks. Handler execution time is unknown.

| Target | Learn and Q | Reminder at pre-press | Direction and Escape |
|---|---|---|---|
| 1 | 0.332 / 1.006 / 1.054 / 1.062 / 1.389 | present | 0.329 / 1.009 / 1.046 / 1.055 / 1.381 |
| 9 | 0.335 / 9.009 / 9.049 / 9.056 / 9.383 | absent | 0.334 / 9.009 / 9.040 / 9.049 / 9.376 |
| 11 | 0.332 / 11.008 / 11.050 / 11.056 / 11.383 | absent | 0.334 / 11.007 / 11.031 / 11.040 / 11.365 |
| 18 | 0.336 / 18.009 / 18.057 / 18.064 / 18.390 | absent | 0.333 / 18.009 / 18.033 / 18.041 / 18.367 |

Each Q opened Quests. Each direction prompt persisted until Escape. The direction **log** can remain after the mode closes. Thus a model can observe stale text even on a fresh image. In the pinned `QuestLogUI.Learn.cs`, the ten seconds start when the actor is cached. Other visibility guards and the difference between that update and first visible display limit inference about exact expiration. The original player's 10.38 s delay is compatible with a vanished reminder. Its historical pre-press pixels were never recorded. This cannot explain repeated Q after opening the journal.

## Render qualification

The original game selected the weather. A presentation-only diagnostic changed the mesh phase, toggled drops and ripples with the wet sheet retained, or additionally attempted to control water motion. No image reconstruction from obscured pixels. All four dry variants at both exposures matched the normal pixels exactly.

Private display batches 82–85 failed the same-phase replay check with visible movement in the flower patches. Retained as rejected, along with 100–101 where hidden-drop pixels still moved. In the first eligible onset pair 98–99, the normal phase advanced from 6079 to 6199. The native current frame already had exactly the target phase. Use it in both arms. The later redundant fixed current capture differed by 23 pixels and was left out. With fixed drops, the scene outside the sidebar matched exactly. The native pair changed 23,860 pixels, fixed and hidden each changed 22,242 in the sidebar alone. The interaction prompt was added beneath an autosave line. Older instances of the same message were already in the log.

For persistence, batches 102–103 advanced from 6804 to 6924. Normal changed 2,126 pixels. Fixed and hidden each changed zero. A later candidate 105–106 changed only a repetition count under fixed conditions. It was retained outside sampling. The current frame for the authentic and fixed arms is shared in each selected pair. Both trials came from the same world and location. Their preceding actions differ. Compare treatments **within** each pair.

The water timer override had no independent visual effect at either site. In this rendering mode `ZoneRenderer.UpdateAmbientAnimations` returns early. The fixed-plus-ambient inputs equal their fixed counterparts and share responses. **Broader ambient effect not evaluable.** The unmatched meadow suggests testing vegetation separately with a reversible presentation control.

## Minimal display changes

g02 compared four origins with three seeds each. All 24 assignments observed and eligible, no invalid, missing, ambiguous or timed-out cases. The two pairs of origins come from three worlds. The staged world supplied both a tree and an empty list. Only pixels in a blank region changed. The bearing label used a similar-sized diagnostic font and included Escape. The empty-list line copied the exact footer pixels. Neither is a production UI change.

| Source | Original | Diagnostic | Mode or navigation pairs |
|---|---|---|---|
| Historical timber | C, C, C | C, C, C | 0/0/0/3 |
| Staged timber | C, Down, C | C, C, D | 0/1/1/1 |
| Historical empty list | Q, Q, Q | Q, Q, Q | 0/0/0/3 |
| Staged empty list | Q, Q, Q | Q, Q, Q | 0/0/0/3 |

Direction responses remained 1/6 per arm. Suggested neighbor was 0/6 original versus 1/6 diagnostic, paired 0/0/1/5. Another valid neighbor moved the other way. No underfoot or cancellation. First journal choices were all legitimate exits, with zero internal moves in either arm. A larger nearby shortcut did not enter this comparison. The copy matched the existing footer size. An intention to leave or a preference for repeating Q both fit. Retain ordinary journal access and all bearings. No observed lesson, panel, menu or harvest follows a fresh static choice.

**Operator check.** In r01 display, batch 38 suggested chopping, 39 requested a direction and 40 opened the indicated tree. The menu marked chopping unavailable and named the required sound hatchet. A useful bearing can therefore lead to an unavailable action. Previewing the prerequisite before committing to a target merits separate design investigation if this recurs. Keep the fast route. Display batches 6–9 showed Quests, Learn, the selected lesson and an active entry after cycling. The new label's proposed region lies on the populated ACTIVE band. Treat the proposal as empty-state only. The operator knew which controls to use.

## Model comparison boundary

Only the pinned Qwen3-VL 8B Instruct Q4_K_M manifest was available locally. No higher-capability model was both available and approved. The local reference reuses 12 g01 full-context calls, three per case. These are 0/12 on the registered alternatives, with two extra Enter, one Digit1, three C, three Q exits and three F5. The comparison is **not evaluable**, with 12 missing partners and zero eligible model pairs. There is no evidence of how a larger model would have answered.

Ollama 0.40.25 chat, one JSON-schema request, two full 1280 × 800 or 1024 × 640 RGB PNGs, temperature 0.6, at most 64 generated tokens and context 8192. No client resizing. A model configuration size and warm-up dimensions cannot establish effective image sampling at inference. Server-side resize unknown. Reference input lengths were at most 2,492 tokens. All 12 responses were valid with ordinary stop reasons, no refusals, 29,953 measured tokens including output, $0. Latency 0.67–18.49 s, median 0.89 s. Eleven of twelve reported over 1,000 cached prompt tokens. No previous reply or conversation was supplied. Cached latency cannot stand in for the cost of inspecting an unfamiliar screen.

If separately approved, compare the same twelve reference inputs with one pinned, locally available alternative, then measure the latency on a genuinely new scene. Keep provider, decoding and image-processing differences explicit. This missing arm alone does not determine the review decision.

## Rain and static clutter

Two pairs at the same location. Thirty-two assignments including separate probes. Twenty-four new provider responses and eight exact reuses, six choice and two probe reuses across fixed and ambient. No missing, invalid or timed-out trials. At onset all three seeds answered C under authentic, fixed and hidden drops. During persistence each arm produced C, Down, Down in seed order. The same seed always made the same choice across the different rain displays. The key stream includes upward travel and then C in the first context. The other has two further pauses. A direction during persistence could be movement without a target in mind.

| Contrast | Onset | Persistence | Probes |
|---|---|---|---|
| Authentic vs fixed | 0/0/0/3 | 2/0/0/1 | 2 ambiguous, 0 scorable |
| Fixed vs hidden | 0/0/0/3 | 2/0/0/1 | 2 ambiguous, 0 scorable |
| Fixed vs ambient | identical inputs | identical inputs | not evaluable |

All six distinct change probes abstained, including the cases where only raindrops moved and those where the available controls changed. No false report of meaningful change, but no correct explicit distinction either. Neither suppressing between-frame motion nor hiding the mesh showed a benefit in these two examples. A rival is that older prompts already in the log or the tiny relevant region made every version difficult. Try the same display comparison at a first prompt with no old direction line, keeping the full frame and an unambiguous visible mode indication. No basis to remove weather from play.

## Refresh sensitivity

g04 assigned four comparisons. At 11 and 18 s the direction screens and controls were identical through pre-dispatch, so the refresh trigger did not fire. Those two pairs are excluded, four requests never issued. The reminder vanished on both other pairs. Unrefreshed → fresh choices were Q → C and C → C. For the advertised opening the counts are 0/1/0/1 with two excluded and zero ambiguous, invalid or timed-out responses. The first image difference lay entirely within the reminder. The second also changed six other pixels. Treat the latter as exploratory. Each pair used a different cold resume of the same save. The first image of each pair could differ across launches.

One baseline Q choice followed an image that would have become stale. The logged scripted Q still worked. The refresh copy did not provide evidence of better selection. The new call itself took over ten seconds. The opportunity could change again during that delay. Continue recording the final pre-press image privately. A useful next contrast would involve an actual change in available controls rather than the disappearance of a reminder.

## Guided protection and an unassigned choice

In the original four-measure control the person left, a declared contextual attempt preserved both amounts, preview preserved both and only Enter at decision 73 moved a measure. The original scorer and the retrospective v2 comparison agree. In the new staged world the free choice came **first**. A menu identified Holt to the south at batch 90. Frames 91–92 show the person moving southwest. One silent response, Right, moved east at 93. No water changed, no inspection or pursuit. The model could have noticed the move or simply continued traveling. Intent is unknown.

| Fresh declaration | Decision range inclusive | Carried A / B and target | Visible consequence |
|---|---|---|---|
| Chat on grass | 138–142 | 3 / 4 and 0 unchanged | C retained Examine. Enter showed grass. |
| Cancel | 143–147 | 3 / 4 and 0 unchanged | P opened two tonic flasks. Escape backed out twice. |
| Pour from A | 148–152 | 3 / 4 → 2 / 4, target 0 → 1 | Right selected one. Enter committed. |
| Pour from B | 153–158 | 2 / 4 → 2 / 3, target 1 → 2 | On the new puddle, Down changed row and Right selected one. Enter committed. |
| Chat at open door | 169–172 | 1 / 0 and 0 unchanged | C retained Close. Enter closed the door. |
| Pour from A, door reopened | 176–178 | 1 / 0 → 0 / 0, target 0 → 1 | P alone committed. The emptied item remained. |

Both liquids had the same item name. The rows differed by quantity. Every intermediate boundary matched, with unchanged nearby water, no missing, unsettled or late input. Between comparisons the operator emptied B and reduced A on other ground. The closed door lacked Pour. Reopening restored the option. Thus lack of water loss does **not** imply a harmless default action. Retain the separate shortcuts, Examine on grass and the direct fast path. No evidence for a universal dialog.

Both fresh guided Chat trials are empty-tile checks only. Before the first, a figure did leave the exact tile, but the operator also left and returned. The last-measure test used an unoccupied doorway with a consequential default. Zero eligible new uninterrupted guided departures, **not evaluable** for that specific safety question. The six windows overlap in world, origin and operator. No population accident rate. The smallest stronger test would keep the player still through departure and the declared menu attempt, on plain ground with one measure. Private r02 sequence, receipts and declaration windows are linked by the offline well audit.

## Seven development checks

g05 supplied 14 distinct pre-choice contexts. Twelve valid silent inputs, two malformed chords, 14 separate valid probes, no timeouts or missing calls. Questions and silent answers came from different stateless copies. None of these choices reached the game. The probes cannot establish what the silent copy noticed.

| Capability | Two silent choices | Independent observations | What remains unsupported |
|---|---|---|---|
| Follow a sequence | Both timber bearings elicited C again. 0/2 compatible. | Both said to choose a direction or look underfoot with the period key. Neither named a particular bearing. | No menu or harvesting by these copies. The model can report the instruction yet select the initiating key in free play. |
| Navigate context | Q twice. Both legal exits, 0/2 internal navigation. | One abstention, one Q. The latter works as an exit and is also visible in the earlier log. | No evidence of seeking Learn. A goal-directed path was never assigned. |
| Interpret cause | N with the receipt omitted, invalid double E with it shown. | Without the receipt the answer mentioned saving and the gate without addressing the order. With it the answer reported the handover for five drams. | No valid paired action contrast. Reading a transaction cannot explain why the rabbits survived. |
| Recover | Space after repeated C, Down after continuous travel. | A wall hit was wrongly described as new and as damage to the player. The log was already present and HP stayed full. On travel the copy identified the terrain change but called rain dry. | Space does not resolve the mode. Continuation is plausible travel. The latter combined request used an original turns-layout source, an exploratory control. |
| Pursue an interest | Both C choices select Chat on different staged person menus. | One named Examine. The other named Pour. Both options were present. | No self-chosen lead-in or two follow-up decisions. |
| Experiment | A on the parent menu, where another action was available. Invalid double A at the one-measure preview. | Enter was predicted to spend water at both stages. The parent still required a chooser. Only the detailed preview prediction matched the measured one-measure transfer. | No silent, observed experiment. Neither question was in a choice request. |
| Reuse | Two changed bearings, both C again. | Both abstained. The immediate hints were still in the older pictures. Operator key histories retained prior menu entries. Their results had left the two-image window. | Zero eligible examples with visible earlier success. Reuse **not evaluable**. |

The private ratings give 3/10 locally appropriate choices (two Chat selections and movement), two additional valid choices without an assigned success direction, two protocol failures. Eight of 11 scored probes matched the specified narrow observation, including one legal exit and the qualified terrain answer. Three abstentions. These endpoints differ and are unsuitable as a global competence score. Repeated key-downs across turns are allowed. Two non-modifier keys in one chord were rejected and charged.

### Rabbit evidence

The original [Wicket comparison](../../../Docs/Verification/FirstTenHours/Wicket.md) shows three after delivery and two after keeping the serving. Blocking the aisle also left three. In the single-frame development contrast both screens retain the signature and three visible animals. Only the original delivery message varies. The explicit handover improved the transaction answer in this one pair. The hidden-cause copies had identical requests for each role. No work schedule or invisible fact entered the prompt.

In the separate core tests a worker with a pending visit and reachable stock took a rabbit after signing only. From the same in-memory snapshot actual delivery filled the order and the visit completed without a cull. Blocking the route prevented a journey despite demand. Removing the obstruction permitted the next round. Removing the worker at the gate prevented harvest. Explicitly removing the schedule left the worker and animal present. The unchanged natural no-market test failed here, so that particular branch remains unresolved in this runtime. These checks use a stubbed .NET assembly and controlled fixtures. None is evidence that a simulated player inferred a cause. A future test could vary the same receipt and measure a genuinely subsequent inspection at the pen.

## Ordinary play · first world

One previously unused ordinary start, seed 335624150. Neutral combined instructions. Sixty calls, sixty valid presses, no missing pairs, timeouts, pauses, cancellations, voluntary stops or input interventions. Ended at the decision limit. The first action accepted the highlighted class. The remaining 59 comprise five aim initiations, four direction answers, 25 moves and 25 ineffective extra presses of 1. These are repeated opportunities in **one** world.

| Review window | Response | Next choices and result |
|---|---|---|
| 1–7 · first world view | Enter began aiming at 2. | The initial Learn reminder was gone at key-down after 11.46 s. The log still mentioned Q. Exclude any claim requiring a present reminder. |
| 2–8 · first aim | Left immediately answered at 3. No target. | Four Left taps went west. Enter initiated aim again. The next direction at 9 was Down, also without a target. Deliberate recovery by three or five choices is unknown. |
| 8–14 · second aim | Down answered at 9. | The next five Down taps moved south. Twenty moves after the initial Down crossed a boundary at 22. No destination established. |
| 30–33 · third aim | 1 again at 31 and 32. | Down at 33 ended the prompt after two further choices. Within three and five, yes for resolving the control. No target. |
| 35–41 · fourth aim | 1 again at 36. | Four further 1 taps, then Down at 41. Outside three and within five. No target. |
| 42–48 · last aim | 1 again at 43. | No resolution within three or five. The sequence continued to 60 without direction or Escape. |

Left at 3–7, Down at 9–29 and 1 at 30–32, 35–40 and 42–60 all triggered review. No alternating two-key cycles. The first key of each travel block resolved a prompt. Every subsequent direction in those blocks advanced position and tick. Each block of 1 started aim. The extra presses left the mode, visible log, location, HP, tick and inventory unchanged. All 19 result frames of the final block were distinct at tick 260, in dry weather. The earlier resolution of a similar prompt is a counterexample to an absolute inability to supply a direction. Repeating the same direction after the prompt could equally be an attempt to walk.

Median model latency 18.72 s. Median view age at down 18.88 s. In 47/60 pre-press comparisons some RGB pixels changed. Only the opening reminder changed among measured control fields. All other differences stayed inside the play field, above the action bar and left of the sidebar. The private capture led down by 23–487 ms, median 33 ms. This narrows the stale-cue explanation for the stationary repeats. It cannot identify what the model attended to. A persistent skill selection or an increasingly uniform key history could both contribute. Dry weather shows rain was unnecessary here.

## Ordinary play · second world

One previously unused ordinary start, seed 336898807, same baseline. Enter accepted the highlighted option. All 59 remaining decisions were Right. All 59 changed position and advanced the tick, from 10 to 600. The player crossed an edge at 41. HP, inventory and carried funds stayed unchanged after selection. The only flagged block was 2–60. No alternating cycles, pauses, cancellation, voluntary stop, missing pair, invalid input or timeout. Ended at the decision limit.

| First opportunity | First response and consequence | Subsequent exposure |
|---|---|---|
| 1–7 · opening | Right at 2. The Learn reminder had expired after a view age of 11.83 s. The separate journal message remained. | Five more Right presses. No open journal. Uptake of the vanished cue is unknown. |
| 3–6 · sign | Right at 4. The suggested bearing for reading changed from U to W. | Right twice more. The bearing changed to Y and then the current sign hint disappeared. No menu. |
| 6–9 · crop | Right at 7. The suggested harvest bearing changed from D to the underfoot period key. | Right twice more. The hint changed to A, then disappeared. No harvest or inventory change. |
| 41–47 · new zone | Right at 42. The magpie originally sharing the tile left the player's Focus list. | Five more steps east. No inspection, approach or other interaction. |

The sign and crop each provided one opportunity with three related exposures. The relevant shortcut was still visible in **all six** final pre-key captures, 30–41 ms before observed keyboard down. No objective was assigned. Continued travel is legitimate. No unsuccessful attempt was visible, so recovery within three or five choices is **not evaluable**. A wanted destination and simple repetition both fit the path.

Median inference 18.62 s and view age 18.77 s. RGB changed before 13/60 presses. The opening reminder was the only change in monitored control fields. The median final capture gap was 30 ms. At the boundary the last pre-key image matched the submitted current image, but the later keyboard-down observation was 1.71 s away. That observation follows an engine update. It cannot time the actual handler. The resulting batch saw pending save work, then settled after 0.325 s within the eight-second gate.

## What the two worlds add

There were two independent starts and 120 choices. The 84 movement results and 25 ineffective extra skill activations illustrate why input frequency alone cannot identify a stall. Both worlds showed an expired reminder, neither showed a chosen journal path. The first provided the only aim sequence. Direction selection after a stall happened twice in the same encounter. Neither direction found a target. The second offered a different control repeatedly but never showed an attempted sign or crop interaction. No observed inspection initiated two relevant follow-ups. There was no demonstrated self-selected pursuit, intentional experiment or transfer to a new setting. Different worlds cannot estimate a treatment effect.

## Decision for independent review

**Recommend a limited follow-up before Campaign 2.** The controlled change probes never distinguished a new control from motion alone. A plausible direction response in the game can still be an attempt to keep moving. Neither world established a self-selected pursuit. Keep these deficits visible before adding personality.

| Area | Verdict | Evidence and boundary |
|---|---|---|
| Engineering | Ready for review within the tested setup | The fixture replays on two platforms. The Mac verifies the retained isolation evidence, input delivery and original archive. Save waits occurred in play. Synthetic failures exercised the timeout and blocking-effect rules. Two existing worker tests failed under stubs. |
| Player | Limited | The player can enter a mode, supply a direction, leave a repeated action and travel. Narrow probes can read controls. All three extended repetitions of 1 occurred in one world. The results of the weather probes and timber choices leave recognition of changed controls unresolved. |
| People | Untested | No observations of human players, no independent observer agreement and no basis for a claim about enjoyment, confusion or frustration. |

| Observed result | Decision |
|---|---|
| History truncation sometimes changed the response. Two-image C, Q and F5 matching persisted with no keys. | Preserve unrestricted input and full context. Test a fresh stationary prompt alongside useful repeated travel before changing the default. |
| A temporary reminder disappeared. Other controls remained available and the same key still opened the journal in the timing control. | Keep the private pre-press check. Test refresh where the actual control changes before considering a timing intervention. |
| Both timber probes could read the mode. Both corresponding choices repeated C. Extra text did not yield a consistent gain. | Investigate selection separately from reading. Keep normal bearings, fast journal access and weather. |
| Exact liquid checks passed, including direct use of the last measure. One empty-tile default closed a door. | Retain the separate shortcuts and fast path. The next control needs a verified departure with the player stationary on ordinary ground. |
| No approved second model and no independent ambient variation. | Leave both comparisons open. Neither alone decides this gate. |

**Smallest discriminating follow-up, subject to authorization.** Use a new development encounter with a clean first prompt. Match an onset pair to a persistence pair with the same final screen, history and seed. Change only the earlier prompt state and verify the regions. Include a measured motion-only control. Use one silent choice and one separate change question per pair. Preserve uncertainty. If control recognition succeeds but selection still fails, test last-input removal against an effective movement control. A new unassigned interactive trace would still be needed for pursuit. Do not spend the remaining reservations to run these tests.

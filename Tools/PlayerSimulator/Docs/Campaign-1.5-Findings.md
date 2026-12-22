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

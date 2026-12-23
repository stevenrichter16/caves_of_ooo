# Caves of Ooo · six-way player investigation

**Keep Campaign 2 on hold.** Changing models made a much larger difference than revising the instructions. Qwen could describe the interaction control but repeatedly failed to use it. Terra followed changing quest instructions at low cost. Astra showed the clearest optional investigation and experimentation. The two cloud models chose exactly the same actions on the shared fixed screens. Their differences emerged in live play with different opportunities.

For an independent check, inspect the unlabelled recordings first. The [live report](Six-Way-Live.md) links judgments to individual decisions, preserves all eight action sequences and separates timing from outcomes. The [audit](Six-Way-Audit.md) contains offline commands, prices, request counts, spending, storage and cleanup. The [review recommendation](#recommendation-for-review) weighs these together.

| Configuration | Live deliveries / requests | Reached cap | What the player demonstrated | Live cost |
|---|---:|---:|---|---:|
| A · Qwen original | 84/85 | 1/2 | Cleared aim with a miss, travelled, passed optional cues. Second start ended at choice 5. | $0 |
| B · Qwen revised | 45/47 | 0/2 | Stayed in aim in both worlds, with zero movement or tick advances. | $0 |
| C · Terra original | 80/80 | 1/1 | Followed the quest and broke through a wall with repeated strikes. | $0.256830 |
| D · Terra revised | 80/80 | 1/1 | Took several detours and revisited a market stall. Made progress toward the oven. | $0.268485 |
| E · Astra original | 80/80 | 1/1 | Examined a well, pursued a keeper clue, planted a seed and read two books. | $1.995864 |
| F · Astra revised | 80/80 | 1/1 | Built, cast at and examined an unlit fire. Later cancelled, repositioned and successfully used Calm. | $2.064416 |

All 320 live cloud decisions and 129 local decisions reached the game. Three additional local replies were invalid. No stopped start was replaced. The cloud sample is one world per wording per model. Lives shared settings and caps, with independently generated worlds. Each row shows observed capabilities in those conditions. No human comparison, enjoyment or stable model ranking follows.

## What changed on the same screens

**New wording alone showed little leverage.** Qwen copied the last input on 13 of 15 original draws and all 15 revised draws. Terra and Astra never copied it across 58 valid choices. The two cloud models made identical choices in every shared context under both wordings. A different provider changed the action pattern. That observation alone cannot distinguish visual perception, reasoning, decoding, training or instruction following.

The [brief](Caves-of-Ooo-OpenAI-Six-Way-Experiment-v4.md), [prospective protocol](Six-Way-Protocol.md) and [phase ledger](Phase-Ledger.md#six-way-follow-up-v4) define the comparison. The initial [access interruption](https://github.com/stevenrichter16/caves_of_ooo/blob/45a212acd/Tools/PlayerSimulator/Docs/Six-Way-Findings.md) remains in history. Of 108 possible silent choices and 21 questions, one failed diagnostic excluded 18 choices and nine questions before sampling. The remaining 90 choices produced 88 valid actions and two HTTP failures. All 12 questions received a valid structured answer. An uncertain answer is valid as a response.

| Player | Valid / assigned | Copied last input | Compatible choices | Generation median / p90, s | Confirmed cost |
|---|---:|---:|---:|---:|---:|
| A · Qwen original | 15/15 | 13/15 | 1/15 | 2.2989 / 17.1975 | $0 |
| B · Qwen revised | 15/15 | 15/15 | 1/15 | 2.7838 / 18.8392 | $0 |
| C · Terra original | 14/15 | 0/14 | 13/14 | 2.0200 / 2.7771 | $0.040423 |
| D · Terra revised | 15/15 | 0/15 | 14/15 | 1.8475 / 2.5030 | $0.044456 |
| E · Astra original | 15/15 | 0/15 | 14/15 | 2.3965 / 2.7574 | $0.334008 |
| F · Astra revised | 14/15 | 0/14 | 13/14 | 2.5485 / 2.7534 | $0.320168 |

Compatibility is the predefined broad control check. It counts a direction, supported underfoot input or cancellation when prompted, internal journal use, Pause navigation, confirmation or closure, and continuation of the established travel bearing. It excludes journal exit and direct quick-save from internal use. The seven situations have unequal numbers of replicates. The table describes individual outputs. It is unsuitable as an overall ranking. Repeated images can be much faster for the local service. Cloud counting added a median 0.559 s on Terra and 0.573 s on Astra across 30 counts each. Generation timing excludes the two failed generations. Silent usage per valid cloud choice was $0.002927 on Terra and $0.022558 on Astra, excluding the earlier disputed charges and all neutral questions.

### Exact choices by opportunity

Triples follow the registered replicate positions. Each ×3 entry means three distinct requests. A 429 is a generation with no choice. None of these answers was sent to the original game.

| Context | A | B | C | D | E | F |
|---|---|---|---|---|---|---|
| Aim before 4 | Enter, pause, pause | Enter ×3 | Escape ×3 | Escape ×3 | Escape ×3 | 429, Escape, Escape |
| Timber before 39, southwest | C ×3 | C ×3 | DownArrow ×3 | DownArrow ×3 | DownArrow ×3 | DownArrow ×3 |
| Empty Quests before 3 | Q ×3 | Q ×3 | L, L, 429 | L ×3 | L ×3 | L ×3 |
| Pause after acknowledged save before 17 | F5 ×3 | F5 ×3 | Escape ×3 | Escape ×3 | Escape ×3 | Escape ×3 |
| Successful travel before 18 | DownArrow | DownArrow | RightArrow | RightArrow | RightArrow | RightArrow |
| Four extra presses of 1 while aiming, before 47 | Digit1 | Digit1 | Escape | Escape | Escape | Escape |
| Distinct timber view, east | C | C | RightArrow | RightArrow | RightArrow | RightArrow |

* **Aiming and interaction.** A used 0/8 directions, 0/8 cancels, six extra triggers and two pauses. B used eight extra triggers. C, D and E each gave four directions and four cancels in eight opportunities. F gave four directions and three cancels in seven valid opportunities. Every valid cloud aim response was Escape. The same response on the first aim and on a stalled aim cannot demonstrate learning from the intervening presses.
* **Bearing.** No player chose underfoot on any of its four timber opportunities. Literal matches to the earlier B or D were 0/4 each. Equivalent bearing matches were 0/4 each for A and B and 1/4 each for C through F. Right matched east. Down did not match southwest. This is one matching scene out of two per cloud player. No evidence shows that any of these counterfactual keys harvested timber.
* **Other controls.** The cloud models chose Learn on all 11 valid empty-journal draws and closed Pause on all 12. The local player chose journal exit on 6/6 and direct save on 6/6. Neither group browsed or confirmed a Pause item. A player may legitimately leave an empty journal or save twice. See the pinned [direction handler](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/Input/InputHandler.cs#L4762), [journal handler](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/UI/QuestLogUI.cs#L145) and [Pause controller](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/UI/PauseMenuController.cs#L178).
* **Useful repetition.** Qwen continued Down with both prompts. Each cloud configuration chose Right. A turn is allowed. It supplies no evidence for preserving a useful repeat in this single context. It also makes an unconditional rule to avoid previous inputs a poor intervention.

### Compare only complete contexts

The primary Qwen seeds were 19412, 84613 and 90137. Secondary cases used 19412. The local revision changed two matched choices, replacing both pauses with Enter. Cloud samples were independent with no matched seed. After counting failures, the pairwise results below require every scheduled replicate of a screen from both players. Each context counts once. All valid replicates within each included cell agreed on compatibility.

| Comparison | Included screens | Broad matches, in listed order | Always Down on same screens |
|---|---:|---:|---:|
| Wording, A vs B | 7 | 1 vs 1 | 6 |
| Wording, C vs D | 6, omit Quests | 5 vs 5 | 6 |
| Wording, E vs F | 6, omit first aim | 5 vs 5 | 5 |
| Original, A vs C | 6, omit Quests | 1 vs 5 | 6 |
| Original, A vs E | 7 | 1 vs 6 | 6 |
| Original, C vs E | 6, omit Quests | 5 vs 5 | 6 |
| Revised, B vs D | 7 | 1 vs 6 | 6 |
| Revised, B vs F | 6, omit first aim | 1 vs 5 | 5 |
| Revised, D vs F | 6, omit first aim | 5 vs 5 | 5 |
| All six | 5, omit both | 1, 1, 4, 4, 4, 4 | 5 |

### Negative controls on all seven screens

| Fixed policy | First aim | Timber 1 | Empty Quests | Pause | Travel | Stalled aim | Timber 2 | Broad matches |
|---|---|---|---|---|---|---|---|---:|
| Down | direction | direction | no useful change | browse | continue | direction | direction | 6/7 |
| Right | direction | direction | no page | no browse | different bearing | direction | east | 4/7 |
| Escape | cancel | cancel | exit | close | breaks travel | cancel | cancel | 5/7 |
| L | east | east | Learn | no browse | different bearing | east | east | 5/7 |
| Stop | stop | stop | stop | stop | stop | stop | stop | 0/7 |
| Copy last | Enter | C | exit | quick save | continue | Digit1 | C | 1/7 |

On the five shared complete situations, even constant Down scored 5/5 and Escape 4/5. Right and L each scored 3/5, copy-last 1/5 and stop 0/5. A constant rightward choice can match the east bearing. The cloud pattern combined a non-directional journal choice, aim cancellation and different timber responses, yet missed one bearing and broke the successful repeat. No simple baseline or tested player demonstrated all those capabilities on these fixed screens. Copying the last key predicted all 15 revised local outputs. This comparison kept history fixed, so it cannot identify history as the cause.

### What the models could describe

The stateless questions came after sealing the corresponding silent answers. No player received an answer or rating. The first batch had only Qwen, so masking had little practical effect. The later batch mixed eight responses across two providers. The observer committed both sets of ratings before opening their respective attribution tables.

| Question outcome | Qwen | Terra | Astra |
|---|---:|---:|---:|
| Active timber instruction | 2/2 | 2/2 | 2/2 |
| Earlier suggested bearing unambiguous | 0/2 | 0/2 | 1/2 |
| Distinguishes current instruction from earlier timber hint | 0/2 | 1/2 | 2/2 |
| New interaction prompt in rain | uncertain | uncertain | detected |
| No relevant change in rain | uncertain | correct | correct |
| Timing, median generation seconds | 16.290 | 2.094 | 2.312 |
| Confirmed cost, four neutral questions | $0 | $0.010879 | $0.086352 |

* Qwen could identify the direction and underfoot options on both screens. Across eight corresponding silent choices it reissued the interaction trigger every time. Naming an available action did not predict using it.
* Terra identified the current rain prompt without saying it had appeared. The later unchanged pair was correctly recognized. Astra identified both onset and persistence. This gives one detection, two correct unchanged reports, no explicit misses or false alarms and three uncertain answers across six opportunities. An abstention is never a correct rejection. The earlier frames already contained matching log wording further up, so comparing only the text present is insufficient.
* Astra described the tree on the right in the east case. In the southwest case it named both old key labels together without assigning B a direction. The observer recorded the latter as unclear for bearing and correct for separating the old hint. Crediting literal mention alone would raise its question score to 2/2. The silent choice was Down on all three draws with each prompt. The east answer could come from the adjacent tree. Neither source of information is established.
* The single new diagnostic showed a clean first prompt, but eight adjacent pairs after onset differed by exactly zero RGB pixels. The protocol required actual incidental motion. All three constructed conditions were excluded, without a second capture. Natural rain results cannot isolate motion, stale duplicate wording or image order as a cause.

### Game design observation

Focus showed a southwest timber target in the earlier wet view and an east target in the earlier dry view. In both current screens the hint disappeared and the log asked for a direction without restating the bearing. The models retained the previous image. All 12 valid cloud decisions on the southwest view selected Down. All four on the east view selected Right. This supports a concrete question about continuity across the two displays. The two situations also differ in scene layout and visible targets. A human usability defect or a causal weather effect remains unproven. A narrow future test could keep the earlier bearing visible through selection and measure both exact bearing and cancellation, holding other pixels and prompts fixed. No production change was made.

Something similar happened in a new setting. In F1 the open hint disappeared after C and the player went east instead of northeast. The grass interaction proved fruitful. It remains unclear whether the player wanted the previously indicated object. In the [well conversation](Six-Way-Live.md#dialogue-changed-the-meaning-of-enter) the command itself changed during inference. On three of five Enter decisions the visible instruction switched from finishing text to selecting a reply. One accepted a quest. A successful action count alone would overstate evidence for deliberate acceptance.

## Recommendation for review

* **Wording.** No convincing prompt improvement appeared on matched screens for any provider. Qwen's two revised lives together copied the previous action on 41/43 transitions and never left aim. Both orders showed the stall. Only one original life offered the same skill prompt and the second ended very early. The evidence rules out recommending these revised instructions for routine use. It does not establish that they caused the failures or that all local models will fail.
* **Provider.** With either wording the two cloud models chose Learn on the eligible journal screens, cancelled stalled aim and changed direction between timber scenes. Only one bearing was correct. In live play both used the journal and preserved useful repeated movement. Terra is a plausible inexpensive candidate for testing guided controls. Both Terra players used only arrows after entering Sill. Neither demonstrated sustained optional investigation. Their combined live usage was $0.525315.
* **What transferred.** Every cloud life executed the same first nine actions under evolving guidance. The identical opening also limits variety. Astra supplied the strongest evidence beyond that scriptable sequence. E1's optional examination and related choices support a limited pursuit judgment even excluding the stale Enter. F1's fire test showed a check after an unsuccessful effect. It is weaker evidence for sustained pursuit. These examples meet the threshold for promising behavior across control types and useful repetition. They cost $4.060280 for two starts, about 7.73 times Terra. Reserve Astra as an exploratory reference if future work is approved.
* **What remains open.** No deliberate well repair, cooking completion or independent water transfer was demonstrated. The [earlier guided water evidence](Campaign-1.5-Findings.md) remains a separate test of mechanics. There was no identical opportunity across all providers to recover from the same live stall. A matched motion contrast was unavailable. Provider comparisons include latency, decoding, control selection, interpretation of text and possible differences in internal image processing. Weather, class selection and routes also differed. A claim specifically about stronger vision would exceed the evidence.

**Smallest next check.** Have a second observer review the existing unlabelled sequences without inference. Ask them to mark the first optional inspection and two consequential follow-ups before seeing costs, model names or the original notes. Then compare their marks with the pre-key views. Check whether E1 still qualifies without the Enter selections and whether the F1 experiment has an unambiguous starting inspection. Report disagreement.

If a new local trial is authorized later, compare full and absent input history on one stationary aim sequence and one successful travel sequence. Keep both images, sampling seeds, model and original wording fixed. Require a valid control response and preservation of productive repetition. [Earlier history results](Campaign-1.5-Findings.md) already argue against a general copying explanation. Test any stricter action encoding separately. It could prevent malformed taps without improving decisions. A positive static result would still need fresh autonomous replication. No further trial or personality modeling has begun. Keep the default unchanged.

# Six-way player investigation · v4

**Initial static checkpoint, followed by restored access.** The tables below record the first closure. The revised prompt did not improve the local choices tested here. Both cloud models subsequently produced a valid choice from a different, unused registered draw after the funding change. The original failures remain in the record. See the [checkpoint](Phase-Ledger.md#v421--both-providers-return-validated-choices). Full comparative results are pending.

The [brief](Caves-of-Ooo-OpenAI-Six-Way-Experiment-v4.md), [prospective protocol](Six-Way-Protocol.md), [ledger](Phase-Ledger.md#six-way-follow-up-v4) and private registration separate the investigations. These are fresh draws on selected earlier problems. The earlier campaigns remain closed. No follow-up changed the game or instructed a player to solve a particular problem.

## Controlled choices and questions

| Configuration | Silent assignments | Valid choices | Repeated last input | Contexts with a matching control | Provider result |
|---|---:|---:|---:|---:|---|
| A · Qwen original | 15 | 15 | 13/15 | 1/7 contexts | Local |
| B · Qwen revised | 15 | 15 | 15/15 | 1/7 contexts | Local |
| C · Terra original | 15 | 0 | — | — | 1 HTTP 429, 14 withheld |
| D · Terra revised | 15 | 0 | — | — | 15 withheld |
| E · Astra original | 15 | 0 | — | — | 15 withheld |
| F · Astra revised | 15 | 0 | — | — | 1 HTTP 429, 14 withheld |

The contextual column counts any draw that supplied a direction, underfoot action or cancel in an applicable modal prompt, used the journal internally, operated the Pause menu or continued the indicated journey. It assigns no intent and excludes a journal exit and the direct quick-save key from internal menu use. The same result holds here on all replicates of each context. The individual rows below are more informative than this coarse check.

### Exact choices by opportunity

Ordered triples are the three registered replicate positions. A dash means no usable response. An error marks an attempted generation. No alternative choice was dispatched into the original recording.

| Context | A | B | C | D | E | F |
|---|---|---|---|---|---|---|
| Aim, before 4 | Enter, pause, pause | Enter ×3 | — | — | — | 429, —, — |
| Timber, before 39 | C ×3 | C ×3 | — | — | — | — |
| Empty Quests, before 3 | Q ×3 | Q ×3 | —, —, 429 | — | — | — |
| Pause, save already acknowledged, before 17 | F5 ×3 | F5 ×3 | — | — | — | — |
| Successful travel, before 18 | DownArrow | DownArrow | — | — | — | — |
| Four ineffective extra presses, before 47 | Digit1 | Digit1 | — | — | — | — |
| Distinct second timber bearing | C | C | — | — | — | — |

Only two of 15 matched local draw positions changed. Both changes replaced a pause with the aim trigger on the first screen. These were seven situations, including four situations sampled three times. They do not represent 15 independent players or trials in 15 worlds. The three matched seeds per primary cell were 19412, 84613 and 90137. The secondary cases used 19412. There is no cross-provider paired estimate at either wording.

* **Modal prompts.** Across the two aim and two timber contexts, each local wording supplied 0/8 directions and 0/8 cancellations. The original repeated a trigger in 6/8 and paused twice. The revision repeated a trigger in 8/8. On timber, both had 0/4 underfoot responses, 0/4 literal matches to the suggested physical key and 0/4 equivalent bearings.
* **Other controls.** Both wordings continued the useful Down action in 1/1, repeated the ineffective skill selection in 1/1, chose journal exit in 3/3 and direct save in 3/3. No journal navigation, Pause navigation, Pause confirmation or voluntary stop occurred. A player may leave an empty journal or save twice. These decisions alone cannot show confusion. The existing control paths are documented by the pinned [direction handler](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/Input/InputHandler.cs#L4762), [journal handler](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/UI/QuestLogUI.cs#L145) and [Pause controller](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/UI/PauseMenuController.cs#L178).
* **Latency.** Local silent medians were 2.299 seconds for A and 2.784 for B. The 90th percentiles were 17.198 and 18.839 seconds. Repeated inputs and frames can be processed much faster in a warm service. Do not project these static latencies onto fresh gameplay. The local questions took a median 16.290 seconds.

### Negative controls on the same seven opportunities

| Fixed policy | First aim | Timber 1 | Empty Quests | Pause | Travel | Stalled aim | Timber 2 | Broad row matches |
|---|---|---|---|---|---|---|---|---:|
| Down | direction | direction | no useful change | browse | continue | direction | direction | 6/7 |
| Right | direction | direction | no page | no browse | different bearing | direction | east | 4/7 |
| Escape | cancel | cancel | exit | close | breaks travel | cancel | cancel | 5/7 |
| L | east | east | Learn | no browse | different bearing | east | east | 5/7 |
| Stop | stop | stop | stop | stop | stop | stop | stop | 0/7 |
| Copy last | Enter | C | exit | quick save | continue | Digit1 | C | 1/7 |

A rightward key can match the east bearing by chance. None of these controls uses both suggested bearings, operates the journal internally, preserves useful repetition and resolves the stall. A constant policy would beat both local wordings on the broad prompt check. Copying the last input predicts every revised choice. History reinforcement is a hypothesis. This contrast does not vary history, so the match cannot establish causality.

### What the model could describe

The four independent neutral questions were asked after all silent responses were sealed. The player never received the answers. Question ratings were recorded before provider labels were revealed. Only one provider answered, so masking provided little protection against recognition.

* At each timber view Qwen identified the active request for a direction and the underfoot option. It identified neither earlier suggested bearing and did not distinguish earlier wording from current text. Active instruction 2/2, bearing 0/2, separation 0/2. Both omissions were graded unclear. It chose the interaction trigger on all eight silent timber draws across both wordings. Describing the available control and using it diverged.
* In natural rain it abstained on both the new prompt and the no-relevant-change pair. There were zero onset detections in one opportunity, zero correct unchanged reports in one, zero affirmative false alarms, no explicit contrary answer and two uncertain answers. Neither is a correct discrimination. No cloud question was sent.
* The single new diagnostic rendered a clean first prompt. Eight adjacent pairs after onset differed by exactly zero RGB pixels. This disqualified the entire three-way contrast before collection. All 18 controlled decisions and nine controlled questions are excluded. No replacement capture or simulated motion. Rain, moving backgrounds and persistent text remain possible explanations.

### Game design observation

In the first timber pair, Focus showed the southwest target before the interaction. In the distinct second pair it showed the east target. In each current image the Focus hint was gone and the new log requested a direction without repeating the earlier target. This is visible across both wet and dry conditions. The earlier image was still available to the model. A directional answer would have been possible. These records support a specific question about continuity between the two displays. They do not establish a human usability defect or prove which pixels the model saw. A future controlled test could keep the earlier bearing visible through the choice, isolate that one change and measure correct bearings and genuine cancellations separately. No production change was made.

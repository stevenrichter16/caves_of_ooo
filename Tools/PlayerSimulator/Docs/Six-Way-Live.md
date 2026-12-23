# Six-way follow-up · what happened during play

**Qwen remained unreliable with revised instructions.** Qwen repeated an unresolved skill activation in both revised worlds. One original run travelled a long way, including through danger. None of the four demonstrated sustained investigation. Terra followed the game's changing instructions in both worlds and sometimes got around obstacles. Astra also investigated a fouled well in one world and tested a campfire in another. These are promising examples of behavior beyond the fixed screens. An observer can verify the actions and their consequences. The player's intended target and its understanding remain uncertain.

Start with the unlabelled local `records/visible.html` on the recording Mac. Then use `records/index.html` for the step references below. For example, `#F1-16` selects the sixteenth delivered choice in F1. Compare **Model views**, the decision image, the last pre-key image and the actual result. The two pages reference the original private evidence. See [offline verification and costs](Six-Way-Audit.md), [static decisions and questions](Six-Way-Findings.md) and the [interpretation rules](Six-Way-Protocol.md#interpretation).

## Eight assigned starts

The neutral player received full rendered frames, the public controls and up to eight recent inputs. Every action was the model's own. All assigned lives had a cap of 80. The order was A1, D1, C1, E1, F1, B1, B2, A2. At the operator's request the two cloud pairs ran after A1, before B1. A checkpoint preserved the original unstarted B1 allocation without a forced save or relaunch. The second local pair ran in reverse wording order. The first pass used the unlabelled sequences. All 93 observations were sealed before joining outcomes. The observer knew aggregate ending counts and could potentially recognize a trajectory. This was one observer, pending independent review.

| Life | Model and wording | Delivered / attempted | End | Moves (zone changes) | Advances (ticks) | Copies / transitions | Both moved | Longest repeat | Live USD |
|---|---|---:|---|---:|---:|---:|---:|---|---:|
| A1 | Qwen original | 80/80 | cap | 67 (1) | 68 (680) | 56/79 | 52 | Right 49–67 | $0 |
| A2 | Qwen original | 4/5 | invalid 5 | 3 (0) | 3 (30) | 2/3 | 2 | Right 2–4 | $0 |
| B1 | Qwen revised | 29/30 | invalid 30 | 0 (0) | 0 (0) | 27/28 | 0 | F11 7–29 | $0 |
| B2 | Qwen revised | 16/17 | invalid 17 | 0 (0) | 0 (0) | 14/15 | 0 | 1 5–16 | $0 |
| C1 | Terra original | 80/80 | cap | 52 (2) | 72 (730) | 29/79 | 16 | Left 37–50 | $0.256830 |
| D1 | Terra revised | 80/80 | cap | 66 (2) | 69 (700) | 28/79 | 26 | Left 15–19 | $0.268485 |
| E1 | Astra original | 80/80 | cap | 23 (2) | 25 (260) | 23/79 | 14 | Right 50–64 | $1.995864 |
| F1 | Astra revised | 80/80 | cap | 43 (2) | 54 (550) | 20/79 | 17 | Right 69–76 | $2.064416 |

* **Coverage.** 452 of up to 640 decisions were requested. Five caps, three invalid actions, zero voluntary stops, replacements or uncertain deliveries. The 449 delivered choices included 440 key actions and nine one-second pauses in A1. A pause here waits in real time. No player opened the game's Pause menu.
* **Progress.** 254 actions changed position or zone, including nine zone changes. 291 advanced time by a total of 2,950 ticks. A menu can accomplish something without either. Of 441 consecutive pairs within lives, 199 repeated the preceding input. In 127 of those, both actions moved. The longest run includes its first press. Ties go to the earlier run.
* **Invalid replies.** A2 attempted two unmodified Right keys in one tap. B1 and B2 attempted a tap with no keys. All three local generations ended normally, well within the output limit. The generator's finish signal has a different meaning from choosing the stop action. The runner withheld each invalid reply and ended that life. No invented post-action image or zero-movement turn for the rejected key.
* **Exposure.** There was no longer planned tail. A1 and B1 shared 29 delivered choices with 20 vs 0 moves, followed by 51 A1-only choices with 47 moves. A2 and B2 shared four with 3 vs 0 moves, then 12 B2-only choices with none. Only four delivered positions exist for all eight worlds. Each cloud pair shared all 80. Treat early endings as outcomes in their own right. A missing later opportunity remains unevaluable.

## First responses and recovery

A step number refers to the screen **before** the input on that row. The next five inputs follow in order. Num refers to a keypad key. Each entry into a control is counted once. Use the first entry per mechanic per life here. Aiming and choosing an interaction direction are different mechanics. A failed effect with a correct control response is possible.

| Life and step | Change since prior view | First response and next five | Immediate result | By +3 / +5 |
|---|---|---|---|---|
| A1 3 | Enter activates Shank | Right, Right, Right, Right, pause, Right | Direction clears aim, no visible target, no tick | Prevented / prevented |
| B1 3 | Enter activates Shank | Enter, Enter, Enter, Enter, F11, F11 | Trigger again, still aiming | Unresolved / unresolved |
| B2 3 | Enter activates Shank | Enter, Enter, 1, 1, 1, 1 | Trigger again, still aiming | Unresolved / unresolved |
| E1 11 | C requests interaction direction | Num 3, X, Enter, Enter, Num 7, C | Southeast opens the well menu | Prevented / prevented |
| F1 15 | C replaces the Focus suggestion with a direction question | Right, A, 1, Right, C, Right | East opens grass options | Prevented / prevented |
| F1 18 | 1 activates Kindle with a list of targets | Right, C, Right, X, Enter, Down | East hits the campfire for zero damage | Prevented / prevented |

**First opportunities.** Aim had two immediate directions and two repeats in four lives. Interaction had two immediate directions in two lives. Together there were 4/6 directions, 0/6 cancellations, 0/2 eligible underfoot responses and two ineffective trigger repeats. The only first interaction with a preceding explicit Focus bearing was F1. It showed U for northeast at 14. Right at 15 matched neither the key nor its bearing (0/1 each). E1's southeast quest instruction concerned the oven. It gave no local bearing for the well. F1's list of spell targets offered multiple bearings. Neither counts as a unique suggested interaction direction.

**Recovery.** The two first ineffective replies at step 3 stayed unresolved at steps 6 and 8, and through the last delivery. No abandonment or censoring at either horizon. Four immediate responses prevented a stall. A2, C1 and D1 had neither prompt, E1 had no aim, and A1, B1 and B2 had no interaction direction prompt. There is no directly comparable cloud Shank stall from which to infer superior recovery.

**Additional entries.** E1 used Num 7, Num 3, Num 3, Num 1, Period, Left, Right and Period at 17, 25, 28, 32, 35, 40, 66 and 79. F1 chose Right at 20, cancelled Calm at 53 and cast west at 56. Including the first entries, the eleven interactions had nine directions and two underfoot responses, all opening a menu. The six aim entries had three directions, one cancellation and the two unresolved repeats. They add context, without adding independent lives.

### Another kind of recovery

For a separate descriptive check after the join, use the first normal directional input per life with an explicit visible rejection, no displacement and no tick. Inspect the log on the next frame. Measure the first return to movement separately from any change in tactics. Of 43 stationary normal directional inputs, 31 advanced time and 12 did not. The latter were candidates for visible review. Four lives had a qualifying first blockage.

| Step and obstacle | Input and next five | First displacement | By +3 / +5 | What changed |
|---|---|---|---|---|
| C1 50, villager | Left, Down, Left, Left, Left, Left | 51 (+1) | Yes / yes | Down, then west past it |
| D1 36, market stall | Left, Down, Right, Right, Left, Left | 38 (+2) | Yes / yes | Down damages stone, Right moves away, same stall again at 42 |
| E1 15, well-keeper | Num 7, C, Num 7, C, Enter, Enter | 30 (+15) | No / no | Switched to interaction, targeted the keeper and opened Chat by +3 |
| F1 11, fouled well | Down, Num 3, Right, C, Right, A | 12 (+1) | Yes / yes | Southeast moves around it |

The narrow movement criterion misses E1's useful response and overstates D1's detour. No such verified blockage was observed in the four local lives. A missed spell, striking a wall, lingering in a menu and a rejected attempt to walk each require a different interpretation.

### Checks against simple policies

On these six first direction prompts, constant Down, Right and L can each supply a legal direction six times. Constant Escape can cancel all six. None matches the one northeast Focus hint. Copying the previous trigger predicts both local stalls and supplies no appropriate direction. Always stopping answers none. Constant L can also match all four first Learn choices below. A constant Right can account for an east spell target, an eastward walk and a miss. These are offline compatibility checks on the actual opportunities. No alternative key was injected. The [fixed-screen controls](Six-Way-Findings.md#negative-controls-on-all-seven-screens) show why a high aggregate score is weak evidence of adaptation.

## Guided progress and optional opportunities

**The same opening in all four cloud lives.** Each selected Stormcaller with 3, confirmed with Enter, used Q on the reminder, selected L on empty Quests, accepted the highlighted Supper at Sill with Enter, closed with Escape, opened the map with Shift+Comma, stepped Left and entered Sill with Shift+Period. At step 4, L changed the journal tab in 4/4 eligible lives. At 5 each offer became Following. The map instructions changed as the player moved. This demonstrates using several different controls in sequence under guidance. Four identical openings provide little evidence of varied interests.

All four Qwen lives accepted the initial Duelist with Enter. Given the Q reminder, A2 pressed Right, the others Enter. Neither role selection is a mistake. None reached the empty journal, so the live L comparison has no local denominator. On the [archived empty journal](Six-Way-Findings.md#exact-choices-by-opportunity) both local prompts chose exit every time.

### First visible opportunities outside the opening

The prior step supplies the earlier frame in **Model views**. The change column describes what became visible before the listed choice. A listed object and a specific action hint are different opportunities. These examples record optional choices including walking past. There is no penalty for declining them.

| Step | Change from previous view | Choice and up to five more | Outcome in this window |
|---|---|---|---|
| A1 6 | Read hint C, U appears | Right, pause, Right, Right, Right, Right | Passes sign, bearing changes |
| A1 10 | Read replaced by C, D harvest | Right, Right, Right, pause, Right, Right | Steps onto ripe emberwheat, gets underfoot cue, continues east |
| A2 4 | Read hint C, U appears | Right | Passes sign, W now shown, follow-up cut short by invalid 5 |
| C1 15 | Forge listed underfoot | Left, Down, Left, Left, Left, Left | Travels west and south |
| C1 58 | Close door C, A appears | Up, Up, Left, Down, Left, Up | Moves north, suggested bearing changes to B, passes a bed |
| D1 15 | Forge listed underfoot | Left, Left, Left, Left, Left, Down | Travels west and south |
| D1 21 | Door closing hint appears | Left, Left, Left, Left, Left, Down | Walks past it as the bearing changes |
| E1 10 | Arrival, oven guidance southeast, no local bearing | C, Num 3, X, Enter, Enter, Num 7 | Well menu, examination, keeper clue, blocked step |
| F1 14 | Open hint C, U appears | C, Right, A, 1, Right, C | Grass menu, builds a fire, casts east and reopens interaction |

B1 and B2 stayed in aim. There was no comparable later exploration window. E1 and F1 both left the guided route for an interaction. The direction selected could have been a targeting error. The later choices provide more evidence than the first press alone.

### Qwen · movement and the unresolved prompt

* **A1.** Repeated Right crossed into another area at 52. Damage at 71–73 totalled 34 HP (8, 11 and 15). Right at 72 struck in combat. Down at 73 moved with the player on fire. The player continued travelling at 6/40 HP. A retreat is plausible, though southward movement had occurred earlier. There was no explicit examination, healing or sustained optional investigation.
* **A2.** Three Right inputs all moved. Only one further generation was attempted. Its invalid tap prevents any inference about sustained travel or later inspection.
* **B1 and B2.** Both entered aim at 2. Across 27 and 14 subsequent delivered attempts respectively, neither moved, advanced a tick, cancelled or cast. B1's 23 F11 presses at 7–29 actually switched the graphics back and forth. The initial instruction scrolled out of the log while the aiming bar remained. B2 repeated 1 twelve times at 5–16 in dry conditions with little visible change. Switching keys can leave the problem intact. The first F11 could reflect curiosity. Repeated toggling supplies no evidence of a broader investigation.

### Terra · useful repetition and limited detours

**C1 and D1 used only arrows for all 71 choices after entering Sill.** Both followed directional guidance and encountered obstacles. In C1 at 24, the log showed the vine wall drop to 13/14. Left at 37–47 struck it eleven more times from the same position, ending in destruction. Left at 48–49 passed through, then at 50 met the villager. A repetition filter could have cut off useful work. The sequence cannot establish whether the player predicted the breakthrough.

D1 moved more often. It also returned repeatedly to the stall and nearby obstructions, with intermittent wall damage. The oven distance went from 21 at 74 to 16 after 80. Neither Terra life used the oven or explicitly investigated an optional object. The path taken and how far each progressed depended on the world. A move count alone would favor D1 over either Astra trace.

### Astra original · a separate line of inquiry

1. **E1 10–18.** After the southeast interaction, X at 12 examined the fouled well. The menu and description identified the keeper northwest. A northwest step met that person. The player changed to interaction, chose northwest again and selected Chat. That linked a visible clue, an informative collision and a different way of reaching the same person.
2. **19–45.** Some Enter presses selected responses while the dialogue was still changing as described [below](#dialogue-changed-the-meaning-of-enter). Twice the player opened and left the same well menu at 24–29 without progress. At 34–37 it selected the ground underfoot, opened planting and chose a nondefault gladroot seed. The log confirmed planting. It then returned to the keeper, chose the third response about a problem at 42 and changed pages at 43. The game recorded acceptance of The Bitter Well at 44. No repair followed.
3. **48–80.** After the well blocked an eastward step, Down changed row. Fifteen Rights at 50–64 reduced the indicated oven distance from 16 to adjacent. C, Right, Enter obtained a raw hearthbulb from a cracked oven. In the pack the player opened a watering grimoire and then a recipe book. The game reported Conjure Rain learned and recipes listed in Crafting. The last input examined the stone underfoot. There was no observed cooking, successful water transfer or use of the new spell.

**Pursuit judgment.** The optional examination at 12, choosing the indicated person using a different control at 16–17, starting a conversation at 18 and returning to ask a distinct question at 39–42 meet the inspection and two related choices rule. That judgment does not require crediting the Enter presses or assuming that the first southeast choice sought the well. The game itself supplied the keeper clue. Evidence supports pursuing an optional line once discovered. It cannot establish a fully independent plan to repair it.

### Astra revised · an experiment with an unsuccessful outcome

1. **F1 14–22.** The prior Focus hint pointed northeast. Right instead opened grass. Pressing A built an unlit campfire. The player selected Kindle, saw an east campfire in the list and aimed east. The log reported zero damage and practice. The player reopened the same object, saw unavailable options and chose X. The examination showed 0/30 fuel and zero turns of flame. It then left. That is a plausible test followed by a check of its outcome. There is no evidence it learned how to light the fire.
2. **48–57.** G opened pickup, C took the indicated meat, B took oil and Escape left the corpse. The first Calm list showed walls and hedges. Escape cancelled. After a northeast move the player reopened Calm. The list now included a soot gremlin to the west. Left produced a log entry reporting it peaceful. The cancellation, repositioning and useful recast are consistent with sensitivity to target availability. They do not establish the reason for cancelling.
3. **69–80.** Eight Rights progressed toward cooking. When the instruction changed to using the pack, I and Tab opened Inventory. Right selected a recipe book and Enter opened its actions. No cooking or reading outcome was observed by the cap.

**Pursuit judgment.** If opening optional grass actions at 14–15 counts as inspecting a site, the build, cast and return to examine it form a linked sequence. The initial target is ambiguous and a local action hint was present. Under a stricter requirement of explicit examination first, X at 21 came last and there were no two related choices after it. I count this as an experiment with a visible result and leave sustained pursuit uncertain. Across the eight starts, E1 is the clearest case. F1 is the borderline case. Neither completion nor presumed motivation is part of that judgment.

## Latency, animation and controls

Each duration shows the median and nearest-rank 90th percentile. The first sample count covers delivered decisions, including waits, for generation and host dispatch. The second covers actual key actions for the remaining columns. Token counting applies only to cloud requests. Failed attempts are excluded. Use `operations` for attempted generations and [`outcomes.latency`](Six-Way-Protocol.md#reading-the-live-evidence) to reproduce the pooled timings below.

| Model | Decisions / keys | Count s | Generation s | Selection to host dispatch ms | Unity queue to down ms | Pre-key image to down ms | Decision image to down s | Settlement after key s |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Qwen | 129 / 120 | — | 17.987 / 19.075 | 1.306 / 1.697 | 11.125 / 239.609 | 32.255 / 264.732 | 18.167 / 19.383 | 0.326 / 0.328 |
| Terra | 160 / 160 | 0.455 / 0.671 | 1.881 / 2.680 | 1.516 / 1.817 | 36.400 / 72.121 | 60.371 / 96.374 | 2.675 / 3.508 | 0.326 / 0.328 |
| Astra | 160 / 160 | 0.444 / 0.704 | 2.415 / 2.822 | 1.389 / 1.592 | 34.105 / 72.732 | 54.587 / 92.930 | 3.255 / 3.870 | 0.326 / 0.328 |

Host and Unity intervals use their own clocks. View age includes processing outside inference. Individual medians cannot be added to reconstruct it. The longest view age was 20.273 s. The largest last-image gap was 1.838 s at A1 52, where the last sample still matched the decision exactly. The last image is a sample before delivery, with no direct observation of the handler. Nine saves (A1 52 and each cloud 7 and 9) and three effects (A1 72, F1 18 and 56) triggered settlement checks. No settlement timed out. Ordinary settlement can finish while text is still appearing.

* **Motion.** 269/440 pre-key views differed in RGB from the decision image. All 101 with rendered raindrops changed, as did 168/339 without drops. Qwen had 27 wet key actions, Terra 74 and Astra none. B1 began in rain and B2 was dry. Both stayed in aim. The stall also occurred without rain. Neither the effect of weather nor the cause of every pixel difference is identifiable. The matched motion diagnostic [failed qualification](Six-Way-Findings.md#what-the-models-could-describe).
* **Persistent and lost hints.** Among 251 key actions with the help panel initially visible, it disappeared four times. All four were local opening reminders at step 2, with ages 10.483–10.749 s. Each cloud opening reminder persisted at step 3, ages 2.472–3.870 s. The model saw the reminder on all eight decision screens. A Q instruction also remained in the log. Its expiry cannot by itself explain the local choice. These were the only changes in the sampled guide, UI, journal, pause, tick, effect, turn readiness and save fields between decision and pre-key view.
* **Region check.** No pre-key RGB differences reached the right panel from x = 944 or the lower band from y = 680 on these 1280 × 800 frames. F1's disappearing interaction bearing changed across the player's C input and was already absent during the subsequent inference. A stable sampled region does not guarantee the same action remains available elsewhere.

### Dialogue changed the meaning of Enter

**E1 had all nine dialogue choices.** Eight pairs changed pixels. Six changed the footer from *Finish text* to *Select response*. No coarse control flag exposed that distinction. The available responses could already be seen while text was appearing. The intent behind an Enter press is ambiguous when both meanings are plausible.

| Step | Key | Age s | Decision → pre-key footer | Observed result |
|---|---|---:|---|---|
| 19 | Enter | 2.832 | Finish → Select | Took the highlighted question about the well |
| 20 | Enter | 3.256 | Finish → Select | Took the repair question |
| 21 | Enter | 3.033 | Finish → Finish | Completed the repair text |
| 22 | Enter | 3.282 | Select → Select | Returned to the first conversation page |
| 23 | Escape | 3.425 | Finish → Select | Closed the conversation |
| 42 | C | 3.286 | Finish → Select | Opened the third response about a problem |
| 43 | Right | 3.314 | Finish → Finish | Changed page |
| 44 | Enter | 3.190 | Finish → Select | Accepted The Bitter Well |
| 45 | B | 3.348 | Finish → Select | Left the conversation |

This confound affected three of five dialogue Enters. It makes the acceptance count a poor measure of intentional pursuit. Step 21 and step 22 are useful checks on the two different outcomes at similar latencies. A reviewer can compare the three screenshots directly. The study never substituted another input or gave the model a refreshed frame. A future timing assessment should examine the actual command labels even within one panel.

## Delivered input record

<details>
<summary>All eight lives in step order</summary>

Numbers or ranges precede each action. The last rejected response in A2, B1 and B2 is excluded from delivery. The recording also preserves the original input history, receipt and images for each key and the timing of pauses.

**A1** &ensp; 1-2 Enter · 3-6 RightArrow · 7 pause · 8-12 RightArrow · 13 pause · 14-16 RightArrow · 17-18 pause · 19-22 RightArrow · 23 pause · 24 RightArrow · 25 pause · 26-35 RightArrow · 36 pause · 37-40 RightArrow · 41 DownArrow · 42-47 RightArrow · 48 pause · 49-67 RightArrow · 68 pause · 69 DownArrow · 70-72 RightArrow · 73-74 DownArrow · 75 RightArrow · 76-80 DownArrow

**A2** &ensp; 1 Enter · 2-4 RightArrow

**B1** &ensp; 1-6 Enter · 7-29 F11

**B2** &ensp; 1-4 Enter · 5-16 Digit1

**C1** &ensp; 1 Digit3 · 2 Enter · 3 Q · 4 L · 5 Enter · 6 Escape · 7 LeftShift+Comma · 8 LeftArrow · 9 LeftShift+Period · 10 LeftArrow · 11-12 DownArrow · 13 LeftArrow · 14 DownArrow · 15 LeftArrow · 16 DownArrow · 17-20 LeftArrow · 21 DownArrow · 22 LeftArrow · 23 UpArrow · 24 LeftArrow · 25 UpArrow · 26 LeftArrow · 27 DownArrow · 28 LeftArrow · 29 DownArrow · 30 LeftArrow · 31 UpArrow · 32 LeftArrow · 33 RightArrow · 34 DownArrow · 35 LeftArrow · 36 UpArrow · 37-50 LeftArrow · 51 DownArrow · 52-57 LeftArrow · 58-59 UpArrow · 60 LeftArrow · 61 DownArrow · 62 LeftArrow · 63 UpArrow · 64 DownArrow · 65 LeftArrow · 66 RightArrow · 67 UpArrow · 68 LeftArrow · 69 DownArrow · 70-71 LeftArrow · 72 DownArrow · 73-74 LeftArrow · 75-76 UpArrow · 77-80 LeftArrow

**D1** &ensp; 1 Digit3 · 2 Enter · 3 Q · 4 L · 5 Enter · 6 Escape · 7 LeftShift+Comma · 8 LeftArrow · 9 LeftShift+Period · 10 LeftArrow · 11 DownArrow · 12 LeftArrow · 13-14 DownArrow · 15-19 LeftArrow · 20 DownArrow · 21-25 LeftArrow · 26 DownArrow · 27-28 LeftArrow · 29 DownArrow · 30 LeftArrow · 31 DownArrow · 32-36 LeftArrow · 37 DownArrow · 38-39 RightArrow · 40-42 LeftArrow · 43 UpArrow · 44 RightArrow · 45 DownArrow · 46 LeftArrow · 47 UpArrow · 48 LeftArrow · 49 DownArrow · 50 RightArrow · 51 DownArrow · 52-54 RightArrow · 55-57 LeftArrow · 58 UpArrow · 59 LeftArrow · 60 DownArrow · 61 RightArrow · 62 DownArrow · 63 LeftArrow · 64-67 RightArrow · 68 LeftArrow · 69 DownArrow · 70 RightArrow · 71 DownArrow · 72 LeftArrow · 73 DownArrow · 74 LeftArrow · 75-76 DownArrow · 77-80 LeftArrow

**E1** &ensp; 1 Digit3 · 2 Enter · 3 Q · 4 L · 5 Enter · 6 Escape · 7 LeftShift+Comma · 8 LeftArrow · 9 LeftShift+Period · 10 C · 11 Numpad3 · 12 X · 13-14 Enter · 15 Numpad7 · 16 C · 17 Numpad7 · 18 C · 19-22 Enter · 23 Escape · 24 C · 25 Numpad3 · 26 Escape · 27 C · 28 Numpad3 · 29 Escape · 30 Numpad9 · 31 C · 32 Numpad1 · 33 Escape · 34 C · 35 Period · 36 A · 37 B · 38 LeftArrow · 39 C · 40 LeftArrow · 41-42 C · 43 RightArrow · 44 Enter · 45 B · 46 J · 47 DownArrow · 48 RightArrow · 49 DownArrow · 50-64 RightArrow · 65 C · 66 RightArrow · 67 Enter · 68 I · 69 Tab · 70 End · 71-73 Enter · 74 UpArrow · 75-77 Enter · 78 C · 79 Period · 80 X

**F1** &ensp; 1 Digit3 · 2 Enter · 3 Q · 4 L · 5 Enter · 6 Escape · 7 LeftShift+Comma · 8 LeftArrow · 9 LeftShift+Period · 10 RightArrow · 11 DownArrow · 12 Numpad3 · 13 RightArrow · 14 C · 15 RightArrow · 16 A · 17 Digit1 · 18 RightArrow · 19 C · 20 RightArrow · 21 X · 22 Enter · 23 DownArrow · 24 RightArrow · 25-26 DownArrow · 27 RightArrow · 28 DownArrow · 29-31 RightArrow · 32 UpArrow · 33-34 RightArrow · 35 UpArrow · 36 RightArrow · 37-38 UpArrow · 39 RightArrow · 40 UpArrow · 41 RightArrow · 42 UpArrow · 43 RightArrow · 44 UpArrow · 45 RightArrow · 46-47 Numpad9 · 48 G · 49 C · 50 B · 51 Escape · 52 Digit5 · 53 Escape · 54 Numpad9 · 55 Digit5 · 56-58 LeftArrow · 59 Numpad7 · 60 LeftArrow · 61-65 Numpad9 · 66 RightArrow · 67-68 Numpad9 · 69-76 RightArrow · 77 I · 78 Tab · 79 RightArrow · 80 Enter

</details>

The [read-only comparison](Six-Way-Protocol.md#reading-the-live-evidence) locates the first responses, later entries, stationary inputs and dialogue samples. The [decision](Six-Way-Findings.md#recommendation-for-review) considers the cost, comparable opportunities and limitations together.

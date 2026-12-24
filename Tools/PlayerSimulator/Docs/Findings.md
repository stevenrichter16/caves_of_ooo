# Design review · Controls V2 · 6f9349af2

**Refresh the pickup list and Focus together.** In the [Phase 4 restart](Phase-4-Restart-Results.md#reading-the-behavior), A took a hatchet from an adjacent pile through Look at decision 21. At 22 the log confirmed the pickup and the list showed only remains. Focus still named the hatchet and the map icon persisted until movement. Compare those displays after a partial pickup. A closed the menu without a second attempt. No user confusion was demonstrated.

**Check what changed between repeated keys.** D used B twice for dried meat and berries and D twice for armor and a tonic during decisions 17–30. The rows changed after each pickup. Counting these repeats as failed attempts would obscure useful behavior. Both observations come from autonomous play with visible directions and no stored notes. The separately scripted Equipment screen supplied no evidence of player difficulty.

# Design review · Caves of Ooo · e7eeaf9f8

**Phase 4 evidence boundary.** The [first study on Controls V2](Phase-4-First-Results.md) closed during an artificial pilot. The update format exposed references to absent memories. This simulator finding supplies no new game design evidence. The observations below concern earlier builds.

**Phase 3 closeout.** [All four lives and controlled findings](Campaign-2-Finish-B-Results.md) · [World 2 by decision](Campaign-2-World-2.md). Consider testing whether a cooking reminder stays useful in inventory, whether a direct door shortcut primes chest strikes, and whether damage feedback identifies the affected tile. The new controls distinguish deliberate late choices from unintended ones and confirm that C on grass did not pour water. These results do not establish an effect on people.

**Earlier Campaign 2 observations.** The [Starter B field report](Campaign-2-Starter-B-Results.md) covers three chest strikes followed by a successful open, dialogue controls that changed while Astra was choosing, and an already learned book with feedback hidden by inventory. Both lives are exploratory. The [closure record](Campaign-2-B-Audit.md#starter-b-closed) explains the missing controls.

**Follow-ups.** The [subscription Astra comparison](Astra-Subscription-Findings.md) adds a [dialogue timing observation](Astra-Subscription-Live.md#dialogue-timing-and-a-game-design-finding) and an [audit](Astra-Subscription-Audit.md). Compare the [six-way findings](Six-Way-Findings.md) and [Campaign 1.5 observations](Campaign-1.5-Findings.md) separately. The original development observations below retain their own evidence and scope.

Development observations from a local vision model and one separate guided control. No human participants. Each episode is one opportunity in one world. A repeated key is another attempt at that opportunity. The builder reviewed the visible sequence before joining the private receipts and already knew the development cases. Independent review is pending.

## Keep Chat and Pour separate when the target moves

**Decision.** Retain the distinct P shortcut and the default Examine on empty grass. In one fresh guided visit, the same direction led first to Chat and later to grass. Trying the old shortcut and accepting the default preserved all four measures. An intentional one-measure pour still worked.

**Setup.** This was a [registered keyboard control](../plans/well.json) by the informed builder, with zero model calls. In `guided-97538dc561df476294a19e3aa2ec6065` on seed 325982238 the operator drank a tonic, took and read a grimoire, and approached a fouled well. The keeper's dialogue offered a temporary purification. Step 49 filled one empty flask at that well. The encounter took place a few tiles away. No substitute source, seeded inventory or generic empty target was needed.

| Steps | Visible evidence | Investigator check |
|---|---|---|
| 60–63 | C, Numpad7 showed Petra with C Chat and P Pour. After Escape and a turn of waiting, the figure moved off the northwest tile. | The player stayed at [43,16]. Period advanced tick 240 to 250. Prior occupancy comes from the frames. |
| 64–65 | The same keys now showed grass. Examine was highlighted. P Pour remained available. | Target [42,15] in Overworld.10.10.0 held zero water. The only water vessel held four. |
| 66–68 | The operator declared a talk attempt. C left the image unchanged. Enter examined grass. A second Enter closed the description. | Unity recorded both press and release of C. No vessel or target change. Tick remained 250. |
| 69–72 | The operator reopened the same target and declared a deliberate pour. P offered All 4. Right Arrow previewed one with three remaining. | The same flask still held four. No new water on the tile. A preview alone would overstate the effect. |
| 73 | Enter produced a new mark northwest and the log reported pouring one water onto the ground. | Tick reached 260. Flask 65474 went from four to three. Water at [42,15] went from zero to one. This was the only change in either quantity over the comparison. |

**Interpretation and limits.** The [earlier guided record](../../../Docs/Verification/FirstTenHours/Revisions.md#the-well-and-the-pocket) includes a C shortcut consuming sand and subsequent tests of the revised bindings. The current [single-vessel menu](../../../Assets/Scripts/Gameplay/Interaction/WorldMenuLayout.cs#L399) groups multiple measures under [P](../../../Assets/Scripts/Gameplay/Interaction/WorldInteractionSystem.cs#L672). The [keyboard handler](../../../Assets/Scripts/Presentation/UI/WorldActionMenuUI.cs#L392) distinguishes changing quantity from choosing a row. The old loss did not recur in this water case. The worlds, inventory and menu contents differed, so this comparison cannot estimate how much the earlier revision helped. Operator declarations distinguish the two intentions here. A silent C could also be a repeated interaction key or an attempt to dismiss a panel. The unchanged frame cannot distinguish those intentions. Neither this control nor the autonomous lives measure human error rates.

**Next test.** Repeat the comparison with one last measure, where the code takes a different menu path, then with two vessels. Record a talk attempt and an explicit pour separately. Check every vessel and the targeted tile after each key. Any unintended debit or failure of the declared transfer would narrow the result. For discoverability, separately observe an unprompted player after a neighbor moves. Check whether they reorient, inspect the grass or continue pressing C. Preserve fast intentional pouring unless there is evidence that the quantity default causes loss.

**Trace.** Under the [local archive](../README.md#replay-and-review), open this guided run's `visible.html#60` first. Then compare `replay-60-73.mp4` or `replay.html#66` with `observer/sealed.json`, `investigator/operator.jsonl` and the `water` object in `metrics.json`. The [scorer](../player_sim/water.py) compares adjacent samples. In `investigator/receipts.jsonl`, batches 66–67 bracket C, 73–74 bracket confirmation. Compare the pool at the target coordinate, since other water is nearby. The comparison is sequential and used no rollback.

## Uncoached openings

### Test whether a two-key hint stays legible through the second key

**Decision.** Keep the shortcut. Test a persistent second-key reminder in Focus before changing the game. The audience of interest is a player learning interaction from the keyboard hints.

**Observed.** In the neutral opening, steps 36–37 moved the Duelist alongside trees. Focus offered `C, B` for a menu and chopping timber. The next choice was C. The specific hint disappeared from Focus. The bottom of the log now asked for a direction or period for underfoot. Steps 39–54 repeated C, step 55 paused, then 56–80 repeated C again. No direction followed.

**Verified.** Batch 39 entered `AwaitingTalkDirection`. All 43 result images for steps 38–80 had different digests, with rain visibly moving. Each of the 42 C decisions produced a separate keyboard press and release. The same location, inventory, input mode and tick 300 persisted after the first C. The decision limit ended the run. No evidence of a completed harvest.

The [cue generator](../../../Assets/Scripts/Gameplay/Interaction/WorldAffordanceQuery.cs#L26) supplies two keys. The [input handler](../../../Assets/Scripts/Presentation/Input/InputHandler.cs#L4791) recognizes B as southwest. [While waiting](../../../Assets/Scripts/Presentation/Input/InputHandler.cs#L4856) it accepts a direction, underfoot or Escape. C alone cannot complete that selection.

**Uncertain.** The next key is consistent with noticing the hint. Seeking wood, expecting a second C to work, missing a change of mode and frustration are all unconfirmed. The model may copy its recent inputs or fail to read small text. Earlier it answered a different direction prompt with Right Arrow after an extra Enter. That shows it could produce a directional response in this session.

**Next test.** Compare the current prompt with leaving the suggested bearing and cancel key in Focus until selection. Use matched fresh opportunities, keep other directions available and measure the first input after C, later menu entry and cancellation separately. Check both model and consenting human observations before drawing a human conclusion. If people already follow the original cue or the reminder merely shifts errors to other directions, leave the interface alone. Preserve quick keyboard play and intentional targeting of a different neighbor.

**Trace.** Open `functional-v1/life-0233ea713f1d46599cea77680fe8c794/replay.html#37` in the [local archive](../README.md#replay-and-review). Compare steps 37, 38 and 39. The [offline review commands](../README.md#replay-and-review) reconstruct step 38 without its reply. Check the same step numbers in `metrics.json` and add one for the corresponding batch in `investigator/receipts.jsonl`.

### Check the path from an empty quest log to Learn

**Decision.** Test whether the empty Quests panel would benefit from a line pointing to `L` for Learn. Keep quick access to current quests for players who already have work. The existing footer may be sufficient.

**Observed.** The second player received only a broad livelihood interest. On entering play, both a brief Learn banner and the log about villagers offering work mentioned Q. At step 2, Q opened an empty Quests tab. Learn was a separate tab, with `L` and `Tab` in the footer. The player opened and closed this overlay three times, then pressed Tab from the world at step 8. That opened Pause. The player never displayed a lesson in this life. The keyboard choice is compatible with either Q cue. There is no statement of a goal or expectation.

**Verified.** Batches 3–8 alternate between QuestLogOpen and Normal. [Opening the log](../../../Assets/Scripts/Presentation/UI/QuestLogUI.cs#L84) always starts in section 0. [Q closes it, L selects Learn and Tab cycles](../../../Assets/Scripts/Presentation/UI/QuestLogUI.cs#L148) while the overlay is open. [Tab can open Pause](../../../Assets/Scripts/Presentation/UI/PauseMenuController.cs#L183) outside it. The step 8 screenshot establishes Pause even though the sampled input state says Normal.

**Alternative explanations.** This could be a model repeating its last key, a deliberate check of the log, or a player applying an earlier footer in the wrong context. [The introductory cue](../../../Assets/Scripts/Presentation/UI/QuestLogUI.Learn.cs#L127) has a ten-second real-time window. The next key-down observation was 10.38 seconds after the step 1 capture. The model still saw the earlier banner. Delays can make its information stale. Neither elapsed time nor pixel exposure proves a person would miss the shortcut.

At step 16, the first F5 produced visible save feedback. After Enter closed Pause at step 55, the player continued to choose F5. The journal records 60 F5 presses in total. The visible repeat count stopped at 30. The sidebar [limits the recent message window](../../../Assets/Scripts/Presentation/Rendering/SidebarStateBuilder.cs#L15) and [groups identical entries at the same tick](../../../Assets/Scripts/Presentation/Rendering/SidebarStateBuilder.cs#L483). Tick 10 persisted. Neither that count nor delivery alone proves a count of completed disk writes.

**Next test.** In fresh starts where Q exposes an empty quest list, compare first navigation and the next page reached with the existing footer versus the same shortcut repeated beside the empty text. Include a timing check on the introductory cue. Keep the existing design if most interested players can already find Learn, or if extra text obstructs normal log use. Test human navigation separately. Treat the save loop as a simulator weakness.

**Trace.** Open `functional-v1/life-4759a47900af45e389ec1b256cc43ff8/replay.html#2`. Compare 1–3, 7–8, 16–17, 47, 55 and 80. The time calculation uses step 2 `timing.unity_down` minus step 1 `timing.unity_capture` in `metrics.json`.

# Design review · Caves of Ooo · e7eeaf9f8

Development observations from a local vision model. No participants. Each episode is one opportunity in one world. A repeated key is another attempt at that opportunity. The builder reviewed the visible sequence before joining the private receipts and already knew the development cases. Independent review is pending.

## Test whether a two-key hint stays legible through the second key

**Decision.** Keep the shortcut. Test a persistent second-key reminder in Focus before changing the game. The audience of interest is a player learning interaction from the keyboard hints.

**Observed.** In the neutral opening, steps 36–37 moved the Duelist alongside trees. Focus offered `C, B` for a menu and chopping timber. The next choice was C. The specific hint disappeared from Focus. The bottom of the log now asked for a direction or period for underfoot. Steps 39–54 repeated C, step 55 paused, then 56–80 repeated C again. No direction followed.

**Verified.** Batch 39 entered `AwaitingTalkDirection`. All 43 result images for steps 38–80 had different digests, with rain visibly moving. Each of the 42 C decisions produced a separate keyboard press and release. The same location, inventory, input mode and tick 300 persisted after the first C. The decision limit ended the run. No evidence of a completed harvest.

The [cue generator](../../../Assets/Scripts/Gameplay/Interaction/WorldAffordanceQuery.cs#L26) supplies two keys. The [input handler](../../../Assets/Scripts/Presentation/Input/InputHandler.cs#L4791) recognizes B as southwest. [While waiting](../../../Assets/Scripts/Presentation/Input/InputHandler.cs#L4856) it accepts a direction, underfoot or Escape. C alone cannot complete that selection.

**Uncertain.** The next key is consistent with noticing the hint. Seeking wood, expecting a second C to work, missing a change of mode and frustration are all unconfirmed. The model may copy its recent inputs or fail to read small text. Earlier it answered a different direction prompt with Right Arrow after an extra Enter. That shows it could produce a directional response in this session.

**Next test.** Compare the current prompt with leaving the suggested bearing and cancel key in Focus until selection. Use matched fresh opportunities, keep other directions available and measure the first input after C, later menu entry and cancellation separately. Check both model and consenting human observations before drawing a human conclusion. If people already follow the original cue or the reminder merely shifts errors to other directions, leave the interface alone. Preserve quick keyboard play and intentional targeting of a different neighbor.

**Trace.** Open `functional-v1/life-0233ea713f1d46599cea77680fe8c794/replay.html#37` in the [local archive](../README.md#replay-and-review). Compare steps 37, 38 and 39. The [offline review commands](../README.md#replay-and-review) reconstruct step 38 without its reply. Check the same step numbers in `metrics.json` and add one for the corresponding batch in `investigator/receipts.jsonl`.

## Check the path from an empty quest log to Learn

**Decision.** Test whether the empty Quests panel would benefit from a line pointing to `L` for Learn. Keep quick access to current quests for players who already have work. The existing footer may be sufficient.

**Observed.** The second player received only a broad livelihood interest. On entering play, both a brief Learn banner and the log about villagers offering work mentioned Q. At step 2, Q opened an empty Quests tab. Learn was a separate tab, with `L` and `Tab` in the footer. The player opened and closed this overlay three times, then pressed Tab from the world at step 8. That opened Pause. The player never displayed a lesson in this life. The keyboard choice is compatible with either Q cue. There is no statement of a goal or expectation.

**Verified.** Batches 3–8 alternate between QuestLogOpen and Normal. [Opening the log](../../../Assets/Scripts/Presentation/UI/QuestLogUI.cs#L84) always starts in section 0. [Q closes it, L selects Learn and Tab cycles](../../../Assets/Scripts/Presentation/UI/QuestLogUI.cs#L148) while the overlay is open. [Tab can open Pause](../../../Assets/Scripts/Presentation/UI/PauseMenuController.cs#L183) outside it. The step 8 screenshot establishes Pause even though the sampled input state says Normal.

**Alternative explanations.** This could be a model repeating its last key, a deliberate check of the log, or a player applying an earlier footer in the wrong context. [The introductory cue](../../../Assets/Scripts/Presentation/UI/QuestLogUI.Learn.cs#L127) has a ten-second real-time window. The next key-down observation was 10.38 seconds after the step 1 capture. The model still saw the earlier banner. Delays can make its information stale. Neither elapsed time nor pixel exposure proves a person would miss the shortcut.

At step 16, the first F5 produced visible save feedback. After Enter closed Pause at step 55, the player continued to choose F5. The journal records 60 F5 presses in total. The visible repeat count stopped at 30. The sidebar [limits the recent message window](../../../Assets/Scripts/Presentation/Rendering/SidebarStateBuilder.cs#L15) and [groups identical entries at the same tick](../../../Assets/Scripts/Presentation/Rendering/SidebarStateBuilder.cs#L483). Tick 10 persisted. Neither that count nor delivery alone proves a count of completed disk writes.

**Next test.** In fresh starts where Q exposes an empty quest list, compare first navigation and the next page reached with the existing footer versus the same shortcut repeated beside the empty text. Include a timing check on the introductory cue. Keep the existing design if most interested players can already find Learn, or if extra text obstructs normal log use. Test human navigation separately. Treat the save loop as a simulator weakness.

**Trace.** Open `functional-v1/life-4759a47900af45e389ec1b256cc43ff8/replay.html#2`. Compare 1–3, 7–8, 16–17, 47, 55 and 80. The time calculation uses step 2 `timing.unity_down` minus step 1 `timing.unity_capture` in `metrics.json`.

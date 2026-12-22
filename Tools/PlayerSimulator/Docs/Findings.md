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

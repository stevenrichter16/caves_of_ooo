# Phase 4 · Beliefs, learning, memory and transfer

**Offline development only.** Game [condition 1](../phase4/game-v1.json) is main `6f9349af2`. Integration `be5436b0c` leaves the original players, product identities, grants, evidence and game pins intact. No Phase 3 comparison has reopened. This is still Campaign 2. See the [four-campaign design](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md), [Phase 4 gate](Campaign-2-Astra-Implementation-Prompt.md#phase-4--beliefs-that-can-be-wrong-and-knowledge-that-can-transfer), [prior fixtures](Campaign-2-State.md) and [partial closeout](Campaign-2-Finish-B-Results.md).

## What changed

Phase 3 recorded play with up to eight inputs and two images. It did not run learned-state updates. Its 369 autonomous decisions include detours, failed approaches and changed actions, with both paired claims withheld. The previous offline reducer already had life binding, a rasterized test line, typed claims and a recoverable intent. Its prerecorded null choices and mock worlds demonstrated interfaces only. Its live enrollment remains closed.

Keep four roles apart. The game presents views and acknowledges inputs. The player selects a single action, then optionally updates beliefs. The investigator checks conditions and outcomes privately. Independent review happens outside player memory. Phase 4 adds no goal manager, incentives, personality or correction channel.

### 4A · One settled experience

1. [Reserve and select](../phase4/play.py) from the same E request and action schema, including pause and stop. The only extra text is the [existing projection](../campaign2/cognition/selector.py) of at most three fallible notes. Use the original Life for a disabled run, with no update slots or new text.
2. Bind the result to the selected input and presented frame. A stale, ambiguous or unconfirmed delivery blocks. The input must be settled independently by the harness. A stopped player has no update. A repeated tap is allowed.
3. Reserve a separate stateless [update](../phase4/contract.py) on the exact presented before and after, confirmed input and same recalled notes. No evaluator, frame paths, IDs, raw pre-key frames, future images, probes, or transcript. An empty edit list is valid. Up to three short edits can refer to a new belief or a position in the frozen list. The private reply ticket includes the life head. Both roles reuse the subscription format, strict stream parser and A1 settings without importing an account or issuing requests.
4. [Reduce the edits](../phase4/memory.py) atomically. Preserve scope, confidence, origin, first and most recent support, competing account, contradiction, latest counterevidence, recency and reported uses. Keep the last four revisions active and the complete history in the sealed stream. Eight active, three recalled by default. Recent use or revision takes priority, then evidence recency and stable ID. Eviction and explicit forgetting remove a belief from retrieval. Rediscovery needs a fresh presentation and ID.
5. Seal the original intent, then its state. A checkpoint uses existing frame references. Recover with an independently held seal, original life, snapshot and funding identity and exact delivered PNGs. An issued update can accept its already assigned result once. An interrupted validated intent finishes without selecting, inferring or dispatching again. A lost reservation or unknown delivery never implies permission to retry. A physical save is separate. A future controller must sync the reservation, usage watermark and journal under the existing locks before dispatch.

**What a receipt proves.** A statement requires an exact quote. In a fixture the line is reproduced in pixels. On native frames an optional local Tesseract check confirms a proposed phrase within a single recognized line, using only the delivered PNG on standard input. It returns no OCR hints to either model. A transcription can be wrong. A sealed receipt records the frame and line digest. Replay uses the original receipt. Unquoted observations refer to the pair, whose meaning is unverified. Observations, inferences, predictions, genre priors and speculation remain explicitly fallible at low or unknown confidence. Only direct statements can exceed low. A failed prediction must refer to a previous prediction and the later result. A player can still form and keep wrong theories.

**Limits.** English, short ASCII text, no unguided injection of names. Content terms must occur in a verified quotation, the same recalled claim or its competing account, or the confirmed keys. Generic words are allowed. A well-formed batch with an uncorroborated quote or vocabulary is counted as omitted with a reason and digest, without losing the settled action or repairing wording. Other validation failures block. This conservative filter can miss useful observations. Measure omission and false recognition before interpreting a null. A reported use is not proof of behavioral influence. Recency can bury an older rule.

**Reproduce** from `Tools/PlayerSimulator` with Python 3.12 and the pinned Pillow. Run `python3 -I -B run_phase4.py memory --offline` and `python3 -B -m unittest discover -s tests -p 'test_phase4*.py'`. The read-only command blocks processes, writes and network. Temporary files for recovery tests belong to the test only.

**Synthetic demonstration.** At 1 the player presses V, sees “The amber tile opens” and predicts “V always opens the amber tile” at low confidence. After ten unrelated taps the instruction is absent from both images and the key is outside the eight-input history. At 12 another V leaves a tile closed. “V may not open this tile” narrows the scope and drops confidence to unknown. The next choice can consider an exception. These are recorded artificial replies. There is no evidence that Astra would make the prediction, change its mind or choose differently.


### 4B · Reading is an alternative explanation

Run `python3 -I -B run_phase4.py controls --offline`. [Private registrations](../phase4/controls.py) reference 23 of the 78 pinned native images. The [first walkthrough](../../../Docs/Verification/ControlsAndLook/README.md), [follow-up and competing suggestions](../../../Docs/Controls-and-Look.md#4--controls-v2-follow-up) are separate scripted captures. Never concatenate them as a life. Require actual offered opportunities and verified consequences. An alternative path, no attempt, or unresolved feedback remains informative.

| Question | What would count as an observation | Ambiguity to preserve |
|---|---|---|
| Reference | A voluntary opening and page view | The footer already advertises help |
| Multi-key input | Entry into selection, resulting menu and further visible effect | Each stage can show the next input |
| Delayed reuse | A later opportunity after the last instruction and more than eight confirmed taps | The same or equivalent cue can recur |
| Mode | The same key reaches help in play and item details in pickup, in either order | The second label may directly prompt it |
| Alternative | Direct and Look menus reached, in either order | Menus can agree while return routes differ |
| Recovery | Visible lack of effect, changed approach and new effect | A cancellation alone does not establish understanding |
| Different object | Same family of interaction with a new eligible subject | Compare prompts at both subjects |
| Exception | A previously available suggestion is withdrawn and the player reconsiders | The person may never have noticed the change |
| Objective | A tracked task, an independently investigated diversion and return | Separate marker following from unaided resumption |

Review the complete delivered sequence privately. Include the startup log, sidebar, hotbar, footer, marker and alternate wording in both frames. Bind review codes to actual views. Reset the delay at every explicit or equivalent cue. Unknown coverage, a recent related key, either current view supplying the instruction or only eight taps are ineligible. Pauses do not earn distance. A qualifying opportunity alone earns no retention finding.

**Results.** A synthetic player saw two real guide pages. Short recorded replies reproduced two statements independently verified on the second page by Tesseract 5.5.1 in English. Compact hashes bind the complete lines to decoded RGB for portable replay. After ten artificial travel taps the direction recollection was still available. The native walkthrough has no verified continuous delay of this kind. Ordinary contextual help often remains visible. For example, [this screen](../../../Docs/Verification/ControlsAndLook/22-underfoot.png) explicitly explains the underfoot selection. All five registered panel comparisons match within their rectangles, but all whole screens within each comparison differ. The two F1 pairs have distinct visible results. No independent player choices.

**OCR limitation.** On this machine the same reader mistook the F1 hotbar text for F4 on [the chest view](../../../Docs/Verification/ControlsAndLook/03-chest.png). It can also miss key letters in the pixel font. OCR never proposes a binding, label, fix or cue to the selector. Treat a machine match as fallible. The optional fresh local OCR test uses `tesseract` on PATH. It checks agreement with the recorded tape and that subsequent recovery needs no executable. The read-only CLI uses the two sealed receipts only.


### 4C · Do the notes change a choice?

Run `python3 -I -B run_phase4.py choices --offline` for both mechanical calibrations, complete selected actions, design and receipt hashes. [Comparison code](../phase4/comparison.py) uses the existing [selector](../campaign2/cognition/selector.py) and [descriptive rule](Campaign-2-State.md#prospective-fixture-comparisons). Freeze the life head, two images, supplied resources, history, policy, provider and settings. Copy each state independently. Remove the relevant note and aliases, or a comparable unrelated note, without refill. Reject unbalanced edits. Shuffle a triplet per repeat. Bind each result to its ordinal and request. Missing replies remain incomplete.

**Artificial test, including all replies.** The guide note describes the eastward use of L after C. The other note concerns switching overlapping surfaces. Count L taps on two later east-facing direction prompts and an irrelevant item-details view. The first two display D east, and the log advertises L in a different context. A directional success is not the measured event. The history bridging the guide and each pair is synthetic. Each cluster has four choices per condition in ordinary / relevant withheld / unrelated withheld order. Three settings per 36 choices, no dispatches, no independent game worlds.

| Substitute | Chest | Plant | Unrelated details | Original rule | Individual hit flips that reverse verdict |
|---|---|---|---|---|---|
| Uniform physical key | 0/0/0 | 0/0/0 | 0/0/0 | Unmet | 0 of 36 |
| Copy a mentioned key other than the last | 4/0/4 | 4/0/4 | 3/0/1 | Met | 17 of 36 |
| Same copying only if the last key also appears | 4/0/4 | 4/0/4 | 0/0/0 | Met | 0 of 36 |

**Why a pass can mislead.** Neither word-based substitute reads images. The original distractor followed F1 while both relevant choices followed C. The association substitute can pass purely through the keyboard echo. Keep this original result. In an additional synthetic falsification check we left the unrelated field notes unchanged after C and matched all eight inputs across the three settings. Both substitutes then gave 4/0/4 in **all** settings and failed. Noise still gave all zeros. The synthetic C on field notes is no claim about real input handling. These results show a causal effect on artificial key selection without evidence of understanding.

For a future study freeze the same preceding key and, where feasible, the whole recent history across settings. Require a genuine unrelated opportunity with verified consequences. Retain the original strict frequency test in both relevant settings. Separately report its sensitivity to changing one hit in any cell and label a fragile pass inconclusive. This is an exploratory refinement after the synthetic result. A stable pass alone cannot exclude blind copying or prove learning. Require a delayed, unprompted transfer and exception test. No models or live observations here.

# Direct Astra exploration

Steven's question is where the game rewards a player for forming and testing an idea, and what else understanding that result makes possible. This campaign runs independently from the simulator studies.

## Who plays

Use fresh Astra contexts. Each sees only its own ordinary rendered game, previous requested views, its own notes and the keyboard transport instructions. No guides from the operator, hidden state, scripts that plan play, forced mistakes, manual memory budget, itinerary or shared discoveries. A player may read anything available in the game's own interface. Preserve prior reasoning *as concise public observations and predictions when volunteered*. Do not solicit private reasoning.

| Explorer | Invitation |
| --- | --- |
| A | Go find something interesting to do. |
| B | Explore this world and develop an understanding of how its ordinary rules interact. Follow your curiosity wherever it leads. |
| C | Build a sustainable and prosperous life through whatever opportunities you discover. Invent your own solutions to the problems you encounter. |
| D | Look for unusual ways of accomplishing your objectives. When you discover how something works, consider what else that knowledge might allow you to accomplish. |

Begin with short sessions. Extend promising histories, seeking one sustained ten-hour adventure if there is meaningful play to pursue. Respect voluntary stopping, ordinary loss and recovery, and the task deadline. Keep separate time totals for separate characters, continuations, investigator work and play on another revision. Keep the baseline executable for a continuing player. A fresh explorer can encounter a tested game revision. Record every switch. A purposeful follow-up on a fork is investigator evidence.

## Evidence

- The build starts at game commit `6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8`. Record the exact game commit for each later build. The main working copy and the old campaign are outside this effort.
- The local game bridge comes from `f011f0b82a09a869333e9ef7e98a6d51f9d82624`. Its Assets, Packages and ProjectSettings trees match that game pin. Only the keyboard, renderer, isolated build and verification components are used. Each product has a fresh identity. A background observer checks focus. Audio is muted. Keys are taps on a virtual Unity keyboard. A confirmed key is evidence of delivery only.
- Keep original before-input and settled frames, key events, saves, launches, notes and investigator receipts private. Record each requested view separately. A burst can issue several chosen taps before a player receives a new view. A capture made for verification is never assumed to have been noticed. Distinguish a view returned by the client from confirmed attention or understanding.
- Measure elapsed intervals and a play-time estimate separately. Use monotonic time between returning a view and receiving the next input request. Exclude intervals over 60 seconds, service time, the first request, breaks and intervals spanning notebook or reporting activity. This proxy can include model and client latency and exclude genuine thought. Do not equate it to a stopwatch or to in-world ticks. Never add up concurrent histories to claim an uninterrupted run.
- Use frame numbers and the explorer's own brief notes to trace what was visible, any prediction made before acting, the chosen input, actual recipient, cost and outcome, the interpretation, a changed context and subsequent use or abandonment. Separate leading quest text, experimental evidence, plausible inference and rediscovery. Leave missing links open. Keep examples of the game working well.
- The investigator can read code, use private receipts and reproduce questions on separate saves. Ask whether the action existed at that time, whether a competing explanation fits and whether the discovery had practical value. New agents never receive these findings as play directions.

On later new segments the operator may use [the macOS launcher](../../../Tools/Discovery/clone_images.py) with the same arguments as [serve.py](../../../Tools/Discovery/serve.py). It requests separate copy-on-write files for two exact duplicates during publication, the bridge's raw frame in its content index and the rendered image given to the player. The byte checks, permissions boundary, pre-input images, transform, notebook, time budget, 32 GiB reserve, isolation and original game binary are unchanged. It fails on a missing or mismatched original, an existing destination or an unsupported clone. This method never revisits an existing recording to reclaim space. Its script digest is part of the new operator record and the same offline audit accepts both formats.

[Incoming capture staging](../../../Tools/Discovery/incoming.py) is an optional extension for a fresh run. It always waits for the native driver to take a new screenshot before a key. The ordinary keyboard check verifies that capture and its timing. Before the controller acknowledges the key, a matching hash with the preceding native result allows a full byte comparison. On exact equality a private copy-on-write clone and the incoming file trade places atomically. The controller checks all three files before releasing the temporary duplicate. A read-back failure restores the original and stops collection. The two final images remain separate files. A different pre-input view is left alone.

The operator record pins the extra launcher. The closure records the individual batch numbers. The offline audit checks each pre-input file against the native receipt and checks the complete list against the previous results. No inference of equality from a key, timing, UI state or unchanged game tick. Only a newly initialized run is eligible. Older formats keep their original checks.

## When to change the game

Use [the short review log](Reviews.md). Require an observed obstacle, a mechanism that plausibly explains it and a test that can fail. Prefer a small correction at the cause. Keep uncertainty, strategic costs, alternative routes, pacing and experienced controls intact. Avoid giving away an inventive solution. Try an adjacent case where the proposed change would mislead. Test against the old behavior, verify the revised build in the game when feasible and report what remains unknown. Preserve negative and neutral results. Keep tested changes on a separate branch for Steven.

This is an exploratory series of cases. Agent persistence, prior training, genre assumptions, image interpretation, input timing, invitations, world variation and game revisions all affect the result. No estimate of ordinary human enjoyment or comparative treatment effect follows from it.

## How this investigation ends

1. Give all four fresh players time to develop a pursuit. Extend a continuing history toward ten estimated hours if the player still has reasons to continue. End at a natural stop, death without a continuation, loss of safe isolation or the time or storage limit. Report unmet goals and the actual time.
2. For each important case, identify the first cue, the attempted action and consequence, then what happened at the next opportunity. Look for ordinary alternatives, comparable misses and ideas that never left the notebook. A failed test with a readable cause can be an excellent result.
3. For proposed game changes, record the reason to intervene and the reason to hesitate, check the original and the revised behavior, preserve a nearby control and follow consequential interactions into a running build when feasible. Distinguish repeatable behavior, verified availability in play and spontaneous discovery by someone else. No minimum number of positive discoveries or changes.
4. Account for all play time, check closed recordings and saves, disclose unresolved discrepancies and publish a ranked assessment with the tested revisions. Leave the game changes on the review branch. No merge is part of this investigation.

## Rechecking a recording

Use the matching campaign scripts and the local bridge objects at the pinned commit, Python 3.12 and Pillow. The recordings remain on the collection machine. From the repository root, with `RUN` set locally to the private directory of **one** closed recording, run these offline checks.

```sh
python3 -B Tools/Discovery/test_discovery.py
python3 -B Tools/Discovery/audit.py "$RUN"
```

The second command reads the original files. It checks the recorded source, bridge and interface identities, one clean launch and exit, request sequence and re-opened views, native tap events, pre-input and resulting images, delivered RGB pixels, journal digests, stable shutdown and any saved snapshot. A checkpoint flag says the save matched at shutdown. Actual subsequent reload is a different check. Hashes protect against accidental drift. Control of all files by one operator precludes an independent chain of custody.

Only the interval from a returned view to the next unannotated key request of at most 60 seconds enters `estimate_s`. The other time columns help explain the gap from the total client session. `annotated_s` counts short intervals that also carried a note. `over_minute_s` counts longer gaps to key requests. `service_s` measures request processing. Intervals to notes, reports, the end of a session and repeat views also fall outside the estimate. A tap need not advance a turn. `advanced_taps` counts positive changes of tick in the same game on a tap. `unique_views` counts distinct requested frame numbers. `--progress` provides a provisional reading of the notebook alone, including while a game is running. It cannot validate a recording.

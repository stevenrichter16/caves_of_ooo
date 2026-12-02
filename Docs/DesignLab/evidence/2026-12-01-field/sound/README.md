# DL-009 sound investigation core receipts

Initial source-freeze core run: `green-07.xml`, 22/22 passed, zero skips/inconclusives. Runtime is the existing Unity-free runner with real gameplay C# and documented stubs/hash patching. This is not native acceptance or observation of ordinary input.

- `red.xml`: actual committed dagger throw succeeded but baseline hunter did not move (0/1).
- `green-01.xml`: first implementation, 1/1.
- `green-build-02.log.gz`: invalid compile (fixture omitted `TurnManager.` on nested saved-entry type); no test receipt or pass credited.
- `green-03.xml`: 13/18. False premises: spike and hush-strip not throwable; hint token mismatch; malformed-memory fixture still had a pending WaitGoal. The real rejected spike prompted the Dagger+Bone design revision.
- `green-04.xml`: 17/17.
- `green-05.xml`, `green-06.xml`: 21/22; pet fixture had no initialized ally relationship, and a faction tag does not override the Player reputation path. Corrected with the normal PartyLeader relationship, without global faction mutation.
- `green-07.xml`: final 22/22 includes actual turn scheduling at three energy phases, corridor passage, exact saved memory, real thrown-item custody, fetch competition, visibility, refusal, priority and expiry controls.
- `mutant-budget.xml`: independently compiled private source copy omits attempt decrement. Its one targeted case fails expected7/actual8. The production source was never mutated.

All reruns overlap and must not be added as distinct coverage. Compressed compiler logs and exact commands/source hashes are in the manifest. Root owns native verification and actual play records.

## Authored quiet-definition follow-up

Latest focused core run `green-08.xml`: 23/23 passes, zero skips/inconclusives. New RED `legacy-false-red.xml` proves an old dagger lacking the marker incorrectly remained clattering after the authored definition specified Enabled=false. The minimal fix reads that optional authored boolean; default true, explicit-instance precedence, acquisition and normal throwing are unchanged. The new test also checks explicit true, no instance mutation, reader consistency and no cue after the disabled throw. This supersedes green-07 only for the updated source; the earlier manifest remains an exact historical fingerprint. Counts overlap, never add them.

## Reader spacing follow-up

`reader-format-01.xml`: existing 23/23 focused cases pass after a formatting-only change. Native screenshot review showed the dagger clatter instruction running into its preceding cutting examples. The authored clatter contribution now starts a separate paragraph when earlier How guidance exists. The collector and unrelated readers are unchanged. Exact source hashes are in `reader-format-followup-manifest.json`; this is a core rerun, not the native rendered recheck.

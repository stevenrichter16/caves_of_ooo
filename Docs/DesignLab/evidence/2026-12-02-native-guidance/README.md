# DL-010 native guidance continuation

Starting source: `ba9c39eecd70f09c9f3261a8b0f3e8f022a7c590` on the lab
branch. The isolated Unity 6000.3.4f1 project was verified idle and then
compiled from the lab checkout. No owner-project compilation or play was used.

## Native baseline and the failed presentation prediction

`native-before-fix.xml.gz`: **637 passed, zero failures**, including the
480 hearing-phase cases, clatter guidance, sound diversion, hush strips,
trajectory, throwing lifecycle, Examine and use guides. The MCP job reported
an initialization timeout before Unity started; the subsequent complete native
XML is the test receipt. No second overlapping run was launched.

`before-play.json` records the existing generated-cave witness: eight checks
passed, zero errors. The generated stalker followed the original starter
dagger, which was recovered for two movement actions and one pickup. F5/F6
retained its exact custody. These are assisted native-input observations,
not uncoached discovery or an ordinary access comparison. The report describes
the selected cave and player approach transfer. No hearing policy changed.

Visual inspection **rejected the prediction that the preview was readable**.
`before-throw-sidebar.png` shows an active throw cursor at `(58,9)` but the
sidebar still describes the player at `(58,7)`. The existing witness checked
the preview model, not the submitted sidebar. Its eight green checks therefore
do not establish the new clue was displayed. The full dagger reader does show
the clue (`before-dagger-reader.png`), with a separate Throwing label and an
explicit statement that throwing needs no crafting materials.

Source diagnosis: `ZoneRenderer.RefreshLookSnapshotAfterWorldPaint` clears an
explicit throw snapshot because its attached cursor is not in Look mode. This
happens before the sidebar is rendered. The fix must preserve the throwing
controller's preview in its exact live context, retain ordinary Look refresh,
and reject stale actor, zone, cursor and cell references. World changes must
refresh the preview through its owning input controller after FOV is updated,
not reinterpret the throw as a Look query or retain obsolete target information.

Preregistered check: reproduce the erased snapshot at the actual renderer;
retain invalid-context controls; then compare actual native throwing frames.
The clue must fit beside the paid cost and landing information. Do not change
creature hearing, placement or resource costs to pass this presentation check.

R2 ordinary useful access and the final R3 hearing policy remain open. Reload
restores saved state but initializes creature RNG anew; paired reload trials
must not be described as identical future RNG counterfactuals.

## Render-path repair and after observation

The bounded repair keeps an explicit throw snapshot when its active cursor,
player, zone and canonical aim cell still match. A world change or stale aim
refreshes through the owning `InputHandler` after world paint has updated FOV.
Missing/invalid ownership clears the snapshot; ordinary Look retains its own
refresh path. The hook validates the pending selection and live throw eligibility
before reusing the existing known-only preview builder. Quiet unchanged frames
retain the preview without spending an action or rebuilding it.

| Native EditMode receipt | Result | What it establishes |
|---|---:|---|
| `dl010-sidebar-red-20261202.xml.gz` | 22 pass, 3 fail / 25 | The unchanged renderer erases both dagger/bone previews and the uncertain fog preview; the actual submitted sidebar lacks the clue. |
| `dl010-sidebar-green-20261202.xml.gz` | 89 pass, 0 fail | The repair passes the 25 focus cases plus 16 guidance, 5 input Look, 8 sidebar, 30 throw lifecycle and 5 cursor cases. This is an intermediate selected run. |
| `dl010-sidebar-mutant-20261202.xml.gz` | 25 pass, 2 fail / 27 | Suppressing the post-world-paint refresh is killed by the unowned dirty preview and newly hidden target controls. |
| `dl010-sidebar-idle-red-20261202.xml.gz` | 26 pass, 1 fail / 27 | Retained invalid fixture assertion: the no-dirty case expected a redraw after its counter was reset. This is not evidence of a production defect. |
| `dl010-sidebar-idle-red-corrected-20261202.xml.gz` | 26 pass, 1 fail / 27 | Corrected first-quiet-frame assertion exposes one redundant sidebar redraw after an unowned dirty preview is cleared. |
| `dl010-sidebar-final-20261202.xml.gz` | 91 pass, 0 fail, 0 skipped | Final guarded source: 27 focus cases, including two missing-input cases and corrected quiet-frame assertions, plus the same 64 adjacent cases. |

The focused tests exercise `ZoneRenderer.LateUpdate` and read the submitted
sidebar tilemap, rather than stopping at the preview model. Controls cover
inactive/wrong-player/wrong-zone/no-preview contexts, a moved cursor, replacement
of the canonical cell, an uncertain fog route, same-frame lost visibility and
unchanged ordinary Look refresh. This selected native verification is not a
full-suite or performance result. Runs overlap and are not additive coverage.

Independent same-model review identified the missing-owner path's repeated
invalidation: after the first safe clear, subsequent quiet frames still called
`ClearLookSnapshot` and forced a sidebar redraw. The final guard skips an
already-null snapshot when the world is unchanged and clears only an existing
snapshot after a failed refresh. A new input update or world change can retry.
This bounds unnecessary quiet-frame work; it is not a frame-time measurement.
An initial test compilation failure (`CS0117`: `PerformanceDiagnostics` has no
accessible `CurrentFrame`, at test lines 273/276) was corrected by reflecting
the private metric, as the existing fixture already did. That failure is not a
pass. The first compiled idle test then had the counter-reset assertion mistake
shown above; corrected RED isolates the actual defect before the guard passes.

The mutant's fresh XML spans `2026-12-02 14:07:29–14:07:41Z`; the native callback
missed its requested output path, so the matching fresh default `TestResults.xml`
was retained. The final run's native synchronous API returned a false tool
status, but its complete XML spans `14:14:01–14:14:08Z`, contains all 91 expected
cases and no skipped/inconclusive result, and the Editor was confirmed idle.
The XML is the result evidence; a tool transport status is not a test verdict.

`after-play.json` is unchanged-runner witness
`3e0f1df26ffc4c84bdb164af449057f1`: **8 checks passed, 0 failures, 0 errors**.
The separate visual check of `after-throw-sidebar.png` shows the actual FOCUS
panel naming the dagger, the one-action cost, landing `[58,9]`, conditional
clatter response, audible-prey priority and the complete recovery line. These
all fit in the captured native frame. Compare `before-throw-sidebar.png`, where
the same surface incorrectly describes the player. No hearing, creature, cost
or field-runner change was used to make this rendering comparison pass.
This frame was captured after the initial rendering repair and before the
later idempotent-clear guard. The final 91-case run qualifies that subsequent
guard; the earlier frame is not relabelled as a new post-guard capture.

The generated witness starts with the original Classic dagger, selects an
existing seed64 depth12 cave and transfers the player to `(58,7)` beside an
actual generated stalker. Terrain, creature configuration/goals, inventories
and RNG are not rewritten. Menus are entered through scripted exact-owner host
calls; native keys select, aim, throw, move, pick up and reload. The dagger lands
at `(58,9)`; the stalker accepts its memory and moves from `(59,4)` to `(58,5)`
over the paid throw, ticks20–30. Two movement actions and one pickup recover
the same dagger by tick60, with HP40 throughout this attempt. F5/F6 retain exact
custody **within the same Editor process**. This is not a fresh-process Continue
test, an uncoached player trial, a full journey or a matched waiting/detour
comparison. Safe recovery in this one attempt is not a guarantee.

Reproduction requires exclusive ownership of the complete isolated Unity
6000.3.4f1 project. Run `LookFocusRefreshTests` for the focused regression;
include the five other fixtures named above for the final 91-case selection. The
existing menu `Caves Of Ooo/Scenarios/UI/Design Lab Generated Cave Witness`
invokes `DesignLabFieldBatch.LaunchGeneratedCave`; inspect the emitted
`cave-04-visible-empty-ground-aim.png` separately from its eight model/action
checks. Raw XML names preserve the checkpoint; the source fix and this record
are published together. `SHA256SUMS` covers the archived raw reports, screenshots
and XML archives. The final source-parity and profiling records, when present,
identify their own capture separately from the initial visual repair.

## Final-source live and performance observation

`final-profile-play.json` records final-source witness `f79b5b238eae4b90ba0fa6fb8fb3d226`:
8/8 checks, zero errors, 71.91 seconds. `final-throw-sidebar.png` independently
confirms the complete clue after the quiet-frame guard. The clone-only patch
`profile-clone-only.patch` adds two 30-second real-time aiming holds, separated
by right/left native cursor inputs, then records the existing throw, recovery
and same-process reload. It changes no gameplay rules or paid-action outcome.
The wrapper was restored afterward. Its initial missing `UnityEngine` qualifier
caused a compile failure; no successful Play was claimed before correcting it.

`final-editor-profile.json` is a 63.64-second native Recorder observation,
33,241 samples per marker, all valid and unwrapped. Actual OSXEditor M5 display:
2313 by 1173 pixels. Times below are converted from the receipt's nanoseconds.

| Metric | Mean | p95 | Maximum |
|---|---:|---:|---:|
| Zone renderer | 0.048 ms | 0.068 ms | 21.586 ms |
| Main thread | 1.911 ms | 3.032 ms | 340.151 ms |
| GC allocated per frame | 22,044 B | 18,849 B | 45,519,267 B |

This is an after-only Editor observation that includes save/load; aggregate
spikes have no measured attribution. It does not establish a performance gain,
packaged frame rate or target-device acceptance. Quiet valid frames preserve the
snapshot; the regression checks separately verify no repeated sidebar redraw
after ownership loss. `final-source-parity.json` pins the changed production and
test files plus restored scenario source. `final-editor-restoration.json`
records stopped Play/tests, a clean original scene and cleared isolated root.
`owner-preservation.json` records the unchanged owner checkout baseline.

**Remaining gates:** R2 still needs a useful generated access outcome and a
contrasting preferred alternative. R3 still needs hearing-policy comparison
under ordinary pressure; production `Window=1` remains unchanged. R4's observed
sidebar failure is repaired at this captured native layout, with full-reader
guidance also observed, but human comprehension/enjoyment and target-device
performance remain untested. The same-model reviewer used shared context and
inspected the source/frame; this is assisted review, not human validation.

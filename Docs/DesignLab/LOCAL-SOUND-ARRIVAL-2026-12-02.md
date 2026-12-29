# Local question: sound investigation should arrive with the occupied body

Registered before reproduction on local `640ff2045`. No Unity or publication.
Hearing range uses occupied-body distance, but HuntsBySound.Investigate still
tests anchor equality and moves that anchor onto the remembered cell. A large
listener may walk farther after its body has reached the clatter. A body whose
anchor is not occupied may instead declare arrival while still two cells away.

Prediction: after an actual Bone throw to (16,14), a single-cell listener from
(16,10) needs four open-ground steps; a listener occupying offsets (0,0), (0,1),
(0,2), or just (0,2), needs two. All should clear investigation upon actual body
contact. A body already moved onto that cell should clear without another step.
With only offset (0,2), a clatter at the empty anchor (16,10) should produce two
upward steps to physical contact, rather than clear immediately.

Use real throw and brain-turn entry points, disclose synthetic body authoring
and explicit placement for the already-arrived control. Preserve living-prey
priority, the eight-action budget, expiry, blocked movement and ordinary
single-cell behavior. A correction should reuse the existing spatial contact
query and navigation; do not invent a new pathfinding system or hearing policy.

Reserved geometry control, before its first run: enclose the offset-only body
with walls while leaving its empty anchor/sound cell open. It must remain
physically blocked and spend the same eight-action budget, not declare false
arrival or bypass footprint collision to reach a translated anchor goal.

## Result — arrival corrected; broad allocation gate remains open

The six initial cases reproduced five failures. The single-cell control passed.
The correction uses the existing closest occupied cell for arrival and translates
the anchor destination so that cell, rather than the anchor, reaches the sound.
After moving, the existing occupied-distance query decides completion. No new
hearing window, pathfinder, memory field or item tracking was introduced.

Seven final arrival cases pass with the adjacent body-contact and decoy cases
(58/58). Compiling the original HuntsBySoundPart from `640ff2045` reproduces six
failures in those seven cases, including the reserved blocked-body case. The
original single-cell case remains green. The wall ring preserves collision and
exhausts the existing eight-action budget without pretending the empty anchor
has touched the sound.

The fixture supplies a quiet actor, a hunter with explicitly authored footprints,
a Bone, and an empty zone. Throws use ThrowItemCommand and movement uses actual
TakeTurn events. Two already-arrived cases explicitly move the hunter before
the turn. This is not natural-world acquisition, optimal navigation for arbitrary
shapes, scheduler balance or player comprehension.

### Retained allocation discrepancy

The expanded, unmodified default-runtime selection is **not green**. Both broad
runs pass 810/811, with only the existing large-body warmed hostile-query
allocation assertion failing: 7,512 bytes, then 6,184 bytes. Its gameplay queries
do not call the changed Investigate method. That observation alone does not
establish a runtime cause or exonerate the change.

The following bounded diagnostics retain every outcome:

| Receipt | Result | Meaning |
| --- | --- | --- |
| `sound-arrival-final.xml` | 810 pass / 1 fail | First default-runtime broad failure, 7,512 bytes. |
| `sound-arrival-allocation-isolated.xml` | 2 pass | Both unmodified allocation cases in isolation on the same current assembly. |
| `sound-arrival-original-comparison.xml` | 805 pass / 6 fail | Original arrival implementation; expected arrival failures, allocation case passes. |
| `sound-arrival-qualified.xml` | 810 pass / 1 fail | Restored current implementation; allocation failure repeats, 6,184 bytes. The filename is not a claim of qualification. |
| `sound-arrival-instrumented.xml` | 811 pass | Scratch-only per-query measurements report zero; instrumentation changes the test and may perturb the result. |
| `sound-arrival-no-arrival-fixture.xml` | 804 pass | Current implementation with the seven new arrival cases omitted from execution. |
| `sound-arrival-no-osr-diagnostic.xml` | 811 pass | Unmodified full tests with `DOTNET_TC_OnStackReplacement=0`; changed runtime setting, not the default gate. |

The discrepancy is sensitive to test sequence/instrumentation/runtime settings;
the allocating operation and cause remain unidentified. Neither the diagnostic
811-pass run nor the reduced selection replaces the failed default gate. No
assertion, warm-up count, game code or normal runner setting was weakened to
obtain a pass. Temporary instrumentation was removed and the normal project was
rebuilt successfully. Further repeated runs without a new attribution method
would not resolve this question, so the allocation gate stays explicitly open.

[Evidence and reproduction](evidence/2026-12-02-sound-arrival/README.md) retain
all builds, raw results, diagnostic plans and instrumented inputs. The local
behavior correction is reviewable with this known qualification limit. Plain
.NET/API-stub execution does not establish Unity allocation, frame performance,
native acceptance or independent review. No Unity was used and nothing was
published. The remote head and issue #14 remain unchanged.

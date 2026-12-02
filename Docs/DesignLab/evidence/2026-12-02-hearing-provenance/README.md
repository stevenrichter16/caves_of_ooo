# DL-010: hearing retains a sound's location

Baseline: `b879aa61c11c75de3e699ac23387845e0782a3c5` on
`lab/designer-capability-2026-12-01`. This is a bounded correctness checkpoint
within the ongoing R2/R3 work, not completion of the sound-diversion flagship.
The owner explicitly identified the hazard: an old noise must not reveal its
maker's current silent position elsewhere. This is an assisted correction, not
an independently discovered design requirement.

## Source contract and scope

Previously `Noise.Mark` retained only `NoiseTick`, and `HuntsBySoundPart` treated
that recent timestamp as perception of the actor. The hostile scan then used
the actor's current position. A bare step followed by a quiet step onto felt
could therefore expose the quiet arrival. A recently noisy actor arriving from
another zone could be acquired there without a new local sound.

`Noise.Mark` now records the emission zone ID and X/Y with its tick, using the
actor's canonical placement. A mark made without valid placement removes old
spatial keys. `HuntsBySoundPart` admits a living contact only while that actor
still occupies the recorded location in its actual queried zone. Missing keys,
a wrong zone instance or a replaced canonical cell fail closed. Generic
`Noise.Recent` remains the temporal query and rejects negative windows, future
timestamps and arithmetic-overflow ages; its valid boundary is inclusive.

Quiet movement retains the prior stamp without moving its origin. This is
**bounded location memory, not continuous audibility**: quietly leaving and
returning to the same recorded cell within the window is intentionally allowed
to match that location again. No new mechanism scans or investigates an old
creature-noise location before first perception. An already acquired `KillGoal`
continues its existing finite search at its actual last observed position.

Production hearing duration remains **`Window=1`**. Fixture windows of 1 and 10
exercise provenance independently of the pending policy comparison; no wider
hearing rule or new quiet-travel balance is selected here. Existing clatter
location memory, living-prey priority and action costs are preserved. Fresh
audible prey still takes priority; a stale stamp at another location does not
suppress a committed clatter.

The new properties save with the entity. A legacy timestamp without spatial
keys still answers the generic time query but cannot locate living prey until
a new valid emission. Save round-trip controls cover both staying at the source
and moving quietly after restoration. Sounding-rod transaction rollback now
captures and restores every noise key, including prior key absence; a failed
strike cannot leave new coordinates or a zone behind under an old timestamp.

## Executed native checkpoints

The root ran these EditMode cases in the complete isolated Unity 6000.3.4f1
project at `/tmp/coo-design-verification-20261201/clone`. The compressed files
preserve the complete native XML, including case names and timestamps. These
overlapping selections are not additive coverage.

| Receipt | Native result | Interpretation |
|---|---:|---|
| `dl010-hearing-provenance-red-20261202.xml.gz` | 21 total: 12 fail, 9 pass | The unchanged production code fails the preregistered spatial, future-age and overflow expectations; fresh/quiet-only and rollback controls pass. |
| `dl010-hearing-provenance-green21-20261202.xml.gz` | 21 pass, 0 fail | First production repair passes the original focused selection. |
| `dl010-hearing-provenance-mutant-20261202.xml.gz` | 35 total: 18 fail, 17 pass | A compiled spatial-qualification mutant is rejected by the expanded location/zone/cache/search/provenance controls; this is not a compilation-failure kill. |
| `dl010-hearing-provenance-final-20261202.xml.gz` | 649 pass, 0 fail, 0 skipped/inconclusive | Restored production passes all 35 provenance cases plus the adjacent native selection below. |

The initial RED and GREEN contain 21 cases. Review added 14 boundary controls,
bringing the focused fixture to 35: quiet departure and return, unplaced marks,
same-ID distinct query zones, each absent source key at zero coordinates,
canonical-cell replacement, negative windows and exact expiry boundaries.
The clone-only mutant replaces `Noise.RecentAtCurrentCell(other, zone, Window)`
in `HuntsBySoundPart.TryPerceive` with `Noise.Recent(other, Window)`, retaining
the repaired `Noise.cs`. Thus the temporal checks remain active while spatial
qualification is bypassed. The return tests fail at the silent-departure check,
not because the intentional same-cell return is disallowed. Final restored
selection: 35 provenance, 480 hearing-phase, 23 sound-decoy, 23 hush-strip,
33 sounding-rod, 8 bare-floor sounding-rod, 35 upper-bestiary and 12 adversarial
upper-bestiary cases. The final XML spans `2026-12-02 15:15:52–15:16:18Z`; the
root confirmed native tests idle afterward. The outer transport reported false
while tests were still active; only the subsequently complete fresh XML counts.
This is selected regression coverage, not a full-suite result.

To reproduce, establish exclusive verification ownership, sync the complete
lab source and run `CavesOfOoo.Tests.DesignLabHearingProvenanceTests` in native
EditMode. The fixture uses `FiftyWorldFixture`, real movement/throw/AI rules and
`PartRoundTripHelper`; it does not replace hearing with a simulated model.
Root uses native `TestRunnerApi` with `runSynchronously=true`; these selections
contain no `UnityTest` cases. Complete fresh XML establishes the test result;
an outer tool transport status does not establish pass or failure.
No Unity run was performed in the owner's checkout.

## Review and remaining evidence

The delegated test author inspected `Noise`, `HuntsBySoundPart`, the hostile
cache, `KillGoal`, movement and sounding rollback before writing the expected
failures; root implemented and ran native checks. Additional review requested
the canonical-cell countercheck and clarified the allowed same-cell memory.
These agents share context and are not statistically independent or human
playtesters. Source inspection and regression results support this bounded
contract, not an overall design score.

R2 still needs an ordinary generated access benefit and a contrasting preferred
alternative. R3 still needs the hearing-duration policies compared under
ordinary pressure, with the spatial correction held constant. This receipt
does not establish an uncoached discovery, an ordinary journey, a fresh-process
Continue, human enjoyment or target-device performance. Any subsequent native
witness or after-only profile must retain its own setup and attribution limits.

## Native play and changed-path profile

`native-play.json` records generated-cave witness `5cddf273babe4eea8d3f09758530c3d4`:
8/8 named checks, zero errors, 71.92 seconds. This repeats the existing assisted
Classic start/approach/menu setup only to qualify changed hearing, then uses
native throw, wait, movement, recovery and same-process F5/F6. It is not the R2
objective comparison and does not re-open the accepted interface work.

`native-profile.json` records 63.57 seconds, 29,749 samples per marker; all six
recorders are valid and unwrapped. The clone-only patch holds aim for two30-second
periods separated by two cursor inputs, then captures ordinary throw/recovery
and reload. It adds the existing `COO.Turns.AI.TakeTurn` marker to the existing
profiler. The wrapper and marker list were restored after completion, as pinned
with the final production/test files in `source-parity.json`.

| Native marker | Mean | p95 | Maximum |
|---|---:|---:|---:|
| AI TakeTurn | 0.000080 ms | 0 ms | 0.779 ms |
| Zone renderer | 0.047 ms | 0.070 ms | 21.804 ms |
| Main thread | 2.133 ms | 5.500 ms | 761.308 ms |
| GC allocated per frame | 22,506 B | 18,849 B | 45,540,810 B |

The AI mean includes many zero-work aiming frames; it is not per-action cost.
This is an after-only OSXEditor observation with save/load, not a performance
gain or packaged benchmark. Aggregate spikes have no measured attribution.
The actual editor was observed stopped afterward, with no active trial or
restoration, no isolated save root, and its original clean SampleScene.
The later generated-objective instrument is separate unqualified work; its
compilation errors do not retroactively qualify or invalidate these earlier
completed native source receipts.

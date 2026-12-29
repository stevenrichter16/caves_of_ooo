# Local continuation: noise cannot follow a silent body change

Status: implemented and core-qualified locally, following `266217727`.
The question and prediction below were registered before tests/implementation.
No Unity or publication, per the owner's ongoing instruction.

The previous contact correction makes acquisition agree with pursuit, including
multi-cell bodies. Both now expose an older boundary: Noise records anchor/zone
but not the body's shape. A silent TryChangeFootprint can put a new edge in
hearing range while the anchor and timestamp still match. Prediction: an old
stamp will authorize that newly occupied contact without another noise event.

Probe a one-cell-to-three-cell change through the actual spatial API, alongside
fresh-noise, unchanged-body, quiet-return and legacy-save controls. If reproduced,
retain the emission's existing authored footprint string as part of its saved
provenance. A changed shape conservatively invalidates body contact until new
noise, just as silent anchor movement does. Returning to the exact earlier body
inside the window is bounded memory. A semantically equivalent but reformatted
shape may conservatively invalidate this short memory; no geometry parser or
new per-step strings are warranted. Old single-cell stamps remain usable; old
multi-cell stamps cannot establish unchanged body geometry.

Current spatial registration must still match the authored body. Missing or
stale registration fails closed. Extend transactional noise capture/restore to
include the new key and preserve its absence in old saves. Preserve hearing
windows, live-prey priority, item clatter memory and shared body contact rules.

Performance: reuse the existing immutable shape string, dictionary entries and
allocation-free occupied-cell query. No per-step collections or new shape text.
Check warmed allocations and the prior hearing/sounding/save regressions.
Native profiling and ordinary shape-changing play remain unavailable.

## Observed results

The initial 14-case core run produced 5 passes and 9 failures. The original
anchor-only stamp allowed silent expansion and stale registration to authorize
contact, could not distinguish legacy wide bodies, and had no body state to
clear or restore. The corrected version passed all 14 cases. A compiled
replacement with the original Noise source reproduced the exact 9 failures.
The restored final selection passed 418/418, no failures or skips. Selections
overlap; no full-suite claim.

Noise now retains its existing authored body string, verifies spatial registration
before locating a sound, and includes that key in transactional capture/restore.
Single-cell legacy stamps work without readers rewriting saves. Two warmed
1,000-iteration emission/query checks measured zero allocated bytes for ordinary
and wide bodies. These checks do not establish native performance.

Token-graph round trips preserve shape provenance, including the negative
changed-body case. The broader selection includes the existing real failed
sounding-rod transaction tests, which compare all string/integer properties.
No native save migration or fresh-process test is claimed for this addition.

[Raw receipts, exact runner and source hashes](evidence/2026-12-02-noise-body-provenance/README.md)
retain the initial failures, compiled mutation and restored final result.
The marked reviewer instructions were preserved. Remote head and issue #14
remain unchanged on recheck; no new reviewer guidance appeared. Independent
review, native compilation/play and ordinary shape-changing encounters remain
pending. No Unity tools were used and no publication occurred.

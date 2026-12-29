# Local continuation: cold-gallery content safety

Status: in progress. Baseline: `8cedd088c188108cc0daaab956fedd89bfb0ca86`.
The owner explicitly requested continued local work without Unity or pushing.
No Editor, native player, remote publication or main-checkout changes are part
of this continuation. The completed DL-010 evidence remains historical evidence.

## Registered question

Does the optional gallery decline malformed factory content before changing
terrain, relocating the native stalker or adding finite resources?

The first source hypothesis was a null Physics dereference. Reading the called
`ScraperPart.RimeElement` disproved it before tests: that helper already rejects
missing or detached Physics. Preserve that existing behavior as a control.
The unresolved seam is footprint validation: gallery planning assumes a single
new ice cell, but the new ice and bone guards do not explicitly reject spatial
footprints. ObjectCreated hooks can alter parts before the builder receives the
entity. Enlarged content could occupy protected ground outside its planned cell.
This remains a hypothesis until the production builder executes the cases.

Prediction: enlarged ice content will be admitted despite exceeding the planned
single-cell content budget. Missing Physics, claimed and detached content are
controls expected to refuse already; unchanged stock ice must still place.
Use the existing gallery fixture, real factory and BuildZone entry point.
Assert no new owners, terrain replacements, movement or reservations on refusal.
Do not alter hearing, geometry, ordinary ice yields or accepted UI guidance.

Budget: one focused reproduction and repair, meaningful negative controls,
a compiled guard-removal mutation, then the relevant adjacent core selection.
Use plain .NET with the repository's Unity stubs; record actual case names and
runtime. Native verification and ordinary gameplay remain unexecuted by request.
This is a correctness follow-up, not a new campaign or a balance improvement.

## Results

Initial gallery selection: 45 passed, four body-plan cases failed. The expanded
existing-source comparison: 46 passed, six failed. Missing/detached Physics and
custody controls passed without a change. The narrow shared body check then
passed 100 selected cases; a compiled always-true replacement reproduced the six
body-plan failures. The adjacent scraper and sound selection then passed 244/244.
The selection initially omitted two helper classes defined in native-dependent
test files; those build failures produced no test result. The runner now compiles
verbatim copies of those two test-only helpers, with source hashes recorded.

## Next registered probe: competing sounds

Exercise two native hunters at once through real throws. Predict that each
listener keeps its own bounded memory, hears only in its actual radius, and
prefers audible living prey independently. A later different clatter may replace
a remembered location; repeating the same landing must not refill an active
budget. Pacification acquired after hearing must keep control of the next turn.
Transfer those memories through the production save graph and check expiration.
Existing single-hunter tests do not establish these combined situations.

This is a bounded core correctness probe, not ordinary-play or balance evidence.
Do not change AI unless an asserted shared-rule violation is reproduced.

All seven new competing-sound cases passed against the unchanged hearing code.
Two hunters maintain separate budgets; only the listener within hearing of live
prey suppresses distraction; a different landing can replace memory, the same
landing does not refill it; subsequent pacification retains its turn priority.

Three whole-session cases also passed: active memory immediately after load,
memory at age 79, and expiry at age 80. The fixture uses a real scraper withdrawal,
a paid hush-strip step, a real bone throw and one hunter action. The saved graph
retains one RimeFlake, the spent source unit, the scraper, the ground Bone, both
different memory budgets, and the player's original noise location.

The same compressed production session graph was exported in process 62815 and
loaded in a separate process 62805; both explicit probes passed. This establishes
a plain .NET process boundary for this controlled graph, not native Continue,
boot-menu behavior, ordinary travel, human discovery or Unity serialization.
The fixture fixes hunter wandering and binds loaded brains to their restored
zone, as runtime activation does. No loaded memory, position or target is supplied.

The only production change is the one-cell body guard in ColdFeedingSiteBuilder.
Accepted hearing behavior, content yields and guidance are unchanged. Native
verification and independent review remain pending; no remote publication.

Final combined selection: 247 passed, zero failures/skips. The two explicit
process probes ran separately (one export and one import); their mechanics
overlap the whole-session tests and are not additional behavioral coverage.
Raw failures, build logs, selected files and runtime details are retained in
[the local receipt index](evidence/2026-12-02-local-followup/README.md).

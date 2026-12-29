# Local continuation: consistent body contact in perception

Status: implemented locally against checkpoint `56f4ee771` (remote baseline remains
`8cedd088c188108cc0daaab956fedd89bfb0ca86`). No Unity, native player or pushing.

Source finding: acquired pursuit uses `AIHelpers.TryGetVisibleTargetCell`, which
checks occupied body cells. New hostile acquisition and cached revalidation use
anchor distance and anchor line of sight instead. Clatter admission relies on
that acquisition query. Therefore the same nearby audible creature may be a
valid current pursuit contact but fail to suppress an idle hunter's distraction.

Prediction: with a large prey body in range and its anchor outside range, the
existing contact query succeeds while uncached and cached hostile acquisition
fail. A real Bone throw can then divert a hunter despite that audible contact.
Single-cell, quiet prey, removed prey, out-of-range bodies, ally and blocked-sight
controls must retain their existing behavior. A listener's body also needs a
consistent range rule for a landing; test it separately before changing it.

The proposed rule is the already implemented pursuit contact rule: perception
acts on occupied body cells, with the observer's existing sight/hearing policy.
Reuse the same query for acquisition and cache validation; avoid a second body
scan or new sense interface. No hearing-window changes or general AI tuning.
Inspect generated cold-site other-listener clearance if hearing admission changes.

Performance: the existing occupied-cell enumerators allocate no collections.
Keep the shared scratch creature list and preserve the single-cell fast case.
No new caches or per-turn LINQ. Plain .NET allocation checks can expose added
managed allocations, but native frame/turn profiling is explicitly unavailable.

Budget: one bounded core reproduction and narrow correction, paired controls,
compiled original-query mutation, relevant hearing/cache/pursuit regressions.
Changes remain local and native-unqualified. This is not an encounter-balance or
large-creature gameplay acceptance claim.

Evidence: [raw receipt index](evidence/2026-12-02-body-perception/README.md).

## Findings and implementation

The initial 11-case run had six intended failures plus one fixture error:
the two large test bodies overlapped. That invalid geometry is retained in the
raw receipt, not counted as a source defect. Corrected separated bodies and
expanded controls produced 12 meaningful failures / 8 passes.

The existing pursuit query now also governs hostile acquisition and cached
validation. Nearest hostile means nearest perceived occupied contact, preserving
the same iteration order for equal distances. A hidden anchor no longer hides
an exposed body, and an empty anchor hole no longer invents a target. Hearing
still requires a fresh correctly located noise stamp. The landing listener now
measures range from its occupied body to the landing cell. Generated cold-site
other-listener clearance already enumerates occupied body cells, so it needed
no change. Hearing windows and memory budgets are unchanged.

The repaired 20 cases passed. Two warmed managed-allocation checks also passed
for 2,000 actual acquisition/cache queries each, one with ordinary bodies and
one with larger bodies; both allocated zero measured bytes. This is not native
profiling or a frame-time claim.

A 398-case selection spanning hearing, provenance, cold sites, scraper work,
factions, ordinary pursuit, adversarial pursuit and upper bestiary passed with
zero skips. A compiled replacement with the original two query source files
yielded 386 passes and exactly the original 12 failures. Restored focused
qualification passed 22/22.

Six further real-scheduler cases passed: quiet/noisy large prey at hunter energy
0, 500 and 900. Paid throws and the actual scheduler select audible living prey
when present, while retaining useful clatter investigation when prey is quiet.
These are controlled core cases, not natural encounter probabilities.

The final original-query mutation failed 15 of 28 cases, adding the three noisy
scheduler failures to the original 12. Restored final combined source passed
404/404 with zero skips. Counts overlap; no full-suite claim.

## Review and limits

Self-review checked canonical membership, removed targets, empty anchor holes,
partial cover, nearest-contact ranking, legacy single-cell behavior, perception
cache revalidation and generation clearance. The fix removes duplicated anchor
logic rather than adding a new AI mode. Independent review is still pending.
The owner forbids Unity and publication; both remain unperformed. Native
profiling, ordinary large-body encounter play and target-device performance are
unverified. Silent shape changes at the same anchor are a separate provenance
question; these receipts do not establish that boundary.

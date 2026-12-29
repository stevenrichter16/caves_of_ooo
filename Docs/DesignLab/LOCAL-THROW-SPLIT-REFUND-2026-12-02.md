# Local question: pre-launch split refusal must preserve independent changes

Registered before reproduction against local `05b8e4194`. No Unity or publishing.
ThrowItemCommand.Extract registers an unconditional restoration of the source
stack count before RemoveOne. Clone initialization can run arbitrary Part code;
a source quantity change either returns to the later stale-source refusal or
throws before RemoveOne subtracts anything. Restoring the old count in either
case may erase a later addition or manufacture removed units.

Prediction: start with three daggers, independently add two or remove one during
clone initialization, then let the stale-source guard refuse or throw from that
callback. The resulting original stack should retain five or two units, with no
launched projectile, no duplicate authoritative item and no paid action. A
normal throw should split one and land one; an unchanged callback exception
should keep the original three. A forced origin change provides a normal refund
control after extraction. These are deliberate extension/failure stimuli, not
an ordinary-play frequency claim.

Reproduce first. Any correction must undo only this attempted extraction, respect
current source/Part/custody identity and conserve the produced unit. Do not
replace independent mutations with a whole-stack snapshot. Retain post-launch
commit semantics, nested-action claims, clay provenance and existing lifecycle
regressions. Avoid a broad stacking API rewrite without a separate need.

## Result — source/core correction, local only

The predicted defect reproduced. The initial seven-case run passed three
controls and failed all four independent-addition/removal cases. Expanded
checks also reproduced rewriting a rehomed StackerPart and losing quantity when
a clone initializer removed the clone's StackerPart. Reducing the original
three units to one was added as a fresh refusal boundary.

`StackerPart.RemoveOne` keeps its public signature and gains an internal
one-unit debit receipt. It validates the current source counter and clone
counter after initialization, sets the clone to one before debiting the source,
and records whether that debit actually happened. The throw's undo returns
only that detached unit to the same current source counter. It no longer
restores an old whole-stack quantity. Clay provenance is captured after
initialization and restored only when it still matches the expected split.
Post-launch sealing and effects are unchanged; no new serialized state.

Self-review found a second issue in the intermediate correction: when no debit
occurred, early-returning from undo left the carry movement penalty based on
the previous count. Three tests demonstrated actual 12 instead of expected
20, 8 or 4. The final undo refreshes the actual remaining carried quantity even
when it refunds nothing, checking that the captured inventory still belongs
to the current actor before writing its derived penalty.

| Receipt | Outcome | Scope |
| --- | --- | --- |
| `throw-split-red.xml` | 3 pass / 4 fail | Initial prediction on original source. |
| `throw-split-expanded-red.xml` | 4 pass / 6 fail | Malformed clone and rehomed counter. |
| `throw-split-green.xml` | 49 pass | First correction plus compatible throw/food cases. |
| `throw-split-compatible.xml` | 721 pass / 1 fixture failure | Invalid assumption that FireClay is throwable. |
| `throw-split-mutant.xml` | 5 pass / 8 fail | Original source pair, corrected clay fixture. |
| `throw-split-final.xml` | 722 pass | Intermediate snapshot before carry-penalty discovery. |
| `throw-split-penalty-red.xml` | 13 pass / 3 fail | Stale derived penalty in intermediate correction. |
| `throw-split-penalty-green.xml` | 55 pass | Final focused split/lifecycle/food checks. |
| `throw-split-penalty-mutant.xml` | 5 pass / 11 fail | Final 16 cases compiled against original source pair. |
| `throw-split-qualified.xml` | 725 pass, zero skips | Restored final source, compatible regression selection. |

Counts overlap and must not be added. The fire-clay check now exercises the
real one-unit split API, preserving total quantity and the two original-clay
provenance bits; it does not invent a throwing capability. Its earlier mistaken
test source and failure remain archived. An attempted wider build failed on
native fixture dependencies; no tests ran after that failed build.

## Evidence and limits

[Receipts, source hashes and reproduction](evidence/2026-12-02-throw-split-refund/README.md).
Final production-entry cases verify refused/unpaid action, inventory custody,
no ground duplicate, no projectile, retained independent quantity, normal
landing, exact refund after origin change and derived movement penalty.
They deliberately inject Part initialization faults, not ordinary encounter
frequencies. The receipt does not authorize recovery from arbitrary later
destruction, rehoming or independent mutation of the detached unit; identity
and custody guards decline such restoration.

Plain .NET only, with the existing disclosed API stubs and deterministic hash
substitutions. Native Editor/player tests, complete native throw lifecycle,
independent review, ordinary UI play and performance remain unverified for
this change. Two original lifecycle methods and ten quantity-refresh cases
requiring native fixtures/log assertions remain excluded in scratch only;
exact selections are archived. No native assertion is accepted by a fake
implementation. Original test files are unchanged.

Self-review traced initialization/debit/refund ordering, current Part identity,
zero-debit errors, clay provenance and action sealing. Remote head remained
`8cedd088c188108cc0daaab956fedd89bfb0ca86`; issue #14 still had 19 comments,
latest `7354075966`, with no new instructions. The marked reviewer section
remains byte-for-byte unchanged. Owner HEAD and all 87 previously captured
tracked file hashes matched; preexisting untracked entries were not revalidated.
No Unity or publication. Continue with bounded adjacent item-handling source
inspection; do not reopen the accepted interface or flagship demonstration.

# Field improvisation campaign evidence

Baseline: `b5f58389cf1c773697bff704eb7796f2b0123434`. All native execution used the complete isolated Unity 6000.3.4f1 copy, never the owner's working Editor. See [campaign](../../SECOND-CAMPAIGN.md), [independent review](../../FINAL-REVIEW.md), [final source parity](final-source-parity.json), and [owner checkpoint](owner-checkpoint.json).

## Correctness receipts

| Evidence | Result | Scope |
|---|---|---|
| `absorbent/final.xml` | 111 passed | 45 new absorption cases plus 66 existing cleanup/emergency controls; stubbed core execution |
| `sound/reader-format-01.xml` | 23 passed | Final clatter core cases, including legacy authored opt-out; overlaps earlier green runs |
| `native-tests/field-native-final-01.xml` | 169 passed, 0 failed, 1 explicit skip | Current gameplay and saved contract; skipped utility deliberately generates the golden file |
| `native-tests/field-native-regression-01.xml` | 383 passed, 1 failed | Throwing, pets, hush strips, custody and stacking; pre-existing `TonicPart.PreparedFood` identity defect |
| `native-tests/field-baseline-stack-01.xml` | 53 passed, same 1 failure | Narrow comparison restoring only the two baseline stack implementation files; not a full baseline checkout run |

Counts overlap and must not be added. Exact case names/messages are in full XML and `native-tests/case-inventory.json`. Initial REDs, compiled destructive mutants and compiler logs are retained in `absorbent/` and `sound/`. The full native suite was not run. Earlier Seasonal sequence failures remain outside this campaign.

The explicit contract generator ran once in the isolated copy. Its broad snapshot contained unrelated additions; only this campaign's two Parts and five sound-memory fields were imported. Final native contract checks pass against that scoped additive change.

## Native input and visual evidence

Every run's complete raw JSON report is retained. Screenshot paths inside reports identify the original disposable capture locations. `native-play/capture-selection.json` records all capture hashes and which PNGs were selected for the review branch. Redundant captures were omitted; retained images show distinct costs, failures, readers, aiming, crossing and recovery.

| Run folder under `native-play/` | Outcome |
|---|---|
| `01-immediate-reaction-failed` | 12/13; immediate movement prediction wrong; malformed bleed stimulus did not establish HP pressure |
| `02-field-complete` | 15/15, zero errors; corrected bleed and paid reaction wait; actual generated harvest/craft and controlled crossing |
| `03-cave-precondition-failed` | No hunter in twelve bounded depth6 zones; no cave gameplay credit |
| `04-ground-obstruction-failed` | Walkable compost intercepted the throw at the launch tile; hunter correctly approached the actual impact |
| `05-crossing-recheck-failed` | Ground throw/investigation/save passed; a crossing step failed without sufficient diagnostic state; cause unresolved |
| `06-natural-cave-complete` | 8/8, zero errors; naturally wandering stalker, real throw, two steps plus pickup, exact dagger recovered/equipped and saved |
| `07-field-final-complete` | 15/15, zero errors; actual Ground preview, five recorded one-cell/ten-tick crossing steps; earlier missed step did not reproduce |

The surface trial has disclosed approach transfers, controlled oil/bleeding, corridor walls and supplied hush strips/hunter. The cave trial transfers only the player into generated terrain; other creatures remain but are distant. It establishes transfer and retrieval, not superiority over walking away, contested pack attention, ordinary full-trip acquisition or encounter-frequency balance.

These are scripted native actions and agent screenshot observations. No human discovery/enjoyment evidence, standalone application restart, performance profile or target-device acceptance is claimed. Final Editor save-root, preferences, input and scene restoration are recorded separately in `native-play/final-editor-restoration.json`.

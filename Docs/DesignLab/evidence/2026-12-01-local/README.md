# Local evidence index

Source baseline: `386283b77a18dc2a5eac2ab0fc6aa323ccb7bdb4`. Final source
fingerprints: [owned-source-sha256.txt](owned-source-sha256.txt). Full case names,
results, counts and receipt hashes: [case-manifests.json](case-manifests.json).
Commands: [runtime-commands.md](runtime-commands.md); core source selection:
[core-tests.props](core-tests.props). Receipts in `raw/` are unchanged; text
compiler/Editor logs are losslessly gzip-compressed. Logs include earlier
compilation failures; each run's qualification below matters.

| Receipt | Cases / result | Interpretation |
|---|---|---|
| core-final-02.xml | 131 / 131 pass | Final selected core production cases, hash/stub limitations. |
| native-final-02.xml | 136 / 136 pass | Same 131 plus five causal cases, Unity 6000.3.4f1. |
| native-causal-01.xml | 5 / 5 pass | Separate first native causal run; overlaps final. |
| native-original-mutant-01.xml | 11 / 7 pass / 4 fail | Compiled original selector fails meaningful controls. |
| native-duplicated-01.xml | 49 / 44 pass / 5 fail | Deliberately duplicated selector comparison A. |
| native-shared-02.xml | 49 / 44 pass / 5 fail | Shared selector B: exact same full names and outcomes. |
| native-seasonal-isolated-01.xml | 5 / 5 pass | Exactly the five failed Seasonal names rerun together in isolation. |
| native-broad-01-leaves.xml | 155 / 150 pass / 5 fail | Earlier broader native run; same five Seasonal generation failures. |
| native-shared-01.xml | 0 | INVALID empty export; never a pass. |
| dl004-green-01.xml | stale cases | INVALID execution after failed build. |
| dl006-causal-01.xml | 134 / 129 pass / 5 fail | Core vent absent before interventions; native seed fixtures differ. |
| dl004-green-04.xml | 128 / 126 pass / 2 fail | Original ally cold prediction wrong: 25% innate resistance omitted. |
| dl002-red-01.xml | 11 / 7 pass / 4 fail | Two real hidden-station failures plus two wrong harness hauling routes. |
| dl002-fresh-01.xml | 72 / 71 pass / 1 fail | Fixture assumed forge had DestructiblePart; readiness guard used instead. |
| dl004-green-05/06.xml | 128 / 127 pass / 1 fail each | Positive-control fixture used nonexistent Cordage, then insufficient timber; corrected to real stock. |

Earlier green/core receipts are retained for chronology, not added to final
coverage. Two native-only first-access baseline cases passed in a separate MCP
job, but no durable case receipt was retained: exclude them from the accepted
case manifest. An initial MCP test initialization timeout ran no accepted cases.
`dl002-baseline-01.log.gz` is a shell startup failure before compilation, not a
native test result. Build-failed green-02/03 produced no accepted test execution.

The union of the final native selection and Seasonal fixture is 174 distinct
cases (136 + 38). These were not one passing combined run. All five Seasonal
failures occur during world fixture generation before the requested actions.
Their order/state dependence is unresolved; do not label the whole native suite
green, blame the production change, or assert a proven fixture-root-cause.

## Native Play

- `play/f47282690df947eeb162e3361c8fca27/`: failed before processing at the first
  snapshot because the recorder assumed a StatusEffectsPart existed. One image,
  incomplete report; preserved as a harness failure.
- `play/cde4030d73ba4e79ae0b1367bc3a0cf6/`: complete, eight checks pass, errors zero,
  six screenshots. Tick snapshots 10, 10, 20, 30, 40, 50. Real selected menu rows
  and four execution receipts observed; final output quantities asserted.
- `cleanup.json`: live post-teardown checks, matching source copies. Both attempts
  returned to Edit mode and restored save root/last-save preference.

The snapshots show a controlled room and supplied crafting stock. An equipped
Classic dagger remains. Popup host entry is scripted; navigation and confirmation
use native keyboard events. This does not establish unaided discovery, ordinary
acquisition, human comprehension or enjoyment.

## Artifact provenance

Production variants are saved as `MaterialProcessPlan.original.cs.txt`,
`.duplicated.cs.txt`, `.shared.cs.txt`; only the shared variant is committed as
production code. Old comparator/mutant raw leaf XML uses `<test-results>` around
native `ITestResultAdaptor.ToXml()` leaves. Later XML is the full native NUnit
root from the marker-guarded callback. No synthetic success cases were added.

`owned-source-sha256.txt` describes final source. Earlier receipts intentionally
precede documented test/harness corrections; they must not be treated as runs
of final source. Final source adds DL-007's two cases after the 134-case run;
this caused the final 131-core/136-native reruns. The later fixture-only addition
does not change the already-qualified Play runtime source or production helper.

Whitespace validation excludes raw XML: native stack traces contain trailing
spaces, preserved byte-for-byte to keep receipt fingerprints valid. Authored
source and documentation pass `git diff --cached --check` with that exclusion.

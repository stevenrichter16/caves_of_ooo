# DL-010 manual-run evidence

Baseline `c4f2b0b466a8b6701ba57bfe880aeef81f3cc4fe`; source changes and receipts
are in this commit. All execution below is **CORE-RUN** using the repository's
EditModeRunner and its declared Unity/presentation/hash stubs. No Unity, actual
UI, human trial, target-device or whole-campaign acceptance is claimed.

Raw XML, stdout, compiler logs and comparison scripts are preserved in
[`raw-receipts.tar.gz`](raw-receipts.tar.gz). Filenames in the table are archive
members. `raw-checksums.json` verifies every member; `case-inventory.json` exposes
case counts, classes and failed names without extraction. This packaging avoids
large connector uploads; receipt bytes are unchanged.

| Receipt | Observed result | Meaning |
|---|---|---|
| `baseline-red.xml` | 510 pass / 6 fail | Initial 480 phase probes, 23 sound controls, 13 initial guidance cases. |
| `guidance-red.xml` | 5 pass / 11 fail | Expanded guidance baseline; empty-stack fixture subsequently corrected. |
| `green.xml` | 518 pass / 1 fail | The malformed empty-stack fixture; retained rather than discarded. |
| `green-corrected.xml` | 519 pass / 0 fail | 480 phase probes + 23 sound controls + 16 corrected guidance cases. |
| `regression.xml` | 182 pass / 0 fail | Guidance, sound, absorbent/cleanup, hush, trajectory, Examine and UseGuide. |
| `mutation.xml` | 13 pass / 3 fail | Compiled removal of live payload/stack admission; payload, grenade and empty controls fail. |
| `restored.xml` | 16 pass / 0 fail | Ordinary source restored after mutant. |
| `final-fixture-baseline.xml` | 5 pass / 11 fail | Final test fixtures against all six original production/content files. |
| `final-restored.xml` | 16 pass / 0 fail | Ordinary source restored after corrected baseline comparison. |
| `final-simplified-core.xml` | 519 pass / 0 fail | Final display-only bandage correction; authored data unchanged. |
| `final-regression.xml` | 182 pass / 0 fail | Final source and final test fixture; same selected regression. |
| `rendered-baseline.xml` | 5 pass / 11 fail | Final reader-output assertion against original source. |
| `rendered-restored.xml` | 16 pass / 0 fail | Final source restored after the last baseline comparison. |

Counts overlap. A phase probe's passing assertion validates its measured raw-tick
contract, not a desirable hearing design. Compare `hearing-phases.csv` and
`hearing-summary.json`; values derive from actual `HEARING_PHASE` lines in the
baseline stdout and XML. Each policy gets the same four speeds, ten phase
offsets, four actions and at most three paid player waits. No RNG world or
ordinary encounter was generated for this experiment.

`source-and-environment.json` records source/runner hashes and .NET details.
`checksums.json` covers the archive and readable supporting files. XML embeds exact case names and failures;
the matching stdout and build logs remain. Historical initial compiler failures,
four selection failures and the runtime-configuration launch failure are retained.
They are tooling/fixture limits, not gameplay evidence. Package vulnerability
lookup was unavailable; compilation used the already available dependencies.

## Reproduce the accepted core checks

Use a fresh isolated runner copy; `COO_REPO` must name a complete lab checkout.
Copy `Tools/EditModeRunner` to a scratch directory and run from that directory.
`core-files.txt` is the final selected compilation list; DensityLootCensus and
SpreadHaulingSource supply dependencies and are excluded from this run's filter.

```sh
export COO_REPO=/absolute/path/to/lab-checkout
python3 select_tests.py $(cat "$COO_REPO/Docs/DesignLab/evidence/2026-12-02-dl010/core-files.txt")
python3 patch.py
dotnet build -nologo -v q
# Only continue if compilation succeeds.
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 --result=phase-and-guidance.xml --where 'class =~ /DesignLabHearingPhaseTests|DesignLabClatterGuidanceTests|DesignLabSoundDecoyTests/'
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 --result=regression.xml --where 'class !~ /DesignLabHearingPhaseTests|SpreadHaulingSourceTests|DensityLootCensusTests/'
```

The archived comparison scripts document the exact executed temporary
substitutions. They contain the original scratch paths: review/update paths
before reuse. Never run them in an owner's working checkout. Both restore the
selected original files/project in `finally`; neither touches Unity. The mutant
file is evidence outside Assets, not shipped gameplay source.

## Native and play gap

The Unity instance-selection call was rejected. Read-only project information
named `/private/tmp/coo-design-verification-20261201/clone`, but the Editor state
was stale and supplied no current execution evidence. No subsequent control or
clone sync was attempted. Next native run must verify the intended complete
copy again and compile current source before testing. Include ThrowLifecycleTests
(not runnable in this selected core environment), the new cases, relevant
existing suites, actual throw preview/full-reader rendering and ordinary play.
Do not treat the previous campaign's native receipts as current-source passes.

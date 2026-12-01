# Initial findings and experiment registration

Baseline: `608e2b088bd088307d8af740f754f91ae8248304`.
Date: December 1, 2026. These findings distinguish source inspection, executed
tool contracts and unexecuted gameplay hypotheses.

## DL-000: can our development runner accurately report failure?

### Registered before modification

Question: can the lab discover and correct a fault in its own evidence pipeline?

Source inspection found that `Tools/EditModeRunner/run.sh` disables shell exit
checking before running NUnit and finishes with a summary `grep`. It never
forwards the NUnit process's status. A worker returning failure while printing
the normal summary can therefore appear successful to a caller.

Hypothesis: controlled stand-ins for the patch step and `dotnet` will reproduce
this behavior in the actual tracked shell script. Preserving the worker status
should correct the contract while preserving passing runs, patch failures and
the script's existing build-failure status.

Scope: only shell exit propagation. No game behavior, test selection, NUnit
implementation, Unity tools, or production code will be simulated or certified.

Acceptance: a passing worker exits 0; failing workers retain their
nonzero status; patch failure remains nonzero; build failure remains 2.
Run the tests against baseline before modifying the script, then against the
change. Keep both raw receipts. Use a temporary copy of the actual shell script
and isolated PATH stand-ins; never overwrite an installed runtime.

Counter-checks: a passing worker must not become a failure; build and patch
errors must not accidentally be masked by the new exit handling. The second failure case
uses a different nonzero status and a summary, so a generic hardcoded 1 fails.

Evidence class: executed shell contract with controlled process stand-ins.
This is not production-C# execution. The source finding was already known when
these tests were authored, so this is confirmation, not a blind discovery test.

Budget: one small fix and one independent review; no broad runner redesign.
Even with this fix, callers must inspect fresh nonempty XML, compiler logs,
actual selected case identities, skips/inconclusives and the source revision.

### Observed result

The unchanged baseline failed two of five controlled cases: worker exit codes
1 and 70 both became script exit 0. Passing, patch-failure and build-failure
controls behaved as expected. The minimal fix captures the worker status
immediately and returns it after printing summaries. All five cases then passed.

Reproduce from the repository root:

```sh
python3 -m unittest discover -s Tools/DesignLab -p 'test_*.py' -v
```

Raw receipts: [before](evidence/DL-000-before.txt) and
[after](evidence/DL-000-after.txt). The status-70 case is a controlled nonzero
exit with a summary, not an operating-system crash or signal test.

Independent read-only review found no blocking code issues, reran the five
cases successfully and checked `sh -n Tools/EditModeRunner/run.sh`. Its wording
correction about the status-70 case is incorporated above. The baseline failure
is a mutation-resistance check: dropping status propagation reproduces the two
failures. This confirms only the bounded tooling fix. XML validation, zero-test
detection, source freshness and native/gameplay acceptance remain separate.

## Source-grounded candidate gameplay experiments

### DL-001: do material uses compose through explicit capabilities?

Observed: `MaterialFieldActions.ValidateSource` chooses its behavior using eleven
specific blueprint names. `BodyCoatingCleanupActions` separately requires
`PrismreedPith`, including during transaction revalidation. By contrast,
`GritMaterialPart` supplies a reusable explicit Part for a material's field use.

Hypothesis: a small, deliberately authored capability may let a useful second
material participate in existing cleaning/field actions without adding pairing
exceptions. This is not yet proof that the abstraction is worthwhile. First
identify a real second material, its different opportunity cost and why a player
would sometimes choose each. Mere name generality is insufficient.

Competing approaches: preserve the current explicit content; add one narrow
content adapter; introduce one bounded capability. Compare authoring cost,
player-visible choices, transaction safety and maintenance before selecting.

Fresh checks: an independently selected object with the declared capability,
an otherwise identical object lacking it, altered quantity/custody after menu
selection, replacement Part/effect, save/load, and a different location.
Fresh cases selected by a reviewer after implementation are stronger evidence
than cases disclosed to the implementing agent beforehand.

Do not infer capability from descriptive tags, material names, or lore. Preserve
source payment, exact effect identity, ownership, ordinary action routing,
failure diagnostics and existing options. Native/gameplay status: unrun.

One candidate for qualification is spending a `KnotflaxBandage` for body-coat
cleanup, sacrificing its existing bleeding treatment. The bandage's cleanup
permission would be new authored behavior; it is not supported merely because
the item is cloth. Compare medical scarcity with pith's existing brewing use.
Reject the extension if plentiful bandages simply erase pith's value. Keep the
first experiment limited to body cleanup; do not simultaneously generalize all
material field actions or treat already-sodden dressings as fresh absorbents.

### DL-002: enumerate meaningful alternatives using actual actions

Recommended first gameplay investigation after local execution preflight.

Observed: `Assets/Tests/EditMode/Gameplay/World/FiftyWorldFixture.cs` loads real
content and provides `Carry`, `Place`, `Actions`, `Choice`, `Act`, `CellMenu` and
`ChooseRow`. Its action helpers use production inventory command paths.
`GeneralScreeningTests` already covers real screening outputs and alternatives.

Hypothesis: a small bounded action explorer could reveal when different
material-processing choices are actually worthwhile under carrying capacity,
available tools, fuel, source placement and time constraints. It should query
real rows and execute real transactions, recording resulting state/costs.

Compare at least two situations where the preferred action can differ.
Record incomparable outcomes; do not invent a single utility weight and call it
fun. Hand-check small traces before widening search. Include denied actions,
late vetoes and changed source state. Existing screening behavior is baseline.

A static recipe graph is insufficient evidence: it omits action availability,
custody, access, work-tool requirements and stateful payloads. Native/gameplay
status: unrun. Use the core runner only within its documented honesty bounds.

A concrete starting question is what one `ReleasedExtractionTool` makes
possible. `MaterialProcesses.json` declares dismantling and reclamation paths;
the reclaimed metal can support further component and tool work. Inspect those
current definitions and the actual inventory before choosing a bounded supply
set. Compare retaining a usable tool, preserving components, and committing
material to a different useful preparation. Follow selected outputs into a real
use; several craftable outputs alone do not establish interesting decisions.

The existing `PackRecipeCatalog` already describes available recipe families.
The instrument must add verified reachable action traces and context-sensitive
alternatives beyond that catalog, not duplicate a list of recipes.

### DL-003: simplify and transfer a successful design

After an executed DL-001 or DL-002 result, ask an independent reviewer to remove
one rule, exception, duplicated representation or routine operation while
preserving the valuable player decisions. Predict the benefit before editing.
Run fresh conditions, relevant regressions and ordinary gameplay. Count extra
dependencies honestly; a one-rule proposal cannot hide new subsystems.

This is not permission to impose a framework without demonstrated need.

### DL-004: forecast when an emergency supply choice changes

An alternative first gameplay probe can use existing water, FireClay and
PrismreedPith. `EmergencyDousingActions` and `CombatSupplyDousingTests` already
establish water dousing with Wet and clay smothering without adding Wet.
`BodyCoatingCleanupActions` removes an eligible external coating; it does not
itself extinguish Burning or cure unrelated conditions. These are baseline
facts, not newly invented interactions.

Register a small scenario matrix: immediate fire followed by electricity,
immediate fire followed by cold, oil now with a known later ignition hazard,
and the same hazards under scarce water/clay/pith and future crafting needs.
Execute actual offered actions. Record damage, turns, quantities, residual
coating, Wet/Frozen and useful future options. Identify incomparable choices
instead of assigning an arbitrary total fun score.

The new claim is whether a bounded plan changes appropriately with observable
circumstances. If one supply always dominates, or the preferred plan requires
hidden player knowledge, reject or revise the encounter. Hold back a different
coating, ally target and unrelated ailment. Do not count existing single-action
tests as evidence of the full multi-step decision or its enjoyment.

### Stretch hypothesis: directed cryo gas

`DirectedAirPart` in `RouteWorkTools.cs` moves sufficiently thin transient gas
through visible unblocked cells; `GasCryoPart` and `FrozenEffect` could connect
this with extinguishing a damageable recipient. This is unexecuted and may be
infeasible in ordinary authored circumstances. Solid recipients can block the
required destination. First find an actual eligible cloud and nonblocking
recipient, then exercise normal gas dispatch. Cold damage could destroy the
object being rescued. Do not claim general machine cooling or ground freezing:
Frozen status, thermal state and tile ice are different mechanisms.

## Avoid stale or redundant premises

The selected main already contains extensive material, machine and cold-ground
work. The remembered reusable-water issue is a historical example, not evidence
of a current defect. Recent cold-ground ice, moss ignition, pith cleanup, oil
refueling and clay work must be inspected before proposing them as new work.

`Tools/EditModeRunner/select_tests.py --all` excludes test files that fail to
compile in the stubbed environment. Use explicit fixture manifests for lab
claims and never interpret a filtered result as all native tests passing.

## Evidence references

- `Tools/EditModeRunner/run.sh`, especially the command and final summaries.
- `Tools/EditModeRunner/select_tests.py`, selection/exclusion loop.
- `Tools/EditModeRunner/README.md`, environment and verification limits.
- `Assets/Scripts/Gameplay/Items/MaterialFieldActions.cs`, `ValidateSource`.
- `Assets/Scripts/Gameplay/Items/BodyCoatingCleanupActions.cs`, `Source` and `Current`.
- `Assets/Scripts/Gameplay/Items/GritMaterialPart.cs`, use, custody and payload checks.
- `Assets/Tests/EditMode/Gameplay/World/FiftyWorldFixture.cs`, production action helpers.

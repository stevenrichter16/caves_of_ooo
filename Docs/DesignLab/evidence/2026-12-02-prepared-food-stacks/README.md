# Local prepared-food stack evidence

Baseline `19118a221`; no Unity or publication. See [findings and limits](../../LOCAL-PREPARED-FOOD-STACKS-2026-12-02.md).

| Receipt | Result | Interpretation |
| --- | --- | --- |
| `food-stack-baseline.xml` | 74 pass / 1 fail | Existing stack suite reproduces PreparedFood omission. |
| `food-stack-red.xml` | 77 pass / 7 fail | Adds transfer, consumption, save and equivalent-food controls. |
| `food-stack-green.xml` | 84 pass | Corrected comparator; final menu/command consumption checks. |
| `food-stack-invalid-stale-assembly.xml` | INVALID | Accidentally executed after failed compilation; not qualification. |
| `food-stack-compatible.xml` | 538 pass | Corrected compatible regression selection. |
| `food-stack-mutant.xml` | 77 pass / 7 fail | Original comparator compiled; exact RED failure names. |
| `food-stack-final.xml` | 538 pass, zero skips | Restored production source after mutation. |

Counts overlap. Failed compile logs retain native-test dependencies and a missing
shared fixture helper. The two suites requiring native log assertions remain
excluded. `Stubs/ExistingBrewFlaskFixture.cs` contains only their original shared
input helper, copied verbatim and pinned by `food-stack-fixture-extraction.json`.
No native assertion is silently accepted. Deliberately differing saved flags
establish preservation behavior, not an ordinary-recipe collision frequency.

## Reproduce

Extract the archive into scratch. Set `COO_REPO` to this complete source checkout.
Use the recorded SDK and cached dependencies; no packages/binaries are archived.

```sh
python3 patch.py
dotnet restore EditModeRunner.csproj --configfile NuGet.Config
dotnet build EditModeRunner.csproj --no-restore -p:UseSharedCompilation=false -nodeReuse:false
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 \
  --where "$(cat food-stack-core-selection.txt)" --result=reproduced.xml
```

Run tests only after a successful build. To reproduce the mutation, replace the
project with `food-stack-mutant.csproj.txt`, rebuild, and select
`class =~ /GameAuditStackIdentity|DesignLabPreparedFoodStackTests/`. Expect seven
failures. Restore the normal archived project afterward. Manifest hashes pin
all raw members and changed sources. Stub/hash limits remain unchanged; this
is not native seed parity, playtesting or independent review.

## Later throw-delivery extension

A separate `delivery-throw-receipts.tar.gz` and manifest pin the later test
snapshot without replacing the original 538-case evidence. `delivery-throw-
compatible.xml` passes 39 cases: 11 food cases plus 28 unchanged compatible
ThrowLifecycle cases. Two native-fixture-dependent save cases are omitted only
in the scratch copy; exact names and hashes are in `delivery-throw-selection.json`.
The initial failed compile is retained. The original comparator mutation fails
9/86 focused cases; the restored final selection passes 568/568 without skips.
Use `delivery-throw-final-selection.txt` for that final runner selection. The two
new tests execute real throws, target healing, spent quantity and food recovery
after saved-inventory reconstruction. No native lifecycle result is claimed.

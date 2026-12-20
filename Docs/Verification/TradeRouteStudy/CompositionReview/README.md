# Trade composition review evidence

[Review and recommendations](../../../DesignLab/TRADE-ROUTE-REVIEW.md) · [Probe source](Review.cs.txt) · [Opening stock by seed](opening.csv) · [Runner limits](../../../../Tools/EditModeRunner/README.md)

18 December 2026 · Local checkout with concurrent edits · .NET 10.0.5 · No editor

These probes exercise the current game's systems independently. The proposed shipment ledger, route scheduler and new NPC roles do not exist yet. A successful test invocation means the observations ran to completion. The resulting numbers are a baseline for detecting hazards, not desired behavior for a future implementation.

## What was measured

**Opening stock.** Each of the study's 32 seeds used a fresh generated map, with the study's explicit tick-zero shop upkeep. We counted ordinary units at Sill's provisioner, Cinderhold's smith, Quillhold's scribe and Tally's merchant. The CSV's salt column is Tally's stock. These totals exclude special lots. Applying eligibility checks could reduce available stock further. No carriers were dispatched.

**Seed 64.** The probe sets Sill's wallet to 100, performs a real deferred 12-dram debit into a modeled escrow field, calls the existing zone restock routine at ticks 300 and 301, then refunds via a deferred credit. The separate worker case uses a synthetic creature tagged Villagers with two drams, no shop and none of the current local-work exclusions. Pickup validation uses a real pale salt item on the worker's square before and after a reservation. Roster registration uses the same porter after nine ticks in the turn manager.

```text
Sill Provisioner seed 64. initial 100 drams, 3 oil.
Booked 88 escrow 12
Restock at 300 wallet 88 escrow 12
Restock at 301 wallet 100 escrow 12
Refund 112 escrow 0
Free salt pickup valid True
Marked salt pickup valid False (BlockedByRule) That box is reserved for a delivery.
After removal pickup valid True
Synthetic Villagers creature, unrecognized work role, 2 -> 100
Roster remove/add 900 -> 0
```

**Generation order.** Each row below used a new process on seed 64 and the same study map setup, which already creates one test porter. The extra case creates one additional porter without placing it. The early case resolves Gantry's merchant before Quillhold's scribe. Only the starting order changes.

```text
baseline  merchant 2271 stock: PalimpsestSealTrinket(1), InkVial(5), GrimoireCopy(1), Codex04(1), MendingRiteGrimoire(1), WardGleamGrimoire(1)
extra  merchant 2272 stock: PalimpsestSealTrinket(1), InkVial(5), GrimoireCopy(1), Codex04(1), PurifyWaterGrimoire(1), MendingRiteGrimoire(1)
early  merchant 4654 stock: PalimpsestSealTrinket(1), InkVial(5), GrimoireCopy(1), Codex04(1), WardGleamGrimoire(1), WateringGrimoire(1)
repeat  merchant 2271 stock: PalimpsestSealTrinket(1), InkVial(5), GrimoireCopy(1), Codex04(1), MendingRiteGrimoire(1), WardGleamGrimoire(1)
```

## Repeat the observations

From the repository root, run the following in a shell. It builds in a new temporary directory. The final comparisons check repeatability and opening-stock parity with this review. A later content or generation change may legitimately update those results.

```sh
set -eu
export COO_REPO="$PWD" COO_QUIET=1
unset STUDY_SEEDS
runner="$COO_REPO/Tools/EditModeRunner"
study="$COO_REPO/Tools/TradeRouteStudy"
evidence="$COO_REPO/Docs/Verification/TradeRouteStudy/CompositionReview"
out=$(mktemp -d "${TMPDIR:-/tmp}/ooo-trade-review.XXXXXXXX")
echo "Output in $out"
cd "$out"
cp -R "$runner/Stubs" "$runner/Program.cs" "$runner/EditModeRunner.csproj" "$runner/patch.py" .
cp "$study/RouteStudy.cs" "$study/Dispatch.cs" .
cp "$evidence/Review.cs.txt" Review.cs
cat > tests.props <<'PROPS'
<Project><ItemGroup>
<Compile Include="$(RepoRoot)/Assets/Tests/EditMode/Gameplay/World/DensityLootCensusTests.cs" />
<Compile Include="RouteStudy.cs;Dispatch.cs;Review.cs" />
</ItemGroup></Project>
PROPS
python3 patch.py
dotnet build -nologo -v q > build.log 2>&1 || { tail -30 build.log; exit 1; }
run_trade_review_case() {
    dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 --result="$1.xml" \
        --where "class == CavesOfOoo.Tests.RouteStudyTests and method == $1" > "$1.log" || { tail -35 "$1.log"; exit 1; }
}
run_trade_review_case ReviewComposition
cat checks.txt
for kind in baseline extra early repeat; do
    export EARLY_TOWN=0 EXTRA_PORTER=0
    if [ "$kind" = extra ]; then export EXTRA_PORTER=1; fi
    if [ "$kind" = early ]; then export EARLY_TOWN=1; fi
    run_trade_review_case ReviewGeneration
    cp generation.txt "scribe-$kind.txt"
    echo "$kind"
    cat "scribe-$kind.txt"
done
run_trade_review_case Opening
cmp scribe-baseline.txt scribe-repeat.txt
cmp opening.csv "$evidence/opening.csv"
```

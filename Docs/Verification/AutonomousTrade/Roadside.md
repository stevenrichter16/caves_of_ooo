# Roadside trade and local cargo

20 December 2026. Trade 35–40 and C16 use the worker's current journey, wallet and physical goods. Visits are optional. [The C15 comparison](Cargo.md#c15--no-advantage-for-the-tested-goods-only-contract) keeps automatic intertown freight on foot. The repair market is exercised in the local commercial yard.

## Try a stop

1. Watch a carrier pass through an unprotected surface area. Leave the walk open. Set down a camp box beside it and put supplies directly in the box. Keep the box unlocked. A dropped kit has no counter.
2. Press **C** beside the standing box and select **Offer roadside**. Choose a service and its price. Each posting allows one use over the next two days. A second service needs its own posting. The host may leave. A passing worker still needs the right duty, a reason to stop, access, time and enough personal money.
3. Inspect the box for its most recent receipt, outstanding prices and refusals. Choose **withdraw roadside** to end a posting. Withdrawal leaves earlier payments intact. A closed, moved or expired site does no work. Packing, moving and replacing a fixture cannot renew its old authorization.

| What to offer | What a passing worker can use |
|---|---|
| Meal | A hurt traveler can eat one eligible serving, for example dried meat. A named guest has priority over the general offer. |
| Water | A parched traveler can take one charge from a waterskin. The skin stays in the box. |
| Bed | Weave a bedroll from three knotflax cord. Set it down beside the box on an accessible walking square. After dark the worker can rest if already there. Occupancy, other creatures and a private owner can prevent use. No right to enter another room is granted. |
| Dressing | Keep one sodden field dressing in the box and operate a camp bench beside it. The worker must reach both. One dressing treats active bleeding and ordinary poison. |
| Timber | Put at least two sound salvaged timber together in the box. Keep the producing camp bench operational beside it. The worker buys two lengths for personal stores. |
| Return load | Make a camp guard frame from three salvaged timber. Set it near the box, assign it from the box and cover the pickup square. Offer one knotflax cord to a returning or empty carrier. The offer does not grant the carrier access to other contents. |

The free and normal prices are viable. The third price is deliberately expensive so that the host can see a refusal. The standard visitor accepts at most one dram for a serving, drink, bed or cord and two for a dressing or the two boards. The host receives a transfer only on use. The payer and payee settle in the same transaction as the supplies, effect, reservation and receipt. A watch assignment may limit visits to meals.

## What was checked

**35. Independent stop.** [The generated-route test](../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Roadside.cs) looks for open legal ground beside Nell's actual return walk. It invokes Set down for the box and bench, puts four boards into the box, posts the price, moves the player underground and uses Continue. With seed 64 and the captured editor addresses, the box stood at (76,10) and bench at (75,9) beside (77,11) in `Overworld.13.9.0`. The worker carried home two boards and two of the four drams earned on the circuit. At five drams or after withdrawal, all four boards stayed put and the worker kept all four drams. In every run the Sill and Quillhold customers each got a paid job. An existing empty-road control and Ressa's independent Peat Works service remain separate.

**36. Independent actions.** [The hospitality tests](../../../Assets/Tests/EditMode/Gameplay/World/Travel/RoadsideTests.cs) save between a free serving, a paid drink and paid overnight use. The bed uses a physical reservation. A guest sleeps to its own dawn without advancing the global clock. Continue preserves its wake time. Denying the bed leaves the drink and serving intact. Refusing the final debit rolls back each service independently, including the seat or treatment. A named serving and a second posting on the same duty cannot double-charge the visitor.

**37. Physical pickup.** [The pickup tests](../../../Assets/Tests/EditMode/Gameplay/World/Travel/RoadsideTests.Pickup.cs) close the bench, change grade, move or lock the box, remove stock, cancel access and limit the buyer's purse after an earlier paid meal. The worker continues. Destroying the seller's box during a staged split leaves the original four on the ground once. Losing the worker leaves all four in the original box. A relock or refused payment also reverses the split.

**38. Treatment.** The carried dressing's Apply action and the paid bench remove the same pair of active conditions. The traveler spends one ordinary opportunity. A closed bench leaves the dressing and both purse balances untouched. The equipment case below separately checks a working mechanic, tool, materials and sponsor permission.

**39. Working drainage.** [The loaded-route test](../../../Assets/Tests/EditMode/Gameplay/Economy/CommercialOrderTests.Roadside.cs) uses the C15 yard, a real order for twenty boards and a porter permitted to change the walk. The player's hand pump moves twelve units of bog mire from (74,10) to (74,8). A nearby witness records the change. The next routing decision checks the actual surface and takes a two-step shortcut. Pumping the stock back first preserves the detour. The original buyer accepts the order and the worker earns two in each case. This measures a local physical improvement with an observer. No offscreen road knowledge or drainage contract is assumed.

**40. Guarded return.** The visitor checks room, weight, remaining support, present duty and deadline, exact assignment and the frame's reach at contact. A late, full or outbound worker cannot take the extra load. Release, breakage or replacement of the assigned frame stops the transfer. A separate guard actively serving a road patrol cannot substitute for this assignment.

**C16. Local competition.** Only a yard commissioning runner work exposes the repair offer. Provide a working camp bench, a box, one salvaged timber and one knotflax cord. The authorized mechanic supplies a working hatchet. A three-dram bench plus two for labor beats an eight-dram self-supplied quote. A four-dram competitor wins outright. With no working tool the worker declines. A closed shop or canceled and reposted offer refunds the old escrow and leaves the fault. Refusing the outer payment restores both materials, equipment and grant. After successful work the next commercial departure proceeds with the workshop locked. This comparison uses one authorized mechanic with two sources of materials. It creates no intertown sled route.

## Build both pieces of equipment

A fresh Sumphold public cargo crate can be reinforced where it stands. For an independent light box, look for a camp bench in Tinker stock or a provisioner's workshop supplies when available. Use **Set down** on suitable wild ground. Building a public freight box is separate from setting down a private camp box.

1. Carry eight sound salvaged timber and four knotflax cord. Use **C** on the bench and choose **Build light freight box** at a clear adjacent square. A single action produces a 12 lb empty shell, with two entries and 16 lb of payload. The player construction recipe uses twelve pounds of material for the twelve-pound shell. The public box has no lock or private reservation.
2. At the working bench or a forge, use the ordinary iron spike component recipe with two salvaged timber and two cord to make a six-pound sled.
3. On the carried sled or accessible public box, pay one timber and one cord per load frame tier. Fit timber guards for two timber, then iron facing with one choir-iron ore at a working forge. Each step adds two pounds. Check the preview for redundant frames and overlapping guards. A light box stops at 28 lb even with two frame tiers. A 24 lb Sumphold shell reaches 36 and 48 lb.
4. Choose **Fit sled beneath**. When objects share a square, use **Everything here** to select the box or sled. Load, haul and release the box. Unload to the box's own limit before recovering the sled. A carried hatchet, one salvaged timber and one cord can repair broken runners.

[Construction tests](../../../Assets/Tests/EditMode/Gameplay/Inventory/ExternalCargoBuildTests.cs) use actual set-down, world-menu, forge, fitting, goods and recovery commands. A changed stack, blocked ground, shut bench or refused action leaves no shell and spends no materials. In the successful case the two-tier frame stayed on the ten-pound recovered sled. The two-tier guards and sixteen boards stayed with the box. The preview identified when another frame or guard would be redundant.

## Repeat the checks

These results use the [standalone EditMode runner](../../../Tools/EditModeRunner/README.md), .NET 10.0.5 and one NUnit worker. The broad run replays [400 captured Unity surface seed inputs](34/editor-addresses.csv) using the address substitution in [network.py](../../../Tools/TradeRouteStudy/network.py). It still runs outside Unity. Native editor results are tracked separately.

| Selection | Result |
|---|---|
| Normal runner, 41 roadside and six construction checks | [47 passed](35-40/roadside.xml) |
| Captured addresses, cargo and roadside selections including Peat Works, hand pump, watch assignment, beds, care and road reports | [505 passed](35-40/controls.txt) |
| Captured addresses, original opening and continuation without a stop on 64, 2026 and 938721 | [3 passed](35-40/empty-road.xml) |

The normal runner missed a MawToad at (13,19) on seed 65 in two pre-existing pump checks. The same two failed on an isolated archive of `c1435edc6` with the original scripts, test sources and content, 57/59. The captured addresses restored both cases. The broad log includes warnings for four optional loot tables absent from the isolated pump fixture. Both UI-dependent methods below were omitted only from temporary runner copies. All repository tests are intact.

From the repository root, use a disposable directory. Set `COO_ADDRESSES=1` before setup for the 505-case and empty-road runs. Leave it unset for the focused checks.

```sh
export COO_REPO="$PWD" COO_DIAGNOSTICS=1
work=$(mktemp -d)
cp -R Tools/EditModeRunner/{EditModeRunner.csproj,Stubs,Program.cs,patch.py} "$work/"
cp Docs/Verification/AutonomousTrade/35-40/cases.props "$work/tests.props"
cd "$work"
python3 - <<'PY'
import csv, os
from pathlib import Path
root = Path(os.environ['COO_REPO'])
for name, method in [
    ('CargoSledTests', 'PileNamesNoFreightCostUntilTheTravelerSelectsTheLoadRatherThanTheSled'),
    ('PeatWorksStillRecoveryTests', 'RequiredLoadingGuardHoldsTheSamePaidOrderAcrossReloadUntilRestored'),
]:
    path = root / 'Assets/Tests/EditMode/Gameplay/World' / (name + '.cs')
    code = path.read_text()
    start = code.rindex('        [Test]', 0, code.index('void ' + method + '('))
    end = code.index('\n        }', code.index('void ' + method + '(')) + 10
    Path(path.name).write_text(code[:start] + code[end:])
if os.environ.get('COO_ADDRESSES') == '1':
    rows = root / 'Docs/Verification/AutonomousTrade/34/editor-addresses.csv'
    table = dict(csv.reader(rows.read_text().splitlines()))
    assert len(table) == 400
    cases = ''.join(f'case "{k}":return {int(v)};' for k, v in sorted(table.items()))
    stub = Path('Stubs/StableHash.cs')
    hook = 'if (s == null) return 0;'
    stub.write_text(stub.read_text().replace(hook, hook + ' switch(s){' + cases + '}'))
PY
python3 patch.py
dotnet build
runner=bin/Debug/net8.0/EditModeRunner.dll
if [ "${COO_ADDRESSES:-0}" = 1 ]; then
    dotnet "$runner" --workers=1 --where 'test =~ /Roadside|PeatWorks|DirectLiquidPumpTests|WayReportsTests|RoadWearTests|FieldSiteAssignmentTests|BedReservationLoadTests|DensityPlayerBedTests|TravelCareTests|AnActualBlow|ExternalCargo|PublicCargoStorage|CargoSledTests|DragRulesTests|HaulableContentTests|CargoRouteTests/' --result=controls.xml
    dotnet "$runner" --workers=1 --where 'method == RealOpeningStartsUnderwayAndKeepsTheSameDebitThroughContinue' --result=empty-road.xml
else
    dotnet "$runner" --workers=1 --where 'test =~ /RoadsideTests|RoadsideRunner|RoadsideDrainage|RoadsideOnGenerated|ExternalCargoBuildTests/' --result=roadside.xml
fi
```

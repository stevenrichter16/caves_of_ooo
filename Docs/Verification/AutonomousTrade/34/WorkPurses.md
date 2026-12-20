# 34 · Finite work purses during zone restock

On seed 64, Gantry's equipment buyer had 64 drams for two sets of case and torch work. Calling the ordinary zone restock raised that budget to 100. An unpaid village guard with three drams also received a top-up to 100. Both controls failed before the correction.

[Restock eligibility](../../../../Assets/Scripts/Gameplay/Economy/TraderRestockSystem.cs) now checks the saved role on a nonmerchant actor before inspecting purse, stock or barter. Production workers, field customers and guards join the existing exclusions for porters, shipment accounts and workers paid from escrow. Authored traders retain their stock and purse rules. The fix works before the first payment and after loading without a migration. It prevents future top-ups and leaves any prior excess in place.

[The account tests](../../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Purses.cs) exercise the real zone-entry restock function. They call it at founding, after a round of all six services with a watch, after loading that session and after the second round. The holder list is rebuilt from saved jobs. The tests compare drams, salt and restock stamps for workers, suppliers and customers. The equipment buyer’s balance goes from 64 to 32 to zero. A separate player sale to a merchant preserves ordinary trader and village restocking while an unpaid guard and porter receive nothing.

| Standalone NUnitLite run | Passed | Failed |
|---|---:|---:|
| Ordinary generator before correction | 36 | 2 |
| Ordinary generator after correction | 38 | 0 |
| [Editor surface identifiers](editor-addresses.csv) after correction | 38 | 0 |

The selection combines the two new cases with all WorkEscrowTests, UsefulTraderRestockTests and UsefulTraderRestockAdversarialTests. Both profiles use the private .NET runner. The replay uses the same surface mapping as [the network study](CounterSpace.md). These checks exercise gameplay and save code without a Unity scene.

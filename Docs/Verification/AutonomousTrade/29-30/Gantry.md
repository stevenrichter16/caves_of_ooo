# 29–30 · Gantry repair and lighting

[Ten isolated edit-mode tests passed](tests.log). [GantryTradeTests](../../../../Assets/Tests/EditMode/Gameplay/Economy/GantryTradeTests.cs) use generated seed 64 and the real world clock. The player remains below Sill. Both a two-service start and a shared Sill–Quillhold start run for 30 days, including a save on day two. A further three days verify that finishing the customer’s allotment closes both purchase requests.

| Run | Spikes delivered and used | Oil delivered and used at Gantry | Cases unlocked | Torch fuel added | Customer spent |
|---|---|---|---|---|---|
| Two services | 15 | 15 | 15 | 375 | 480 |
| With Sill–Quillhold | 15 | 15 | 15 | 375 | 480 |

[Opening assembly](../../../../Assets/Scripts/Gameplay/Economy/TradeFounding.Gantry.cs) draws only the documented shortfall. Cinderhold’s smith starts with three spikes including the two protected ones. Sill has five eligible oils for both trades before the first reservation. A dedicated oil-only line starts with four. Quillhold shares Sill’s physical porter and loading square. The openings are at tick 0 for Quillhold, 3,000 for Cinderhold and 14,500 for Sill–Gantry, repeating every 24,000 ticks. An earlier 6,000-tick Gantry window found the porter still working.

[Production](../../../../Assets/Scripts/Gameplay/Economy/LocalRecipe.cs) checks a real anvil, retained hammer and one 3 lb recovered iron blank per spike against the existing cold-dressing recipe. The blank costs 8 and labor costs 2. The exchange pays 10 plus a 2-dram wage. Oil costs 18 plus 2. Gantry’s [equipment buyer](../../../../Assets/Scripts/Gameplay/Economy/FieldEquipmentOrderPart.cs) receives one finite opening purse, one broken case per repair and actual unlit torches. The repair uses the field-case bill. The resulting unlocked container and the refueled torch remain in that customer’s inventory. Each charge commits with the exact component and work. Failure after staging restores the cash, equipment, counters and stock. No case breaks again to manufacture demand.

**Contention control** uses trial prices, with landed costs of 10 and 8. Beginning with zero at the counter, a separate walk-in repair consumes a fixture-supplied spike and earns ten from the customer. A fresh oil request waits for the older affordable spike, then gets the next payment. The third payment again reaches the waiting spike. Reverse registration and shift the windows, then repeat after Continue. Removing the available spike lets the oil through. A separate shared-shelf control gives the older order priority over the last free Sill unit.

The long-run opening check fits 100 oil batches in 200 lb under the oil worker’s 210 lb strength limit. Fifty ink batches use 150 lb, fifty blanks and a retained hammer use 166 lb, and the fifty-round customer carries 125 lb. This verifies the starting loads only. The 30-day tests demonstrate finite paid trade. They do not establish a renewable source, year-long financing or eligibility on every seed.

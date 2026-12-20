# 34 · Counter space and blocked approaches

## Standalone first week

The shipping budget is 50 rounds. Running `python3 -B Tools/TradeRouteStudy/network.py --rounds 50` enrolls 32 worlds and advances seven days with the player underground. [Unstaffed](counter-roster-absent.csv) and [staffed](counter-roster-watches.csv) runs each delivered on 188 of 192 service and seed pairs. Thirty seeds delivered on all six lines. The other two delivered on four. Each run recorded 657 deliveries and 657 returns. No combined drams were lost or created. Thirty worlds booked three watches each. Two lacked an eligible oil-road approach.

| Service | Worlds with a delivery | Deliveries in the first week |
|---|---:|---:|
| Sill to Quillhold | 30 | 120 |
| Cinderhold to Gantry | 32 | 127 |
| Sill to Gantry | 30 | 90 |
| Sill to Tally | 32 | 128 |
| Tally to Wellmeet | 32 | 96 |
| Tally to Marrowstye | 32 | 96 |

The 32-world census includes the new farmer and innkeeper choices. Wellmeet filled every salt position before the final well keeper fallback was added. The [earlier census](counter-space-absent.csv) shows 648 deliveries. Nine additional deliveries came from serving Wellmeet on seed 16. They comprise three more ration sales, three salt returns and three preservation deliveries.

[Focused checks](counter-roster.txt) exercise [real counters and fresh games](../../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Workspace.cs). The 100-day fixtures spend actual inputs, check protected stock and custody, count each accepted shipment and each downstream use, and compare total drams including escrow after every round. Five other fixtures use ordinary player placement and 50 funded rounds with watches. Enrollment preserves the active zone and spawn cell. A week on the gameplay clock checks that every eligible service makes its first delivery. These tests do not exercise rendering or interactive turn input.

## Wellmeet

On standalone seed 9 the quartermaster occupies (60,4). Tent walls, a villager and a crate leave just (61,4) available for a carrier. The salt-pan worker cannot simultaneously stand there. The [local placement query](../../../../Assets/Scripts/Gameplay/Economy/TradeFounding.Markets.cs) excludes both legs of a proposed road and every previously published road. It checks for a second stance before publishing. The merchant at (55,19) can handle the exchange. The quartermaster keeps the same room and retail stock.

On standalone seed 16 the quartermaster and merchant share six exposed tiles inside town. [The earlier control](salt-hold.log) rejected every exposed tile and neither counter could be reached. The farmer has a safe approach, accepts barter and can retain space for a salt-pan worker. The [new control](salt-options.txt) rechecks both rejected approaches and completes 50 exchanges without consuming any of the farmer’s planting seed. The final eligible counter is a well keeper who also takes barter. A failed search leaves no published salt road, opening allocation or worker at a rejected shop.

## Cinderhold

Standalone seed 13 has seven free squares around the smith. The original workshop refusal came from a full 150 lb shelf. Strength allows 210 lb, but the separate inventory limit remains binding. The shop already had a tradeable 16 lb warhammer.

When the merchant cannot admit the first spike due to weight, [Gantry founding](../../../../Assets/Scripts/Gameplay/Economy/TradeFounding.Gantry.cs) can issue an available hammer to the [anvil worker](../../../../Assets/Scripts/Gameplay/Economy/LocalSupplyPart.cs) in the workshop transaction. This replaces the normal opening tool. A reserved or special tool is ineligible. At tick 1 the worker must perform the first paid job, consuming one of the 50 iron blanks and earning ten drams. The two protected spikes remain. No extra export spike is granted. Attempting to use a protected tool, attempting an overweight batch or withdrawing the assignment leaves the shelf, participants and room unchanged.

## Sill

The provisioner has no completely safe escape to any Sill boundary on standalone seeds 10 and 20. Sill–Quillhold and Sill–Gantry both hold for exposure on 10 and for no walk on 20. These are the four blocked oil services in the table. Both oil services require the provisioner. The [ration service](../../../../Assets/Scripts/Gameplay/Economy/TradeFounding.South.cs) can make a separate contract at founding with a drams merchant or innkeeper if the primary approach has no walk or includes exposure. Only the selected counter can receive the one-unit opening budget. The alternate must have a confirmed round trip and a place for the curer. The curer then sells physical meat to that shop at ordinary prices. This choice cannot redirect accepted freight or transfer the provisioner's property.

## Replay with Unity terrain inputs

Unity Mono can generate different hazards and obstructions for the same world seed. The following measurements use the standalone runner with [400 captured editor surface identifiers](editor-addresses.csv). Other hash inputs stay with the ordinary runner. Native enrollment must evaluate both legs anew. These are targeted cases selected for differences and prior holds. They cannot estimate the prevalence of failures in new games.

```sh
python3 -B Tools/TradeRouteStudy/network.py --rounds 50 --seeds 7,718,11,20,16,13,10 \
  --unity-addresses Docs/Verification/AutonomousTrade/34/editor-addresses.csv
```

The [unstaffed replay](replay-roster-absent.csv) and [staffed replay](replay-roster-watches.csv) each reached 36 of 42 service and seed pairs with 124 deliveries and returns. All six lines delivered on 7, 718, 13 and 10. The two oil services stayed on hold for danger on both 16 and 20. On 11, Tally received one ration without a safe onward trip. The next shipment could not replace an unconsumed one.

| Editor input seed | Farm or shop finding | Observed behavior |
|---|---|---|
| 20 | Provisioner’s route had six exposed visits. The merchant had no walk. The innkeeper had a clear 203-step walk and two spare stances. | The innkeeper and a paid meat curer kept all three southern services working. |
| 16 and 13 | Neither regular Wellmeet counter had a safe route. The farmer had a safe outward walk of 173 and 204 steps respectively, plus a clear return. | Both completed the exchange and supplied the preservation job. |
| 7 and 718 | The first three candidate shops had exposed approaches. The well keeper could be reached in 274 and 223 steps respectively with safe returns. | All six services completed 50 funded trips apiece in the long trials. |
| 11 | The quartermaster, merchant, farmer and well keeper routes had three, four, one and six exposed visits respectively. | A stricter search disallowing exposure found no alternative to those counters. The exchange held for danger and no dependent preservation job was enrolled. |

The [initial editor probe](editor-counter-options.csv) and [additional replay probe](well-counter-options.csv) measure counter state, loaded and returning walk, legal exits, spare crew space and possible opening stock. Each probe ran before the corresponding alternative was enabled. To repeat the inspection with current enrollment, copy [TradeCounterProbe.cs](../../../../Tools/TradeRouteStudy/TradeCounterProbe.cs) beside the TradeFoundingTests source in a disposable project. Set `STUDY_SEEDS=7,718,11` and `STUDY_OPTIONS` to a writable CSV path. Run `CavesOfOoo.Tests.TradeFoundingTests.CounterOptions` on one worker. It materializes every inspectable corridor zone and measures options around any already placed actors. Those actors can change which stances remain free. Use the network or long tests to measure actual deliveries.

The [100-day trials](replay-counter-jobs.txt) cover the innkeeper and farmer. The [water tests](../../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Water.cs) place the player on a legal square beside the actual well keeper at opening and after 50 exchanges, open the authored dialogue and preview a waterskin, liquid flask and water tonic in barter. The offer is cleared each time. No water is purchased. The tests preserve all initially available non-cargo stock by object and quantity, waterskin charges, conversation identity and the initially visible choices. The ordinary profile uses the regular salt counter on those seeds, while the replay reaches the well keeper. Both profiles also run the existing purification suite. See [ordinary results](water-ordinary.txt) and [replay results](water-replay.txt). No blueprint, water script or dialogue was changed.

# 47–49 · Passage, shortcuts and road signs

[Ten checks passed](tests.log) in the isolated edit-mode runner. The suite covers six [ground and sight checks](../../../../Assets/Tests/EditMode/Gameplay/World/Travel/RoadWearTests.cs), two [freight circuits](../../../../Assets/Tests/EditMode/Gameplay/Economy/FirstFreightCircuitTests.Shortcuts.cs) and both [Gantry service rollbacks](../../../../Assets/Tests/EditMode/Gameplay/Economy/GantryTradeTests.cs). The runner filter is in the log. These tests exercise gameplay and the cell readout. They do not exercise an editor or rendered scene.

## 47 · Each step belongs to its traveler

[RoadWearPart](../../../../Assets/Scripts/Gameplay/World/Travel/RoadWearPart.cs) is an optional world component. A completed journey step adds three units on eligible ground, up to twelve. The same step replayed, a blocked attempt and the opening cell add nothing. A second walker can add wear at the same address. The mover, work ID, paid step sequence and tick guard against replay. The check uses the worker's actual ground cell after relocation. A cart contributes the leader's footprint once.

Wear loses one unit per regional weather season. At capacity, expired traces make room for new passage. A full recent history can skip new cosmetic records. The save holds at most 8,192 ground records, 2,048 travelers and 512 signs. It carries the next cleanup time across Continue. Reading an address never refreshes it. Movement, crossing permissions, reservations, wages and item transfers use their ordinary owners with wear enabled or disabled.

## 48 · A shorter walk needs two receipts

[ShortcutBookPart](../../../../Assets/Scripts/Gameplay/World/Travel/ShortcutBookPart.cs) can be installed independently of road wear. Each candidate keeps its direction, original endpoints, road ID and revision. A shorter continuous path needs distinct completed loaded duties on the same revision. The seed 64 test delivered three real shipments and walked empty returns. A replay, Continue and a prior revision could not manufacture the second receipt. After confirmation the service preferred the shorter walk. Blocking it left the old road usable. Both wear settings passed.

The book accepts up to 64 walks of 4,096 addresses each. An authorized detour must have been found and walked before the book can record it. A shorter occupied-cell haul would require separate validation for the cargo body. The book promotes foot routes only.

## 49 · Local evidence

Repeated genuine crossings can leave a stone waymark. A paid meal, successful catch repair and public firsthand report of a fallen traveler can leave crumbs, metal filings and a cairn respectively. The evidence stores the originating actor and cause. Refused or rolled back services leave no trace. Ground checks reject planted, built, protected, marked, owned or occupied item sites. Crumbs last one season, other signs four.

The [cell readout](../../../../Assets/Scripts/Gameplay/Look/CellStatusReadout.cs) discloses eligible visible ground only. It does not reveal remote travel, the actor's identity or the contract. Neither marks nor shortcuts create a player observation, unlock terrain or modify its physics.

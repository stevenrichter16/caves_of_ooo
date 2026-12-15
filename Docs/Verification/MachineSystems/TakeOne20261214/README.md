# Taking one piece at Cinderhold

The traveler could carry three more pounds. Two pieces of dried meat weighed four pounds together. On the former release, the floor and crate each refused the whole lot. Dropping a pound of fire clay let the traveler pick up both. With **Take one**, they could keep the clay and bring one ration. G still collected the whole stack when it fit. With room for both, C on the food also offered the deliberate single-unit choice.

| Situation | What happened |
| --- | --- |
| Floor pile at (64,8) | G opened the pickup list. Selecting the meat and pressing 1 put one piece in the pack at tick 4300. Original stack 2707 stayed on the ground with one piece. |
| Open salvage crate 18295 at (65,7) | On separate copies of the same tick-4290 save, the pointer button and the virtual controller’s X took exactly one piece. The other remained in the crate. The pack went from 19/22 to 21/22 lb. |
| Fresh Continue | The carried piece and the original remainder kept their separate identities and locations. Eating the carried ration at tick 4310 left its mate in the original source. The crate branch ended at 36/40 HP. |
| Single stack underfoot | With room for only one, G opened the choice. Cancel left tick and custody unchanged. With room for both, G moved the original two-piece stack immediately. |

## Coverage

489 focused native checks passed. The catalog tests exercised all **282** eligible authored stacks on the floor and in an ordinary crate, with mass, labels, value, ownership and real remainder checks. The 320 named stack templates also included one currency, 17 with individual contents, charges or active effects, 12 indivisible through the existing split rules and eight with reserved identity or quest triggers. Coins continue through the purse, while special freight and recipe escrow retain their own access rules. Four loose unsellable reagents keep their trade restriction after pickup. Legacy stacks with different unit weights stay separate. Cases also exercised interrupted transfers, stale location, locked storage, clay provenance, normal merging and rollback.

One action cost ten ticks on this traveler. The alternative of dropping clay and taking both came from the matched previous-release playtest. Native Mac play on Apple M5 used the usual game controls with a virtual keyboard, mouse and gamepad. The screenshot captures show the actual game menu. This was a functional check, with no frame-rate or long-run performance measurement. Nearby combat could change HP between matched runs. A copied current traveler loaded and saved again with 705 drams, 32 carried entries and the same sword effects. All four original save files matched their starting hashes.

[Ground choice](ground.png) · [Crate choice](crate.png) · [Carried piece after Continue](carried.png) · [Machine-readable receipt](receipt.json)

## Next everyday action

In another branch an unread God Recipe Book offered Read in the pack. The same book at the traveler’s feet offered Take and Examine. Picking it up and reading it taught recipes at tick 4320. The earned book-on-ground checkpoint at tick 4300, two failing native cases and the design review are in the local TakeOne20261214 verification run. Reading a ground book remains open.

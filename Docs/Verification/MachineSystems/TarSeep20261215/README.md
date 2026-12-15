# December 15 · Lighting the surface or the seep

What can I recover from a tar seep, and what will catch if I touch it with my torch? Fourteen regular steps from the earned cave return put the traveler at 26,8 on Overworld.12.3.1. The seep east held 95 oil. Two partly filled flasks correctly blocked mixing. A lit torch was in the pack. The two menus disagreed about what the same attempt would cost.

## The comparison

All ignition branches continued the same tick 9540 save at 27/42 HP. No torch, fuel, coating or terrain was supplied for these runs.

* Before the change, C produced smoke and embers without a torch debit. The corresponding pack action cost one fuel. A separate item row named the seep and showed 42.0000076 fuel. Direct heat really did set the seep itself alight.
* Keep both targets. One turns the coating to smoke and embers. The other starts a fire on the object. A traveler who wants a short burn can now choose the surface in either menu and see the price. Simply combining the rows would remove the choice. Giving away the surface action would bypass the existing field cost.
* Afterward both routes to the surface went from 42 to 41 fuel in one action at tick 9550. Continue kept three turns of embers and two of smoke. The seep itself was unlit. Direct ignition from either menu also spent one fuel and one action. Continue showed the burning seep with the slippery layer still present. Each branch retained 95 drawable oil and the same HP. Back left tick 9540 and all checked quantities intact.
* A separate trip poured the one remaining measure of cold-proofing west. At 9550 the empty flask could collect oil. C and the flask independently filled that same flask with twelve oil at 9560. Only the selected seep fell to 83. The other flask still held its one measure. After Continue the saved quantities agreed and the ground remained slippery. On the lower level, 35 steps to 75,19 brought the traveler to brine. Neither menu offered ignition there.

## Common rule and limits

One exact carried or equipped flame, one fuel and one action. Round the label and keep full precision for validation. Use the same adjacent, visible surface reaction check everywhere, including whether cold would absorb the spark. A blocking object can coexist with a reachable coating. The coating and the object still use their own physical reactions. Drawing from a natural source and igniting a coating have different consequences. This check makes no promise about depletion, later fire spread, dousing or the fate of a separate poured puddle.

Seven expected failures and 34 passing controls preceded the change. Two older grouped-menu assertions expected the former free ground option. Updated both the label and the payment expectation while preserving the receiver and unused-striker checks. Independent review found a further rollback case. An unrelated two-unit burn during a rejected action was restored by mistake. The isolated failing case expected 18 and saw 20. Refund only the staged debit. The final 570 focused Unity EditMode tests passed in 24.7 seconds on Apple M5. They include all 30 registered liquid definitions plus ice, a lit Wickrush candle, the exact last fuel unit, a blocked square, stale and switched sources, a removed layer, cold and undisclosed surfaces. The candle was tested natively only.

Independent design, source and recorded-play reviews completed. The screenshots are private GameBootstrap captures. The pack text remains small. Following the rollback-only correction the private player repeated surface lighting through C and a fresh Continue. An isolated traveler copy retained tick 24337, zone, position, HP 11/43, drams, 32 carried entries and checked temper effects. Four production hashes matched. No full regression, Intel, Deck or public build claim. Logs and checkpoints are in `~/coo-verification/runs/TarSeep20261215`.

Next time two verbs seem redundant, compare the changed world state and the exact payment before merging either one.

[C now names the surface and the seep separately. Either choice costs one fuel.](01-seep.png) · [The carried torch offers the same choice and previews embers and smoke.](02-torch.png) · [After Continue, the surface has embers and smoke. The seep still holds 95 oil.](03-surface.png) · [In the other run the seep itself is burning, with slippery oil on the ground.](04-ablaze.png) · [A separate fill took 12 oil. After Continue, 83 remained and the ground was slippery.](05-draw.png)

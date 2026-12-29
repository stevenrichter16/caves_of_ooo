from note import *
from hashlib import sha256
assert list(records('red').values()).count('Failed')==7
assert list(records('guardred').values()).count('Failed')==1
assert list(records('final').values()).count('Failed')==2
suite=records('full')
assert len(suite)==570 and set(suite.values())=={'Passed'}
assert 'Final private build paid and continued' in (p/'pin-final.log').read_text()
assert 'both fill 12/12 and leave 83' in (p/'pin-final.log').read_text()
compat=json.loads((p/'last-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
record(['01-seep','02-torch','03-surface','04-ablaze','05-draw'],
"""# December 15 · Lighting the surface or the seep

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

Independent design, source and recorded-play reviews completed. The screenshots are private GameBootstrap captures. The pack text remains small. Following the rollback-only correction the private player repeated surface lighting through C and a fresh Continue. An isolated traveler copy retained tick 24337, zone, position, HP 11/43, drams, 32 carried entries and checked temper effects. Four production hashes matched. No full regression, Intel, Deck or public build claim. Logs and checkpoints are in `~/coo-verification/runs/HaulRequirements20261215`.

Next time two verbs seem redundant, compare the changed world state and the exact payment before merging either one.""",
"""## December 15 · One price for a spark on the oil

At the cave seep, the same flame now costs one fuel from C or the pack. Lighting the coating and lighting the seep remain separate. Drawing twelve oil by either route left 83. Fresh Continues retained each result. 570 focused passes, independent reviews and a private traveler-copy check. Public Mac stays at 88e44dbb4.""",
"""## December 15 · Keep the layer and its source distinct

The torch and Wickrush candle use the same visible surface check and exact one-fuel expense from the pack or the world. The quoted source, receiver and prepayment amount are checked again. A refused attempt refunds its own debit. A natural pool's drawable stock is distinct from its coating and its own thermal state.""",
"""## December 15 · Choose what catches at a seep

A traveler at a tar seep can collect finite oil, ignite the coating for smoke and embers, or set the seep itself alight. C and the carried item agree on payment for the chosen target. The separate brine approach offered no ignition.""",
"""At the upper cave anchor near 51,7, compare the visible anchor with a carried knotflax cord. Both levels have been visited. The traveler has only one of the two cords. Check the missing quantity, the actual connection, where the second cord comes from and whether a safe refusal explains the next step. Avoid repeating the ordinary stair journey.""",
"""December 15 · One price for lighting the same ground""",
"""Lighting an oil film from C used to cost less than doing it from the pack. Both now charge one fuel. The menu distinguishes embers on the surface from a burning seep. Separately, both ways of drawing oil filled the same flask and left the same 83 measures after Continue.""")

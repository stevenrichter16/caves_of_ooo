# Sumphold households and incoming damage · December 17, 2026

## What changed

Walking through the cutters’ house, it was hard to distinguish adults from children or tell who had a job. An exclamation mark sat above a small gray letter. At the records shelter both scribes looked identical. On the west edge of the map three damage numbers shared one style even when one of them meant the traveler had been hit.

* Sumphold now has 13 additional figures. A red sash and ledger mark the quartermaster. An apron distinguishes the innkeeper. The elders, children, scribes and local merchants have two looks per role, ordinary villagers have three, and the panicked villager raises both hands. The existing traveling merchant keeps the road pack. The resident’s saved identity selects variations, so moving and renaming do not change the outfit. Different people can still draw the same look.
* The same art feeds standing, movement, attack and hurt poses and the small Examine portrait. The specific quest pose needs the matching villager appearance, conversation and beacon. A custom visual still wins. No quest flag was changed.
* Woven motifs on interior stone and cloth on the actual doorposts help distinguish the three houses. These decorations take no extra space. Crates, barrels, seats, beds, the shrine, the oven and lanterns have clearer silhouettes. The lantern follows its light source. No crate art depends on contents or a lock, and chests keep their disguise.
* In the pixel view, damage to the traveler has red backing, gold corners and a matching pointer. Damage to others stays dark. This uses the recipient in the existing floating number event. Damage amounts, rolls, visibility and mechanics stay unchanged.

## Matched Mac screenshots

| Scene | Before | After | Look for |
| --- | --- | --- | --- |
| Cutters’ house at dusk, 15,8 | [Before](house-before.png) | [After](house-after.png) | Continue at the same doorway, same residents |
| Records shelter, 68,7 | [Before](books-before.png) | [After](books-after.png) | Quill, open book and violet hangings |
| Service house, 39,7 | [Before](shop-before.png) | [After](shop-after.png) | Two different villagers beside the merchant |
| Oven, 47,11 | [Before](oven-before.png) | [After](oven-after.png) | Recessed mouth, brick arch and flue |
| Eastern slip, 66,18 | [Before](case-before.png) | [After](case-after.png) | Reinforced crate beside the boat |
| West edge at dawn, 1,12 | [Before](hit-before.png) | [After](hit-after.png) | Damage above the traveler while the snakes also take damage |

## Verification

- Used private version 8 saves on world 2. Continued at Sumphold’s landing at 18,15, game time 6720. Walked through the west house, service house, oven lane and records shelter, down the eastern slip and back west to 1,12. Repeated the inputs in the original and updated native Mac players. Shots are unedited 1440 × 900 game captures. Residents can take different steps. The matched views of the west house use a separate Continue at 6820 for a tighter match.
- In the first playtest the door cloth vanished as the traveler stepped into the opening. The brick beside the door was still visible but its neighbor had dropped into fog. The cloth now follows the visible end alone. The two villagers in the service house also wore identical wraps, which prompted the braided apron variation.
- Two sari-snakes were placed at 0,11 and 0,13 in a separate private save. With the traveler at 1,12, walked northwest and southwest into them. The paired screenshots capture the second exchange. The earlier hit cost 4 HP. The new view separates a 1 HP bite from simultaneous damage to the snakes. The log also recorded 3 HP of bleeding. Finished the encounter and walked east. This capture comes from the doorway build before the final villager and doorway refinements. A further run of the same encounter in the final build left the player unharmed after the opening exchanges. Saved at 2,12 with 35 HP and two corpses. This was a controlled fight with ordinary attacks and effects, not a claim of wild spawn frequency or equal rolls.
- Tested at walking zoom and closer in changing light. No terrain generation, navigation, interaction, combat logic, save format or rectangular pool changes. This is an isolated Mac verification build. The personal save and public app were left alone.
- The first broad run caught two old sharing assumptions for beds and chairs on the Sella map. The override now requires a visible native furnishing on stone on the Sella map. The generic furniture tests were kept intact. Walked west from Cutbank to the southern room, checked the bed at 47,19 and chair at 55,19 and opened Examine. A fresh process also continued the private post-fight save at time 8690 with 35 HP and both snake corpses.
- The first focused run had 27 failures in 58 cases. The implementation then passed 58 of 58. Two new doorway cases first failed. Walking the route exposed the threshold and same-coat issues, then native tests reproduced both (3 failures in 10 cases). The expanded regression run passed 1,560 cases with zero failures in Unity 6000.3.4f1. Three cases were inconclusive and one was skipped because the allocation counter missed the positive control.
- The Mac build completed with four warnings and no errors after correcting an art identifier. On Apple M5 the original walk logged 192 environment draws (10.50 ms mean, 19.20 ms peak). The last walk logged 236 draws (9.96 ms mean, 21.87 ms peak). They mixed different amounts of partial redraw, and tests ran during the second walk. This measures the environment renderer only. It establishes neither a frame rate nor a speedup.

## Next look

On one trip a moving peat cutter’s quest mark overlapped a crate one cell north. The marker still needs collision checks against scenery and other readouts. This pass checked two fighters against the traveler at the west edge. Larger groups and the north and east edges remain open. The new household figures are local to Sumphold. Regional clothes and the other settlements still need individual passes.

# Break or harvest?

On the east side of a fallen beam in the Grovelands, a tree offers **Chop for timber (3)** and **Break**. Does breaking it also give wood? The old menu left that question unanswered. The new hint says **Strike once per turn. Breaking it gives no timber.** The choice stays on the same screen. It makes sense to clear a path without tools, walk around the obstacle or use a hatchet when the wood matters.

[Tree](01-tree.png) · [Berry bush](02-bush.png) · [Loaded crate](03-crate.png) · [Hitching post](04-post.png)

## What the traveler tried

Private Mac GameBootstrap, with movement, C, direction, highlight, cancel, action, save and fresh Continue. Each comparison began from the same archived visit as its alternative.

| Situation | What happened |
| --- | --- |
| Tree 4898 at (29,2) in Overworld.2.6.0, one timber in the pack and a previously supplied hatchet | Cancel kept 3610 and 30/30. One Break left 29/30 at 3620. Continue and another 18 actions cleared the tree at 3800. A fresh Continue showed grass and one timber total. |
| Same tree, choose Chop | At 3620 the square was grass and the traveler had the original timber plus three more. Continue kept both stacks. |
| Berry bush 2116 in Overworld.10.11.0 | Break warned that the harvest would be lost. Cancel left the bush at 6/6 at 4330. Harvest yielded three berries at 4340. Continue kept all three and the bush was gone. |
| Crate 2120 in a separate visit to the same area | The hint never named its contents. Back kept the crate intact at 4320. One Break left its original item 2121 on the ground at (11,20). Continue kept that item there at 4330. |
| Hitching post 17563 in Overworld.12.9.0 | C explained that it might take several hits. Examining and leaving it alone kept 4490. Two steps west reached (19,15) at 4510. |

The earlier build took 17 actions to break this tree. The new visit took 19. Showing a fixed number of hits would be misleading. The workshop visit had previously supplied equipment and increased health. No crate contents, berries or timber were added for the comparison.

## Coverage and limits

The Break row reads the current Parts. It does not roll damage, inspect container contents, change turn costs or change a saved field. The existing camp box menu retains its own wording. Tests enumerate trees, dead trees, berry bushes, dry brush and saltbriar, plus twelve breakable container blueprints. They cover empty and stocked containers, protected objects, walls with different wreckage rules, hidden and depleted harvests, changed products, and load with and without a hatchet.

The initial narrow run had 26 missing hints and 90 controls passing. All 116 passed after the change. The broader run passed 580 of 580. The independent design review favored a consequence beside the existing action. Source review found no blocker in the shipped families. A separate gameplay reviewer checked the four readable warnings, both tree branches and the spill. Berry destruction and hidden sources were covered by native tests. The lesson for other destructive actions is to say what will be lost before the first irreversible step.

A private copy of the current traveler retained tick 24337, Overworld.16.2.0 (73,8), 11/43 HP, 705 drams, 32 carried entries and three temper effects after Continue and saving. The four production save and backup hashes matched. Private Apple silicon player only. The build reported four warnings and zero errors. No full regression, public package or Intel run. Raw evidence is under ~/coo-verification/runs/BreakPreview20261215, including red.xml, green.xml, final.xml, treecompare.log, treeend.log, breakfield.log, roadside.log and trip-save-compatibility.json. Gallery sheet 75.

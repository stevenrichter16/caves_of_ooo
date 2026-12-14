# Ward oil for Sill or the Quiet’s Door

Sill’s elder had a real piece of paper and an instruction to find ingredients in the caves. The paper contained no recipe. A traveler with the paper, lamp oil, fire-moss and pale-salt could stand beside Sill’s alchemy still and still have no way to make the promised portion. The warden already accepted a bought portion. Kelmra already accepted three portions in place of fighting the snakes.

## Finding the ingredients and making a choice

On an isolated copy of an existing traveler, the elder handed over the paper. Nerrel Ternfold sold two lamp oil for 25 drams, and Brinna Reedfall had a prepared ward oil for 11. The traveler already carried two fire-moss. A natural ore cache at (77,4), one level below the (11,15) atlas square, held pale-salt and salt-bearing sweepings. The traveler took only the pale-salt and returned to Sill. Finding the cache used read-only saved coordinates. Nothing was granted to the character. These prices and locations describe this trip.

At Sill’s working still, one lamp oil, one fire-moss and one pale-salt made one portion. The existing paper and the second moss and lamp oil remained in the pack. The new portion stacked with the one bought earlier. The C menu and Crafting → Recipes → Alchemy supplies each produced the same result from tick 27757, taking one action to tick 27767. The crafting screen stayed open and showed the spent salt as missing. Continue kept both portions. This traveler already knew the full recipe book. Reading an old single-recipe sheet on a character who lacks the lesson is covered by native tests.

![Required station and ingredient quantities](recipe.png)

![The still offers the ready recipe beside Brew](still.png)

### One portion for Sill

From the same two-portion checkpoint, the traveler brought the oil and the paper to Sill’s warden. He accepted one portion to repair the watch lantern. Fresh Continue retained one ward oil and the same paper (90469). In the saved settlement, the original VillageLantern went from Fouled to StableRepair. The original post (52884) remained at (5,10). On returning to the post, Examine showed its ordinary lamp description. The warden’s confirmation and the saved repair were verified. An improved inspection of the post is a separate follow-up.

### Three portions for Kelmra

On an alternate trip from the two-portion checkpoint, Tally’s Silven Rosset sold the third for 12 drams. Kelmra at the Quiet’s Door confirmed “you carry 3 of 3.” The traveler delivered them with 34/43 HP and 657 drams. The salt was already spent, and one ordinary lamp oil, one fire-moss and the original paper remained. The portions had stacked, so individual manufactured and purchased identities cannot be assigned to the portion kept in Sill.

In the earlier runtime, the turn immediately after talking had not yet elapsed. Chat showed an empty checkbox after Kelmra took all three portions and offered to abandon the job. Taking that option lost the delivery and its report reward. The delivery receipt now follows the saved payment fact. Talking to the giver again explains when the player can report. Stale conversation choices are rechecked before taking goods or charging for an alternative. A later ordinary repair remains possible after reporting.

A fresh Continue from the original paid checkpoint on the corrected build showed the checked delivery immediately. One ordinary wait made the report available. Kelmra awarded 1,600 XP. The traveler rose from level four to five and retained 657 drams. After a second Continue the report and reward were gone from her dialogue. No snake kills were needed for this outcome.

![Kelmra acknowledges a delivery made before the update](delivery.png)

![The reward after one ordinary turn](report.png)

## Verification

- Native Mac player on Apple M5, using GameBootstrap and ordinary keys in a separate save directory. Load, menus, travel, purchases, crafting, both handovers and the report were played. Preparing one portion takes one action. An installed portable still is covered by native tests. The field visit used the fixed Sill still.
- 455 targeted native checks passed. Earlier failing tests reproduced the missing recipe, its placement in the station menu, and stale dialogue after a completed payment. Cases cover an earlier paper and lamp-oil stack, incomplete ingredients, payload custody, station visibility and readiness, competing delivery choices, and ordinary repair after a job is reported.
- Compared the current traveler before and after Continue and a new save in isolation. The traveler retained tick 24337, 11/43 HP, 705 drams, 32 carried entries and all three sword effects. Each of the four production save files still matched its starting SHA-256. The full runtime regression and a full playthrough of the other settlements’ concerned NPCs are outside this check.
- Local evidence, including native screen captures, actions, input and output identities, independent checkpoints and compatibility receipts, is in `~/coo-verification/runs/WardOil20261214`. Unity results are in `~/coo-verification/runs/SumpholdPeatFuel20261213/ward-final.xml`.

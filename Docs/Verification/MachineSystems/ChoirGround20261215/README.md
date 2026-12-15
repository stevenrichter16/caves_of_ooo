# What will this vein cost me?

December 15, 2026 · The Grovelands and the Stump

One step from a choir iron vein, with a sari-snake behind the traveler, **Harvest** offered no warning. Examine said the Choir's law applied and mentioned alternate sources of iron. It did not say whether digging would cost money, access or standing.

## The decision

Would a traveler who values standing still want this particular seam? A newcomer needs to know there is a cost. A returning traveler may take the ore anyway, while someone with iron already in the pack can walk past. The existing alternatives remain in Examine. A confirmation would add a step to every dig. Keeping the advice only in the longer description would leave the immediate choice unexplained.

Highlighting Harvest on a visible mineral vein now says **Digging here costs 15 standing with the Rot Choir** when that is the actual cost. Examine gives the same warning. The number follows the current standing floor. At −195, the loss is five. At −200 the warning says standing is already at its lowest. The dig is still recorded there, without the old false message that standing worsened. Nothing reveals other locations or unseen deposits.

[The action](cost.png) · [Examine and alternatives](examine.png) · [An ordinary seam](stump.png)

## In the field

The original direct walk ended in a fatal encounter. A southern detour reached the vein at (3,3), one region west of Cinderhold. The old and revised players both used the same earned approach at (4,4), tick 26307 and 4/43 HP.

- Opening the menu, examining and backing out preserved the tick, cell, standing and vein. Only the revised action showed the exact cost.
- Digging reached 26317, removed the Cinderhold iron source and added one ore, 92866. Rot Choir standing changed from 0 to −15. A sari-snake missed. Fresh Continue preserved that standing, turn, position and ore. The spent cell offered no harvest.
- At the Stump, the traveler stepped to (18,5) and inspected tepuibone vein 78931 to the northwest. No charge appeared. Harvest moved 25067 to 25077. Standing stayed at 0. The new chip 81005 landed on (17,4), separate from the earlier 81004 on (18,4). Fresh Continue kept both chips and the spent seam. A snake strike and bleeding cost six HP during the turn.
- A separate comparison of the earlier Grovelands timber saves showed that cutting wood left standing at 0. Plant gathering is covered in native tests. The private salt pan and underground approaches ended in deaths before reaching their veins, so neither counts as a live mining result.

This is advice at a real choice. If gathering a plant triggered the warning, if taking the ore changed standing by a different amount, or if the header gave away an unseen site, the advice would fail. A local rule should quote the amount that can actually be charged.

## Verification

Five expected preview failures and 22 passes before the fix. All 452 focused EditMode checks passed on the revised source. They cover all four tagged veins (glowquartz, pale salt, choir iron and tepuibone) on a grove surface, a Choir Cathedral floor, two other underground cells and ordinary land. Also covered were standing limits, a committed dig yielding nothing, failed transfers, hidden sources, missing viewers, NPCs and Grove Red growth. No new mining prerequisite or save field. Independent design, source and recorded play reviews found no blocker.

The current traveler continued and saved again on a separate copy at 24337, 11/43 HP and 705 drams with 32 inventory entries and all three tracked effects. The original four file hashes matched. No later faction reaction was tested.

Private GameBootstrap keyboard play on an Apple M5 Mac, Unity 6000.3.4f1. Four build warnings. No public rebuild, whole-suite regression, performance measurement or Deck test. Local evidence is in `~/coo-verification/runs/ChoirGround20261215`, including `south.log`, `record.log`, `stump.log`, `stump-continue.log`, `release.xml` and `release-save-compatibility.json`.

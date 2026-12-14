# Tally’s seed account

Povra Colwick in Tally gives two ways to deal with an overdue seed account. Deliver the notice and Sill’s farmer promises to pay after harvest. Pay 25 drams and the debt clears. Povra’s old offer said that carrying the notice would settle the account. The offer and the active job now explain the difference, including the slightly better shop prices in Sill after payment.

![Povra explains both options](tally-offer.png)

## Two trips from one save

A copy of the current traveler accepted at tick 28067, with 669 drams and 21/43 HP. The comparison used ordinary native movement, atlas travel, chat, waiting and the shop menu. Route finding used read-only coordinates from the private saves.

| | Deliver the notice | Pay in Tally |
| --- | --- | --- |
| Immediate exchange | Povra issued sealed notice 92829. Sill’s Ostrel Lowbank accepted it at tick 28217 and said payment would have to wait for harvest. | Povra took 25 drams. The purse fell to 644. |
| Return to Povra | The traveler returned to Tally and reported at tick 28627, 560 ticks after acceptance. | The traveler waited one action and reported at tick 28077, ten ticks after acceptance. |
| Reward and purse | 40 XP and 10 drams. The traveler held 679 drams. | 40 XP and 10 drams. The traveler held 654 drams. |
| Yevven’s iron helmet in Sill | 51 drams | 50 drams |
| Yevven’s chain mail in Sill | 122 drams | 119 drams |
| Farmer on a later visit | Tally will have to wait for the harvest. | The seed is paid for and the next harvest can fund the next sowing. |

Both visits saw Yevven Reedfall (52799) at 42% trade performance. These are shelf quotes. The original helmet and mail remained on the shelf. The farmer’s optional reply checks the condition in the settlement where the two people are talking. It can be read again, and the farmer need not know who supplied the money.

![The farmer accepts the notice and gives an answer for Tally](farmer-received.png)

![The farmer after the debt was paid](farmer-paid.png)

## A receipt before the next turn

On the prior public runtime, a copy saved just after paying 25 drams still offered a new notice and an option to abandon. Actually abandoning lost the report and left 644 drams. The corrected runtime continued the same paid save, showed the accepted payment, and awarded the promised return after one ordinary wait. Taking the letter is still reversible. In a separate run the player took it, paid instead, and kept the original notice with a message explaining it no longer needed delivery. Payment and actual delivery each block stale competing choices. Reporting still takes place with the giver.

![Changing your mind after taking the notice](paid-with-notice.png)

## Consignment identity

The first native regressions exposed a separate problem. The inventory could merge a tagged quest letter with another letter of the same displayed name. A genuine consignment now stays separate in either insertion order. Ordinary compatible letters still stack. For a legacy stack with a surviving consignment marker, one handover spends exactly one unit and removes that one spent marker. The remainder keeps its quantity and label. A stack whose original marker was already lost contains no evidence for reconstructing it.

In a second live delivery the traveler also accepted Varrik Clothward’s sealed word at Wellmeet. Fresh Continue kept Tally’s notice 92829 and Wellmeet’s letter 95225 as separate items. At tick 28577 Ostrel took only the notice. The unrelated letter remained in the traveler’s pack. The Wellmeet delivery was left open. Native tests separately use indistinguishable display names and both insertion orders.

## What the purchase changed

Ostrel still had three gladroot seeds in the original stack 52943 in each branch. The traveler bought one for **6 drams after paying the debt** and **7 after delivering the notice**. Each real purchase left two seeds with the farmer. Cash fell from 654 to 648 or from 679 to 672. Paying the debt costs 25 drams up front. A small purchase only recovers a fraction of that cost. Special stock was allowed to rotate naturally between the different walks.

## Verification limits

Apple M5, native GameBootstrap player, ordinary keyboard actions on private save copies. Final targeted run included 503 cases. All new regressions passed. Nine existing inventory assertions failed exactly as on the prior release, including identical failure messages. Five partial-merge fixtures gave the two piles different maximum stack capacities. Four tests expected a post-commit publication callback to act before the commit. The isolated prior-release run reproduced all nine and passed its five other controls. No complete runtime suite is claimed. The current traveler continued and resaved privately with tick 24337, 11/43 HP, 705 drams, 32 entries and the original sword’s three effects. Original production hashes matched independently. Source and gameplay received independent review.

The detailed local record is in `~/coo-verification/runs/TallySeedAccount20261214`, including `complete.xml`, `baseline-nine.xml`, original and corrected payment saves, native labels and captures, and item identities. The older mixed-stack case is a controlled native save fixture. Ordinary native play proves the two different authored consignments.

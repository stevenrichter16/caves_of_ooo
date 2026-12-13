# Share the catch, cook it, or sell it

Mira Reed will eat a fresh lake perch when she is hurt on your delivery. The food already heals when eaten raw. Sharing and setting a serving aside in a camp box now show the healing range. Both use the dice recorded on the food. A fresh catch gives 2–8 HP, a roasted one gives 4–10, and a salt-cured one gives 4–13. The change preserves existing healing rolls, consent, cargo and prices.

## At the Second Bowl

Both care paths started with the same booking at tick 9060 in Morrowfast. The traveler had 6/40 HP, 15 drams and the Stump catch, lake perch 71588. Mira started at 4/28 HP. Sella had set aside five drams for the seller and seven for Mira. The private fixture moved the original fish from the box to the traveler, set Mira’s injury and supplied a second perch, 71591, as independent freight.

| Choice | Cost and result |
| --- | --- |
| Share raw | At tick 9390, the traveler stood at (45,14) beside Mira at (44,15). The menu offered the 2–8 HP perch, 3–12 HP dried meat and a tonic. Giving the perch took one turn. Mira rose from 4 to 8 HP in the final build. She still carried freight 71591. [Raw catch](raw-catch.png) |
| Roast and share | At tick 9060, the traveler used the outside stove at (49,21). One turn turned 71588 into roast 71592. At the same encounter and tick as the raw branch, sharing that serving raised Mira from 4 to 11 HP. Fresh Continue kept her health, the spent meal and the other fish in transit. She finished the delivery, Sella cooked the freight, Edden took the serving and the traveler collected five drams. [Roasted catch](roasted-catch.png) |
| Keep the catch for Sella | A separate replay used the original box and the healthy, unmodified courier. The sole fish in the box was 71588. Sella booked it for five drams, paid Mira’s seven-dram fare and cooked one serving. Collecting took the purse from 15 to 20 and cleared the payment. This sale replay used the preceding private build. [Payment for the original catch](sella-payment.png) |
| Leave the fish for Mira | At the original stocked box, the player could read the 2–8 HP benefit and set aside the exact fish without spending a turn. Mira was healthy. The fish stayed in the box. Native tests cover eating it once while hurt on a job. [Camp box](camp-box.png) |

Cooking adds two points to the same dice distribution. The two observed rolls overlap. A traveler beside the stove can spend a turn on the better meal, while someone meeting Mira on the road can help immediately. Selling the catch gives up either use. The five drams earned on the care paths paid for the *separate freight fish*.

## Verification

The isolated Mac player on Apple M5 accepted queued keyboard input through GameBootstrap. The images capture the open game menus. The care comparison reuses an earned Stump catch carried to Morrowfast in earlier play. The approved play build and personal saves were outside the test. Exact saved identities and amounts accompany the screenshots. [Save receipts](receipts.json)

Nine of fifteen initial display cases failed. Three additional malformed healing rolls offered unusable aid before the fix. The final care selection passed 303/303, and the expanded previous regression selection passed 721/721. A separate cooking-reader comparison found five expectations for a standalone fire-readiness sentence. All five failed the same way on unmodified af9562b7c; the reader combines roasting and salt-curing choices on one line. Independent source and gameplay reviews checked the capture text, saved custody and twelve original input-file hashes. No public package was produced.

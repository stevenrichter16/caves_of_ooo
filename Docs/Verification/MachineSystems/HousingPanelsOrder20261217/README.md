# Seven panels and a door

December 17, 2026 · Sill and the field camp · Private Mac player

**Four old panels in my pack and nine pounds free. Can I finish buying the walls without a second trip?** The provisioner sold a [drawing](../HousingPlan20261217/README.md), a door, cloth and a box. I could cut my own panels but could buy none. A fixed bundle would leave me carrying extra timber. At two drams I also needed to know what, if anything, was worth selling.

## Try it

At a provisioner, select **timber wall panel**. Enter opens the quantity picker for a cash purchase. To include a door, choose **Compose deal**, mark one door, then add panels. A marks all, Left takes one off, F1 checks the quantity and O shows the final offer. You can buy without owning the drawing. Every panel weighs 1 lb. A door weighs 2 lb.

![Seven marked at 49 drams, one door at 21, four older panels in the pack](seven.png)

## What the player gives up

Each trial started with Yevven Reedfall in the same older private world at 42% trade performance. These are prices at that counter. The earlier building trials supplied the four panels and some carried gear. The traveler began with 2 drams, the seller with 321.

| Choice | Transaction | What remained after Continue |
| --- | --- | --- |
| Replace one | Sell four gladroot seeds for 5. Spend the resulting 7 on one panel. Confirm with a virtual mouse. | Five in the pack, ten on sale. The player had 0 drams, the seller 323 and all five seeds including the one already for sale. |
| Buy exactly what fits | Supply 500 drams and a 74 lb hard limit. At 65 lb add eight panels and one door. Edit the blocked 75 lb offer. Remove one panel, check F1 and pay 70 by keyboard. | Eleven in the pack plus the door, four still on sale. Balances 430 and 391. |
| Trade goods instead | Keep the original money. A watering grimoire, emberwheat sheaf and camp bench cover the same seven panels and door. | The merchant kept all three objects. The player carried 49 lb. Balances stayed 2 and 321. |
| Buy every part | Put the original four on the ground as controlled setup. Supply 500 drams and a 102 lb hard limit. Add 11 panels, door, empty box and awning to the 61 lb pack. Confirm by virtual gamepad. | Paid 348 for 41 lb. None of the ordered stock reappeared. The four originals remained on the ground. Balances 152 and 669. |
| Sell two spares | From the last trial sell two for 2 drams. Save and reload, then buy both back for 14. | First nine in the pack, then the same eleven. A further Continue showed the original item identities for both parties and balances of 140 and 681. |

![One panel within the seven drams available after selling seeds](one.png)
![Three goods pay for the same seven panels and a door](exchange.png)
![All fourteen physical pieces listed in four lines before payment](all.png)

I would keep the bench. With five timber I can make five panels, or a box and one panel. At these prices the box alone costs 91 drams. Buying a missing piece is attractive. Buying every part at the start costs more than the cash this traveler had. A preset should let me remove the box and use timber I already carry. This comparison measures a real choice at one counter. It does not establish how quickly an ordinary new player could afford a full kit.

## Take the order home

The first trial exposed a compatibility issue. Four old and seven new pieces made two offers on the resale side. After traveling from Sill through the world map to Overworld.12.9.0, **Build with panels** offered four. The price added while loading older panels came last in the list of parts. New panels had the same price in a different position. Both comparisons preserve part order. The catalogue now appends that value in the same position. The fix leaves the general identity checks and the save format intact.

I repeated the purchase from the original save. After Continue the shop showed one row of eleven on my side. Building was unavailable at the village counter. Back at camp, I selected the last panel. All eleven were available in one building action. I placed purchased piece 17664 northwest at (39,11), placed earlier piece 17615 north at (40,11) and stopped. Each placement took a turn. On a fresh Continue I used **Manage fitting → take up** on the northwest wall. Another Continue showed that exact panel back in the pack and the north wall still up.

![Build with panels offers all eleven pieces after returning to camp](build.png)

The first counting check included eleven pre-existing walls in the field. The corrected check followed all 22 IDs in the same saved result, including the earlier hut. Only two new walls were placed here. See [the separate full layout trials](../HousingTrail20261217/README.md).

## Checks and limits

* The merchant stocks at most one drawing’s wall count of new pieces through ordinary replenishment. Repeated visits do not restock them. Each piece has its own identity. Only matching plain, intact and unused stock shares a quantity picker. The ordinary inventory still lists individual panels. Marked and used panels remain separate at the counter.
* A changed piece can invalidate the grouped selection. The player must review the order again. Other marked goods stay selected. Tests included removal, reorder, changed identity or price, labels, damage, reservations, a two-way exchange and room for incoming goods before outgoing purchases leave the shelf.
* Generated panels leave room for regular supplies and the heaviest rotating pair. A native test covered six changes at three shelf limits. Later sales to a full merchant can still reduce available room.
* Independent design, source and recorded play reviews covered offer identity, rotation, sale labels and the camp trip. The subsequent resale reload and repurchase are additional checks. All 1,154 selected EditMode cases passed, including 37 new cases. The private Apple M5 build used Unity 6000.3.4f1. The [verification record](proof.txt) includes timings, menu text, controls, balances and IDs. No frame rate benchmark, complete regression, Intel run or new public build.
* A separate copy of the current traveler continued and saved with matching location, turn, HP, drams, inventory, equipment and sword temper. The four protected save files matched the earlier SHA-256 records. The player sessions used an isolated app identity and private saves.
* This order still needs manual selection. Preset kits, saved custom plans, delegated workshop work and porter access are separate tasks.

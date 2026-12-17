# Order parts from a trail hut drawing

December 17, 2026 · Sill · private Mac playtest

**I have four panels and a little timber. What would it cost to finish the hut, and what can I make along the way?** Previously the traveler had to remember the counts from the drawing and [mark each type separately](../HousingPanelsOrder20261217/README.md). A sealed bundle would charge for four extra panels and a box that is easy to make.

## Try it

Select **Order parts** beside the trail hut plan, in the shop or your pack. With the drawing selected you can also press P or the west face button. Enter on the drawing still buys or sells the paper. You can use the shop's drawing without buying it.

**Missing from pack** compares loose parts in the pack with the plan. **Full set** requests another complete set. The shop column counts eligible new parts. A number in red and **Edit partial order** warn when the merchant cannot fill a request. A torn awning counts as shade only. An occupied box is marked as loaded. The list never checks the contents of distant storage or assumes an installed door is available.

Choose **Edit order** to mark the actual pieces. Add individual goods, click the minus beside a marked row or press Left to leave something off. Tab switches sides if you want to pay in goods. Choose **Offer** to check both sides, money and load. Only confirmation trades. If the load is blocked, the button returns to editing. Finish or clear an existing offer before starting another.

![With four panels in the pack, the other seven cost 49 drams. The player is 318 drams short of the whole order.](missing.png)

## What changed my decision

At 42% trade performance the door cost 21 drams, the shade awning 159 and an empty camp box 91. The first comparison was about whether the shortcut would preserve an affordable choice. If it made me buy the drawing, hid the load or took away the option of leaving something off, the manual order would have been better.

| Starting choice | What happened at the counter | Result after closing and continuing |
| --- | --- | --- |
| Keep the original two drams | From the 320-dram request, remove the box and cloth. Offer a watering grimoire, sheaf and camp bench for seven panels and a door. | An even exchange. The player carried 49 lb with eleven panels and a door, but the merchant now had the bench. |
| Keep the bench, only 9 lb free | With 500 supplied drams and a hard 74 lb limit the first request exceeded the limit by 28 lb. Use the pointer to return to editing and remove the box, then the awning. | 70 paid, 430 left, 74 lb carried. This matched the earlier manual deal. |
| Carry four spares | Use a virtual controller to switch from the missing parts to a full set. Supply 500 drams and room for exactly 41 lb. | 348 paid. Fifteen loose panels, door, box and awning. The drawing stayed on the shelf. |
| Use my own drawing | Buy the paper for 5 first. Start from the pack and request the remainder for 320. Supply 500 drams and room for 37 lb. | 175 left. All fourteen physical pieces and drawing 17652 stayed in the pack. |
| Return to a partly depleted shop | After the earlier manual purchase only four panels, no door, one box and one awning remained. Missing parts would cost 250. Choose full set and explicitly accept the partial list. Raise the pack limit to 106 lb. | 278 paid for four panels, cloth and box. The player kept the original door. No substitute or second door appeared. |

![A mouse user removed the box and cloth. The door and seven panels fit exactly.](frame.png)

![All three payment items are visible. Giving up the camp bench covers most of the price.](swap.png)

![Only four panels remain and there is no door. The seller explicitly offers a partial order.](partial.png)

## Make the box or sell it

Starting again with two drams, sell an emberwheat sheaf for four and buy the drawing for five. In the pack choose **Craft with** on the five salvaged timber and make a box. The game advanced from tick 5290 to 5300. One timber remained. The merchant was still beside the traveler.

Keeping the box brought the quote down from 320 to 229 drams. The additional purchase shrank from 37 to 25 lb, but the pack already weighed 72 lb. The projected total was 97 lb. Selling that same box for 17 raised the quote back to 320. The shop now had two fresh boxes and selected just one. Remove everything except two panels and pay 14. After Continue the traveler had four drams, six panels, one timber and the plan. The merchant had both the original box 17655 and the handmade box 17669.

![Two boxes on the shelf after the sale. The drawing only calls for one.](two-boxes.png)

Making a box is a good way to keep money for something harder to make. Turning four timber into a box just to finance two panels is poor value when each panel takes one timber. The useful shortcut here was getting a total that could be reduced without starting over. For the next design, test what can actually be done inside the room before adding a pricier plan.

## Verification and limits

- The private player loaded the earlier Sill world at 45,6 with Yevven Reedfall to the northeast. The inherited field supplies were controlled. Cash and hard limit adjustments are identified above. Keyboard, virtual mouse and virtual pad inputs ran through GameBootstrap. The first pointer script did not match a caption with extra spaces. Correcting the label prefix and repeating the branch confirmed continuous movement, both removals and payment.
- The original 23 order cases failed before implementation. Review exposed a changed payment price, missing mouse controls and truncated longer receipts. The next nine cases included one existing access veto. A prior label test now checks the four actual names. Three more cases reproduced a separate-row stock undercount for boxes, doors and awnings. A reserved spare is excluded. The final focused EditMode run passed 1,189 of 1,189 including all 35 new cases. Longer receipt paging and adverse changes during confirmation were tested natively.
- An independent reviewer checked the design, source, recorded play, shortage, pointer actions and final two-box case. The reviewed offer captures what each party gives and gets. The transaction rechecks eligibility, selected pieces, price, tender and load before transfer. No new saved kit state or inventory template is required.
- [Selected labels, checks, quantities and IDs](proof.txt) include immediate post-trade saves and fresh Continue in another player process. Direct goods, counts, identities and balances matched. An early archive attempt while the pack was open still contained the preceding save. Only the later save taken with the pack closed at tick 5300 was used for the crafted box.
- A separate isolated copy of the existing traveler continued and resaved with the same location, turn, HP, money, carried IDs, equipment and recorded temper effects. The four protected originals matched their starting hashes. No public rebuild or launch. Apple M5 Mac, Unity 6000.3.4f1. The private build reported four warnings and zero build errors. No full regression, hardware controller, Intel or Deck run.
- This proves one editable physical kit order. The parts still require carrying and placing by hand. See the [two orientations](../HousingTrail20261217/README.md) and [purchased panel placement](../HousingPanelsOrder20261217/README.md) for separate earlier evidence. A second design, portable drafting, placement guidance, access for guests and commissioned workshop labor remain open.

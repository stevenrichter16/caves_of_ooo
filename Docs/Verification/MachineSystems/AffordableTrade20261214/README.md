# Selling part of a stack at Sill

Ostrel Lowbank had 8 drams. The traveler had four portions of bog sap. One sold for 3 drams and all four cost 12. Could the traveler see how many he could afford and sell that many without backing out of Trade?

In the previous Mac player, **All** offered to raise the traveler’s purse from 746 to 758. Confirming closed the quantity picker, then showed that Ostrel could not afford the stack. Neither purse nor the goods moved. The player had to select the sap again and work out a quantity. [Previous offer](previous-offer.png)

In the corrected player, the first quote says that Ostrel can afford two of the four. Selecting **All** shows the 4-dram shortfall. Trying to confirm keeps the four selected. **Max 2** changes the quantity and shows the 6-dram price. Only a separate confirmation pays. The same control works when the traveler is the buyer. Cash limits use the existing price for each quantity and account for room in the receiving purse. [Affordable quantity](affordable-quantity.png)

## What changed hands

| Ordinary shop action | Traveler’s drams | Ostrel’s drams | Bog sap in the traveler’s pack | Bog sap on Ostrel’s shelf |
| --- | --- | --- | --- | --- |
| Offer all four when he cannot afford them | 746 → 746 | 8 → 8 | 4 → 4 | 0 → 0 |
| Select Max and confirm once | 746 → 752 | 8 → 2 | 4 → 2 | 0 → 2 |
| Confirm two sales of one each | 746 → 752 | 8 → 2 | 4 → 2 | 0 → 2 |
| Sell all four when Ostrel can afford them | 654 → 666 | 100 → 88 | 4 → 0 | 0 → 4 |

The first three branches used the same spot and purse at Sill. Ordinary sales brought Ostrel down to 8 drams. The fourth used an earlier visit to the same farmer before those sales. The receipt named Ostrel, Sill and the amount paid. After Continue the traveler still held two portions of the original stack 59998. The two portions Ostrel bought stayed on his shelf and his remaining 2 drams could not buy another portion. These trades left the saved clock at 28457.

## Buying with a small purse

A second traveler walked to Dovrin Ternfold, another Sill farmer. One gladroot seed cost 7 drams and all three cost 21. The traveler had 5. Selling one healing tonic for 6 raised the purse to 11. **Max 1** selected one seed for 7. After confirmation and a fresh Continue at tick 2490, Dovrin held the remaining two seeds and 101 drams. The traveler kept 4 drams, one healing tonic and five seeds in their original stack. [Buying one seed](buy-one-seed.png)

## Coverage

Three interface tests failed before the change. All 430 final focused native checks passed. Independent source and gameplay reviews covered both trade directions. The quantity test enumerates all 289 loaded blueprints that have both sale value and stacking, can have a quantity above one and pass the test shop’s ordinary trade policy. For every eligible blueprint and direction it compares the displayed limit to individually priced legal quantities at four purse amounts. Additional cases cover the receiving purse nearing capacity, consignments that cannot split, a purse changing after selection, exact ownership, local demand, protected stock, barter and ordinary cash receipts.

A separate copy of the production traveler continued and resaved at tick 24337 with 705 drams, 11/43 HP, the same 32 pack entries and three effects on short sword 2075. The four original save files retained their hashes. The native playchecks used a private Mac build on Apple M5. Raw saves, screenshots, control inputs and test XML are in `~/coo-verification/runs/AffordableTrade20261214`.

A limited purse makes selling some now and keeping the rest a visible choice. A repeat test should fail if choosing a quantity spends money before confirmation, or if a quote offers units that the transaction cannot fund.

# Brinna’s daily pickup reaches the shop, then waits for a return route

Apple Silicon Mac play resumed an existing private Cinderhold save with
the daily agreement already signed. The traveler had harvested three
fire-moss from the yard patch in the earlier run and left one in the
owned camp box at (66,12). The two remaining units stayed in the pack.

| Checkpoint | Result |
| --- | --- |
| First dawn, after dispatch at 8410 | Brinna had set aside 6 drams. The exact one-unit stack was reserved in the box at a sale price of 2 drams and a fare of 4. |
| Homeward leg at 8510 | Porter 33122 carried that exact stack. The box was empty and the full 6 drams stayed reserved. |
| Receipt by 8630 | Brinna held moss 30805, the porter earned 4 drams and 2 drams awaited the seller. Fresh Continue kept the payment, which the traveler collected. |
| Reloaded box at 8760 | The traveler walked to the same box and deposited the remaining two original units. |
| Next dawn at 9600, retry through 9920 | Brinna was at (19,19). The agreement waited, and the two-unit stack stayed in the box. There was no new order, escrow or payment. |

A separate branch from the paid receipt opened Brinna’s trade screen.
Her next lot consumed moss 30805 and offered flame-quenched long sword
33214. Fresh Continue preserved that sword and the two-dram payment.

The return route goes from a stance next to the box to the buyer’s
current position. Even the closest possible loading stance was 46 cells
away on the x-axis. The existing local search accepts at most 32 moves
plus adjacency. A wider collection range would also change routing cost
and safety. The next design question is whether an eligible buyer can
agree to receive at a fixed workshop point, or show an explicit reason
for waiting when away from the counter.

Runtime `afb989332`. Private normal input drove movement, waiting, custody
and payment. Independent review checked the range limit and retained
stock. The played branches preserved 866 normal saves, the retained apps
and both preference domains. This is a local recurring-delivery playtest, with one
successful trip and an observed waiting condition. Both settlement
routes and unattended collection need their own verification.

[Dawn booking](01-dawn-booking.png) ·
[Payment after Continue](02-payment-after-continue.png) ·
[Staging the second lot](03-next-lot.png) ·
[Flame-quenched special](04-fire-moss-special.png) ·
[Exact saved custody and route state](observations.json)

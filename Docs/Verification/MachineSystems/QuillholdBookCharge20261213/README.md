# What can five blots buy?

An owner of a charged book can turn a Quillhold note into one more cast. For a traveler with three drams and a pack full of food and seed, buying the book was the expensive part. The same note can instead help pay for a loan at the local shelf. The two uses now have separate play evidence.

## At the bookseller

Ivrin had one 48-dram Rite of the Shattered Rime at Marrowstye. Goods the traveler was prepared to sell were worth 34. They still owed 14 and carried three. The earlier screen showed the balance in red. Replaying the same trade on the updated build showed exactly how much more money would make it work.

| Offer | What the player saw | What happened |
| --- | --- | --- |
| Goods worth 34 toward the book | “You pay 14 drams. You need 11 more drams.” | Offer refused. Traveler kept three drams and all items at tick 2760. [Player's offer](player-short.png) |
| The same goods for cash, with Ivrin's purse empty | “You receive 34 drams. Trader needs 34 more drams.” | Offer refused at the same tick. [Ivrin's offer](trader-short.png) |
| Original 34 in goods after earning 15 drams | “You pay 14 drams.” | Confirming bought the book and left four drams. Both ink vessels stayed with the traveler. |

Doreth offered 15 drams and 50 XP for investigating the Disused Wing. The traveler accepted, found and read a pamphlet, and returned to her before collecting the reward. On the route used for the cast, the traveler went back for the physical pamphlet and offered it to Ivrin. This let them keep one healing tonic. The pamphlet, four gladroot seeds, two emberwheat seeds, one tonic, two dried meat, silver sand and three lamp oil were worth 31 together. Seventeen drams covered the rest. [Doreth's terms](doreth.png) · [The funded offer](funded-book.png)

## Spending the dose

The traveler read the purchased book. A merchant killed the snake the traveler was following in town. One world-map cell east, a wild sari-snake approached. From (39,11) the traveler aimed Shattered Rime north and hit one target. The pack then listed both valid ways to fill the missing charge. The traveler chose “5 blots from liquid flask, 5 to 0.” The snake attacked during that turn and bleeding left the traveler at 19 HP.

| Saved moment | Exact book 14936 | Liquid flask 9873 | Writing vial 12619 | Note 12620 |
| --- | --- | --- | --- | --- |
| Bought and read, tick 3810 | 10/10 | 5 blots | 20 blots | Dry |
| After the cast, tick 4330 | 9/10 | 5 blots | 20 blots | Dry |
| After re-inking, tick 4340 | 10/10 | Empty | 20 blots | Dry |
| New process, Continue, tick 4340 | 10/10 | Empty | 20 blots | Dry |

The traveler kept 50 wallet Ink and one dram throughout these four snapshots. Their earlier rental alternative used the note plus 19 wallet Ink to borrow Drying Breeze, with 12 Ink refunded on return. In play, keeping the note was an immediately useful choice. Extraction paid off once the traveler owned a book and had an occasion to cast. [Exact saved quantities and offered actions](receipt.json) · [Original separation](../QuillholdNoteDose20261213/continued.json) · [Earlier rental](../../../ECONOMY-SYSTEM.md#ink-notes)

## Verification

Private standalone Mac play used ordinary GameBootstrap keyboard controls and a separate save location. The starting save came from the earlier note replay, which supplied the original sealed ink vial. This trip earned its book, job payment and target through play. The restricted test player recorded the live shop and conversation canvases offscreen at 1280 × 800. The inventory choice and recharge are recorded in the action text, gameplay log and saved state. The four archived input files matched their original hashes on close.

Both missing balance messages failed in native tests before the fix. All 128 focused cases passed afterward. An independent reviewer checked the source, screenshots, saved ownership, finite doses and Continue. The check covered this private Mac build and focused suites. The wider runtime regression remains open.

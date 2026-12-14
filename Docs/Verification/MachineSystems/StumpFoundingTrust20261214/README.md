# From the Stump to the Quiet’s Door

A neutral traveler can earn a hearing from Kelmra by helping the founding-wall tender. Kelmra now explains where to enter Olderdeep. Its unvisited atlas square says “the Grovelands.” Cinderhold is a named village two squares to its east. After the gift, the tender can dust her mother’s inscription again, and the Listening elder remembers that the traveler stayed for the name.

## One connected journey

| Stop | What happened on the private Mac |
| --- | --- |
| Quiet’s Door | A copy of the player’s existing traveler left Kelmra’s doorstep at tick 24557 with 11 HP, 705 drams and no tepuibone. |
| Stump slopes | The white vein at (18,4) offered **Harvest**. It yielded two 12 lb chips. One went into the pack (81003), the other landed under the vein (81004). A sari took one HP. |
| Olderdeep | The unvisited atlas cell at (4,6) said **the Grovelands**. A nearby creature interrupted automatic movement to the surface stairs. Walking to the stairs and taking both flights reached the founding hall at tick 25417. |
| Founding wall | Leaving at tick 25527 kept the packed chip and the neutral welcome. In the next conversation the player offered that same chip. The log showed faction standing **Liked**. The speaker’s reaction header read **Allied**. The gift option was gone on a fresh Continue. |
| Quiet’s Door again | The traveler climbed both flights and passed Cinderhold on the atlas. The same Kelmra (69310) offered **Before the Dim**, with the option to accept. The traveler stopped at the offer, at tick 26317 with 10 HP and 705 drams. |

The journey used the existing signed-off game rules at source `195e5643a` and an isolated GameBootstrap player. A read-only save reader helped locate characters and choose walking directions to them and the stairs. The traveler used normal movement, chat, harvest and stair commands. The mineral, standing and quest offer came from play. This establishes reachability and the item exchange. A first-time player’s ability to spot the vein or walk the whole route unaided remains unmeasured.

## What the journey changed

The original elder named a destination hidden on the atlas. A named landmark supplies directions while preserving discovery. The gift also exposed a second problem. The tender asked for another chip immediately after taking the first one, and made the same request after Continue. An authored line can now use an existing completed world fact. The tender’s greeting and the listener’s answer use the gift fact. A traveler who earned standing elsewhere still hears where to find the stone.

[Harvest at the seam](harvest.png) · [The elder’s offer on return](return-offer.png)

## Replaying the corrections

Starting again at the original neutral doorstep, the traveler read the revised directions, walked to **Cinderhold village** on the atlas, moved two squares west to **the Grovelands** and entered Olderdeep. In a separate replay the same earned chip was still present before the gift. Offering it changed the tender’s opening line immediately. After a fresh Continue she pointed out the chip under the last syllable. The Listening elder also remembered the traveler when asked about trust. A copied production save loaded and resaved with the same tick (24337), location, HP (11/43), 705 drams, 32 carried entries and the same sword with Electrified, Poison and Wet. The four original save files matched their initial SHA-256 hashes.

[Directions on a first visit](landmark.png) · [The tender after Continue](remembered.png)

## Checks and limits

The landmark check failed on the old directions. The remembered-gift check failed on the old greeting while its ungifted control passed. All 368 targeted native checks passed after correcting three old plume tests that still expected a target picker for one object underfoot. Those tests now select the real sleep action first and still verify the time, health and story consequences after the ground changes. The final acknowledgment **Thank you** also returned the listener to his ordinary greeting on the native player. Independent review covered the atlas masking, chip custody, both dialogues, saved fact and recorded journey. This was a focused Mac playtest, with no performance benchmark or full-game regression.

[The Listening elder’s answer](listener.png). Private checkpoints, menu text and movement logs are in `~/coo-verification/runs/StumpFoundingTrust20261214`. The native XML receipts for the failed controls and passing checks are under `~/coo-verification/runs/SumpholdPeatFuel20261213` (`stump-west-red`, `founding-line-red`, `founding-fixed`, and `east-terms-green`).

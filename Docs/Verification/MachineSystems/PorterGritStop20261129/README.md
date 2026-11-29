# One grit supply for a booked delivery

November 29, 2026, America/Chicago. Editor play on Apple silicon with
Unity 6000.3.4f1.

The payer of a local Gleaners’ delivery can leave one carried grit at the
loading post or take it back unused. The box and the fare stay under the
same delivery agreement. A loaded porter within reach can spend the dose
in one action if it opens a usable path. They walk on their next action.
An ordinary clear route keeps the grit available for the payer.

## Actual GameBootstrap play

The comparison starts from the same earned seed 65 order at tick 1060.
It retains the porter, parcel, clay, fare, and receiving shelf. The test
supplied one grit and moved the porter from (27,20) one step east into
reach of the post at (29,19). It supplied loose oil to the west step for
the two slick branches. No terrain obstacles were added. An earlier
trial left the porter two cells from the post. The authorized grit
survived Continue there and the porter rightly could not reach it.
[Original paid parcel](../GleanersOneMeasure20261127/README.md)

| Native action or state | Result |
| --- | --- |
| Wait without leaving grit | At 1070 the porter waited at (28,20). Oil remained and no grit was laid. The player kept the dose, and the porter kept the parcel. |
| Leave one grit in the post menu and Continue | The command took no game time. The exact dose 7222 went into the post. Fresh Continue at 1060 preserved it and the original order. |
| Wait, then Continue again | At 1070 the porter stayed on the same tile, used the one dose, and left 11 turns of grit after the world tick. The loose oil remained. Fresh Continue matched the spent supply, footing, cargo and fare. |
| Wait and watch the delivery | At 1080 the porter stepped west over the treated ground. By 1320, shelf 2695 held the exact box 2694 and its original clay. The porter held all seven drams and escrow was empty. The player kept 43 drams. |
| Take the matched dry route | The porter crossed immediately at 1070 and delivered by 1310 with the exact unused dose still at the post. |

This covers a blockage after booking near this public post. The booking
still asks for a walkable route, and the player can use ordinary grit
anywhere their own action can reach. A natural spill during active
freight and portable or distant stops have separate proof gates.

## Checks

Both authorization cases failed on baseline and the unauthorized control passed.
After implementation 258 targeted cases passed and the explicit save
schema generator was skipped. The checks include an ordinary player
application, cache reclaim, an obstruction introduced by a tile callback,
the same order across Continue, merchant shipments and strict navigation
around other hazards. Independent reviewers checked source and recorded play.
The 884 normal quick-save files and 87 pre-existing tracked changes
matched their starting hashes. The Editor left Play Mode and cleared
the private save root after all three runs.

- [Leave one dose](01-offer.png)
- [The porter uses the dose](02-porter-used-grit.png)
- [Crossing after Continue](03-crossed-after-continue.png)
- [Player view at the end of the run](04-delivered.png)
- [Selected state, save pins and preservation check](observations.json)

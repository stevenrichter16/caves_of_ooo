# How to replay the Cinderhold question

Use a private Saves directory. Copy one game-ID folder into it, launch the listed build and select Continue. All three saves are separate histories of the same seed-137, generation-edition-5 character.

| Starting point | What it reproduces |
| --- | --- |
| [Sill dawn, T3749](../../DL-050/the-offer-at-sill/refused-at-dawn/) | The actual character who sold one mat and accidentally froze Dovrin. Inspect the smith in the doorway and ask to chat. The saved NoFight goal still has 49 turns of magical peace left and Dovrin personally regards the player as an enemy. |
| [Cinderhold arrival, T3849](../matched-before-the-question/cinderhold-arrival/) | The designer replayed the same four northwest world-map moves from Sill and saved immediately inside town. At the forge on the north side of the paved yard, try talking to the quartermaster or asking the tinker about the area. |
| [Chart above Gantry, T4499](../finding-another-counter/leaving-gantry/) | Rue's own later stop after searching Cinderhold and Morrowfast. Two mats kept, 52 drams and 27/40 HP. This is the authentic continuity file for Rue's next outing. |

## What was already possible

In a targeted control on the older signed `efdf2df7f` game, a traveler who knew to try the south room walked straight there from the same Cinderhold arrival. Nerrel sat on the straw bed. “Everything here” exposed the named smith, Chat opened, and Trade showed the two raw mats beside his actual rack. He even claimed a forge was in the corner of the room where he sat and implied using it required buying something. That misplaced greeting prompted the location-independent greeting in the new game. No sale was made in this control. [Directed journal](../where-the-smith-rests/PLAYER.txt) · [Named person in a pile](../where-the-smith-rests/everyone-in-the-cell.jpg) · [Misplaced greeting](../where-the-smith-rests/settled-hello.jpg) · [Actual rack in the rest house](../where-the-smith-rests/settled-stock.jpg)

The workshop referral describes two public buildings. It makes no inventory, attendance or destination-occupant query. Both roles still use their ordinary conversation and the named person still separately decides whether to trade. Calm and social hostility use the preexisting combat and consent rules. The craft menu and world forge accept the same prepared brews as before. The room-plan refactor preserves the original four random draws of position and four of width in the same order. No save fields or generation edition changed.

## Verification history

Revision `028dc34a0` did not build. Its new EditMode fixture called an internal gameplay helper from the separate test assembly. Revision `248e96376` exercises the public room plan and locates each building by role. Both original attempts stopped at compilation before a native player or test result existed.

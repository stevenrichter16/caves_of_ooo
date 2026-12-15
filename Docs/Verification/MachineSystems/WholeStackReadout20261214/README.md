# Can I take one and keep my clay?

At Cinderhold the traveler carried 19 of 22 lb. The pickup list correctly said two dried meats put the pack one pound over. Its F1 screen said “You can carry this item.” That sentence came from checking strength alone. It gave someone who could lift the meat the wrong answer about taking it.

The useful decision was whether to leave a piece behind or make room for the whole stack. Showing only the refusal left the smaller choice hard to find. The shared Info screen now gives the resulting weight for both choices when one piece can be taken at the actual location. Numeric strength, throwing and hauling information remain available.

| Normal Mac input | What happened |
| --- | --- |
| Open the salvage crate, select dried meat and press F1 | Both pieces would make 23/22 lb. One would make 21/22 lb. Closing Info and taking one advanced the clock from 4290 to 4300 and left the original item 2707 in crate 18295. |
| Stand on the mixed pile, press G, select dried meat and press F1 | The figures and cost matched. One new piece went into the pack. Original item 2707 remained at (64, 8). |
| Continue the crate branch and inspect its last piece | The pack started at 21/22 lb. Adding the remaining piece would still make 23/22 lb. The split option disappeared. Closing Info kept the turn at 4300 and preserved both items. This branch only inspected the last piece. |

[Crate](crate-stack.png) · [Loose stack](ground-stack.png) · [Last piece after Continue](last-piece.png)

Two failing cases reproduced the original contradiction. Native tests exercised 282 eligible stack blueprints in each source context, with separate checks for exact fit, no room for one, protected stock, carried items and loaded vessels. The targeted run passed 569 of 570. The remaining test expects the Knotflax cord’s field uses to fit in three lines and found four. Restoring the prior runtime in the verification clone reproduced that same failure.

Independent source and gameplay review covered the strength and capacity distinction, when a partial pickup is offered, screen legibility and exact custody. The playtest used normal keyboard input on a private native Mac player. An isolated copy of the current traveler continued and saved at tick 24337 with 11/43 HP, 32 inventory entries, 705 drams and the same three effects on sword 2075. All four original save files matched their starting hashes. The public field-pickup Mac is still at 7c505c8e1. [Results and exact item identities](receipt.json)

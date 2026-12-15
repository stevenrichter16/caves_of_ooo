# Eat one portion from carried storage

The traveler at the Peat Works had 17/41 HP and two dried meats in a wooden chest. Opening the food inside offered **Take to pack** and **Label item**. Withdrawing the whole stack and eating from inventory used a turn and left one piece loose. The new **Eat one** action lets the traveler leave their provisions where they packed them. The food uses its ordinary healing and meal effects.

Starting at 5490, the traveler ate one portion directly from chest 15199. At 5500 they had 23/41 HP and original stack 2707 still held one in the chest. Timber 15197 remained alongside it. From the camp box branch, the same action left one portion in box 15194 and left the timber in the chest. Both outcomes survived fresh Continue. Cancelling the chest action before eating preserved the starting state. A separately replayed green-labeled pantry kept the inventory open with the remaining portion selected. Healing uses the food's ordinary roll.

Native coverage includes 20 ordinary named foods in each of three carried vessel forms, prepared meals and older food-form brews. Tests check exact quantity, food state, ownership and timing if another callback changes the transaction. Seventeen of the first 20 checks failed before the change. Four first-pass test expectations included the full stack's name in a single-serving action. The corrected tests check the singular name and separately verify the real stack remainder. The final focused run passed 515/515. Current traveler verified on an isolated copy, with all four originals intact.

[The earlier stored food menu](before.png) · [Eat one from the wooden chest](eat-one.png) · [The remaining portion stays selected](keep-selected.png) · [Verification data](receipt.json)

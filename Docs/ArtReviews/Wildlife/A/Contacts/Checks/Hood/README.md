# The space above the hood

[Compare the 15 HUD samples](Contact.png) · [Open the uncut frog frame](South.png) · [Read the event and frame indices](Receipts.csv)

The Gin Frog hits the traveler with its left fist in all three encounters. A viewer saw the hood dip, but the result in the southward shot was unclear. The log says two damage and the health line changes from 34 to 32. Comparing five attackers in each of three layouts separates a shared readout rule from a missing animation.

| Where to look | What happens in the game |
| --- | --- |
| [Clear southeast](../../After/se/RealTime.mp4) | The space above the traveler is clear. The five damage readouts are 2, 4, 2, 7 and 3. |
| [Occupied southeast](../../Crowds/tight-se/RealTime.mp4) | A scorpion stands in that space. Its claws crowd the point of contact. No numeral appears there. |
| [South](../../After/south/RealTime.mp4) | The attacker stands directly above the traveler. The absent number now coincides with the hardest overlap of the two bodies. |

Each column pairs an unscaled 112 × 112 crop with the health line and last message from the same Unity screenshot. The images at sample 18 match the corresponding raw RGB regions byte for byte. [Combat receipts](../Controlled/Actions.csv) and [bystander observations](../Corners/Pairs.csv) identify the damage source. The film indexes start at zero. Shots are sorted for review. The Riverwarden acted last in the recorded sequence, so the last two displayed HP changes run in reverse order.

The existing `AsciiFxRenderer.CanPlaceEventText` rule keeps a whole number in the recipient's column. An intervening visible actor disqualifies a row. Slots below the recipient serve the map edge. With no safe lane the game keeps the log entry and suppresses the floating text. Moving the number onto a neighboring actor would give the wrong impression. The traveler's dip and the HUD are important whenever the column is occupied. This remains a perceptual limitation.

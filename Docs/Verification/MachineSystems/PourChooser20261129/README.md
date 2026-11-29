# Choose a liquid from the Interact menu

The Mac playtest used a private copy of the Causeway checkpoint at tick
5690. This checkpoint already had a full brine flask, an empty flask and a
pool of mire left by the previous pump trial. The traveler filled the empty
flask with 12 mire from the pool to the north. Interacting with dry grass
to the south then showed one **Pour** entry. It offered a full pour or one
unit for each of the two liquids. **Back** returned to the grass menu.

The traveler reopened **Pour**, chose one brine and saved at tick 5710.
After a fresh Continue, the south square still held a brine puddle and
its menu showed 11 brine left in the flask. The north pool's menu showed
12 mire still in the other flask. The traveler stayed at 17/41 HP.

The two new Unity cases passed for one unit and the full flask. Both
verify that only the selected flask changes and the game charges one
action for a successful pour. The same three camp-reader checks failed in
the baseline and the updated run. The universal Mac build had zero errors
and four warnings. The playtest preserved 866 normal saves, both normal
preference files and 31 existing apps on Apple M5.

[Interact menu](02-pour-entry.png) · [Pour choices](03-pour-choices.png) · [Brine after Continue](07-brine-after-continue.png) · [Mire after Continue](09-mire-after-continue.png) · [Build and test receipt](receipt.json)

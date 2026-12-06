# Walking into the contact cue — first actual use of the collision candidate

This is the first time the DL-064 collision-message candidate `26ac5bc93` was
exercised by a shopper in play. At the reviewer's cutoff the candidate had passed
135/135 focused native tests but had never been used: the
[matched-corner attempt](../when-the-table-blocks/PLAYER.txt) recorded startup only.
These runs close that gap.

## What was verified

**The cue fires in the built player.** A directed, source-informed check on the
candidate build confirmed that stepping west into Orrit's outside worktable now
prints the route alongside the ordinary block message:
*"The Long Loop outside worktable blocks this square. Orrit's sign says to take the
north lane west to the river, then follow the bank south."*
[Proof frame](directed-cue-fires/the-collision-cue-in-play.jpg) ·
[directed notes](directed-cue-fires/DIRECTED-NOTES.txt). This is a developer check,
not a fresh-player result.

**A fresh shopper read and followed it — and stayed safe.** An independent,
limited-knowledge shopper was continued from the same T5830 corner Ashby used,
given only the goal of buying body armor from Orrit, with no route, sign text or
bearing supplied. On bumping the worktable they read the cue, followed it up the
north lane, west to the river and south along the bank, and **never crossed the
town boundary**. They ended the run at full HP with no combat. This is the
improvement the cue was meant to deliver: on the named-sign build Wade took the
same bump and improvised a southern detour that drew a snake and a bird on the
boundary. [Journal](PLAYER.txt) · frames in [frames/](frames/).

## What did not work yet

Following the cue delivered the shopper to the **back of Orrit's stall** — boxed in
by his worktable, loaded handcart and house wall — where the counter sits between
them and Orrit, and interacting it only re-reads the sign. They never reached a
position to converse, so they **did not open trade or see armor prices**. Their own
account: they turned toward the counter too early and could not tell where to
approach from.

## Diagnosis

The collision cue drops the endpoint landmark the full sign carries. The full sign
(Look / Examine) ends *"Follow this bank south **to the paired coils**,"* and
residents place the paired coils beside Orrit's reachable side. Fennel, who read the
**full** sign with that endpoint, followed the bank south to the coils and reached
Orrit to price the armor
([Fennel](../shopping-before-the-stairs/PLAYER.txt)). This shopper, with the
endpoint-less cue, stopped short and approached the wrong side.

The named-sign installed build Ashby and Wade played is identified in
[installed-build.json](../technical/named-sign-release/installed-build.json); the
candidate native result is [release-26ac5bc93.xml.gz](../technical/release-26ac5bc93.xml.gz).

## Decision

Keep the collision cue — it is read, followed, and keeps a shopper off the dangerous
boundary — but give it the endpoint landmark so the customer knows where to turn in.
This is landmark readability, not added bulk, and preserves the detour as a viable
alternative. The revision and its re-verification are recorded separately.

*Simulated play. One authored town, one start. Human enjoyment and broad balance
remain out of scope.*

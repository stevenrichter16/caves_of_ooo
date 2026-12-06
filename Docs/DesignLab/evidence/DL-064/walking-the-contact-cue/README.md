# Walking into the contact cue — first actual use of the DL-064 collision candidate

This is the first time the collision-message candidate `26ac5bc93` was exercised by
a shopper in play. At the reviewer's cutoff it had passed 135/135 focused native
tests but had never been used: the
[matched-corner attempt](../when-the-table-blocks/PLAYER.txt) recorded startup only.
Two fresh, limited-knowledge shoppers close that gap.

## The cue fires in the built player

A directed, source-informed check on the candidate build confirmed that stepping
west into Orrit's outside worktable now prints the route alongside the ordinary
block message: *"The Long Loop outside worktable blocks this square. Orrit's sign
says to take the north lane west to the river, then follow the bank south."*
[Proof frame](directed-cue-fires/the-collision-cue-in-play.jpg) ·
[notes](directed-cue-fires/DIRECTED-NOTES.txt). Developer check, not a fresh-player
result.

## Two fresh shoppers: safe, but short of the counter

Both shoppers were continued from the same T5830 corner Ashby used, given only the
goal of buying body armor from Orrit, with no route, sign text or bearing supplied.

- **Candidate cue** (route without the endpoint): read the cue, followed the north
  lane, river and bank, **stayed in town the whole way**, and ended at full HP with
  no combat — but turned toward the counter too early and ended boxed at the **back**
  of Orrit's stall ([32,19]), the counter between them and Orrit. No trade.
  [Journal](PLAYER.txt) · [frames/](frames/).
- **With the endpoint landmark added** ("...follow the bank south to the paired
  coils"): also read and followed it, also **stayed in town** at full HP with no
  combat — but ended boxed **inside a riverside house** ([30,19]), cut off from the
  bank, with Orrit out of sight. No trade.
  [Journal](with-endpoint-landmark/PLAYER.txt) · [frames/](with-endpoint-landmark/frames/).

The named-sign shoppers are the baseline: Ashby reached Orrit only by a boundary
detour, and Wade took that same detour into a snake-and-bird fight. Both candidate
shoppers avoided the boundary entirely.

## What this shows

**The cue reliably delivers the safety it was meant to.** On bumping the worktable a
shopper is handed an in-town route instead of improvising the dangerous southern
exit; 2 of 2 fresh shoppers stayed off the boundary and took no damage.

**It does not, by itself, get a shopper to trade — and more text does not fix that.**
The barrier is the *approach*, not the wording. Orrit is ringed by his own blocking
gear — the worktable, a long loaded handcart, storage barrels, the oven — and is
reachable to talk only from the **south**, while the sign routes customers down the
river to the **coils/north** side. The signed route is executable (Fennel followed
the full sign to the coils and reached Orrit:
[shopping-before-the-stairs](../shopping-before-the-stairs/PLAYER.txt)), but it is a
maze: only 1 of the 3 fresh sign-followers completed the trade. Adding the "paired
coils" endpoint to the collision cue did not change the outcome, so per the
reviewer's guidance it was **not** shipped — this is landmark/approach readability,
not a text problem.

## Decision

- **Keep the reviewed collision cue `26ac5bc93` as-is.** It is read, followed, and
  keeps a bumped customer off the dangerous boundary, at no cost (the detour and the
  full Look/Examine sign are preserved). Already on the lab branch; no code change.
- **Do not add the endpoint text.** The with-endpoint experiment is preserved here as
  a counterexample; it did not resolve the navigation failure.
- **Next lead (recorded, not done here):** make Orrit reachable from the side the
  sign actually leads customers to — e.g. let the counter be traded across from the
  coils/north side where both shoppers ended up — rather than any new sign text.

The named-sign installed build Ashby and Wade played:
[installed-build.json](../technical/named-sign-release/installed-build.json). The
candidate native result: [release-26ac5bc93.xml.gz](../technical/release-26ac5bc93.xml.gz).

*Simulated play. One authored town, one start, two fresh shoppers. Human enjoyment
and broad balance remain out of scope.*

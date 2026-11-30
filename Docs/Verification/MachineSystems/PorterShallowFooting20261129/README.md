# Brief freshwater on a loaded Gleaners route

A short-lived film of fresh water on firm ground no longer closes a
porter route. Real pools, maintained water sources, permanent water,
slipping hazards, and charged ground still need their own checks.
Grit is only useful when a slippery layer would otherwise stop the
porter. The fitting survey and pump preview distinguish a usable
approach from a pool that would close it. Dry loading requirements
stay separate.

## Played in GameBootstrap

Both private branches started from the earned Gleaners order at
turn 1060 with the original loaded porter, box, and clay. The test
supplied Jet Blast to this older character in both branches so the
cast could be tested through the normal hotbar. No cargo, water,
obstacle, or ground tile was supplied.

Waiting on the dry branch let the porter step onto the road at
(27,19). On the other branch, targeting Jet Blast west produced a
visible splash without hitting anyone. The porter took the same
step on the same turn, at 28 HP, with the exact box and clay. Fresh
Continue kept the position, five turns of water, and cargo. The
porter delivered the same box to the shelf for the agreed seven
drams after the water dried. The ordinary save files and unrelated
tracked work matched their before-test hashes.

[Cast and crossing](candidate-01-crossing.png) · [Fresh Continue](candidate-02-fresh-continue.png) · [Delivery](candidate-03-delivered.png) · [Dry comparison](dry-01-crossing.png)

## Native tests

The original source failed the two new route cases and the added
wet-approach forecast assertion. The candidate passed all three.
The combined candidate run passed 209 cases. Three West Bank setup
failures reproduced in the same combined run on the original source,
before the tests reached routing. Both versions passed all three
West Bank cases when run separately.

[Observations](observations.json) · [Candidate suite](final.xml.gz) · [Original source control](combined-control.xml.gz)

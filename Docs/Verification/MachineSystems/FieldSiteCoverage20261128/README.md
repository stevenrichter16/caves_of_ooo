# Ground contact preview at the Stump

The action menu on the assigned box shows its weakest observed ground contact. Examine names each possible direction and rates the actual response there. This is a local placement preview for the ground-strike pilot. The coverage survey checks at most 49 cells when requested. There is no per-turn survey.

The run used a private fork of the [prepared Stump encounter](../FieldSiteContact20261128/README.md), seed 65, `Overworld.2.5.0`. At tick 8460, the harness raised the already supplied response `71588` to strength 6 and placed the observer at `(44,14)` without advancing time. The game had the original box `71584` at `(45,13)` and its exact perch `71585` inside. The bench stands in for a future player-built response. It gains defense only through the controlled assignment.

| Same box and response | Contacts rated 6/6 | Example contacts rated 0/6 |
| --- | --- | --- |
| West, `(43,13)` | Southwest, west, northwest | North, east, south |
| South, `(45,15)` | Southeast, south, southwest | North, east, west, northwest |

The player opened the exact box menu, used Examine, and closed it without spending a turn. Ordinary Move on the response used the map picker and its valid placement at `(45,15)`. The move took one action, from 8460 to 8470. The same box retained 14 HP and its one perch. The player stayed at 38 HP. Examine immediately reported the new ratings. Fresh title-screen Continue kept the fixture cell, exact contents and every rating, and reopening Examine spent no turn. Both arrangements had eight visible possible contacts and five at 0/6. The assigned strike remained pending. The two readings establish a placement effect while the earlier strike test establishes damage prevention at one contact.

Five native tests initially failed because the preview did not exist. The final suite selected 174 cases, with 173 passes, zero failures and one intentionally ignored save-contract generator. The seven dedicated tests cover exact ready range, temporary obstacles and closed doors, Solid and physics-only diagonals, unseen terrain, an enclosed footprint, and owner-only free reading. Independent review found the diagonal mismatch and checked the correction, archive and matched play receipts. Unity 6000.3.4f1 ran on Apple Silicon. All 880 ordinary Quick files, 87 pre-existing tracked edits and both preference files matched their starting bytes. The current Mac app stays `c216af284` at this milestone.

[Action menu](01-west-menu.png) · [West layout](02-west-examine.png) · [Moving the response](03-green-move.png) · [South layout](04-south-examine.png) · [Receipts and hashes](observations.json)

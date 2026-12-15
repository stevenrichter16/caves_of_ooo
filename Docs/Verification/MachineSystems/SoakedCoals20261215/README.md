# December 15 · Relighting a doused campfire in the Spread

A traveler has just put out a spreading fire. Can they use the remaining coals for supper without waiting for the whole site to dry? The old menu let them relight from the south fire or stoke with timber but hid both the striker and dry fire-moss. Waiting an action only brought moisture from 99% to 98%. Forcing a wait or requiring more timber would add a cost to two methods that the nearby flame avoided.

Controlled cooking starts the fuel in the hearth. Water stays on its surface until heat dries it. Lighting a torch, supplying fire-moss and setting an object ablaze keep their own restrictions. A nearby flame saves supplies. Once that flame is out, the traveler still has a reason to carry kindling. A free refill, a spreading flame or a hidden charge would defeat this choice.

## Matched walk

From an earlier controlled Workshop expedition, the traveler used fire-moss on the east campfire and doused it with one water. The same save at 4300 started each comparison at (15,15), with 343/400 HP. C east now offers Ignite with three choices. The log identifies the source separately from the coals.

| Action | East fuel | Moisture | Strikes | Fire-moss |
| --- | --- | --- | --- | --- |
| Back at 4300 | 8.625 | 99% | 12 | 2 |
| Wait to 4310 | 8.625 | 98% | 12 | 2 |
| Nearby flame to 4310 | 8.125 | 19% | 12 | 2 |
| Flint to 4310 | 8.125 | 19% | 11 | 2 |
| Fire-moss to 4310 | 8.125 | 19% | 12 | 1 |

All three reached 441.5 heat on fire 2738 with no spreading burn. Rest became available. Separate fresh Continues preserved the flint and moss results, including the unchanged timber and water. After 16 waits in another branch, the south fire had no fuel. An initial check wrongly expected it to be cold. It retained heat at 500.195 but no longer offered a flame. Only flint and moss remained. At 83% moisture the east coals still took one moss, reaching 441.5 at 4470.

## Verification and limits

The first test fixture referenced an internal field. Using the quoted source ID instead gave 17 expected failures and 39 controls. A second pass caught 12 wording failures after the nearby flame read as “campfire with campfire.” Final focused result 725/725. The native matrix covers FieldCampfire, CampHearth, SpreadCookingCoals and the glade’s finite Campfire with a nearby flame, torch, flint or moss. It checks cooking readiness, late refusal, invalid moisture, frozen targets, wet torch, permanent fire and rollback.

Independent source and recorded play reviews found no blocker. Private Mac GameBootstrap at 1280×800 exercised the field fire, three sources, Back, a wait and fresh Continue. Torch choice and cooking readiness were tested natively. Rest and the entire predicted burn were not exercised here. A traveler copy retained turn 24337, 11/43 HP, position, drams, 32 inventory entries and tracked effects. Four original hashes matched. No save format change, public build, full regression or performance claim.

Local runs under ~/coo-verification/runs/SoakedCoals20261215 include final-proof.log, remaining.log, confirmed.xml and confirmed-save-compatibility.json. The earlier wet-check.log is in TerrainNames20261215. Check the committed action alongside the menu whenever a single default can hide other compatible sources.

[Before, only the nearby flame appeared on this soaked fire.](01-before.png) · [Ignite offers three sources. Fire-moss costs one dry piece.](02-ignite.png) · [The flint striker went from 12 strikes to 11.](03-strike.png) · [After Continue, rest is available. About 17 turns of fire remain.](04-continue.png)

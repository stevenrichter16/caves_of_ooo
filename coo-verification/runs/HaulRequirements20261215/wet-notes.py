from note import *
from hashlib import sha256
assert list(records('red').values()).count('Failed')==17
assert list(records('reader-red').values()).count('Failed')==12
assert len(records('confirmed'))==725 and set(records('confirmed').values())=={'Passed'}
compat=json.loads((p/'confirmed-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
log=(p/'final-proof.log').read_text()
assert all('OK '+who in log for who in ('final-flint','final-flame','final-moss','final-wait','final-cancel','return-moss','return-flint'))
assert 'OK no-other-flame' in (p/'remaining.log').read_text()
record(['01-before','02-ignite','03-strike','04-continue'],
'''# December 15 · Relighting a doused campfire in the Spread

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
''',
'''## December 15 · A choice after dousing

The Spread fire kept its fuel and offered a nearby flame, a strike or one dry fire-moss. Waiting, Back and paid choices were compared at the same spot. Both paid results survived Continue. Private player and 725 focused passes.''',
'''## December 15 · Relight the remaining cooking fuel

Managed heat can start existing fuel while the surface is wet. A damp torch or wet fire-moss keeps its own ignition limit. The action preserves moisture for the ordinary heat tick. No recipe, machine status or save change.''',
'''## December 15 · Carry a backup for the fire

When the southern campfire burned out, the same eastern coals could still be relit from a striker or dry moss. The remaining fuel limits useful heat.''',
'''At the ferry near PeatWater20261215/bank-draw, read the chalked slate through ordinary controls. Compare its directions with C and Examine at the actual post and boards. Check both slate variants before changing a promise. Keep local flavor without inventing a ferry service.''',
'Choose a source after dousing',
'''The nearby flame previously hid two uses of the dry supplies in the pack. All three now light the same finite cooking fuel. An exhausted fire stops offering a nearby flame even while it retains heat.''')

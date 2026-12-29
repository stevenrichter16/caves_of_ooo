import sys, json, shutil
from pathlib import Path
import xml.etree.ElementTree as E
r=Path(__file__).parent
xml=E.parse(r/'verified.xml');x=xml.getroot();tests=xml.findall('.//test-case')
assert x.get('failed')=='0' and x.get('inconclusive')=='0' and [a.get('name') for a in tests if a.get('result')=='Skipped']==['GenerateSavedPartContract']
count=sum('CraftWith' in a.get('name') for a in tests)
p=Path('Docs/Verification/MachineSystems/CraftWith20261216')
p.mkdir(exist_ok=False)
for src,dest in [('last-wood/entry','01-menu'),('last-wood/hand-after','02-hand'),('no-station/blocked','03-forge'),('result/choice','04-condenser'),('result/product','05-pack')]:
 shutil.copyfile(r/(src+'.png'),p/(dest+'.png'))
state=json.loads((r/'live-traveler-save-compatibility.json').read_text())
details=f'''
## What happened at Sill

Private Mac GameBootstrap at (40,12), using isolated branches of the earlier camp tests. Inputs used the game's normal handlers. The menu captures come from the private player. The camp kit, spike, some of the clay and the comparison quantities came from controlled fixtures. No free acquisition of these supplies is implied.

- The [item menu](01-menu.png) offered **Craft with** on the supplied six timber. The ordinary book was unread on this branch. Back on the controller returned to timber with the same six units and no turn. Opening it again and making a [rough field haft](02-hand.png) spent one timber and one action, from 4300 to 4310. Five timber stayed selected and the haft went into the pack. A fresh Continue kept the exact two entries.
- The [tonic flask](03-forge.png) needed one clay and a working forge. The player had the clay. Confirming while away from a station explained the missing forge. Same stock and tick 4290. Escape returned to the selected ingredient.
- With a bench beside the player, the menu exposed a [steam condenser](04-condenser.png) from the clay even though the ordinary command belongs to an iron spike. A mouse selection and Make spent carried clay 15341 and spike 17601, once. The western box still held clay 17602. Carried weight fell from 23 to 21 lb. The clock advanced 4330 to 4340 and nearby enemies still acted. The [result](05-pack.png) and fresh Continue both showed one condenser 17603. Returning to an empty clay search after using the last piece had hidden the result in the first playtest. The revised flow reveals it.
- A first pre-change run at tick 4330 showed Examine, the two flask actions, storage, labeling and drop. There was no way to see the rest of the recipes from that clay.

## Checks and limits

Before the fix two real item menu assertions and the same-cell forge assertion failed. A wider run then caught four regressions in how players select a garment to coat. Moving the new action below a receiver’s existing choices kept its shortcuts intact. The broader final EditMode run passed **{x.get('passed')}** tests, including **{count} CraftWith** cases, in {float(x.get('duration')):.2f} seconds. The opt-in saved Part contract generator was skipped. The legacy station parity checks now explicitly enforce the changed same-cell and broken-still rules. Examples include every ingredient for the eight bench recipes, second stack selection, eight directions, anvil, village oven, changed fire position, late claims, protected inputs, toxic brew rejection, and each trap cartridge. These are focused checks, not the whole game suite. Village ovens and anvils were covered in native tests. Only the listed paths were played.

A separate copy of the traveler's save passed Continue and re-save at tick {state['tick']}, with {len(state['inventory'])} pack entries. Inventory identities and quantities, equipment, HP, drams, position and recorded weapon temper effects matched. All four original file hashes were unchanged. Private Apple silicon Mac only. No public build, Intel, Deck or performance claim. No change to the separate One/All work.

The menu here is for directly carried ingredients. Repair, Tinkering and fixed-site processes retain their own completion screens and conditions. A separate carried-storage menu is the next comparison. Neither the recipe index nor the camp box hint grants access to another container. Keep the distinction between seeing a use and authorizing its payment.
'''
(p/'README.md').write_text((r/'draft.md').read_text().rstrip()+'\n'+details)
print(len(tests),count,p)

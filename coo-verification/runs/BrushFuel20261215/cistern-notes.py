from note import *
from hashlib import sha256
assert list(records('red').values()).count('Failed')==10
assert len(records('confirmed'))==330 and set(records('confirmed').values())=={'Passed'}
compat=json.loads((p/'release-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
log=(p/'cisplay.log').read_text()
assert log.count('OK (')==5 and 'Traceback' not in log
for name,k in [('drinking-left-2',2),('drinking-left-1',1),('drinking-left-0',0),('post-drink-check',0),('filling-bottled',0),('post-fill-check',0),('old-empty-check',0)]:
 assert any(('cistern '+name+' ') in l and "('15068', "+str(k)+", (75, 15))" in l for l in log.splitlines())
assert "flasks post-fill-check [('10242', 12, 12, False), ('9873', 3, 12, True)]" in log
screen=(p/'show-volumes/flask-1.labels.txt').read_text()
assert '3/12 water' in screen and '12/12 brine' in screen
assert 'No water left.' in (p/'post-fill/dry-reader.labels.txt').read_text()
assert 'No water left.' in (p/'old-empty/dry-reader.labels.txt').read_text()
record(['01-full','02-last-drink','03-bottled','04-dry'],'''# How much water is left? · December 15

## A traveler stopping in the Beating

Can I fill this flask and still leave a drink for later? The old menu showed the amount that would fit in a vessel. A small opening can hide a larger reserve. With no empty vessel, the drink offered no count. When it disappeared, the old description still said there was water.

A nearby traveler can now read the reserve before acting. C and Examine use the same quantity. An owned pool takes precedence over well stock even at zero. A structural fault or ice may block access without emptying a supply. Infinite wells get no invented count. The old default cistern description is recognized at display time. Authored replacements and stored text survive. No water, timing, refill or save rule changed.

## Two choices at the same source

An older private expedition reached the wayside cistern in Overworld.17.13.0. From the [previous walk](../BeatingFloor20261215/README.md) at (76,16), the traveler interacted northwest with cistern 15068 at (75,15). The pre-change walk drained the source and reproduced the stale description. These checks reused the same save at 2770, with no Parched stacks, 16/40 HP, an empty flask and a full flask of brine.

* **Drink here.** The menu went from three to two to one to empty. Three free drinks left the time and flasks unchanged. Both the drink and the draw disappeared. A fresh Continue showed an empty cistern.
* **Take the water.** Starting again at three, filling flask 9873 used one action. A scorpion hit for two while the clock advanced to 2780. The traveler had 14/40 HP. After Continue, the pack showed 3/12 water and 12/12 brine in separate flasks. The same cistern remained empty.
* **Return on an older save.** Continue from the already empty pre-change branch also reported no water. The description no longer promises a drink. No special conversion was required.

One choice let the traveler stay still without giving the scorpion a turn. The other put three units in the pack to take away. A count that merely tracked free space in the flask would hide that difference. Show what remains at the source separately from what fits in the destination.

## Checks and limits

Ten expected failures and 51 passing controls before the change. All 330 focused native cases passed. An added test initially expected a document in four cases where the game correctly withheld it. The final test expressly requires no document for those hidden or mismatched subjects. The family includes the well, cistern, drovers’ trough, grove seep, tank brocchinia and the two repair wells. Coverage includes exhausted pools with positive spare stock, inaccessible sources, invalid ownership, old and custom descriptions and viewer disclosure.

Independent source and recorded-play reviews completed. Private Apple silicon GameBootstrap player with ordinary controls. The live comparison covered the cistern only. It did not measure thirst relief, replenishment or later use of the bottled water. A separate traveler copy continued and resaved at 24337 with 11/43 HP, 32 carried entries, the same location, drams and checked effects. Four production save hashes matched. No public build or full regression in this check. Raw results and screenshots are in ~/coo-verification/runs/CisternReadout20261215.
''',
'''## December 15 · Water left at a wayside stop

The covered cistern now counts down through the last drink. A separate draw put all three units in a flask and kept the brine separate. Continue preserved depletion on both branches and on a pre-change empty save. All 330 focused cases passed. Private player only.''',
'''## December 15 · Separate reserve from access

C and Examine now show the physical reserve of nearby, visible finite wells. The quantity belongs to the source. It does not depend on flask capacity or grant permission to draw. No machine dependency or acceptance changed.''',
'''## December 15 · Plan the next stop

A traveler can see whether filling a flask will exhaust the supply. Three drinks at the covered cistern passed no time. Bottling all three cost one action and carried water onward.''',
'''Compare bare terrain in C and the Examine log. The earlier walk at BeatingFloor20261215/exposed/deeper.labels.txt printed “You see a sand.” Preserve real object names, counts and custom descriptions. Then change environments and try an ordinary field action in the Spread, such as using a carried ignition source with damp fuel. Check prior evidence before choosing the interaction.''',
'Read the remaining water before drawing',
'''The covered cistern shows three, two, one and empty. On a second branch the pack kept 3/12 water and 12/12 brine. Old empty saves agree. The same reader covers the seven well types and their finite variants.''')

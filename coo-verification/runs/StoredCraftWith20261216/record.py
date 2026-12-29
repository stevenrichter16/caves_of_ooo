from pathlib import Path
import xml.etree.ElementTree as ET
import json,shutil
r=Path(__file__).parent
xml=ET.parse(r/'release-ui.xml')
x=xml.getroot()
assert x.get('failed')=='0' and x.get('inconclusive')=='0'
tests=xml.findall('.//test-case')
skips=[t.get('name') for t in tests if t.get('result')=='Skipped']
count=sum('StoredCraftWith' in t.get('name') and t.get('result')=='Passed' for t in tests)
assert count==22
trav=json.loads((r/'verified-traveler-save-compatibility.json').read_text())
d=Path('Docs/Verification/MachineSystems/StoredCraftWith20261216')
files=[('first/before','01-before'),('final/preview','02-preview'),('final/ready','03-ready'),('final/made','04-result')]
assert all((r/(src+'.png')).is_file() for src,_ in files)
d.mkdir(exist_ok=False)
for src,title in files:shutil.copyfile(r/(src+'.png'),d/(title+'.png'))
details=f"""
## Checks and limits

- Eight of nine initial item-menu tests reproduced the missing option. The borrowed-material control already passed. The first implementation missed six ingredient cases and split a two-timber selection if one unit could fit in another stack. The second test run reproduced all seven.
- All 22 stored ingredient cases passed in the wider focused run. It passed {x.get('passed')} tests in {float(x.get('duration')):.1f} seconds with {len(skips)} skipped. This includes satchels, chests, camp boxes and baskets, late claims, a changed quantity, a changed label, movement between holders, locking and both full and partial merge cases. Both perch species, pale-salt, short sword, empty flask, brine, clay and spike offered matching recipe sets before and after stowing. Station, recipe and ordinary withdrawal tests ran alongside them.
- A separate traveler copy passed Continue and saving again at tick {trav['tick']}. The {len(trav['inventory'])} inventory entries, equipment, location, money, health and recorded quench effects matched. All four original hashes matched. No save format change. This check used a private Apple silicon Mac player. The public build is unchanged. No full regression, Intel or Deck run.
- The additional entry is for directly accessible contents in a carried holder. The Take step moves the displayed stack. It does not craft, spend a turn, or charge a box on the ground. Only supported camp jobs can draw in place. Keep ordinary Take, direct actions and separate Pack recipes.
"""
(d/'README.md').write_text((r/'notes.md').read_text().strip()+'\n'+details)
docs={
'PLAYER-ACTION-AUDIT-PLAN':'After picking up a loaded camp box, could the traveler check what the clay makes without moving it first? The old child menu offered only Take, Label and Back. Open Craft with to preview, then choose whether to take the displayed stack and review the same recipe. Back keeps the clay in place. One separate Make uses the ordinary action. See the matched stock, payment, reload and limits in',
'MACHINE-SYSTEMS-DESIGN':'A recipe can describe what an ingredient is good for separately from whether it can be spent here. For carried storage, preview a specific holder and stack. Recheck before moving it, keep the selected quantity together and follow the actual recipient of any merge. Use normal payment at Make. See',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'Craft with now covers accessible contents in four carried storage types. A preview cannot spend pack substitutes. The player decides whether to move the stack and review the selected recipe. Keep ground storage and in-place payment separate. See',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'Travelers can explore work from supplies inside a carried container and decide which stack to unpack. The storage transfer and the work remain separate. This adds no station access or unlock. See'
}
paths=[]
for name,notes in docs.items():
 p=Path('Docs')/(name+'.md')
 anchor='## December 16 · Craft with an ingredient'
 t=p.read_text()
 assert anchor in t and 'StoredCraftWith20261216' not in t
 p.write_text(t.replace(anchor,'## December 16 · Ingredients in carried storage\n\n'+notes+' [the camp box playtest](Verification/MachineSystems/StoredCraftWith20261216/README.md).\n\n'+anchor,1))
 paths.append(p)
(r/'all').write_text((r/'owned').read_text().strip()+'\n'+'\n'.join(map(str,paths+sorted(d.glob('*'))))+'\n')
print(d,x.get('passed'),skips)

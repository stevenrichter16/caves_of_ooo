import json,sys,hashlib,pathlib,shutil
from pathlib import Path
d=Path(__file__).parent
archived=['empty','right','place','auto','cancel','torch','shield','buckler','two']
for name in archived:
 x=d/('re-'+name)
 assert (x/'match.txt').exists() and (x/'continued.order').read_bytes()==(d/name/'saved.order').read_bytes()
 assert all('Exception:' not in (p/'Player.log').read_text() for p in (x,d/name))
check=json.loads((d/'rescue-final-save-compatibility.json').read_text())
assert check['tick']==24337 and check['drams']==705 and len(check['inventory'])==32
assert len([x for x in check['tempered'] if x[1]=='ShortSword' and len(x[-1])==3])==1
original=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
finger=json.loads((d/'production-before.json').read_text())
assert len(finger)==4 and all(hashlib.sha256((original/k).read_bytes()).hexdigest()==v for k,v in finger.items())
folder=Path('Docs/Verification/MachineSystems/CombatHands20261216')
link='[Play record and limits](Verification/MachineSystems/CombatHands20261216/README.md).'
heading='## December 16 · Which hand attacks first?'
docs={
 'MACHINE-SYSTEMS-DESIGN':"A hand can be empty and still make the main attack. Equipment now reads the same ordinary attack sequence as combat. Previewing a placement considers every claimed slot and every item it would displace. A supporting hand contributes no extra swing. A torch or buckler can leave the wearer’s natural attack available. Existing accuracy and skill rules still apply.",
 'MACHINE-SYSTEMS-EXECUTION-PLAN':"Equipment now shows which hand leads, the chance for another swing and when a hand only supports an item. Checked all 47 hand items in both hands. Private Mac play at Gleaners’ compared eight attacks and a cancelled change. Nine fresh Continues and the isolated traveler copy matched. 970 focused passes, one optional generator skipped. Public build unchanged. Next compare Disarm with what the opponent can still use.",
 'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':"In Gleaners’ dispatch yard, the player can keep the hatchet in the main hand and add a dagger, or use Choose a slot to make the dagger lead. Both choices show the hand’s role before committing. Attacking in place still costs one action. The same rule covers a traveler carrying only a torch or buckler.",
 'PLAYER-ACTION-AUDIT-PLAN':"**Attempt.** Remove a hatchet and fight with the remaining dagger. **Before.** Equipment said the left hand was empty. The next attack started with that fist, while the right dagger had a 15% chance to swing. **Change.** Show the actual roles on both hands and before automatic placement, manual selection and replacement. **Example.** Choosing the left hand put the dagger first for 6 damage. The other fist added 1. An empty controller target and cancelling replacement both spent no time. The same rule covered all 47 hand items in both positions. The torch, buckler and shared greatsword were supplied controls. Nine fresh Continues matched. Existing swing odds remain unchanged."
}
writes={}
for key,note in docs.items():
 f=Path('Docs')/(key+'.md');t=f.read_text();assert heading not in t
 block=heading+'\n\n'+note+' '+link+'\n\n'
 if key=='PLAYER-ACTION-AUDIT-PLAN':
  i=t.index('Try fighting empty-handed.');j=t.index('## December 16 · Why am I still losing HP on dry ground?',i)
  assert len(t[i:j])<500
  t=t[:i]+'Try Disarm against a scrabbler holding two items. Check what drops, where it lands, what can still attack and whether the player can retrieve it after Continue. Compare a single held item and a creature with only natural attacks. Keep occupied escape attempts and water replacing mire as separate follow-ups.\n\n'+block+t[j:]
 else:
  assert t.startswith('## December 16 · Why am I still losing HP on dry ground?')
  t=block+t
 writes[f]=t
folder.mkdir(exist_ok=False)
for f,t in writes.items():f.write_text(t)
for old,new in [('reverse/taken','1-before'),('right/view','2-roles'),('place/manual','3-choose'),('place/report','4-contact'),('two/view','5-support')]:shutil.copyfile(d/(old+'.png'),folder/(new+'.png'))
s=(d/'hand-record.md').read_text().replace('Private Apple silicon player','Private Apple M5 player').replace('The first focused run','Independent design, code and recorded play reviews checked the role wording, the shared rules and the encounter. The first focused run').replace('Their purpose is to check who attempted each swing, not to rank loadouts.', 'They establish which hands attempted a swing. They cannot measure its probability or rank loadouts.')
(folder/'README.md').write_text(s)
lst=(d/'owned').read_text().splitlines()+[str(f) for f in writes]+[str(f) for f in sorted(folder.iterdir())]
assert len(lst)==18
(d/'all').write_text('\n'.join(lst)+'\n')
print('Nine game states and four original files confirmed. Selected',len(lst),'paths.')

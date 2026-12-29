import sys,pathlib,shutil,json,hashlib
from pathlib import Path
d=Path(__file__).parent
for p,q in [('single','re2-single'),('pair-real','re2-pair-real'),('re2-single','re2-re2-single')]:
 assert (d/q/'match.txt').exists() and (d/q/'continued.order').read_bytes()==(d/p/'saved.order').read_bytes()
assert 'dagger (x2)' in (d/'re2-re2-single'/'continued.txt').read_text()
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
assert all(hashlib.sha256((orig/k).read_bytes()).hexdigest()==v for k,v in json.loads((d/'production-before.json').read_text()).items())
folder=Path('Docs/Verification/MachineSystems/CombatDisarm20261216')
link='[Play record and limits](Verification/MachineSystems/CombatDisarm20261216/README.md).'
h='## December 16 · What did Disarm knock loose?'
notes={
 'MACHINE-SYSTEMS-DESIGN':"Disarm removes one held melee weapon. Marlbacks’ digging claws remain available, as do other held weapons. The reader and log distinguish those cases without exposing the rest of a hidden inventory. Old stock claw names now match fresh ones while keeping the original identities.",
 'MACHINE-SYSTEMS-EXECUTION-PLAN':"The scrabbler had a dagger and natural claws. Disarm dropped that dagger. Adjacent pickup merged it with the traveler’s own dagger. A supplied second weapon stayed put. 630 focused passes, one optional skip, three outcome reloads and isolated traveler copy. Private Mac only. Next check how skill interruption affects a dropped item’s ownership.",
 'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':"In Gleaners’ yard, a traveler could leave the opponent’s dropped dagger or spend a turn picking it up under attack. The skill now explains why taking one item away does not remove every threat.",
 'PLAYER-ACTION-AUDIT-PLAN':"**Attempt.** Use Disarm after seeing a scrabbler attack with a dagger and a “digging rake.” **Before.** The rake sounded like a second item and the combat log said “You disarms.” **Change.** Identify both marlback claw types as claws and name the one actual drop. **Example.** The dagger dropped. Its former owner hit for 5 with a digging claw. After Continue the traveler picked the dagger up into an existing stack and lost 2 more HP. A supplied second item remained equipped. The fresh and saved readers agree."
}
writes={}
for k,note in notes.items():
 f=Path('Docs')/(k+'.md');s=f.read_text();assert h not in s
 block=h+'\n\n'+note+' '+link+'\n\n'
 if k=='PLAYER-ACTION-AUDIT-PLAN':
  a=s.index('Try Disarm against a scrabbler');b=s.index('## December 16 · Which hand attacks first?',a);assert b-a<500
  s=s[:a]+'Check an interrupted item drop. If a target moves or the destination changes during an equipment event, verify custody, time, cooldown, the log and Continue. Separate ordinary pickup and recovery from an actual failed transfer. Keep occupied escapes and water replacing mire as separate follow-ups.\n\n'+block+s[b:]
 else:assert s.startswith('## December 16 · Which hand attacks first?');s=block+s
 writes[f]=s
folder.mkdir(exist_ok=False)
for f,text in writes.items():f.write_text(text)
for source,target in [('old/report','1-before'),('manual-after/pick','2-book'),('single/report','3-claws'),('re2-single/pick','4-pick'),('re2-single/report','5-reply')]:shutil.copyfile(d/(source+'.png'),folder/(target+'.png'))
shutil.copyfile(d/'disarm-record.md',folder/'README.md')
(d/'all').write_text((d/'owned').read_text()+'\n'.join([str(f) for f in writes]+[str(f) for f in sorted(folder.iterdir())])+'\n')

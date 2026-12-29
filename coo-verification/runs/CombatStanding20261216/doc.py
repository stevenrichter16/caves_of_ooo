from pathlib import Path
import shutil, subprocess, xml.etree.ElementTree as ET
d=Path(__file__).parent
rec=Path('Docs/Verification/MachineSystems/CombatStanding20261216')
link='[Play record and screenshots](Verification/MachineSystems/CombatStanding20261216/README.md).'
title='## December 16 · The guest’s gift at maximum standing'
prior='## December 16 · How much armor actually changed?'
texts={
'MACHINE-SYSTEMS-DESIGN':'A completed deed and a change in standing are separate results. Keep the gift and report only the faction points actually credited or lost. Tier changes get their own line.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'A host defending a guest south of the First Tent still receives 40 drams at maximum standing. A pursuer who fled alive kept the claim open. Each involved faction can move independently.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'Replayed the defended guest at the cap, near the limits, crossing tiers and at all limits. Continue and another wait retained the one gift. Private Mac, traveler copy and PASSCOUNT focused passes with one opt-in skip. Public build unchanged.',
'PLAYER-ACTION-AUDIT-PLAN':'**Attempt.** Defend a guest when Tent-Right already holds the host in highest regard. **Before.** The log claimed a gain at 200. **Change.** Each faction reports only actual movement. **Example.** The host at 199 gained one and the host at 200 gained none. Both kept the 40 drams. **Coverage.** Four controlled outcomes, including a floor, separate attitudes and an unpaid escape, plus Continue. **Next.** Check replacement of a harmful coating.'}
root=ET.parse(d/'revised.xml').getroot()
assert root.get('passed')=='351' and root.get('failed')=='0' and root.get('skipped')=='1'
passes=root.get('passed')
for name in ['proof-cap-1','proof-near-2','proof-tier-1','proof-floor-1','revised-tier-1']:
 old=(d/name/'guest.txt').read_text().splitlines()[-1]
 a,b=(d/('again-'+name)/'guest.txt').read_text().splitlines()
 assert 'paid=True' in old and 'money=40' in old and old.split(' ',1)[1]==a.split(' ',1)[1]
 assert old.split('money=')[1].split('|')[0]==b.split('money=')[1].split('|')[0] and 'paid=True' in b
assert (d/'proof-near-2/defended.txt').read_text().count('by 1.')>=3
assert 'Your reputation' not in (d/'proof-floor-1/defended.txt').read_text()
assert 'standing with Tent-Right is now Loved' in (d/'revised-tier-1/defended.txt').read_text()
for x in ['play.log','revised-play.log']:assert '4 save hashes match' in (d/x).read_text()
notes={}
for k,v in texts.items():
 p=Path('Docs')/(k+'.md');s=p.read_text();assert subprocess.check_output(['git','show','HEAD:'+str(p)])==p.read_bytes()
 a=s.index(prior)
 if k.startswith('PLAYER'):
  lead=s[:s.index('## Next combat checks')]+'''## Next combat checks

Check whether a traveler can tell when water replaces damaging mire. Compare a smaller splash, a light source and an old resin effect.

'''
 else:assert a==0;lead=''
 notes[p]=lead+title+'\n\n'+v.replace('PASSCOUNT',passes)+' '+link+'\n\n'+s[a:]
shots=[('../CombatGuest20261216/stand-1/defended','01-before'),('proof-near-2/history','02-partial'),('revised-tier-1/history','03-tier'),('proof-floor-1/defended','04-gift')]
body=(d/'record.body').read_text().replace('PASSCOUNT',passes)
for s,n in shots:assert (d/(s+'.png')).is_file() and n+'.png' in body
rec.mkdir(exist_ok=False)
for s,n in shots:shutil.copyfile(d/(s+'.png'),rec/(n+'.png'))
for p,s in notes.items():p.write_text(s)
(rec/'README.md').write_text(body)
files=(d/'owned').read_text().splitlines()+[str(p) for p in notes]+sorted(str(p) for p in rec.iterdir())
assert len(files)==13
(d/'all').write_text('\n'.join(files)+'\n')

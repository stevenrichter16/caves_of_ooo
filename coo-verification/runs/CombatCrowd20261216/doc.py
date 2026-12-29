from pathlib import Path
import shutil, subprocess, xml.etree.ElementTree as ET
d=Path(__file__).parent
rec=Path('Docs/Verification/MachineSystems/CombatCrowd20261216')
link='[Play record and screenshots](Verification/MachineSystems/CombatCrowd20261216/README.md).'
title='## December 16 · Which sari-snake took the hit?'
prior='## December 16 · Did the water wash the mire off?'
texts={
'MACHINE-SYSTEMS-DESIGN':'An observed collision between identically named creatures now gives each loss a role. Both must be visible together at contact and each loss must still be visible when reported. No actor IDs or guessed positions.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'At North Works two sari-snakes can occupy the same bearing and move before the next input. The log distinguishes who lost health in the collision. Next, compare cooking from the pack with using an owned camp chest.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'The user switched the scheduled audit to using nearby supplies. Start at a camp chest, fire and workbench. Combat is parked after the same-name collision fix. Five isolated reloads, a traveler copy and PASSCOUNT focused passes with one skip. Private Mac only.',
'PLAYER-ACTION-AUDIT-PLAN':'**Attempt.** Identify each hit in a line of sari-snakes. **Before.** Both amounts had the same subject. **Change.** Use the two witnessed roles and recheck each loss. **Example.** The snake in the way lost 5 and the slammed one lost 3. **Coverage.** A longer push, death, hidden blocker, obstacle, open path, cancellation, keyboard and simulated controller confirmation. Stun and later events still use the usual names.'}
root=ET.parse(d/'proof.xml').getroot()
assert root.get('failed')=='0' and root.get('skipped')=='1' and root.get('passed')=='407'
passes=root.get('passed')
for name in ['pair','step','weak','alone','cancel']:
 assert (d/('proof-'+name)/'result.obs').read_bytes()==(d/('loaded-proof-'+name)/'before.obs').read_bytes()
assert '4 save hashes match' in (d/'play.log').read_text()
assert 'takes 6 impact damage.' in (d/'accepted-pad/report.labels.txt').read_text()
assert '42 XP' in (d/'proof-weak/report.labels.txt').read_text()
notes={}
for k,v in texts.items():
 p=Path('Docs')/(k+'.md');s=p.read_text();assert subprocess.check_output(['git','show','HEAD:'+str(p)])==p.read_bytes()
 a=s.index(prior)
 if k.startswith('PLAYER'):
  lead=s[:s.index('## Next combat checks')]+'''## Next checks at camp

Use nearby supplies without first moving them into the pack. Try one action at a time. Cook from an owned chest, fill from a stored vessel, return an output to storage, then locate a missing ingredient. Preview exactly what will move and where. Check partial stacks, full packs, permissions, cancellation and Continue. Combat is parked.

'''
 else:assert a==0;lead=''
 notes[p]=lead+title+'\n\n'+v.replace('PASSCOUNT',passes)+' '+link+'\n\n'+s[a:]
shots=[('old-pair/report','01-before'),('proof-pair/report','02-pair'),('proof-weak/report','03-defeat'),('proof-hidden/report','04-hidden')]
body=(d/'record.body').read_text().replace('PASSCOUNT',passes)
for s,n in shots:assert (d/(s+'.png')).is_file() and n+'.png' in body
rec.mkdir(exist_ok=False)
for s,n in shots:shutil.copyfile(d/(s+'.png'),rec/(n+'.png'))
for p,s in notes.items():p.write_text(s)
(rec/'README.md').write_text(body)
files=(d/'owned').read_text().splitlines()+[str(p) for p in notes]+sorted(str(p) for p in rec.iterdir())
assert len(files)==13
(d/'all').write_text('\n'.join(files)+'\n')

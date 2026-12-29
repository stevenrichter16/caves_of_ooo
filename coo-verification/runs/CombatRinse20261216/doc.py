from pathlib import Path
import shutil, subprocess, xml.etree.ElementTree as ET
d=Path(__file__).parent
rec=Path('Docs/Verification/MachineSystems/CombatRinse20261216')
link='[Play record and screenshots](Verification/MachineSystems/CombatRinse20261216/README.md).'
title='## December 16 · Did the water wash the mire off?'
prior='## December 16 · The guest’s gift at maximum standing'
texts={
'MACHINE-SYSTEMS-DESIGN':'A larger dose replaces the previous coating. A tie or smaller dose leaves it active. Visible contacts now name the liquid that remains. Stat changes, light and resin’s remembered health follow the active liquid. Only the coating’s own light can be removed. Total mixed volume and the spent rescue guard keep their existing rules.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'At the peat bank the traveler can head for dry ground or wade through nearby water. With 23 mire, walking onto the bank cost one more HP. Water kept the traveler at 38. With a thicker coating, the same step left the mire active. The log makes that distinction with existing local resources.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'Compared walking onto the bank with stepping into water, then checked thicker mire, ichor and resin under controlled conditions. Four exact Continue comparisons and a traveler copy on a private Apple M5 Mac build. PASSCOUNT focused passes with one optional skip. Public build unchanged.',
'PLAYER-ACTION-AUDIT-PLAN':'**Attempt.** Walk out of damaging mire into water. **Before.** The traveler could tell they were wet, but could not tell which coating remained. A change could also leave a glow or the wrong remembered HP. **Change.** Identify the remaining liquid and switch its effects together. **Example.** Water saved one HP compared with the bank. More mire kept hurting through the same step. **Coverage.** Ordinary and controlled walks, four reloads, all 30 liquid definitions, hidden subjects, replacement lights, old snapshots and independent review. **Next.** Distinguish identical creatures in a collision.'}
root=ET.parse(d/'confirmed.xml').getroot()
assert root.get('failed')=='0' and root.get('skipped')=='1' and int(root.get('passed'))>=440
passes=root.get('passed')
for name in ['water','short','glow','resin']:
 assert (d/('proof-'+name)/'outcome.obs').read_bytes()==(d/('loaded-proof-'+name)/'continued.obs').read_bytes()
assert '4 save hashes match' in (d/'play.log').read_text()
notes={}
for k,v in texts.items():
 p=Path('Docs')/(k+'.md');s=p.read_text();assert subprocess.check_output(['git','show','HEAD:'+str(p)])==p.read_bytes()
 a=s.index(prior)
 if k.startswith('PLAYER'):
  lead=s[:s.index('## Next combat checks')]+'''## Next combat checks

Distinguish the two visible sari-snakes when a collision names the same species twice. Use the prior Slam encounter and check the timing of each log line.

'''
 else:assert a==0;lead=''
 notes[p]=lead+title+'\n\n'+v.replace('PASSCOUNT',passes)+' '+link+'\n\n'+s[a:]
shots=[('proof-bank/outcome','01-bank'),('proof-water/outcome','02-water'),('proof-short/outcome','03-short'),('proof-resin/outcome','04-resin')]
body=(d/'record.body').read_text().replace('PASSCOUNT',passes)
for s,n in shots:assert (d/(s+'.png')).is_file() and n+'.png' in body
rec.mkdir(exist_ok=False)
for s,n in shots:shutil.copyfile(d/(s+'.png'),rec/(n+'.png'))
for p,s in notes.items():p.write_text(s)
(rec/'README.md').write_text(body)
files=(d/'owned').read_text().splitlines()+[str(p) for p in notes]+sorted(str(p) for p in rec.iterdir())
assert len(files)==13
(d/'all').write_text('\n'.join(files)+'\n')

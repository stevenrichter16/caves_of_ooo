from pathlib import Path
import shutil, subprocess, xml.etree.ElementTree as ET
d=Path(__file__).parent
rec=Path('Docs/Verification/MachineSystems/CombatTruce20261216')
ref='[Play record and screenshots](Verification/MachineSystems/CombatTruce20261216/README.md).'
title='## December 16 · The salt-carrier is here when you agree to help'
previous='## December 16 · Can I wait beside a friend while Berserk?'
entries={
'MACHINE-SYSTEMS-DESIGN':"The person an accepted job asks you to protect should be present when you can act. Invite the designated guest once on open ground. Start the three-day protection clock on actual acceptance. Keep host identity, the placement record and job credit distinct. The First Tent still offers payment and the oath cord as alternatives.",
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':"A sworn host can resolve The Clan at the Poles without leaving the First Tent or paying the clan. The protected carrier persisted through reward collection. A second, unrelated wayfarer claimed protection through an ordinary crossing into Beating ground. Use that encounter to test pursuit. Existing machine dependencies and acceptance gates remain unchanged.",
'MACHINE-SYSTEMS-EXECUTION-PLAN':"The First Tent guest appears on acceptance and on Continue for earlier work with no placement yet. The job waits for a real oath. Checked cancellation, refusal, a successful retry, the 2,200 XP reward, reloads and an isolated traveler copy. Corrected the existing visibility setup for a thirst test after reproducing it on 0a49c6d1f. Final checks passed 550 with one generator skipped. Private Mac only. Public package remains fbe40f122.",
'PLAYER-ACTION-AUDIT-PLAN':"**Attempt.** Protect the salt-carrier named in a job. **Before.** The cord appeared but she required leaving the map and returning. The host and objective disagreed about when to act. An unsuccessful oath could claim success. **Fix.** Invite the job’s guest at acceptance, restore never-placed guests on older open saves, explain Extend the Cloth and check the actual protection. **Example.** At (18,13) I turned east. The carrier kept 3,590 ticks of protection through Continue. Reporting earned 2,200 XP once. **Coverage.** Sworn and unsworn acceptance, cancellation, controlled refusal, retry, existing and missing guests, reward, Continue and a separate traveler copy. Active pursuit remains open."
}
paths=[];plans={}
for name,body in entries.items():
 p=Path('Docs')/(name+'.md');s=p.read_text();paths.append(str(p));assert subprocess.check_output(['git','show','HEAD:'+str(p)])==p.read_bytes()
 section=title+'\n\n'+body+' '+ref+'\n\n'
 assert title not in s
 if name.startswith('PLAYER'):
  a=s.index('## Next combat checks');b=s.index(previous,a)
  assert 'First Tent' in s[a:b]
  s=s[:a]+'''## Next combat checks

South of the First Tent a hunted wayfarer actually claimed the traveler’s cloth. Follow that exact incident. Who stops pursuing, who remains dangerous and what can the player tell from Look? Compare waiting, leaving and Continue. See the CombatTruce20261216 real-claim checkpoint.

'''+section+s[b:]
 else:
  assert s.startswith(previous);s=section+s
 plans[p]=s
assert not rec.exists()
items=[('direction/terms','01-instructions'),('trial-started/present','02-present'),('trial-swear/protect','03-oath'),('guest-look/focus','04-continue'),('paid/collected','05-paid')]
for src,dst in items:assert (d/(src+'.png')).is_file() and dst+'.png' in (d/'receipt.md').read_text()
r=ET.parse(d/'retained.xml').getroot()
assert r.get('failed')=='0' and r.get('skipped')=='1' and r.get('passed')=='550'
assert (d/'verified').read_text().strip().endswith('Verified')
rec.mkdir(exist_ok=False)
for src,dst in items:shutil.copyfile(d/(src+'.png'),rec/(dst+'.png'))
shutil.copyfile(d/'receipt.md',rec/'README.md')
for p,s in plans.items():p.write_text(s)
files=(d/'owned').read_text().splitlines()+paths+sorted(str(f) for f in rec.iterdir())
assert len(files)==18
(d/'all').write_text('\n'.join(files)+'\n')

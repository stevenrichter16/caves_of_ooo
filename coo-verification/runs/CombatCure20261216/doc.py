from pathlib import Path
import shutil, subprocess, xml.etree.ElementTree as ET
d=Path(__file__).parent
rec=Path("Docs/Verification/MachineSystems/CombatCure20261216")
ref='[Play record and screenshots](Verification/MachineSystems/CombatCure20261216/README.md).'
title='## December 16 · Did one leaf cure me twice?'
previous='## December 16 · Can I walk out of confusion vapor?'
entries={
'MACHINE-SYSTEMS-DESIGN':"A remedy reports the item used. Each condition reports its own recovery once, when the original effect actually leaves. A second exposure can follow immediately. Report both events in order to someone able to see the patient. A bottle belongs to the drinker and only a player pack return needs a receipt.",
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':"At North Works, walking out of vapor conserves absentmint. A leaf restores defenses sooner in the tested encounter. A later cloud can take them down again. A patchbearer can use a real dose while searching behind cover and keep the empty flask. Its treatment is visible only to an observer.",
'MACHINE-SYSTEMS-EXECUTION-PLAN':"Resolved the double recovery after absentmint. Checked ten authored remedies, separate poisons, actual re-exposure, water relief and patient visibility. Nine private encounter reloads and an isolated traveler copy matched. The public Mac remains at fbe40f122. Next compare what Berserk says about control with a wait beside a friend.",
'PLAYER-ACTION-AUDIT-PLAN':"**Attempt.** Spend one leaf to restore defenses, or walk away and keep it. **Before.** One dose announced recovery twice. Antidote and Panacea could promise success with nothing to clear. Another actor’s bottle could sound like a gift to the traveler. **Fix.** Show each real recovery once. Separate ordinary poison from gas poisoning. Keep hidden treatment private. **Example.** One leaf brought dodge from 8 to 11. A fresh cloud reduced it to 8 again. A patchbearer used its antidote in both trials, but only the visible drink appeared in the log. **Coverage.** Native checks across ten remedies, cancellation, water, mixed ailments, remaining effects, two sight conditions, nine separate encounter reloads and a traveler copy."
}
paths=[];plans={}
for name,body in entries.items():
 p=Path('Docs')/(name+'.md');s=p.read_text();paths.append(str(p));assert subprocess.check_output(['git','show','HEAD:'+str(p)])==p.read_bytes()
 section=title+'\n\n'+body+' '+ref+'\n\n'
 assert title not in s
 if name.startswith('PLAYER'):
  a=s.index('## Next combat checks');b=s.index(previous,a)
  assert 'absentmint' in s[a:b]
  s=s[:a]+'''## Next combat checks

Can I wait beside a friend while Berserk? Compare the description, actual control, Strength, dodge and remaining turns with an ordinary wait and a retreat. Check a refused effect, cooldown, observation and Continue.

'''+section+s[b:]
 else:
  assert s.startswith(previous);s=section+s
 plans[p]=s
assert not rec.exists()
items=[('before-step/report','01-before'),('proof-step/report','02-one-leaf'),('proof-cloud/fresh','03-new-cloud'),('proof-panacea/report','04-panacea'),('proof-venom/again','05-in-sight'),('proof-venomcover/again','06-behind-cover')]
for src,dst in items:assert (d/(src+'.png')).is_file() and dst+'.png' in (d/'receipt.md').read_text()
r=ET.parse(d/'retained.xml').getroot()
assert r.get('failed')=='0' and r.get('skipped')=='1' and int(r.get('passed'))>=1508
receipt=(d/'receipt.md').read_text().replace('FINAL_COUNT',format(int(r.get('passed')),','))
rec.mkdir(exist_ok=False)
for src,dst in items:shutil.copyfile(d/(src+'.png'),rec/(dst+'.png'))
(rec/'README.md').write_text(receipt)
for p,s in plans.items():p.write_text(s)
files=(d/'owned').read_text().splitlines()+paths+sorted(str(f) for f in rec.iterdir())
assert len(files)==20
(d/'all').write_text('\n'.join(files)+'\n')

from pathlib import Path
import shutil, subprocess, xml.etree.ElementTree as ET
d=Path(__file__).parent
rec=Path('Docs/Verification/MachineSystems/CombatFrenzy20261216')
ref='[Play record and screenshots](Verification/MachineSystems/CombatFrenzy20261216/README.md).'
title='## December 16 · Can I wait beside a friend while Berserk?'
previous='## December 16 · Did one leaf cure me twice?'
entries={
'MACHINE-SYSTEMS-DESIGN':"Berserk changes Strength and dodge while the player retains control. Show the actual modifiers and time left. For actions whose sole result is an effect on the caster, charge the turn and cooldown only when the effect starts or refreshes. Check perception separately when a creature enters and leaves the state.",
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':"A traveler can choose to trade dodge for Strength beside a recruit without an automatic attack. A matched wait and a diagonal step preserved Kesset’s Stay order and 13 HP. A North Works breacher chose the same ability. Check whether accepted guest-right changes an active pursuit just as reliably. Machine and route gates are unchanged.",
'MACHINE-SYSTEMS-EXECUTION-PLAN':"Fixed the false Berserk warning, unseen creature messages and the lost action on controlled refusals of Berserk, Hibernate and Hearthwarm. Verified active saves from before and after the fix, expiry, two creature reloads and an isolated traveler copy. Native checks passed 724 with one generator skipped. Private Mac only. Public build remains fbe40f122. The whole regression remains open.",
'PLAYER-ACTION-AUDIT-PLAN':"**Attempt.** Wait beside a recruit and choose where to step while Berserk. **Before.** Look implied an automatic attack. A hidden creature announced its frenzy. A controlled refusal could cost a turn and cooldown without applying anything. **Fix.** Show the stat trade and time left, check visibility at each boundary and charge only accepted self effects in Berserk, Hibernate and Hearthwarm. **Example.** Kesset held at 13 HP. Continue restored four turns, Strength 21 and dodge 9. After expiry they returned to 16 and 11. **Coverage.** Three authored variants, three controlled declines and retries, matched waits, simulated inputs, visible and hidden creatures, five outcome reloads and a separate traveler copy. No natural refusal found. Private Mac only."
}
paths=[];plans={}
for name,body in entries.items():
 p=Path('Docs')/(name+'.md');s=p.read_text();paths.append(str(p));assert subprocess.check_output(['git','show','HEAD:'+str(p)])==p.read_bytes()
 section=title+'\n\n'+body+' '+ref+'\n\n'
 assert title not in s
 if name.startswith('PLAYER'):
  a=s.index('## Next combat checks');b=s.index(previous,a)
  assert 'Berserk' in s[a:b]
  s=s[:a]+'''## Next combat checks

At the First Tent, can the traveler trust an offer of protection? Compare the actual guest, hostility, expiry, a refused offer, work credit and Continue. Verify the salt-carrier’s contradictory instructions against the clock and who is already protected. Compare other ways to receive guest-right before changing a shared rule.

'''+section+s[b:]
 else:
  assert s.startswith(previous);s=section+s
 plans[p]=s
assert not rec.exists()
items=[('before-normal/look','01-before'),('proof-normal/look','02-control'),('proof-restore/turn1','03-step'),('proof-normal/turn4','04-expiry'),('proof-veto/declined','05-refusal')]
for src,dst in items:assert (d/(src+'.png')).is_file() and dst+'.png' in (d/'receipt.md').read_text()
r=ET.parse(d/'retained.xml').getroot()
assert r.get('failed')=='0' and r.get('skipped')=='1' and r.get('passed')=='724'
assert (d/'verified').read_text().strip().endswith('Verified')
rec.mkdir(exist_ok=False)
for src,dst in items:shutil.copyfile(d/(src+'.png'),rec/(dst+'.png'))
shutil.copyfile(d/'receipt.md',rec/'README.md')
for p,s in plans.items():p.write_text(s)
files=(d/'owned').read_text().splitlines()+paths+sorted(str(f) for f in rec.iterdir())
assert len(files)==22
(d/'all').write_text('\n'.join(files)+'\n')

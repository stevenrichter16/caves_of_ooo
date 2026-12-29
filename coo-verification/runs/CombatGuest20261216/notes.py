from pathlib import Path
import shutil, subprocess, xml.etree.ElementTree as ET
d=Path(__file__).parent
rec=Path('Docs/Verification/MachineSystems/CombatGuest20261216')
ref='[Play record and screenshots](Verification/MachineSystems/CombatGuest20261216/README.md).'
title='## December 16 · Who is safe under the cloth?'
previous='## December 16 · The salt-carrier is here when you agree to help'
entries={
'MACHINE-SYSTEMS-DESIGN':'Guest-right protects the guest from hostile people. A host still has to judge the risk from people and wildlife. Explain that difference at the claim and on inspection. A rescue payment needs a real pursuit and a live oath. This changes no machine dependency or acceptance status.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'At the southern edge of the First Tent, a pursuer turned from the guest to the host while a snake in the same position attacked the guest. The arrival notice and Look now support that decision. One resolved pursuit paid 40 drams once, including across Continue. The separate salt-carrier job and all 45 acceptance states are unchanged.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'Private Mac proof south of the First Tent. A real claim retained three pursuers and its expiry across a return. With one remaining pursuer in a controlled comparison the traveler defended the guest and kept one 40-dram payment after Continue. Empty legacy records kept peace and paid nothing. 688 focused passes and one opt-in skip. The public Mac remains at fbe40f122. The sky-sari shadow under the host is the next combat check.',
'PLAYER-ACTION-AUDIT-PLAN':'**Attempt.** Decide whether to protect a hunted wayfarer, move away or wait. **Before.** Look said only that guest-right held. A missing party could pay 40 drams for a rescue. **Change.** Arrival and inspection explain who is protected, dangerous beasts and oathbreaking. Visible expiry identifies the guest. New claims need a pursuing party. Empty saved rosters keep their oath without paying. Payment needs a living host, time remaining and successful credit. **Example.** A pursuer switched to the traveler while a snake attacked the guest. One controlled defense paid 40 once and showed the amount. **Coverage.** Real claim, leave and return, pursuit order, expiry, isolated reloads and traveler copy, 688 passes and an opt-in skip. Standing was already capped. Check reputation notices at the cap separately.'}
paths=[];plans={}
for name,body in entries.items():
 p=Path('Docs')/(name+'.md');s=p.read_text();paths.append(str(p));assert subprocess.check_output(['git','show','HEAD:'+str(p)])==p.read_bytes()
 section=title+'\n\n'+body+' '+ref+'\n\n'
 assert title not in s
 if name.startswith('PLAYER'):
  a=s.index('## Next combat checks');b=s.index(previous,a)
  assert 'First Tent' in s[a:b]
  s=s[:a]+'''## Next combat checks

In the same incident a shadow crosses the traveler. Compare waiting, moving away and stepping back onto the shadow after Continue. The marked ground is hard to see under the player. Check Look and the immediate warning, without identifying hidden quarry or birds. Keep a later check for a refused target in Rend Armor.

'''+section+s[b:]
 else:
  assert s.startswith(previous);s=section+s
 plans[p]=s
assert not rec.exists()
items=[('live-road/notice','01-arrival'),('live-road/focus','02-focus'),('live-snake/after3','03-snake'),('live-expire/after3','04-expiry'),('stand-1/thanks','05-gift')]
r=ET.parse(d/'reviewed.xml').getroot()
assert r.get('failed')=='0' and r.get('skipped')=='1' and r.get('passed')=='688'
def check(name,*terms):
 s=(d/name).read_text()
 for word in terms:assert word in s,(name,word)
check('live-road/guest.txt','back tick=4010','active=7580','count=3')
check('old-empty/guest.txt','money=40')
check('live-empty-saved-check/guest.txt','after2 tick=4020 money=0','paid=False')
check('live-person/guest.txt','target=2699','target=clothclaim:')
check('live-snake/guest.txt','@16,2 hp=17')
check('live-expire-saved-check/after2.txt','Guest-right ends for hunted wayfarer.')
check('stand-1/thanks.labels.txt','40 drams')
check('stand-kept/guest.txt','after2 tick=4100 money=40','paid=True')
check('new-traveler.log','24337 11/43 32')
check('verify-build.log','4 save hashes match')
receipt=(d/'receipt.body').read_text().replace('PASSCOUNT',r.get('passed')).replace('with its original health and pursuit order','at its original health with a supplied pursuit order')
for src,dst in items:assert (d/(src+'.png')).is_file() and dst+'.png' in receipt
rec.mkdir(exist_ok=False)
for src,dst in items:shutil.copyfile(d/(src+'.png'),rec/(dst+'.png'))
(rec/'README.md').write_text(receipt)
for p,s in plans.items():p.write_text(s)
files=(d/'owned').read_text().splitlines()+paths+sorted(str(f) for f in rec.iterdir())
assert len(files)==15
(d/'all').write_text('\n'.join(files)+'\n')

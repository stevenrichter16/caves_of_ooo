from pathlib import Path
import shutil,subprocess
d=Path(__file__).parent
rec=Path('Docs/Verification/MachineSystems/CombatConfusion20261216')
ref='[Play record, screenshots and limits](Verification/MachineSystems/CombatConfusion20261216/README.md).'
title='## December 16 · Can I walk out of confusion vapor?'
entries={
'MACHINE-SYSTEMS-DESIGN':"Confusion penalizes the attributes the affected actor has. Describe the penalty without claiming that ordinary movement becomes random or promising a fixed final dodge change. Continued exposure to vapor can renew a single timer through normal filters and vetoes, leaving longer confusion intact. Other sources retain their duplicate rules. Report the onset and actual recovery only to observers.",
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':"A nearby murmurpod burst can catch the traveler. You can still direct each step out of the cloud. Spend an absentmint leaf to clear confusion sooner, or save it and travel with lower defenses until the effect ends. Staying in vapor can refresh the penalty.",
'MACHINE-SYSTEMS-EXECUTION-PLAN':"Look now reports the real confusion penalties and remaining time. Repeat breaths no longer announce false recoveries or replace stronger confusion. The private Mac check covered the thrown bladder, a westward escape, relief, old and new encounter saves and an isolated traveler. An old burning-intensity assertion also failed on 48e5af6d0. Follow up the separate double recovery line on one absentmint dose.",
'PLAYER-ACTION-AUDIT-PLAN':"**Attempt.** Choose between walking out of confusion vapor and using a leaf. **Before.** Look promised unpredictable staggering. One cloud could report recovery and immediate onset with no break. Unobserved creatures could be named. **Fix.** Describe the actual Agility and dodge penalties, gate effect text by observation and refresh the existing effect on an accepted breath. **Example.** A traveler at 29 HP kept walking west with dodge 8 instead of 11 and returned to 11 after recovery. **Coverage.** A thrown bladder, controlled gas, natural expiry, cure and fresh Continue, with missing attributes, denied renewal, repeat applications and hidden targets checked natively. A single absentmint application still produces two recovery lines."
}
previous='## December 16 · Where will Glacial Wall leave a gap?'
paths=[]
for name,body in entries.items():
 p=Path('Docs')/(name+'.md');s=p.read_text();paths.append(str(p));assert subprocess.check_output(['git','show','HEAD:'+str(p)])==p.read_bytes()
 section=title+'\n\n'+body+' '+ref+'\n\n'
 assert title not in s
 if name.startswith('PLAYER'):
  a=s.index('## Next combat checks');b=s.index(previous,a)
  assert 'confused' in s[a:b]
  s=s[:a]+'''## Next combat checks

After applying one absentmint leaf, why does the log announce recovery twice? Compare single and group cures, ordinary expiry and real re-exposure. Check every eligible item, actual costs and inventory, the next decision and Continue. Preserve distinct simultaneous events and avoid revealing hidden subjects.

'''+section+s[b:]
 else:
  assert s.startswith(previous)
  s=section+s
 p.write_text(s)
rec.mkdir(exist_ok=False)
for src,dst in [('old-throw/look','01-before'),('new-throw/aim','02-aim'),('new-throw/look','03-confusion'),('new-throw/directed','04-step'),('new-throw/exit','05-clear')]:
 shutil.copyfile(d/(src+'.png'),rec/(dst+'.png'))
shutil.copyfile(d/'receipt.md',rec/'README.md')
files=(d/'owned').read_text().splitlines()+paths+sorted(str(f) for f in rec.iterdir())
assert len(files)==14
(d/'all').write_text('\n'.join(files)+'\n')

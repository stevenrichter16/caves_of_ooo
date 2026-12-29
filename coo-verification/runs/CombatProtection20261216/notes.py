from pathlib import Path
import shutil
r=Path(__file__).resolve().parent
proof=Path('Docs/Verification/MachineSystems/CombatCoating20261216')
proof.mkdir(exist_ok=True)
docs=[proof/'README.md']
for k,name in [('prior-mire','1-before'),('mire','2-mire'),('loaded-mire','3-dry'),('heal','4-recovery')]:
 src=r/k/'report.png';dest=proof/(name+'.png')
 assert src.stat().st_size>8000;shutil.copyfile(src,dest);docs.append(dest)
docs[0].write_text((r/'note.txt').read_text()+(r/'end.txt').read_text())
note='[Play record and limits](Verification/MachineSystems/CombatCoating20261216/README.md)'
nxt='Try fighting empty-handed. Compare two empty hands, a torch or shield and one free hand, and ordinary held gear. Check what actually made contact, what the log says, time spent, a refused attack and Continue. Protect natural attacks on other creatures. Revisit occupied escape attempts separately.'
title='## December 16 · Why am I still losing HP on dry ground?\n\n'
entries={
'PLAYER-ACTION-AUDIT-PLAN':'**Attempt.** Step out of mire and wait on the bank. **Before.** The log stopped at first contact even though HP kept dropping. A lethal coating could also identify an unseen source. **Change.** Report each visible loss or gain from the active coating and protect hidden identities. **Example.** After leaving the mire, Continue restored 37 HP and the remaining coating. The next two ticks showed 1 damage each. The injury stopped when the coating dried.',
'MACHINE-SYSTEMS-DESIGN':'Liquid contact and a coating on a creature have different lifetimes. A harmful coating reports its own HP loss after resistance, keeping finite spill credit. Restorative coatings report only the visible gain. Neither a resisted dose nor healing at full health inserts a false change.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'Sodden gives a traveler a practical comparison. Stepping back onto the bank ends contact with a pool. Bog mire already on the traveler can still hurt them. The log now identifies that cause through drying and Continue. Adjacent ordinary water left the same traveler at 40 HP.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'All six harmful or restorative liquid coatings now report visible HP changes. Checked all 30 liquid definitions, including 24 without a signed health tick. 910 focused passes, one optional generator skipped. Private Mac only. Next compare ordinary empty-hand and offhand attacks.'}
for k,n in entries.items():
 p=Path('Docs')/(k+'.md');s=p.read_text()
 if k.startswith('PLAYER'):
  i=s.index('Check injury and healing from liquid coatings.');j=s.index('## December 16 · Can a grip come back after a shove?',i);s=s[:i]+nxt+'\n\n'+s[j:]
 i=s.index('## December 16 · Can a grip come back after a shove?');assert title not in s
 p.write_text(s[:i]+title+n+' '+note+'.\n\n'+s[i:]);docs.append(p)
(r/'all').write_text((r/'owned').read_text()+''.join(str(f)+'\n' for f in docs))

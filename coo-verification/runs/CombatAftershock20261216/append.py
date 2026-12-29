from pathlib import Path
import sys,shutil,hashlib
r=Path(__file__).resolve().parent
receipt=Path('Docs/Verification/MachineSystems/CombatAftershock20261216')
receipt.mkdir(exist_ok=True)
files=[receipt/'README.md']
for src,name in [('arc','1-arc'),('gas','2-gas'),('fungus','3-fungus')]:
 original=r/src/'report.png';target=receipt/(name+'.png')
 assert original.stat().st_size>5000;shutil.copyfile(original,target)
 files.append(target)
s=(r/'receipt.txt').read_text()+'\n'+(r/'results.txt').read_text()+'''
## Checks and limits

The original checks reproduced 20 failures with 101 passes. Extending them to lethal order and hidden lifecycle reports gave 26 failures with the same 101 passes. All 1,158 final focused EditMode cases passed, including 127 effect damage tests. They cover immunity, absorption, vetoes, death, hidden contacts, gas inside and outside its matching cloud, different levels of charge and all stages of infection. Existing credited gas reactions still receive the right source. No new source attribution was added to fungal or electrical damage.

The three encounter comparisons each used a new private process, Continue and a re-save. The separate traveler-copy comparison kept tick 24337, 11/43 HP, 32 carried entries, 705 drams and three saved temper effects. All four original save files matched their pre-run hashes. No save format changed.

Independent design and source review separated lingering gas from a cloud's immediate dose. Direct contact with gas, liquid coatings and a grappler's squeeze have different rules and remain separate checks. Evidence is under `~/coo-verification/runs/CombatAftershock20261216` with the starting comparison in `CombatPeace20261216/hit`. Unity 6000.3.4f1 on Apple silicon. This was a private Mac test, with no new public package, full regression or performance claim.
'''
files[0].write_text(s)
ref='[Play record and limits](Verification/MachineSystems/CombatAftershock20261216/README.md)'
next='Try to get out of a grapple. Compare an actual squeeze, failed and successful escape attempts, moving the grappler out of reach and disabling it. Check turns spent, visible identities, health changes and a fresh Continue. Compare a holding creature that does not squeeze. Keep contact with a cloud and damage from liquid coatings separate.'
title='## December 16 · Where did the other two HP go?\n\n'
notes={
'MACHINE-SYSTEMS-DESIGN':'Report a direct impact separately from a later injury. Electric shock, lingering gas poisoning and fungal infection now use the same committed HP loss as other recurring conditions. Preserve the gate that prevents a second lingering dose inside a matching gas cloud. Only an observable subject can be named.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'When deciding whether to wait, retreat or treat a condition, the traveler can now see what a shock, lingering gas dose or active infection actually cost. The cause and timing of each injury remain distinct from natural recovery, a missed action or a change in symptoms.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'The earlier 5-point Arc Bolt did not explain all 7 HP lost by a snake. A separate 2-point shock can now be read when it lands. Lingering gas poisoning and fungal infection use the same rule. All 1,158 focused checks passed, plus three private Continue comparisons and a separate traveler-copy check. No public build. Next check escape and contact during a grapple.',
'PLAYER-ACTION-AUDIT-PLAN':'**Attempt.** Check how much damage the snake took after Arc Bolt. **Before.** The log reported a 5-point hit, but the snake lost 7 HP. **Change.** Report the separate electrical injury on its own turn. Apply the same rule to lingering gas and active fungal infection. **Example.** Stun explains the lost action. The separate shock explains the remaining 2 HP.'}
for k,txt in notes.items():
 p=Path('Docs')/(k+'.md');s=p.read_text()
 if k.startswith('PLAYER'):
  i=s.index('Follow the Arc Bolt discrepancy');j=s.index('## December 16 · Can we retreat together',i)
  s=s[:i]+next+'\n\n'+s[j:]
 i=s.index('## December 16 · Can we retreat together')
 assert title not in s
 p.write_text(s[:i]+title+txt+' '+ref+'.\n\n'+s[i:])
 files.append(p)
(r/'docs').write_text(''.join(str(f)+'\n' for f in files))
(r/'all').write_text((r/'owned').read_text()+(r/'docs').read_text())

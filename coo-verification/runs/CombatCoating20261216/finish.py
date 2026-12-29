from pathlib import Path
import shutil
r=Path(__file__).resolve().parent
proof=Path('Docs/Verification/MachineSystems/CombatGrip20261216')
proof.mkdir(exist_ok=True)
docs=[proof/'README.md']
for k,name in [('old-zap','1-before'),('zap','2-stun'),('blocked','3-blocked'),('haul','4-water')]:
 src=r/k/'report.png';dest=proof/(name+'.png')
 assert src.stat().st_size>8000;shutil.copyfile(src,dest);docs.append(dest)
docs[0].write_text((r/'record.txt').read_text()+(r/'results.txt').read_text()+'''
## Coverage and limits

Tests first showed 36 failures with 75 controls passing. Extending the checks to interrupted landings and lethal damage produced 39 failures with 75 passes. The comparison then uncovered the warden blocking its own retreat. The first correction also read the old coordinates from the wrong event field. We corrected that and isolated the death test from the extra HP earned on level-up. A separate review led to checks for blockers entering either vacated square.

In the final focused run, 1,223 tests passed and the optional reference-file generator stayed skipped. The cases include all three shipped holders, all five full action blockers, roots, a second holder, diagonal contact, both haul orders, interrupted landings, hidden participants, lethal damage, escape rolls and saved state. Only the named play branches above were played. The hidden, lethal, Old Riverwarden and full matrix of disable cases have native test coverage.

The new movement checks use the existing movement events and the previous body footprint. No save fields were added. The brief exception for moving as a pair exists only during that specific haul. Outside event-driven movement, the ordinary live check still catches missing or distant holders at turn start or before a movement attempt. Arbitrary direct relocation away and back without movement events was not tested.

Independent design and source review checked the cost of a failed attempt, the one-turn disable, visibility, returning contact and both arrival orders. Unity 6000.3.4f1 on Apple silicon. Evidence is in `~/coo-verification/runs/CombatGrip20261216`. No public app, full regression, frame-time measurement, Intel or Steam Deck run.
''')
note='[Play record and limits](Verification/MachineSystems/CombatGrip20261216/README.md)'
next='Check injury and healing from liquid coatings. Compare a harmful coating with the same liquid on the ground, natural recovery, a resisted dose and a non-damaging coating. Use the six shipped signed per-turn definitions and a fresh Continue. Keep contact with a gas cloud separate.'
title='## December 16 · Can a grip come back after a shove?\n\n'
entries={
'PLAYER-ACTION-AUDIT-PLAN':'**Attempt.** Escape a canopy strangler at 11 HP. **Before.** A stunned holder could still squeeze, and a creature shoved away could walk back and restore the old hold. **Change.** Release the grip when contact breaks or the holder cannot act. Show actual squeeze and drowning losses. A failed Strength check explains what can still be done. **Example.** Jet Blast with space behind the creature freed the traveler. A wall kept the creature in place and the same grip cost another 4 HP.',
'MACHINE-SYSTEMS-DESIGN':'Holding someone requires continued contact and the ability to act. Rooting the holder leaves its grip intact. A paired haul checks both landings and preserves the first move if the second becomes impossible. This keeps the same rule for ordinary movement, forced movement and the two Riverwardens.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'A close encounter now gives terrain a visible role. An open square behind the holder lets a shove break its grip. A blocked shove leaves it holding on. A traveler without a spell can try Strength once per tick or fight in place. Both Riverwardens use the same rules for contact and the route to water.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'A successful separation or a full disable ends the grip. The holder cannot reclaim it just by walking back. Two-body hauls recheck the second destination after the first landing. The final focused run had 1,223 passes and one optional generator skipped. Private Mac only. Next compare harmful and restorative liquid coatings.'}
for k,n in entries.items():
 p=Path('Docs')/(k+'.md');s=p.read_text()
 if k.startswith('PLAYER'):
  i=s.index('Try to get out of a grapple.');j=s.index('## December 16 · Where did the other two HP go?',i);s=s[:i]+next+'\n\n'+s[j:]
 i=s.index('## December 16 · Where did the other two HP go?');assert title not in s
 p.write_text(s[:i]+title+n+' '+note+'.\n\n'+s[i:]);docs.append(p)
(r/'all').write_text((r/'owned').read_text()+''.join(str(f)+'\n' for f in docs))

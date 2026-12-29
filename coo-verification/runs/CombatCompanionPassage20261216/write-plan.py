from pathlib import Path
d=Path(__file__).parent
ref='[Play record and limits](Verification/MachineSystems/CombatCompanionPassage20261216/README.md).'
title='## December 16 · Step aside as soon as the chase ends'
entries={
'MACHINE-SYSTEMS-DESIGN':"When a recruit commits to Stay, end the old pursuit before the next request. The same rule applies when loading an earlier save between the order and the next turn. Preserve a paid attack, unrelated duties and local defense. A request to clear a path still goes through the ordinary movement and terrain checks. No change to the machine roster or acceptance gates.",
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':"A traveler can walk around a pursuing recruit or ask them to stay, inspect supplies and ask for one clear step. The order and inspection are free. Moving aside and walking through each cost an action. Clear ground can still leave the recruit in reach of an attacker.",
'MACHINE-SYSTEMS-EXECUTION-PLAN':"Kesset now offers Step aside and pack access immediately after Stay, including an older save made before the recruit’s next turn. The private Mac comparison covered following, a detour, water blocking all landings and defense under attack. Four fresh encounter reloads, a separate traveler copy and 759 focused checks passed. The public Mac remains at fbe40f122. Next compare Glacial Wall’s promised cover with the actual gaps and duration.",
'PLAYER-ACTION-AUDIT-PLAN':"**Attempt.** Stop Kesset’s chase and ask for a clear path. **Before.** The recruit agreed to stay but kept the target until the next turn, hiding the request and pack actions. **Fix.** Retire that pursuit on commit and on older saves with the same pending order. **Example.** At 2280 the bump points to Interact. Kesset moves at 2290 and the traveler crosses at 2300. Walking around instead keeps the chase active. **Coverage.** 759 checks, private keyboard, mouse and gamepad, four encounter reloads and one isolated traveler. One recruit and controlled comparisons. A paid attack still owns its turn."
}
paths=[]
for name,body in entries.items():
 p=Path('Docs')/(name+'.md');s=p.read_text();paths.append(str(p))
 section=title+'\n\n'+body+' '+ref+'\n\n'
 assert title not in s
 if name.startswith('PLAYER'):
  a=s.index('## Next combat checks');b=s.index('## December 16 · Can the glowmaw',a)
  assert 'injured recruit' in s[a:b] and b-a<380
  s=s[:a]+'''## Next combat checks

Can I tell where Glacial Wall will leave a gap before I spend my turn? Try a clear passage, an occupied center or flank, a pillar and a diagonal. Compare an ordinary retreat, cover, actual movement and melting through Continue.

'''+section+s[b:]
 else:
  assert s.startswith('## December 16 · Can the glowmaw')
  s=section+s
 p.write_text(s)
files=(d/'owned').read_text().splitlines()+paths+sorted(str(f) for f in Path('Docs/Verification/MachineSystems/CombatCompanionPassage20261216').iterdir())
assert len(files)==13
(d/'all').write_text('\n'.join(files)+'\n')

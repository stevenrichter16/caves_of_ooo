import shutil
C='/Users/steven/coo-verification/clone'; S='/private/tmp/claude-501/-Users-steven-caves-of-ooo/25f5aada-b900-417a-98cd-2a1d350c09e5/scratchpad/b4/src'
for f in ('SariAmbience.cs','SariAmbience.cs.meta'): shutil.copy(f'{S}/{f}', f'{C}/Assets/Scripts/Gameplay/World/{f}')
p=f'{C}/Assets/Scripts/Gameplay/Turns/TurnManager.cs'; s=open(p).read()
old='                // Fire EndTurn event so parts can react (cooldown ticking, regeneration, etc.)\n                var endTurn = GameEvent.New("EndTurn");\n'; assert s.count(old)==1
s=s.replace(old, '                // B.4 (Docs/BREADTH-PASS.md): the sari is heard first, before this turn\'s own events.\n                SariAmbience.OnPlayerTurnEnded(actor, zone, TickCount);\n'+old); open(p,'w').write(s)
print('B.4 applied')

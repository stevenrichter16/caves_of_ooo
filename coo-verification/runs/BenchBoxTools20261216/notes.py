from pathlib import Path
intro='## December 16 · Where should the bench leave the tool?'
anchor='## December 16 · Water from the camp box'
link='[Play record and screenshots](Verification/MachineSystems/BenchBoxTools20261216/README.md)'
for key,body in [
 ('PLAYER-ACTION-AUDIT-PLAN','At Sill, try to make a steam condenser for camp with a full pack. The old action offered a clipped line and failed because every tool went to the pack. Now use C on your own box near the bench, then Left or Right to choose Pack or Camp box. One spike and one fire clay made one stored condenser in a turn at 19/19 lb. Back kept both inputs. Continue kept the tool and remaining clay. With room, the same stock worked for either destination. Check nearby missing ingredients in Recipes next.'),
 ('MACHINE-SYSTEMS-DESIGN','Choose where a single finished tool goes before paying for it. Eight cold-work recipes now offer the pack and the same personal camp box that holds their ingredients. The cost and destination stay visible. Whole stacks spent can free a slot. Recheck the exact inputs, station, permissions, weight and space before delivery. Keep multiple outputs, stack merging and mixed sources separate.'),
 ('MACHINE-SYSTEMS-EXECUTION-PLAN','Sill private Mac play verified a stored condenser through Continue and a choice between carrying and storing it at normal capacity. All 25 new cases passed within 974 focused passes. One opt-in generator skipped. Traveler-copy Continue checked. No public rebuild. Next compare the recipe sheet with actual reachable ingredients, including the two separate clay lots before combining any counts.'),
 ('WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP','A traveler leaving Sill can carry a tool immediately. Someone preparing for a return visit can leave it in the box beside the bench without a round trip through the pack. Both ways spend the same inputs and one turn. This works for seven tools across eight cold-work recipes. Other outputs and remote storage remain separate.')
]:
 p=Path('Docs/'+key+'.md')
 s=p.read_text()
 assert s.count(anchor)==1 and intro not in s
 p.write_text(s.replace(anchor,intro+'\n\n'+body+' '+link+'\n\n'+anchor))

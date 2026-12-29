from pathlib import Path
import json,shutil,xml.etree.ElementTree as ET
r=Path(__file__).resolve().parent;repo=Path.cwd();e=repo/'Docs/Verification/MachineSystems'/r.name;e.mkdir(parents=True,exist_ok=True)
shutil.copy2(r/'after/weigh-the-choices.png',e/'two-coils.png')
shutil.copy2(r/'inspect-new-snare/available-at-the-loop.png',e/'untouched-snare.png')
x=ET.parse(r/'final.xml').getroot();tests={k:int(x.get(k)) for k in ('total','passed','failed','skipped')};assert tests['failed']==0,tests
(e/'receipt.json').write_text(json.dumps({'targeted':tests,'source':str(r/'../AllotmentCordChoice20261213/at-well'),'comparison':'Previously four first-page entries and no explicit companion note; reproduced in two native controls and an earned pack inspection.','play':(r/'action.log').read_text().splitlines()[-1],'Continue':'Resaved with the same source id, quantity, snare id, square and tick.','save':(r/'compat.log').read_text().strip(),'raw_receipts':str(r)},indent=2)+'\n')
ref='[Cord at the allotment well](Verification/MachineSystems/'+r.name+'/README.md)'
for f,line in [('MACHINE-SYSTEMS-EXECUTION-PLAN.md','**December 14 — Read the cost of cord work.** Two earned coils at the allotment well showed the one-coil water and snare options together. Laying the snare took one turn and one coil. Fresh Continue kept both the remaining cord and the staked loop.'),('MACHINE-SYSTEMS-DESIGN.md','**Put comparable costs together.** The first line on a coil of knotflax now pairs the uses that cost one coil. Fishing recipes remain separate because a net catches a fish now and a set trap can be revisited later. The reader respects the recipes each stack allows.'),('WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md','**Second pass — Choose what two coils are worth at the well.** The cord description keeps water, a snare and both fishing tools visible before the traveler spends anything. An earned two-coil stack lost exactly one when the traveler staked a loop.')]:
 p=repo/'Docs'/f;p.write_text(line+' '+ref+'\n\n'+p.read_text())
p=repo/'Docs/PLAYER-ACTION-AUDIT-PLAN.md';s=p.read_text();i=s.index('## Ask about finished work');p.write_text(s[:i]+'## Inspect a material before using it\n\nCompare the bill for immediate uses on the items the traveler really carries. Inspect a stack with permission to make both fishing tools, and a legacy or restricted stack with fewer permissions. Warnings that change the immediate decision belong on the first page. '+ref+'\n\n'+s[i:])
(e/'README.md').write_text('''# Two coils at a broken well

A traveler holding two lengths of knotflax can repair a snapped well line, stake a snare, or spend both on a cast net. A fish trap takes three. The original pack reader separated the two one-coil options with both fishing recipes. The revised first entry puts those two choices together and warns that a snare can catch its maker. Details explains that companions can be caught too. The net and trap still have separate entries with their costs and timing. Their availability comes from the recipes the individual stack supports.

At the allotment well, the traveler read both pages without spending a turn or changing their two earned coils. Using the ordinary pack action to lay a snare consumed one coil and advanced from 2090 to 2100. Cord 9282 retained one unit. Snare 9283 appeared at (66, 10). Fresh Continue preserved both. This run followed the snare choice; the [earlier matched field run](../AllotmentCordChoice20261213/README.md) followed the water and net choices.

The earlier failing compact-reader test had reproduced on both runtimes. All '''+str(tests['total'])+''' final focused native checks passed, including all five compact materials and the old and explicitly restricted cord recipes. Independent source and gameplay review covered wording, permissions and outcomes. The native playtest used ordinary inputs with a private Apple silicon player. A separate copy of the current traveler continued and saved, and all four original save files matched.

[What the traveler read](two-coils.png) · [Inspection of the untriggered loop](untouched-snare.png) · [Exact results](receipt.json)
''')

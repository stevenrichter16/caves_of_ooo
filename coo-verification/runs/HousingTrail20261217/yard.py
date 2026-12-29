from pathlib import Path
import json
root=Path(__file__).parent
v=root.parent
verify=Path("Docs/Verification/MachineSystems")
d=Path("Docs")
changes=[]
f=verify/'HousingPanel20261216/receipt.txt'
sources=[verify/'PlacedCraftWith20261216/README.md']+[p/'README.md' for p in verify.glob('Housing*') if p.name!=root.name]
evidence=[]
for path in sorted(sources):
 site=v/path.parent.name
 q=[p for p in site.glob('*/*/Quick.json') if 'traveler' not in str(p)]
 assert q,site
 samples=sorted(set(json.loads(s.read_text())['ActiveZoneID'] for s in q))
 assert 'Overworld.12.9.0' in samples and set(samples)<={'Overworld.12.9.0','Overworld.12.8.0'}
 evidence.append(site.name+'  '+' '.join(samples))
 t=path.read_text().replace('Sill ·','Overworld.12.9.0 ·').replace('in Sill.', 'in the clearing.').replace('at Sill','against rock').replace('Sill yard','test yard').replace('Sill playtest','field playtest').replace('Sill copy','test copy').replace('Sill','field')
 path.write_text(t)
 changes.append(str(path))
f.write_text(f.read_text().replace('Isolated Sill saves.', 'Isolated Overworld.12.9.0 saves.'))
changes.append(str(f))
for path in [d/(n+'.md') for n in ['DesignLab/HOUSING-DELIVERY','MACHINE-SYSTEMS-EXECUTION-PLAN','MACHINE-SYSTEMS-DESIGN','WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP','PLAYER-ACTION-AUDIT-PLAN']]:
 lines=path.read_text().splitlines(keepends=True)
 for i,l in enumerate(lines):
  if 'Sill' in l and ('MachineSystems/Housing' in l or 'PlacedCraftWith' in l):
   for k,x in [('north out of Sill','north from the clearing'),('exit of Sill','edge of the clearing'),('At Sill','In the clearing'),('at Sill','in the clearing'),('in Sill','in the clearing'),('In Sill','In the clearing'),('At [Sill]','At [the field workshop]'),('Sill','field')]:l=l.replace(k,x)
   lines[i]=l
 t=''.join(lines)
 if path.name=='HOUSING-DELIVERY.md':
  t=t.replace('The first wall works in a private playtest.', 'The private building trials used a clearing in Overworld.12.9.0. The earlier reports incorrectly named this site Sill. In that save, the village is in Overworld.10.10.0.')
 path.write_text(t)
 changes.append(str(path))
(root/'locations.txt').write_text('Private save locations from Quick.json, excluding separate traveler compatibility runs\n'+'\n'.join(evidence)+'\n')
(root/'doc-list').write_text('\n'.join(changes)+'\n')

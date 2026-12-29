from pathlib import Path
import json,shutil
r=Path(__file__).resolve().parent;repo=Path.cwd();e=repo/'Docs/Verification/MachineSystems'/r.name;e.mkdir(parents=True,exist_ok=True)
for name in ['well','sill-oven','lantern-care']:shutil.copy2(r/name/'reply.png',e/(name+'.png'))
v=[]
for p in sorted(r.glob('*-result.json')):
 x=json.loads(p.read_text());s=x.pop('saved');x.update({'turn':s['tick'],'cell':s['cell'],'drams':s['drams'],'inventory_entries':len(s['inventory'])});v.append(x)
(e/'observations.json').write_text(json.dumps({'branches':v,'native':{'before':'10 / 10 new cases failed','after':'274 / 274 passed'},'save':(r/'compat.log').read_text().strip(),'wellmeet':'Sky-sari killed the traveler on the walk to the elder. No oven conversation was seen on this branch.','evidence_directory':str(r)},indent=2)+'\n')
ref='[Village repair conversations](Verification/MachineSystems/'+r.name+'/README.md)'
for f,line in [('MACHINE-SYSTEMS-EXECUTION-PLAN.md','**December 14 — Ask about work already done.** At Sill the elder described the repaired well and oven and the warden-maintained watch lantern. Returning after Continue brought the same answer. Fouled water still led to the manual.'),('MACHINE-SYSTEMS-DESIGN.md','**Let the traveler ask before making a claim.** Village elders can describe how a public service is working. Reporting a personal job and earning its reward still use the existing conversation with the person who hired the traveler.'),('WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md','**Second pass — Hear how town repairs are holding up.** A newcomer and someone returning with the manual can ask the same question about a well, oven or watch lantern. The answer follows the condition saved for that town.')]:
 p=repo/'Docs'/f;p.write_text(line+' '+ref+'\n\n'+p.read_text())
p=repo/'Docs/PLAYER-ACTION-AUDIT-PLAN.md';s=p.read_text();i=s.index('## Check how much fits');p.write_text(s[:i]+'## Ask about finished work\n\nReturn to the person who gave the instructions. Compare their answer for temporary, lasting and maintained repairs with what the site actually does. Check a traveler who still holds the manual and one who gave it away. Asking about a public service should reveal its condition without spending supplies or completing a personal contract. '+ref+'\n\n'+s[i:])

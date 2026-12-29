from pathlib import Path
import json,xml.etree.ElementTree as ET,hashlib,shutil
r=Path(__file__).resolve().parent
repo=Path.cwd();name=r.name;e=repo/'Docs/Verification/MachineSystems'/name;e.mkdir(parents=True,exist_ok=True)
for a,b in [('crate/pack-limit.png','crate-stack.png'),('floor/pack-limit.png','ground-stack.png'),('remaining/pack-limit.png','last-piece.png')]:shutil.copyfile(r/a,e/b)
lnk='[Cinderhold pickup details](Verification/MachineSystems/'+name+'/README.md)'
for f,line in [('MACHINE-SYSTEMS-DESIGN.md','**Explain the available quantity.** Show the weight of the whole stack and, when just one piece fits, its weight in the traveler’s pack. A successful strength check alone cannot promise there is room.'),('MACHINE-SYSTEMS-EXECUTION-PLAN.md','**December 14 — Compare a whole stack with one piece.** At Cinderhold, F1 on loose or crated dried meat showed 23/22 lb for both and 21/22 lb for one. After taking one, Continue preserved both pieces and the last piece no longer fit.'),('WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md','**Second pass — Judge a load before moving it.** A traveler collecting supplies can see exactly how much a partial pickup leaves them carrying. The same calculation covers loose material and public crate stock.')]:
 p=repo/'Docs'/f;p.write_text(line+' '+lnk+'\n\n'+p.read_text())
p=repo/'Docs/PLAYER-ACTION-AUDIT-PLAN.md';s=p.read_text();i=s.index('## Consult a repair manual');p.write_text(s[:i]+'## Check how much fits\n\nOpen Info on a stack that is too heavy and compare both amounts with the pickup menu. At Cinderhold, the floor and crate each held two dried meats. The traveler could see why one would fit, take one, and return to find the other. The test catalog exercises 282 physically separable blueprints at both sources. '+lnk+'\n\n'+s[i:])
def results(n):
 x=ET.parse(r/n).getroot()
 return {'total':int(x.get('total')),'passed':int(x.get('passed')),'failures':[{'test':t.get('name'),'reason':t.findtext('failure/message','').split('\n  But was:  "')[0].strip()} for t in x.iter('test-case') if t.get('result')=='Failed']}
proof={'build':'Private native Apple silicon player, Apple M5, Unity 6000.3.4f1, separate save profile','reproduction':results('red.xml'),'final':results('final.xml'),'previous_runtime_cord_control':results('prior-cord.xml'),'catalog':{'eligible_floor':282,'eligible_crate':282},'observations':[l for l in (r/'actual.log').read_text().splitlines() if l.startswith(('crate ','floor ','remaining '))],'protected_save':{'unchanged_original_file_count':4,'check':(r/'compat.log').read_text().strip()},'raw_receipts':str(r)}
(e/'receipt.json').write_text(json.dumps(proof,indent=2)+'\n')

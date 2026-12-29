import sys, subprocess,json,tomllib
from pathlib import Path
r=Path(__file__).parent
d=tomllib.loads((Path.home()/'.codex/automations/caves-of-ooo-machine-foundations/automation.toml').read_text())
p=d['prompt'];a=p.index('NEXT SIMPLE CHECK');b=p.index('CURRENT PUBLIC MAC',a)
note=(r/'schedule-result.txt').read_text().strip()
p=p[:a]+'LATEST EXPECTED ACTION — '+note+'\n\nNEXT SIMPLE CHECK — At Cinderhold, an unread God Recipe Book 17530 dropped by the traveler had Take and Examine in its C menu but no Read. G then Read from pack taught the recipes two actions later (4300 to 4320). Start at ~/coo-verification/runs/TakeOne20261214/book-on-ground. Independent design critique, two native failing cases and matched control in book-handoff.md, recipe-ground-red.cs and recipe-red.xml. Support reading an accessible book where it lies, with the same one-action learning and exact source through commit. The shipped recipe books are GodRecipeBook and LanternOilRecipe. Preserve vendor/closed/owned custody and the separate quest requiring actual possession of the lantern recipe. Include the applicable workbench lesson direction, known recipes, interruption and fresh Continue. Move to a different simple situation after that.\n\n'+p[b:]
if (r/'verified-public.txt').exists():
 a=p.index('CURRENT PUBLIC MAC —');b=p.index('EARLIER COMPLETIONS',a)
 p=p[:a]+'CURRENT PUBLIC MAC — '+(r/'verified-public.txt').read_text().strip()+' Previous signed pack-and-archive-remedies-20261214 at 7c72be000 is the recent rollback. Retain M3c and all designated packages and evidence.\n\n'+p[b:]
p=p.replace('CURRENT WORK — Active every 30 minutes, simple expected actions first.','EARLIER DECEMBER 14 WORK — Simple actions lead; earlier Mac references below describe their state at the time of each finding.')
(r/'verified-prompt.txt').write_text(p)
args=dict(mode='update',id=d['id'],kind=d['kind'],name=d['name'],prompt=p,rrule=d['rrule'],status='ACTIVE',targetThreadId=d['target_thread_id'])
(r/'scheduler.json').write_text(json.dumps(args))

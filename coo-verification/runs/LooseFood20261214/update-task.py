import json,tomllib
from pathlib import Path
r=Path(__file__).resolve().parent
d=tomllib.loads((Path.home()/'.codex/automations/caves-of-ooo-machine-foundations/automation.toml').read_text())
p=d['prompt']; i=p.index('NEXT SIMPLE CHECK');j=p.index('CURRENT PUBLIC MAC',i)
(r/'prior-schedule-at-update.txt').write_text(p)
p=p[:i]+(r/'schedule-result.txt').read_text().strip()+'\n\n'+p[j:]
assert 'FIRST PRIORITY EACH RUN' in p and 'CATEGORY COVERAGE' in p
(r/'verified-prompt.txt').write_text(p)
(r/'scheduler.json').write_text(json.dumps(dict(mode='update',id=d['id'],kind=d['kind'],name=d['name'],prompt=p,rrule=d['rrule'],status='ACTIVE',targetThreadId=d['target_thread_id'])))

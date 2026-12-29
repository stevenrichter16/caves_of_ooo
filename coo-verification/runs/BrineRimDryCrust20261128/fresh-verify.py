from play_helpers import *
import hashlib
base = json.loads((ROOT/'source-pin.json').read_text())
archive = json.loads((ROOT/'archives'/'CoatedAtRim'/'receipt.json').read_text())
for filename,digest in archive['files'].items():
    assert hashlib.sha256((Path(archive['archive'])/filename).read_bytes()).hexdigest()==digest
assert archive['game']==Path(base['checkpoint']).name
src=(ROOT/'fork-wayfarer.cs').read_text().replace(base['checkpoint'],archive['archive'])
(ROOT/'fork-after-coat.cs').write_text(src)
call('stop','first-owned-stop')
await_ready(lambda s:not s['playing'] and s['root']==None,45)
subprocess.run([sys.executable,str(ROOT/'start-private.py'),'fork-after-coat'],check=True)
fresh=call('rim-state','fresh-after-coat')
before=json.loads((ROOT/'after-coat.json').read_text())['data']['result']
def check(v):
    wear=next(e for e in v['worn'] if e['ID']=='2704')
    flask=next(e for e in v['pack'] if e['ID']=='9873')
    rim=next(e for e in v['rim'][2]['actors'] if e['BlueprintName']=='SaltCrust')
    pool=next(e for e in v['rim'][3]['actors'] if e['BlueprintName']=='BrinePool')
    return v['zone'],v['position'],v['tick'],v['hp'],v['shock'],v['coatDuration'],wear['coat'],flask['liquid'],flask['volume'],rim['spent'],pool['volume'],[i for i in v['pack'] if i['BlueprintName']=='BrineCrust']
assert check(fresh)==check(before),(check(fresh),check(before))
print('Fresh Continue verified',check(fresh),flush=True)
call('stop','fresh-owned-stop')
await_ready(lambda s:not s['playing'] and s['root']==None,45)
call('final-environment','final-editor')
subprocess.run([sys.executable,str(ROOT/'guard-files.py'),'check'],check=True)

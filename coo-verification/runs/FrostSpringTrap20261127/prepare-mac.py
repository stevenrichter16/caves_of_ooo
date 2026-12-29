from pathlib import Path
import hashlib
import json
import subprocess
import sys

base=Path('/Users/steven/coo-verification')
repo=Path('/Users/steven/caves-of-ooo')
prior=base/'mac-9dae6a99c-20261127'
prior_folder=base/'builds'/prior.name
previous_app=prior_folder/'CavesOfOoo.app'
sha=sys.argv[1]
clone=base/f'mac-{sha[:9]}-20261127'
folder=base/'builds'/clone.name
app=folder/'CavesOfOoo.app'
folder.mkdir(exist_ok=False)
subprocess.run(['cp','-cR',str(prior),str(clone)],check=True)
entries=subprocess.check_output(['git','-C',str(repo),'ls-tree','-r','-z',sha,'Assets','Packages','ProjectSettings','ArtSource']).split(b'\0')
pins={}
bad={}
for entry in entries:
    if not entry: continue
    key,name=entry.split(b'\t'); name=name.decode(); path=clone/name
    expected=key.split()[-1].decode()
    if path.is_file():
        data=path.read_bytes()
        if hashlib.sha1(f'blob {len(data)}\0'.encode()+data).hexdigest()==expected:
            pins[name]=hashlib.sha256(data).hexdigest()
            continue
    bad[name]=expected
if bad:
    archive=subprocess.Popen(['git','-C',str(repo),'archive',sha,'--',*bad],stdout=subprocess.PIPE)
    result=subprocess.run(['tar','-x','-C',str(clone)],stdin=archive.stdout,check=True)
    archive.stdout.close()
    assert archive.wait()==0
    for name,expected in bad.items():
        data=(clone/name).read_bytes()
        assert hashlib.sha1(f'blob {len(data)}\0'.encode()+data).hexdigest()==expected,name
        pins[name]=hashlib.sha256(data).hexdigest()
previous=json.loads((prior_folder/'startup-work.json').read_text())['playerPins']
assert all(hashlib.sha256((previous_app/name).read_bytes()).hexdigest()==digest for name,digest in previous.items())
(folder/'input-pins.json').write_text(json.dumps(dict(commit=sha,committedInputs=len(pins),pins=pins,previousApp=str(previous_app),previousAppPins=previous),indent=2)+'\n')
helper=clone/'Assets/Editor/CodexCandidateBuild.cs'
helper.write_text(helper.read_text().replace('9dae6a99c2d4f40fc39a183f2b70eca84ade74cf',sha).replace(prior.name,clone.name))
for filename in ('start-startup.py','finish-startup.py'):
    (folder/filename).write_text((prior_folder/filename).read_text().replace(prior.name,clone.name))
print(json.dumps({'clone':str(clone),'folder':str(folder),'inputs':len(pins),'refreshed':len(bad),'priorApp':len(previous)}),flush=True)

from pathlib import Path
import hashlib,json,sys
root=Path('/Users/steven/caves-of-ooo')
clone=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project')
cache=Path('/Users/steven/.cache/caves-of-ooo-validation/threshold-camps')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
initial=json.loads((cache/'initial-source-comparison.json').read_text())['paths']
owned=json.loads((cache/'latest-sync.json').read_text())
paths=set(initial)|set(owned)
assert not [p for p,h in initial.items() if p not in owned and sha(root/p)!=h], 'Unrelated input changed during phase'
assert not [p for p in paths if not (clone/p).exists() or sha(root/p)!=sha(clone/p)], 'Clone source differs'
record={'sourceCount':len(paths),'baselineInputs':len(initial),'ownedOrSharedPhaseInputs':len(owned),'differences':[],'paths':{p:sha(root/p) for p in sorted(paths)}}
if len(sys.argv)>1 and sys.argv[1]=='check':
    previous=json.loads((cache/'full-run-source-freeze.json').read_text())
    assert previous==record, 'Source changed after frozen full run'
    print('Source freeze still exact:',len(paths),'inputs')
else:
    (cache/'full-run-source-freeze.json').write_text(json.dumps(record,indent=2)+'\n')
    print('Frozen and main/clone verified:',len(paths),'source/content/assembly/meta inputs')

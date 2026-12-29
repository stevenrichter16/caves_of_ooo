from pathlib import Path
import json,hashlib,sys
r=Path('/Users/steven/caves-of-ooo');c=Path('/Users/steven/.cache/caves-of-ooo-validation/debug-invincibility');clone=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project')
base=json.loads((c/'baseline-source.json').read_text())['paths'];task=json.loads((c/'latest-sync.json').read_text());paths=set(base)|set(task)
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
assert not [p for p,h in base.items() if p not in task and sha(r/p)!=h]
assert not [p for p in paths if not (clone/p).exists() or sha(r/p)!=sha(clone/p)]
record={'sourceCount':len(paths),'differences':[],'baselineUnrelatedChanges':[],'paths':{p:sha(r/p) for p in sorted(paths)}}
if len(sys.argv)>1:assert record==json.loads((c/'full-source-freeze.json').read_text())
else:(c/'full-source-freeze.json').write_text(json.dumps(record,indent=2)+'\n')
print(len(paths),'source inputs frozen and synchronized')

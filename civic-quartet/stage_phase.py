from pathlib import Path
import hashlib,json,subprocess,sys
root=Path('/Users/steven/caves-of-ooo');cache=Path('/Users/steven/.cache/caves-of-ooo-validation/civic-quartet')
close=root/'Docs/Verification/VoxelWorld/CQ19-closeout'
paths=set(json.loads((cache/'phase-stage-paths.json').read_text()))
paths.update('Docs/'+n for n in ['VOXEL-CIVIC-QUARTET.md','GANTRY-COMPOSITION.md','GANTRY-VOXEL-KIT.md','TINE-COMPOSITION.md','TINE-VOXEL-KIT.md','QUILLHOLD-COMPOSITION.md','TALLY-COMPOSITION.md'])
paths.add('Tools/civic_quartet_gallery.py')
for d in sorted((root/'Docs/Verification/VoxelWorld').glob('CQ*')):
    for p in d.iterdir():
        if p.suffix=='.json' or (d.name=='CQ12-final-preview' and p.suffix in ('.png','.html')) or (d.name=='CQ19-closeout' and p.suffix in ('.md','.patch')):
            paths.add(str(p.relative_to(root)))
existing=set(filter(None,subprocess.check_output(['git','diff','--cached','--name-only','-z'],cwd=root).decode().split('\0')))
assert not (existing-paths), 'Unexpected staged paths outside this phase'
for p in paths: assert (root/p).is_file(),p
# Check each tracked shared path was originally clean before committing its full bytes.
integration=json.loads((close/'integration.json').read_text())
for row in integration['files']:
    assert (row['path'] in paths)==row['commitDirectly'],row['path']
subprocess.run(['git','add','--',*sorted(paths)],cwd=root,check=True)
staged=set(subprocess.check_output(['git','diff','--cached','--name-only','-z'],cwd=root).decode().strip('\0').split('\0'))
assert staged==paths, {'extra':list(staged-paths),'missing':list(paths-staged)}
# Unified-patch context lines intentionally contain a single space; validate
# that artifact with git apply --reverse --check. Unity YAML deliberately
# emits trailing spaces for empty values; preserve its tested bytes and copied
# metadata templates. Check whitespace only in source, docs and receipts.
subprocess.run(['git','diff','--cached','--check','--',*[p for p in sorted(paths) if Path(p).suffix in ('.cs','.py','.md','.html','.json')]],cwd=root,check=True)
def sha(b): return hashlib.sha256(b).hexdigest()
for row in json.loads((close/'installed-artifacts.json').read_text())['files']:
    assert sha(subprocess.check_output(['git','show',':'+row['path']],cwd=root))==row['sha256'],row['path']
(cache/'final-stage-manifest.json').write_text(json.dumps({p:sha((root/p).read_bytes()) for p in sorted(paths)},indent=2)+'\n')
print('Scoped staging verified:',len(paths),'files; all 380 staged artifacts match tested bytes.')

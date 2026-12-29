from pathlib import Path
import collections, difflib, hashlib, json, re, shutil, subprocess, sys
import xml.etree.ElementTree as E

root = Path('/Users/steven/caves-of-ooo')
cache = Path('/Users/steven/.cache/caves-of-ooo-validation/threshold-camps')
clone = Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project')
out = root / 'Docs/Verification/VoxelWorld' / sys.argv[2]
out.mkdir(exist_ok=True)
def digest(data): return hashlib.sha256(data).hexdigest()
def write(name, value): (out/name).write_text(json.dumps(value,indent=2)+'\n')

# The complete suite is the authority; targeted checks alone cannot close this phase.
base = E.parse(root/'Docs/Verification/VoxelWorld/WI14-full-verified/results.xml').getroot()
final = E.parse(root/'Docs/Verification/VoxelWorld'/sys.argv[1]/'results.xml').getroot()
receipt=json.loads((root/'Docs/Verification/VoxelWorld'/sys.argv[1]/'receipt.json').read_text())
assert receipt['compileErrors']==[]
def cases(x): return {t.get('fullname'):t for t in x.iter('test-case')}
b, f = cases(base), cases(final)
def failures(x): return {n:t.findtext('failure/message') for n,t in x.items() if t.get('result')=='Failed'}
bf, ff = failures(b), failures(f)
assert bf == ff, 'Regression failure names/messages changed'
added=sorted(set(f)-set(b)); removed=sorted(set(b)-set(f))
assert all(f[n].get('result')=='Passed' for n in added)
# Four former surface exclusions intentionally move to uncomposed depth1.
expected_renames={}
for name in removed:
    replacement=name.replace('Overworld.5.17.0','Overworld.5.17.1').replace('Overworld.18.18.0','Overworld.18.18.1')
    allowed=any(k in name for k in ('WitnessIntakeRenderingTests.NeighboringPlaces','FoundingCampRenderingTests.Neighboring','WorkshopBogRenderingTests.Neighboring','SpawnRing3DRecipeTests.UnrelatedZones'))
    assert allowed and replacement!=name and replacement in added, 'Unexpected removed case '+name
    assert f[replacement].get('result')=='Passed'
    expected_renames[name]=replacement
assert len(expected_renames)==4, expected_renames
classes=collections.Counter(t.get('classname') for t in f.values() if any(s in t.get('classname','') for s in ('FirstTentComposition','LastCounterComposition','FirstTentVoxelKit','LastCounterVoxelKit','ThresholdCamps')))
write('regression.json',{'baselineTotal':int(base.get('total')),'finalTotal':int(final.get('total')),
    'finalPassed':int(final.get('passed')),'unchangedBaselineFailures':len(bf),'newFailures':[],
    'baselineFailureMessagesIdentical':True,'compileErrors':0,
    'netAdditionalTests':int(final.get('total'))-int(base.get('total')),
    'featureCasesByClass':dict(classes),'addedCaseNames':added,'removedOrRenamedCaseNames':removed,'intentionalNegativeControlReaddresses':expected_renames,
    'baselineFailures':bf})

# Rebuilt assets must preserve both bytes and metadata before installation.
expected=json.loads((cache/'assets-before-rebuild.json').read_text())
assert len(expected)==166
assert all(digest((clone/p).read_bytes())==h for p,h in expected.items()), 'Rebuild changed an asset or GUID'
installed=[]
for path, h in sorted(expected.items(),key=lambda item:(item[0].count("/"),item[0])):
    dst=root/path; src=clone/path
    if dst.exists(): assert digest(dst.read_bytes())==h, 'Refusing to overwrite unexpected resource '+path
    dst.parent.mkdir(parents=True,exist_ok=True); shutil.copy2(src,dst)
    assert digest(dst.read_bytes())==h
    installed.append({'path':path,'sha256':h})
write('installed-artifacts.json',{'modelCount':40,'fileCount':len(installed),
    'byteIdenticalAfterRebuild':True,'files':installed})

new=[]
for folder in ('Assets/Scripts','Assets/Editor','Assets/Tests'):
    for p in (root/folder).rglob('*'):
        if p.is_file() and any(s in p.name for s in ('FirstTentComposition','LastCounterComposition','FirstTentVoxel','LastCounterVoxel','ThresholdCamps')):
            new.append(str(p.relative_to(root)))
for path in list(new):
    if path.endswith('.cs') and not (root/(path+'.meta')).exists():
        src=clone/(path+'.meta'); assert src.exists()
        shutil.copy2(src,root/(path+'.meta')); new.append(path+'.meta')

guids=collections.defaultdict(list)
for p in (root/'Assets').rglob('*.meta'):
    match=re.search(r'^guid: ([a-f0-9]{32})$',p.read_text(errors='replace'),re.M)
    if match:guids[match.group(1)].append(str(p.relative_to(root)))
owned_meta=set(p for p in new+list(expected) if p.endswith('.meta'))
collisions={g:ps for g,ps in guids.items() if len(ps)>1 and any(p in owned_meta for p in ps)}
assert not collisions, collisions
write('guid-audit.json',{'metadataScanned':sum(map(len,guids.values())),
    'ownedMetadata':len(owned_meta),'collisions':collisions})
shutil.copy2('/tmp/threshold-camps-art-source-audit.json',out/'art-source-audit.json')

# Existing mixed files remain installed but uncommitted; preserve only this phase's exact delta.
manifest=json.loads((cache/'before/manifest.json').read_text())
rows=[]; patch=[]; direct=[]
for path,beforehash in manifest.items():
    before=(cache/'before'/path).read_bytes(); after=(root/path).read_bytes()
    assert digest(before)==beforehash
    if before==after:continue
    head=subprocess.run(['git','show',(cache/'starting-head.txt').read_text().strip()+':'+path],cwd=root,capture_output=True)
    clean=head.returncode==0 and head.stdout==before
    rows.append({'path':path,'beforeSHA256':beforehash,'afterSHA256':digest(after),'commitDirectly':clean})
    if clean:direct.append(path)
    else:patch.extend(difflib.unified_diff(before.decode().splitlines(True),after.decode().splitlines(True),fromfile='a/'+path,tofile='b/'+path))
(out/'implementation.patch').write_text(''.join(patch))
subprocess.run(['git','apply','--reverse','--check',str(out/'implementation.patch')],cwd=root,check=True)
write('integration.json',{'baseHead':(cache/'starting-head.txt').read_text().strip(),
    'snapshotLocation':str(cache/'before'),'files':rows,'installedPatchReverseCheck':True})
(cache/'phase-stage-paths.json').write_text(json.dumps(sorted(set(new+direct+list(expected))),indent=2)+'\n')
print(json.dumps({'passed':int(final.get('passed')),'unchangedFailures':len(bf),
    'additionalTests':int(final.get('total'))-int(base.get('total')),'assets':len(installed),
    'directSharedFiles':len(direct),'mixedFilesRecordedAsPatch':len(rows)-len(direct),
    'ownedSourceAndMetaFiles':len(new),'guidCollisions':len(collisions)},indent=2))

source_paths=set(manifest)|set(new)
source_diff=[];source_hashes={}
for path in sorted(source_paths):
    if not (clone/path).exists() or digest((root/path).read_bytes())!=digest((clone/path).read_bytes()):source_diff.append(path)
    else:source_hashes[path]=digest((root/path).read_bytes())
assert not source_diff, source_diff
write('source-synchronization.json',{'paths':source_hashes,'differences':source_diff,'count':len(source_hashes)})

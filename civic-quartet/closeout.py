from pathlib import Path
import collections, difflib, hashlib, json, re, shutil, subprocess, sys
import xml.etree.ElementTree as E

root = Path('/Users/steven/caves-of-ooo')
cache = Path('/Users/steven/.cache/caves-of-ooo-validation/civic-quartet')
clone = Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project')
out = root / 'Docs/Verification/VoxelWorld' / sys.argv[2]
out.mkdir(exist_ok=True)
def digest(data): return hashlib.sha256(data).hexdigest()
def write(name, value): (out/name).write_text(json.dumps(value,indent=2)+'\n')

# The complete suite is the authority; targeted checks alone cannot close this phase.
base = E.parse(root/'Docs/Verification/VoxelWorld/TC20-full-verified/results.xml').getroot()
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
# The newly authored Tine profile is no longer a valid plain-village negative.
expected_renames={}
for name in removed:
    replacement=name.replace('SoddenProfileTests.Tine_IsNotABoatTown','SoddenProfileTests.APlainVillageDoesNotGrowTheSumpholdBoatyard')
    assert replacement!=name and replacement in added, 'Unexpected removed case '+name
    assert f[replacement].get('result')=='Passed'
    expected_renames[name]=replacement
assert len(expected_renames)==1, expected_renames
classes=collections.Counter(t.get('classname') for t in f.values() if any(s in t.get('classname','') for s in ('GantryComposition','GantryVoxel','TineComposition','TineVoxel','QuillholdComposition','QuillholdVoxel','TallyComposition','TallyVoxel','CivicQuartet')))
assert sum(classes.values())==433, classes
write('regression.json',{'baselineTotal':int(base.get('total')),'finalTotal':int(final.get('total')),
    'finalPassed':int(final.get('passed')),'unchangedBaselineFailures':len(bf),'newFailures':[],
    'baselineFailureMessagesIdentical':True,'compileErrors':0,
    'netAdditionalTests':int(final.get('total'))-int(base.get('total')),
    'featureCasesByClass':dict(classes),'addedCaseNames':added,'removedOrRenamedCaseNames':removed,'intentionalNegativeControlReaddresses':expected_renames,
    'baselineFailures':bf})

# Rebuilt assets must preserve both bytes and metadata before installation.
expected=json.loads((cache/'assets-before-rebuild.json').read_text())
assert len(expected)==380
assert all(digest((clone/p).read_bytes())==h for p,h in expected.items()), 'Rebuild changed an asset or GUID'
installed=[]
for path, h in sorted(expected.items(),key=lambda item:(item[0].count("/"),item[0])):
    dst=root/path; src=clone/path
    if dst.exists(): assert digest(dst.read_bytes())==h, 'Refusing to overwrite unexpected resource '+path
    dst.parent.mkdir(parents=True,exist_ok=True); shutil.copy2(src,dst)
    assert digest(dst.read_bytes())==h
    installed.append({'path':path,'sha256':h})
write('installed-artifacts.json',{'modelCount':92,'fileCount':len(installed),
    'byteIdenticalAfterRebuild':True,'files':installed})

manifest=json.loads((cache/'before/manifest.json').read_text())
new=[p for p in json.loads((cache/'latest-sync.json').read_text()) if p not in manifest]
assert len(new)==66

guids=collections.defaultdict(list)
for p in (root/'Assets').rglob('*.meta'):
    match=re.search(r'^guid: ([a-f0-9]{32})$',p.read_text(errors='replace'),re.M)
    if match:guids[match.group(1)].append(str(p.relative_to(root)))
owned_meta=set(p for p in new+list(expected) if p.endswith('.meta'))
collisions={g:ps for g,ps in guids.items() if len(ps)>1 and any(p in owned_meta for p in ps)}
assert not collisions, collisions
write('guid-audit.json',{'metadataScanned':sum(map(len,guids.values())),
    'ownedMetadata':len(owned_meta),'collisions':collisions})
# Imported-art tests verify all mesh assets; independent source audit is copied in final docs step.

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

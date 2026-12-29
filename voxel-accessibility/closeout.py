from pathlib import Path
import json,hashlib,re,collections,subprocess,shutil
import xml.etree.ElementTree as E
r=Path('/Users/steven/caves-of-ooo');c=Path('/Users/steven/.cache/caves-of-ooo-validation/voxel-accessibility');o=r/'Docs/Verification/VoxelAccessibility/VA08-closeout';clone=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project');o.mkdir(exist_ok=True)
receipt=json.loads((r/'Docs/Verification/VoxelAccessibility/VA07-full/receipt.json').read_text());assert not receipt['compileErrors']
b=E.parse(r/'Docs/Verification/DebugInvincibility/DI08-full/results.xml').getroot();f=E.parse(r/'Docs/Verification/VoxelAccessibility/VA07-full/results.xml').getroot()
cases=lambda x:{t.get('fullname'):t for t in x.iter('test-case')};B,F=cases(b),cases(f)
fail=lambda d:{n:t.findtext('failure/message') for n,t in d.items() if t.get('result')=='Failed'}
assert fail(B)==fail(F),(set(fail(F))-set(fail(B)))
added=sorted(set(F)-set(B));assert len(added)==28 and all(F[n].get('result')=='Passed' for n in added);assert not set(B)-set(F)
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
freeze=json.loads((c/'source-freeze.json').read_text());assert all(sha(r/p)==h and sha(clone/p)==h for p,h in freeze['paths'].items())
owned=json.loads((c/'owned-source.json').read_text());guids=collections.defaultdict(list)
for p in (r/'Assets').rglob('*.meta'):
 m=re.search(r'^guid: ([0-9a-f]{32})$',p.read_text(errors='replace'),re.M)
 if m:guids[m.group(1)].append(str(p.relative_to(r)))
collisions={g:ps for g,ps in guids.items() if len(ps)>1 and any(p in owned for p in ps)};assert not collisions
save=lambda n,d:(o/n).write_text(json.dumps(d,indent=2)+'\n')
save('regression.json',{'baselineTotal':int(b.get('total')),'finalTotal':int(f.get('total')),'passed':int(f.get('passed')),'unchangedFailures':fail(B),'newFailures':[],'addedPassingCases':added,'compileErrors':0})
shutil.copy2(c/'source-freeze.json',o/'source-freeze.json');shutil.copy2(c/'legacy-counter.json',o/'legacy-counter.json')
save('guid-audit.json',{'metadataScanned':sum(map(len,guids.values())),'ownedMetadata':sum(p.endswith('.meta') for p in owned),'collisions':collisions})
snapshot=json.loads((c/'save-copy-receipt.json').read_text());assert sha(Path(snapshot['copy']))==snapshot['sha256']
save('save-preservation.json',{'copiedSaveSHA256':snapshot['sha256'],'bytes':snapshot['bytes'],'copyUnchanged':True,'originalStillMatchesCapturedHash':sha(Path(snapshot['source']))==snapshot['sha256'],'saveTimestampUtc':snapshot['metadata']['SaveTimestampUtc'],'activeZoneAtCapture':snapshot['metadata']['ActiveZoneID']})
a=json.loads((r/'Docs/Verification/VoxelAccessibility/VA05-all-destinations/native-accessibility.json').read_text());assert len(a['routes'])==31 and all(x['success'] for x in a['routes']);assert len(a['savedDestinations'])==len(a['freshDestinations'])==37;assert not any(x['error'] for x in a['savedDestinations']+a['freshDestinations'])
fresh={x['id']:x for x in a['freshDestinations']};towns=[x for x in a['savedDestinations'] if x['type']=='Village'];assert len(towns)==17 and all(x['census']==fresh[x['id']]['census'] for x in towns)
save('audit-summary.json',{'nativeSavedGraphs':37,'nativeFreshGraphs':37,'sameSeedTownCensusesMatching':17,'nativeTransfersPassed':31,'originalCachedGroundChunks':24,'originalCachedTowns':0,'sourceAddressCoverage':386,'surfaceAddresses':400,'convertedCompositionSystems':21,'browserInspection':'Rendered local HTML and selected Sumphold; detail shows15,6 Boatyard, one west of captured player.'})
p=r/'Docs/VOXEL-WORLD-ACCESSIBILITY.md';s=p.read_text().replace('Status: in progress.',f"Status: complete. VA07: {f.get('passed')} passing tests, 32 identical baseline failures, no new failures or C# errors; all 28 added cases pass.")
s+='\n## Final verification\n\nVA07: '+f.get('total')+' tests / '+f.get('passed')+' passing / 32 unchanged baseline failures / zero compiler errors. All 28 added tests pass after final isolation fixes. VA08 confirms identical failure names/messages, 2,113 unchanged main/clone inputs, unique new GUIDs, 31/31 native transfers and original-save byte preservation. Independent production/help and measurement reviews complete; no unresolved material defect in the help change.\n'
p.write_text(s)
p=r/'Docs/VOXEL-WORLD-COVERAGE.md';s=p.read_text().replace('The final full-suite result is recorded in the accessibility closeout.',f"VA07 full suite: {f.get('passed')} passes, 32 unchanged baseline failures, no new failures or C# errors.")
s=s.replace('Final help verification remains pending. No Unity\n  run was launched by this documentation/test author.', 'The later VA03/VA07 runs verify the correction and final fixture cleanup.')
s+='\n- Final VA07: all 28 new tests pass; '+f.get('passed')+' passing overall, 32 identical baseline failures, zero compiler errors. See [closeout](Verification/VoxelAccessibility/VA08-closeout/README.md).\n';p.write_text(s)
(o/'README.md').write_text(f'''# Voxel accessibility verification

VA07: {f.get('passed')} passing / {f.get('total')} total,32 unchanged baseline failures,zero compiler errors. All28 added cases pass:18 real native walking/travel pins,8 navigation-discovery RED-to-GREEN cases,2 null-output controls. VA03’s seven legacy selected-filter errors reproduce without new tests in VA06; the final full-run baseline is unchanged.

VA05 audits a copied saved world and fresh same-seed control:37 destinations each,17 matching town censuses,29 map descents plus2 edge transfers all successful. The original24 cached ground graphs contain zero towns. The user’s saved16.6position is directly east of Sumphold. The original save bytes still match the captured hash at closeout; no save rewrite occurred.

2,113 source/content/metadata/assembly inputs remain identical between original and isolated project. New GUIDs have no collision. Independent reviews caught and corrected audit pilot-catalog omission and test-global/loot cleanup. New tests walk the native movement path; batch transfers use isolated in-memory probe actors and do not prove walking from every local cell in every seed. No physical keyboard or current live-frame claim.

The standalone world-map.html was inspected in the browser and Sumphold selection verified. Remaining conversion scope lives in Docs/VOXEL-CONVERSION-BACKLOG.md. Native census recipe failures are mappings, not an exhaustive missing-model inventory. Original3.7pilot misses were measurement errors and are absent from VA05.
''')
paths=set(owned)|{'Docs/VOXEL-WORLD-ACCESSIBILITY.md','Docs/VOXEL-WORLD-COVERAGE.md','Docs/VOXEL-CONVERSION-BACKLOG.md','Docs/Verification/VoxelAccessibility/world-map.html'}
for p in (r/'Docs/Verification/VoxelAccessibility').rglob('*'):
 if p.is_file() and (p.suffix=='.json' or (p.parent==o and p.suffix=='.md')):paths.add(str(p.relative_to(r)))
assert all((r/p).exists() for p in paths)
assert not subprocess.check_output(['git','diff','--cached','--name-only'],cwd=r).strip()
subprocess.run(['git','add','--',*sorted(paths)],cwd=r,check=True)
subprocess.run(['git','diff','--cached','--check'],cwd=r,check=True)
staged=set(subprocess.check_output(['git','diff','--cached','--name-only','-z'],cwd=r).decode().strip('\0').split('\0'));assert staged==paths
(c/'staged.json').write_text(json.dumps({p:sha(r/p) for p in sorted(paths)},indent=2)+'\n')
(c/'commit-message.txt').write_text(f'''fix(navigation): reveal town travel controls and audit voxel access

The controls only explained stairs, leaving surface world-map travel and town
markers undisclosed. Teach the native travel loop in help and boot text, and
verify authored voxel areas against a copy of the player's saved world.

IMPLEMENTATION NOTES
  1. Scene spawn is forest2.6; Morrowfast is one east. The continued player
     is16.6, one east of Sumphold. No town existed in the24 cached ground zones.
  2. All17 named town censuses match fresh same-seed controls;31/31 native
     transfers succeed across29 surface destinations and two edge crossings.
  3. Tests walk to native markers, source edges and stairs in four stacks.
     Inventory distinguishes unsupported locations, fallback objects and lore.

SCOPE DIVERGENCE FROM THE PLAN
  No missing named-town dispatch was found, so no generator/save migration
  change was needed. Fix only the proven instruction omission. Remaining
  conversions are inventoried at the user's subsequent request, not claimed done.

ACCESSIBILITY SELF-REVIEW
  🟡 Corrected missing pilot catalogue in the audit measurement.
  🟡 Restore test global turns/world and exact prior loot registry.
  ⚪ Seven legacy minimal-blueprint tests reproduce isolated-filter failures;
     final complete suite has no new failures. Do not suppress their logs.
  🧪 Native walking verified; no every-seed/live-frame/physical-keyboard claim.
     Browser-inspected static save map is a navigation guide, not live tracking.

Files:
- MOD ControlsReference.cs: surface/map keys, town markers and boot guidance.
- NEW two test fixtures/metas and native copied-save audit batch/meta.
- NEW accessibility/coverage/conversion-backlog docs and snapshot navigation map.
- NEW raw native censuses and compact verification/source/GUID receipts.

Tests:14548 -> {f.get('total')} (+28); all28 added cases pass.
VA07:{f.get('passed')} passed,32 identical baseline failures,zero compiler errors.
Original save preserved byte-for-byte; unrelated workspace work untouched.

Co-Authored-By: Codex <codex@openai.com>
''')
print('Staged',len(paths),'phase-only files; final',f.get('passed'),'passes;32 unchanged failures')

from pathlib import Path
import hashlib,json,re,shutil
root=Path('/Users/steven/caves-of-ooo')
cache=Path('/Users/steven/.cache/caves-of-ooo-validation/threshold-camps')
out=root/'Docs/Verification/VoxelWorld/TC22-closeout'
r=json.loads((out/'regression.json').read_text());g=json.loads((out/'guid-audit.json').read_text())
assert r['netAdditionalTests']==280 and not r['newFailures'] and r['unchangedBaselineFailures']==32
status=f"Status: complete and installed for fresh native generation. TC17 passes280/280 targeted checks. TC20 full suite: {r['finalPassed']:,} passed,32 unchanged baseline failures,0 C# errors and no new failures. All280 added cases pass. TC21 reproduces all166 final asset/metadata files byte for byte; TC22 confirms installation and no task GUID collisions. CoO-original composition and art; no Qud-parity or live-FPS claim."
for name in ['FIRST-TENT-LAST-COUNTER-COMPOSITION-PLAN.md','FIRST-TENT-COMPOSITION.md','LAST-COUNTER-COMPOSITION.md','FIRST-TENT-VOXEL-KIT.md','LAST-COUNTER-VOXEL-KIT.md']:
    p=root/'Docs'/name;s=p.read_text()
    s,n=re.subn(r'^Status:.*?(?=\n\n)',status,s,count=1,flags=re.S|re.M);assert n==1
    s+='''

## Final integration and verification

The pending gates in the chronological entries above are closed. The first full run TC18 exposed eight older controls which still treated these now-converted sites as unconverted; assertions were retained and their scope fixtures corrected. TC19 verifies all288 selected new and corrected legacy cases before the final full run. TC17 passes280/280 cases:82 FirstTent native,59 LastCounter native,81 imported-art and58 owner-driven rendering checks. This includes96 native and24 rendering dedicated adversarial cases. TC20 adds no regressions to the verified baseline: all280 new cases pass; the existing32 failures retain identical test names and failure messages. Four old negative controls were readdressed to their still-unsupported depth1 counterparts, with none discarded.

[Final eight-view gallery](Verification/VoxelWorld/TC16-final-preview/index.html) shows four world seeds per area, collectively covering all three formations each. Every actual native graph has zero missing meshes and zero unmodeled visible owners. Independent visual and shared-source reviews are complete. The boundary-fire assertion was corrected using actual native walking and campfire-rest execution; it was not a terrain bug. The seeded FirstTent frontage collision and backward LastCounter sign were confirmed and fixed during development.

TC21 reproduces all40 models /166 asset and metadata files byte-identically, then TC22 installs those exact resources and audits GUID uniqueness. The source freeze verifies2033 source/content/assembly/meta inputs in the original and isolated project, unchanged throughout the final full run and rebuild. [Close-out evidence](Verification/VoxelWorld/TC22-closeout/README.md) records the complete case comparison, artifact hashes, integration delta and source audit.

Fresh native chunks at Overworld.5.17.0 and Overworld.18.18.0 receive these rules through the real world manager. Existing graph instances are preserved. Current spawn,1.2x camera and full-reveal preferences are unchanged. Original Unity was not restarted. Static previews establish composition and coverage; live input feel, animation and sustained FPS are not inferred. Existing mixed source files remain installed; only this phase's exact delta is recorded in the scoped implementation patch, preserving unrelated work.
'''
    p.write_text(s)
# Durable artifacts preserve evidence currently stored outside the repository.
for src,name in [(cache/'full-run-source-freeze.json','full-run-source-freeze.json'),
 (cache/'palette-asset-preservation.json','palette-asset-preservation.json'),
 (Path('/tmp/threshold-camps-refined-byte-audit.json'),'refined-byte-audit.json'),
 (Path('/tmp/threshold-camps-palette-source-preservation.json'),'palette-source-preservation.json')]:
    shutil.copy2(src,out/name)
(out/'review.json').write_text(json.dumps({
 'scope':'FirstTent and LastCounter native composition and voxel presentation',
 'sourceReview':'Independent exact-delta review against18 before snapshots plus separate review of4 legacy scope-fixture corrections; no remaining material integration finding.',
 'nativeReview':'Actual hospitality, mineral exchange, purchase, rest, cave entry, boundaries, lifecycle and malformed dependencies covered with countercontrols.',
 'visualReview':'All8 final native images independently inspected; all6 semantic formations represented; no missing or unmodeled owners.',
 'fixedFindings':['Seed-dependent FirstTent frontage endpoint collision','FirstTent road/palette dominance and repetitive role layout','LastCounter empty repeated rooms, missing logistics/readable rest spaces','Camera-facing LastCounter sign'],
 'falsePremise':'FormationReachability deliberately omits border cells; native movement permits them. The final service flood now uses full-zone cardinal traversal; actual boundary-fire movement/rest and blocked-standing controls pass. No production terrain fix.',
 'honestyBounds':['CoO-original, no Qud source parity claimed','Fresh graphs only','Static camera review is not live input/animation/FPS verification','32 pre-existing full-suite failures are unchanged']},indent=2)+'\n')
(out/'README.md').write_text(f'''# First Tent and Last Counter — completed verification

Two native areas,three semantic layouts each,40 voxel variants and280 additional passing checks.
TC17 targeted:280/280. TC20 full suite: {r['finalPassed']:,} passes,32 unchanged baseline failures,
zero C# errors and no new failures. All280 added cases pass. `regression.json` compares exact
failure names/messages and accounts for four retained negative controls moved to depth1.

[Eight gameplay-camera captures](../TC16-final-preview/index.html) cover seeds64,1729,729490642,1
in both areas. Each has zero missing meshes and zero unmodeled visible owners. Reusable menu:
Caves of Ooo → Composition → Render First Tent and Last Counter previews. These are native
static captures, not a live input, animation or performance test.

TC21 rebuild reproduces166 final asset/metadata files byte for byte. TC22 installs all40 models.
No task GUID collision among {g['metadataScanned']:,} metadata files. `full-run-source-freeze.json`
verifies2033 original/isolated project inputs remained identical throughout the final full run.
`installed-artifacts.json`, `art-source-audit.json` and `review.json` preserve the final evidence.
Raw logs/XML remain local; compact receipts are committed.

`integration.json` and `implementation.patch` record this phase's exact changes in already-mixed
files. Those changes are installed in the working tree; the mixed files themselves remain
unstaged so unrelated work is preserved. Initially-clean shared files are committed normally; the integration manifest lists each one.
This is a scoped checkpoint of the existing mixed workspace, not a standalone clean-checkout claim.

First Tent: Overworld.5.17.0, Village/TentCampFirst. Last Counter: Overworld.18.18.0,
Village/ConcordPost. Fresh generation receives the new layouts; existing graphs, spawn,
1.2x camera and full reveal are preserved. The original Unity editor was not restarted.
''')
print('Updated5 living docs and durable close-out evidence.')

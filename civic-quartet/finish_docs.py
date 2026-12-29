from pathlib import Path
import json,re,shutil
root=Path('/Users/steven/caves-of-ooo');cache=Path('/Users/steven/.cache/caves-of-ooo-validation/civic-quartet');out=root/'Docs/Verification/VoxelWorld/CQ19-closeout'
r=json.loads((out/'regression.json').read_text());g=json.loads((out/'guid-audit.json').read_text())
assert r['netAdditionalTests']==434 and not r['newFailures'] and r['unchangedBaselineFailures']==32
status=f"Status: complete and installed for fresh native generation. CQ13 passes all 433 targeted checks. CQ18 full suite: {r['finalPassed']:,} passed, 32 unchanged baseline failures, zero C# errors and no new failures. CQ15 reproduces all 380 asset/metadata files byte for byte; CQ19 confirms installation and GUID uniqueness. CoO-original composition and art; no Qud-parity or live-FPS claim."
names=['VOXEL-CIVIC-QUARTET.md','GANTRY-COMPOSITION.md','GANTRY-VOXEL-KIT.md','TINE-COMPOSITION.md','TINE-VOXEL-KIT.md','QUILLHOLD-COMPOSITION.md','TALLY-COMPOSITION.md']
for name in names:
 p=root/'Docs'/name;s=p.read_text();s,n=re.subn(r'^Status:.*?(?=\n\n)',status,s,count=1,flags=re.S|re.M);assert n==1
 s+='''

## Final integration and verification

The pending gates in earlier chronological entries are closed. CQ14 exposed one additional literal equipment-list failure: GantryRegistrar was missing from the expected kit table. The retained equipment ownership/loot exclusions now include its intentional gloves and boots; CQ17 verifies the complete equipment fixtures before the final full run. CQ13 passes all 433 phase checks, including 219 cases in dedicated adversarial fixtures. CQ18 adds 434 passing cases to the verified TC20 baseline: all 32 existing failures have identical test names and failure messages. One former Tine negative control was renamed and both Tine/Gantry plain-village controls now explicitly select an ordinary profile; their negative assertions remain intact.

[Final twelve-view gallery](Verification/VoxelWorld/CQ12-final-preview/index.html) covers all three actual formations in each of the four towns. All requested seeds are nonzero and match each native manager's effective seed. Every capture has zero missing meshes and zero unmodeled visible owners. CQ05/CQ08 seed-zero formation labels are superseded evidence. Independent source, player-flow and final visual reviews are complete.

The phase adds 92 combined-mesh models, with four variants per family and no more than two palette colors per model. CQ15 rebuild reproduces all 380 asset and metadata files byte for byte. CQ19 checks the installed resources, GUID uniqueness and exact synchronization of 2,099 source/content/assembly/meta inputs between the working project and the isolated validation project. [Close-out evidence](Verification/VoxelWorld/CQ19-closeout/README.md) records the case comparison, asset hashes and exact shared-source delta.

Fresh native generation receives the new rules at Gantry (7,8), Tine (13,7), Quillhold (14,9) and Tally (10,14), surface depth 0. Existing graph instances remain intact. Native trade, containers, copying, lodging, rental frontages, water contact, destruction and entity lifetimes remain authoritative. The current spawn, 1.2x camera and full reveal are unchanged. The original Unity editor was not restarted. Static captures establish scene composition and coverage; they do not measure live input feel, animation or sustained frame rate.

New files and originally clean shared files are committed directly. Exact changes in already-mixed shared files are installed in the working tree and preserved in the close-out implementation patch, without committing unrelated work. This is a scoped checkpoint of the existing mixed workspace, not a standalone clean-checkout claim.
'''
 if name=='VOXEL-CIVIC-QUARTET.md':
  s=s.replace('Pending implementation. Severity triage and resolved findings will be recorded here and in site docs before commit.', 'Review complete. Resolved findings and bounded verification are recorded below and in each site document. No unresolved material finding remains from the independent source, player-flow and final camera passes.')
  s=s.replace('Pending implementation; exact phase manifest and shared-file patch will be attached in closeout evidence.', 'Per-area composition plans/builders, voxel kit libraries/editor generators, native/adversarial/art tests, the reusable native preview harness and gallery are new. Shared map routing, service placement, scope, recipes and presentation are recorded in `CQ19-closeout/integration.json` and `implementation.patch`; installed resource hashes are in `installed-artifacts.json`. Nine blueprint definitions and one ordinary registrar conversation are included.')
  s=s.replace('Reviewed refined gameplay-camera captures of all formations.', 'Reviewed final CQ12 gameplay-camera captures of all twelve actual formations.')
  s=s.replace('full suite pending.', 'final full regression passed with unchanged baseline debt.')
  s+='''
### Final corrections and ship log

- 🟡 CQ11 preview failure: seed zero invoked the game's nondeterministic sentinel while the image label used literal zero. The preview now chooses nonzero representative seeds, asserts the effective native seed, and records it. CQ13 passes the four preview regression cases; CQ12 replaces the invalid historical views.
- 🟡 CQ09 travelling actor discontinuity: Scribes and Tent-Right hosts now retain the same model family and instance-stable variant across all four towns. Their native identity, conversation and inventory are unchanged.
- ⚪ CQ14: a literal NPC equipment allowlist predated the new Gantry registrar. Added its intended LeatherGloves/LeatherBoots row, retaining all exact-kit, real-ownership and humanoid-loot exclusions; this automatically adds one real-equipment creation test. CQ17 and CQ18 close that compatibility gate.
- 🟢 2026-09-16: finished four native areas, twelve formations, nine new blueprint definitions and 92 voxel models. Completed focused/full regression, deterministic art rebuild, independent review, source/GUID audit, living docs and scoped checkpoint.
- 🧪 Deferred evidence only: live movement feel, long-session frame pacing and exhaustive all-seed aesthetics require interactive observation. No substitute claim is made from static captures.
'''
 p.write_text(s)
for name in ['full-run-source-freeze.json','metadata-preflight.json','metadata-template-audit.json']:
 shutil.copy2(cache/name,out/name)
audit=Path('/tmp/civic-quartet-independent-mesh-audit.json')
if audit.exists():shutil.copy2(audit,out/'independent-mesh-audit.json')
(out/'review.json').write_text(json.dumps({
 'scope':'Gantry, Tine, Quillhold and Tally native composition and voxel presentation',
 'sourceReview':'Independent area reviews plus shared exact-delta/player-flow review; final one-row registrar equipment contract separately reviewed with strict exclusions retained; no remaining material integration finding.',
 'nativeReview':'Actual service stock, conversation, hospitality, copying, rental, reachability, current cave footprints, destruction, container spill, lifecycle and scope counterchecks.',
 'visualReview':'All twelve final native captures inspected; three formations per area with requested/effective nonzero seed agreement; zero missing/unmodeled visible owners.',
 'fixedFindings':['Quillhold dormitory-like refectory replaced with shared tables/chairs and separate rest','Unprotected Scribe standing cell','Disconnected archive bookcases','Missing native Tine reed model alias','Over-bright repeated Tine/Tally trim and crates','Narrow exchange/loading entrances','Travelling Scribe/host model discontinuity','Zero sentinel mislabeling preview formation'],
 'honestyBounds':['CoO-original, no Qud parity claimed','Fresh graphs only','Static camera review does not measure live input/animation/FPS','32 pre-existing full-suite failures are unchanged','Mixed shared source integration is captured as an exact patch rather than broad-staged']},indent=2)+'\n')
(out/'README.md').write_text(f'''# Civic quartet — completed verification

Four native areas, three semantic formations each, 92 voxel models and 434 additional passing checks.
CQ13 targeted: **433/433** (219 dedicated adversarial cases). CQ18 full suite: **{r['finalPassed']:,} passed,
32 unchanged baseline failures**, zero C# errors and no new failures. `regression.json` compares exact
failure names/messages and accounts for the retained plain-village negative controls.

[Explore twelve gameplay-camera captures](../CQ12-final-preview/index.html). Each area has three distinct
formations with requested seed equal to effective `actualWorldSeed`, never zero. Every capture has zero
missing meshes and zero unmodeled visible owners. Reusable editor menu: Caves of Ooo → Composition →
Render Gantry, Tine, Quillhold and Tally previews. These static native captures do not measure live input,
animation or sustained performance.

CQ15 reproduces all 380 final asset/metadata files byte for byte. CQ19 verifies all 92 installed models.
No task GUID collision among {g['metadataScanned']:,} metadata files. The source freeze verifies 2,099
original/isolated-project inputs remained identical throughout the final suite and rebuild.
`installed-artifacts.json`, `guid-audit.json`, `review.json` and `full-run-source-freeze.json` preserve evidence.
Raw Unity logs/XML remain local; compact receipts are committed.

`integration.json` and `implementation.patch` record exact phase changes to already-mixed files.
These changes are installed in the working tree. Mixed files themselves remain unstaged, preserving
unrelated work. Initially clean shared files and new phase files are committed normally.
This is a scoped checkpoint of the existing mixed workspace, not a standalone clean-checkout claim.

Fresh surface sites: Gantry **Overworld.7.8.0**, Tine **Overworld.13.7.0**,
Quillhold **Overworld.14.9.0**, Tally **Overworld.10.14.0**. Existing graphs, spawn,
1.2x camera and full reveal remain intact. Original Unity was not restarted.
''')
print('Updated seven living docs and durable closeout evidence')

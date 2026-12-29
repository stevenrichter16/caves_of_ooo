from pathlib import Path
import json
root=Path('/Users/steven/caves-of-ooo');close=root/'Docs/Verification/VoxelWorld/WB16-closeout'
r=json.loads((close/'regression.json').read_text());g=json.loads((close/'guid-audit.json').read_text())
summary=f"{r['finalPassed']:,} passes, {r['unchangedBaselineFailures']} unchanged baseline failures, zero C# errors and no new failures. All {r['netAdditionalTests']} additional tests pass."
def status(name,body):
 p=root/'Docs'/name;s=p.read_text();a=s.index('\n## ');p.write_text(s[:s.index('\n')]+'\n\n'+body+'\n'+s[a:])
status('CINDERHOLD-SUMPHOLD-COMPOSITION-PLAN.md','Status: complete and installed. Two native surface places, 64 voxel model variants. WB11 passes all282 focused tests. WB14 full regression: '+summary+'\n\nThis is the first pair in the current four-area request, following `e6c47fdc` on `codex/voxel-town-generator`. The Drowned Ledger and Marrowstye follow as the second pair under their own verification plan. CoO-original composition and art. Current spawn, camera1.2× view, full reveal and existing native graphs are preserved.\n\n[Six native gameplay-camera previews](Verification/VoxelWorld/WB10-refined-preview/index.html) · [Final verification](Verification/VoxelWorld/WB16-closeout/README.md).')
for name,n in [('CINDERHOLD-COMPOSITION.md',85),('SUMPHOLD-COMPOSITION.md',45)]:
 status(name,f'Status: complete and installed. All {n} owned native checks pass within WB11’s282/282 focused run. WB14 full regression: '+summary+'\n\nCoO-original named-site composition. See [the aggregate plan](CINDERHOLD-SUMPHOLD-COMPOSITION-PLAN.md) for source corrections, implementation, visual review and exact integration records.')
for name,n in [('CINDERHOLD-VOXEL-KIT.md',40),('SUMPHOLD-VOXEL-KIT.md',24)]:
 status(name,f'Status: complete and installed, {n} combined-mesh voxel variants. WB11 passes the actual asset and native-owner coverage tests. WB15 rebuild preserves all262 combined asset/metadata files byte for byte. WB10’s six native captures have zero missing meshes or unmodeled visible owners.\n\nCoO-original art with at most two palette swatches and240 vertices per model. [Native contracts and complete verification](CINDERHOLD-SUMPHOLD-COMPOSITION-PLAN.md).')
p=root/'Docs/CINDERHOLD-SUMPHOLD-COMPOSITION-PLAN.md';s=p.read_text();s+='''
## Final review and verification

- WB09 confirms the lifecycle, well-frontage and drama reservation fixes. Its
  new art assertions fail before adding stall/token/path/water families. One
  player-flow test had an incorrect premise: Zone.ProjectPool already projects
  a live pool into permanent TileState, and UnprojectPool removes the projection
  with its last owner. The corrected test exercises actual MovementSystem wet
  contact, dry-board countercontrol and last-owner removal. No native liquid
  behavior was changed to satisfy an appearance test.
- WB10 exports64 models and renders the two native areas at three seeds, with
  zero missing meshes and zero unmodeled visible owners in all six captures.
  Independent review accepted low cutaway walls, quieter packed roads and the
  distinct teal wet cuts. Models remain one-cell owners, with small faces/tools
  necessarily small at full-chunk framing.
- WB11 passes all282 focused tests. Actual pruning acceptance/posting/payment,
  shop purchase/restocking, forge versus anvil, terrain destruction, wet/dry
  movement, runtime profile vetoes, late population, cave arrivals, reference
  identity, palette/bounds/corruption and ownership refresh are exercised.
'''
s+='- WB14 full regression: '+summary+'\n'
s+=f'''- WB15 successfully rebuilds all262 final asset/metadata files byte for byte.
  The initial48 models and their metadata remain identical; only the two library
  assets expanded their entry arrays before the final64-model rebuild.
- Installed all64 models under the two build-visible Resources folders. No
  task GUID collision exists among {g['metadataScanned']:,} scanned metadata files.
  Final source/input hashes match the isolated Unity validation project.
- Shared files already containing other work remain installed and are captured
  as this phase’s exact `implementation.patch`. Initially clean shared files
  and new task-owned sources/assets/docs are committed directly. The patch’s
  reverse check passes; unrelated changes are not staged.

| Severity | Finding and resolution |
|---|---|
| 🟡 Native lifecycle | A refused base call cleared a valid Cinderhold plan. Rejection now preserves the successful owner and pending late-profile authority. |
| 🟡 Circulation | One seed aligned a Sumphold doorway with the future solid well. Its route now joins the clear northern frontage instead. |
| 🟡 Late population | House drama ignored reservations. Both exact named sites opt into reserved-cell exclusion for interior and fallback placement; ordinary villages retain their default. |
| 🟡 Coverage/readability | Late MarketStall and dynamic quest tokens needed models. Roads were too bright and pool surfaces looked like grass. Exact native mappings and16 additional coarse models fix the gaps. |
| 🔵 Source corrections | Current mapped tiers/biomes, native pruning−9 reputation, forge/anvil differences, descriptive boats/rolls and owner-projected water supersede earlier assumptions. |
| 🧪 Visual limits | Native headless contracts, static gameplay-camera composition and model coverage are verified. Live input feel, animation and sustained FPS were not measured. |
| ⚪ Native scope | No new boat driving, toll collection, Black-Gall mining, curing, save migration or global biome replacement is claimed. Existing fixture policies remain authoritative. |

Files: two logical plans and three builders per named site; core/adversarial
native fixtures; two voxel libraries, two offline art builders and art fixtures;
shared manager/scope/renderer/catalog/presentation integration; scoped drama
placement; a disposable native preview menu and gallery helper;64 generated
models, copied metadata, living docs and verification receipts. Exact file
paths and before/after hashes are in the integration manifest.
'''
p.write_text(s)
(close/'README.md').write_text(f'''# Cinderhold and Sumphold — completed verification

Two native chunks,64 voxel variants,282 additional passing tests. WB11 focused:
282/282. WB14 full suite: {summary}

[Inspect six native camera captures](../WB10-refined-preview/index.html).
All have zero missing meshes and zero unmodeled visible owners. The reusable
menu is Caves of Ooo → Composition → Render Cinderhold and Sumphold previews.
`python3 Tools/workshop_bog_gallery.py <preview-directory>` rebuilds the viewer.

All262 generated asset/metadata files are installed and reproduce byte for byte
on WB15. No task GUID collides among {g['metadataScanned']:,} scanned metadata.
`source-synchronization.json` verifies the final tested sources. `integration.json`
and `implementation.patch` isolate this phase’s changes in already-mixed files;
unrelated work is excluded from staging. Raw logs/XML remain local; compact
receipts and the final previews are checked in.

New layouts apply to fresh generation. Current graphs, spawn, camera and reveal
settings remain intact. Headless gameplay contracts and static camera views do
not establish live input feel or sustained frame rate. The original Unity
session was not restarted.
''')
print('Updated five living docs and final receipt.')

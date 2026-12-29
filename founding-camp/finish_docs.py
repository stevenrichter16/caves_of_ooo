from pathlib import Path
import json

root=Path('/Users/steven/caves-of-ooo')
close=root/'Docs/Verification/VoxelWorld/FC23-closeout'
r=json.loads((close/'regression.json').read_text())
g=json.loads((close/'guid-audit.json').read_text())
sync=json.loads((close/'source-synchronization.json').read_text())
summary=(f"{r['finalPassed']:,} passing tests, exactly {r['unchangedBaselineFailures']} unchanged baseline failures, "
         f"zero C# errors and no new failures. All {r['netAdditionalTests']} additional tests pass.")
def status(name, body):
    p=root/'Docs'/name;s=p.read_text();p.write_text(s[:s.index('\n')]+ '\n\n'+body+'\n'+s[s.index('\n## '):])

status('OLDERDEEP-WELLMEET-COMPOSITION-PLAN.md',
    'Status: complete and installed. Four native chunks, 116 voxel model variants. '
    'FC18 passed 652 focused checks; FC20b passed 451 scope/art/native regression checks. '
    'FC22 completed the full suite: '+summary+'\n\n'
    'This is the second pair requested on 2026-09-15, following Cathedral/Stillleaf '
    'in `3f0f1ad8`. CoO-original composition and art, not a Qud implementation port. '
    'The running user editor, camera, 1.2× view, full reveal, spawn and saved graphs '
    'were not changed by this phase. See '
    '[the verification receipt](Verification/VoxelWorld/FC23-closeout/README.md) and '
    '[twelve native previews](Verification/VoxelWorld/FC17-final-preview/index.html).')
for name,count in [('OLDERDEEP-COMPOSITION.md',85),('WELLMEET-COMPOSITION.md',55)]:
    status(name,f'Status: complete and installed; all {count} owned native tests pass. '
        'The final exported art and complete owner coverage pass FC17/FC18/FC20b. '
        'FC22 full regression has '+summary+'\n\n'
        'The aggregate review and implementation record are in '
        '[OLDERDEEP-WELLMEET-COMPOSITION-PLAN.md](OLDERDEEP-WELLMEET-COMPOSITION-PLAN.md). '
        'Static native previews do not establish live input feel or sustained frame rate.')
for name,count in [('OLDERDEEP-VOXEL-KIT.md',40),('WELLMEET-VOXEL-KIT.md',76)]:
    status(name,f'Status: complete and installed, {count} combined-mesh model variants. '
        'The two kits total 116 models. FC21b rebuild preserved all 470 asset and '
        'metadata files byte for byte; final art tests and owner-coverage gates pass. '
        'CoO-original art for native owners, not a new gameplay system or Qud port. '
        'Final results and visual limits are recorded in '
        '[the area plan](OLDERDEEP-WELLMEET-COMPOSITION-PLAN.md) and '
        '[verification receipt](Verification/VoxelWorld/FC23-closeout/README.md).')

p=root/'Docs/OLDERDEEP-COMPOSITION.md';s=p.read_text().replace(
    '240 vertices. This is the final source contract, not a claim that the pending\n116-model combined rebuild or final rendered gallery has already passed.',
    '240 vertices. The final 116-model combined export, asset assertions and\nthree-seed native gallery now pass; rebuild preserves asset bytes and GUIDs.')
s=s.replace('final export and native\n  gallery acceptance remain parent-owned pending gates.',
    'export and native\n  gallery acceptance were pending at this historical handoff; FC17/FC18/FC21b\n  subsequently completed those gates.')
s=s.replace('The parent is correcting native membership guards and rerunning\n  the final gates;',
    'The native membership guards now pass FC18/FC20b and full FC22;')
s=s.replace('Shared routing, rendering, art, execution scenarios and commits remain owned\nby the parent task and the assigned art agent.',
    'Shared routing, rendering, generated art and the reusable preview command are\ninstalled with this phase; their exact deltas are listed in the close-out receipt.')
p.write_text(s)
p=root/'Docs/WELLMEET-COMPOSITION.md';s=p.read_text().replace(
    'started an aura in the current active graph. The parent is adding native owner\nmembership checks to the aura entry points. Final verification is pending;\nthis is an explicit close-out gate, not a completed result claimed here.',
    'started an aura in the current active graph. Native owner-membership checks\nnow guard all three entry points. FC18/FC20b and full FC22 pass the detached-owner\nrefusals and the real attached-owner aura countercontrols.')
s=s.replace('palette swatches / 240 vertices. The final rebuilt asset set is still awaiting\nits verification; source budgets alone do not establish runtime coverage.',
    'palette swatches / 240 vertices. FC17/FC18/FC20b verify actual assets and native\nowner coverage; FC21b verifies byte-identical rebuilding.')
s=s.replace('Pending: final complete owner/model coverage, the final 116-model rebuild and\ngallery, aura-guard verification, full-suite baseline comparison and metadata\nchecks.',
    'Complete: final owner/model coverage, the 116-model rebuild and gallery,\naura-guard verification, full-suite baseline comparison and metadata checks.')
p.write_text(s)
p=root/'Docs/WELLMEET-VOXEL-KIT.md';s=p.read_text().replace(
    'Main well, oven and watch lantern retain native repair-site Parts, colors and effects.',
    'This phase enables the existing native repair systems at Wellmeet; main well, oven and watch lantern use their real Parts, colors and effects.')
p.write_text(s)

p=root/'Docs/OLDERDEEP-WELLMEET-COMPOSITION-PLAN.md';s=p.read_text().replace(
    'interior placement checks exact StoneFloor and currently ignores reservations.',
    'at sweep time, interior placement checked exact StoneFloor and ignored reservations.')
s+='''
## Final verification, review, and installation

- FC20 initially exposed a test-edit compile error: a repeated declaration was
  changed outside the parameterized stack fixture. The unrelated declaration
  was restored; this was a harness correction, not a gameplay fix. FC20b then
  passed all 451 selected native/art/scope checks with zero C# errors.
- FC21 completed export but crashed in Unity Burst during shutdown. It is not
  recorded as a successful run. FC21b completed with exit0 and zero C# errors;
  all 470 generated asset and metadata files reproduce byte for byte.
'''
s+=f'- FC22 complete regression: {summary}\n'
s+=f'''- All twelve FC17 native captures have zero missing meshes and zero unmodeled
  visible owners. The final independent material review found no blocking
  defect. The reusable menu is Caves of Ooo → Composition → Render Olderdeep
  and Wellmeet previews; `Tools/founding_camp_gallery.py` builds its viewer.
- All 116 new models are installed in the actual game Resources directories.
  No task GUID collides among {g['metadataScanned']:,} scanned metadata files.
  Source/input hashes match the isolated project used for final verification.
- The integration manifest distinguishes initially clean shared files from
  files already containing other work. Clean deltas are committed directly;
  mixed-file deltas are installed and recorded in `implementation.patch`, whose
  reverse-check succeeds. Pre-existing unrelated work is excluded from staging.

| Review | Finding and resolution |
|---|---|
| 🟡 Circulation | Olderdeep's late shell sealed generic edge cuts; the redundant floor connectivity pass was removed. Four-way reachability, unusual stairs and lower-first access pass. |
| 🟡 Native ownership | Camp stairs and service frontages needed reservations; the scoped interior-selection flag and late arrival helper protect them without changing other villages. |
| 🟡 World isolation | Detached previews published a settlement registry and detached repair owners emitted auras into another zone. Detached manager construction and actual owner-membership guards now pass positive/negative controls. |
| 🟡 Presentation | Portable cave actors became static in camp; tent corners, plaque/niche facing, bright cave rock and tall ground marks were misleading. Native identity/topology and the final quiet geometry resolve these defects. |
| 🔵 Verified API corrections | Repairability at Wellmeet is deliberately newly enabled; colony/quest glyphs, actual repair recipe names, internal inventory APIs and diagnostic refusal behavior were checked against shipped code. |
| 🧪 Honest limit | Native headless generation, full-suite gameplay contracts, model coverage and static composition are verified. Live input/animation feel and sustained FPS are not measured. |
| ⚪ Intentional native exceptions | Rooted/other explicit indestructible owners and story-gated content retain existing semantics. Art adds no jar alarm, niche sleep, absolute guest protection, extra divine audience or save migration. |

Files changed: new Olderdeep/Wellmeet plans and builders; core/adversarial native
tests; two voxel libraries, two offline builders, two art fixtures; shared
recipes/catalog/presenter/scope and world routing; three repair Parts and the
tracking predicate; scoped village population and regression controls; the
detached preview factory and both native preview commands; 116 generated
models and metadata; gallery helper, these living docs and verification receipts.
Exact paths and before/after hashes are in the close-out integration manifest.
'''
p.write_text(s)

(close/'README.md').write_text(f'''# Olderdeep and Wellmeet — completed verification

Implemented four native chunks and 116 model variants. All {r['netAdditionalTests']}
additional tests pass. FC18: 652/652 focused checks. FC20b: 451/451 native/art/scope
checks. FC22: {summary} See [regression.json](regression.json).

[Open the twelve-view native gallery](../FC17-final-preview/index.html). These
are actual manager-generated zones at three seeds. All captures have zero
missing meshes and zero unmodeled visible owners. Static images do not establish
live input feel, animation quality or sustained FPS. New compositions apply to
freshly generated zones; existing saved/current graphs are preserved.

All 470 generated asset/metadata files are installed and reproduce byte for byte
on successful FC21b rebuild. FC21's earlier Burst shutdown crash is retained as
a failed execution receipt, not counted as successful validation. No task GUID
collides among {g['metadataScanned']:,} scanned metadata files.

`source-synchronization.json` verifies final source/input bytes against the
isolated validation project. `integration.json` separates initially clean
shared files from already-mixed files; `implementation.patch` records only this
phase's installed deltas for the latter, without committing unrelated work.
Raw Unity logs and XML remain local; compact receipts and final previews are
checked in. The user's original Unity session was not restarted.

Menu: Caves of Ooo → Composition → Render Olderdeep and Wellmeet previews.
Rebuild the viewer with `python3 Tools/founding_camp_gallery.py <preview-directory>`.
''')
print('Updated five living docs and the final close-out README from verified receipts.')

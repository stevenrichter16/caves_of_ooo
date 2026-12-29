from pathlib import Path
import json,sys,shutil
root=Path('/Users/steven/caves-of-ooo');name=sys.argv[1];close=root/'Docs/Verification/VoxelWorld'/name
r=json.loads((close/'regression.json').read_text());g=json.loads((close/'guid-audit.json').read_text())
summary=f"{r['finalPassed']:,} passes, {r['unchangedBaselineFailures']} unchanged baseline failures, zero C# errors and no new failures. All {r['netAdditionalTests']} additional tests pass."
def status(name,body):
 p=root/'Docs'/name;s=p.read_text();a=s.index('\n## ');p.write_text(s[:s.index('\n')]+'\n\n'+body+'\n'+s[a:])
status('DROWNED-LEDGER-MARROWSTYE-COMPOSITION-PLAN.md',f'''Status: complete and installed. Two native surface places,52 voxel model variants. WI13 passes all311 focused tests. WI14 full regression: {summary}

This completes the second pair of the four-area request, after Cinderhold and Sumphold (`d040c598`). Across the two commits:4 native areas,116 new voxel variants and593 additional passing checks. CoO-original composition and art. New layouts apply to fresh generation; current graphs, spawn, camera1.2× and full reveal remain intact.

[Six refined native camera previews](Verification/VoxelWorld/WI10-refined-preview/index.html) · [Final verification](Verification/VoxelWorld/{name}/README.md).''')
for name,count in [('DROWNED-LEDGER-COMPOSITION.md',105),('MARROWSTYE-COMPOSITION.md',48)]:
 status(name,f'Status: complete and installed. All {count} owned native tests pass within WI13’s311/311 focused run. WI14 full regression: '+summary+'\n\nCoO-original named-place composition. See [the aggregate plan](DROWNED-LEDGER-MARROWSTYE-COMPOSITION-PLAN.md) for source corrections, independent review, visual refinement and exact integration records.')
for name,count in [('DROWNED-LEDGER-VOXEL-KIT.md',28),('MARROWSTYE-VOXEL-KIT.md',24)]:
 status(name,f'Status: complete and installed, {count} combined-mesh voxel variants. WI13 passes all99 imported-art checks within the311-case focused run. WI15 reproduces all214 combined asset/metadata files byte for byte. All six WI10 native captures have zero missing meshes and zero unmodeled owners.\n\nCoO-original art with at most two swatches and240 vertices per model. [Complete contracts and verification](DROWNED-LEDGER-MARROWSTYE-COMPOSITION-PLAN.md).')
p=root/'Docs/DROWNED-LEDGER-MARROWSTYE-COMPOSITION-PLAN.md';s=p.read_text();s+=f'''
## Final verification and cold-eye review

- WI13:311/311 focused passes, zero C# errors. This includes105 Ledger native,
  48 intake native,99 imported-art and59 shared rendering/courier checks.
  The real sorter-to-clerk handoff works with the same parcel; dropping it at
  the window cannot complete delivery. The original three witnesses, two coffers
  and two ordinary cured-body owners remain distinct. Actual drag thresholds,
  speed penalties, blocked-move atomicity and release remain native behavior.
- WI14 full suite: {summary}
  Exact failure names AND messages match WB14, with no removed baseline cases.
- WI15 rebuild succeeds and all214 final asset/metadata files are byte-identical.
  Install52 models in build-visible Resources. No task GUID collision among
  {g['metadataScanned']:,} scanned metadata files. Final source hashes match the
  isolated validation project and the production freeze used by the full run.
- The first44 models retain176/182 original file bytes. Only four preserved
  mesh assets changed their intended clothing UV and two library arrays expanded.
  Every original prefab and metadata GUID is unchanged. The eight added models
  provide quiet local boards and the intake's established paths.
- Independent native cross-reviews check both implementations against real
  blueprint, conversation, drag, projection and population behavior. Independent
  art review checks both sites at64/1729, with subsequent native reviewers
  inspecting each area's third seed too. The final clerk delta preserves atomic
  preflight in both base and late batches. No unresolved material finding remains.

| Severity | Finding and resolution |
|---|---|
| 🟡 Cave placement | Generic center-only filtering ignored adjacent hazards and left native helpers unused. Both new sites call their realized-plan guards; the Ledger additionally validates/reserves its full3×3 arrival footprint against live blockers and pools. |
| 🟡 Content coverage | Native Bones in the disused wing had no scoped recipe. Reuse its already-registered Beating mesh without adding synthetic debris. |
| 🟡 Witness visibility | Floor-matching clothing and high peat heads obscured bodies. Adjust four model swatches and open three native foreground cells per outside witness; lower ordinary camp walls. |
| 🟡 Composition | Long yellow boards, undifferentiated intake interior and occupied disused wing undermined the places' roles. Local branches, staggered bays, real partitions/paths, clustered native vegetation and reserved quiet rooms fix the generation rules. |
| 🟡 Preflight symmetry | A wrong clerk glyph passed native validation but failed 3D routing. Canonical glyph validation now rejects early and late batches before mutation; restoration controls pass. |
| 🔵 Fixture premises | Native Solid-tag normalization and Stat.Max30 invalidated two synthetic assumptions. Correct fixtures; keep native physics and44/36 hauling penalties. The boards-prefix typo was also confined to a root assertion. |
| 🧪 Visual/performance bounds | Static native camera views and headless gameplay contracts are verified. One-cell faces/tools remain small; no live input feel, animation timing or sustained FPS claim. |
| ⚪ Scope cuts | No new reading/curing procedure, coffer storage, fees, PaleCurator shop, Catcher resolution, global biome replacement or save migration. Body and fixture policies remain native. |

## Installed files and reproducibility

Two logical plans and three builder stages per site; four core/adversarial native
fixtures; two voxel libraries/builders and imported-art fixtures; shared
scope/manager/catalog/renderer integration; native courier and rendering fixtures;
a reusable preview menu and gallery;52 models and copied metadata; living docs
and compact receipts. Exact owned paths, hashes and preserved mixed-file deltas
are in `{close.relative_to(root)}/integration.json` and `implementation.patch`.
The installed patch passes its reverse check. Initially clean shared files and
new owned files are committed directly; unrelated work remains unstaged.

Reusable preview: Caves of Ooo → Composition → Render Drowned Ledger and
Marrowstye previews. Gallery: `python3 Tools/witness_intake_gallery.py <run-dir>`.
The original Unity session was not restarted; validation used an isolated
project. Raw Unity logs/XML remain local and compact receipts are committed.
''';p.write_text(s)
(close/'README.md').write_text(f'''# Drowned Ledger and Marrowstye — completed verification

Two native chunks,52 voxel variants,311 additional passing tests. WI13 targeted:
311/311. WI14 full suite: {summary}

[Six native camera captures](../WI10-refined-preview/index.html): each has zero
missing meshes and zero unmodeled visible owners. Inspect seeds64,1729 and
729490642. Reusable menu: Caves of Ooo → Composition → Render Drowned Ledger
and Marrowstye previews. These are static captures, not a live performance test.

WI15 rebuild reproduces all214 final asset/metadata files byte for byte.
52 models are installed. No task GUID collisions among {g['metadataScanned']:,}
metadata files. `source-synchronization.json` confirms the tested sources;
`integration.json` and `implementation.patch` preserve this phase's changes in
already-mixed files without staging unrelated work. Raw logs/XML remain local.

Together with Cinderhold and Sumphold (`d040c598`), this completes four areas,
116 variants and593 added passing checks. [Earlier pair's previews](../WB10-refined-preview/index.html).
Fresh generation receives the new layouts. Existing graphs, spawn, camera and
reveal settings are preserved; the original Unity editor was not restarted.
''')
for src in ['witness-intake-refined-byte-audit.json','witness-intake-source-preservation.json']:
 shutil.copy2(Path('/Users/steven/.cache/caves-of-ooo-validation/witness-intake')/src,close/src)
print('Updated five living docs and verification README.')

from pathlib import Path
import json
root=Path('/Users/steven/caves-of-ooo');cache=Path('/Users/steven/.cache/caves-of-ooo-validation/threshold-camps')
r=json.loads((root/'Docs/Verification/VoxelWorld/TC22-closeout/regression.json').read_text())
message=f'''feat(voxel): compose First Tent and Last Counter

First Tent and Last Counter previously inherited generic village layouts and
unmapped rivers. Give each three seeded functional arrangements and restrained
voxel art while preserving native hospitality, supply, travel and destruction.

IMPLEMENTATION NOTES (verified before production)
  1. Exact current Village profiles and their own map govern scope. Both sites
     are Beating tier3; only First Tent has a road and neither has a river.
  2. Hosts grant hospitality through conversation; salt service exchanges mineral
     for reputation. Envoy stock, campfire rest and sign examination stay native.
  3. Forty shared-material models use four variants per family, at most two
     swatches and240 vertices, with single-cell bounds and no gameplay components.
  4. All280 additional checks pass, including dedicated adversarial fixtures and
     actual movement, destruction, trade, hospitality and rest countercontrols.

SCOPE DIVERGENCE FROM THE PLAN
  Expand three preview seeds to four per area to inspect all selected formations
  (Assets/Editor/Scenarios/ThresholdCampsCompositionPreviewBatch.cs:92;
  Docs/FIRST-TENT-LAST-COUNTER-COMPOSITION-PLAN.md:49).
  Existing mixed integration files remain installed but unstaged. This exact
  phase delta is preserved in Docs/Verification/VoxelWorld/TC22-closeout/
  implementation.patch; integration.json records before/after hashes. This
  scoped checkpoint preserves the user's unrelated work in the existing mixed
  workspace; its installed integration is recorded separately.

THRESHOLD CAMPS SELF-REVIEW
  Resolved: seeded FirstTent frontage endpoint collision; dominant path palette
  and repeated room-role layout; underdressed Counter yard; backward sign face.
  False premise: an interior-only flood excluded a valid boundary campfire.
  Whole-zone cardinal traversal plus actual native walking/rest and blocked
  standing controls verify it; no terrain fix was needed.
  Full TC18 caught eight obsolete legacy scope-control assertions. Keep their
  original cases/claims, flip actual POIs to ordinary villages or use an
  uncomposed depth for presentation, then pass all288 selected checks in TC19.
  Independent shared/native/art reviews complete. Eight native camera images
  have zero missing meshes or unmodeled owners. Rebuild preserves166 files byte
  for byte and GUID audit finds no task collisions. Fresh generation only;
  no live input, animation, sustained-FPS or Qud source-parity claim.

Files:
- NEW FirstTent/LastCounter plans and staged builders: native semantic layouts.
- NEW two voxel libraries/builders and166 resources/metas:40 coarse models.
- NEW eight native/art/rendering fixtures:280 cases, including120 dedicated
  native/rendering adversarial cases and imported-art corruption controls.
- MOD AreaCompositionScope and legacy scope-control fixtures: explicit profile
  authority and preserved negative controls.
- NEW ThresholdCamps preview menu/gallery: eight actual native camera captures.
- NEW five living docs and TC verification evidence: source/asset hashes,
  scoped integration patch and explicit baseline-failure comparison.

Tests: {r['baselineTotal']} -> {r['finalTotal']} (+{r['netAdditionalTests']}).
TC17:280/280 new; TC19:288/288 new+corrected controls.
TC20 full:{r['finalPassed']} passed,32 unchanged baseline failures,0 C# errors;
no new failures and exact baseline failure messages preserved.
TC21:40-model rebuild byte-identical. TC22:installed and GUID-audited.

Co-Authored-By: Codex <codex@openai.com>
'''
(cache/'commit-message.txt').write_text(message)
print(cache/'commit-message.txt')

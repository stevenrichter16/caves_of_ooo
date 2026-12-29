from pathlib import Path
import json
root=Path('/Users/steven/caves-of-ooo');cache=Path('/Users/steven/.cache/caves-of-ooo-validation/civic-quartet');out=root/'Docs/Verification/VoxelWorld/CQ19-closeout'
r=json.loads((out/'regression.json').read_text())
assert r['netAdditionalTests']==434 and r['newFailures']==[] and r['unchangedBaselineFailures']==32
message=f'''feat(voxel): compose Gantry, Tine, Quillhold and Tally

Four named towns previously inherited generic village layouts and unrelated
water strips. Give each three seeded functional arrangements, native service
frontages and restrained voxel models appropriate to its lore and inhabitants.

IMPLEMENTATION NOTES (verified before production)
  1. All four current authored surfaces are Spread tier1 villages, road-bound
     and without map rivers. Their own live map/profile governs composition.
  2. Ordinary copying retains the original and costs no ink/drams. Native trade,
     hospitality, lodging, rental, water contact and destruction stay authoritative.
     Quest-specific clerks and protected archive barriers are not transplanted.
  3. Nine ordinary blueprint definitions include a mortal equipped Gantry registrar
     and destructible public archive furniture. JSON is surgically appended.
  4. Ninety-two combined meshes use four variants per family, at most two colors
     and240 vertices, one-cell footprints and no gameplay components. Existing
     service kits and the shared material are reused.
  5. Stage plans/owners before mutation, protect actual dry cave neighborhoods and
     reserve service positions before decor; invalid/foreign anchors fall back.

SCOPE DIVERGENCE FROM THE PLAN
  Keep three representative previews per town but select nonzero seeds and assert
  the effective native seed; zero invokes the game's random sentinel
  (Assets/Editor/Scenarios/CivicQuartetCompositionPreviewBatch.cs:146).
  An older exact equipment table requires the new registrar's authored kit row,
  retaining all ownership/loot exclusions and adding one producer test
  (Assets/Tests/EditMode/Gameplay/Entities/GameAuditEntityEquipmentContentTests.cs:101).
  Already-mixed integration files remain installed and unstaged. Their exact phase
  delta is preserved in Docs/Verification/VoxelWorld/CQ19-closeout/implementation.patch
  with before/after hashes in integration.json. This scoped checkpoint preserves
  unrelated workspace changes; it does not claim a standalone clean checkout.

CIVIC QUARTET SELF-REVIEW
  🟡 Resolved after recorded RED: archive refectory read as dormitory; unprotected
  Scribe access; disconnected shelf scatter; missing Tine reeds; noisy wall/crate
  trim; narrow exchange/loading entrances; travelling Scribe/host model changes;
  seed-zero preview/formation mismatch. Regenerated and reviewed all12 final views.
  ⚪ Retain plain-village negative controls by explicitly selecting generic profiles
  at converted Gantry/Tine; retain strict equipment controls with the registrar row.
  🧪 Independent native/player-flow, exact-delta, art and final camera review complete.
  All92 imported mesh buffers/references audited; all380 resource files reproduce
  byte for byte;225 new metadata files match prior templates with no GUID collisions.
  Fresh generation only. No live input, animation, sustained-FPS or Qud-parity claim.

Files:
- NEW four composition plans/staged builders and four voxel libraries/generators.
- NEW92 models and380 resource/metadata files; reused native owner/service art.
- NEW native/adversarial/rendering/art/preview tests:433 cases,219 dedicated adversarial.
- MOD native scope/population and blueprint content: current graph authority,
  early service claims, destructible fixtures and ordinary registrar conversation.
- MOD preserved scope/equipment control tables: one additional actual-kit test.
- NEW native preview menu, twelve-view gallery, seven living docs and CQ evidence.
- RECORDED exact mixed-file map/recipe/presentation integration patch.

Tests: {r['baselineTotal']} -> {r['finalTotal']} (+434).
CQ13:433/433 feature tests. CQ17:75/75 equipment checks.
CQ18 full:{r['finalPassed']} passed,32 unchanged baseline failures,0 C# errors;
no new failures and identical baseline failure messages.
CQ15:92-model rebuild byte-identical. CQ19:installation/GUID/source audit complete.

Co-Authored-By: Codex <codex@openai.com>
'''
(cache/'commit-message.txt').write_text(message)
print(cache/'commit-message.txt')

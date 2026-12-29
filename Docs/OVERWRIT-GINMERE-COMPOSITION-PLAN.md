# Overwrit and Ginmere — native voxel composition

Status: native systems and 80 voxel models installed in validation; second composition/refinement gate in progress.
Branch: `codex/voxel-town-generator`. Starting HEAD: `94e74e41`.

## Intent and scope

Develop two distinct, repeatable area composition systems using the game's native cells and entities. The Overwrit expresses absence; Ginmere expresses a descent through an inhabited vertical landscape. Authored rules select coherent masses, routes and activity spaces. Presentation follows those owners as they move, are harvested, dry out or are destroyed.

Overwrit covers the 22 ordinary surface addresses in its authored biome, explicitly excluding Unsaying (`Overworld.2.11.0`), all runtime places and underground zones. Its deliberately limited grammar is **Blank** and **Rim**. The interior is smooth, stoneless and mostly empty, with sparse new growth of uniform height. Rim scenery faces the blank from the inhabited side. Seed variation changes restrained ecological patches and the arrangement of rim furniture, not the region's identity. No procedural bleeds, invented prior-world ruins, inhabitants, loot farms or restored settlements. Threshold bleeds, underreading and the authored Unsaying remain separate W7 work.

Ginmere covers exactly `Overworld.2.7.0`, `.1` and `.2`: **Overgrown Lip**, **Expedition Terraces**, **Drowned Basin**. Shape rules organize the rim and native ground, readable ledges and supplies, then a joined water basin with dry banks and room for nest defenders. Other sinkholes and depth 3+ retain their existing pipelines. Actual registered stairs and their return journey remain authoritative.

## Verified corrections and constraints

| Topic | Verified source / implication |
|---|---|
| Overwrit identity | `Lore/Design/THE-OVERWRIT.md` and `Docs/FELLING-WORLD-DESIGN.md` §3.5 require near-blank ground, no stones or ruins, uniform-height growth and never-procedural bleeds. Blank/Rim are the physical surface grammar; adding five busy formations would contradict canon. |
| Placeholder ecology | `OverworldZoneManager.CreateOverwritPipeline` currently borrows DesertBuilder plus Ruins tables/stamps. Cacti, ruin loot and workshops are placeholder content, not Overwrit canon. Correct ordinary cells without making legacy utility-grimoire/schematic circulation unreachable. Unsaying is named in map comments but is not currently a POI; exclude it explicitly and audit its retained native source route. |
| Ground variants | Floor/Sand/Grass carry GlyphVariants. Any new uniform ground must derive from Terrain with verified native parameters; do not silently inherit the noise. |
| Recension | `PalimpsestEcho` is a human field scribe, not a ghost. Do not present it as an undertext inhabitant. |
| Ginmere geography | `SinkholeSites` and `SinkholeArchetypes` already map Ginmere to DrownedSima. No new enum or invented mouth is needed. |
| Vertical routing | Native mouth and connection registry own travel. Visual/source review corrected the initial void premise: `FormationReachability.ClearFor` removes only solid owners and retains ground. Removing grass alone creates a still-walkable invisible void, not falling. Ginmere uses an honest bare-stone mouth landing inside its green annulus; no new abyss/fall mechanic. Existing `PrepareZoneForAccess` already generates missing sinkhole parents before lower-first access. |
| Nest defense | `PricklebrowNestPart.CollectDefenderCells` requires 16 unreserved open LOS cells at radius 2–5. A blanket bank reservation would disable it. Verify actual activation, turn enrollment and a blocked-space countercheck. Species key is `PrickleBrowGecko`. |
| Water | MirePool has liquid, water coating, thermal/destruction and gas consequences. Native owner removal must remove its water model. SprayPool is only descriptive scenery and is not a substitute. |
| Anchors | RopeAnchor is examinable scenery; no climb action ships. Art and docs must not imply a new climbing system. |
| Existing state | Camera, 1.2x view, full reveal, spawn and saves remain as configured. Only fresh generation is changed. No migration work requested. |

## Delivery sequence and gates

1. Capture mixed-file baselines and run the untouched full suite in an independent APFS project copy while the user's editor stays open.
2. Add meaningful RED specifications before implementation: eligibility/countercontrols, seed determinism, semantic geometry and reachability, native content contracts and rendering boundaries.
3. Implement pure logical plans and guarded native builders. Any new blueprints use surgical string splices, validated JSON and exact shipped Part fields. Add observability on cold generation paths.
4. Author reproducible native voxel kits: coarse silhouettes, at most two palette colors per model, four variants per repeated family, one cell ownership, no colliders/scripts in art prefabs. Generate assets offline; no runtime per-cube objects or noise textures.
5. Integrate exact region recipes, catalog/library lookup and current-owner reconciliation. Verify every visible native owner across all eligible addresses and several seeds, plus dropped loot and defenders. Unknown assets must fail clearly, not disappear silently.
6. Run focused integration tests, then independent cold-eye review. Fix the rules rather than hand-arranging any preview.
7. Add a separate adversarial gate covering malformed scope, border/seed extremes, dependency failure atomicity, runtime POIs, final-pipeline route obstructions, duplicate/moving/destructible owners, nest activation, travel reciprocity and cross-area isolation. Preserve native save roundtrip only where new persistent state is added; no migration framework.
8. Render actual manager-generated native previews at the existing gameplay angle, inspect composition/readability/repetition, iterate, and capture native data receipts. Headless captures do not establish live input feel or runtime performance.
9. Final full regression compared by exact failure identity/message to the fresh baseline, metadata/GUID audit, living-doc close-out and commits containing only this feature's changes.

## Performance plan

Plans and field evaluation run once during fresh generation. Cached exact scope sets and family IDs make renderer rejection cheap. Reuse native dirty-cell/neighbor reconciliation and static mesh batches; actors and carried/dropped items remain transient. Combined mesh assets share the existing palette material. Capture generation times and renderer counts with previews; no live FPS claim without a gameplay profile (`Docs/PERF-FOUNDATION.md`).

## Readiness and deferred work

- Native API/lore sweep and source circulation audit: complete; Drying Breeze added to the existing renewing Sill Arcanist stock after an actual RED.
- Baseline: AR01 reproduced 12,262 total / 12,230 passed / 32 pre-existing failures / zero C# errors in `/tmp/coo-two-areas-validation`; original Unity remains open.
- Logical plans, native realization, art and rendering integration: implemented. AR11 native gate has only six expected new composition refinement failures; AR13 art/render gate passes 137/138, with the remaining neutral ground-color RED authorizing its final source-swatch change.
- Independent cold-eye, adversarial and preview refinement: in progress. Final full regression and original-project art copy: pending.
- Deferred: Overwrit W7 authored bleeds/underreading/Unsaying; descent climb-cost and other recorded debt; live play feel/profile; Vein Pressure concept in `Docs/VEIN-PRESSURE-DESIGN.md`.

## Implementation log (newest at bottom)

- 2026-09-15: Selected Overwrit and Ginmere after surveying all completed composition areas. Captured working-tree status and six mixed integration files before edits. Read-only independent reviews identified the placeholder Overwrit circulation risk and the Ginmere nest reservation trap. Baseline launched in an isolated project with its own Library.

- 2026-09-15 AR00/AR01: first isolated run exposed six missing ArtSource/Docs fixtures in the validation copy. After cloning those inputs, AR01 reproduced exactly 12,262 total / 12,230 pass / 32 pre-existing failures / zero CS. No production changes were included in that baseline.
- 2026-09-15 AR02/AR03: actual missing-type RED captured for the Overwrit plan, Ginmere plan and both voxel libraries. Production proceeded afterward. Circulation audit found ArcanistStock already carries five of six utility books and all three schematics; the remaining Drying Breeze entry is held for an actual stock-test RED before its surgical data fix. Ordinary Blank omits random cave entrances; the Rim retains that native entry route.
- 2026-09-15 AR04/AR05: native preflight and source-circulation tests exposed malformed Ginmere parts, absent renewing Drying Breeze stock, entrances outside the physical Overwrit rim, and missing sprite fallbacks. Fixed detached-instance contract validation, the one stock entry, rim placement filtering and thirteen real fallback sprites.
- 2026-09-15 AR06: direct-lower-first Ginmere travel already passed through the existing parent-first guard; no redundant manager fix. Five actor/item tests exposed body variants rerolling with movement; new-area portable bodies now retain owner-based variants.
- 2026-09-15 AR08/AR09: first native previews and art tests exposed thin detached terraces, programmed frog rows, inconsistent growth-tip height, first-action water coating absent until renewal, and several native cave owners without recipes. Native water is seeded only after staged placement commits. Art uses four variants per family, two swatches maximum and combined one-cell meshes.
- 2026-09-15 AR10/AR11: 27 actual Overwrit malformed-content failures drove exact staged-owner validation. Two runtime-POI failures drove zone-local map authority, reattached on cached/new/restored graphs without saved fields or regeneration. Six observed Ginmere geometry/mouth failures authorize the second composition pass.
- 2026-09-15 AR12/AR13: expanded from 64 to 80 models with frost vents, ice sheets, stalagmites and bone caches. Added exact native Snapjaw-role aliases. All-address native-owner coverage and scope/movement/destruction rendering checks pass; sole remaining art RED is the visibly sandy Overwrit ground, authorizing a neutral gray-green source swatch.

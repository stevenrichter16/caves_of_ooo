from pathlib import Path
p=Path('/Users/steven/caves-of-ooo/Docs/VOXEL-CIVIC-QUARTET.md')
p.write_text('''# Civic Quartet — Gantry, Tine, Quillhold and Tally

Status: verification sweep complete; RED tests being authored. This is a four-area extension of the native, seeded voxel composition system. CoO-original; no Qud parity claim.

## Scope and readiness

| Site | Exact surface | Authored profile | Native scope |
|---|---|---|---|
| Gantry | Overworld.7.8.0 | CrossroadsExchange | Crossroads exchange, mundane records, caravan rest |
| Tine | Overworld.13.7.0 | LakesideVillage | Lake edge, piers, working yards, scribe retreat |
| Quillhold | Overworld.14.9.0 | PrimaryArchive | Public copying rooms, dry archive aisles, refectory |
| Tally | Overworld.10.14.0 | CentralExchange | Exchange courts, storage/loading, shops and rental frontages |

All four are currently authored Spread, tier 1, Village places with roads and no river. Each gets three materially distinct semantic formations, current native entity owners, restrained four-variant voxel art and runtime integration. Keep current spawn, camera, reveal mode, native services, population, repair sites, containers, stock and protected arrival paths.

🟢 Existing graph, destructible owners, conversations, trade, copying, lodging and rental systems are reusable. 🟡 Maintained archive fixtures need new ordinary blueprints instead of quest-barrier reuse. ⚪ Deep gods/audiences, fishing simulation, hireable caravans, debt-clearing and Reader channeling remain outside this surface composition wave. These are not presented as shipped mechanics.

## Verification sweep and corrections

| Premise inspected | Verified correction | Source |
|---|---|---|
| All clerks/scribes are portable | FilerClerk delivers Marrowstye courier quest; RecensionScribe describes the Drowned Ledger expedition. Do not relocate them. | FriendlyNPCs.json; Objects.json |
| Marble/shelf assets are ordinary props | LibraryMemoryMarbleWall and SealedArchiveShelf are indestructible quest barriers; Bookshelf is toppled. Author ordinary destructible public archive owners. | Objects.json |
| All trade stock comes from TradeStockBuilder | That builder filters Villagers; Quillhold/Tally residents are retagged. Keep their explicit TraderPart stock and native rental setup. | VillagePopulationBuilder; TradeStockBuilder; TraderRestockSystem |
| Scribe copying consumes ink/payment | Actual CopyGrimoire retains original and does not charge either. Preserve actual behavior rather than inventing costs in dialogue. | ConversationActions.CopyGrimoire |
| Named places inherit the map river | Current generic village pipeline adds bottom water even with no map river. The four compositions omit this unrelated strip; Tine authors a local lake. | OverworldZoneManager.CreateVillagePipeline |
| Older lore tiers are current map tiers | Actual authored rows say tier 1 for all four. Preserve table authority. | WorldMapAuthoring |
| New conversation files need explicit registration | ConversationLoader loads all TextAssets under Content/Conversations. | ConversationLoader.LoadAll |

Read sources: Lore/History/02_Geography.md; Lore/History/08_MaterialCulture.md; Lore/Factions/02_Recension.md; Lore/Factions/04_SaccharineConcord.md; FirstTent/LastCounter composition implementations; AreaCompositionScope; OverworldZoneManager; SpawnRing3DRecipes; VoxelWorldPresentation; native content cited above. Detailed per-site verification belongs in each site document.

## Milestones and gates

1. Write plan and counterchecked native/art/integration tests. Capture actual RED in isolated Unity before production. Starting baseline is TC20-full-verified: 14,074 total, 14,042 passed, 32 recorded pre-existing failures, zero C# errors. CQ00-baseline proves all 2,033 source inputs identical; this reuses a verified run, not a claim of a new run.
2. Implement independent native plans/builders and new physical content. Base priority 1000; profile 3860; current-arrival reservations 3870. Whole-stage validation before mutation; never reconstruct an existing graph.
3. Wire exact authored profiles with current own-map authority, population/drama reservations and cave footprint filter. No global-map authority for restored zones.
4. Build and import offline voxel kits; wire all current native owner aliases. Four variants, at most two colors per model, one cell footprint, sparse chunky silhouettes. No colliders, gameplay components or synthetic replacement terrain.
5. Render at least three formations per site from the gameplay camera; inspect composition/readability/repetition. Fix rules, regenerate, inspect again. Store preview gallery and audit receipts.
6. Native flow/counterchecks, dedicated adversarial fixtures, independent cold-eye and player-flow review. Fix notable findings before completion. Run focused and full suite against frozen source, compare all baseline failures by exact name/message. Audit metas and deterministic rebuilds.
7. Update living docs and scoped commit. Preserve all pre-existing dirty paths; retain exact shared-file implementation delta in evidence because those mixed files cannot be broadly staged.

## Performance and observability

Plans allocate only during fresh generation. Rendering reuses immutable combined meshes, existing content fingerprints and per-cell dirty notifications. No new Update/LateUpdate, actor-position model rebuild, collider or per-cell asset import. Scope misses return cheaply. Builders emit worldgen planned/placed/rejected/arrival diagnostics with zone and reason; tests cover rejected as well as successful paths. Use native owner destruction and lifetime hooks rather than shadow geometry state.

## Honesty bounds

Headless tests can verify native ownership, reachability, actual service actions, current graph scope, removal, deterministic geometry and rendered captures. They cannot establish interactive feel or sustained live frame pacing. Original Unity session remains untouched; all validation and renders use the isolated project.

## In-phase review

Pending implementation. Severity triage and resolved findings will be recorded here and in site docs before commit.

## Implementation log (newest last)

- 2026-09-16: Surveyed remaining named places, selected four complementary surface districts. Saved original status, exact shared-file snapshots and 2,033-source baseline equivalence under civic-quartet cache. No production edits before RED.

## Files changed

Pending implementation; exact phase manifest and shared-file patch will be attached in closeout evidence.
''')

from pathlib import Path
import re,uuid
r=Path('/Users/steven/caves-of-ooo')
p=r/'Assets/Editor/Scenarios/CivicQuartetCompositionPreviewBatch.cs';s=(r/'Assets/Editor/Scenarios/ThresholdCampsCompositionPreviewBatch.cs').read_text().replace('ThresholdCamps','CivicQuartet').replace('THRESHOLD_CAMPS','CIVIC_QUARTET').replace('First Tent and Last Counter','Gantry, Tine, Quillhold and Tally')
s=s.replace('new[]{"Overworld.5.17.0","Overworld.18.18.0"}','new[]{"Overworld.7.8.0","Overworld.13.7.0","Overworld.14.9.0","Overworld.10.14.0"}')
s=s.replace('public static void BuildKits(){FirstTentVoxelKitBuilder.Run();LastCounterVoxelKitBuilder.Run();}','public static void BuildKits(){GantryVoxelKitBuilder.Run();TineVoxelKitBuilder.Run();QuillholdVoxelKitBuilder.Run();TallyVoxelKitBuilder.Run();}')
s=s.replace('foreach(int seed in new[]{64,1729,729490642,1})','foreach(int seed in Seeds(id))')
s=s.replace('                    bool ledger=FirstTentCompositionPlan.IsSupportedZone(id);\n                    string form=ledger?"FirstTent":"LastCounter";','                    string form=id==GantryCompositionPlan.ZoneID?"Gantry":id==TineCompositionPlan.ZoneID?"Tine":id==QuillholdCompositionPlan.ZoneID?"Quillhold":"Tally";')
s=s.replace('formation=ledger?FirstTentCompositionPlan.Create(id,seed).FormationName:LastCounterCompositionPlan.Create(id,seed).FormationName','formation=Formation(id,seed)')
s=s.replace('            var factory=new EntityFactory();','            LootTableRegistry.Initialize(File.ReadAllText("Assets/Resources/Content/Data/Loot/LootTables.json"));\n            var factory=new EntityFactory();')
needle='        private static void AddArrivingPlayer'
s=s.replace(needle,r'''        private static string Formation(string id,int seed)
        {return id==GantryCompositionPlan.ZoneID?GantryCompositionPlan.Create(id,seed).FormationName:id==TineCompositionPlan.ZoneID?TineCompositionPlan.Create(id,seed).FormationName:id==QuillholdCompositionPlan.ZoneID?QuillholdCompositionPlan.Create(id,seed).FormationName:TallyCompositionPlan.Create(id,seed).FormationName;}
        private static IEnumerable<int> Seeds(string id)
        {
            var names=new HashSet<string>();
            foreach(int seed in new[]{64,1729,729490642}.Concat(Enumerable.Range(0,64)))
                if(names.Add(Formation(id,seed))){yield return seed;if(names.Count==3)yield break;}
            throw new InvalidOperationException("Three distinct semantic formations required: "+id);
        }
        private static void AddArrivingPlayer''')
p.write_text(s);p.with_suffix('.cs.meta').write_text(re.sub(r'guid: [0-9a-f]+','guid: '+uuid.uuid4().hex,(r/'Assets/Editor/Scenarios/ThresholdCampsCompositionPreviewBatch.cs.meta').read_text()))
(r/'Docs/GANTRY-COMPOSITION.md').write_text('''# Gantry composition

Status: implemented, awaiting focused/full verification and camera review. CoO-original.

Gantry is the tier-one Spread road crossing at `Overworld.7.8.0`, authored profile `CrossroadsExchange`. Three formations—CrossingExchange, CaravanForecourt and RegistryCrossing—reassign exchange, record office, rest and household spaces around useful crossings. Dimensions follow activity. The native central well remains at (40,12). Caravan shelter is native Cloth; permanent partitions are ordinary destructible Wood. Ground, rooms and live owners are generated before art.

## Verified lore and scope

Geography describes low-strength Concord exchange, Pale Curation records and Tent-Right caravan rest (Lore/History/02_Geography.md:58). Timber and practical furnishings follow MaterialCulture. This is a mundane records office: FilerClerk belongs to Marrowstye and could wrongly complete its courier quest. A separate ordinary registrar carries no quest actions, trade or reputation grant. The native host still offers actual UnderTheCloth by conversation, never by proximity. Copying remains the ordinary Scribe service, not the registrar desk.

New physical owners: GantryTimberWall, GantryRegistryDesk, GantryExchangeCounter (Container8) and GantryWayboard; all destructible and Wood. The registrar is an ordinary mortal Creature with existing self-preservation and loadout. No new fishing, caravan hire, debt or audience mechanics. No old-save migration.

## Implementation

Base1000 stages every required blueprint before publishing. Profile3860 places four native owners after the cave roll, one time per realized graph. Arrival3870 reserves actual stairs and neighbors. The cave filter verifies the current complete3×3 dry exterior footprint, not just original plan cells. New graph/profile guards are finite, exact and owned by the map that created or restored the graph.

`TryGetServiceCell` supplies native Merchant/Quartermaster in ExchangeFloor, Scribe in RegistryOffice and Innkeeper in CaravanRest. Village population claims valid positions before decor/other residents, revalidates before publishing and falls back on current ordinary placement if invalid. This retains native stock/repair/rental/service wiring and avoids duplicate NPCs.

## Verification and review

Actual phase RED: CQ01-red, compile failure for missing Gantry/Quillhold builder types before implementation; no stale XML interpreted. Tests include finite-address counterchecks, three role arrangements, all-cell connectivity, late population, missing/malformed owner atomicity, live cave footprints, graph reuse and service anchor fallback. Focused/full results pending.

⚪ Native pre-existing beds/chairs/poles retain their existing mechanics; their absence of Destructible is not silently changed by presentation. New authored furniture is destructible. 🧪 Render captures verify composition, not interactive feel.

## Art and performance

Seven families, four variants each; continuous muted ground/path, broad timber walls, two low working surfaces, pale registrar and coarse wayboard. At most two colors/model, <=240vertices, one cell footprint, one mesh, no collider/light/MonoBehaviour. Variant identity for the registrar ignores position. Generation allocations happen only on fresh build; render only maps current owner references and borrows immutable resources.

## Implementation log

- 2026-09-16: Lore/API sweep, RED then base/profile/arrival and actual new content authored; shared integration and review in progress.
''')
(r/'Docs/GANTRY-VOXEL-KIT.md').write_text('''# Gantry voxel kit

Status: procedural source authored; build and rendered inspection pending.

`GantryVoxelKitBuilder.Run` reproducibly emits28combined meshes/prefabs and a validating resource library. Families: ground, path, wall, desk, counter, registrar, wayboard. Four geometry variants share <=2palette swatches. At most10boxes/240vertices. Ground visible top stays level; only buried thickness varies so tiles do not sparkle. Low broad walls preserve overhead interiors. Native entities own solidity/destruction/interaction; no geometry restores missing owners.

Scope is the civic exact-address recipe, with the registrar retaining stable identity while travelling. Existing cloth/host/native furniture/service art is borrowed. New files and resources are phase-owned, shared palette bytes are unchanged. Tests pin reference integrity, corrupt-library fail-closed behavior, bounds, colors and model variants. Visual review/results pending. CoO-original, no Qud parity claim.
''')

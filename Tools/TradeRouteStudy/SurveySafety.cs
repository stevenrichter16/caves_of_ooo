using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using Newtonsoft.Json;
using NUnit.Framework;
using Stopwatch = System.Diagnostics.Stopwatch;
using Pos = (int x, int y);

namespace CavesOfOoo.Tests;

// This generator is a disposable child process. CreateDetached alone does not
// isolate factory IDs, body IDs, clocks, static RNGs or generation callbacks.
// No Entity, Cell, Zone or other live graph crosses the process boundary.
public partial class RouteStudyTests
{
    static Pos[] SurveySpine(Line line) =>
        new[] { Point(line.A.Place) }.Concat(line.Via).Append(Point(line.B.Place)).ToArray();

    // Same bounded search region as Map.Walk(detour: true), across all services.
    static IEnumerable<Pos> SurveyCandidates(WorldMap world)
    {
        foreach (var service in Network)
        {
            var line = Lines[service.Index];
            var spine = SurveySpine(line);
            yield return spine[0];
            yield return spine[^1];
            foreach (var tile in spine)
            {
                if (world.GetPOI(tile.x, tile.y) == null) yield return tile;
                foreach (var d in Dirs)
                {
                    Pos n = (tile.x + d.x, tile.y + d.y);
                    if (world.GetPOI(n.x,n.y) == null) yield return n;
                }
            }
        }
        // Include the native upper-layout regression coordinate. The private
        // runner's patched zone hash can put the actual arch somewhere else.
        yield return (8,7);
    }

    record SurveyMask(string zone, bool upper, int landings, int visibleThreats, string geometry);

    static bool MayClaimResident(WorldMap world, Pos p) =>
        !TravelPlanner.CanSurveyTerrain(world,WorldMap.ToZoneID(p.x,p.y));

    static SurveyMask MeasureZone(Zone z, Entity profile)
    {
        // No party, counter, restock or entry. Probe an unloaded, never spawned
        // porter, using the same clearance and hostile-sight rules as the study.
        var enemies = z.GetEntitiesWithTag("Creature").Where(e => LocalGatheringClaims.Alive(e)
            && FactionManager.IsHostile(e, profile)).Select(e => z.GetEntityCell(e)).ToArray();
        int sight = Math.Min(8, profile.GetPart<BrainPart>().SightRadius);
        int landingCount = 0, exposed = 0;
        using var bytes = new MemoryStream();
        using var b = new BinaryWriter(bytes);
        void Describe(Cell c)
        {
            b.Write(c.IsFoundation);
            b.Write(c.BlocksMovement());
            b.Write(c.BlocksActorSight());
            b.Write(TerrainNavigationWeight.ForStepOn(z, c.X, c.Y, profile, c.Level));
            // Exact four directed edges, including stairs, at every coordinate.
            foreach (var d in Dirs)
            {
                var next = z.StepDestination(c,c.X+d.x,c.Y+d.y);
                b.Write(next == null ? -1 : (int)next.Level);
            }
            if (c.Level != WalkLevel.Ground) return;
            bool clear = LocalPorterPart.ClearStep(profile, z, c);
            b.Write(clear);
            bool landing = clear && (c.X==0 || c.Y==0 || c.X==W-1 || c.Y==H-1)
                && !c.HasObjectWithTag("ExcludeZoneArrival");
            if (landing) landingCount++;
            b.Write(landing);
            bool danger = false;
            foreach (var e in enemies)
                if (Math.Max(Math.Abs(e.X-c.X),Math.Abs(e.Y-c.Y)) <= sight
                    && AIHelpers.HasLineOfSight(z,c.X,c.Y,e.X,e.Y))
                {
                    danger = true;
                    break;
                }
            if (danger) exposed++;
            b.Write(danger);
        }
        for (int y=0; y<H; y++)
        for (int x=0; x<W; x++)
        {
            Describe(z.GetCell(x,y));
            var upper = z.GetCell(x,y,WalkLevel.Upper);
            b.Write(upper != null);
            if (upper != null) Describe(upper);
        }
        b.Flush();
        return new(z.ZoneID, z.UpperLayout != null, landingCount, exposed,
            Convert.ToHexString(SHA256.HashData(bytes.GetBuffer().AsSpan(0,(int)bytes.Length))));
    }

    [Test]
    public void SurveyTerrain()
    {
        string mode = Environment.GetEnvironmentVariable("SURVEY_MODE");
        Check(mode is "forward" or "reverse" or "canonical", "missing terrain mode");
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        using var file = new StreamWriter("terrain.jsonl") { AutoFlush = true };
        foreach (var seed in Seeds)
        {
            scope.Seed(seed);
            TraderPart.Rng = null;
            var clock = new TurnManager();
            SettlementRuntime.ActiveZone = null;
            var previous = SettlementManager.Current;
            var t = Stopwatch.StartNew();
            long start = GC.GetAllocatedBytesForCurrentThread();
            var game = mode == "canonical"
                ? new OverworldZoneManager(scope.Factory,seed)
                : OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            game.SetTurnProvider(() => clock.TickCount);
            var profile = scope.Factory.CreateEntity("GleanersPorter");
            var candidates = SurveyCandidates(game.WorldMap).Distinct().ToArray();
            var excluded = candidates.Where(p=>MayClaimResident(game.WorldMap,p)).ToHashSet();
            foreach (var service in Network)
                Check(!SurveySpine(Lines[service.Index]).Any(excluded.Contains), "essential corridor needs canonical terrain");
            var requiresOwner = candidates.Where(excluded.Contains).Select(p=>WorldMap.ToZoneID(p.x,p.y)).ToArray();
            var requests = candidates.Where(p=>!excluded.Contains(p)).ToArray();
            if (mode == "reverse") Array.Reverse(requests);
            var masks = requests.Select(p =>
            {
                string id=WorldMap.ToZoneID(p.x,p.y);
                var zone=game.GetZone(id);
                // A failed generation attempt leaves this candidate impassable.
                // Preserve its identity to detect changed availability on replay.
                return zone==null ? new SurveyMask(id,false,0,0,null) : MeasureZone(zone,profile);
            }).ToArray();
            var millis = t.Elapsed.TotalMilliseconds;
            var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
            Check(profile.SpatialZone == null, "profile was bound");
            if (mode != "canonical") Check(previous == SettlementManager.Current, "registry published");
            Check(masks.Any(m => m.zone == WorldMap.ToZoneID(Point("Quillhold").x,Point("Quillhold").y)), "untouched town absent");
            Check(game.CachedZoneCount >= masks.Count(m=>m.geometry!=null), "generated candidate not cached");
            if (seed == 65) Check(masks.Any(m=>m.upper), "upper sentinel absent");
            var cached = game.CachedZoneCount;
            int version = game.CachedZones.Values.Any(z => z.UpperLayout != null) ? 9 : 8;
            foreach (string id in game.CachedZones.Keys.ToArray()) game.UnloadZone(id);
            var retained = game.CachedZoneCount;
            var raised = game.CachedZones.Values.Count(z => z.UpperLayout != null);
            file.WriteLine(JsonConvert.SerializeObject(new {seed,mode,masks,requiresOwner,millis,allocated,cached,retained,raised,version}));
        }
    }

    static string LiveState(Map m, DensityLootTestScope scope)
    {
        int nextEntity = (int)scope.Factory.GetType().GetField("_nextEntityID",BindingFlags.Instance|BindingFlags.NonPublic)
            .GetValue(scope.Factory);
        int nextBody = (int)typeof(BodyPart).GetField("_nextID",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        return JsonConvert.SerializeObject(new
        {
            nextEntity, nextBody, messages = MessageLog.NextSerialValue,
            active = m.Game.ActiveZone?.ZoneID, tick = TurnManager.Active.TickCount,
            zones = m.Game.CachedZones.Values.Select(z => new
                { z.ZoneID, upper=z.UpperLayout!=null, entities=z.GetReadOnlyEntities().Count }),
            visited = m.Game.WorldMap.Visited.Cast<bool>().ToArray()
        });
    }

    [Test]
    public void SurveySentinel()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        var m = new Map(scope,65);
        m.Game.SetActiveZone(m.Shop(Lines[1].A).SpatialZone);
        var oldZone = m.Game.ActiveZone;
        var oldRegistry = SettlementManager.Current;
        var oldActive = SettlementRuntime.ActiveZone;
        var oldRng = TraderPart.Rng;
        var before = LiveState(m,scope);
        Check(m.Game.CachedZoneCount == 1 && oldZone.ZoneID == WorldMap.StartingZoneID, "expected only Sill");
        if (Environment.GetEnvironmentVariable("SURVEY_MODE") == "consume")
        {
            File.WriteAllText("waiting","ready");
            var t = Stopwatch.StartNew();
            while (!File.Exists("input.json"))
            {
                Check(t.Elapsed.TotalSeconds<300, "isolated generation timeout");
                System.Threading.Thread.Sleep(50);
            }
            var masks = JsonConvert.DeserializeObject<SurveyMask[]>(File.ReadAllText("input.json"));
            Check(masks.Any(m => m.upper), "upper sentinel missing");
            var destination=Point("Quillhold");
            Check(masks.Any(m => m.zone==WorldMap.ToZoneID(destination.x,destination.y)), "untouched town missing");
        }
        Check(oldZone==m.Game.ActiveZone && oldRegistry==SettlementManager.Current
            && oldActive==SettlementRuntime.ActiveZone && oldRng==TraderPart.Rng, "live reference changed");
        Check(before == LiveState(m,scope), "live footprint changed");
        // First canonical visit to a third shop occurs after the read.
        var shop = m.Shop(Lines[0].B);
        var state = shop.GetPart<MerchantStockPart>();
        var cell = shop.SpatialZone.GetEntityCell(shop);
        var stock = shop.GetPart<InventoryPart>().Objects.Select(i => new
        {
            i.ID, i.BlueprintName, units=BarterDeal.Units(i), special=MerchantStockService.IsSpecial(shop,i),
            ink=i.GetPart<InkVialPart>()?.InkAmount, doc=i.GetPart<ReadableDocumentPart>()?.DocumentId,
            skill=i.GetPart<GrimoirePart>()?.SkillClassName, broken=i.HasEffect<BrokenEffect>(), hp=i.GetStat("Hitpoints")?.Value
        });
        File.WriteAllText("sentinel.json",JsonConvert.SerializeObject(new
        {
            before,after=LiveState(m,scope),shop.ID,shop.BlueprintName,cell.X,cell.Y,cell.Level,
            state.ProfileId,state.Generation,state.SelectionRaw,state.BonusApplied,purse=TradeSystem.GetDrams(shop),stock
        }));
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SoddenCausewayTests
    {
        const string Long = "Overworld.17.1.0", Islands = "Overworld.18.2.0";

        [TestCase(Long)]
        [TestCase(Islands)]
        public void OverlappingBoardsDistinguishMireBesideBelowAndTheDeckWithoutRevealingFog(string id)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory, 65, true);
            var zone = world.GetZone(id);
            var player = scope.Factory.CreateEntity("Player");
            var beside = zone.Cells.Cast<Cell>().First(c => c.Objects.Any(o => o.BlueprintName == "MirePool")
                && !zone.UpperLayout.TrySupport(c.X, c.Y, out _)
                && zone.UpperLayout.TrySupport(c.X, c.Y + 1, out var support) && support == UpperSupport.Span);
            int x = beside.X, y = beside.Y + 1;
            var ground = zone.GetCell(x, y);
            var deck = zone.GetCell(x, y, WalkLevel.Upper);
            foreach (var cell in new[] { beside, ground, deck }) cell.IsVisible = cell.Explored = true;
            LookSnapshot See(Cell cell) => LookQueryService.BuildSnapshot(player, zone, cell.X, cell.Y, true, cell.Level);
            Assert.True(LookQueryService.BehindCauseway(zone, beside));
            Assert.That(See(beside).Header, Does.Contain("Mire by bridge"));
            Assert.False(See(beside).DetailLines.Contains("Tab  Look above"));
            Assert.False(LookQueryService.BehindCauseway(zone, ground));
            Assert.That(See(ground).Header, Does.Contain("Mire under bridge"));
            CollectionAssert.Contains(See(ground).DetailLines, "Tab  Look above");
            Assert.False(LookQueryService.BehindCauseway(zone, deck));
            Assert.That(See(deck).Header, Does.Contain("Causeway").And.Not.Contain("Mire"));
            CollectionAssert.Contains(See(deck).DetailLines, "Tab  Look below");
            deck.IsVisible = false;
            Assert.False(LookQueryService.BehindCauseway(zone, beside));
            Assert.That(See(beside).Header, Does.Not.Contain("bridge"));
            deck.IsVisible = true;
            beside.Explored = false;
            Assert.False(LookQueryService.BehindCauseway(zone, beside));
            Assert.That(See(beside).Header, Does.Contain("Out of sight"));
        }

        [TestCase(Long, 1)]
        [TestCase(Islands, 2)]
        public void FreshCrossingsSpanLiveMireBetweenAccessibleDryLandings(string id, int crossings)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory, 65, true);
            var zone = world.GetZone(id);
            Assert.NotNull(zone.UpperLayout, "The old flat strip has no playable deck.");
            var cargo = zone.GetReadOnlyEntities().Single(e => e.BlueprintName=="Sack" && zone.LevelOf(e)==WalkLevel.Upper);
            Assert.Greater(cargo.GetPart<ContainerPart>().Contents.Count,0);
            Assert.False(zone.GetEntityCell(cargo).BlocksMovement());
            int stairs = 0, spans = 0;
            for (int y = 0; y < Zone.Height; y++)
            for (int x = 0; x < Zone.Width; x++)
            {
                if (!zone.UpperLayout.TrySupport(x, y, out var kind)) continue;
                var ground = zone.GetCell(x, y);
                if (kind == UpperSupport.Span)
                {
                    spans++;
                    Assert.True(ground.Objects.Any(e => e.BlueprintName == "MirePool"));
                    Assert.True(zone.TileState.HasCoating(x, y, "bog-mire"));
                }
                else
                {
                    Assert.True(zone.UpperLayout.TryStair(x, y, out var foot));
                    var landing = zone.GetCell(foot.x, foot.y);
                    Assert.False(landing.BlocksMovement());
                    Assert.False(zone.TileState.HasCoating(foot.x, foot.y, "bog-mire"));
                    stairs++;
                }
            }
            Assert.AreEqual(2 * crossings, stairs);
            Assert.Greater(spans, 12 * crossings);
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void EveryPlacedBayHasADryReturnAfterPopulation(int seed)
        {
            using var scope = new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int installed=0,eligible=0,caves=0,spans=0;
            foreach (string id in SoddenDryRoutes.Ordinary(world,Formation.Causeway))
            {
                var zone=world.GetZone(id);
                var plan=SoddenCompositionPlan.Create(id,seed);
                if (id is "Overworld.17.9.0" or "Overworld.19.7.0")
                {
                    Assert.Null(zone.UpperLayout,id);
                    continue;
                }
                eligible++;
                var seen = new HashSet<Cell>();
                var queue = new Queue<Cell>();
                void Add(Cell cell)
                {
                    if (cell==null || cell.BlocksMovement()) return;
                    if (cell.Level==WalkLevel.Ground && (cell.Objects.Any(e=>e.HasPart<LiquidPoolPart>())
                        || zone.TileState.Get(cell.X,cell.Y) is { IsEmpty:false })) return;
                    if (seen.Add(cell)) queue.Enqueue(cell);
                }
                Add(zone.GetCell(0,plan.WestY));
                while(queue.Count>0)
                {
                    var c=queue.Dequeue();
                    foreach(var d in SoddenDryRoutes.Directions)
                    {
                        var next=zone.StepDestination(c,c.X+d.dx,c.Y+d.dy);
                        if(next==null)continue;
                        Assert.AreSame(c,zone.StepDestination(next,c.X,c.Y));
                        Add(next);
                    }
                }
                foreach(var entry in new[] {(79,plan.EastY),(plan.NorthX,0),(plan.SouthX,24),(40,12)})
                    Assert.True(seen.Contains(zone.GetCell(entry.Item1,entry.Item2)),id);
                foreach (var stair in zone.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                {
                    caves++;
                    Assert.True(seen.Contains(zone.GetEntityCell(stair)),id+" inaccessible cave");
                }
                if (zone.UpperLayout==null) { TestContext.WriteLine("Skipped "+id); continue; }
                installed++;
                int steps=0;
                for(int y=0;y<Zone.Height;y++)
                for(int x=0;x<Zone.Width;x++)
                {
                    var upper=zone.GetCell(x,y,WalkLevel.Upper);
                    if(upper==null)continue;
                    Assert.True(seen.Contains(upper),id+" "+x+","+y);
                    if(zone.UpperLayout.TryStair(x,y,out var foot))
                    {
                        Assert.True(seen.Contains(zone.GetCell(foot.x,foot.y)));
                        steps++;
                    }
                    else
                    {
                        Assert.True(zone.TileState.HasCoating(x,y,"bog-mire"));
                        spans++;
                    }
                }
                Assert.AreEqual(Math.Abs(plan.WestY-plan.EastY)>=5 ? 2 : 4,steps);
            }
            TestContext.WriteLine($"World {seed}: {installed}/{eligible}, {caves} caves, {spans} wet cells");
            Assert.Greater(installed,0);
        }
    }

    public sealed class SoddenTrestleMovementTests : FiftyWorldFixture
    {
        [Test] public void TheSameMireSoaksAWaderButNotAPersonOnTheCrossing()
        {
            var world=OverworldZoneManager.CreateDetached(Factory,65,true);
            const string id="Overworld.17.1.0";
            Assert.True(Zone.RemoveEntity(Actor));
            Zone=world.GetZone(id);
            world.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone=Zone;
            Assert.True(Zone.HasCauseway);
            var ends=Zone.Cells.Cast<Cell>().Where(c=>Zone.UpperLayout.TryStair(c.X,c.Y,out _) &&
                Zone.GetCell(c.X,c.Y,WalkLevel.Upper)==null).OrderBy(c=>c.X).ToArray();
            Assert.AreEqual(2,ends.Length);
            int a=ends[0].X, b=ends[1].X, y=ends[0].Y, mid=(a+b)/2;
            var plank=Zone.GetCell(a-1,y).Objects.Single(e=>e.BlueprintName=="Duckboard");
            Assert.True(DestructionSystem.IsBreakable(plank));
            DestructionSystem.Damage(plank,10000,Actor,Zone);
            Assert.False(Zone.GetCell(a-1,y).BlocksMovement());
            Assert.False(Zone.TileState.HasCoating(a-1,y,"bog-mire"));
            Assert.True(Zone.AddEntity(Actor,a-1,y));

            void Walk(int from,int to)
            {
                int dir=Math.Sign(to-from);
                for(int x=from;x!=to;x+=dir)
                {
                    Assert.True(MovementSystem.TryMove(Actor,Zone,dir,0),"from "+x);
                    Assert.False(Actor.HasEffect<LiquidCoveredEffect>(),"wet "+(x+dir));
                }
            }
            Walk(a-1,mid);
            Assert.AreEqual(WalkLevel.Upper,Zone.LevelOf(Actor));
            var other=Factory.CreateEntity("SariSnake");
            Assert.True(Zone.AddEntity(other,mid,y,WalkLevel.Ground));
            Assert.AreSame(Zone.GetCell(mid,y), Zone.GetEntityCell(other));
            Assert.AreNotSame(Zone.GetEntityCell(Actor),Zone.GetEntityCell(other));
            Assert.True(Zone.RemoveEntity(other));

            using var stream = new System.IO.MemoryStream();
            GameSessionState.Capture("causeway","test",world,null,Actor).Save(new SaveWriter(stream));
            stream.Position=0;
            var loaded=GameSessionState.Load(new SaveReader(stream,Factory));
            Zone=loaded.ZoneManager.ActiveZone;
            SettlementRuntime.ActiveZone=Zone;
            Actor=loaded.Player;
            Assert.AreSame(Zone,loaded.ZoneManager.GetZone(id));
            Assert.True(Zone.HasCauseway);
            Assert.AreEqual(WalkLevel.Upper,Zone.LevelOf(Actor));
            Assert.False(Zone.AddEntity(Factory.CreateEntity("Hedge"),a,y));
            Assert.False(Zone.AddEntity(Factory.CreateEntity("Hedge"),mid+1,y,WalkLevel.Upper));
            Assert.False(Zone.AddEntity(Factory.CreateEntity("Hedge"),b+1,y));
            Walk(mid,b+1);
            Walk(b+1,a-1);
            Assert.AreEqual(WalkLevel.Ground,Zone.LevelOf(Actor));
            Assert.True(Zone.MoveEntity(Actor,mid,y+1));
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,-1));
            Assert.AreEqual("bog-mire",Actor.GetEffect<LiquidCoveredEffect>()?.LiquidId);
            Assert.AreEqual(WalkLevel.Ground,Zone.LevelOf(Actor));
        }
    }
}

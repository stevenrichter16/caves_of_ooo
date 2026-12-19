using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class PorticoTests
    {
        const string Court="Overworld.19.12.0", Room="Overworld.13.14.0";

        [TestCase(Court)]
        [TestCase(Room)]
        public void BothStreetsHaveAReachableUpperRefuge(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            Assert.NotNull(z.UpperLayout);
            Assert.True(z.HasPortico);
            var feet=Feet(z);
            Assert.AreEqual(2,feet.Length);
            Assert.AreEqual(id==Room,feet[0].Y==feet[1].Y);
            Assert.AreEqual(id==Room ? 6 : 3,Tops(z).Count(c=>c.IsInterior));
        }

        static IEnumerable<Cell> Tops(Zone z)
            => z.Cells.Cast<Cell>().Select(c=>z.GetCell(c.X,c.Y,WalkLevel.Upper)).Where(c=>c!=null);

        static Cell[] Feet(Zone z)
            => z.Cells.Cast<Cell>().Where(c=>!c.IsFoundation && z.UpperLayout.TryStair(c.X,c.Y,out _)).ToArray();

        static void Prove(Zone z,BeatingCompositionPlan site)
        {
            var id=z.ZoneID;
            var low=SaltShelfTests.Reach(z,z.GetCell(40,12),true);
            foreach(var p in new[]{(0,site.WestY),(79,site.EastY),(site.NorthX,0),(site.SouthX,24),(site.FocalX,site.FocalY)})
                Assert.True(low.Contains(z.GetCell(p.Item1,p.Item2)),id);
            foreach(var cave in z.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                Assert.True(low.Contains(z.GetEntityCell(cave)),id);
            var all=SaltShelfTests.Reach(z,z.GetCell(40,12),false);
            var tops=Tops(z).ToArray();
            Assert.True(tops.Length==21 || tops.Length==30,id);
            Assert.AreEqual(tops.Length,SaltShelfTests.Reach(z,tops[0],true).Count,id);
            Assert.AreEqual(tops.Length==21 ? 3 : 6,tops.Count(t=>t.IsInterior),id);
            foreach(var c in tops)
            {
                Assert.True(all.Contains(c),id);
                Assert.False(site.IsApproach(c.X,c.Y) || site.IsRoad(c.X,c.Y),id);
                Assert.AreEqual("Sand",site.GroundAt(c.X,c.Y),id);
                for(int i=0;i<site.RuinCount;i++) Assert.False(site.GetRuin(i).Contains(c.X,c.Y),id);
                var g=z.GetCell(c.X,c.Y);
                Assert.True(g.IsFoundation && g.BlocksMovement(),id);
                Assert.AreEqual("Sand",g.Objects.Single().BlueprintName,id);
                Assert.AreEqual(c.IsInterior,ShadePart.CoversFromAbove(z,c),id);
            }
            var feet=Feet(z);
            Assert.AreEqual(2,feet.Length,id);
            foreach(var c in feet)
            {
                z.UpperLayout.TryStair(c.X,c.Y,out var top);
                Assert.True(low.Contains(c),id);
                Assert.True(low.Contains(z.GetCell(2*c.X-top.x,2*c.Y-top.y)),id);
                Assert.True(all.Contains(z.GetCell(2*top.x-c.X,2*top.y-c.Y,WalkLevel.Upper)),id);
            }
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void PopulatedStreetsRemainOpenAfterTheRationIsTaken(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int eligible=0,installed=0,caves=0,arcades=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if(!BeatingCompositionPlan.IsWildernessZone(id) || world.WorldMap.GetPOI(x,y)!=null ||
                   FormationSelector.For(BiomeType.Beating,id)!=Formation.RuinField) continue;
                var z=world.GetZone(id);
                ++eligible;
                if(!z.HasPortico) { Assert.Null(z.UpperLayout,id);continue; }
                ++installed;
                var site=BeatingCompositionPlan.Create(id,seed);
                var food=Tops(z).Single(c=>c.Objects.Any(e=>e.BlueprintName=="DriedMeat"));
                Assert.True(food.IsInterior,id);
                if(Tops(z).Count(t=>t.IsInterior)==6) arcades++;
                caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                Prove(z,site);
                Assert.True(z.RemoveEntity(food.Objects.Single()));
                Assert.AreSame(z,world.GetZone(id));
                Assert.IsEmpty(food.Objects);
                Prove(z,site);
            }
            TestContext.WriteLine($"Portico {seed} raised {installed}/{eligible}, twin {arcades}, caves {caves}");
            Assert.Positive(installed);
        }

        [TestCase(Court)]
        [TestCase(Room)]
        public void OccupiedEntryHasAnotherWayOutAndPlayerCanReturn(string id)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            var feet=Feet(z);
            foreach(var foot in feet)
            {
                z.UpperLayout.TryStair(foot.X,foot.Y,out var top);
                int dx=top.x-foot.X,dy=top.y-foot.Y;
                var player=scope.Factory.CreateEntity("Player");
                var wall=scope.Factory.CreateEntity("SandstoneWall");
                Assert.False(z.AddEntity(wall,foot.X,foot.Y));
                Assert.False(z.AddEntity(wall,foot.X-dx,foot.Y-dy));
                Assert.False(z.AddEntity(wall,top.x,top.y,WalkLevel.Upper));
                Assert.True(z.AddEntity(player,foot.X,foot.Y));
                Assert.True(MovementSystem.TryMove(player,z,dx,dy));
                var landing=z.GetEntityCell(player);
                Assert.AreEqual(WalkLevel.Upper,landing.Level);
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,foot.X,foot.Y));
                Assert.False(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.True(SaltShelfTests.Reach(z,landing,false).Contains(feet.Single(f=>f!=foot)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.AreSame(foot,z.GetEntityCell(player));
                Assert.True(z.RemoveEntity(player));
            }
        }

        [TestCase(Court)]
        [TestCase(Room)]
        public void SavedVaultStillStopsGlareAndDivesWhileTheCourtRemainsExposed(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            world.SetActiveZone(z);
            var bay=Tops(z).Single(t=>t.Objects.Count>0);
            Assert.True(z.RemoveEntity(bay.Objects.Single()));
            var actor=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(actor,bay.X,bay.Y,bay.Level));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("vault","test",world,null,actor).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(id);
            Assert.True(back.HasPortico);
            Assert.False(back.HasSaltShelf || back.HasGrainBank || back.HasPeatRim || back.HasCopseWalk || back.HasCauseway);
            actor=state.Player;
            var spot=back.GetEntityCell(actor);
            Assert.AreEqual((bay.X,bay.Y,bay.Level),(spot.X,spot.Y,spot.Level));
            Assert.True(spot.IsInterior && ShadePart.CoversFromAbove(back,spot));
            Assert.False(Tops(back).Any(t=>t.Objects.Any(e=>e.BlueprintName=="DriedMeat")));
            var foot=Feet(back).First();
            Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
            BeatingGlareSystem.ResetForTests();
            try
            {
                void WaitInSun()
                {
                    for(int n=0;n<BeatingGlareSystem.ExposureTurnsPerStack;n++)
                        BeatingGlareSystem.OnPlayerTurnEnd(actor,back,WorldClock.BandLengthTicks+50+n);
                }
                WaitInSun();
                Assert.False(actor.HasEffect<ParchedEffect>());
                Assert.True(MovementSystem.TryMove(actor,back,0,1));
                var open=back.GetEntityCell(actor);
                Assert.AreEqual(WalkLevel.Upper,open.Level);
                Assert.False(open.IsInterior || ShadePart.CoversFromAbove(back,open));
                WaitInSun();
                Assert.True(actor.HasEffect<ParchedEffect>());
            }
            finally { BeatingGlareSystem.ResetForTests(); }
            Assert.True(back.RemoveEntity(actor));
            Prove(back,BeatingCompositionPlan.Create(id,65));
        }

        [TestCase("Overworld.5.17.0")]
        [TestCase("Overworld.18.18.0")]
        [TestCase("Overworld.15.13.0")]
        [TestCase("Overworld.0.14.0")]
        public void NamedSitesAndOtherFormationsKeepTheirOwnRules(string id)
        {
            using var scope=new DensityLootTestScope();
            var zone=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            Assert.NotNull(zone);
            Assert.False(zone.HasPortico);
        }
    }
}

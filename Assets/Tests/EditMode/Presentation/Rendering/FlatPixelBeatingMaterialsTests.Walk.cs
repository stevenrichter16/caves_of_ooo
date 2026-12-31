using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase("Sand")]
        [TestCase("SaltCrust")]
        [TestCase("SandstoneFloor")]
        [TestCase("RoadStone")]
        [TestCase("SandstoneWall")]
        [TestCase("StoneWall")]
        public void TrackedDesertBedAgreesWithIndependentCatalog(string name)
        {
            var owner = Add(name);
            var cell = zone.GetCell(X,Y);
            var art = new FlatPixelGreyboxCatalog.PaintArt(world, zone);
            Assert.NotNull(art.BeatingMaterials);
            FlatPixelGreyboxCell Compare(string stage, bool open = false)
            {
                var reference=world.TryResolvePresentation(zone,X,Y,out var expected);
                Assert.AreEqual(reference,world.TryResolvePaint(zone,X,Y,art,out var painted,out var openBed),stage);
                Assert.AreEqual(open,openBed,stage);
                Assert.AreEqual(expected,painted,stage);
                return painted;
            }

            var plain=Compare("single",IsFloor(name));
            Assert.AreSame(owner,plain.Owner);
            if (name=="Sand")
            {
                owner.IntProperties[BeatingPassageBuilder.Surface]=(int)BeatingSurface.Track;
                Assert.AreEqual(plain,Compare("packed substrate",true));
                owner.IntProperties.Remove(BeatingPassageBuilder.Surface);
                var crust=Add("SaltCrust");
                Compare("crust over sand");
                Assert.True(zone.RemoveEntity(crust));
            }
            var thing=Add("Starapple");
            Compare("dropped");
            thing.GetPart<RenderPart>().Visible=false;
            Compare("hidden");
            Assert.True(zone.RemoveEntity(thing));
            zone.TileState.AddHeat(X,Y,25);
            Compare("heat");
            zone.TileState.Clear(X,Y);
            zone.TileState.WriteCoating(X,Y,"brine",ZoneTileState.Permanent);
            Compare("brine");
            cell.IsVisible=false;
            Assert.True(Compare("memory").Remembered);
            zone.TileState.Clear(X,Y);
            Compare("dried out of sight");
            cell.Explored=false;
            Compare("unknown");
            cell.Explored=cell.IsVisible=true;
            Assert.AreEqual(plain,Compare("disclosed again",IsFloor(name)));
            owner.AddPart(new WalkingFootingPart { ExtraStepEnergy=10 });
            Compare("special footing");
        }

        [TestCase("Overworld.19.12.0")]
        [TestCase("Overworld.19.13.0")]
        [TestCase("Overworld.19.14.0")]
        [TestCase("Overworld.18.14.0")]
        [TestCase("Overworld.17.14.0")]
        [TestCase("Overworld.16.14.0")]
        public void OpenBedsMatchTheIndependentReaderAcrossTheFinishedZone(string address)
        {
            var site = manager.GetZone(address);
            Reveal(site);
            var art = new FlatPixelGreyboxCatalog.PaintArt(world, site);
            int compared = 0;
            foreach (Cell cell in site.Cells)
            {
                bool resolved = world.TryResolvePaint(site,cell.X,cell.Y,art,out var actual,out bool bed);
                if (!bed) continue;
                Assert.True(resolved);
                Assert.True(world.TryResolvePresentation(site,cell.X,cell.Y,out var reference));
                Assert.AreEqual(reference,actual,$"{address} ({cell.X},{cell.Y})");
                ++compared;
            }
            Assert.Greater(compared,0,address);
            Attach(address);
            Assert.False(world.TryResolvePaint(site,X,Y,art,out _,out bool stale));
            Assert.False(stale);
        }

        [Test] public void DesertShowerFollowsAChangedFloorEvenWithoutANewOwner()
        {
            var grid = new UnityEngine.GameObject("Shower test");
            try
            {
                using var rain = new RegionalRain(grid.transform);
                int wet = RegionalWeather.NextRainWindow(manager.WorldSeed, BiomeType.Beating, 0)
                    * RegionalWeather.WindowTicks;
                var sample = typeof(RegionalRain).GetMethod("SurfaceAt", S);
                var cells = new [] {"Sand", "SaltCrust", "SandstoneFloor", "RoadStone"};
                for (int i = 0; i < cells.Length; ++i) Add(cells[i], X+i, Y);
                void Check()
                {
                    rain.Present(zone,wet,0,true);
                    var surfaces = (System.Array)Read(rain,"surfaces");
                    for (int i = 0; i < cells.Length; ++i)
                    {
                        var at = zone.GetCell(X+i,Y);
                        var expected = sample.Invoke(null,new object[] {zone,at});
                        Assert.AreEqual(expected,surfaces.GetValue(Y*Zone.Width+X+i),cells[i]);
                    }
                }
                Check();
                for (int i = 0; i < cells.Length; ++i) zone.TileState.WriteCoating(X+i,Y,"water",2);
                Check();
                for (int i = 0; i < cells.Length; ++i) zone.TileState.Clear(X+i,Y);
                zone.GetCell(X,Y).IsVisible=false;
                zone.GetCell(X+1,Y).IsInterior=true;
                Add("BrinePool",X+2,Y);
                Add("Player",X+3,Y);
                Check();
            }
            finally { UnityEngine.Object.DestroyImmediate(grid); }
        }
    }
}

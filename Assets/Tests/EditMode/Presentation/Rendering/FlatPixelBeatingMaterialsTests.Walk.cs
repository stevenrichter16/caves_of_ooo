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
            FlatPixelGreyboxCell Compare(string stage)
            {
                var reference=world.TryResolvePresentation(zone,X,Y,out var expected);
                Assert.AreEqual(reference,world.TryResolvePaint(zone,X,Y,art,out var painted),stage);
                Assert.AreEqual(expected,painted,stage);
                return painted;
            }

            var plain=Compare("single");
            Assert.AreSame(owner,plain.Owner);
            if (name=="Sand")
            {
                owner.IntProperties[BeatingPassageBuilder.Surface]=(int)BeatingSurface.Track;
                Assert.AreEqual(plain,Compare("packed substrate"));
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
            Assert.AreEqual(plain,Compare("disclosed again"));
            owner.AddPart(new WalkingFootingPart { ExtraStepEnergy=10 });
            Compare("special footing");
        }
    }
}

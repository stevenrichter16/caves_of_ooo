using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed class CookingFireArtTests : FiftyWorldFixture
    {
        [TestCase("FieldCampfire")]
        [TestCase("CampHearth")]
        [TestCase("SpreadCookingCoals")]
        public void FlamesFollowCookingHeatAndFuelAndDisappearWithTheSource(string blueprint)
        {
            var fire=Place(blueprint);
            var fuel=fire.GetPart<FuelPart>();
            var heat=fire.GetPart<ThermalPart>();
            fire.GetPart<PhysicsPart>().Takeable=false;
            using var art=new FlatPixelSharedCampPropsCatalog();
            Tile Body()
            {
                Assert.True(art.TryResolve(fire,out var tile));
                Assert.NotNull(tile.sprite);
                Assert.AreEqual(24,tile.sprite.rect.height);
                return tile;
            }
            fuel.FuelMass=0;
            heat.Temperature=25;
            var empty=Body();
            fuel.FuelMass=10;
            var ready=Body();Assert.AreNotSame(empty,ready);
            heat.Temperature=CookingService.MinimumFiniteCookingTemperature;
            var lit=Body();Assert.AreNotSame(ready,lit);Assert.AreSame(lit,Body());
            var data=new TileAnimationData();
            Assert.True(lit.GetTileAnimationData(default,null,ref data));
            Assert.GreaterOrEqual(data.animatedSprites.Length,4);
            var e=GameEvent.New("Render");
            try
            {
                e.SetParameter("ColorString","&w");
                e.SetParameter("AnimatedBody",1);
                fire.FireEvent(e);
                Assert.AreEqual("&w",e.GetStringParameter("ColorString"));
            }
            finally { e.Release(); }
            heat.Temperature-=1;Assert.AreSame(ready,Body());
            heat.Temperature=500;fuel.FuelMass=0;Assert.AreSame(empty,Body());
            fire.GetPart<RenderPart>().Visible=false;Assert.False(art.TryResolve(fire,out _));
            fire.GetPart<RenderPart>().Visible=true;
            Assert.True(Zone.RemoveEntity(fire));Assert.False(art.TryResolve(fire,out _));
            art.Dispose();Assert.True(!lit);
        }
    }
}

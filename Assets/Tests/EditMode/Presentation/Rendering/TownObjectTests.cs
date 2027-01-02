using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    // Objects selected by the real village scatter. Include non-default seeds:
    // the third rack, the flooded paving and the embers are absent at 65.
    public sealed class TownObjectTests
    {
        DensityLootTestScope content;
        FlatPixelGreyboxCatalog world;
        Zone zone;
        [SetUp] public void SetUp()
        {
            content=new DensityLootTestScope();
            world=new FlatPixelGreyboxCatalog();
        }

        [TearDown] public void Dispose() { world?.Dispose(); content?.Dispose(); }

        Entity Select(int seed,string address,int x,int y,string blueprint)
        {
            var map=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            zone=map.GetZone("Overworld."+address);
            map.SetActiveZone(zone);
            foreach(var c in zone.Cells)c.IsVisible=c.Explored=true;
            var owner=zone.GetCell(x,y).GetTopVisibleObject();
            Assert.AreEqual(blueprint,owner?.BlueprintName,address+" "+x+","+y);
            return owner;
        }

        static void Forced(Paint p,int x,int y)
        {
            var fore=p.At(x,y);
            var ground=p.GroundAt(x,y);
            p.Renderer.MarkDirty("force town replay");
            p.Step();
            Assert.AreSame(ground,p.GroundAt(x,y));
            Assert.AreSame(fore,p.At(x,y));
        }

        [TestCase(65,"10.10.0",71,3,"StairsDown","Sill")]
        [TestCase(65,"10.10.0",21,5,"DetectiveNotebook","Sill")]
        [TestCase(65,"10.10.0",27,14,"Villager","Sill")]
        [TestCase(65,"10.10.0",79,24,"OldStump","Sill")]
        [TestCase(234,"10.10.0",10,9,"CampfireGroundMarker","Sill")]
        [TestCase(234,"5.9.0",38,17,"AlchemyShelf","Posy")]
        [TestCase(234,"14.9.0",18,21,"AlchemyShelf","Quillhold")]
        [TestCase(234,"15.6.0",43,21,"AlchemyShelf","Sumphold")]
        [TestCase(3,"13.7.0",63,19,"AlchemyShelf","Tine")]
        [TestCase(65,"8.16.0",76,3,"LanternGroundMarker","Wellmeet")]
        public void ActualFurnishingsKeepOneOwner(int seed,string address,int x,int y,string kind,string town)
        {
            var e=Select(seed,address,x,y,kind);
            using var p=new Paint(world,zone); p.Step();
            var face=p.At(x,y);
            if(kind=="Villager")Assert.AreEqual(PeatWorksFigures.TellChild,PeatWorksFigures.LocalBody(zone,e));
            Assert.AreEqual(kind=="Villager"?"Peat Works relief":town=="Wellmeet"?"Wellmeet · woven walls":"Town · "+town,
                face?.sprite?.texture?.name,face?.name);
            Assert.AreEqual(UnityEngine.FilterMode.Point,face.sprite.texture.filterMode);
            Forced(p,x,y);
            var render=e.GetPart<RenderPart>();
            var prior=render.RenderString;
            render.RenderString="?";
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(face,p.At(x,y),"foreign form");
            render.RenderString=prior;
            p.Dirty(x,y);p.Step();
            Assert.AreSame(face,p.At(x,y));
            Assert.True(zone.RemoveEntity(e));
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(face,p.At(x,y),"removed owner");
            Forced(p,x,y);
        }

        [TestCase(234,"10.10.0",33,20)]
        [TestCase(234,"5.9.0",25,23)]
        public void WetFilmUsesRenderedBedAndForgetsHiddenSources(int seed,string at,int x,int y)
        {
            var owner=Select(seed,at,x,y,"WaterPuddle");
            using var p=new Paint(world,zone);p.Step();
            int tick=RegionalWeather.NextRainWindow(seed,BiomeType.Spread,0)*RegionalWeather.WindowTicks;
            var root=new UnityEngine.GameObject("Private surface test");
            try
            {
                using var rain=new RegionalRain(root.transform,p.Environment);
                rain.Present(zone,tick,0,true);
                var sprite=root.transform.Find("Wet ground").GetComponent<UnityEngine.SpriteRenderer>();
                UnityEngine.Color Cell()=>sprite.sprite.texture.GetPixel(x,24-y);
                Assert.AreEqual(1,Cell().r);
                zone.GetCell(x,y).IsVisible=false;
                p.Dirty(x,y);p.Step();
                rain.Present(zone,tick,1,true);
                Assert.AreEqual(0,Cell().a);
                zone.GetCell(x,y).IsVisible=true;
                p.Dirty(x,y);p.Step();
                rain.Present(zone,tick,2,true);
                Assert.AreEqual(1,Cell().r);
                Assert.True(zone.RemoveEntity(owner));
                p.Dirty(x,y);p.Step();
                rain.Present(zone,tick,3,true);
                Assert.AreEqual(0,Cell().r);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test] public void TheRiverCatchesLightUnderTheRoofButNeverAdmitsRain()
        {
            const int x=33,y=20;
            Select(234,"10.10.0",x,y,"WaterPuddle");
            var cell=zone.GetCell(x,y);
            Assert.True(cell.IsInterior);
            using var p=new Paint(world,zone);p.Step();
            var sky=p.Renderer.transform.Find("Passing sky").GetComponent<UnityEngine.SpriteRenderer>();
            var map=(UnityEngine.Texture2D)sky.sharedMaterial.GetTexture("_GroveDepth");
            Assert.AreEqual(0,sky.sharedMaterial.GetVector("_GroveRoom").w);
            bool Shines()=>map.GetPixel(x,24-y).b>.99f;
            Assert.True(Shines());
            Assert.AreEqual(0,sky.sprite.texture.GetPixel(x,24-y).a);
            cell.IsVisible=false;p.Dirty(x,y);p.Step();
            Assert.False(Shines());
            Forced(p,x,y);
            Assert.False(Shines());
            cell.IsVisible=true;p.Dirty(x,y);p.Step();
            Assert.True(Shines());
        }

        [TestCase(234,"5.9.0",25,23)]
        [TestCase(65,"10.10.0",68,22)]
        public void SubmergedStonesFollowOneDisclosedHearth(int seed,string at,int x,int y)
        {
            Select(seed,at,x,y,"WaterPuddle");
            var c=zone.GetCell(x,y);
            var hearth=c.Objects.Single(e=>e.BlueprintName=="Campfire");
            var heat=hearth.GetPart<ThermalPart>();
            using var p=new Paint(world,zone);p.Step();
            Tile Detail()=>p.Decoration.GetTile<Tile>(Paint.Position(x,y));
            var water=p.GroundAt(x,y);
            heat.Temperature=heat.FlameTemperature+1;
            p.Dirty(x,y);p.Step();
            var fire=Detail();
            Assert.True(BeatingRelief.LiveCampfire(hearth));
            Assert.NotNull(fire);
            Assert.AreSame(water,p.GroundAt(x,y));
            heat.Temperature=heat.FlameTemperature-1;
            p.Dirty(x,y);p.Step();
            var bare=Detail();
            Assert.NotNull(bare);
            Assert.AreNotSame(fire,bare);
            Assert.AreSame(water,p.GroundAt(x,y));
            Forced(p,x,y);
            Assert.AreSame(bare,Detail());
            Assert.True(zone.RemoveEntity(hearth));
            p.Dirty(x,y);p.Step();
            Assert.AreSame(water,p.GroundAt(x,y));
            Assert.IsNull(Detail());
        }

        [Test] public void WaterCanReachTheOldStumpWithoutHidingOtherTriggers()
        {
            const int x=49,y=20;
            var pool=Select(3,"10.10.0",x,y,"WaterPuddle");
            var c=zone.GetCell(x,y);
            var post=c.Objects.Single(o=>o.BlueprintName=="OldStump");
            var marker=post.GetPart<CavesOfOoo.Storylets.QuestMarkerTriggerPart>();
            Assert.True(PeatWorksRelief.RiverStump(zone,post));
            Assert.True(FlatPixelSillRiverCatalog.VisibleRiver(zone,x,y));
            using var p=new Paint(world,zone);p.Step();
            Tile Detail()=>p.Decoration.GetTile<Tile>(Paint.Position(x,y));
            Tile root=Detail();
            Assert.AreEqual("Town · Sill",root?.sprite?.texture?.name);
            Assert.AreSame(pool,c.GetTopVisibleObject());
            Assert.IsNull(p.At(x,y));
            Forced(p,x,y);
            Assert.AreSame(root,Detail());
            marker.Fact="other";
            Assert.False(FlatPixelSillRiverCatalog.VisibleRiver(zone,x,y));
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(root,Detail());
            marker.Fact="bmo_stump_reached";
            p.Dirty(x,y);p.Step();
            Assert.AreSame(root,Detail());
            Assert.True(zone.RemoveEntity(post));
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(root,Detail());
            Assert.True(FlatPixelSillRiverCatalog.VisibleRiver(zone,x,y));
            Forced(p,x,y);
        }

        [TestCase(234,"10.10.0",33,20,"StoneFloor")]
        [TestCase(234,"5.9.0",24,23,"CampfireGroundMarker")]
        [TestCase(234,"5.9.0",25,23,"Campfire")]
        [TestCase(19,"17.5.0",59,15,"CampfireGroundMarker")]
        public void RiverOverRealScatterStillRequiresOneCleanSource(int seed,string address,int x,int y,string other)
        {
            var e=Select(seed,address,x,y,"WaterPuddle");
            Assert.True(zone.GetCell(x,y).Objects.Any(o=>o.BlueprintName==other));
            using var p=new Paint(world,zone);p.Step();
            var clean=p.GroundAt(x,y);
            Assert.NotNull(clean);
            int slot=(Zone.Height-1-y)*Zone.Width+x;
            if(address=="10.10.0")Assert.True(p.Environment.ShowsWater(zone,slot),"river under the house");
            Assert.False(p.At(x,y)?.name.StartsWith("Flat world glyph")??false);
            Forced(p,x,y);
            var pool=e.GetPart<LiquidPoolPart>();
            var volume=pool.Volume;
            pool.Volume=0;
            p.Dirty(x,y);p.Step();
            Assert.False(p.Environment.ShowsWater(zone,slot),"spent surface");
            Assert.AreNotSame(clean,p.GroundAt(x,y),"spent");
            pool.Volume=volume;
            pool.LiquidId="brine";
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(clean,p.GroundAt(x,y),"foreign contents");
            pool.LiquidId="water";
            p.Dirty(x,y);p.Step();
            Assert.AreSame(clean,p.GroundAt(x,y));
            Forced(p,x,y);
        }
    }
}

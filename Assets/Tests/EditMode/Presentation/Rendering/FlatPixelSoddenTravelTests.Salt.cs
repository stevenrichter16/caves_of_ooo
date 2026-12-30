using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        const string Lens = "Overworld.17.13.0";
        static bool DryArt(Tile t) => t && t.sprite && t.sprite.texture.name=="The Beating";

        [TestCase("Sand")] [TestCase("SaltCrust")] [TestCase("BrinePool")]
        [TestCase("Saltbriar")] [TestCase("DryBrush")] [TestCase("PaleSaltVein")]
        [TestCase("Rock")] [TestCase("Pillar")] [TestCase("Cistern")]
        [TestCase("SandstoneWall")] [TestCase("Urn")] [TestCase("Player")]
        public void SaltFlatVisibleMaterialAndOwner(string kind)
        {
            zone=Attach(Lens);
            if(kind!="Sand") Add("Sand");
            var obj=Add(kind);
            var before=View();
            var state=zone.TileState.ToSaveString();
            var version=zone.EntityVersion;
            using var p=new Paint(world,zone);
            p.Step();
            Assert.True(DryArt(p.GroundAt(X,Y)),kind+" ground "+p.GroundAt(X,Y)?.name);
            bool body=kind!="Sand" && kind!="SaltCrust";
            var image=body?p.At(X,Y):p.GroundAt(X,Y);
            Assert.True(DryArt(image),kind+" body "+image?.name);
            Assert.AreEqual(state,zone.TileState.ToSaveString());
            Assert.AreEqual(version,zone.EntityVersion);
            Assert.AreSame(before.Owner,View().Owner);
            Assert.AreEqual(before.BlocksMovement,View().BlocksMovement);
            obj.GetPart<RenderPart>().VisualID="foreign";
            p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(image,body?p.At(X,Y):p.GroundAt(X,Y));
            obj.GetPart<RenderPart>().VisualID=null;
            p.Dirty(X,Y);p.Step();
            Assert.AreSame(image,body?p.At(X,Y):p.GroundAt(X,Y));
            zone.GetCell(X,Y).IsVisible=false;p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(image,body?p.At(X,Y):p.GroundAt(X,Y));
        }

        [TestCase("BrinePool")] [TestCase("SaltCrust")] [TestCase("SandstoneWall")]
        [TestCase("StoneWall")] [TestCase("OilSeep")]
        public void SaltFlatJoinsFollowSightAndRemoval(string kind)
        {
            zone=Attach(Lens);
            Add("Sand"); Add(kind);
            Add("Sand",X+1,Y);
            using var p=new Paint(world,zone);
            p.Step();
            Tile At()=>kind=="SaltCrust"?p.GroundAt(X,Y):p.At(X,Y);
            var single=At();
            var east=Add(kind,X+1,Y);
            p.Dirty(X+1,Y);p.Step();
            var pair=At();
            Assert.AreNotSame(single,pair);
            var neighbor=zone.GetCell(X+1,Y);
            neighbor.IsVisible=false;
            p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(single,At());
            neighbor.IsVisible=true;
            p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(pair,At());
            Assert.True(zone.RemoveEntity(east));
            p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(single,At());
        }

        [Test] public void SaltFlatThinOilNeverBorrowsTheDeepSeepOrHidesMixedState()
        {
            zone=Attach(Lens);
            Add("Sand");Add("Sand",X+1,Y);
            var slick=Add("OilSlick").GetPart<LiquidPoolPart>();
            zone.TileState.WriteCoating(X,Y,"oil",4);
            using var p=new Paint(world,zone);
            p.Step();
            var full=p.At(X,Y);
            Assert.True(DryArt(full));
            var seep=Add("OilSeep",X+1,Y);
            p.Dirty(X+1,Y);p.Step();
            Assert.True(DryArt(p.At(X+1,Y)));
            Assert.AreNotSame(full,p.At(X+1,Y));
            Assert.AreSame(full,p.At(X,Y));
            seep.GetPart<FuelPart>().FuelMass=0;
            slick.Volume=0;
            p.Dirty(X,Y);p.Dirty(X+1,Y);p.Step();
            Assert.False(DryArt(p.At(X+1,Y)));
            Assert.True(DryArt(p.At(X,Y)));
            Assert.AreNotSame(full,p.At(X,Y));
            zone.TileState.WriteCoating(X,Y,"brine",4);
            p.Dirty(X,Y);p.Step();
            Assert.False(DryArt(p.At(X,Y)));
        }

        [Test] public void SaltFlatBrineReadsSupplyAndRejectsMixedState()
        {
            zone=Attach(Lens);
            Add("Sand");
            var well=Add("BrinePool").GetPart<LiquidPoolPart>();
            using var p=new Paint(world,zone);
            p.Step();
            var stocked=p.At(X,Y);
            Assert.True(DryArt(stocked));
            well.Volume=0;
            p.Dirty(X,Y);p.Step();
            Assert.True(DryArt(p.At(X,Y)));
            Assert.AreNotSame(stocked,p.At(X,Y));
            zone.TileState.WriteCoating(X,Y,"oil",4);
            p.Dirty(X,Y);p.Step();
            Assert.False(DryArt(p.At(X,Y)));
        }

        [TestCase("BearTrap")] [TestCase("StairsDown")] [TestCase("AshBed")]
        [TestCase("OilSlick")] [TestCase("FireTrap")] [TestCase("SpikeTrap")] [TestCase("PressurePlate")]
        public void SaltFlatHazardStaysOnTheSand(string id)
        {
            zone=Attach(Lens);
            Add("Sand");var subject=Add(id);
            var before=View();
            using var p=new Paint(world,zone);
            p.Step();
            var ground=p.GroundAt(X,Y);
            Assert.True(DryArt(ground),id+" on "+ground?.name);
            Assert.AreSame(subject,before.Owner);
            Assert.IsNotNull(p.At(X,Y));
            if(id=="OilSlick" && DryArt(p.At(X,Y)))
                Assert.AreEqual("oil",zone.TileState.Get(X,Y).Coatings[0].Id);
            else if(id!="StairsDown") Assert.AreSame(before.ForegroundTile,p.At(X,Y));
        }

        [Test] public void SaltFlatOnePageAcrossRepaintsAndFreedWithTheView()
        {
            zone=Attach(Lens);
            Add("Sand");Add("BrinePool");
            Texture2D sheet;Sprite body;GameObject fog;
            using(var p=new Paint(world,zone))
            {
                p.Step();
                body=p.At(X,Y).sprite;
                sheet=body.texture;
                fog=p.Renderer.transform.root.Find("Beating fog").gameObject;
                Assert.True(fog.activeInHierarchy);
                for(int i=0;i<3;i++)
                {
                    p.Renderer.MarkDirty();p.Step();
                    Assert.AreSame(body,p.At(X,Y).sprite);
                    Assert.AreSame(sheet,p.GroundAt(X,Y).sprite.texture);
                }
            }
            Assert.False(sheet);
            Assert.False(body);
            Assert.False(fog);
        }

        [Test] public void SaltFlatNeverCoversCustomBackdrop()
        {
            zone=Attach(Lens);
            var sand=Add("Sand").GetPart<RenderPart>();
            Add("StairsDown");
            using var p=new Paint(world,zone);
            p.Step();
            Assert.True(DryArt(p.GroundAt(X,Y)));
            sand.BackgroundColor="^G";
            p.Dirty(X,Y);p.Step();
            Assert.False(DryArt(p.GroundAt(X,Y)));
        }

        [Test] public void SaltFlatRemembersTerrainAlone()
        {
            zone=Attach(Lens);
            for(int i=0;i<6;i++) Add("Sand",X+i,Y);
            Add("SaltCrust");Add("BrinePool",X+1,Y);
            Add("SandstoneWall",X+2,Y);Add("Urn",X+3,Y);
            using(var paint=new Paint(world,zone)) paint.Step();
            var field=typeof(Zone).GetField("LastSeenTerrain",I);
            var map=typeof(Zone).Assembly.GetType("CavesOfOoo.Core.PeatWorksMap");
            var save=map.GetMethod("BindForSave",Static);
            var restore=map.GetMethod("Restore",Static);
            var copy=(Entity)save.Invoke(null,new object[]{manager,null});
            Assert.NotNull(copy);
            field.SetValue(zone,null);
            restore.Invoke(null,new object[]{manager,null});
            Assert.IsNull(field.GetValue(zone));
            zone.GetCell(X+5,Y).Explored=false;
            restore.Invoke(null,new object[]{manager,copy});
            var cells=(System.Array)field.GetValue(zone);
            var expected=new[]{"SaltPlate","SaltWater","DesertWall","Sand","Sand","Unknown"};
            for(int i=0;i<expected.Length;i++)
                Assert.AreEqual(expected[i],cells.GetValue(Y*Zone.Width+X+i).ToString(),i.ToString());
            field.SetValue(zone,null);
            copy.Properties["Beating.SeenTerrain.v1."+Lens]=new string('?',2668);
            restore.Invoke(null,new object[]{manager,copy});
            Assert.IsNull(field.GetValue(zone));
        }

        [TestCase(Lens)] [TestCase("Overworld.9.16.0")] [TestCase("Overworld.8.17.0")]
        [TestCase("Overworld.5.18.0")]
        public void SaltFlatGeneratedSurfaceSurvey(string id)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=manager.GetZone(id);manager.SetActiveZone(zone);Reveal(zone);
            using var paint=new Paint(world,zone);
            paint.Step();
            var missing=new SortedSet<string>();
            var present=new HashSet<string>();
            int count=0, pools=0;
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
            {
                var name=zone.GetCell(x,y).GetTopVisibleObject()?.BlueprintName;
                if (name==null) continue;
                count++;present.Add(name);
                // The twin oasis has its own wet atlas. Require a live,
                // disclosed spring under every single drinkable cell.
                var floor=paint.GroundAt(x,y);
                if (name==BeatingOasis.Blueprint)
                {
                    Assert.AreEqual("Overworld.9.16.0",id);
                    var cell=zone.GetCell(x,y);
                    Assert.True(BeatingOasis.Holds(cell.GetTopVisibleObject(),cell));
                    Assert.AreSame(cell.GetTopVisibleObject(),BeatingRelief.OasisAt(zone,x,y));
                    Assert.IsTrue(floor is OasisWaterTile { Spent:false },$"Pool at {x},{y}");
                    Assert.AreEqual("Oasis banks",floor.sprite.texture.name);
                    pools++;
                }
                else if (!DryArt(floor)) missing.Add("under "+name);
                if (name=="Saltbriar" && zone.GetCell(x,y).GetTopVisibleObject().GetPart<RainShootPart>() is { } shoot)
                {
                    var stage=typeof(RainShootPart).GetMethod("Stage",System.Reflection.BindingFlags.Instance
                        |System.Reflection.BindingFlags.NonPublic).Invoke(shoot,new object[]{zone,WorldClock.CurrentTick}).ToString();
                    if (stage!="Dry")
                    {
                        var tip=paint.At(x,y);
                        Assert.That(tip && tip.sprite && tip.sprite.texture.name=="Saltbriar after rain",Is.True,$"Rain tips at {x},{y}");
                        Assert.AreEqual("Saltbriar "+stage,tip.name);
                        continue;
                    }
                }
                if (name is "DryBrush" or "Rock" or "SandstoneWall" or "Saltbriar" or "BrinePool"
                    or "Pillar" or "Cistern" or "Urn" or "PaleSaltVein" or "StairsDown" or "StoneWall" or "OilSeep")
                    if (!DryArt(paint.At(x,y))) missing.Add(name);
            }
            TestContext.Out.WriteLine($"Audited {count} occupied cells in {id}. "+string.Join(", ",present));
            Assert.True(present.Contains("Sand"));
            if(id=="Overworld.9.16.0") Assert.GreaterOrEqual(pools,12);
            Assert.IsEmpty(missing,string.Join(", ",missing));
        }

        [TestCase(Lens)] [TestCase("Overworld.9.16.0")] [TestCase("Overworld.8.17.0")]
        public void SaltFlatGroundAuthorityAndRepeatPass(string id)
        {
            zone=Attach(id);
            for (int x=1;x<=24;x++) Add("Sand",x,Y);
            using var p=new Paint(world,zone);
            p.Step();
            var kinds=new System.Collections.Generic.HashSet<Tile>();
            for (int x=1;x<=24;x++) kinds.Add(p.GroundAt(x,Y));
            Assert.Greater(kinds.Count,12);
            var first=p.GroundAt(X,Y);
            Assert.True(DryArt(first));
            var uploads=EnvironmentSpriteRenderer.Perf.FogUploads;
            p.Dirty(X,Y);p.Step();
            Assert.AreSame(first,p.GroundAt(X,Y));
            Assert.AreEqual(uploads,EnvironmentSpriteRenderer.Perf.FogUploads);
            manager.CachedZones.Remove(id);
            p.Renderer.MarkDirty();p.Step();
            Assert.False(DryArt(p.GroundAt(X,Y)));
        }
    }
}

using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(LastCounterCompositionPlan.ZoneID)]
        [TestCase(StillleafSaltVault.ZoneId)]
        public void FrontierVisitsCoverDisclosedGroundAndKeepTheSettlementIntact(string id)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=manager.GetZone(id);manager.SetActiveZone(zone);Reveal(zone);
            using var p=new Paint(world,zone);
            int before=zone.EntityVersion;
            p.Step();
            var missing=new HashSet<string>();
            int walls=0,water=0,signs=0;
            foreach(var e in zone.GetReadOnlyEntities())
            {
                var c=zone.GetEntityCell(e);
                if(c.GetTopVisibleObject()!=e)continue;
                string name=e.BlueprintName;
                if(name=="WaterPuddle") water++;
                if(name=="SandstoneWall") walls++;
                if(name=="LastCounterSign") signs++;
                if(name is "LastCounterSign" or "Rubble" or "SandstoneWall")
                    if(!DryArt(p.At(c.X,c.Y)))missing.Add(name);
                // The private page is valid only under actual counter rooms
                // and in the Salt-Vault. Open sand must still use the region.
                var floor=p.GroundAt(c.X,c.Y);
                if(!DryArt(floor) && ((id==LastCounterCompositionPlan.ZoneID && !c.IsInterior)
                    || !TentArt(p,id,floor)))missing.Add("under "+name);
            }
            Assert.AreEqual(before,zone.EntityVersion);
            Assert.Greater(walls,0);
            if(id==StillleafSaltVault.ZoneId) Assert.Greater(water,150);
            else Assert.AreEqual(1,signs);
            Assert.IsEmpty(missing,string.Join(", ",missing));
        }

        [TestCase(64)]
        [TestCase(65)]
        [TestCase(160)]
        public void FrontierNewVaultHearthAndAshesAvoidWater(int seed)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            zone=manager.GetZone(StillleafSaltVault.ZoneId);manager.SetActiveZone(zone);
            int fires=0;
            foreach(var e in zone.GetReadOnlyEntities())
            {
                if(e.BlueprintName is not ("Campfire" or "CampfireGroundMarker"))continue;
                if(e.BlueprintName=="Campfire")fires++;
                var c=zone.GetEntityCell(e);
                foreach(var other in c.Occupants)
                    Assert.False(other.HasPart<LiquidPoolPart>(),$"{e.BlueprintName} in {other.BlueprintName} at {c.X},{c.Y}");
            }
            Assert.GreaterOrEqual(fires,1);
        }

        [TestCase("Campfire")]
        [TestCase("CampfireGroundMarker")]
        public void FrontierOldVaultWaterRemainsWaterAcrossTheOldHearth(string overlap)
        {
            zone=Attach(StillleafSaltVault.ZoneId);
            Add("Sand");var water=Add("WaterPuddle");
            var existing=Add(overlap);
            using var p=new Paint(world,zone);
            p.Step();
            Assert.True(DryArt(p.GroundAt(X,Y)));
            Assert.AreSame(zone.GetCell(X,Y),zone.GetEntityCell(existing));
            Assert.AreSame(zone.GetCell(X,Y),zone.GetEntityCell(water));
            zone.TileState.WriteCoating(X,Y,"oil",4);
            p.Dirty(X,Y);p.Step();
            Assert.False(DryArt(p.GroundAt(X,Y)),"mixed water must yield to the coating display");
        }
        [TestCase(LastCounterCompositionPlan.ZoneID,"Floor")]
        [TestCase(StillleafSaltVault.ZoneId,"Sand")]
        public void FrontierWallEndsRespectVisibilityAndRemoval(string id,string floor)
        {
            zone=Attach(id);Add(floor);Add(floor,X+1,Y);Add("SandstoneWall");
            using var p=new Paint(world,zone);p.Step();
            var end=p.At(X,Y);
            var east=Add("SandstoneWall",X+1,Y);
            p.Dirty(X+1,Y);p.Step();
            var link=p.At(X,Y);
            Assert.True(DryArt(link));
            Assert.AreNotSame(end,link);
            zone.GetCell(X+1,Y).IsVisible=false;
            p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(end,p.At(X,Y));
            zone.GetCell(X+1,Y).IsVisible=true;
            p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(link,p.At(X,Y));
            zone.RemoveEntity(east);p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(end,p.At(X,Y));
            Assert.True(DryArt(p.GroundAt(X+1,Y)));
        }

        [Test] public void FrontierDoorStateAndCustomArtRemainAuthoritative()
        {
            zone=Attach(StillleafSaltVault.ZoneId);Add("Sand");
            var entity=Add("VillageDoor");
            var door=entity.GetPart<DoorPart>();
            using var p=new Paint(world,zone);p.Step();
            var open=p.At(X,Y);
            Assert.True(DryArt(open));Assert.False(door.IsClosed);
            door.IsOpen=false;entity.GetPart<RenderPart>().RenderString="+";
            p.Dirty(X,Y);p.Step();
            Assert.True(DryArt(p.At(X,Y)));Assert.AreNotSame(open,p.At(X,Y));
            entity.GetPart<RenderPart>().VisualVariant="other";
            p.Dirty(X,Y);p.Step();
            Assert.False(DryArt(p.At(X,Y)));
        }

        [Test] public void FrontierFilmIsDistinctFromPlainWaterAndYieldsToOtherMixtures()
        {
            zone=Attach(StillleafSaltVault.ZoneId);
            Add("Sand");Add("WaterPuddle");
            using var p=new Paint(world,zone);p.Step();
            var plain=p.GroundAt(X,Y);
            Assert.True(DryArt(plain));
            zone.TileState.WriteCoating(X,Y,"oil",4);
            p.Dirty(X,Y);p.Step();
            Assert.True(DryArt(p.At(X,Y)));
            Assert.AreNotSame(plain,p.GroundAt(X,Y));
            zone.TileState.WriteCoating(X,Y,"brine",4);
            p.Dirty(X,Y);p.Step();
            Assert.False(DryArt(p.At(X,Y)));
            zone.TileState.RemoveCoating(X,Y,"oil");zone.TileState.RemoveCoating(X,Y,"brine");
            p.Dirty(X,Y);p.Step();
            Assert.AreSame(plain,p.GroundAt(X,Y));
        }

        [Test] public void FrontierSheetLoadsOnceAcrossBothPlacesAndIsFreed()
        {
            zone=Attach(WellmeetCompositionPlan.ZoneID);Add("Sand");
            Texture2D page;
            using(var p=new Paint(world,zone))
            {
                p.Step();
                var relief=Read(Read(p.Renderer,"_envSpriteRenderer"),"_beating");
                Assert.IsNull(Read(relief,"frontierPixels"));
                zone=Attach(LastCounterCompositionPlan.ZoneID);
                Add("Floor");Add("LastCounterSign");
                p.Renderer.SetZone(zone);p.Step();
                page=p.At(X,Y).sprite.texture;
                zone=Attach(StillleafSaltVault.ZoneId);
                Add("Sand");Add("SandstoneWall");
                p.Renderer.SetZone(zone);p.Step();
                Assert.AreSame(page,p.At(X,Y).sprite.texture);
                Assert.IsNull(Read(relief,"crossings"));
            }
            Assert.False(page);
        }
        [TestCase(StillleafSaltVault.ZoneId)]
        [TestCase(LastCounterCompositionPlan.ZoneID)]
        public void FrontierMemoryKeepsThisSitesMaterialsAndForgetsContents(string id)
        {
            bool archive=id==StillleafSaltVault.ZoneId;
            zone=Attach(id);
            for(int i=0;i<5;i++)Add(archive?"Sand":"Floor",X+i,Y);
            Add("SandstoneWall");
            Add(archive?StillleafSaltVault.CabinetBlueprint:"LastCounterSign",X+1,Y);
            Add("StoneFloor",X+5,Y);
            if(archive)Add("WaterPuddle",X+2,Y);
            else Add("Floor",X,12);
            using(var paint=new Paint(world,zone))paint.Step();
            var field=typeof(Zone).GetField("LastSeenTerrain",I);
            var map=typeof(Zone).Assembly.GetType("CavesOfOoo.Core.PeatWorksMap");
            var copy=(Entity)map.GetMethod("BindForSave",Static).Invoke(null,new object[]{manager,null});
            var restore=map.GetMethod("Restore",Static);
            string key="Beating.SeenTerrain.v1."+id;
            var bytes=System.Convert.FromBase64String(copy.GetProperty(key));
            int start=Y*Zone.Width+X;
            bytes[start+3]=archive?(byte)32:(byte)34; // wall from the other site
            copy.Properties[key]=System.Convert.ToBase64String(bytes);
            zone.GetCell(X+4,Y).Explored=false;
            field.SetValue(zone,null);
            restore.Invoke(null,new object[]{manager,copy});
            var cells=(System.Array)field.GetValue(zone);
            string[] expected=archive
                ?new[]{"ArchiveWall","Sand","VaultRiver","Unknown","Unknown","ArchiveFloor"}
                :new[]{"CounterWall","FrontierDust","FrontierDust","Unknown","Unknown","StoreFloor"};
            for(int i=0;i<expected.Length;i++)
                Assert.AreEqual(expected[i],cells.GetValue(start+i).ToString(),i.ToString());
            if(!archive)Assert.AreEqual("FreightLane",cells.GetValue(12*Zone.Width+X).ToString());
        }

        [TestCase(0)]
        [TestCase(1)]
        public void FrontierDoorShowsAnOpeningOnlyWhilePassable(int axis)
        {
            zone=Attach(StillleafSaltVault.ZoneId);Add("Sand");
            var e=Add("VillageDoor");
            var door=e.GetPart<DoorPart>();door.QuarterTurns=axis;
            using var p=new Paint(world,zone);p.Step();
            var page=Read(Read(p.Renderer,"_envSpriteRenderer"),"_beating");
            var pixels=(Color32[])Read(page,"frontierPixels");
            int Opacity()
            {
                var sprite=p.At(X,Y).sprite;
                return pixels[((int)sprite.rect.y+11)*sprite.texture.width+(int)sprite.rect.x+7].a;
            }
            Assert.AreEqual(0,Opacity());
            door.IsOpen=false;e.GetPart<RenderPart>().RenderString="+";
            p.Dirty(X,Y);p.Step();
            Assert.AreEqual(255,Opacity());
            door.IsOpen=true;e.GetPart<RenderPart>().RenderString="/";
            p.Dirty(X,Y);p.Step();
            Assert.AreEqual(0,Opacity());
        }
    }
}

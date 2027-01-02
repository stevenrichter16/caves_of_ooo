using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        const string Ledger=DrownedLedgerCompositionPlan.ZoneID;

        void LedgerPlot()
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,2,true);
            zone=Attach(Ledger);
            Assert.AreEqual("ExcavationCamp",manager.WorldMap.GetPOI(17,5).Profile);
        }

        [TestCase("SurveyStake")] [TestCase("PreFellingBody")] [TestCase("SurveyLine")]
        [TestCase("ReadingTable")] [TestCase("TentWall")] [TestCase("SandstoneWall")]
        [TestCase("Duckboard")] [TestCase("Reeds")] [TestCase("PeatBank")] [TestCase("Well")]
        [TestCase("RecensionScribe")] [TestCase("CurationSorter")] [TestCase("Scribe")]
        [TestCase("Innkeeper")] [TestCase("VillageChild")]
        [TestCase("Elder")] [TestCase("Villager")] [TestCase("Quartermaster")] [TestCase("Merchant")]
        [TestCase("Crate")] [TestCase("Chair")] [TestCase("Player")] [TestCase("DeadTree")]
        public void LedgerKeepsTheActualSubject(string kind)
        {
            LedgerPlot();
            Add("Floor");
            var obj=Add(kind);
            var selection=View();
            var state=zone.TileState.ToSaveString();
            var version=zone.EntityVersion;
            Assert.AreSame(obj,selection.Owner);
            using var paint=new Paint(world,zone);
            paint.Step();
            var picture=paint.At(X,Y);
            Assert.True(PeatArt(picture),kind+" foreground "+picture?.name);
            Assert.True(PeatArt(paint.GroundAt(X,Y)),kind+" background "+paint.GroundAt(X,Y)?.name);
            Assert.AreEqual(version,zone.EntityVersion);
            Assert.AreEqual(state,zone.TileState.ToSaveString());
            Assert.AreSame(obj,View().Owner);
            Assert.AreEqual(selection.BlocksMovement,View().BlocksMovement);
            if(kind is "RecensionScribe" or "CurationSorter" or "Scribe" or "PreFellingBody" or "SurveyStake" or "ReadingTable" or "SurveyLine")
            {
                var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                Assert.True(env.TryGetFlatSubjectSprite(zone,obj,X,Y,out var icon,out _));
                Assert.AreSame(picture.sprite,icon);
            }
            var render=obj.GetPart<RenderPart>();
            render.VisualID="custom";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(picture,paint.At(X,Y));
            render.VisualID=null;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(picture,paint.At(X,Y));
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(picture,paint.At(X,Y));
        }

        [TestCase("Innkeeper")] [TestCase("VillageChild")]
        public void LedgerRelatedQuietDoorResidentsKeepTheirAppearance(string kind)
        {
            zone=Attach("Overworld.16.1.0");
            Add("Grass");
            var e=Add(kind);
            using var paint=new Paint(world,zone);
            paint.Step();
            var picture=paint.At(X,Y);
            Assert.True(PeatArt(picture));
            e.GetPart<RenderPart>().RenderString="?";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(picture,paint.At(X,Y));
        }

        [Test] public void LedgerCanvasJoinsOnlyVisibleCanvasAndKeepsTheOpening()
        {
            LedgerPlot();
            for(int x=X-1;x<=X+1;x++) Add("Floor",x,Y);
            var center=Add("TentWall");
            using var paint=new Paint(world,zone);
            paint.Step();
            var end=paint.At(X,Y);
            Assert.True(PeatArt(end));
            var east=Add("TentWall",X+1,Y);
            paint.Dirty(X+1,Y);paint.Step();
            var pair=paint.At(X,Y);
            Assert.AreNotSame(end,pair);
            zone.GetCell(X+1,Y).IsVisible=false;
            paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(end,paint.At(X,Y));
            zone.GetCell(X+1,Y).IsVisible=true;
            paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(pair,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(east));
            Add("SandstoneWall",X+1,Y);
            paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(end,paint.At(X,Y));
            var cloth=center.GetPart<DestructiblePart>();
            cloth.HP=2;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(end,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(center));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(end,paint.At(X,Y));
            Assert.True(PeatArt(paint.GroundAt(X,Y)));
        }

        [Test] public void LedgerBoardsStayUnderTravelersAndLeaveWithTheBoard()
        {
            LedgerPlot();
            Add("Floor");
            var deck=Add("Duckboard");
            using var paint=new Paint(world,zone);
            paint.Step();
            var planks=paint.At(X,Y);
            Assert.True(PeatArt(planks));
            var p=Add("Player");
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(p,View().Owner);
            Assert.AreSame(planks,paint.DecorationAt(X,Y));
            Assert.True(zone.RemoveEntity(deck));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(planks,paint.DecorationAt(X,Y));
        }

        [Test] public void LedgerKeepsWaterAndWithdrawsOnProfileChange()
        {
            LedgerPlot();
            Add("Floor");var water=Add("WaterPuddle");
            var choice=View();
            using var paint=new Paint(world,zone);
            paint.Step();
            var wet=paint.GroundAt(X,Y);
            Assert.True(PeatArt(wet));
            var site=manager.WorldMap.GetPOI(17,5);
            site.Profile="somethingElse";paint.Renderer.MarkDirty();paint.Step();
            Assert.False(PeatArt(paint.GroundAt(X,Y)));
            site.Profile="ExcavationCamp";paint.Renderer.MarkDirty();paint.Step();
            Assert.AreSame(wet,paint.GroundAt(X,Y));
            Assert.AreSame(choice.Owner,View().Owner);
            Assert.True(zone.RemoveEntity(water));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(wet,paint.GroundAt(X,Y));
        }

        [Test] public void LedgerJoinsSpanThreeBoardsWithNoInteriorEdges()
        {
            LedgerPlot();
            for (int y=Y-2;y<=Y+2;y++)
            for (int x=X-1;x<=X+1;x++) { Add("Floor",x,y); Add("Duckboard",x,y); }
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var pixels=(UnityEngine.Color32[])Read(Read(Read(env,"_peatWorks"),"atlas"),"endpoints");
            int page=0;
            UnityEngine.Color32 Pixel(int x,int y,int u,int v)
            {
                int slot=MarshFrame(paint.At(x,y));
                return pixels[page+((slot/32)*24+23-v)*512+slot%32*16+u];
            }
            for (page=0;page<pixels.Length;page+=pixels.Length/2)
            for (int y=Y-1;y<=Y+1;y++)
            {
                for(int v=0;v<24;v++)
                for(int x=X-1;x<X+1;x++)
                {
                    var a=Pixel(x,y,15,v);
                    Assert.AreEqual(255,a.a,$"open seam at {x},{y} row {v}");
                    Assert.AreEqual(a,Pixel(x+1,y,0,v),$"discontinuous timber at {x},{y} row {v}");
                }
                for(int u=0;u<16;u++)
                    Assert.AreEqual(Pixel(X,y, u,23),Pixel(X,y+1,u,0));
            }
            Assert.AreNotSame(paint.At(X,Y),paint.At(X,Y+1),"avoid repeating the same cross ties");
            var old=paint.At(X,Y);
            var actor=Add("Player",X+1,Y);
            paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(old,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(actor));
            var side=zone.GetCell(X+1,Y);
            side.IsVisible=false;
            paint.Dirty(X+1,Y);paint.Step();
            Assert.AreNotSame(old,paint.At(X,Y));
            side.IsVisible=true;
            paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(old,paint.At(X,Y));
        }

        [Test] public void LedgerRepairsChangeTheVisibleLine()
        {
            LedgerPlot();
            Add("Floor");var cord=Add("SurveyLine");
            var render=cord.GetPart<RenderPart>();
            using var paint=new Paint(world,zone);
            var seen=new HashSet<UnityEngine.Tilemaps.Tile>();
            foreach(var tone in new[]{"&y","&W","&c","&R"})
            {
                render.ColorString=tone;
                paint.Dirty(X,Y);paint.Step();
                var picture=paint.At(X,Y);
                Assert.AreEqual(tone!="&R",PeatArt(picture),tone);
                Assert.True(seen.Add(picture),tone);
            }
        }

        [Test] public void LedgerKnownGroundAndBoardsSurviveContinueWithoutRevealingTheCamp()
        {
            LedgerPlot();
            for(int i=0;i<6;i++) Add("Floor",X+i,Y);
            Add("Duckboard");Add("WaterPuddle",X+1,Y);
            Add("PeatBank",X+2,Y);Add("SandstoneWall",X+3,Y);
            Add("SurveyStake",X+4,Y);Add("Duckboard",X+5,Y);
            using(var paint=new Paint(world,zone)) paint.Step();
            var field=typeof(Zone).GetField("LastSeenTerrain",I);
            var map=typeof(Zone).Assembly.GetType("CavesOfOoo.Core.PeatWorksMap");
            var save=map.GetMethod("BindForSave",Static);
            var restore=map.GetMethod("Restore",Static);
            var copy=(Entity)save.Invoke(null,new object[]{manager,null});
            Assert.NotNull(copy);
            field.SetValue(zone,null);
            restore.Invoke(null,new object[]{manager,null});
            Assert.IsNull(field.GetValue(zone),"An earlier save has no camp observations.");
            zone.GetCell(X+5,Y).Explored=false;
            restore.Invoke(null,new object[]{manager,copy});
            var cells=(System.Array)field.GetValue(zone);
            var expected=new[]{"Duckboard","Canal","PeatBank","Sandstone","Yard","Unknown"};
            for(int i=0;i<expected.Length;i++)
                Assert.AreEqual(expected[i],cells.GetValue(Y*Zone.Width+X+i).ToString(),i.ToString());
            field.SetValue(zone,null);
            copy.Properties["DrownedLedger.SeenTerrain.v1"]=new string('?',2668);
            restore.Invoke(null,new object[]{manager,copy});
            Assert.IsNull(field.GetValue(zone));
        }

        [Test] public void LedgerRenderedSurvey()
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,2,true);
            zone=manager.GetZone(Ledger);manager.SetActiveZone(zone);Reveal(zone);
            using var paint=new Paint(world,zone);
            paint.Step();
            // A populated dig uses its own sheet. Shared actors and the
            // pollards remain on the original Peat Works page.
            bool Local(UnityEngine.Tilemaps.Tile t)=>t && t.sprite && t.sprite.texture.name=="Town · DrownedLedger";
            bool DigArt(UnityEngine.Tilemaps.Tile t)=>Local(t) || PeatArt(t);
            var table=zone.GetEntityCell(zone.GetAllEntities().Single(e=>e.BlueprintName=="ReadingTable"));
            Assert.True(Local(paint.At(table.X,table.Y)));
            var todo=new HashSet<string>{"RecensionScribe","Scribe","CurationSorter","PreFellingBody","SurveyStake","ReadingTable",
                "TentWall","SandstoneWall","PeatBank","Duckboard","Well","DeadTree","Reeds","Chair","WatchLantern","Elder","Merchant","Quartermaster","Villager","VillageChild","Innkeeper","SurveyLine","Oven","Campfire"};
            var missing=new SortedSet<string>();
            var present=new HashSet<string>();
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
            {
                var name=zone.GetCell(x,y).GetTopVisibleObject()?.BlueprintName;
                if (name==null) continue;
                present.Add(name);
                if (todo.Contains(name) && !DigArt(paint.At(x,y))) missing.Add(name);
                if (!DigArt(paint.GroundAt(x,y))) missing.Add("under "+name);
            }
            TestContext.Out.WriteLine(string.Join(", ",present));
            Assert.Contains("ReadingTable",new List<string>(present));
            Assert.IsEmpty(missing,string.Join(", ",missing));
        }
    }
}

using System;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test] public void CutbankRibbonTurnsWithTheWatchedBoardsAndStopsBeforeBothApproaches()
        {
            var plan=SoddenDistrictPlan.Create(Crossing,65);
            for(int y=6;y<=9;y++)
            for(int x=38;x<=42;x++)
            {
                Add("Grass",x,y);
                if(plan.ObjectAt(x,y)=="Duckboard") Add("Duckboard",x,y);
            }
            Add("SoddenPassagePost",40,7);
            using var paint=new Paint(world,zone);
            paint.Step();
            int ribbon=MarshIndex("Ribbon");
            Assert.AreEqual(ribbon+6,MarshFrame(paint.At(39,6)));
            Assert.AreEqual(ribbon+10,MarshFrame(paint.At(40,6)));
            Assert.AreEqual(ribbon+12,MarshFrame(paint.At(41,6)));
            foreach(int x in new[]{39,41})
            {
                Assert.AreEqual(ribbon+5,MarshFrame(paint.At(x,7)));
                Assert.AreEqual(ribbon+5,MarshFrame(paint.At(x,8)));
                Assert.Less(MarshFrame(paint.At(x,9)),ribbon,"free stance");
                Assert.IsNull(paint.DecorationAt(x,6),"clear turn above the post");
            }
            zone.GetCell(39,6).IsVisible=zone.GetCell(39,8).IsVisible=false;
            paint.Dirty(39,6);paint.Dirty(39,8);paint.Step();
            Assert.AreEqual(ribbon,MarshFrame(paint.At(39,7)),"no joins into fog");
        }

        [Test] public void StillcordBarrelStaysOnItsTwoTilesAtBothLightLevels()
        {
            using var paint = new Paint(world, zone);
            paint.Step();
            var env = Read(paint.Renderer, "_envSpriteRenderer");
            var pixels = (UnityEngine.Color32[])Read(Read(Read(env, "_peatWorks"), "atlas"), "endpoints");
            int width = MarshIndex("Width");
            for (int light = 0; light < 2; light++)
            {
                int page = light * MarshIndex("Count");
                int barrel = page + MarshIndex("CourtVat");
                int Alpha(int frame, int x, int y) => pixels[MarshOffset(width, frame, x, y)].a;
                for (int x = 0; x < 16; x++)
                {
                    int expected = x > 0 && x < 15 ? 255 : 0;
                    Assert.AreEqual(expected, Alpha(barrel, x, 23));
                    Assert.AreEqual(expected, Alpha(barrel + 1, x, 0));
                    Assert.Zero(Alpha(barrel + 1, x, 20));
                }
                Assert.Zero(Alpha(page + MarshIndex("CourtShutter") + 1, 8, 8));
                Assert.Zero(Alpha(page + MarshIndex("CourtKitchen") + 3, 8, 8));
            }
        }

        [Test] public void CutbankRibbonCarriesItsGoldStitchesDownBothTurnsInBothPalettes()
        {
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var pixels=(UnityEngine.Color32[])Read(Read(Read(env,"_peatWorks"),"atlas"),"endpoints");
            int width=MarshIndex("Width"),columns=MarshIndex("Columns");
            for(int light=0;light<2;light++)
            {
                int first=MarshIndex("Ribbon")+light*MarshIndex("Count");
                UnityEngine.Color32 At(int mask,int x,int y)
                    => pixels[((first+mask)/columns*24+23-y)*width+(first+mask)%columns*16+x];
                var gold=At(10,1,6);
                foreach(int mask in new[]{0,1,4,5,6,12})
                {
                    int left=0,right=0;
                    for(int y=0;y<24;y++)
                    for(int x=0;x<16;x++)
                        if((mask==0 || y<6 || y>16) && gold.Equals(At(mask,x,y)))
                        {
                            if(x<8) left++; else right++;
                        }
                    Assert.Greater(Math.Min(left,right),0,$"missing paired studs at light {light}, mask {mask}");
                }
            }
        }

        [Test] public void CutbankOldSpanKeepsItsPaintWithoutANewTrailAcrossBareGrass()
        {
            for(int x=34;x<=46;x++) { Add("Grass",x,3);Add("Duckboard",x,3); }
            Add("Grass",20,9);Add("Duckboard",20,9);
            Add("Grass",21,9);Add("Grass",39,7);
            Add("Grass",20,12);Add("Grass",40,21);
            using var paint=new Paint(world,zone);
            paint.Step();
            int ribbon=MarshIndex("Ribbon");
            for(int x=35;x<=45;x++) Assert.AreEqual(ribbon+10,MarshFrame(paint.At(x,3)));
            Assert.Less(MarshFrame(paint.At(34,3)),ribbon);
            Assert.Less(MarshFrame(paint.At(46,3)),ribbon);
            var memory=(Array)typeof(Zone).GetField("LastSeenTerrain",I).GetValue(zone);
            string Seen(int x,int y)=>memory.GetValue(y*Zone.Width+x).ToString();
            Assert.AreEqual("Track",Seen(20,12));
            Assert.AreEqual("Track",Seen(40,21));
            Assert.AreEqual("Grass",Seen(21,9));
            Assert.AreEqual("Grass",Seen(39,7));
        }

        [TestCase(Crossing,18,11,"SoddenRouteNotice")]
        [TestCase(Crossing,36,2,"SoddenPassagePost")]
        [TestCase(SoddenDistrictPlan.StopZoneID,34,6,"SoddenDressingBench")]
        public void DistrictLandmarksRequireAVisibleRealOwner(string id,int x,int y,string name)
        {
            zone = Attach(id);
            Add(name=="SoddenDressingBench"?"StoneFloor":"Grass",x,y);
            Add("Grass",x,y-1);
            var sign = Add(name,x,y);
            using var paint = new Paint(world,zone);
            paint.Step();
            Assert.True(PeatArt(paint.At(x,y)), name);
            if (name=="SoddenPassagePost") Assert.True(PeatArt(paint.DecorationAt(x,y-1)));
            zone.GetCell(x,y).IsVisible=false;
            paint.Dirty(x,y); paint.Step();
            Assert.False(PeatArt(paint.At(x,y)));
            Assert.IsNull(paint.DecorationAt(x,y-1));
            zone.GetCell(x,y).IsVisible=true;
            Assert.True(zone.RemoveEntity(sign));
            paint.Dirty(x,y); paint.Step();
            Assert.IsNull(paint.DecorationAt(x,y-1));
            Assert.False(PeatArt(paint.At(x,y)));
        }

        [TestCase(Crossing)]
        [TestCase(SoddenDistrictPlan.StopZoneID)]
        public void DistrictPathsKeepTheirGroundAndGiveWayToWaterAndBoards(string id)
        {
            zone=Attach(id);
            var grass=Add("Grass",9,12);
            Add("Grass",9,11);
            using var paint = new Paint(world,zone);
            paint.Step();
            var path=paint.GroundAt(9,12);
            Assert.True(PeatArt(path));
            Assert.AreSame(grass,View(9,12).Owner);
            Assert.False(View(9,12).BlocksMovement);
            var board=Add("Duckboard",9,12);
            paint.Dirty(9,12); paint.Step();
            Assert.True(PeatArt(paint.At(9,12)));
            Assert.True(zone.RemoveEntity(board));
            paint.Dirty(9,12); paint.Step();
            Assert.AreSame(path,paint.GroundAt(9,12));
            var water=Add("MirePool",9,12);
            paint.Dirty(9,12); paint.Step();
            Assert.AreSame(water,View(9,12).Owner);
            Assert.True(PeatArt(paint.At(9,12)));
            zone.GetCell(9,12).IsVisible=false;
            paint.Dirty(9,12); paint.Step();
            var memory=FogCell(paint,9,12);
            Assert.True(zone.RemoveEntity(water));
            paint.Dirty(9,12); paint.Step();
            CollectionAssert.AreEqual(memory,FogCell(paint,9,12));
        }

        [TestCase(Crossing)]
        [TestCase(SoddenDistrictPlan.StopZoneID)]
        public void DistrictBridgesReconnectWithoutPaintingOverTravelers(string id)
        {
            zone=Attach(id);
            for (int x=X-1;x<=X+1;x++) Add("Grass",x,Y);
            Add("Duckboard",X-1,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var cap=paint.At(X-1,Y);
            var center=Add("Duckboard");
            Add("Duckboard",X+1,Y);
            paint.Dirty(X,Y); paint.Step();
            Assert.True(PeatArt(cap));
            Assert.AreNotSame(cap,paint.At(X-1,Y));
            var bridge=paint.At(X,Y);
            var traveler=Add("Player");
            traveler.GetPart<RenderPart>().RenderLayer=100;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(bridge,paint.DecorationAt(X,Y));
            Assert.AreSame(traveler,View().Owner);
            Assert.AreNotSame(bridge,paint.At(X,Y));
            Assert.True(zone.MoveEntity(traveler,X+1,Y));
            paint.Dirty(X,Y);paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(bridge,paint.At(X,Y));
            Assert.AreEqual(DestroyVerdict.Destroyed,DestructionSystem.Damage(center,999,null,zone));
            paint.Step();
            Assert.AreSame(cap,paint.At(X-1,Y));
            Assert.AreSame(cap,paint.DecorationAt(X+1,Y));
            Assert.False(View().BlocksMovement);
        }

        [TestCase(60, "charge", '*')]
        [TestCase(0, "heat", '^')]
        [TestCase(60, "cold", '^')]
        [TestCase(60, "embers", '"')]
        public void DistrictWetSurfaceRetainsHazardsAfterTileReplacement(int volume,string hazard,char mark)
        {
            var mire=Add("MirePool");
            mire.GetPart<LiquidPoolPart>().Volume=volume;
            if(hazard=="charge") zone.TileState.AddCharge(X,Y,1);
            if(hazard=="heat") zone.TileState.AddHeat(X,Y,1);
            if(hazard=="cold") zone.TileState.AddCold(X,Y,1);
            if(hazard=="embers") zone.TileState.WriteResidue(X,Y,hazard,3);
            var saved=zone.TileState.ToSaveString();
            using var paint=new Paint(world,zone);
            paint.Step();
            var original=paint.At(X,Y);
            Assert.True(PeatArt(original));
            Assert.AreSame(CP437TilesetGenerator.GetTile(mark),paint.Mark);
            Assert.AreEqual(saved,zone.TileState.ToSaveString());
            var cover=Add("Dagger");
            cover.GetPart<RenderPart>().RenderLayer=100;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(original,paint.GroundAt(X,Y));
            Assert.AreSame(cover,View().Owner);
            Assert.AreSame(CP437TilesetGenerator.GetTile(mark),paint.Mark);
            Assert.True(zone.RemoveEntity(cover));
            mire.GetPart<LiquidPoolPart>().Volume=60-volume;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(original,paint.At(X,Y));
            Assert.True(PeatArt(paint.At(X,Y)));
        }

        [Test] public void DistrictMemoriesRoundTripSeparatelyAndIgnoreCorruption()
        {
            var ids=new[]{Crossing,SoddenDistrictPlan.StopZoneID,SoddenDistrictPlan.WorksZoneID};
            var field=typeof(Zone).GetField("LastSeenTerrain",I);
            var type=typeof(Zone).Assembly.GetType("CavesOfOoo.Core.PeatWorksMap");
            int slot=Y*Zone.Width+X;
            for(int i=0;i<ids.Length;i++)
            {
                zone=Attach(ids[i]); Add("Grass");
                if (i==1) Add("Duckboard");
                if (i==2) Add("MirePool");
                using var paint=new Paint(world,zone);
                paint.Step();
            }
            var saved=(Entity)type.GetMethod("BindForSave",Static).Invoke(null,new object[]{manager,null});
            Assert.NotNull(saved);
            foreach(var id in ids) field.SetValue(manager.CachedZones[id],null);
            var restore=type.GetMethod("Restore",Static);
            restore.Invoke(null,new object[]{manager,saved});
            for(int i=0;i<ids.Length;i++)
            {
                var cells=(Array)field.GetValue(manager.CachedZones[ids[i]]);
                Assert.NotNull(cells,ids[i]);
                Assert.AreEqual(new[]{"Grass","Duckboard","Mire"}[i],cells.GetValue(slot).ToString());
                field.SetValue(manager.CachedZones[ids[i]],null);
            }
            saved.Properties["Cutbank.SeenTerrain.v1"]=new string('?',2668);
            restore.Invoke(null,new object[]{manager,saved});
            Assert.IsNull(field.GetValue(manager.CachedZones[Crossing]));
            Assert.NotNull(field.GetValue(manager.CachedZones[ids[1]]));
            Assert.NotNull(field.GetValue(manager.CachedZones[ids[2]]));
        }
    }
}

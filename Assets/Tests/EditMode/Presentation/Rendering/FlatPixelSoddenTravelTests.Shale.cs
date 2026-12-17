using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(5,"Wall","Rubble")] [TestCase(6,"Wall","ShaleFloor")]
        [TestCase(4,"Wall","LimestoneFloor")] [TestCase(5,"ShaleWall",null)]
        [TestCase(6,"ShaleWall",null)] [TestCase(5,"StairsUp","ShaleFloor")]
        [TestCase(5,"Player","ShaleFloor")] [TestCase(5,"StairsDown","ShaleFloor")]
        public void ShaleHandsOffBetweenCaveLayers(int depth,string subject,string baseName)
        {
            EnterWoodland();
            zone=Attach("Overworld.16.5."+depth);
            if(baseName!=null) Add(baseName);
            var owner=Add(subject);
            var source=View();
            using var paint=new Paint(world,zone);
            paint.Step();
            var frame=paint.At(X,Y);
            Assert.NotNull(frame);
            Assert.AreNotSame(source.ForegroundTile,frame,subject);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TryGetFlatSubjectSprite(zone,owner,X,Y,out var sprite,out _));
            Assert.AreSame(frame.sprite,sprite);
            Assert.AreEqual(source.BlocksMovement,View().BlocksMovement);
            if(subject=="Player") Assert.AreNotSame(source.GroundTile,paint.GroundAt(X,Y));
            if(!subject.EndsWith("Wall")) return;
            var wall=owner.GetPart<DestructiblePart>();
            var stages=new System.Collections.Generic.HashSet<Tile>();
            var uploads=EnvironmentSpriteRenderer.Perf.FogUploads;
            int max=wall.MaxHP;
            foreach(int hp in new[]{max,max-1,max*3/4,max/2,max/4,1})
            {
                wall.HP=hp;
                paint.Dirty(X,Y);paint.Step();
                Assert.True(stages.Add(paint.At(X,Y)),"Repeated stage at "+hp);
                Assert.AreEqual(uploads,EnvironmentSpriteRenderer.Perf.FogUploads);
            }
            zone.RemoveEntity(owner);
            paint.Dirty(X,Y);paint.Step();
            Assert.False(stages.Contains(paint.At(X,Y)));
        }

        [TestCase("PaleStalker")] [TestCase("PaleMatriarch")]
        public void ShaleStalkerKeepsTheDisclosedBodyAndLeavesNoGhost(string kind)
        {
            EnterWoodland();
            zone=Attach("Overworld.16.5.4");
            Add("LimestoneFloor");
            var actor=Add(kind);
            using var paint=new Paint(world,zone);
            var source=View();
            Assert.True(source.NativeForeground);
            paint.Step();
            var frame=paint.At(X,Y);
            Assert.AreNotSame(source.ForegroundTile,frame);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TryGetFlatSubjectSprite(zone,actor,X,Y,out var portrait,out _));
            Assert.AreSame(frame.sprite,portrait);
            actor.GetPart<RenderPart>().ColorString="&R";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(frame,paint.At(X,Y));
            Assert.AreSame(View().ForegroundTile,paint.At(X,Y));
            zone.RemoveEntity(actor);
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(frame,paint.At(X,Y));
        }

        [Test] public void ShaleTarShowsTheActualLevelAndDoesNotSwallowOtherHazards()
        {
            EnterWoodland();
            zone=Attach("Overworld.16.5.5");
            Add("ShaleFloor");
            var owner=Add("TarSeep");
            var pool=owner.GetPart<LiquidPoolPart>();
            using var paint=new Paint(world,zone);
            var stages=new System.Collections.Generic.HashSet<Tile>();
            foreach(int volume in new[]{95,70,9,0})
            {
                pool.Volume=volume;
                paint.Dirty(X,Y);paint.Step();
                Assert.True(IsBasinTile(paint.GroundAt(X,Y)));
                Assert.True(stages.Add(paint.GroundAt(X,Y)));
                Assert.IsNull(paint.Mark);
            }
            Assert.True(zone.TileState.RemoveCoating(X,Y,"oil"));
            paint.Dirty(X,Y);paint.Step();
            Assert.True(stages.Add(paint.GroundAt(X,Y)));
            Assert.True(IsBasinTile(paint.GroundAt(X,Y)));
            zone.TileState.WriteCoating(X,Y,"oil",4);
            zone.TileState.AddCharge(X,Y,3);
            paint.Dirty(X,Y);paint.Step();
            Assert.NotNull(paint.Mark);
            Assert.True(IsBasinTile(paint.GroundAt(X,Y)));
            zone.TileState.WriteCoating(X,Y,"brine",4);
            paint.Dirty(X,Y);paint.Step();
            Assert.False(IsBasinTile(paint.GroundAt(X,Y)));
            Assert.NotNull(paint.Mark);
        }

        [Test] public void ShaleColdKeepsTheSameGroundTintBeyondTheVent()
        {
            EnterWoodland();
            zone=Attach("Overworld.16.5.4");
            Add("LimestoneFloor");
            Add("LimestoneFloor",X+1,Y);
            Add("LimestoneFloor",X+2,Y);
            Add("FrostVent");
            Assert.AreEqual(1,zone.TileState.Cold(X+1,Y),"The vent seeds its neighbors.");
            Assert.AreEqual(0,zone.TileState.Cold(X+2,Y));
            using var paint=new Paint(world,zone);
            paint.Step();
            var background=(Tilemap)Read(paint,"ground");
            var expected=background.GetColor(new UnityEngine.Vector3Int(X+2,Zone.Height-1-Y,0));
            var bed=paint.GroundAt(X+2,Y).sprite.texture;
            for(int dx=0;dx<2;dx++)
            {
                Assert.AreSame(bed,paint.GroundAt(X+dx,Y).sprite.texture);
                Assert.AreEqual(expected,background.GetColor(new UnityEngine.Vector3Int(X+dx,Zone.Height-1-Y,0)));
                Assert.NotNull(paint.MarkAt(X+dx,Y));
            }
            zone.TileState.AddCold(X+1,Y,-1);
            Assert.AreEqual(0,zone.TileState.Cold(X+1,Y));
            paint.Dirty(X+1,Y); paint.Step();
            Assert.IsNull(paint.MarkAt(X+1,Y));
            Assert.AreSame(bed,paint.GroundAt(X+1,Y).sprite.texture);
        }

        [TestCase("LimestoneFloor")] [TestCase("Rubble")] [TestCase(null)]
        public void ShaleFrostVentRetainsItsOpeningUnderfoot(string ground)
        {
            EnterWoodland();
            zone=Attach("Overworld.16.5.4");
            if(ground!=null) Add(ground);
            var vent=Add("FrostVent");
            var state=zone.TileState.ToSaveString();
            var source=View();
            using var paint=new Paint(world,zone);
            paint.Step();
            var frame=paint.At(X,Y);
            Assert.NotNull(frame);
            Assert.AreNotSame(source.ForegroundTile,frame);
            Assert.NotNull(paint.GroundAt(X,Y));
            var actor=Add("Player");
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(frame,paint.DecorationAt(X,Y));
            Assert.AreSame(actor,View().Owner);
            Assert.AreNotSame(frame,paint.At(X,Y));
            zone.RemoveEntity(actor);
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(frame,paint.At(X,Y));
            Assert.AreEqual(state,zone.TileState.ToSaveString());
            zone.RemoveEntity(vent);
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(frame,paint.At(X,Y));
            Assert.AreNotSame(frame,paint.DecorationAt(X,Y));
        }

        [TestCase("TarSeep",5,"ShaleFloor")] [TestCase("BrinePool",4,"LimestoneFloor")]
        public void ShalePoolJoinsOnlyInSightAndKeepsTheSurfaceUnderFoot(string name,int depth,string ground)
        {
            EnterWoodland();
            zone=Attach("Overworld.16.5."+depth);
            Add(ground);
            var pool=Add(name).GetPart<LiquidPoolPart>();
            int volume=pool.Volume;
            using var paint=new Paint(world,zone);
            paint.Step();
            var single=paint.GroundAt(X,Y);
            Assert.True(IsBasinTile(single));
            Assert.IsNull(paint.Mark);
            Assert.IsNull(paint.At(X,Y));
            Add(ground,X+1,Y);Add(name,X+1,Y);
            paint.Dirty(X+1,Y);paint.Step();
            var joined=paint.GroundAt(X,Y);
            Assert.AreNotSame(single,joined);
            Add("Player");
            paint.Dirty(X,Y);paint.Step();
            Assert.NotNull(paint.At(X,Y));
            Assert.AreSame(joined,paint.GroundAt(X,Y));
            zone.GetCell(X+1,Y).IsVisible=false;
            paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(single,paint.GroundAt(X,Y));
            Assert.AreEqual(volume,pool.Volume);
        }
    }
}

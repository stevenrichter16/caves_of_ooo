using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        Entity Basin(string name = "BrinePool", int x = X, int y = Y)
        {
            Add("SandstoneFloor", x, y);
            return Add(name, x, y);
        }

        static bool IsBasinTile(Tile t) => t && t.sprite && t.sprite.name.StartsWith("Underbank pool ");

        [Test] public void CavePoolLeavesUniformRememberedGroundWhenNoFloorEntityRemains()
        {
            UnderWoodland();
            Basin();
            Add("SandstoneFloor",X-1,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            for(int dx=-1;dx<2;dx++)
            {
                zone.GetCell(X+dx,Y).IsVisible=false;
                paint.Dirty(X+dx,Y);
            }
            paint.Step();
            var dim=paint.GroundAt(X-1,Y);
            Assert.NotNull(dim);
            Assert.AreSame(dim,paint.GroundAt(X,Y));
            Assert.AreSame(dim,paint.GroundAt(X+1,Y),"An explored gap in the floor layer should not turn black.");
            Add("BrinePool",X+1,Y);
            paint.Dirty(X+1,Y); paint.Step();
            Assert.AreSame(dim,paint.GroundAt(X+1,Y));
            Assert.IsNull(paint.At(X+1,Y));
            Assert.IsNull(paint.MarkAt(X+1,Y));
            zone.GetCell(X+1,Y).Explored=false;
            paint.Dirty(X+1,Y); paint.Step();
            Assert.AreNotSame(dim,paint.GroundAt(X+1,Y));
        }

        [TestCase("BrinePool")] [TestCase("WaterPuddle")] [TestCase("AcidPool")]
        [TestCase("MirePool")] [TestCase("ConvalescencePool")] [TestCase("MemoryBathPool")]
        public void CavePoolIsIndependentOfItsActorAndReadOnly(string kind)
        {
            UnderWoodland();
            var owner = Basin(kind);
            var pool = owner.GetPart<LiquidPoolPart>();
            int original = pool.Volume;
            var state = zone.TileState.ToSaveString();
            var source = View();
            using var paint = new Paint(world,zone);
            paint.Step();
            var wet = paint.GroundAt(X,Y);
            Assert.True(IsBasinTile(wet), kind);
            Assert.IsNull(paint.At(X,Y), "Do not leave a glyph on the surface.");
            Assert.IsNull(paint.Mark);
            var env = (EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var resolve=typeof(EnvironmentSpriteRenderer).GetMethod("TryResolveFlatPresentation",
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var args=new object[]{paint.Renderer,zone,X,Y,null,null};
            Assert.True((bool)resolve.Invoke(env,args));
            var submitted=(FlatPixelGreyboxCell)args[4];
            Assert.AreSame(source.Owner,submitted.Owner);
            Assert.AreEqual(source.BlocksMovement,submitted.BlocksMovement);
            Assert.AreEqual(pool.LiquidId,args[5]);
            Assert.True(env.TryGetFlatSubjectSprite(zone,owner,X,Y,out var portrait,out _));
            Assert.AreSame(wet.sprite, portrait);
            var traveler = Add("Player");
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(wet,paint.GroundAt(X,Y));
            Assert.NotNull(paint.At(X,Y));
            Assert.AreSame(traveler,zone.GetCell(X,Y).GetTopVisibleObject());
            Assert.True(zone.RemoveEntity(traveler));
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.At(X,Y));
            Assert.AreSame(wet,paint.GroundAt(X,Y));
            Assert.AreEqual(original,pool.Volume);
            Assert.AreEqual(state,zone.TileState.ToSaveString());
            Assert.False(owner.HasPart<SourceStockPart>());
        }

        [Test] public void CavePoolShowsFlaskDrawTraceDryAndOverlaidCharge()
        {
            UnderWoodland();
            var owner = Basin();
            var pool = owner.GetPart<LiquidPoolPart>();
            using var paint = new Paint(world,zone);
            Tile AtVolume(int volume)
            {
                pool.Volume = volume;
                paint.Dirty(X,Y); paint.Step();
                var bed = paint.GroundAt(X,Y);
                Assert.True(IsBasinTile(bed));
                Assert.IsNull(paint.Mark);
                return bed;
            }
            var stages = new System.Collections.Generic.HashSet<Tile>();
            foreach (int volume in new[] {90,86,12,0})
                Assert.True(stages.Add(AtVolume(volume)), "Missing waterline at " + volume);
            Assert.True(zone.TileState.RemoveCoating(X,Y,"brine"));
            Assert.True(stages.Add(AtVolume(0)));
            zone.TileState.WriteCoating(X,Y,"brine",4);
            zone.TileState.AddCharge(X,Y,3);
            paint.Dirty(X,Y); paint.Step();
            Assert.True(IsBasinTile(paint.GroundAt(X,Y)));
            Assert.NotNull(paint.Mark);
            Assert.AreEqual(0,pool.Volume);
        }

        [Test] public void CavePoolOnlyJoinsVisibleLikeLiquidAndReleasesRemovedTiles()
        {
            UnderWoodland();
            Basin();
            var cell = zone.GetCell(X+1,Y);
            Add("SandstoneFloor",X+1,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var isolated = paint.GroundAt(X,Y);
            var right = Add("BrinePool",X+1,Y);
            Tile Update()
            {
                paint.Dirty(X+1,Y); paint.Step();
                return paint.GroundAt(X,Y);
            }
            var connected = Update();
            Assert.AreNotSame(isolated,connected);
            Assert.True(IsBasinTile(paint.GroundAt(X+1,Y)));
            cell.IsVisible = false;
            Assert.AreSame(isolated,Update());
            var memory = paint.GroundAt(X+1,Y);
            Assert.False(IsBasinTile(memory));
            right.GetPart<LiquidPoolPart>().Volume = 0;
            Assert.AreSame(isolated,Update());
            Assert.AreSame(memory,paint.GroundAt(X+1,Y));
            cell.IsVisible = true;
            Assert.AreSame(isolated,Update());
            right.GetPart<LiquidPoolPart>().Volume = 90;
            Assert.AreSame(connected,Update());
            Assert.True(zone.RemoveEntity(right));
            zone.TileState.RemoveCoating(X+1,Y,"brine");
            Assert.AreSame(isolated,Update());
            Assert.False(IsBasinTile(paint.GroundAt(X+1,Y)));
            Add("WaterPuddle",X+1,Y);
            Assert.AreSame(isolated,Update());
            Assert.True(IsBasinTile(paint.GroundAt(X+1,Y)));
        }

        [Test] public void CavePoolHasAllSixteenShorelinesButNoDiagonalLeaks()
        {
            UnderWoodland();
            Basin();
            using var paint=new Paint(world,zone);
            paint.Step();
            var single=paint.GroundAt(X,Y);
            Basin("BrinePool",X-1,Y-1);
            paint.Dirty(X-1,Y-1); paint.Step();
            Assert.AreSame(single,paint.GroundAt(X,Y));
            var directions=new[] {(-1,0),(1,0),(0,-1),(0,1)};
            foreach(var (dx,dy) in directions) Basin("BrinePool",X+dx,Y+dy);
            var frames=new System.Collections.Generic.HashSet<Tile>();
            for(int mask=0;mask<16;mask++)
            {
                for(int i=0;i<4;i++)
                {
                    var (dx,dy)=directions[i];
                    zone.GetCell(X+dx,Y+dy).IsVisible=(mask&(1<<i))!=0;
                    paint.Dirty(X+dx,Y+dy);
                }
                paint.Step();
                var current=paint.GroundAt(X,Y);
                if(mask==0) Assert.AreSame(single,current);
                Assert.True(IsBasinTile(current));
                Assert.True(frames.Add(current),"Duplicate bank layout at "+mask);
            }
        }

        [TestCase("AcidPool")] [TestCase("WaterPuddle")] [TestCase("MirePool")]
        [TestCase("MemoryBathPool")] [TestCase("ConvalescencePool")]
        public void CavePoolNeverConcealsAnotherLiquidOrCharge(string name)
        {
            UnderWoodland();
            Basin(name);
            using var paint=new Paint(world,zone);
            zone.TileState.AddCharge(X,Y,3);
            paint.Step();
            Assert.True(IsBasinTile(paint.GroundAt(X,Y)));
            Assert.NotNull(paint.Mark);
            zone.TileState.WriteCoating(X,Y,"oil",3);
            paint.Dirty(X,Y); paint.Step();
            Assert.False(IsBasinTile(paint.GroundAt(X,Y)));
            Assert.NotNull(paint.Mark);
        }

        [TestCase("mixed")] [TestCase("ice")] [TestCase("substituted")] [TestCase("hidden")]
        [TestCase("double")] [TestCase("foreign art")] [TestCase("gone")] [TestCase("wrong ground")]
        public void CavePoolCannotPaintOverOtherMeanings(string reason)
        {
            UnderWoodland();
            Add(reason=="wrong ground" ? "Grass":"SandstoneFloor");
            var owner=Add("BrinePool");
            if(reason=="mixed") zone.TileState.WriteCoating(X,Y,"oil",3);
            if(reason=="ice") owner.GetPart<ThermalPart>().Temperature=-15;
            if(reason=="substituted") owner.GetPart<LiquidPoolPart>().LiquidId="water";
            if(reason=="hidden") owner.GetPart<RenderPart>().Visible=false;
            if(reason=="double") Add("BrinePool");
            if(reason=="foreign art") owner.GetPart<RenderPart>().VisualID="CustomPool";
            if(reason=="gone") zone.RemoveEntity(owner);
            using var paint = new Paint(world,zone); paint.Step();
            Assert.False(IsBasinTile(paint.GroundAt(X,Y)));
            // Removing a pool also withdraws its projected coating.
            if(reason=="gone") Assert.IsNull(paint.Mark);
            else Assert.NotNull(paint.Mark);
        }

        [Test] public void CavePoolPreservesALightAndItsLiquidWhenItExpires()
        {
            UnderWoodland();
            Basin();
            using var paint = new Paint(world,zone); paint.Step();
            var bed = paint.GroundAt(X,Y);
            var quartz = Add("CrackedGlowQuartz");
            paint.Dirty(X,Y); paint.Step();
            Assert.True(IsBasinTile(bed));
            Assert.AreSame(bed,paint.GroundAt(X,Y));
            Assert.NotNull(paint.At(X,Y));
            Assert.IsNull(paint.Mark);
            zone.RemoveEntity(quartz);
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.At(X,Y));
            Assert.AreSame(bed,paint.GroundAt(X,Y));
        }
    }
}

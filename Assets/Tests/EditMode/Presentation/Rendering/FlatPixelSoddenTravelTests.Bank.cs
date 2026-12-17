using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("BrinePool")]
        [TestCase("PeatBog")]
        [TestCase("CopperPipe")]
        public void SaltBankUsesOnlyVisibleCurrentNeighborsAndRestoresOnRemoval(string bp)
        {
            AtOilCut();
            Add("Grass");Add("Grass",X,Y-1);
            var owner=Add(bp);
            using var paint=new Paint(world,zone);paint.Step();
            var single=paint.At(X,Y);
            Assert.AreSame(owner,View().Owner);
            Assert.True(PeatArt(single),bp+" foreground");
            Assert.True(PeatArt(paint.GroundAt(X,Y)),bp+" grass");
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TryGetFlatSubjectSprite(zone,owner,X,Y,out var sprite,out _));
            Assert.AreSame(single.sprite,sprite);
            var neighbor=Add(bp,X,Y-1);
            paint.Dirty(X,Y-1);paint.Step();
            var linked=paint.At(X,Y);
            Assert.True(PeatArt(linked));
            Assert.AreNotSame(single,linked,"join");
            zone.GetCell(X,Y-1).IsVisible=false;
            paint.Dirty(X,Y-1);paint.Step();
            Assert.AreSame(single,paint.At(X,Y),"fog");
            Assert.True(zone.RemoveEntity(neighbor));
            zone.GetCell(X,Y-1).IsVisible=true;
            paint.Dirty(X,Y-1);paint.Step();
            Assert.AreSame(single,paint.At(X,Y),"removed neighbor");
            owner.GetPart<RenderPart>().VisualID="special";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(single,paint.At(X,Y));
            owner.GetPart<RenderPart>().VisualID=null;
            var player=Add("Player");
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(player,View().Owner);
            Assert.AreNotSame(single,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(player));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(single,paint.At(X,Y));
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            var memory=FogCell(paint);
            Assert.AreNotSame(single,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(owner));
            paint.Dirty(X,Y);paint.Step();
            CollectionAssert.AreEqual(memory,FogCell(paint));
            zone.GetCell(X,Y).IsVisible=true;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(single,paint.At(X,Y));
        }

        [TestCase("BrinePool","water")]
        [TestCase("PeatBog","brine")]
        public void SaltBankShowsDrawdownAndKeepsCompetingCoatings(string bp,string other)
        {
            AtOilCut();
            Add("Grass");
            var owner=Add(bp);
            var supply=owner.GetPart<LiquidPoolPart>();
            var original=supply.Volume;
            string state=zone.TileState.ToSaveString();
            using var paint=new Paint(world,zone);paint.Step();
            var full=paint.At(X,Y);
            Assert.True(PeatArt(full));
            Assert.IsNull(paint.Mark);
            supply.Volume=1;paint.Dirty(X,Y);paint.Step();
            var last=paint.At(X,Y);
            Assert.True(PeatArt(last));Assert.AreNotSame(full,last);
            Assert.IsNull(paint.Mark);
            supply.Volume=0;paint.Dirty(X,Y);paint.Step();
            var drained=paint.At(X,Y);
            Assert.True(PeatArt(drained));Assert.AreNotSame(last,drained);Assert.AreNotSame(full,drained);
            Assert.AreEqual(0,supply.Volume);
            Assert.AreEqual(state,zone.TileState.ToSaveString());
            supply.Volume=original;paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(full,paint.At(X,Y));
            zone.TileState.WriteCoating(X,Y,other,3);
            paint.Dirty(X,Y);paint.Step();
            Assert.NotNull(paint.Mark,"A mixture still needs its cue.");
            Assert.AreNotSame(full,paint.At(X,Y));
            Assert.AreEqual(original,supply.Volume);
        }

        [TestCase("BrinePool","brine")]
        [TestCase("PeatBog","water")]
        public void SaltBankDampTraceDiffersFromDryAndLeavesChargeVisible(string bp,string liquid)
        {
            AtOilCut();
            Add("Grass");
            var owner=Add(bp);
            owner.GetPart<LiquidPoolPart>().Volume=0;
            using var paint=new Paint(world,zone);paint.Step();
            var damp=paint.At(X,Y);
            Assert.True(PeatArt(damp));
            Assert.Null(paint.Mark,"No blue fallback over empty mud.");
            Assert.True(zone.TileState.RemoveCoating(X,Y,liquid));
            paint.Dirty(X,Y);paint.Step();
            Assert.True(PeatArt(paint.At(X,Y)));
            Assert.AreNotSame(damp,paint.At(X,Y));
            zone.TileState.WriteCoating(X,Y,liquid,4);
            zone.TileState.AddCharge(X,Y,3);
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(damp,paint.At(X,Y));
            Assert.NotNull(paint.Mark);
            Assert.True(zone.TileState.HasCoating(X,Y,liquid));
        }
    }
}

using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test] public void PeatCutsShowFiveVisibleWoundsAndClearTheGap()
        {
            zone=Attach(OrdinaryAddress(Formation.PeatCuts));
            Add("Grass");
            var bank=Add("PeatBank");
            var hp=bank.GetPart<DestructiblePart>();
            using var paint=new Paint(world,zone);
            paint.Step();
            var intact=paint.At(X,Y);
            Assert.True(PeatArt(intact));
            var stages=new System.Collections.Generic.HashSet<object>{intact};
            foreach (int left in new[]{9,7,5,2,1})
            {
                hp.HP=left;
                paint.Dirty(X,Y); paint.Step();
                var next=paint.At(X,Y);
                Assert.True(PeatArt(next));
                Assert.True(stages.Add(next),"reused damage stage at "+left);
                paint.Dirty(X,Y); paint.Step();
                Assert.AreSame(next,paint.At(X,Y));
                Assert.True(zone.GetCell(X,Y).BlocksMovement());
            }
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y); paint.Step();
            var memory=FogCell(paint);
            hp.HP=hp.MaxHP;
            paint.Dirty(X,Y); paint.Step();
            CollectionAssert.AreEqual(memory,FogCell(paint));
            zone.GetCell(X,Y).Explored=false;
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.At(X,Y));
            zone.GetCell(X,Y).IsVisible=zone.GetCell(X,Y).Explored=true;
            Assert.True(zone.RemoveEntity(bank));
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.At(X,Y));
            Assert.False(zone.GetCell(X,Y).BlocksMovement());
        }
    }
}

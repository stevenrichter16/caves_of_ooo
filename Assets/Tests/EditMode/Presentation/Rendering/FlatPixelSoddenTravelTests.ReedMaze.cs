using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test] public void ReedMazePlumesReuseTilesAndReleaseTheBank()
        {
            int columns = MarshIndex("Width") / 16;
            int previousRows=(MarshIndex("FootpathEnd")+columns-1)/columns;
            Assert.LessOrEqual(MarshIndex("ReedEnd"),previousRows*columns,"Keep the existing sheet size.");
            zone=Attach(OrdinaryAddress(Formation.ReedMaze));
            Add("Grass");
            var rush=Add("Reeds");
            using var paint=new Paint(world,zone);
            paint.Step();
            var old=paint.At(X,Y);
            rush.SetIntProperty(SoddenCompositionPlan.ReedFormKey,1);
            paint.Dirty(X,Y); paint.Step();
            var tall=paint.At(X,Y);
            Assert.AreNotSame(old,tall);
            Assert.True(PeatArt(tall));
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(tall,paint.At(X,Y));
            rush.SetIntProperty(SoddenCompositionPlan.ReedFormKey,2);
            paint.Dirty(X,Y); paint.Step();
            var low=paint.At(X,Y);
            Assert.AreNotSame(old,low);
            Assert.AreNotSame(tall,low);
            Assert.True(PeatArt(low));
            zone.GetCell(X,Y).IsVisible=false;
            zone.GetCell(X,Y).Explored=false;
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.At(X,Y));
            zone.GetCell(X,Y).Explored=zone.GetCell(X,Y).IsVisible=true;
            Assert.True(zone.RemoveEntity(rush));
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.At(X,Y));
        }
    }
}

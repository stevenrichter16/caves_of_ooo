using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void MycelialPulseRequiresTwoVisibleLivingEndsAndUninterruptedGround()
        {
            zone = Attach("Overworld.6.5.0");
            Add("MycelialColumn");
            var stem = Add("MycelialColumn",X+3,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var air = (RegionalAtmosphere)Read(paint.Renderer,"_atmosphere");
            int Links()
            {
                air.Present(zone,9010,1,true);
                return ((System.Collections.IList)Read(air,"runners")).Count;
            }
            Assert.AreEqual(1,Links());
            var middle = zone.GetCell(X+1,Y);
            middle.IsVisible = false;
            Assert.Zero(Links());
            middle.IsVisible = true;
            Assert.AreEqual(1,Links());
            var power = stem.GetPart<LightSourcePart>();
            power.Enabled = false;
            Assert.Zero(Links());
            power.Enabled = true;
            Assert.AreEqual(1,Links());
            Add("StoneWall",X+1,Y);
            Assert.Zero(Links());
        }
    }
}

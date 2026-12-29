using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("PrickleBrowGecko", "Bristle")]
        [TestCase("PrickleBrowGecko", "Emerge")]
        [TestCase("SimaSteward", "Flare")]
        [TestCase("PaleStalker", "Listen")]
        [TestCase("ReedbackGrazer", "Graze")]
        [TestCase("Furrowstalker", "Tear")]
        public void WildlifeMotionUsesTheVisibleBodyAndSettlesBetweenTurns(string name,string action)
        {
            zone = Attach("Overworld.11.3.0");
            Add("Grass");
            var actor = Add(name);
            var source = Add(action == "Graze" ? "RipeCropRow" : action == "Tear" ? "RawMeat" : "Player", X+1,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            // The rendering fixture explicitly manages its inactive scene.
            typeof(EnvironmentSpriteRenderer).GetMethod("OnEnable",I).Invoke(env,null);
            var original = paint.At(X,Y);
            Assert.NotNull(original,name);
            var texture = original.sprite.texture;
            uint revision = texture.updateCount;
            int clock = WorldClock.CurrentTick,version = zone.EntityVersion;
            void Advance(float dt, int step)
            {
                typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceWildlife",I).Invoke(env,new object[]{dt});
                typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceStaticAfflictions",I).Invoke(env,new object[]{step});
            }
            if (action == "Listen") actor.GetPart<HuntsBySoundPart>().Hear(source,false);
            else if (action is "Graze" or "Tear") EntityVisualHooks.EmitInteraction(actor,source,zone);
            else EntityVisualHooks.EmitWildlife(actor,zone,System.Enum.Parse<WildlifeGesture>(action),source);
            Advance(.22f,101);
            var response = paint.At(X,Y);
            Assert.AreNotSame(original,response);
            Assert.AreEqual("Wildlife pose",response.sprite.texture.name);
            Advance(.12f,102);
            zone.GetCell(X,Y).IsVisible = false;
            Advance(.1f,103);
            zone.GetCell(X,Y).IsVisible = true;
            Advance(.1f,104);
            Assert.AreSame(original,paint.At(X,Y),"A hidden actor must not replay a stale action.");
            EntityVisualHooks.EmitWildlife(actor,zone,System.Enum.Parse<WildlifeGesture>(action),source);
            Advance(.22f,105);
            Assert.AreNotSame(original,paint.At(X,Y));
            Advance(.9f,106);
            Assert.AreSame(original,paint.At(X,Y));
            Assert.AreEqual(revision,texture.updateCount);
            Assert.AreEqual(clock,WorldClock.CurrentTick);
            Assert.AreEqual(version,zone.EntityVersion);
        }
    }
}

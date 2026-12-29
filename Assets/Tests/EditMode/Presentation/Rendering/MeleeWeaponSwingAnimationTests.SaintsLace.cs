using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        static Mesh LaceMesh(MeleeFixture f,string layer)
            => f.Actors.transform.Find("Saint's Lace • "+layer).GetComponent<MeshFilter>().sharedMesh;

        [TestCase(false,false)]
        [TestCase(false,true)]
        [TestCase(true,false)]
        public void SaintsLaceWaitsForTheFatalBladeOrEchoBeforeFolding(bool echo,bool lastFan)
        {
            using var f=new MeleeFixture();
            var blade=ToolFieldGuide.ResolveMeleeWeapon(f.EquipWeapon("LongSword"));
            var hit=f.SpawnFoe(9,9);
            var wearer=echo ? f.SpawnFoe(11,9) : hit;
            var at=f.Zone.GetEntityCell(wearer);
            wearer.GetStat("Hitpoints").BaseValue=1;
            f.Tick(.02f);
            if (echo) Assert.True(SharedWoundEffect.TryLink(f.Player,hit,f.Zone));
            Assert.True(wearer.ApplyEffect(new SaintsLaceEffect(),wearer,f.Zone));
            f.Tick(1.3f);
            if (lastFan)
            {
                for (int i=0; i<3; i++) CombatSystem.ApplyDamage(wearer,1,f.Player,f.Zone);
                f.Tick(.1f);
                f.Tick(.9f);
                Assert.AreEqual(1,wearer.GetEffect<SaintsLaceEffect>().Remaining);
            }
            int tick=WorldClock.CurrentTick;
            var fans=LaceMesh(f,"fans");
            var stitches=LaceMesh(f,"stitches");
            // An intact fan has one pearl. The extra pixel that glints on
            // its tip comes and goes even while the ward is untouched.
            int Pearls() => fans.colors32.Count(c=>c.Equals(WeatherPixels.Ink(0xfffee5,1)))/4;
            int full=lastFan ? 1 : 4;
            Assert.AreEqual(full,Pearls());
            EntityVisualHooks.EmitAttack(f.Player,hit,f.Zone);
            CombatSystem.ApplyDamage(hit,19,f.Player,f.Zone);
            Assert.IsNull(f.Zone.GetEntityCell(wearer));
            f.Tick(SecondsAt(blade,blade.Contact)-.01f);
            Assert.True(f.Actors.WaitingForVisibleContact(wearer,at));
            Assert.AreEqual(full,Pearls());
            f.Tick(.02f);
            if (echo)
            {
                f.Tick(.16f);
                Assert.True(f.Actors.WaitingForVisibleContact(wearer,at));
                Assert.AreEqual(full,Pearls());
                f.Tick(.2f);
            }
            Assert.False(f.Actors.WaitingForVisibleContact(wearer,at));
            f.Tick(.24f);
            Assert.Positive(stitches.vertexCount);
            if (!lastFan)
            {
                Assert.Positive(fans.vertexCount);
                Assert.Less(fans.vertices.Max(v=>v.x),at.X+1.5f,"the intact fans close around the wound");
            }
            f.Tick(.7f);
            Assert.Zero(fans.vertexCount);
            Assert.Zero(stitches.vertexCount);
            Assert.AreEqual(tick,WorldClock.CurrentTick);
        }

        [TestCase("fog")]
        [TestCase("replacement")]
        [TestCase("disabled")]
        [TestCase("zone")]
        public void SaintsLaceCannotOutliveAFatalCell(string reason)
        {
            using var f=new MeleeFixture();
            var before=SpellFxSettings.Mode;
            try
            {
                var foe=f.SpawnFoe(9,9);
                var at=f.Zone.GetEntityCell(foe);
                f.Tick(.02f);
                Assert.True(foe.ApplyEffect(new SaintsLaceEffect(),foe,f.Zone));
                f.Tick(1.1f);
                CombatSystem.ApplyDamage(foe,30,f.Player,f.Zone);
                f.Tick(.03f);
                var fans=f.Actors.transform.Find("Saint's Lace • fans").GetComponent<MeshRenderer>();
                var stitches=f.Actors.transform.Find("Saint's Lace • stitches").GetComponent<MeshRenderer>();
                Assert.True(fans.enabled);
                switch (reason)
                {
                    case "fog": at.IsVisible=false; break;
                    case "replacement": f.SpawnFoe(9,9); break;
                    case "disabled": SpellFxSettings.Mode=SpellFxMode.Off; break;
                    case "zone": f.Actors.SetZone(null); break;
                }
                f.Tick(.001f);
                Assert.False(fans.enabled);
                Assert.False(stitches.enabled);
                if (reason=="fog")
                {
                    at.IsVisible=true;
                    f.Tick(.1f);
                    Assert.False(fans.enabled);
                }
            }
            finally { SpellFxSettings.Mode=before; }
        }
    }
}

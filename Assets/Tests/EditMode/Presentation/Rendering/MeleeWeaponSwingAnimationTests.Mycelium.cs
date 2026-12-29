using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        static Mesh Weave(MeleeFixture f,string layer="growth")
            => f.Actors.transform.Find("Mycelium • "+layer)?.GetComponent<MeshFilter>().sharedMesh;

        [TestCase("Sporeblade",MyceliumKind.Sporefan,1,0)]
        [TestCase("ShortSword",MyceliumKind.Bloodroot,-1,1)]
        [TestCase("Greatsword",MyceliumKind.ChoirCrown,1,-1)]
        [TestCase("TemperedLongSword",MyceliumKind.FairyRing,0,-1)]
        public void MyceliumStartsAtContactAndFlowersWithoutSpendingTurns(
            string id, MyceliumKind pattern,int dx,int dy)
        {
            using var f = new MeleeFixture();
            var sword=f.EquipWeapon(id);
            if (id!="Sporeblade") Assert.True(MyceliumGraft.TryApply(sword,pattern));
            var weapon=sword.GetPart<MeleeWeaponPart>();
            weapon.HitBonus=40;
            weapon.PenBonus=8;
            var foe=f.SpawnFoe(8+dx,9+dy);
            var hp=foe.GetStat("Hitpoints");
            hp.Max=hp.BaseValue=500;
            var v=ToolFieldGuide.ResolveMeleeWeapon(sword);
            Assert.AreEqual(pattern,v.Mycelium);
            Assert.True(CombatSystem.PerformMeleeAttack(f.Player,foe,f.Zone,new System.Random(6)));
            int after=hp.BaseValue;
            Assert.Less(after,500);
            int tick=WorldClock.CurrentTick;
            f.Tick(SecondsAt(v,v.Contact)-.003f);
            Assert.IsNull(Weave(f));
            f.Tick(.007f);
            Assert.Greater(Weave(f,"spores").vertexCount,0);
            f.Tick(.16f);
            int growing=Weave(f).vertexCount;
            f.Tick(.35f);
            Assert.Greater(Weave(f).vertexCount,growing);
            var vtx=Weave(f).vertices;
            f.Tick(.25f);
            Assert.Greater(Weave(f,"spores").vertexCount,0);
            if (pattern==MyceliumKind.Sporefan)
                Assert.Greater(vtx.Max(p=>p.x),11.5f,"the fan must open beyond the target");
            if (pattern==MyceliumKind.ChoirCrown)
                Assert.Greater(vtx.Max(p=>p.y),(Zone.Height-9)*1.5f+2,"tines above the hood");
            f.Tick(1.8f);
            Assert.False(f.Actors.transform.Find("Mycelium • growth").GetComponent<MeshRenderer>().enabled);
            Assert.False(f.Actors.transform.Find("Mycelium • spores").GetComponent<MeshRenderer>().enabled);
            Assert.AreEqual(tick,WorldClock.CurrentTick);
            Assert.AreEqual(after,hp.BaseValue);
        }

        [Test]
        public void MyceliumUsesOnlyTheHandThatDealtDamage()
        {
            using var f = new MeleeFixture();
            var blade=f.EquipWeapon("Sporeblade");
            var plain=f.Factory.CreateEntity("LongSword");
            var foe=f.SpawnFoe(9,9);
            EntityVisualHooks.EmitAttack(f.Player,foe,f.Zone);
            f.Tick(.35f);
            Assert.IsNull(Weave(f),"miss");
            CombatSystem.ApplyDamage(foe,1,f.Player,f.Zone);
            CombatSystem.ApplyDamageAndGetAmount(foe,new Damage(1),f.Player,f.Zone,strikingWeapon:plain);
            Assert.True(foe.ApplyEffect(new SaintsLaceEffect(),foe,f.Zone));
            CombatSystem.ApplyDamageAndGetAmount(foe,new Damage(2),f.Player,f.Zone,strikingWeapon:blade);
            f.Tick(.4f);
            Assert.IsNull(Weave(f),"periodic loss, other weapon and blocked strike");
        }

        [Test]
        public void MyceliumLungePersistsAtTheLethalContactButNeverBehindFog()
        {
            using var f=new MeleeFixture();
            var sword=f.EquipWeapon("LongSword");
            Assert.True(MyceliumGraft.TryApply(sword,MyceliumKind.FairyRing));
            sword.GetPart<MeleeWeaponPart>().HitBonus=40;
            sword.GetPart<MeleeWeaponPart>().PenBonus=8;
            var foe=f.SpawnFoe(10,9);
            var cell=f.Zone.GetEntityCell(foe);
            foe.GetStat("Hitpoints").BaseValue=1;
            var skills=f.Player.GetPart<SkillsPart>();
            Assert.True(skills.AddSkill(new LongBlades_Lunge(),"test"));
            Assert.True(skills.TryRouteSkillCommand("CommandLunge",f.Zone,new System.Random(6),1,0));
            Assert.IsNull(f.Zone.GetEntityCell(foe));
            f.Tick(.30f);
            Assert.IsNull(Weave(f));
            f.Tick(.14f);
            f.Tick(.5f);
            Assert.Greater(Weave(f).vertexCount,0);
            cell.IsVisible=false;
            f.Tick(.01f);
            Assert.False(f.Actors.transform.Find("Mycelium • growth").GetComponent<MeshRenderer>().enabled);
        }

        [Test]
        public void MyceliumRespectsReducedAndOffWhileAStrikeIsPlaying()
        {
            using var f=new MeleeFixture();
            var mode=SpellFxSettings.Mode;
            try
            {
                SpellFxSettings.Mode=SpellFxMode.Full;
                var sword=f.EquipWeapon("Sporeblade");
                var foe=f.SpawnFoe(9,9);
                CombatSystem.ApplyDamageAndGetAmount(foe,new Damage(2),f.Player,f.Zone,strikingWeapon:sword);
                f.Tick(.01f);
                f.Tick(.42f);
                int full=Weave(f).vertexCount;
                SpellFxSettings.Mode=SpellFxMode.Reduced;
                f.Tick(.05f);
                Assert.That(Weave(f).vertexCount,Is.InRange(1,full-1));
                SpellFxSettings.Mode=SpellFxMode.Off;
                f.Tick(.01f);
                Assert.False(f.Actors.transform.Find("Mycelium • growth").GetComponent<MeshRenderer>().enabled);
                Assert.AreEqual(18,foe.GetStatValue("Hitpoints"));
            }
            finally { SpellFxSettings.Mode=mode; }
        }
    }
}

using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void SameTurnBiteLetsTheActualFistReachItsTargetFirst(bool loseSight)
        {
            using var f=new MeleeFixture();
            var manager=OverworldZoneManager.CreateDetached(f.Factory,65,true);
            var site=new Zone("Overworld.16.13.0");
            manager.SetActiveZone(site);
            for(int y=5;y<13;y++)
            for(int x=5;x<13;x++)
            {
                site.GetCell(x,y).IsVisible=site.GetCell(x,y).Explored=true;
                site.AddEntity(f.Factory.CreateEntity("Sand"),x,y);
            }
            Assert.True(f.Zone.RemoveEntity(f.Player));
            Assert.True(site.AddEntity(f.Player,8,9));
            var striker=f.Factory.CreateEntity("SunStriker");
            Assert.True(site.AddEntity(striker,8,10));
            var foe=site.GetEntityCell(striker);
            var hero=site.GetEntityCell(f.Player);
            f.Renderer.SetZone(site);
            f.Frame();
            var env=ReadField<EnvironmentSpriteRenderer>(f.Renderer,"_envSpriteRenderer");
            Assert.True(env.DrawingOpenFlats);
            void Tick(float seconds)
            {
                f.Tick(seconds);
                typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceDesertStrikes",AnyMember)
                    .Invoke(env,new object[]{seconds});
            }
            // The edit-mode camera fixture starts the animated actor
            // hooks directly. Also start the tile renderer's observers.
            typeof(EnvironmentSpriteRenderer).GetMethod("OnEnable",AnyMember).Invoke(env,null);
            try
            {
                EntityVisualHooks.EmitAttack(f.Player,striker,site);
                EntityVisualHooks.EmitWeaponHit(f.Player,striker,site,NaturalWeaponFactory.Create("DefaultFist"),false);
                EntityVisualHooks.EmitDamage(striker,f.Player,site,1,false);
                Assert.True(f.Actors.IsMeleeSwingActive);
                EntityVisualHooks.EmitAttack(striker,f.Player,site);
                EntityVisualHooks.EmitWeaponHit(striker,f.Player,site,NaturalWeaponFactory.Create("DefaultBite"),false);
                Assert.True(env.WaitingForDesertImpact(f.Player,hero),"Receiver was not listening");
                EntityVisualHooks.EmitDamage(f.Player,striker,site,4,false);
                Assert.True(f.Actors.IsMeleeSwingActive,"Counter erased the player swing");
                var fist=ToolFieldGuide.ResolveMeleeWeapon(null);
                float plant=fist.Duration*fist.Contact;
                Tick(plant-.002f);
                Assert.True(env.WaitingForDesertImpact(f.Player,hero));
                Assert.True(f.Actors.IsMeleeSwingActive);
                Tick(.02f);
                Assert.True(f.Actors.IsMeleeSwingActive);
                Assert.True(env.WaitingForDesertImpact(f.Player,hero));
                Tick(.06f);
                Assert.True(f.Actors.IsMeleeSwingActive,"Keep the existing recoil");
                foe.IsVisible=!loseSight;
                Tick(fist.Duration*.86f-plant-.065f);
                Assert.False(f.Actors.IsMeleeSwingActive);
                Assert.AreEqual(!loseSight,env.WaitingForDesertImpact(f.Player,hero));
                foe.IsVisible=true;
                Tick(.05f);
                Assert.False(env.WaitingForDesertImpact(f.Player,hero));
                Tick(.4f);
                Assert.False(f.Actors.IsMeleeSwingActive);
                Assert.AreEqual(Vector3.zero,f.Body.transform.localPosition);
            }
            finally { typeof(EnvironmentSpriteRenderer).GetMethod("OnDisable",AnyMember).Invoke(env,null); }
        }
    }
}

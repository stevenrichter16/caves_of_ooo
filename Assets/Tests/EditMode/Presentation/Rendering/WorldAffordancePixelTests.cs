using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(-1)] [TestCase(1)]
        public void NearbyCrateKeepsItsSilhouetteWhenTheSidebarOffersOpen(int dx)
        {
            var player=Add("Player");
            Add("Grass",X+dx,Y);
            var box=Add("Crate",X+dx,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            using var control=new WorldAffordanceUiTests.Fixture();
            var input=control.Input;
            var view=paint.Renderer;
            view.PlayerEntity=input.PlayerEntity=player;
            input.CurrentZone=zone;
            input.ZoneRenderer=view;
            typeof(TurnManager).GetProperty("CurrentActor").SetValue(input.TurnManager,player);
            view.SetAffordanceInput(input);
            var env=(EnvironmentSpriteRenderer)Read(view,"_envSpriteRenderer");
            using var cues=new NearbyInteractionCues(control.Root.transform,null,0,env);
            Write(view,"_nearbyCues",cues);
            void Refresh() => typeof(ZoneRenderer).GetMethod("RefreshWorldAffordance",I).Invoke(view,null);
            Refresh();
            var hint=(WorldAffordance)Read(view,"_worldAffordance");
            Assert.AreSame(box,hint.Target);
            Assert.AreEqual("OpenContainer",hint.Command);
            Assert.AreEqual(1,cues.Count);
            var rim=control.Root.GetComponentInChildren<SpriteRenderer>();
            Assert.AreSame(paint.At(X+dx,Y).sprite,rim.sprite);
            Assert.AreEqual("Hidden/CavesOfOoo/NearbyOutline",rim.sharedMaterial.shader.name);
            Assert.IsEmpty(control.Root.GetComponentsInChildren<LineRenderer>());
            Assert.IsEmpty(control.Root.GetComponentsInChildren<Collider>());
            rim.transform.hasChanged=false;
            Refresh();
            Assert.False(rim.transform.hasChanged,"Idle refresh should leave the transform alone");
            control.State("WorldActionMenuOpen");
            Refresh();
            Assert.IsNull(Read(view,"_worldAffordance"));
            Assert.False(rim.enabled);
            control.State("Normal");
            Refresh();
            Assert.True(rim.enabled);
            Assert.AreEqual(1,cues.Count);
            zone.GetCell(X+dx,Y).IsVisible=false;
            Refresh();
            Assert.False(rim.enabled);
            Assert.IsNull(Read(view,"_worldAffordance"));
            view.ClearAffordanceInput(input);
            Write(view,"_nearbyCues",null);
        }
    }
}

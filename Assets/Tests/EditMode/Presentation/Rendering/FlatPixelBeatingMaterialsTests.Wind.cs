using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void TarSheenFollowsOnlyTheSubmittedStockedNativeSeep()
        {
            Add("Sand");
            var tar=Add("TarSeep");
            var oil=tar.GetPart<LiquidPoolPart>();
            var cell=zone.GetCell(X,Y);
            using var paint=new Paint(world,zone);
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            byte Profile()
            {
                paint.Dirty(X,Y);
                paint.Step();
                return ((Color32[])Read(env,"windArt"))[(Zone.Height-1-Y)*Zone.Width+X].g;
            }
            Assert.AreEqual(15,Profile());
            var image=paint.At(X,Y);
            Assert.AreSame(View().ForegroundTile,image);
            Assert.NotNull(paint.Mark);
            cell.IsVisible=false;
            Assert.AreEqual(0,Profile());
            oil.Volume=0;
            Assert.AreEqual(0,Profile());
            cell.IsVisible=true;
            Assert.AreEqual(0,Profile());
            Assert.NotNull(paint.Mark);
            Assert.AreNotSame(image,paint.At(X,Y));
            oil.Volume=1;
            Assert.AreEqual(15,Profile());
            var traveler=Add("Player");
            Assert.AreEqual(0,Profile());
            Assert.AreSame(traveler,View().Owner);
            Assert.True(zone.RemoveEntity(traveler));
            Assert.AreEqual(15,Profile());
            tar.GetPart<RenderPart>().VisualVariant="other";
            Assert.AreEqual(0,Profile());
            Assert.True(zone.RemoveEntity(tar));
            Assert.AreEqual(0,Profile());
            Assert.False(zone.TileState.HasCoating(X,Y,"oil"));
        }

        [Test]
        public void ColdAndExhaustedFireCannotRetainTheWhiteHotCenter()
        {
            Add("Sand");
            var fire=Add("Campfire");
            var thermal=fire.GetPart<ThermalPart>();
            var fuel=fire.GetPart<FuelPart>();
            using var paint=new Paint(world,zone);
            TileAtFire();
            var live=paint.At(X,Y);
            Assert.IsTrue(BeatingRelief.LiveCampfire(fire));
            Assert.NotNull(live);
            Assert.That(live.name,Does.StartWith("Beating "));
            thermal.Temperature=thermal.FlameTemperature-1;
            TileAtFire();
            var spent=paint.At(X,Y);
            Assert.NotNull(spent);
            Assert.AreNotSame(live,spent);
            thermal.Temperature=thermal.FlameTemperature+1;
            fuel.FuelMass=0;
            TileAtFire();
            Assert.AreSame(spent,paint.At(X,Y));
            fuel.FuelMass=1;
            TileAtFire();
            Assert.AreSame(live,paint.At(X,Y));
            zone.GetCell(X,Y).IsVisible=false;
            TileAtFire();
            Assert.AreNotSame(live,paint.At(X,Y));
            zone.GetCell(X,Y).IsVisible=true;
            fire.GetPart<RenderPart>().VisualVariant="elsewhere";
            TileAtFire();
            Assert.AreNotSame(live,paint.At(X,Y));
            void TileAtFire()
            {
                paint.Dirty(X,Y);
                paint.Step();
            }
        }

        [Test]
        public void HotAshFissureRequiresBothAVisibleBedAndLiveHeat()
        {
            Add("Sand");
            var ash=Add("AshBed");
            using var paint=new Paint(world,zone);
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            byte Profile()
            {
                paint.Dirty(X,Y);
                paint.Step();
                return ((Color32[])Read(env,"windArt"))[(Zone.Height-1-Y)*Zone.Width+X].g;
            }
            zone.TileState.AddHeat(X,Y,1);
            Assert.AreEqual(31,Profile());
            Assert.AreSame(View().ForegroundTile,paint.At(X,Y));
            var viewer=Add("Player");
            Assert.AreEqual(0,Profile());
            Assert.True(zone.RemoveEntity(viewer));
            Assert.AreEqual(31,Profile());
            zone.TileState.Clear(X,Y);
            Assert.AreEqual(0,Profile());
            Assert.True(zone.RemoveEntity(ash));
            zone.TileState.AddHeat(X,Y,1);
            Assert.AreEqual(0,Profile());
        }

        [TestCase(true,1)]
        [TestCase(false,0)]
        public void OnePlantBordersBothEndsOfTheStride(bool desert,int carried)
        {
            var traveler=Add("Player");
            var old=Add("DryBrush",X-1,Y);
            var same=Add("DryBrush",X,Y-1);
            var arriving=Add("DryBrush",X+2,Y);
            using var cues=new NearbyInteractionCues(null,null,0);
            void Frame(bool moving)=>cues.RefreshContacts(traveler,zone,zone.GetEntityCell(traveler),moving,desert);
            Frame(false);
            Assert.AreEqual(2,cues.Count);
            Assert.True(zone.MoveEntity(traveler,X+1,Y));
            Frame(true);
            Assert.AreEqual(carried,cues.Count);
            Frame(true);
            Assert.AreEqual(carried,cues.Count);
            Assert.True(zone.RemoveEntity(same));
            Add("DryBrush",X,Y-1);
            Frame(true);
            Assert.Zero(cues.Count,"A different owner at the same coordinates waits for the foot.");
            Frame(false);
            Assert.AreEqual(2,cues.Count);
            zone.GetCell(X,Y-1).IsVisible=false;
            Assert.True(zone.RemoveEntity(arriving));
            Frame(true);
            Assert.Zero(cues.Count,"Sight loss and removal clear immediately.");
            zone.GetCell(X,Y-1).IsVisible=true;
            Frame(true);
            Assert.Zero(cues.Count,"Sight restored mid-stride.");
            Frame(false);
            Assert.AreEqual(1,cues.Count);
            cues.Clear();
            Frame(true);
            Assert.Zero(cues.Count,"A cleared zone never carries a contact.");
            Assert.True(zone.RemoveEntity(old));
        }

        [Test]
        public void FractureHasTwoIndependentFeetAndNoInvisibleDependency()
        {
            zone=Attach("Overworld.0.16.0");
            const int x=63,y=20;
            using var art=new BeatingImprint();
            art.Prepare(zone);
            Assert.AreEqual(0,art.FractureAt(x,y));
            Assert.AreEqual(1,art.FractureAt(x+1,y));
            Add("Sand",x,y);
            Add("Sand",x+1,y);
            var heel=Add("Rock",x,y);
            var sail=Add("Rock",x+1,y);
            using var paint=new Paint(world,zone);
            void Refresh()
            {
                paint.Dirty(x,y);
                paint.Dirty(x+1,y);
                paint.Step();
            }
            Refresh();
            var left=paint.At(x,y);
            var right=paint.At(x+1,y);
            Assert.IsNotNull(left);
            Assert.IsNotNull(right);
            Assert.AreNotSame(left,right);
            Assert.AreSame(left.sprite.texture,right.sprite.texture);
            Assert.AreEqual(left.sprite.rect.x+16,right.sprite.rect.x);
            foreach (var tile in new[]{left,right})
            {
                Assert.AreEqual(new Vector2(16,24),tile.sprite.rect.size);
                Assert.AreEqual(new Vector2(8,12),tile.sprite.pivot);
                Assert.AreEqual(FilterMode.Point,tile.sprite.texture.filterMode);
            }
            zone.GetCell(x,y).IsVisible=false;
            Refresh();
            Assert.AreNotSame(left,paint.At(x,y));
            Assert.AreSame(right,paint.At(x+1,y));
            Assert.True(zone.RemoveEntity(heel));
            Refresh();
            Assert.AreSame(right,paint.At(x+1,y));
            zone.GetCell(x,y).IsVisible=true;
            Refresh();
            Assert.AreNotSame(left,paint.At(x,y));
            Assert.AreSame(right,paint.At(x+1,y));
            sail.GetPart<RenderPart>().VisualVariant="elsewhere";
            Refresh();
            Assert.AreNotSame(right,paint.At(x+1,y));
            art.Prepare(manager.GetZone("Overworld.19.14.0"));
            for(int j=0;j<Zone.Height;j++)
            for(int i=0;i<Zone.Width;i++)
                if(art.FractureAt(i,j)>=0) Assert.Fail("Outside the barrens.");
        }

        [TestCase(2)]
        [TestCase(3)]
        public void NewWindVariantsAreStableAndDoNotRepeatNextDoor(int sets)
        {
            using var art=new BeatingImprint();
            art.Prepare(zone);
            const int size=Zone.Width*Zone.Height;
            int Pick(int x,int y) => sets==2 ? art.RockAt(x,y) : art.BrushAt(x,y);
            var saved=new int[size];
            var heard=new bool[4*sets];
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
            {
                int pick=Pick(x,y);
                saved[y*Zone.Width+x]=pick;
                heard[pick]=true;
                for(int dx=-1;dx<=1;dx++)
                for(int dy=-1;dy<=1;dy++)
                {
                    if((dx==0 && dy==0) || x+dx<0 || x+dx>=Zone.Width || y+dy<0 || y+dy>=Zone.Height)continue;
                    if (pick==Pick(x+dx,y+dy)) Assert.Fail($"Repeated position {x},{y} at {dx},{dy}");
                }
            }
            Assert.That(heard,Is.All.True);
            var other=manager.GetZone("Overworld.0.16.0");
            art.Prepare(other);
            int changed=0;
            for(int i=0;i<size;i++)
                if(saved[i]!=Pick(i%Zone.Width,i/Zone.Width)) changed++;
            Assert.Greater(changed,size/3);
            zone.GetCell(X,Y).IsVisible=false;
            art.Prepare(zone);
            for(int i=size-1;i>=0;i--)
                Assert.AreEqual(saved[i],Pick(i%Zone.Width,i/Zone.Width));
        }
    }
}

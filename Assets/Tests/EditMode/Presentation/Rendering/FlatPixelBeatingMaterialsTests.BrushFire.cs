using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        Entity LightBrush()
        {
            zone=manager.GetZone("Overworld.18.15.0");
            manager.SetActiveZone(zone);
            Reveal(zone);
            var dry=zone.GetCell(42,6).Objects.Single(e=>e.BlueprintName=="DryBrush");
            var heat=GameEvent.New("ApplyHeat");
            heat.SetParameter("Joules",(object)FireDose.Attack);
            heat.SetParameter("Zone",(object)zone);
            heat.SetParameter("Radiant",(object)false);
            dry.FireEventAndRelease(heat);
            Assert.True(dry.HasEffect<BurningEffect>());
            return dry;
        }

        [Test]
        public void OpenBrushStaysOnItsOwnSheetThroughWindContactAndSightLoss()
        {
            var dry=LightBrush();
            var at=zone.GetEntityCell(dry);
            using var paint=new Paint(world,zone);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            int x=at.X,y=at.Y;
            var pos=new Vector3Int(x,Zone.Height-1-y,0);
            void Update(){paint.Dirty(x,y);paint.Step();}
            int Profile()=>((Color32[])Read(env,"windArt"))[pos.x+Zone.Width*pos.y].g;
            paint.Step();
            Assert.AreEqual(29,Profile());
            var fire=paint.At(x,y);
            var sheet=fire.sprite.texture;
            Assert.AreEqual(FilterMode.Point,sheet.filterMode);
            Assert.AreEqual(27*24,sheet.height);
            var land=(BeatingRelief)Read(env,"_beating");
            var poses=land.FireSheet;
            Assert.AreEqual(32*16,poses.width);
            Assert.AreEqual(6*24,poses.height);
            Assert.False(poses.isReadable);
            Assert.AreEqual(FilterMode.Point,poses.filterMode);
            uint baked=poses.updateCount;
            int updates=(int)sheet.updateCount;
            var gust=new Vector2(-.8f,.6f);
            env.ObserveWind(zone,gust,false,65,2f);
            for(int i=0;i<240;i++)env.WindFrame(i/24f+2);
            Assert.AreSame(fire,paint.At(x,y));
            Assert.AreEqual(updates,sheet.updateCount);
            Assert.AreEqual(baked,poses.updateCount);
            Assert.AreSame(poses,((Material)Read(Read(env,"plantWind"),"material")).GetTexture("_ForestBed"));
            at.IsVisible=false;
            Update();
            Assert.AreNotEqual(29,Profile());
            Assert.AreNotSame(fire,paint.At(x,y));
            at.IsVisible=true;
            Update();
            Assert.AreSame(fire,paint.At(x,y));
            var player=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player,x,y));
            Update();
            Assert.AreEqual(28,Profile());
            var back=(Tilemap)Read(env,"undergrowth");
            var front=(Tilemap)Read(env,"lowLeaves");
            Assert.AreSame(fire,back.GetTile(pos));
            Assert.AreSame(fire,front.GetTile(pos));
            foreach(var layer in new[]{"groundTips","groundBrush"})
                Assert.AreSame(poses,((Material)Read(Read(env,layer),"material")).GetTexture("_ForestBed"));
            DestructionSystem.Damage(dry,2,null,zone);
            Update();
            var low=back.GetTile<Tile>(pos);
            Assert.AreNotSame(fire,low);
            Assert.AreSame(sheet,low.sprite.texture);
            Assert.AreSame(low,front.GetTile(pos));
            at.IsVisible=false;
            Update();
            Assert.IsNull(front.GetTile(pos));
            Assert.IsNull(back.GetTile(pos));
            at.IsVisible=true;
            Update();
            Assert.AreSame(low,back.GetTile(pos));
            DestructionSystem.Destroy(dry,null,zone,"burnt");
            Update();
            Assert.IsNull(front.GetTile(pos));
            Assert.IsNull(back.GetTile(pos));
            Assert.AreNotEqual(28,Profile());
            Assert.True(zone.RemoveEntity(player));
            Update();
            Assert.AreNotSame(low,paint.At(x,y));
            Assert.AreEqual(updates,sheet.updateCount);
        }

        [TestCase(SpellFxMode.Full)]
        [TestCase(SpellFxMode.Reduced)]
        [TestCase(SpellFxMode.Off)]
        public void OpenBrushOwnsItsOwnAuraWithoutReplacingUnrelatedFire(SpellFxMode mode)
        {
            var prior=SpellFxSettings.Mode;
            var dry=LightBrush();
            var tileHost=new GameObject("fire feedback",typeof(Tilemap));
            var map=tileHost.GetComponent<Tilemap>();
            var ink=new AsciiFxRenderer(map){CompactReadouts=true};
            try
            {
                SpellFxSettings.Mode=mode;
                var pos=new Vector3Int(42,Zone.Height-1-6,0);
                ink.SetZone(zone);
                void Signal(AsciiFxRequestType kind)=>ink.AcceptRequest(new AsciiFxRequest
                    {Type=kind,Anchor=dry,Zone=zone,Theme=AsciiFxTheme.Fire});
                Signal(AsciiFxRequestType.AuraStart);
                for(int i=0;i<60;i++)ink.Update(.05f);
                Assert.AreEqual(1,ink.ActiveAuraCount);
                Assert.Zero(ink.ActiveParticleCount);
                Assert.False(map.HasTile(pos));
                ink.CompactReadouts=false;
                int peak=0;
                for(int i=0;i<24;i++)
                {
                    ink.Update(.025f);
                    peak=System.Math.Max(peak,ink.ActiveParticleCount);
                }
                if(mode==SpellFxMode.Off)Assert.True(map.HasTile(pos));
                else Assert.Greater(peak,0);
                Signal(AsciiFxRequestType.AuraStop);
                Assert.Zero(ink.ActiveAuraCount);
            }
            finally
            {
                ink.SetZone(null);
                Object.DestroyImmediate(tileHost);
                SpellFxSettings.Mode=prior;
            }
        }

        [Test]
        public void OpenBrushWithoutALiveFlameKeepsOnlyItsOrdinarySheet()
        {
            using var land=new BeatingRelief(null);
            Assert.IsNull(land.FireSheet);
        }

        [Test]
        public void OpenBrushKeepsEachFrameInsideTheSameRootAndLeavesHeadroom()
        {
            var art=new BeatingForms();
            for(int hp=0;hp<4;hp++)
            for(int wind=-1;wind<=1;wind++)
            for(int frame=0;frame<BeatingForms.FirePoses;frame++)
            {
                art.BrushFire(hp,frame,wind);
                Assert.AreNotEqual(0,art.Pixels[20*16+6]);
                for(int y=14;y<=18;y++)
                    Assert.True(art.Pixels[y*16+6]==0xfff2a4 || art.Pixels[y*16+7]==0xfff2a4 ||
                                art.Pixels[y*16+8]==0xfff2a4,"Pale core broke");
                for(int i=0;i<16;i++)Assert.Zero(art.Pixels[22*16+i]);
            }
        }
    }
}

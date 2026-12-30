using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void OnlyTheCanonicalLivingGuardShowsItsHelmetAndBlade()
        {
            Add("Sand");
            var actor=Add("SkeletalSentry");
            var head=actor.GetPart<Body>().GetPartByType("Head");
            var render=actor.GetPart<RenderPart>();
            Assert.AreEqual("IronHelmet",head.Equipped?.BlueprintName);
            Assert.AreEqual("BoneBlade",actor.GetProperty("NaturalWeapon"));
            Assert.True(View().NativeForeground);
            using var paint=new Paint(world,zone);
            Tile Body()
            {
                paint.Dirty(X,Y);
                paint.Step();
                return paint.At(X,Y);
            }
            render.VisualFacing=EntityVisualFacing.East;
            var east=Body();
            Assert.AreEqual("The Beating",east.sprite.texture.name);
            Assert.AreEqual(new Vector2(16,24),east.sprite.rect.size);
            Assert.AreEqual(FilterMode.Point,east.sprite.texture.filterMode);
            render.VisualFacing=EntityVisualFacing.West;
            var west=Body();
            Assert.AreNotSame(east,west);
            Assert.True(actor.GetPart<InventoryPart>().UnequipFromBodyPart(head));
            var bare=Body();
            Assert.AreNotSame(west,bare);
            Assert.AreSame(west.sprite.texture,bare.sprite.texture);
            zone.GetCell(X,Y).IsVisible=false;
            Assert.IsNull(Body());
            zone.GetCell(X,Y).IsVisible=true;
            Assert.AreSame(bare,Body());
            render.VisualVariant="unique";
            Assert.AreNotSame(bare,Body());
            render.VisualVariant=null;
            Assert.AreSame(bare,Body());
            Assert.True(zone.RemoveEntity(actor));
            Assert.IsNull(Body());
        }

        [TestCase(1,0)]
        [TestCase(-1,0)]
        [TestCase(0,-1)]
        [TestCase(0,1)]
        [TestCase(-1,-1)]
        [TestCase(1,-1)]
        [TestCase(-1,1)]
        [TestCase(1,1)]
        public void BoneCutBorrowsOnlyTheRevealedBladeAndReleasesTheRealBody(int dx,int dy)
            => CheckDesertStrike(dx,dy,"SkeletalSentry");

        [TestCase(1,0)]
        [TestCase(-1,0)]
        [TestCase(0,-1)]
        [TestCase(0,1)]
        [TestCase(-1,-1)]
        [TestCase(1,-1)]
        [TestCase(-1,1)]
        [TestCase(1,1)]
        public void StingFrameYieldsToTheRealScorpionAndReleasesTheIdle(int dx,int dy)
            => CheckDesertStrike(dx,dy,"Scorpion");

        void CheckDesertStrike(int dx,int dy,string owner)
        {
            Add("Sand");
            Add("Sand",X+dx,Y+dy);
            var actor=Add(owner);
            var weapon=CavesOfOoo.Core.Anatomy.NaturalWeaponFactory.Create(actor.GetProperty("NaturalWeapon"));
            var traveler=Add("Player",X+dx,Y+dy);
            var from=zone.GetCell(X,Y);
            var to=zone.GetCell(X+dx,Y+dy);
            var elbow=zone.GetCell(X+dx,Y);
            var opposite=zone.GetCell(X,Y+dy);
            elbow.IsVisible=elbow.Explored=opposite.IsVisible=opposite.Explored=true;
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var renderer=typeof(EnvironmentSpriteRenderer);
            var old=EntityVisualHooks.AttackCallback;
            var confirmations=EntityVisualHooks.WeaponHitCallback;
            renderer.GetMethod("OnEnable",I).Invoke(env,null);
            var idle=paint.At(X,Y);
            Tile Tick(float dt)
            {
                renderer.GetMethod("AdvanceDesertStrikes",I).Invoke(env,new object[] {dt});
                Write(env,"_lastAfflictionStep",-1);
                renderer.GetMethod("AdvanceStaticAfflictions",I).Invoke(env,new object[]{3});
                return paint.At(X,Y);
            }
            Tile Strike()
            {
                EntityVisualHooks.EmitAttack(actor,traveler,zone);
                return Tick(.01f);
            }
            var low=Strike();
            Assert.AreNotSame(idle,low);
            Assert.AreEqual(FilterMode.Point,low.sprite.texture.filterMode);
            Assert.AreEqual(16,low.sprite.pixelsPerUnit);
            Assert.AreEqual(new Vector2(16,24),low.sprite.pivot);
            Assert.IsTrue(env.DesertStroke(low.sprite));
            Assert.IsFalse(env.DesertStroke(idle.sprite));
            var reach=Tick(.043f);
            Assert.AreNotSame(low,reach);
            Assert.AreSame(low.sprite.texture,reach.sprite.texture);
            Assert.AreSame(idle.sprite,env.DisclosedBody(actor,from));
            paint.Dirty(X,Y);
            paint.Step();
            Assert.AreSame(reach,paint.At(X,Y));
            paint.Renderer.Paused=true;
            Assert.AreSame(reach,Tick(.1f));
            paint.Renderer.Paused=false;
            var high=Tick(.044f);
            Assert.AreNotSame(reach,high);
            var recover=Tick(.05f);
            Assert.AreNotSame(high,recover);
            Assert.AreNotSame(idle,recover);
            Assert.AreSame(idle,Tick(.06f));
            EntityVisualHooks.EmitAttack(actor,traveler,zone);
            EntityVisualHooks.EmitWeaponHit(traveler,actor,zone,weapon,false);
            Assert.AreSame(low,Tick(.01f));
            EntityVisualHooks.EmitWeaponHit(actor,traveler,zone,weapon,false);
            Assert.AreSame(reach,Tick(.043f),"A delayed or reversed hit cannot replace a checked cut.");
            EntityVisualHooks.EmitAttack(actor,traveler,zone);
            EntityVisualHooks.EmitWeaponHit(actor,traveler,zone,weapon,false);
            Assert.AreSame(low,Tick(.01f));
            var drawn=Tick(.043f);
            Assert.AreNotSame(reach,drawn);
            Assert.AreSame(reach.sprite.texture,drawn.sprite.texture);
            Assert.AreSame(idle,Tick(.2f));
            Assert.AreSame(low,Strike());
            to.IsVisible=false;
            Assert.AreSame(idle,Tick(.01f));
            Assert.AreSame(idle,Strike());
            to.IsVisible=true;
            Assert.AreSame(idle,Tick(.04f));
            if(dx!=0 && dy!=0)
            {
                elbow.IsVisible=false;
                Assert.AreSame(idle,Strike());
                elbow.IsVisible=true;
                opposite.IsVisible=false;
                Assert.AreSame(idle,Strike());
                opposite.IsVisible=true;
            }
            Assert.AreSame(low,Strike());
            Assert.True(zone.RemoveEntity(traveler));
            Assert.AreSame(idle,Tick(.02f));
            renderer.GetMethod("OnDisable",I).Invoke(env,null);
            Assert.AreEqual(old,EntityVisualHooks.AttackCallback);
            Assert.AreEqual(confirmations,EntityVisualHooks.WeaponHitCallback);
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void DiagonalGuardLeavesRoomForBladeBleedAndTheTick(int side)
        {
            var player=Add("Player");
            var cell=zone.GetCell(X,Y);
            Add("SkeletalSentry",X+side,Y-1);
            Add("SkeletalSentry",X+side,Y+1);
            var grid=new GameObject("Beating combat",typeof(Grid));
            var layer=new GameObject("Notices",typeof(Tilemap),typeof(TilemapRenderer));
            layer.transform.SetParent(grid.transform,false);
            var map=layer.GetComponent<Tilemap>();
            var fx=new AsciiFxRenderer(map);
            var mode=SpellFxSettings.Mode;
            try
            {
                AsciiFxBus.Clear();
                SpellFxSettings.Mode=SpellFxMode.Full;
                fx.SetZone(zone);
                fx.CompactReadouts=true;
                bool waiting=true;
                fx.WaitingForContact=(target,at)=>target==player && at==cell && waiting;
                AsciiFxBus.EmitFloatingNumber(zone,player,12,"&R");
                Assert.True(player.ForceApplyEffect(new BleedingEffect(),null,zone));
                AsciiFxBus.EmitFloatingNumber(zone,player,1,"&R");
                fx.Update(0);
                Assert.AreEqual(0,map.GetUsedTilesCount());
                waiting=false;
                fx.Update(.02f);
                Vector3Int At(int x,int dy)=>new Vector3Int(x,Zone.Height-1-Y+dy,0);
                Tile ReadLabel(int dy)
                {
                    for(int x=X-3;x<=X+3;x++)
                    {
                        var t=map.GetTile<Tile>(At(x,dy));
                        if(t!=null)return t;
                    }
                    return null;
                }
                Assert.AreEqual("12",ReadLabel(1)?.name);
                Assert.AreEqual("Bleeding",ReadLabel(2)?.name);
                Assert.AreEqual("1",ReadLabel(3)?.name);
                Assert.False(fx.HasReadoutAt(zone,X+side,Y-1));
                for(int i=1;i<=3;i++)Assert.True(fx.HasReadoutAt(zone,X,Y-i));
                Assert.True(player.GetPart<StatusEffectsPart>().RemoveEffect<BleedingEffect>());
                fx.Update(.02f);
                Assert.AreEqual("12",ReadLabel(1)?.name);
                Assert.IsNull(ReadLabel(2));
                Assert.AreEqual("1",ReadLabel(3)?.name);
                cell.IsVisible=false;
                fx.Update(0);
                Assert.AreEqual(0,map.GetUsedTilesCount());
                cell.IsVisible=true;
                fx.Update(.02f);
                Assert.AreEqual(0,map.GetUsedTilesCount());
                Assert.False(fx.HasBlockingFx);

                // A new periodic loss just before the old digits expire.
                AsciiFxBus.EmitFloatingNumber(zone,player,2,"&R");
                AsciiFxBus.EmitEventText(zone,player,"Poisoned","&R");
                AsciiFxBus.EmitFloatingNumber(zone,player,3,"&R");
                fx.Update(.46f);
                Assert.AreEqual("2",ReadLabel(1)?.name);
                Assert.AreEqual("Poisoned",ReadLabel(2)?.name);
                Assert.AreEqual("3",ReadLabel(3)?.name);
                AsciiFxBus.EmitFloatingNumber(zone,player,4,"&R");
                fx.Update(.02f);
                Assert.AreEqual("2",ReadLabel(1)?.name);
                cell.IsVisible=side>0;
                fx.Update(.08f);
                cell.IsVisible=true;
                fx.Update(.06f);
                Assert.AreEqual(side>0?"4":null,ReadLabel(1)?.name);
                Assert.IsNull(ReadLabel(3));
                Assert.False(fx.HasBlockingFx);
                fx.Update(1.5f);

                void Venom(AsciiFxRequestType type)=>fx.AcceptRequest(new AsciiFxRequest {
                    Type=type, Theme=AsciiFxTheme.Poison, Zone=zone,Anchor=player });
                Venom(AsciiFxRequestType.AuraStart);
                SpellFxSettings.Mode=SpellFxMode.Off;
                fx.Update(0);
                Assert.AreEqual("Venom",map.GetTile(At(X,0))?.name);
                Assert.AreEqual(1,map.GetUsedTilesCount());
                cell.IsVisible=false;
                fx.Update(0);
                Assert.IsNull(map.GetTile(At(X,0)));
                cell.IsVisible=true;
                SpellFxSettings.Mode=SpellFxMode.Full;
                for(int i=0;i<10;i++) fx.Update(.021f);
                Assert.AreEqual("Venom",map.GetTile(At(X,0))?.name);
                Assert.AreEqual(1,map.GetUsedTilesCount());
                Venom(AsciiFxRequestType.AuraStop);
                fx.Update(0);
                Assert.AreEqual(0,map.GetUsedTilesCount());
                Assert.False(fx.HasBlockingFx);
            }
            finally
            {
                fx.ClearAll();
                fx.CompactReadouts=false;
                Object.DestroyImmediate(grid);
                SpellFxSettings.Mode=mode;
                AsciiFxBus.Clear();
            }
        }

        [Test]
        public void AVisibleMissClearsTheHoodAndLeavesTheLegacyDashAlone()
        {
            var grid=new GameObject("Beating miss",typeof(Grid));
            grid.GetComponent<Grid>().cellSize=new Vector3(1,1.5f,0);
            var plane=new GameObject("Readouts",typeof(Tilemap),typeof(TilemapRenderer));
            plane.transform.SetParent(grid.transform,false);
            var map=plane.GetComponent<Tilemap>();
            var renderer=new AsciiFxRenderer(map);
            var pos=new Vector3Int(X,Zone.Height-1-Y);
            try
            {
                Matrix4x4 Show(Zone here,bool compact,string color)
                {
                    renderer.SetZone(here);
                    renderer.CompactReadouts=compact;
                    renderer.AcceptRequest(new AsciiFxRequest
                    {
                        Zone=here, Type=AsciiFxRequestType.Particle, X=X, Y=Y, Glyph='-', ColorString=color, Lifetime=.15f
                    });
                    renderer.Update(0);
                    Assert.IsNotNull(map.GetTile(pos));
                    return map.GetTransformMatrix(pos);
                }
                Assert.AreEqual(Matrix4x4.identity,Show(zone,false,"&y"));
                Assert.AreEqual(Matrix4x4.identity,Show(zone,true,"&R"));
                var far=new Zone("Distant");
                far.GetCell(X,Y).Explored=far.GetCell(X,Y).IsVisible=true;
                Assert.AreEqual(Matrix4x4.identity,Show(far,true,"&y"));
                var legacy=map.GetTile(pos);
                Assert.AreEqual(Matrix4x4.identity,Show(zone,true,"&y"));
                var mark=map.GetTile<Tile>(pos);
                Assert.AreNotSame(legacy,mark);
                var sprite=mark.sprite;
                int y=(int)sprite.rect.y;
                for(int i=0;i<24;i++)
                for(int j=0;j<16;j++)
                {
                    var p=sprite.texture.GetPixel(j,y+i);
                    bool ink=i>=21 && j>=9;
                    Assert.AreEqual(ink?1f:0f,p.a);
                    if(ink) Assert.AreEqual(i==22 && j>9 && j<15,p.r>.5f);
                }
                Assert.AreEqual(FilterMode.Point,sprite.texture.filterMode);
                Assert.IsFalse(renderer.HasBlockingFx);
                zone.GetCell(X,Y).IsVisible=false;
                renderer.Update(.02f);
                Assert.IsNull(map.GetTile(pos));
                zone.GetCell(X,Y).IsVisible=true;
                renderer.Update(.2f);
                Assert.IsNull(map.GetTile(pos));
            }
            finally
            {
                renderer.CompactReadouts=false;
                Object.DestroyImmediate(grid);
            }
        }
    }
}

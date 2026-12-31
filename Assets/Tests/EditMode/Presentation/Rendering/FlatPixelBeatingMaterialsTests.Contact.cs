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

        [TestCase(1,0)]
        [TestCase(-1,0)]
        [TestCase(0,-1)]
        [TestCase(0,1)]
        [TestCase(-1,-1)]
        [TestCase(1,-1)]
        [TestCase(-1,1)]
        [TestCase(1,1)]
        public void BiteFrameRestoresTheSharedBodyAndRespectsHiddenCorners(int dx,int dy)
            => CheckDesertStrike(dx,dy,"BrittleHound");

        [TestCase(1,0)]
        [TestCase(-1,0)]
        [TestCase(0,-1)]
        [TestCase(0,1)]
        [TestCase(-1,-1)]
        [TestCase(1,-1)]
        [TestCase(-1,1)]
        [TestCase(1,1)]
        public void SunStrikerShowsOnlyItsOwnBiteOnDisclosedGround(int dx,int dy)
            => CheckDesertStrike(dx,dy,"SunStriker");

        [TestCase("SunStriker",true)]
        [TestCase("SunStriker",false)]
        [TestCase("BrittleHound",true)]
        [TestCase("Scorpion",true)]
        [TestCase("BrittleHound",false)]
        [TestCase("Scorpion",false)]
        public void LandingStrokeMeetsThePlayerOnPlantAndYieldsToSightLoss(string owner,bool hit)
        {
            for(int x=X-1;x<=X+1;x++) Add("Sand",x,Y);
            var actor=Add(owner,X-1,Y);
            var target=Add("Player",X+1,Y);
            var cell=zone.GetEntityCell(target);
            var weapon=CavesOfOoo.Core.Anatomy.NaturalWeaponFactory.Create(actor.GetProperty("NaturalWeapon"));
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var renderer=typeof(EnvironmentSpriteRenderer);
            renderer.GetMethod("OnEnable",I).Invoke(env,null);
            try
            {
                Assert.True(zone.MoveEntity(actor,X,Y));
                env.MoveTileActor(actor,zone,X-1,Y,X,Y,false);
                paint.Dirty(X-1,Y);
                paint.Dirty(X,Y);
                paint.Step();
                Tile At(float time, float delta)
                {
                    Write(env,"_walkClock",time);
                    renderer.GetMethod("AdvanceDesertStrikes",I).Invoke(env,new object[]{delta});
                    Write(env,"_lastAfflictionStep",-1);
                    renderer.GetMethod("AdvanceStaticAfflictions",I).Invoke(env,new object[]{3});
                    Write(env,"_bodyFrame",Time.frameCount);
                    return paint.At(X,Y);
                }
                void Emit()
                {
                    EntityVisualHooks.EmitAttack(actor,target,zone);
                    if(hit)EntityVisualHooks.EmitWeaponHit(actor,target,zone,weapon,false);
                }
                Emit();
                bool twice=owner is "BrittleHound" or "SunStriker";
                if(twice)Emit();
                Assert.False(env.DesertStroke(At(.012f,.012f).sprite),"Keep walking until the last half cell.");
                Assert.AreEqual(hit,env.WaitingForDesertImpact(target,cell));
                Assert.AreEqual(!hit,env.WaitingForDesertMiss(X+1,Y));
                Assert.False(env.WaitingForDesertMiss(X,Y));
                var low=At(.100f,.088f);
                Assert.True(env.DesertStroke(low.sprite));
                Assert.AreEqual(hit,env.WaitingForDesertImpact(target,cell));
                var jaw=At(.141f,.041f);
                Assert.AreNotSame(low,jaw);
                Assert.True(env.DesertStroke(jaw.sprite));
                Assert.False(env.WaitingForDesertImpact(target,cell));
                Assert.False(env.WaitingForDesertMiss(X+1,Y));
                if(twice)
                {
                    Assert.AreSame(low,At(.221f,.08f));
                    Assert.AreSame(jaw,At(.261f,.04f));
                }
                cell.IsVisible=false;
                Assert.False(env.DesertStroke(At(.271f,.01f).sprite));
                cell.IsVisible=true;
                Assert.False(env.DesertStroke(At(.281f,.01f).sprite));
                Assert.False(env.WaitingForDesertImpact(target,cell));
            }
            finally { renderer.GetMethod("OnDisable",I).Invoke(env,null); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GlassFangsHoldOnlyTheirOwnImpactsUntilContact(bool hide)
        {
            Add("Sand");
            Add("Sand",X+1,Y);
            var actor=Add("BrittleHound");
            var target=Add("Player",X+1,Y);
            var cell=zone.GetEntityCell(target);
            var weapon=CavesOfOoo.Core.Anatomy.NaturalWeaponFactory.Create(actor.GetProperty("NaturalWeapon"));
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var renderer=typeof(EnvironmentSpriteRenderer);
            var volume=WorldAudioSettings.SfxVolume;
            bool paused=AudioListener.pause;
            var clip=AudioClip.Create("fangs",4800,1,48000,false);
            var library=new WorldAudioLibrary();
            library.AddSound(WorldAudioCue.HitNatural,clip,.3f);
            using var audio=new WorldAudioPlayer(env.transform,library);
            renderer.GetMethod("OnEnable",I).Invoke(env,null);
            try
            {
                WorldAudioSettings.SfxVolume=1;
                AudioListener.pause=false;
                var attempt=new WorldAudioCombatAttempt(actor,target,zone,new CavesOfOoo.Core.Point(X+1,Y),
                    WorldAudioCombatFamily.Natural,true);
                var impact=new WorldAudioCombatReceipt(attempt,WorldAudioCue.HitNatural,2);
                var swing=new WorldAudioCombatReceipt(attempt,WorldAudioCue.SwingNatural,0);
                for(int i=0;i<2;i++)
                {
                    EntityVisualHooks.EmitAttack(actor,target,zone);
                    Assert.False(env.QueueDesertImpact(impact,audio,0));
                    EntityVisualHooks.EmitWeaponHit(actor,target,zone,weapon,false);
                    Assert.False(env.QueueDesertImpact(swing,audio,0));
                    Assert.True(env.QueueDesertImpact(impact,audio,0));
                    Assert.False(env.QueueDesertImpact(impact,audio,0));
                }
                void Tick(float dt)
                {
                    audio.Update(dt);
                    renderer.GetMethod("AdvanceDesertStrikes",I).Invoke(env,new object[]{dt});
                }
                Tick(.01f);
                Assert.Zero(audio.AcceptedSoundCount);
                cell.IsVisible=!hide;
                Tick(.04f);
                Assert.AreEqual(hide?0:1,audio.AcceptedSoundCount);
                cell.IsVisible=true;
                Tick(.09f);
                Assert.AreEqual(hide?0:1,audio.AcceptedSoundCount);
                Tick(.04f);
                Assert.AreEqual(hide?0:2,audio.AcceptedSoundCount);
                Tick(.17f);
                Assert.AreEqual(hide?0:2,audio.AcceptedSoundCount);
            }
            finally
            {
                renderer.GetMethod("OnDisable",I).Invoke(env,null);
                WorldAudioSettings.SfxVolume=volume;
                AudioListener.pause=paused;
                Object.DestroyImmediate(clip);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ACheckedBiteNeverReachesTheNeighboringBody(bool striker)
        {
            var study=new BeatingForms(32,48);
            for(int dy=-1;dy<=1;dy++)
            for(int dx=0;dx<=1;dx++)
            {
                if(dx==0 && dy==0)continue;
                for(int phase=1;phase<=2;phase++)
                for(int contact=0;contact<2;contact++)
                {
                    if(striker)study.SnapAt(dx,dy,phase,contact==1);
                    else study.BiteAt(dx,dy,phase,contact==1);
                    bool overlap=false;
                    for(int y=0;y<48;y++)
                    for(int x=0;x<32;x++)
                    {
                        if(study.Pixels[y*32+x]==0)continue;
                        Assert.True(x>=8 && (dx!=0 || x<24),"Cropped side");
                        Assert.True((dy<0 || y>=12) && (dy>0 || y<36),"Cropped end");
                        if(!striker && contact==0 && dx==1 && dy<0 && phase==1)
                            Assert.Less(x,22,"Keep the open jaw off the departing pack.");
                        int xx=x-8-dx*16, yy=y-12-dy*24;
                        overlap|=xx>=2 && xx<=13 && yy>=2 && yy<=21;
                    }
                    Assert.AreEqual(contact==1,overlap,$"{dx},{dy} pose {phase}");
                }
            }
        }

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
        public void PairedBitesUseTheClearSideAndReleaseOnlyTheirOwnNumbers()
            => CheckPair("BrittleHound",true,true);

        [TestCase("BrittleHound",false,false)]
        [TestCase("BrittleHound",false,true)]
        [TestCase("BrittleHound",true,false)]
        [TestCase("SunStriker",false,false)]
        [TestCase("SunStriker",false,true)]
        [TestCase("SunStriker",true,false)]
        [TestCase("SunStriker",true,true)]
        public void PairedBitesReportEachOutcomeAtItsOwnClosure(string species,bool firstHit,bool secondHit)
            => CheckPair(species,firstHit,secondHit);

        [Test]
        public void LostAttackerCancelsBothMissesBeforeTheSecondBite()
            => CheckPair("BrittleHound",false,false,true);

        void CheckPair(string species,bool firstHit,bool secondHit,bool hide=false)
        {
            Add("Sand");
            Add("Sand",X,Y-1);
            var actor=Add(species,X,Y-1);
            var target=Add("Player");
            var weapon=CavesOfOoo.Core.Anatomy.NaturalWeaponFactory.Create(actor.GetProperty("NaturalWeapon"));
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var renderer=typeof(EnvironmentSpriteRenderer);
            renderer.GetMethod("OnEnable",I).Invoke(env,null);
            var grid=new GameObject("Pair",typeof(Grid));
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
                fx.WaitingForContact=env.WaitingForDesertImpact;
                fx.WaitingForStrike=env.WaitingForSecondBite;
                fx.WaitingForMiss=env.WaitingForDesertMiss;
                fx.PairedMiss=env.PairedMiss;
                Tile Label(int y)=>map.GetTile<Tile>(new Vector3Int(X,Zone.Height-1-y,0));
                void Advance(float delta)
                {
                    renderer.GetMethod("AdvanceDesertStrikes",I).Invoke(env,new object[]{delta});
                    Write(env,"_bodyFrame",Time.frameCount);
                    fx.Update(delta);
                }
                string Snap(bool hit,int amount)
                {
                    // Match PerformMeleeAttackCore's outer action, followed by
                    // PerformSingleAttack's child scope for hit or miss.
                    using var action=MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary);
                    EntityVisualHooks.EmitAttack(actor,target,zone);
                    var strike=MeleeStrikeScope.Current.Child(MeleeStrikeOrigin.Ordinary);
                    using var scope=new MeleeStrikeScope(strike);
                    if(hit)
                    {
                        EntityVisualHooks.EmitWeaponHit(actor,target,zone,weapon,false);
                        AsciiFxBus.EmitFloatingNumber(zone,target,amount,"&R");
                    }
                    else AsciiFxBus.EmitParticle(zone,X,Y,'-', "&y",.15f);
                    return strike.StrikeId;
                }
                string first=Snap(firstHit,5),second=Snap(secondHit,13);
                Advance(0);
                Assert.IsFalse(env.WaitingForSecondBite(first));
                Assert.AreEqual(secondHit,env.WaitingForSecondBite(second));
                Assert.IsNull(Label(Y+1));
                Assert.IsNull(Label(Y));
                Advance(.043f);
                Assert.IsNull(Label(Y-1));
                Assert.AreEqual(firstHit ? "5" : null,Label(Y+1)?.name);
                Assert.AreEqual(firstHit ? null : "Miss",Label(Y)?.name);
                Assert.IsNull(Label(Y+2));
                if(hide)
                {
                    zone.GetCell(X,Y-1).IsVisible=false;
                    Advance(.01f);
                    Assert.IsNull(Label(Y));
                    zone.GetCell(X,Y-1).IsVisible=true;
                    Advance(.12f);
                    Assert.IsNull(Label(Y));
                    Assert.Zero(fx.ActiveParticleCount);
                    return;
                }
                Advance(.085f);
                Assert.IsNull(Label(Y),"Clear the first dash during the second windup.");
                Assert.IsNull(Label(Y+2));
                Assert.AreEqual(firstHit ? "5" : null,Label(Y+1)?.name);
                Advance(.036f);
                Assert.IsFalse(env.WaitingForSecondBite(second));
                Assert.AreEqual(secondHit ? null : "Miss",Label(Y)?.name);
                Assert.AreEqual(firstHit ? "5" : secondHit ? "13" : null,Label(Y+1)?.name);
                Assert.AreEqual(firstHit && secondHit ? "13" : null,Label(Y+2)?.name);
                zone.GetCell(X,Y).IsVisible=false;
                Advance(.01f);
                Assert.IsNull(Label(Y));
                Assert.IsNull(Label(Y+1));
                Assert.IsNull(Label(Y+2));
            }
            finally
            {
                renderer.GetMethod("OnDisable",I).Invoke(env,null);
                AsciiFxBus.Clear();
                fx.CompactReadouts=false;
                SpellFxSettings.Mode=mode;
                Object.DestroyImmediate(grid);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SightingFollowsTheDisclosedOwnerAndRetiresOnLoss(bool hiddenAtEmission)
        {
            var grid=new GameObject("Moving notice",typeof(Grid));
            var plane=new GameObject("Readouts",typeof(Tilemap),typeof(TilemapRenderer));
            plane.transform.SetParent(grid.transform,false);
            var map=plane.GetComponent<Tilemap>();
            var fx=new AsciiFxRenderer(map);
            var pos=new Vector3Int(X,Zone.Height-1-Y);
            AsciiFxBus.Clear();
            try
            {
                var hunter=Add("Scorpion",X,Y+1);
                fx.SetZone(zone);
                fx.CompactReadouts=true;
                zone.GetCell(X,Y).IsVisible=!hiddenAtEmission;
                AsciiFxBus.EmitParticle(zone,X,Y,'!',"&R",.25f,alertOwner:hunter);
                zone.GetCell(X,Y).IsVisible=true;
                Assert.True(zone.MoveEntity(hunter,X+1,Y+1));
                Add("BrittleHound",X,Y+1);
                var fxList=AsciiFxBus.Drain();
                var notice=fxList.Find(r=>r.AlertOwner==hunter);
                Assert.NotNull(notice);
                fx.AcceptRequest(notice);
                foreach(var request in fxList) AsciiFxBus.Release(request);
                fx.AlertStride=(actor,cell)=>new Vector3(-.5f,0,0);
                fx.Update(.01f);
                Assert.IsNull(map.GetTile(pos));
                if(hiddenAtEmission)
                {
                    Assert.Zero(fx.ActiveParticleCount);
                    return;
                }
                var second=pos+Vector3Int.right;
                Assert.AreEqual("Alert",map.GetTile(second)?.name);
                Assert.AreEqual(-.5f,map.GetTransformMatrix(second).m03);
                fx.AlertStride=null;
                Assert.True(zone.MoveEntity(hunter,X+2,Y+1));
                fx.Update(.01f);
                Assert.IsNull(map.GetTile(second));
                Assert.AreEqual("Alert",map.GetTile(second+Vector3Int.right)?.name);
                zone.GetCell(X+2,Y+1).IsVisible=false;
                fx.Update(.01f);
                Assert.Zero(fx.ActiveParticleCount);
                zone.GetCell(X+2,Y+1).IsVisible=true;
                fx.Update(.01f);
                Assert.IsNull(map.GetTile(second+Vector3Int.right));
            }
            finally
            {
                AsciiFxBus.Clear();
                fx.CompactReadouts=false;
                Object.DestroyImmediate(grid);
            }
        }

        [Test]
        public void ARedSightingKeepsThePlayersFaceClearAndEndsWithSight()
        {
            var grid=new GameObject("Beating alert",typeof(Grid));
            var plane=new GameObject("Readouts",typeof(Tilemap),typeof(TilemapRenderer));
            plane.transform.SetParent(grid.transform,false);
            var map=plane.GetComponent<Tilemap>();
            var fx=new AsciiFxRenderer(map);
            var pos=new Vector3Int(X,Zone.Height-1-Y);
            try
            {
                Add("Sand");
                Add("BrittleHound",X,Y+1);
                var below=zone.GetCell(X,Y+1);
                fx.SetZone(zone);
                fx.CompactReadouts=true;
                void Alert()
                {
                    fx.AcceptRequest(new AsciiFxRequest {
                        Zone=zone,Type=AsciiFxRequestType.Particle,X=X,Y=Y,Glyph='!',ColorString="&R",Lifetime=.25f
                    });
                    fx.Update(0);
                }
                Alert();
                var clear=map.GetTile<Tile>(pos);
                Assert.AreEqual("Alert",clear?.name);
                Add("Player");
                fx.Update(.01f);
                var border=map.GetTile<Tile>(pos);
                Assert.AreNotSame(clear,border);
                Assert.AreSame(clear.sprite.texture,border.sprite.texture);
                for(int j=0;j<24;j++)
                for(int i=0;i<16;i++)
                    Assert.AreEqual(i<3 && j>=3 && j<13 && j!=6?1:0,
                        border.sprite.texture.GetPixel(i,(int)border.sprite.rect.y+j).a);
                below.IsVisible=false;
                fx.Update(.01f);
                Assert.IsNull(map.GetTile(pos));
                Assert.Zero(fx.ActiveParticleCount);
                Alert();
                Assert.Zero(fx.ActiveParticleCount);
                below.IsVisible=true;
                fx.Update(.01f);
                Assert.IsNull(map.GetTile(pos));
                Alert();
                Assert.AreSame(border,map.GetTile(pos));
                zone.GetCell(X,Y).IsVisible=false;
                fx.Update(.01f);
                Assert.IsNull(map.GetTile(pos));
                Assert.Zero(fx.ActiveParticleCount);
            }
            finally
            {
                fx.CompactReadouts=false;
                Object.DestroyImmediate(grid);
            }
        }

        [TestCase(57,20)]
        [TestCase(42,21)]
        public void StairMovementLiftsTheWholeReadoutStackOffTheHood(int x,int y)
        {
            zone=manager.GetZone("Overworld.19.14.0");
            manager.SetActiveZone(zone);
            Reveal(zone);
            Assert.Greater(ArchwayArt.FootHeight(zone.GetCell(x,y)),0);
            var hero=Add("Player",x,y);
            var go=new GameObject("Stair poison",typeof(Grid));
            var layer=new GameObject("Numbers",typeof(Tilemap),typeof(TilemapRenderer));
            layer.transform.SetParent(go.transform,false);
            var map=layer.GetComponent<Tilemap>();
            var fx=new AsciiFxRenderer(map);
            var mode=SpellFxSettings.Mode;
            try
            {
                AsciiFxBus.Clear();
                SpellFxSettings.Mode=SpellFxMode.Full;
                fx.SetZone(zone);
                fx.CompactReadouts=true;
                AsciiFxBus.EmitFloatingNumber(zone,hero,2,"&R");
                AsciiFxBus.EmitFloatingNumber(zone,hero,1,"&R");
                fx.Update(.01f);
                Tile Label(int row)=>map.GetTile<Tile>(new Vector3Int(x,Zone.Height-1-y+row));
                Assert.IsNull(Label(1));
                Assert.AreEqual("2",Label(2)?.name);
                Assert.AreEqual("1",Label(3)?.name);
                int height = -44;
                fx.StairReadoutOffset = (mapZone,owner) => mapZone==zone && owner==hero ? height : 0;
                float Shift(int row) => map.GetTransformMatrix(new Vector3Int(x,Zone.Height-1-y+row)).m13;
                fx.Update(.01f);
                Assert.AreEqual(-44f/16,Shift(2));
                Assert.AreEqual(Shift(2),Shift(3));
                Assert.True(fx.HasReadoutAt(zone,x,y));
                Assert.True(fx.HasReadoutAt(zone,x,y-1));
                height = -13;
                fx.Update(.01f);
                Assert.AreEqual(-13f/16,Shift(2));
                Assert.AreEqual(Shift(2),Shift(3));
                Assert.False(fx.HasReadoutAt(zone,x,y));
                zone.GetCell(x,y-1).IsVisible=false;
                fx.Update(.01f);
                Assert.AreEqual(0f,Shift(2));
                Assert.AreEqual(0f,Shift(3));
                zone.GetCell(x,y-1).IsVisible=true;
                fx.MovingBodyOverlapsCell = (mapZone,cx,cy,except) => cx==x && cy==y-1;
                fx.Update(.01f);
                Assert.AreEqual(0f,Shift(2));
                Assert.AreEqual(0f,Shift(3));
                fx.MovingBodyOverlapsCell = null;
                zone.GetCell(x,y).IsVisible=false;
                fx.Update(.01f);
                Assert.IsNull(Label(2));
                Assert.IsNull(Label(3));
            }
            finally
            {
                AsciiFxBus.Clear();
                fx.CompactReadouts=false;
                SpellFxSettings.Mode=mode;
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ACheckedPairCanClearItsOwnMovingHoodButNeverAnotherActor()
        {
            Add("Sand");
            var hero=Add("Player");
            var grid=new GameObject("Checked pair",typeof(Grid));
            var plane=new GameObject("Readouts",typeof(Tilemap),typeof(TilemapRenderer));
            plane.transform.SetParent(grid.transform,false);
            var map=plane.GetComponent<Tilemap>();
            var fx=new AsciiFxRenderer(map);
            var pos=new Vector3Int(X,Zone.Height-1-Y);
            try
            {
                fx.SetZone(zone);
                fx.CompactReadouts=true;
                fx.PairedMiss=id=>AsciiFxRenderer.BiteMiss.Show;
                fx.MovingBodyOverlapsCell=(z,x,y,except)=>y==Y-1 && except!=hero;
                fx.AcceptRequest(new AsciiFxRequest
                {
                    Zone=zone, Type=AsciiFxRequestType.Particle, X=X, Y=Y,
                    Glyph='-', ColorString="&y", Lifetime=.15f, MissActionId="checked"
                });
                fx.Update(0);
                Assert.AreEqual(6f/16f,map.GetTransformMatrix(pos).m13);
                zone.GetCell(X,Y-1).IsVisible=false;
                fx.Update(.01f);
                Assert.AreEqual(Matrix4x4.identity,map.GetTransformMatrix(pos));
                zone.GetCell(X,Y-1).IsVisible=true;
                Add("BrittleHound",X,Y-1);
                fx.Update(.01f);
                Assert.AreEqual(Matrix4x4.identity,map.GetTransformMatrix(pos));
            }
            finally
            {
                fx.CompactReadouts=false;
                Object.DestroyImmediate(grid);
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

using System;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class VaultCursorTests
    {
        HaulingContentScope content;
        Zone zone; Entity player;
        [SetUp] public void Setup()
        {
            content=new HaulingContentScope();content.Seed(64);zone=new Zone();
            player=content.Factory.CreateEntity("Player");zone.AddEntity(player,10,10);
            player.GetStat("Agility").BaseValue=100;
            for (int x=8;x<=12;x++) for (int y=8;y<=12;y++)
                zone.GetCell(x,y).Explored=zone.GetCell(x,y).IsVisible=true;
        }
        [TearDown] public void Cleanup(){content.Dispose();}
        bool Cast(int x,int y)=>new Acrobatics_Vault().OnCommand(new SkillEventContext{Attacker=player,Zone=zone,TargetCell=zone.GetCell(x,y),Rng=new Random(64)});
        [Test] public void DeclaresCursorTargetingWithoutChangingSerializedOlderModes()
        {Assert.AreEqual(3,(int)new Acrobatics_Vault().DeclareActivatedAbility(player).TargetingMode);}
        [TestCase(11,10)] [TestCase(12,10)] [TestCase(12,12)] [TestCase(12,11)]
        public void EmptyTileWithinTwoCellsIsTheActualLanding(int x,int y)
        {Assert.True(Cast(x,y));Assert.AreEqual((x,y),zone.GetEntityPosition(player));}
        [TestCase(11,10,10,10)] [TestCase(12,10,11,10)] [TestCase(12,12,11,11)] [TestCase(12,11,11,10)]
        public void CreatureTargetLandsOneCellShortAndUsesRealMelee(int x,int y,int lx,int ly)
        {
            var enemy=content.Factory.CreateEntity("MarlbackScrabbler");zone.AddEntity(enemy,x,y);int hp=enemy.GetStatValue("Hitpoints");
            Assert.True(Cast(x,y));Assert.AreEqual((lx,ly),zone.GetEntityPosition(player));
            Assert.Less(enemy.GetStatValue("Hitpoints"),hp,"The ordinary combat pipeline must actually strike.");
        }
        [TestCase(13,10)] [TestCase(10,10)]
        public void InvalidDistanceDoesNotMove(int x,int y)
        {Assert.False(Cast(x,y));Assert.AreEqual((10,10),zone.GetEntityPosition(player));}
        [Test] public void BlockedAttackLandingDoesNotJumpOntoTheEnemy()
        {
            var enemy=content.Factory.CreateEntity("MarlbackScrabbler");zone.AddEntity(enemy,12,10);
            zone.AddEntity(content.Factory.CreateEntity("StoneWall"),11,10);int hp=enemy.GetStatValue("Hitpoints");
            Assert.False(Cast(12,10));Assert.AreEqual((10,10),zone.GetEntityPosition(player));Assert.AreEqual(hp,enemy.GetStatValue("Hitpoints"));
        }
        [TestCase("offset")] [TestCase("wall")] [TestCase("seal")] [TestCase("blocked")] [TestCase("release")]
        public void VaultWhileHaulingFollowsTheLastLandingAndRespectsExistingBarriers(string path)
        {
            var beam = content.Factory.CreateEntity("FallenBeam");
            int startSpeed = player.GetStatValue("Speed");
            int y = path == "offset" ? 9 : 10;
            Assert.True(zone.AddEntity(beam, path == "offset" ? 11 : 9, y));
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(player, beam, zone));
            Assert.Less(player.GetStatValue("Speed"), startSpeed);
            if (path == "wall" || path == "seal")
            {
                var wall = content.Factory.CreateEntity("StoneWall");
                if (path == "seal") wall.AddPart(new SealedLibraryBarrierPart());
                Assert.True(zone.AddEntity(wall, 11, 10));
            }
            Assert.AreEqual(path != "seal", Cast(12, y));
            if (path == "seal")
            {
                Assert.AreEqual((10, 10), zone.GetEntityPosition(player));
                Assert.AreEqual((9, 10), zone.GetEntityPosition(beam));
                Assert.AreSame(beam, DragSystem.GetDragged(player));
            }
            else
            {
                Assert.AreEqual((12, y), zone.GetEntityPosition(player));
                Assert.AreEqual((10, 10), zone.GetEntityPosition(beam));
                Assert.AreSame(beam, DragSystem.GetDragged(player));
                if (path == "release") DragSystem.Release(player);
                if (path == "blocked") Assert.True(zone.AddEntity(content.Factory.CreateEntity("StoneWall"), 12, y));
                Assert.True(MovementSystem.TryMoveTo(player, zone, 13, y));
                bool leftBehind = path == "release" || path == "blocked";
                Assert.AreEqual(leftBehind ? (10, 10) : (12, y), zone.GetEntityPosition(beam));
                Assert.AreSame(leftBehind ? null : beam, DragSystem.GetDragged(player));
                Assert.AreEqual(!leftBehind, player.GetStatValue("Speed") < startSpeed);
            }
            DragSystem.Release(player);
            Assert.AreEqual(startSpeed, player.GetStatValue("Speed"));
            Assert.False(DragSystem.IsBeingDragged(beam));
            Assert.AreEqual(1, zone.GetAllEntities().FindAll(e => e == beam).Count);
        }

        [Test] public void EmptyLandingStillJumpsOverAnOrdinaryWall()
        {zone.AddEntity(content.Factory.CreateEntity("StoneWall"),11,10);Assert.True(Cast(12,10));Assert.AreEqual((12,10),zone.GetEntityPosition(player));}
        public sealed class LandingProbe : Part
        {
            public override string Name=>"VaultLandingProbe";public Action Run;
            public override bool HandleEvent(GameEvent e){if(e.ID=="AfterMove")Run();return true;}
        }
        [TestCase("frozen")] [TestCase("stun")] [TestCase("paralysis")]
        [TestCase("sleep")] [TestCase("hibernation")] [TestCase("lacquer")]
        [TestCase("root")] [TestCase("slip")] [TestCase("vanish")]
        public void VaultObservation_LandingCanInterruptTheStrike(string change)
        {
            using var liquids=change=="lacquer"?new ShippedLiquidScope():null;
            var enemy=content.Factory.CreateEntity("MarlbackScrabbler");
            zone.AddEntity(enemy,12,10);
            int hp=enemy.GetStatValue("Hitpoints");
            player.AddPart(new LandingProbe { Run=()=>{
                Effect effect=null;
                switch(change)
                {
                    case "frozen": effect=new FrozenEffect(); break;
                    case "stun": effect=new StunnedEffect(); break;
                    case "paralysis": effect=new ParalyzedEffect(); break;
                    case "sleep": effect=new AsleepByGasEffect(); break;
                    case "hibernation": effect=new HibernatingEffect(); break;
                    case "lacquer": effect=new LiquidCoveredEffect("held-breath-lacquer",30); break;
                    case "root": effect=new RootedEffect(); break;
                    case "slip": zone.MoveEntity(player,11,11); break;
                    case "vanish": enemy.GetPart<RenderPart>().Visible=false; break;
                }
                if(effect!=null) player.ApplyEffect(effect,player,zone);
            }});
            Assert.True(Cast(12,10),"The leap already happened.");
            Assert.AreEqual(change=="slip"?(11,11):(11,10),zone.GetEntityPosition(player));
            if(change=="root") Assert.Less(enemy.GetStatValue("Hitpoints"),hp);
            else
            {
                if(change!="slip"&&change!="vanish")
                    Assert.True(player.GetPart<StatusEffectsPart>().IsActionBlocked(),"Fixture must actually prevent action.");
                Assert.AreEqual(hp,enemy.GetStatValue("Hitpoints"),"An interrupted leap cannot finish its strike.");
                if(change!="vanish") Assert.False(player.HasEffect<VaultPoiseEffect>());
            }
        }

        [TestCase(true)] [TestCase(false)]
        public void VaultObservation_PoiseRequiresAClearLanding(bool slip)
        {
            player.AddPart(new LandingProbe { Run=()=>{
                if(slip) zone.MoveEntity(player,10,10);
                else player.ApplyEffect(new FrozenEffect(),player,zone);
            }});
            Assert.True(Cast(11,10));
            Assert.False(player.HasEffect<VaultPoiseEffect>());
            StringAssert.DoesNotContain("chosen landing",MessageLog.GetLast());
        }

        [TestCase(11, true)] [TestCase(12, true)] [TestCase(11, false)] [TestCase(12, false)]
        public void VaultObservation_PreexistingLockDoesNotSpendTheSkill(int x, bool frozen)
        {
            var enemy=content.Factory.CreateEntity("MarlbackScrabbler");
            zone.AddEntity(enemy,x,10);
            int hp=enemy.GetStatValue("Hitpoints");
            if (frozen) player.ApplyEffect(new FrozenEffect(),player,zone);
            else player.ApplyEffect(new RootedEffect(),player,zone);
            bool canStrike=!frozen && x==11;
            Assert.AreEqual(canStrike,Cast(x,10));
            Assert.AreEqual((10,10),zone.GetEntityPosition(player));
            Assert.AreEqual(canStrike,enemy.GetStatValue("Hitpoints")<hp);
            Assert.False(player.HasEffect<VaultPoiseEffect>());
        }

        [TestCase("frozen")] [TestCase("slip")] [TestCase("death")] [TestCase("clean")]
        public void VaultObservation_DirectionOnlyUsesTheSameLandingRule(string kind)
        {
            player.AddPart(new LandingProbe { Run=()=>{
                if (kind=="frozen") player.ApplyEffect(new FrozenEffect(),player,zone);
                else if (kind=="slip") zone.MoveEntity(player,11,11);
                else if (kind=="death") player.GetStat("Hitpoints").BaseValue=0;
            }});
            MessageLog.Clear();
            Assert.True(new Acrobatics_Vault().OnCommand(new SkillEventContext {
                Attacker=player,Zone=zone,DirectionX=1,DirectionY=0,Rng=new Random(64)
            }));
            Assert.AreEqual(kind=="clean",player.HasEffect<VaultPoiseEffect>());
            if (kind!="clean") StringAssert.DoesNotContain("attacking opening",MessageLog.GetLast()??"");
        }

        [TestCase(true)] [TestCase(false)]
        public void VaultObservation_HiddenObstacleDoesNotChangePreviewButStillBlocks(bool crossing)
        {
            var wall=content.Factory.CreateEntity("StoneWall");
            if (crossing) wall.AddPart(new SealedLibraryBarrierPart());
            zone.AddEntity(wall,crossing?11:12,10);
            wall.GetPart<RenderPart>().Visible=false;
            Assert.True(VaultTargeting.TryPreview(player,zone,12,10,out var landing,out var target));
            Assert.Null(target);
            Assert.AreSame(zone.GetCell(12,10),landing);
            Assert.False(Cast(12,10));
            Assert.AreEqual((10,10),zone.GetEntityPosition(player));
            wall.GetPart<RenderPart>().Visible=true;
            Assert.False(VaultTargeting.TryPreview(player,zone,12,10,out _,out _));
        }

        [TestCase("death")] [TestCase("displace")] [TestCase("target-moved")]
        public void LandingCallbacksCannotCauseStaleRemoteAttacks(string change)
        {
            var enemy=content.Factory.CreateEntity("MarlbackScrabbler");zone.AddEntity(enemy,12,10);int hp=enemy.GetStatValue("Hitpoints");
            player.AddPart(new LandingProbe{Run=()=>{if(change=="death")player.GetStat("Hitpoints").BaseValue=0;else if(change=="displace")zone.MoveEntity(player,8,10);else zone.MoveEntity(enemy,15,10);}});
            Assert.True(Cast(12,10));Assert.AreEqual(hp,enemy.GetStatValue("Hitpoints"));
        }
        [TestCase(false)] [TestCase(true)]
        public void ArchiveSealBlocksCursorVaultButOrdinaryWallDoesNot(bool sealedArchive)
        {
            var wall = content.Factory.CreateEntity("StoneWall");
            if (sealedArchive) wall.AddPart(new SealedLibraryBarrierPart());
            zone.AddEntity(wall, 11, 10);
            Assert.AreEqual(!sealedArchive, Cast(12, 10));
            Assert.AreEqual(sealedArchive ? (10,10) : (12,10), zone.GetEntityPosition(player));
        }
        [Test]
        public void AnotherCreatureAtTheLandingPreventsTheAttack()
        {
            var target = content.Factory.CreateEntity("MarlbackScrabbler"); zone.AddEntity(target,12,10);
            zone.AddEntity(content.Factory.CreateEntity("MarlbackScrabbler"),11,10);
            int hp = target.GetStatValue("Hitpoints");
            Assert.False(Cast(12,10)); Assert.AreEqual(hp,target.GetStatValue("Hitpoints"));
            Assert.AreEqual((10,10),zone.GetEntityPosition(player));
        }
        [TestCase(false)] [TestCase(true)]
        public void OffsetStrikeOnlyChecksBarriersOnItsActualLanding(bool onLanding)
        {
            var target=content.Factory.CreateEntity("MarlbackScrabbler"); zone.AddEntity(target,12,11);
            var barrier=content.Factory.CreateEntity("StoneWall"); barrier.AddPart(new SealedLibraryBarrierPart());
            zone.AddEntity(barrier,11,onLanding?10:11);
            Assert.AreEqual(!onLanding,Cast(12,11));
            Assert.AreEqual(onLanding?(10,10):(11,10),zone.GetEntityPosition(player));
        }
        [Test]
        public void ForeignZoneCellIsRejectedWithoutMovement()
        {
            Assert.False(new Acrobatics_Vault().OnCommand(new SkillEventContext {
                Attacker=player, Zone=zone, TargetCell=new Zone().GetCell(12,10), Rng=new Random(64) }));
            Assert.AreEqual((10,10),zone.GetEntityPosition(player));
        }

        [Test] public void PreviewHasNoMovementDamageOrRngSideEffects()
        {
            var enemy=content.Factory.CreateEntity("MarlbackScrabbler");zone.AddEntity(enemy,12,10);int hp=enemy.GetStatValue("Hitpoints");
            Assert.True(VaultTargeting.TryPlan(player,zone,12,10,out var land,out var target,out var reason));
            Assert.AreSame(enemy,target);Assert.AreSame(zone.GetCell(11,10),land);Assert.Null(reason);
            Assert.AreEqual((10,10),zone.GetEntityPosition(player));Assert.AreEqual(hp,enemy.GetStatValue("Hitpoints"));Assert.False(player.HasEffect<VaultPoiseEffect>());
        }
    }
}

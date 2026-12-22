using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CompanionOrderTests
    {
        const string Stay = "CompanionStay", Follow = "CompanionFollow";
        Zone zone;
        Entity leader, follower;
        [SetUp] public void SetUp()
        {
            FactionManager.Initialize(); zone = new Zone("companion-orders");
            leader = Creature("leader", 10, 10); leader.SetTag("Player");
            follower = Creature("follower", 11, 10);
            Assert.True(follower.ApplyEffect(new RecruitedEffect(leader), leader, zone));
        }
        Entity Creature(string id, int x, int y)
        {
            var e = new Entity { ID = id, BlueprintName = id };
            e.SetTag("Creature"); e.SetTag("Faction", "Villagers");
            e.AddPart(new PhysicsPart { Solid = true }); e.AddPart(new RenderPart { DisplayName = id });
            e.AddPart(new InventoryPart()); e.AddPart(new StatusEffectsPart());
            e.AddPart(new BrainPart { CurrentZone = zone, Rng = new Random(18) });
            e.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 20, Max = 20 };
            Assert.True(zone.AddEntity(e, x, y)); return e;
        }
        bool Has(string command, Entity actor = null) => WorldInteractionSystem.GatherActions(follower, actor ?? leader).Any(a => a.Command == command);
        bool Command(string command, Entity actor = null, Zone at = null)
        {
            var e = GameEvent.New("InventoryAction"); e.SetParameter("Actor", (object)(actor ?? leader));
            e.SetParameter("Zone", (object)(at ?? zone)); e.SetParameter("Command", command);
            follower.FireEvent(e); bool handled = e.Handled; e.Release(); return handled;
        }
        void Turn() => follower.FireEventAndRelease(GameEvent.New("TakeTurn"));
        [Test] public void NormalWorldMenuOffersOnlyTheCurrentOrderAndPreservesRecruitment()
        {
            Assert.True(Has(Stay)); Assert.False(Has(Follow));
            var effect = follower.GetEffect<RecruitedEffect>(); int slots = leader.GetPart<BrainPart>().PartyMembers.Count;
            Assert.True(Command(Stay)); Assert.True(Has(Follow)); Assert.False(Has(Stay)); Assert.False(Command(Stay));
            Assert.AreSame(effect, follower.GetEffect<RecruitedEffect>());
            Assert.AreSame(leader, follower.GetPart<BrainPart>().PartyLeader); Assert.AreEqual(slots, leader.GetPart<BrainPart>().PartyMembers.Count);
            Assert.True(Command(Follow)); Assert.True(Has(Stay)); Assert.False(Has(Follow)); Assert.False(Command(Follow));
        }
        [TestCase("stranger")] [TestCase("far")] [TestCase("dead-leader")] [TestCase("dead-follower")]
        [TestCase("detached")] [TestCase("changed-leader")] [TestCase("no-effect")]
        public void StaleOrUnauthorizedChoiceCannotSetAnOrder(string mutation)
        {
            Assert.True(Has(Stay), "An authorized real menu choice must have existed before mutation.");
            Entity actor = leader;
            if (mutation == "stranger") actor = Creature("stranger", 11, 11);
            if (mutation == "far") Assert.True(zone.MoveEntity(leader, 20, 10));
            if (mutation == "dead-leader") leader.GetStat("Hitpoints").BaseValue = 0;
            if (mutation == "dead-follower") follower.GetStat("Hitpoints").BaseValue = 0;
            if (mutation == "detached") Assert.True(zone.RemoveEntity(follower));
            if (mutation == "changed-leader") Assert.True(follower.GetPart<BrainPart>().SetPartyLeader(Creature("other-leader", 12, 11)));
            if (mutation == "no-effect") follower.GetEffect<RecruitedEffect>().Dismiss(leader);
            Assert.False(Has(Stay, actor)); Assert.False(Command(Stay, actor));
        }
        [Test] public void StayHoldsForMoreThanFollowTimeoutThenResumeUsesTheSameParty()
        {
            Assert.True(Command(Stay)); var goal = follower.GetPart<BrainPart>().FindGoal<FollowLeaderGoal>(); Assert.NotNull(goal);
            Assert.True(zone.MoveEntity(leader, 20, 10));
            for (int i = 0; i < 230; i++) Turn();
            Assert.AreEqual((11, 10), zone.GetEntityPosition(follower));
            Assert.AreSame(goal, follower.GetPart<BrainPart>().FindGoal<FollowLeaderGoal>());
            Assert.True(zone.MoveEntity(leader, 10, 10)); Assert.True(Command(Follow));
            Assert.True(zone.MoveEntity(leader, 20, 10)); Turn(); Assert.AreEqual((12, 10), zone.GetEntityPosition(follower));
        }
        [Test] public void RecruitStandsAndFreesOnlyTheOccupiedSeat()
        {
            follower.GetEffect<RecruitedEffect>().Dismiss(leader);
            var furniture = new Entity { ID = "chair" };
            var chair = new ChairPart { Occupied = true };
            furniture.AddPart(chair);
            Assert.True(zone.AddEntity(furniture, 11, 10));
            Assert.True(follower.ApplyEffect(new SittingEffect(furniture)));
            Assert.True(follower.ApplyEffect(new RecruitedEffect(leader), leader, zone));
            Assert.False(follower.HasEffect<SittingEffect>());
            Assert.False(chair.Occupied);
            Assert.True(zone.MoveEntity(leader, 20, 10));
            Turn();
            Assert.AreEqual((12, 10), zone.GetEntityPosition(follower));
        }

        ZoneManager MapRoute(out Zone map, out Zone east)
        {
            zone.ZoneID = WorldMap.StartingZoneID;
            var manager = new ZoneManager(null, 17);
            manager.SetActiveZone(zone);
            east = new Zone(WorldMap.ToZoneID(11, 10));
            map = new Zone(WorldMap.WorldMapZoneID);
            manager.CachedZones.Add(east.ZoneID, east);
            manager.CachedZones.Add(map.ZoneID, map);
            for (int x = 10; x <= 11; ++x)
            {
                var tile = new Entity { ID = "land" + x };
                tile.AddPart(new WorldMapCellPart { WorldX = x, WorldY = 10 });
                var (mx, my) = WorldMap.WorldCellToZoneCell(x, 10);
                Assert.True(map.AddEntity(tile, mx, my));
            }
            return manager;
        }

        [Test] public void NewRecruitAfterAnOrdinaryCrossingFollowsBeforeAnyReload()
        {
            follower.GetEffect<RecruitedEffect>().Dismiss(leader);
            var manager = MapRoute(out _, out var east);
            Assert.True(zone.MoveEntity(leader, Zone.Width - 1, 10));
            var edge = ZoneTransitionSystem.TransitionPlayer(leader, zone, TransitionDirection.East,
                Zone.Width - 1, 10, manager, null);
            Assert.True(edge.Success, edge.ErrorReason);
            zone = east;
            follower = Creature("new-recruit", 1, 10);
            Assert.True(follower.ApplyEffect(new RecruitedEffect(leader), leader, zone));
            Assert.True(zone.MoveEntity(leader, 10, 10));
            Turn();
            Assert.AreEqual((2, 10), zone.GetEntityPosition(follower));
        }

        [TestCase(false, false)] [TestCase(false, true)]
        [TestCase(true, false)] [TestCase(true, true)]
        public void SurfaceDepartureOwnsTravelOrderAcrossMapAndSave(bool stay, bool reload)
        {
            if (stay) Assert.True(Command(Stay));
            var manager = MapRoute(out var map, out var east);
            var up = WorldMapTraversal.Ascend(leader, zone, manager);
            Assert.True(up.Success, up.ErrorReason);
            int x = up.NewPlayerX + 1, y = up.NewPlayerY;
            Assert.Null(map.GetEntityCell(follower));
            Assert.True(map.MoveEntity(leader, x, y));
            if (reload)
            {
                // Round-trip actual references and WorldMapPart. Restore spatial
                // membership and AI context the way the player bootstrap does.
                var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(follower);
                Assert.True(map.RemoveEntity(leader));
                Assert.True(zone.RemoveEntity(follower));
                follower = restored;
                leader = follower.GetEffect<RecruitedEffect>().Recruiter;
                Assert.True(zone.AddEntity(follower, 11, 10));
                Assert.True(map.AddEntity(leader, x, y));
                leader.GetPart<BrainPart>().CurrentZone = map;
                follower.GetPart<BrainPart>().CurrentZone = zone;
            }
            var down = WorldMapTraversal.Descend(leader, map, manager);
            Assert.True(down.Success, down.ErrorReason);
            Assert.AreSame(east, down.NewZone);
            Assert.Null(map.GetEntityCell(follower));
            Assert.Null((stay ? east : zone).GetEntityCell(follower));
            var expected = stay ? zone : east;
            Assert.NotNull(expected.GetEntityCell(follower));
            Assert.AreSame(expected, follower.GetPart<BrainPart>().CurrentZone);
            Assert.AreSame(leader, follower.GetPart<BrainPart>().PartyLeader);
            Assert.AreEqual(stay, follower.GetEffect<RecruitedEffect>().StayHere);
            Assert.AreEqual(1, leader.GetPart<BrainPart>().PartyMembers.Count);
            var here = expected.GetEntityPosition(follower);
            Assert.True(east.MoveEntity(leader, 55, 12));
            Turn();
            if (stay) Assert.AreEqual((11, 10), zone.GetEntityPosition(follower));
            else Assert.Greater(east.GetEntityPosition(follower).x, here.x);
        }

        [TestCase(true)] [TestCase(false)]
        public void MapTravelSkipsDismissedOrAbsentMembersEvenWithStaleBookkeeping(bool dismissed)
        {
            var manager = MapRoute(out var map, out var east);
            var home = zone;
            if (dismissed)
            {
                follower.GetEffect<RecruitedEffect>().Dismiss(leader);
                leader.GetPart<BrainPart>().PartyMembers.Add(follower);
            }
            else
            {
                home = new Zone(WorldMap.ToZoneID(9, 10));
                manager.CachedZones.Add(home.ZoneID, home);
                Assert.True(zone.TryTransferEntityTo(follower, home, 11, 10));
                // The physical owner changed but the saved brain still points east.
                Assert.AreSame(zone, follower.GetPart<BrainPart>().CurrentZone);
            }
            var up = WorldMapTraversal.Ascend(leader, zone, manager);
            Assert.True(up.Success);
            Assert.True(map.MoveEntity(leader, up.NewPlayerX + 1, up.NewPlayerY));
            Assert.True(WorldMapTraversal.Descend(leader, map, manager).Success);
            Assert.AreEqual((11, 10), home.GetEntityPosition(follower));
            Assert.Null(east.GetEntityCell(follower));
        }

        [Test] public void OldSeatedRecruitStandsOnResumedFollowTurn()
        {
            var seat = new Entity { ID = "old-chair" };
            seat.AddPart(new ChairPart { Occupied = true });
            Assert.True(follower.ApplyEffect(new SittingEffect(seat)));
            follower = PartRoundTripHelper.RoundTripEntityViaTokenGraph(follower);
            leader = follower.GetEffect<RecruitedEffect>().Recruiter;
            seat = follower.GetEffect<SittingEffect>().Furniture;
            zone = new Zone("resumed");
            leader.GetPart<BrainPart>().CurrentZone = zone;
            follower.GetPart<BrainPart>().CurrentZone = zone;
            Assert.True(zone.AddEntity(leader, 20, 10));
            Assert.True(zone.AddEntity(follower, 11, 10));
            Assert.True(zone.AddEntity(seat, 11, 10));
            Turn();
            Assert.AreEqual((12, 10), zone.GetEntityPosition(follower));
            Assert.False(follower.HasEffect<SittingEffect>());
            Assert.False(seat.GetPart<ChairPart>().Occupied);
        }

        [Test] public void ReturningToSameMapCellDoesNotSummonFollowerAndFullLandingLeavesItBehind()
        {
            var manager = MapRoute(out var map, out var east);
            Assert.True(zone.MoveEntity(follower, 21, 10));
            Assert.True(WorldMapTraversal.Ascend(leader, zone, manager).Success);
            Assert.True(WorldMapTraversal.Descend(leader, map, manager).Success);
            Assert.AreEqual((21, 10), zone.GetEntityPosition(follower));
            for (int y = 8; y <= 16; ++y)
                for (int x = 36; x <= 44; ++x)
                {
                    if (x == 40 && y == 12) continue;
                    var barrier = new Entity { ID = "sealed-" + x + "-" + y };
                    barrier.SetTag("ExcludeZoneArrival");
                    Assert.True(east.AddEntity(barrier, x, y));
                }
            var up = WorldMapTraversal.Ascend(leader, zone, manager);
            Assert.True(up.Success);
            Assert.True(map.MoveEntity(leader, up.NewPlayerX + 1, up.NewPlayerY));
            Assert.True(WorldMapTraversal.Descend(leader, map, manager).Success);
            Assert.AreEqual((21, 10), zone.GetEntityPosition(follower));
            Assert.Null(east.GetEntityCell(follower));
        }

        [Test] public void StaySurvivesLeaveAndReturnThenFollowAllowsNormalTransit()
        {
            Assert.True(Command(Stay)); var next = new Zone("next");
            Assert.True(zone.TryTransferEntityTo(leader, next, 10, 10)); leader.GetPart<BrainPart>().CurrentZone = next;
            ZoneTransitionSystem.TransitPartyMembers(leader, zone, next, 10, 10);
            Assert.NotNull(zone.GetEntityCell(follower)); Assert.Null(next.GetEntityCell(follower)); Assert.AreEqual((11, 10), zone.GetEntityPosition(follower));
            Assert.True(next.TryTransferEntityTo(leader, zone, 10, 10)); leader.GetPart<BrainPart>().CurrentZone = zone;
            Assert.True(Has(Follow)); Assert.True(Command(Follow));
            Assert.True(zone.TryTransferEntityTo(leader, next, 10, 10)); leader.GetPart<BrainPart>().CurrentZone = next;
            ZoneTransitionSystem.TransitPartyMembers(leader, zone, next, 10, 10);
            Assert.NotNull(next.GetEntityCell(follower)); Assert.AreSame(next, follower.GetPart<BrainPart>().CurrentZone);
            Assert.IsNull(zone.GetEntityCell(follower));
        }
        [TestCase(false)] [TestCase(true)] public void TokenGraphSavePreservesTheOrderAndExactLoadedRecruiter(bool staying)
        {
            if (staying) Assert.True(Command(Stay));
            follower = PartRoundTripHelper.RoundTripEntityViaTokenGraph(follower);
            leader = follower.GetEffect<RecruitedEffect>().Recruiter;
            Assert.AreSame(leader, follower.GetPart<BrainPart>().PartyLeader);
            Assert.True(leader.GetPart<BrainPart>().PartyMembers.Contains(follower));
            zone = new Zone("loaded-orders");
            leader.GetPart<BrainPart>().CurrentZone = zone; follower.GetPart<BrainPart>().CurrentZone = zone;
            Assert.True(zone.AddEntity(leader, 10, 10)); Assert.True(zone.AddEntity(follower, 11, 10));
            Assert.True(Has(staying ? Follow : Stay)); Assert.False(Has(staying ? Stay : Follow));
            Assert.True(zone.MoveEntity(leader, 20, 10)); Turn();
            Assert.AreEqual(staying ? (11, 10) : (12, 10), zone.GetEntityPosition(follower));
        }
        [Test] public void DismissalAndNewRecruitmentDoNotInheritOldStayOrder()
        {
            Assert.True(Command(Stay)); follower.GetEffect<RecruitedEffect>().Dismiss(leader);
            Assert.False(Has(Stay)); Assert.False(Has(Follow)); Assert.Null(follower.GetPart<BrainPart>().PartyLeader);
            Assert.True(follower.ApplyEffect(new RecruitedEffect(leader), leader, zone));
            Assert.True(Has(Stay)); Assert.False(Has(Follow));
        }
        [Test] public void ResumeRestoresAMissingFollowGoalWithoutDuplicatingExistingOne()
        {
            Assert.True(Command(Stay)); var brain = follower.GetPart<BrainPart>();
            brain.RemoveGoal(brain.FindGoal<FollowLeaderGoal>());
            Assert.True(Command(Follow)); Assert.NotNull(brain.FindGoal<FollowLeaderGoal>());
            int count = brain.GoalCount;
            Assert.True(Command(Stay)); Assert.True(Command(Follow)); Assert.AreEqual(count, brain.GoalCount);
        }
        public sealed class ThrowAfterAction : Part
        {
            public override string Name => "OrderThrowAfter";
            public override bool HandleEvent(GameEvent e) { if (e.ID == "AfterInventoryAction") throw new InvalidOperationException("order rollback probe"); return true; }
        }
        public sealed class ReplaceBrainAfterAction : Part
        {
            public Entity Follower;
            public Zone Zone;
            public override string Name => "OrderReplaceBrainAfter";
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "AfterInventoryAction") return true;
                Follower.RemovePart(Follower.GetPart<BrainPart>());
                Follower.AddPart(new BrainPart { CurrentZone = Zone, PartyLeader = ParentEntity });
                return true;
            }
        }
        [Test] public void BrainReplacementDuringInventoryCallbackRejectsCapturedOrderOwner()
        {
            Assert.True(Has(Stay)); var previous = follower.GetPart<BrainPart>();
            leader.AddPart(new ReplaceBrainAfterAction { Follower = follower, Zone = zone });
            Assert.False(InventorySystem.PerformAction(leader, follower, Stay, zone));
            Assert.AreNotSame(previous, follower.GetPart<BrainPart>());
            Assert.True(Has(Stay)); Assert.False(Has(Follow));
        }
        [Test] public void InventoryTransactionFailureRestoresThePreviousOrder()
        {
            Assert.True(Has(Stay)); leader.AddPart(new ThrowAfterAction());
            Assert.False(InventorySystem.PerformAction(leader, follower, Stay, zone));
            Assert.True(Has(Stay)); Assert.False(Has(Follow));
        }
        [TestCase(false)] [TestCase(true)]
        public void StayingResponderDoesNotJoinPlayerAttackButFollowingResponderDoes(bool staying)
        {
            if (staying) Assert.True(Command(Stay));
            var enemy = Creature("enemy", 10, 11); enemy.SetTag("Faction", "OutlandRaiders");
            leader.AddPart(new MeleeWeaponPart { BaseDamage = "1", HitBonus = -1000 });
            Assert.True(CombatSystem.PerformMeleeAttack(leader, enemy, zone, new Random(1)));
            Assert.AreEqual(!staying, follower.GetPart<BrainPart>().HasGoal<KillGoal>());
        }
        [Test] public void FollowingAllyDefendsAStayingVictimWithoutOverridingTheVictimsStay()
        {
            Assert.True(Command(Stay));
            var ally = Creature("ally", 10, 9); Assert.True(ally.ApplyEffect(new RecruitedEffect(leader), leader, zone));
            var enemy = Creature("enemy", 12, 10); enemy.SetTag("Faction", "OutlandRaiders");
            CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Assert.AreEqual(19, follower.GetStatValue("Hitpoints"));
            Assert.AreSame(enemy, ally.GetPart<BrainPart>().FindGoal<KillGoal>()?.Target);
            Assert.False(follower.GetPart<BrainPart>().HasGoal<KillGoal>());
            Assert.True(Has(Follow));
        }

        sealed class CountSwings : Part
        {
            public override string Name => "StaySwingCounter";
            public int Attempts;
            public Entity Last;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "BeforeMeleeAttack") return true;
                Attempts++;
                Last = e.GetParameter<Entity>("Defender");
                return false; // Count ordinary attempts, independent of rolls.
            }
        }

        Entity Threat(int x = 12, int y = 10)
        {
            var enemy = Creature("raider", x, y);
            enemy.SetTag("Faction", "OutlandRaiders");
            return enemy;
        }

        static NoFightGoal Calm(Entity actor)
        {
            var peace = new NoFightGoal(50) { BreakOnDamage = true };
            actor.GetPart<BrainPart>().PushGoal(peace);
            return peace;
        }

        [TestCase(false)] [TestCase(true)]
        public void Calm_ObservedQuarryEndsAChaseButDoesNotChangeTheTravelOrder(bool buried)
        {
            var enemy = Threat(15); var brain = follower.GetPart<BrainPart>();
            brain.Target = enemy; brain.PushGoal(new KillGoal(enemy));
            if (buried) brain.PushGoal(new WaitGoal(1));
            var peace = Calm(enemy);
            if (buried) Turn();
            Turn();
            Assert.IsInstanceOf<FollowLeaderGoal>(brain.PeekGoal());
            Assert.Null(brain.Target);
            Assert.True(Has(Stay));
            Assert.AreEqual((11, 10), zone.GetEntityPosition(follower));
            Assert.True(zone.MoveEntity(leader, 6, 10)); Turn();
            Assert.AreEqual((10, 10), zone.GetEntityPosition(follower));
            Assert.AreSame(peace, enemy.GetPart<BrainPart>().PeekGoal());
        }

        [TestCase("queued")] [TestCase("later bleed")] [TestCase("both")]
        public void Calm_StayIgnoresQueuedAndRecurringDamageFromThePacifiedAttacker(string source)
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            var enemy = Threat(); Assert.True(Command(Stay));
            if (source != "later bleed") CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Calm(enemy);
            if (source != "queued") CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Turn();
            Assert.AreEqual(0, probe.Attempts);
            Assert.Null(follower.GetEffect<RecruitedEffect>().PendingAttacker);
            Assert.AreEqual(source == "both" ? 18 : 19, follower.GetStatValue("Hitpoints"));
            Assert.True(Has(Follow));
            CombatSystem.ApplyDamage(enemy, 1, leader, zone);
            Turn(); Assert.AreEqual(0, probe.Attempts, "No banked reply");
            CombatSystem.ApplyDamage(follower, 1, enemy, zone); Turn();
            Assert.AreEqual(1, probe.Attempts, "A fresh attack after peace breaks still counts");
        }

        [TestCase(false)] [TestCase(true)]
        public void Calm_AnotherEnemyStillGetsTheResponseEvenIfAnOldWoundTicksLast(bool staying)
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            if (staying) Assert.True(Command(Stay));
            var enemy = Threat(); var other = Threat(11, 9);
            Calm(enemy);
            CombatSystem.ApplyDamage(follower, 1, other, zone);
            CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Turn();
            Assert.AreEqual(1, probe.Attempts); Assert.AreSame(other, probe.Last);
        }

        [TestCase("ordinary peace")] [TestCase("expired")] [TestCase("not recruited")]
        [TestCase("unseen")] [TestCase("visible again")]
        public void Calm_RecognizingPeaceRequiresAVisibleActiveSpellAndARecruit(string situation)
        {
            var enemy = Threat(15); var brain = follower.GetPart<BrainPart>();
            var hunt = new KillGoal(enemy) { HasLastSeen = true, LastSeenX = 15, LastSeenY = 10, SearchRemaining = 5 };
            if (situation == "not recruited") brain = Creature("neighbor", 11, 9).GetPart<BrainPart>();
            brain.PushGoal(hunt);
            var peace = Calm(enemy);
            if (situation == "ordinary peace") peace.BreakOnDamage = false;
            if (situation == "expired") peace.Age = peace.Duration;
            if (situation == "unseen" || situation == "visible again") brain.SightRadius = 1;
            Assert.False(hunt.Finished());
            if (situation == "visible again") { brain.SightRadius = 10; Assert.True(hunt.Finished()); }
        }

        [Test] public void Calm_SecondEnemyCanDrawHelpBeforeTheOldHuntHasPopped()
        {
            var enemy = Threat(15); var other = Threat(11, 9);
            var brain = follower.GetPart<BrainPart>();
            brain.PushGoal(new KillGoal(enemy)); brain.Target = enemy;
            Calm(enemy);
            CombatSystem.ApplyDamage(leader, 1, other, zone);
            Assert.AreSame(other, brain.FindGoal<KillGoal>()?.Target);
            Assert.AreEqual(2, brain.GoalCount);
        }

        [Test] public void Calm_AHiddenTargetDoesNotRevealPeaceOrEndTheSearch()
        {
            var enemy = Threat(15); var brain = follower.GetPart<BrainPart>();
            enemy.GetPart<RenderPart>().Visible = false;
            var hunt = new KillGoal(enemy) { HasLastSeen = true, LastSeenX = 14, LastSeenY = 10, SearchRemaining = 4 };
            brain.PushGoal(hunt); Calm(enemy);
            Assert.False(hunt.Finished());
            enemy.GetPart<RenderPart>().Visible = true;
            Assert.True(hunt.Finished());
        }

        [TestCase("hunt")] [TestCase("rally")] [TestCase("stay")]
        public void Calm_HearingAContactDoesNotDiscloseItsSpellState(string action)
        {
            var brain = follower.GetPart<BrainPart>(); follower.AddPart(new HuntsBySoundPart());
            var enemy = Threat(action == "stay" ? 12 : 15);
            if (action != "stay")
            {
                var wall = new Entity { ID = "solid" }; wall.AddPart(new PhysicsPart { Solid = true });
                wall.SetTag("Wall"); wall.SetTag("Solid"); Assert.True(zone.AddEntity(wall, 13, 10));
                Assert.False(AIHelpers.HasLineOfSight(zone, 11, 10, 15, 10));
            }
            if (action == "stay") Assert.True(Command(Stay));
            Noise.Mark(enemy); Noise.Mark(leader);
            Assert.True(AIHelpers.TryGetVisibleTargetCell(follower, enemy, zone, brain.SightRadius, out _));
            if (action == "hunt") brain.PushGoal(new KillGoal(enemy));
            Calm(enemy);
            if (action == "rally") CompanionCombat.AfterPlayerMelee(leader, enemy, zone);
            if (action == "stay")
            {
                CombatSystem.ApplyDamage(follower, 1, enemy, zone);
                Assert.AreSame(enemy, follower.GetEffect<RecruitedEffect>().PendingAttacker);
                return;
            }
            Assert.NotNull(brain.FindGoal<KillGoal>());
            Assert.False(brain.FindGoal<KillGoal>().Finished());
        }

        [Test] public void Calm_AVisiblePeacefulInterceptionCancelsThePaidAttack()
        {
            var original = Threat(13); var swing = new CommittedMeleePart(); follower.AddPart(swing);
            Assert.True(swing.TryBegin(original, zone));
            var interceptor = Threat(12); Calm(interceptor);
            Assert.False(swing.ThreatensCell(zone, 12, 10));
            Assert.True(swing.AdvancePendingAction(zone, new Random(1)));
            Assert.True(swing.IsRecovering); Assert.False(swing.RecoveryFresh);
            Assert.AreEqual(20, interceptor.GetStatValue("Hitpoints"));
            Assert.AreEqual(20, original.GetStatValue("Hitpoints"));
        }

        [Test] public void Calm_MissAndZeroDamagePreservePeaceButDirectHarmRalliesAgain()
        {
            var f = new CompanionCombatTests.Fixture();
            var peace = Calm(f.Enemy);
            Assert.True(f.Attack());
            var zero = new CompanionCombatTests.ZeroDamage(); f.Enemy.AddPart(zero);
            Assert.True(CompanionDirectCombatTests.Cast(f, f.Enemy));
            Assert.AreSame(peace, f.Enemy.GetPart<BrainPart>().PeekGoal());
            Assert.Null(CompanionCombatTests.Fight(f.Follower));
            f.Enemy.RemovePart(zero);
            Assert.True(CompanionDirectCombatTests.Cast(f, f.Enemy));
            Assert.IsFalse(f.Enemy.GetPart<BrainPart>().HasGoal<NoFightGoal>());
            Assert.AreSame(f.Enemy, CompanionCombatTests.Fight(f.Follower)?.Target);
        }

        [Test] public void Calm_AFollowersLeaderAssistCannotRelaunchTheHunt()
        {
            var enemy = Threat(); Calm(enemy);
            var brain = leader.GetPart<BrainPart>();
            brain.Target = enemy; brain.PushGoal(new KillGoal(enemy));
            var probe = new CountSwings(); follower.AddPart(probe);
            Turn();
            Assert.AreEqual(0, probe.Attempts);
            Assert.IsInstanceOf<FollowLeaderGoal>(follower.GetPart<BrainPart>().PeekGoal());
        }

        [TestCase(false)] [TestCase(true)]
        public void Calm_VisiblePeaceStopsNewOrPendingCommitmentWithoutGivingAFreeAction(bool pending)
        {
            var enemy = Threat(); var swing = new CommittedMeleePart(); follower.AddPart(swing);
            if (pending) Assert.True(swing.TryBegin(enemy, zone));
            Calm(enemy);
            if (!pending) { Assert.False(swing.TryBegin(enemy, zone)); return; }
            Assert.True(swing.AdvancePendingAction(zone, new Random(1)));
            Assert.True(swing.IsRecovering); Assert.False(swing.RecoveryFresh);
            Assert.AreEqual(20, enemy.GetStatValue("Hitpoints"));
        }

        [TestCase(false)] [TestCase(true)]
        public void StayReleasesCompanionRequestsBeforeAnotherTurnEvenDuringSearch(bool searching)
        {
            foreach (int x in new[] { 10, 11, 12 })
                zone.GetCell(x, 10).IsVisible = zone.GetCell(x, 10).Explored = true;
            Assert.True(Has(CompanionManagementActions.PackCommand));
            Assert.True(Has(CompanionManagementActions.StepAsideCommand));
            var brain = follower.GetPart<BrainPart>();
            var enemy = Threat(15);
            brain.Target = enemy;
            brain.PushGoal(new KillGoal(enemy) { Searching = searching, HasLastSeen = true, SearchRemaining = 5 });
            if (searching) brain.SightRadius = 1;
            Assert.False(Has(CompanionManagementActions.PackCommand));
            Assert.False(Has(CompanionManagementActions.StepAsideCommand));
            Assert.True(InventorySystem.PerformAction(leader, follower, Stay, zone));
            Assert.True(Has(CompanionManagementActions.PackCommand));
            Assert.True(Has(CompanionManagementActions.StepAsideCommand));
            Assert.Null(brain.Target);
            Assert.AreEqual((11, 10), zone.GetEntityPosition(follower));
            Assert.True(Command(Follow));
            Assert.False(brain.HasGoal<KillGoal>(), "Changing back before the next turn must not revive the hunt.");
        }

        [TestCase(false)] [TestCase(true)]
        public void LoadBetweenOrderAndNextActionRetiresOnlyTheStoppedHunt(bool staying)
        {
            var brain = follower.GetPart<BrainPart>();
            var enemy = Threat(15);
            brain.Target = enemy;
            brain.PushGoal(new KillGoal(enemy));
            // An older save can still hold a pursuit that Stay ended before the next turn.
            follower.GetEffect<RecruitedEffect>().StayHere = staying;
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(follower);
            var restored = loaded.GetPart<BrainPart>();
            Assert.AreEqual(staying, CompanionOrders.IsStaying(loaded));
            Assert.AreEqual(!staying, restored.HasGoal<KillGoal>());
            Assert.AreEqual(!staying, restored.Target != null);
            Assert.AreSame(restored.PartyLeader, restored.FindGoal<FollowLeaderGoal>().Leader);
        }

        [Test]
        public void FailedStayLeavesTheActivePursuitIntact()
        {
            var brain = follower.GetPart<BrainPart>();
            var enemy = Threat(15);
            var hunt = new KillGoal(enemy);
            brain.Target = enemy;
            brain.PushGoal(hunt);
            leader.AddPart(new ThrowAfterAction());
            Assert.False(InventorySystem.PerformAction(leader, follower, Stay, zone));
            Assert.False(CompanionOrders.IsStaying(follower));
            Assert.AreSame(hunt, brain.PeekGoal());
            Assert.AreSame(enemy, brain.Target);
            Assert.False(hunt.Finished());
        }

        [Test]
        public void StayKeepsUnrelatedDutyAndDoesNotClearAnotherTarget()
        {
            var brain = follower.GetPart<BrainPart>();
            var hunt = new KillGoal(Threat(15));
            var duty = new WaitGoal(3);
            brain.PushGoal(hunt);
            brain.PushGoal(duty);
            var other = Creature("other", 14, 10);
            brain.Target = other;
            Assert.True(Command(Stay));
            Assert.AreSame(duty, brain.PeekGoal());
            Assert.AreSame(other, brain.Target);
            Assert.False(brain.HasGoal<KillGoal>());
            Assert.False(Has(CompanionManagementActions.StepAsideCommand));
        }

        [Test]
        public void StayCannotFreeACompanionInTheMiddleOfAnAlreadyPaidStrike()
        {
            var brain = follower.GetPart<BrainPart>();
            var swing = new CommittedMeleePart();
            follower.AddPart(swing);
            var enemy = Threat();
            brain.PushGoal(new KillGoal(enemy));
            Assert.True(swing.TryBegin(enemy, zone));
            Assert.True(Command(Stay));
            Assert.True(swing.IsWindingUp);
            Assert.AreSame(enemy, brain.Target);
            Assert.False(Has(CompanionManagementActions.StepAsideCommand));
            Assert.True(swing.AdvancePendingAction(zone, new Random(1)));
            Assert.True(swing.IsRecovering);
            follower.FireEventAndRelease(GameEvent.New("EndTurn"));
            Turn();
            follower.FireEventAndRelease(GameEvent.New("EndTurn"));
            Assert.False(swing.IsRecovering);
            Turn();
            Assert.Null(brain.Target);
        }

        [TestCase(false)] [TestCase(true)]
        public void Order_StayEndsAnActivePursuitOrLastSeenSearch(bool hidden)
        {
            var brain = follower.GetPart<BrainPart>();
            var enemy = Threat(15);
            brain.Target = enemy;
            brain.PushGoal(new KillGoal(enemy) { HasLastSeen = true, LastSeenX = 15, LastSeenY = 10, SearchRemaining = 5 });
            if (hidden) brain.SightRadius = 1;
            Assert.True(Command(Stay));
            Turn();
            Assert.AreEqual((11, 10), zone.GetEntityPosition(follower));
            Assert.IsInstanceOf<FollowLeaderGoal>(brain.PeekGoal());
            Assert.Null(brain.Target);
            Assert.True(Command(Follow));
            Assert.True(zone.MoveEntity(leader, 6, 10));
            Turn();
            Assert.AreEqual((10, 10), zone.GetEntityPosition(follower));
        }

        [TestCase(12, 10)] [TestCase(12, 11)] [TestCase(11, 9)] [TestCase(10, 11)]
        public void Order_AHitAllowsOneScheduledDefenseAgainstTheAttackerOnly(int x, int y)
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            var enemy = Threat(x, y);
            Creature("bystander", 11, 11);
            Assert.True(Command(Stay));
            Turn();
            CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Assert.AreEqual(0, probe.Attempts);
            Turn();
            Assert.AreEqual(1, probe.Attempts);
            Assert.AreSame(enemy, probe.Last);
            Turn();
            Assert.AreEqual(1, probe.Attempts);
            Assert.AreEqual((11, 10), zone.GetEntityPosition(follower));
            Assert.True(Has(Follow));
        }

        [TestCase("left")] [TestCase("hidden")] [TestCase("died")] [TestCase("ally")]
        [TestCase("peace")] [TestCase("changed-order")] [TestCase("out-of-reach-at-hit")]
        [TestCase("unseen-at-hit")] [TestCase("other-victim")] [TestCase("gone")]
        public void Order_NoStaleRetaliationOrSubstituteTarget(string change)
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            var enemy = Threat(change == "out-of-reach-at-hit" ? 15 : 12);
            Assert.True(Command(Stay));
            if (change == "unseen-at-hit") enemy.GetPart<RenderPart>().Visible = false;
            CombatSystem.ApplyDamage(change == "other-victim" ? leader : follower, 1, enemy, zone);
            switch (change)
            {
                case "left": Assert.True(zone.MoveEntity(enemy, 15, 10)); Threat(); break;
                case "hidden": enemy.GetPart<RenderPart>().Visible = false; break;
                case "died": enemy.GetStat("Hitpoints").BaseValue = 0; break;
                case "ally": enemy.GetPart<BrainPart>().SetPartyLeader(leader); break;
                case "peace": follower.GetPart<BrainPart>().PushGoal(new NoFightGoal()); break;
                case "changed-order": Assert.True(Command(Follow)); Assert.True(Command(Stay)); break;
                case "out-of-reach-at-hit": Assert.True(zone.MoveEntity(enemy, 12, 10)); break;
                case "unseen-at-hit": enemy.GetPart<RenderPart>().Visible = true; break;
                case "gone": zone.RemoveEntity(enemy); break;
            }
            Turn();
            if (change == "hidden") enemy.GetPart<RenderPart>().Visible = true;
            Turn();
            Assert.Zero(probe.Attempts);
            Assert.AreEqual((11, 10), zone.GetEntityPosition(follower));
        }

        [Test] public void Order_AnAdjacentPartOfAWideAttackerCounts()
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            var enemy = Threat(13);
            zone.RemoveEntity(enemy);
            enemy.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0" });
            Assert.True(zone.AddEntity(enemy, 13, 10));
            Assert.True(Command(Stay));
            CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Turn();
            Assert.AreSame(enemy, probe.Last);
            Assert.AreEqual((11, 10), zone.GetEntityPosition(follower));
        }

        [Test] public void Order_AFailedStayCannotEraseAnOngoingFight()
        {
            var brain = follower.GetPart<BrainPart>();
            var chase = new KillGoal(Threat(14));
            brain.PushGoal(chase);
            leader.AddPart(new ThrowAfterAction());
            Assert.False(InventorySystem.PerformAction(leader, follower, Stay, zone));
            Assert.AreSame(chase, brain.PeekGoal());
            Turn();
            Assert.AreEqual(12, zone.GetEntityPosition(follower).x);
        }

        [Test] public void Order_TheSameAttackerSurvivesSaveUntilTheNextAction()
        {
            Assert.True(Command(Stay));
            CombatSystem.ApplyDamage(follower, 1, Threat(), zone);
            follower = PartRoundTripHelper.RoundTripEntityViaTokenGraph(follower);
            var brain = follower.GetPart<BrainPart>();
            var follow = brain.FindGoal<FollowLeaderGoal>();
            leader = follow.Leader;
            var attacker = follower.GetEffect<RecruitedEffect>().PendingAttacker;
            Assert.NotNull(attacker);
            Assert.AreEqual("raider", attacker.ID);
            zone = new Zone("loaded-defense");
            foreach (var e in new[] { leader, follower, attacker }) e.GetPart<BrainPart>().CurrentZone = zone;
            Assert.True(zone.AddEntity(leader, 10, 10));
            Assert.True(zone.AddEntity(follower, 11, 10));
            Assert.True(zone.AddEntity(attacker, 12, 10));
            var probe = new CountSwings(); follower.AddPart(probe);
            Turn();
            Assert.AreSame(attacker, probe.Last);
            Assert.Null(follower.GetEffect<RecruitedEffect>().PendingAttacker);
            Assert.True(Has(Follow));
        }

        [Test] public void Order_HoldingDoesNotGiveAnInstantAttackToARecruitWithAWindup()
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            var weapon = new CommittedMeleePart();
            follower.AddPart(weapon);
            Assert.True(Command(Stay));
            var enemy = Threat();
            CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Turn();
            Assert.Zero(probe.Attempts);
            Assert.True(weapon.IsWindingUp);
            Assert.AreSame(enemy, weapon.OriginalTarget);
        }

        [Test] public void Order_AnInterveningDutySpendsTheOpportunityToDefend()
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            Assert.True(Command(Stay));
            CombatSystem.ApplyDamage(follower, 1, Threat(), zone);
            follower.GetPart<BrainPart>().PushGoal(new WaitGoal(2));
            for (int i = 0; i < 5; i++)
            {
                Turn();
                follower.FireEventAndRelease(GameEvent.New("EndTurn"));
            }
            Assert.Zero(probe.Attempts);
            Assert.True(Has(Follow));
        }

        [Test] public void Order_LeavingTheZoneDoesNotDisableLocalDefense()
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            Assert.True(Command(Stay));
            var destination = new Zone("elsewhere");
            Assert.True(zone.TryTransferEntityTo(leader, destination, 3, 3));
            leader.GetPart<BrainPart>().CurrentZone = destination;
            ZoneTransitionSystem.TransitPartyMembers(leader, zone, destination, 3, 3);
            var enemy = Threat();
            CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Turn();
            Assert.AreSame(enemy, probe.Last);
            Assert.AreEqual((11, 10), zone.GetEntityPosition(follower));
        }

        [Test] public void Order_AHitAtTheEndOfALongTaskIsStillFresh()
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            Assert.True(Command(Stay));
            follower.GetPart<BrainPart>().PushGoal(new WaitGoal(3));
            for (int i = 0; i < 3; i++)
            {
                Turn();
                follower.FireEventAndRelease(GameEvent.New("EndTurn"));
            }
            var enemy = Threat();
            CombatSystem.ApplyDamage(follower, 1, enemy, zone);
            Turn();
            Assert.AreSame(enemy, probe.Last);
        }

        [Test] public void Order_AStunnedTurnSpendsTheOpportunityToDefend()
        {
            var probe = new CountSwings(); follower.AddPart(probe);
            Assert.True(Command(Stay));
            CombatSystem.ApplyDamage(follower, 1, Threat(), zone);
            Assert.True(follower.ApplyEffect(new StunnedEffect(1), null, zone));
            Assert.False(follower.FireEventAndRelease(GameEvent.New("BeginTakeAction")));
            follower.FireEventAndRelease(GameEvent.New("EndTurn"));
            Assert.False(follower.HasEffect<StunnedEffect>());
            Turn();
            Assert.Zero(probe.Attempts);
        }
    }
}

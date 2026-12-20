using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class TravelPartyTests
    {
        Entity world;
        TurnManager turns;
        Zone prior;
        [SetUp] public void Start()
        {
            turns = TurnManager.Active;
            world = TurnManager.World;
            prior = SettlementRuntime.ActiveZone;
            TurnManager.World = null;
            FactionManager.Initialize();
        }
        [TearDown] public void Stop()
        {
            FactionManager.Reset();
            TurnManager.World = world;
            SettlementRuntime.ActiveZone = prior;
            typeof(TurnManager).GetProperty("Active").SetValue(null, turns);
        }

        internal sealed class Caravan : IDisposable
        {
            internal FirstHourAmbushSaveTests.Fixture Scene = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            internal Entity Calendar => TurnManager.World;
            internal TravelPartyPart Party => Calendar.GetPart<TravelPartyPart>();
            internal Entity[] Workers;
            internal Zone Home, Beyond, Away;
            internal Caravan(int until = 25)
            {
                var f = Scene;
                JourneyBindingTests.Prepare(f);
                TurnManager.World = new Entity { ID = "contract", BlueprintName = "World" };
                var clock = new JourneySchedulePart();
                Calendar.AddPart(clock);
                Home = f.Zone;
                Beyond = new Zone("Overworld.1.0.0");
                Away = new Zone("Overworld.0.1.0");
                f.Manager.SetActiveZone(Beyond);
                f.Manager.SetActiveZone(Home);
                Workers = new[] { f.Actor, f.Manager.Factory.CreateEntity("Creature"),
                    f.Manager.Factory.CreateEntity("GleanersPorter"), f.Manager.Factory.CreateEntity("Creature") };
                Workers[0].AddPart(new TraderPart());
                Workers[1].AddPart(new GuardDutyPart());
                Workers[3].AddPart(new FieldMedicinePart());
                for (int i = 0; i < Workers.Length; i++)
                {
                    var actor = Workers[i];
                    int y = 10 + i;
                    Assert.True(i == 0 ? Home.MoveEntity(actor, Zone.Width - 1, y) : Home.AddEntity(actor, Zone.Width - 1, y));
                    actor.GetPart<BrainPart>().CurrentZone = Home;
                    actor.GetPart<BrainPart>().ClearGoals();
                    actor.Statistics["Speed"] = new Stat { Name = "Speed", Owner = actor, BaseValue = 100, Max = 1000 };
                    if (!actor.HasPart<InventoryPart>()) actor.AddPart(new InventoryPart());
                    var item = f.Manager.Factory.CreateEntity("Dagger");
                    item.ID = "kit" + i;
                    Assert.True(actor.GetPart<InventoryPart>().AddObject(item));
                    var steps = new[] { new TravelPoint(Home.ZoneID, Zone.Width - 1, y),
                        new TravelPoint(Beyond.ZoneID, 0, y), new TravelPoint(Beyond.ZoneID, 1, y) };
                    string id = "duty" + i, owner = "payer" + i;
                    Assert.True(BusinessAction.Try(t => WorkerCalendarPart.TryReserve(actor, id, owner, 0, 1000, t)
                        && JourneyPart.TryBind(actor, id, owner, steps, 1, null, t) && clock.TryEnroll(actor, t)));
                }
                Assert.True(BusinessAction.Try(t => TravelPartyPart.TryForm(Calendar, "gather", Workers[0], Beyond.ZoneID,
                    until, Workers, t)));
                Assert.True(Home.TryTransferEntityTo(f.Player, Away, 2, 2));
                f.Manager.SetActiveZone(Away);
                SettlementRuntime.ActiveZone = Away;
                TurnManager.Active.RestoreSavedState(0, true, f.Player, new List<TurnManager.SavedTurnEntry>
                    { new TurnManager.SavedTurnEntry { Entity = f.Player, Energy = 1000 } });
            }

            internal void Resume()
            {
                var f = Scene;
                var state = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("party", "party", f.Manager,
                    TurnManager.Active, f.Player, world: Calendar));
                TurnManager.World = state.World;
                f.Manager = state.ZoneManager;
                f.Player = state.Player;
                Away = SettlementRuntime.ActiveZone = f.Manager.ActiveZone;
                Home = f.Zone = f.Manager.CachedZones[Home.ZoneID];
                Beyond = f.Manager.CachedZones[Beyond.ZoneID];
                Workers = Calendar.GetPart<JourneySchedulePart>().Workers.ToArray();
                f.Actor = Workers[0];
            }

            internal void CheckCustody()
            {
                for (int i = 0; i < Workers.Length; i++)
                {
                    var actor = Workers[i];
                    Assert.True(WorkerCalendarPart.Holds(actor, "duty" + i, "payer" + i));
                    Assert.AreEqual("kit" + i, actor.GetPart<InventoryPart>().Objects.Single().ID);
                    Assert.AreEqual(1, Scene.Manager.CachedZones.Values.Count(z => z.GetEntityCell(actor) != null));
                    Assert.IsNull(actor.GetPart<BrainPart>().PartyLeader);
                }
            }

            public void Dispose() => Scene.Dispose();
        }

        sealed class Block : Part, ITravelPassage
        {
            public bool Allows(Entity traveler, TravelPoint from, TravelPoint to, Zone zone) => from.ZoneID == to.ZoneID;
        }

        [TestCase(0)]
        [TestCase(25)]
        public void ARefusedMemberKeepsTheirKitAndJobWhileOthersFollowAgreedSeparation(int wait)
        {
            using var party = new Caravan(wait);
            var member = party.Workers[3];
            var refusal = new Block();
            member.AddPart(refusal);
            TurnManager.Active.AdvanceClock(10);
            Assert.AreSame(party.Home, member.SpatialZone);
            Assert.AreSame(wait > 0 ? party.Home : party.Beyond, party.Workers[0].SpatialZone);
            TurnManager.Active.AdvanceClock(20);
            Assert.AreSame(party.Home, member.SpatialZone);
            Assert.True(party.Workers.Take(3).All(a => a.SpatialZone == party.Beyond));
            member.RemovePart(refusal);
            var leader = party.Workers[0];
            Assert.True(party.Beyond.TryTransferEntityTo(leader, party.Away, 5, 5));
            Assert.True(BusinessAction.Try(t => party.Party.Disband(t)));
            party.Resume();
            Assert.IsNull(party.Party);
            Assert.True(party.Workers.All(a => !a.HasPart<TravelMemberPart>()));
            Assert.AreSame(party.Away, party.Workers[0].SpatialZone);
            party.CheckCustody();
            TurnManager.Active.AdvanceClock(20);
            Assert.AreSame(party.Beyond, party.Workers[3].SpatialZone);
            party.CheckCustody();
        }

        [Test]
        public void ContinueRestoresOnlyConsentingRolesAndDoesNotElectAnAbsentLeader()
        {
            using var party = new Caravan();
            Assert.True(party.Home.TryTransferEntityTo(party.Workers[0], party.Away, 5, 5));
            party.Resume();
            Assert.AreSame(party.Workers[0], party.Party.Leader);
            Assert.AreSame(party.Party, party.Workers[3].GetPart<TravelMemberPart>().Party);
            TurnManager.Active.AdvanceClock(10);
            Assert.AreSame(party.Home, party.Workers[2].SpatialZone);
            TurnManager.Active.AdvanceClock(20);
            Assert.AreSame(party.Beyond, party.Workers[2].SpatialZone);
            Assert.AreSame(party.Workers[0], party.Party.Leader);
            party.CheckCustody();
        }
    }
}

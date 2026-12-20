using System;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using static CavesOfOoo.Tests.TravelPartyTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class PassageGateTests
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

        static PassageGatePart Place(Caravan party, string faction = Tender.ConcordFaction)
        {
            var host = party.Scene.Manager.Factory.CreateEntity("Creature");
            host.SetTag("Faction", faction);
            Assert.True(party.Beyond.AddEntity(host, 1, 14));
            host.GetPart<BrainPart>().CurrentZone = party.Beyond;
            TradeSystem.SetDrams(host, 1);
            var marker = new Entity { ID = "gate", BlueprintName = "Crate" };
            var gate = new PassageGatePart { Host = host, Fee = 2, Site = "pass", Until = 100, Revision = 1 };
            marker.AddPart(new PhysicsPart { Takeable = false, Solid = false });
            marker.AddPart(gate);
            Assert.True(party.Beyond.AddEntity(marker, 0, 13));
            TradeSystem.SetDrams(party.Workers[3], 4);
            return gate;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HostGrantsOneMemberOnlyAndCreditsTheRightPurseOnce(bool guest)
        {
            using var party = new Caravan();
            var player = party.Scene.Player;
            Assert.True(player.ApplyEffect(new UnderTheClothEffect()));
            player.SetIntProperty("Debt", 13);
            var worker = party.Workers[3];
            var gate = Place(party);
            gate.ExcludedEmployer = "payer3";
            Assert.IsNull(gate.Quote(worker));
            gate.ExcludedEmployer = "payer2";
            if (guest) gate.GuestEmployer = "payer3";
            var quote = gate.Quote(worker);
            Assert.NotNull(quote);
            int price = guest ? 0 : 2;
            Assert.AreEqual(price, quote.Price);
            var tx = new InventoryTransaction();
            Assert.False(gate.TryIssue(quote, party.Workers[1], tx));
            Assert.True(gate.TryIssue(quote, worker, tx));
            Assert.False(gate.TryIssue(quote, worker, tx));
            Assert.False(TravelPlanner.CanStep(party.Scene.Manager, worker, worker.GetPart<JourneyPart>().Current,
                worker.GetPart<JourneyPart>().Next.Value));
            tx.Commit();
            Assert.AreEqual(4 - price, TradeSystem.GetDrams(worker));
            Assert.AreEqual(1 + price, TradeSystem.GetDrams(gate.Host));
            Assert.False(party.Workers[1].HasPart<PassageGrantPart>());
            party.Resume();
            worker = party.Workers[3];
            var grant = worker.GetPart<PassageGrantPart>();
            Assert.AreSame(worker, grant.ParentEntity);
            Assert.True(grant.Accepted);
            Assert.AreEqual(price, grant.Paid);
            Assert.True(party.Scene.Player.HasEffect<UnderTheClothEffect>());
            Assert.AreEqual(13, party.Scene.Player.GetIntProperty("Debt"));
            TurnManager.Active.AdvanceClock(10);
            Assert.AreSame(party.Beyond, worker.SpatialZone);
            party.CheckCustody();
        }

        [Test]
        public void GrantedTermsTakeAnActionAndNeverChargeAgainOnAChangedPrice()
        {
            using var party = new Caravan();
            var gate = Place(party);
            var guest = party.Workers[3];
            guest.AddPart(new SeekPassagePart { Post = gate.ParentEntity, Host = gate.Host, WorkID = "duty3", Maximum = 2 });
            TurnManager.Active.AdvanceClock(10);
            Assert.AreEqual(2, TradeSystem.GetDrams(guest));
            Assert.AreSame(party.Home, guest.SpatialZone);
            gate.Fee = 1;
            Assert.IsNull(gate.Quote(guest));
            TurnManager.Active.AdvanceClock(10);
            Assert.AreSame(party.Beyond, guest.SpatialZone);
            Assert.AreEqual(2, TradeSystem.GetDrams(guest));
            Assert.AreEqual(3, TradeSystem.GetDrams(gate.Host));
        }

        [Test]
        public void TransferredHostInvalidatesPendingAuthorityWithoutChangingTheJob()
        {
            using var party = new Caravan();
            var worker = party.Workers[3];
            var gate = Place(party);
            var host = gate.Host;
            var quote = gate.Quote(worker);
            var tx = new InventoryTransaction();
            Assert.True(gate.TryIssue(quote, worker, tx));
            gate.Host = party.Scene.Manager.Factory.CreateEntity("Creature");
            Assert.Throws<InvalidOperationException>(() => tx.Commit());
            tx.Rollback();
            Assert.False(worker.HasPart<PassageGrantPart>());
            Assert.AreEqual(4, TradeSystem.GetDrams(worker));
            Assert.AreEqual(1, TradeSystem.GetDrams(host));
            TurnManager.Active.AdvanceClock(10);
            Assert.AreSame(party.Home, worker.SpatialZone);
            Assert.AreSame(party.Home, party.Workers[0].SpatialZone);
            party.CheckCustody();
        }

        [Test]
        public void BarterAndAnIndependentTerritorialTokenCannotBeBoughtForDrams()
        {
            using var party = new Caravan();
            var gate = Place(party, "TentRight");
            var worker = party.Workers[3];
            Assert.AreEqual(TenderKind.Barter, Tender.For(gate.Host));
            Assert.IsNull(gate.Quote(worker));
            gate.Fee = 0;
            Assert.NotNull(gate.Quote(worker));
            gate.Host.AddPart(new LocalPassagePermitPart { PermitHolder = party.Workers[1] });
            Assert.IsNull(gate.Quote(worker));
            Assert.False(worker.HasPart<LocalPassageTokenPart>());
            Assert.AreEqual(4, TradeSystem.GetDrams(worker));
        }
    }
}

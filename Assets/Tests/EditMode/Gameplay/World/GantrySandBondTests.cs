using System.IO;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class GantrySandBondTests
    {
        const string Bond = "GantrySand:bond", Withdraw = "GantrySand:withdraw";
        HaulingContentScope content;
        HotbarSaveFixture globals;
        OverworldZoneManager world;
        Zone town;
        Entity player, scales, seller, parcel;
        RegionalRequestPart Request => seller.GetPart<RegionalRequestPart>();

        [SetUp]
        public void SetUp()
        {
            globals = new HotbarSaveFixture(false, false);
            content = new HaulingContentScope();
            content.Seed(65);
            world = new OverworldZoneManager(content.Factory, 65);
            player = content.Factory.CreateEntity("Player");
            player.GetPart<InventoryPart>().MaxWeight = -1;
            StoryletPart.LocalPlayer = player;
            StoryletPart.Current = new StoryletPart();
            NarrativeStatePart.Current = new NarrativeStatePart();
            town = world.GetZone("Overworld.8.16.0");
            seller = town.GetReadOnlyEntities().Single(e => e.GetPart<RegionalRequestPart>()?.DefinitionId == "wellmeet-filters");
            scales = town.GetReadOnlyEntities().Single(e => e.BlueprintName == "PanScales");
            StandAt(town, seller);
            Assert.True(Request.TryAct(player, town, "accept"));
            var pan = world.GetZone("Overworld.8.17.0");
            parcel = pan.GetReadOnlyEntities().Single(e => e.ID == Request.InstanceId + ":source");
            StandAt(pan, parcel);
            Assert.True(InventorySystem.Pickup(player, parcel, pan));
            StandAt(town, scales);
            world.SettlementManager.SetCondition("Overworld.7.8.0", "Gantry.ShortCountSigned", true);
            NarrativeStatePart.Current.SetFact(ConcernRegistry.ApproachFact("gantry.manifest"), 2);
            NarrativeStatePart.Current.SetFact(ConcernRegistry.DoneFact("gantry.manifest", "sign"), 1);
        }

        [TearDown]
        public void TearDown() { content?.Dispose(); globals?.Dispose(); }

        void StandAt(Zone zone, Entity owner)
        {
            var prior = world.CachedZones.Values.FirstOrDefault(z => z.GetEntityCell(player) != null);
            if (prior != null) Assert.True(prior.RemoveEntity(player));
            var cell = zone.GetEntityCell(owner);
            Assert.True(zone.AddEntity(player, cell.X, cell.Y));
            world.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            FieldOfView.Compute(zone, cell.X, cell.Y, 30);
        }

        bool Act(string command) => InventorySystem.PerformAction(player, scales, command, town);

        [Test]
        public void RealParcelBalancesRatesAcrossRestoreThenReturnsForOriginalDelivery()
        {
            double before = PlaceConsequences.PriceModifier(seller);
            Assert.AreEqual(1, before, 0.000001);
            Assert.True(Act(Bond), "The Exchange's signed count and the accepted original sack qualify.");
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(seller), 0.000001);
            CurrentAppearance("balanced by the sealed shipment");
            Assert.AreSame(scales, parcel.GetPart<PhysicsPart>().InInventory);
            Assert.False(InventorySystem.Pickup(player, parcel, town));
            StandAt(town, seller);
            Assert.False(Request.TryAct(player, town, "deliver"));
            RestoreBond();
            StandAt(town, scales);
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(seller), 0.000001);
            Assert.True(Act(Withdraw));
            CurrentAppearance("low");
            Assert.AreEqual(1, PlaceConsequences.PriceModifier(seller), 0.000001);
            Assert.AreSame(player, parcel.GetPart<PhysicsPart>().InInventory);
            Assert.False(Act(Withdraw));
            StandAt(town, seller);
            Assert.True(Request.TryAct(player, town, "deliver"));
            Assert.False(Request.TryAct(player, town, "deliver"));
        }

        void RestoreBond()
        {
            string id = parcel.ID, sellerId = seller.ID, scalesId = scales.ID;
            using (var stream = new MemoryStream())
            {
                GameSessionState.Capture("bond-test", "bond-test", world, null, player).Save(new SaveWriter(stream));
                stream.Position = 0;
                var restored = GameSessionState.Load(new SaveReader(stream, content.Factory));
                world = restored.ZoneManager;
                town = world.GetZone("Overworld.8.16.0");
                player = restored.Player;
                StoryletPart.LocalPlayer = player;
                scales = town.GetReadOnlyEntities().Single(e => e.ID == scalesId);
                seller = town.GetReadOnlyEntities().Single(e => e.ID == sellerId);
                parcel = scales.GetPart<InventoryPart>().Objects.Single(e => e.ID == id);
            }
        }

        [Test]
        public void IntactBondOnDiskPreventsPaymentForAnotherSackWithSameId()
        {
            Assert.True(Act(Bond));
            StandAt(town, seller);
            // No interaction with the pans after loading: an empty authority cache
            // must still consult the original escrow before honoring a carried copy.
            RestoreBond();
            StandAt(town, seller);
            var copy = parcel.CloneForStack();
            copy.ID = parcel.ID;
            Assert.True(player.GetPart<InventoryPart>().AddObject(copy));
            int wallet = TradeSystem.GetDrams(player);
            Assert.False(Request.TryAct(player, town, "deliver"));
            Assert.IsFalse(Request.Completed);
            Assert.AreEqual(wallet, TradeSystem.GetDrams(player));
            Assert.AreSame(scales, parcel.GetPart<PhysicsPart>().InInventory);
        }

        [Test]
        public void WrongCountAndOuterRollbackLeaveAnUnpaidParcelInTheSamePack()
        {
            NarrativeStatePart.Current.SetFact(ConcernRegistry.ApproachFact("gantry.manifest"), 1);
            Assert.False(Act(Bond));
            NarrativeStatePart.Current.SetFact(ConcernRegistry.ApproachFact("gantry.manifest"), 2);
            var tx = new InventoryTransaction();
            var command = new PerformInventoryActionCommand(scales, Bond);
            Assert.True(command.Execute(new InventoryContext(player, town), tx).Success);
            tx.Rollback();
            Assert.AreSame(player, parcel.GetPart<PhysicsPart>().InInventory);
            Assert.True(player.GetPart<InventoryPart>().Objects.Contains(parcel));
            Assert.IsNull(scales.GetPart<InventoryPart>());
            Assert.AreEqual(1, PlaceConsequences.PriceModifier(seller), 0.000001);
        }

        void CurrentAppearance(string word)
        {
            var cell = town.GetEntityCell(scales);
            var part = scales.GetPart<PlaceSiteObjectPart>();
            var context = new DescribeContext { Owner = scales, Zone = town, Cell = cell, Viewer = player, Full = true };
            var render = GameEvent.New("Render");
            scales.FireEventAndRelease(render);
            StringAssert.Contains(word, scales.GetPart<RenderPart>().DisplayName);
            var status = new List<string>();
            part.AppendMenuStatus(context, status);
            StringAssert.Contains(word, string.Join(" ", status));
        }

        [Test]
        public void DuplicateParcelAndSecondInstallationCannotClaimTheWorkingRate()
        {
            var duplicate = parcel.CloneForStack();
            duplicate.ID = parcel.ID;
            duplicate.GetPart<PhysicsPart>().InInventory = null;
            var pan = world.GetZone("Overworld.8.17.0");
            Assert.True(pan.AddEntity(duplicate, 3, 3));
            Assert.False(Act(Bond));
            Assert.True(pan.RemoveEntity(duplicate));
            Assert.True(Act(Bond));
            var imitation = content.Factory.CreateEntity("PanScales");
            imitation.AddPart(new InstallationMarkerPart { InstallationId = "wellmeet-pan-scales", RetainZone = true });
            imitation.GetPart<PlaceSiteObjectPart>().Place = "Wellmeet";
            imitation.GetPart<PlaceSiteObjectPart>().SiteId = "Scales";
            var at = town.GetEntityCell(scales);
            Assert.True(town.AddEntity(imitation, at.X, at.Y));
            Assert.AreEqual(1, PlaceConsequences.PriceModifier(seller), 0.000001);
            Assert.False(Act(Withdraw));
            Assert.False(InventorySystem.PerformAction(player, imitation, Withdraw, town));
            Assert.True(town.RemoveEntity(imitation));
            Assert.True(Act(Withdraw));
            Assert.AreSame(player, parcel.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase(false), TestCase(true)]
        public void WithdrawingThenInvalidatingTheDestinationRefusesCommit(bool ground)
        {
            Assert.True(Act(Bond));
            if (ground) player.GetPart<InventoryPart>().MaxWeight = 0;
            var tx = new InventoryTransaction();
            var command = new PerformInventoryActionCommand(scales, Withdraw);
            Assert.True(command.Execute(new InventoryContext(player, town), tx).Success);
            if (ground) Assert.True(town.RemoveEntity(parcel));
            else Assert.True(player.GetPart<InventoryPart>().RemoveObject(parcel));
            var redirected = seller.GetPart<InventoryPart>();
            Assert.True(redirected.AddObject(parcel));
            Assert.Throws<System.InvalidOperationException>(() => tx.Commit());
            tx.Rollback();
            Assert.AreSame(scales, parcel.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(parcel, scales.GetPart<InventoryPart>().Objects.Single());
            Assert.False(redirected.Objects.Contains(parcel), "Rollback leaves one physical owner.");
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(seller), 0.000001);
        }

        [TestCase(false), TestCase(true)]
        public void IndependentRepairAndReleaseLeaveTheParcelWithdrawableWithAFullPack(bool lasting)
        {
            Assert.True(Act(Bond));
            var pack = player.GetPart<InventoryPart>();
            foreach (string material in lasting ? new[] { "IronSpikeComponent", "IronSpikeComponent", "LeatherBindingComponent" } : new[] { "SilverSand", "SilverSand" })
                Assert.True(pack.AddObject(content.Factory.CreateEntity(material)));
            Assert.True(Act(lasting ? "PlaceSiteRepair|Lasting" : "PlaceSiteRepair|Patch"));
            CurrentAppearance(lasting ? "mended, with the sealed shipment" : "balanced by the sealed shipment");
            StandAt(town, seller);
            Assert.True(Request.TryAct(player, town, "release"));
            StandAt(town, scales);
            player.GetPart<InventoryPart>().MaxWeight = 0;
            Assert.True(Act(Withdraw));
            CurrentAppearance(lasting ? "level" : "propped");
            Assert.AreSame(town.GetEntityCell(player), town.GetEntityCell(parcel));
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(seller), 0.000001);
            Assert.IsNull(scales.GetPart<PlaceSiteObjectPart>().BondedSandId);
            Assert.False(Act(Withdraw));
        }
    }
}

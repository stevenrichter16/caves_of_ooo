using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class FieldGuardSwitchReplayAudit
    {
        [Test]
        public void AGuardSwapKeepsTheExactBookedCargoAndPayment()
        {
            var package = System.Environment.GetEnvironmentVariable("COO_GUARD_REPLAY");
            using (var scope = new HaulingContentScope())
            {
                GameSessionState Load(string path) => SaveGameService.LoadState(path, scope.Factory);
                GameSessionState Replay(string label) => Load(Directory.GetFiles(Path.Combine(package, "archives", label), "Quick.sav.gz", SearchOption.AllDirectories).Single());
                PeatWorksClayOrderPart Account(GameSessionState state) => state.ZoneManager.ActiveZone
                    .GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
                (string id, string clay, string box, string buyer, int deadline, int x, int y) Receipt(PeatWorksClayOrderPart order)
                    => (order.OrderID, order.Cargo.ID, order.Box.ID, order.Buyer.ID, order.ExpiresAt, order.LoadingX, order.LoadingY);
                Entity FrameAt(GameSessionState state, int x, int y)
                    => state.ZoneManager.ActiveZone.GetCell(x, y).Occupants.Single(entity => entity.BlueprintName == "CampGuard");

                var original = Account(Load("/Users/steven/coo-verification/builds/mac-8edd824df-20261129/fixture/Quick.sav.gz"));
                var switched = Replay("AfterSwitch");
                var reserved = Account(switched);
                Assert.AreEqual(Receipt(original), Receipt(reserved));
                Assert.AreEqual((PeatClayOrderPhase.AwaitingPickup, 16, 0), (reserved.Phase, reserved.Escrow, reserved.Payout));
                Assert.AreSame(reserved.Cargo, reserved.Box.GetPart<ContainerPart>().Contents.Single());
                var oldFrame = FrameAt(switched, 55, 8);
                var newFrame = FrameAt(switched, 56, 9);
                Assert.AreSame(newFrame, reserved.Box.GetPart<FieldSitePart>().Defense);
                Assert.AreSame(reserved.Box, newFrame.GetPart<FieldSiteDefensePart>().Site);
                Assert.True(newFrame.GetPart<FieldSiteDefensePart>().Extended);
                Assert.IsNull(oldFrame.GetPart<FieldSiteDefensePart>().Site);

                var paid = Replay("Paid");
                var finished = Account(paid);
                Assert.AreEqual(Receipt(reserved), Receipt(finished));
                Assert.AreEqual((PeatClayOrderPhase.Delivered, 0, 0), (finished.Phase, finished.Escrow, finished.Payout));
                Assert.True(finished.Buyer.GetPart<InventoryPart>().Objects.Contains(finished.Cargo));
                Assert.IsNull(finished.Box.GetPart<LocalPorterReservationPart>());
                Assert.AreEqual(16, TradeSystem.GetDrams(paid.Player));
                Assert.AreEqual(newFrame.ID, finished.Box.GetPart<FieldSitePart>().Defense.ID);
                System.Console.WriteLine($"SWAP-AUDIT prior={oldFrame.ID} next={newFrame.ID} buyer={finished.Buyer.ID} cargo={finished.Cargo.ID} box={finished.Box.ID} expires={finished.ExpiresAt} switched={switched.TurnManager.TickCount} paid={paid.TurnManager.TickCount}");
            }
        }
    }
}

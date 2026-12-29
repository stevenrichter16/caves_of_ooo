using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class MarketLandingWorldTests : FiftyWorldFixture
    {
        OverworldZoneManager world;
        const string Id = MarketLandingSite.ZoneID;

        void Visit(int seed)
        {
            world = OverworldZoneManager.CreateDetached(Factory, seed, true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = world.GetZone(Id);
            world.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            foreach (var c in Zone.Cells) c.Explored = c.IsVisible = true;
            Assert.True(Zone.AddEntity(Actor, 11, 10));
        }

        [TestCase(64)][TestCase(65)][TestCase(1)][TestCase(42)]
        [TestCase(100)][TestCase(2026)][TestCase(901)]
        public void InletIsReachableWithoutPiercingTheBanks(int seed)
        {
            Visit(seed);
            Assert.IsNull(world.WorldMap.GetPOI(13,10));
            Assert.AreEqual(BiomeType.Spread,world.WorldMap.GetBiome(13,10));
            for (int y=1; y<=10; ++y)
                for (int x=2; x<=20; ++x)
                {
                    var cell = Zone.GetCell(x,y);
                    var floor = cell.Objects.SingleOrDefault(b=>b.GetIntProperty(MarketLandingSite.GroundKey)>0);
                    Assert.NotNull(floor, $"missing bed at {x},{y}");
                    if (floor.BlueprintName=="WaterPuddle") Assert.True(cell.BlocksMovement());
                }
            for (int i=0;i<5;i++) Assert.True(MovementSystem.TryMove(Actor,Zone,0,-1));
            Assert.AreEqual((11,5),Zone.GetEntityPosition(Actor));
            Assert.True(Zone.GetCell(13,5).Objects.Any(e=>e.HasPart<TraderPart>()));
            foreach (int x in new[] {6,7,14,15,16})
                Assert.True(Zone.GetCell(x,5).Objects.Any(e=>e.GetPart<ContainerPart>()?.Contents.Count>0));
            if (seed==64)
            {
                Assert.True(Zone.GetCell(22,5).Objects.Any(e=>e.BlueprintName=="RipeCropRow"));
                Assert.True(Zone.GetAllEntities().Any(e=>e.BlueprintName=="SpreadCookingCoals"));
            }
        }

        [Test]
        public void CampaignSaveRestoresTheRaisedSlingAndOpenedStock()
        {
            Visit(65);
            Assert.True(Zone.MoveEntity(Actor,17,4));
            Assert.True(ChooseRow(CellMenu(17,5).Single(row=>row.Name=="WorkMarketWinch"),17,5));
            var box = Zone.GetCell(16,5).Objects.Single(e=>e.BlueprintName=="Sack").GetPart<ContainerPart>();
            var item = box.Contents.Single();
            box.RemoveItem(item);
            Assert.True(Pack.AddObject(item));

            var session = GameSessionState.Capture("landing", "winch and stock", world, null, Actor);
            using var stream = new MemoryStream();
            session.Save(new SaveWriter(stream));
            stream.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(stream,Factory));
            var inlet = restored.ZoneManager.ActiveZone;
            Assert.AreEqual(Id, inlet.ZoneID);
            Assert.AreEqual((17,4),inlet.GetEntityPosition(restored.Player));
            Assert.True(inlet.GetAllEntities().Single(e=>e.HasPart<MarketWinchPart>()).GetPart<MarketWinchPart>().Raised);
            Assert.IsEmpty(inlet.GetCell(16,5).Objects.Single(e=>e.BlueprintName=="Sack").GetPart<ContainerPart>().Contents);
            Assert.True(restored.Player.GetPart<InventoryPart>().Objects.Any(e=>e.ID==item.ID));
            Assert.True(inlet.GetCell(11,5).Objects.Any(e=>e.GetIntProperty(MarketLandingSite.GroundKey)>0));
        }

        [Test]
        public void NativePlayerKeepsTheGroundAndTheWinchUsesTheOrdinaryMenu()
        {
            Visit(64);
            using var art = new FlatPixelGreyboxCatalog();
            Assert.True(Zone.MoveEntity(Actor,11,5));
            Assert.True(art.TryResolvePresentation(Zone,11,5,out var standing));
            Assert.AreSame(Actor,standing.Owner);
            Assert.IsInstanceOf<MarketLandingTile>(standing.GroundTile);
            Assert.NotNull(standing.ForegroundTile);
            Assert.IsNotInstanceOf<MarketLandingTile>(standing.ForegroundTile);
            Assert.True(art.TryResolvePresentation(Zone,13,5,out var merchant));
            Assert.True(art.TryGetPresentationSubjectSprite(Zone,merchant.Owner,13,5,out var portrait,out _));
            Assert.AreSame(merchant.ForegroundTile.sprite, portrait);
            Assert.AreEqual(32,portrait.rect.width);
            var winch = Zone.GetCell(17,5).Objects.Single(e=>e.HasPart<MarketWinchPart>());
            Assert.False(CellMenu(17,5).Any(row=>row.Name=="WorkMarketWinch"));
            Assert.True(Zone.MoveEntity(Actor,17,4));
            Assert.True(art.TryResolvePresentation(Zone,17,5,out var loaded));
            Assert.IsInstanceOf<MarketLandingTile>(loaded.ForegroundTile);
            var raise = CellMenu(17,5).Single(row=>row.Name=="WorkMarketWinch");
            Assert.True(ChooseRow(raise,17,5));
            Assert.True(winch.GetPart<MarketWinchPart>().Raised);
            Assert.False(Act(winch,raise.Command));
            var saved = PartRoundTripHelper.RoundTripEntityViaTokenGraph(winch,Factory);
            Assert.True(saved.GetPart<MarketWinchPart>().Raised);
            Assert.True(art.TryResolvePresentation(Zone,17,5,out var lifting));
            var frames=((MarketLandingTile)lifting.ForegroundTile).Frames;
            Assert.AreEqual(40,frames.Distinct().Count());
            Assert.True(ChooseRow(CellMenu(17,5).Single(row=>row.Name=="WorkMarketWinch"),17,5));
            Assert.False(winch.GetPart<MarketWinchPart>().Raised);
            Assert.True(art.TryResolvePresentation(Zone,17,5,out var lowering));
            Assert.AreNotSame(lifting.ForegroundTile,lowering.ForegroundTile);
            Assert.AreEqual(40,((MarketLandingTile)lowering.ForegroundTile).Frames.Length);
            Zone.GetCell(17,5).IsVisible=false;
            Assert.False(CellMenu(17,5).Any(row=>row.Name=="WorkMarketWinch"));
        }
    }
}

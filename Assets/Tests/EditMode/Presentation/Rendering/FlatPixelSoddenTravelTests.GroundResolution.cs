using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void GroundResolutionSeparatesTheLiveMireFromDryingStockAndOtherOwners()
        {
            zone = Attach("Overworld.19.2.0");
            Add("Grass");
            var owner = Add("MirePool");
            var cell = zone.GetCell(X,Y);
            var pool = owner.GetPart<LiquidPoolPart>();
            var art = new FlatPixelGreyboxCatalog.PaintArt(world,zone);
            Assert.True(art.SoddenTravel.TryPaintPool(zone,X,Y,owner,out _));
            FlatPixelGreyboxCell Compare(string state)
            {
                bool drawn = world.TryResolvePresentation(zone,X,Y,out var entire);
                Assert.AreEqual(drawn,world.TryResolvePaint(zone,X,Y,art,out var quick),state);
                Assert.AreEqual(entire,quick,state);
                return quick;
            }
            var banks = new[] {zone.GetCell(X,Y-1),zone.GetCell(X+1,Y),
                zone.GetCell(X,Y+1),zone.GetCell(X-1,Y)};
            foreach (var bank in banks)
            {
                Add("Grass",bank.X,bank.Y);
                Add("MirePool",bank.X,bank.Y);
            }
            foreach (int stock in new[]{10,0})
            {
                pool.Volume=stock;
                for (int mask=0;mask<16;mask++)
                {
                    for (int i=0;i<banks.Length;i++) banks[i].IsVisible=(mask&(1<<i))!=0;
                    var a=Compare($"stock {stock}, mask {mask}");
                    Assert.True(a.RepresentedMire);
                    Assert.AreSame(owner,a.Owner);
                }
            }
            var actor = Add("Reedfrog");
            Assert.False(art.SoddenTravel.TryPaintPool(zone,X,Y,owner,out _));
            Assert.AreSame(actor,Compare("covered").Owner);
            Assert.True(zone.RemoveEntity(actor));
            Assert.AreSame(owner,Compare("uncovered").Owner);
            cell.IsVisible=false;
            Assert.True(Compare("memory").Remembered);
            cell.IsVisible=true;
            zone.TileState.WriteCoating(X,Y,"oil",3);
            Assert.False(Compare("mixture").RepresentedMire);
            Assert.False(art.SoddenTravel.TryPaintPool(zone,X,Y,owner,out _));
            Assert.True(zone.RemoveEntity(owner));
            Compare("removed");
        }

        [TestCase("VineWall")]
        [TestCase("Reeds")]
        [TestCase("PeatBank")]
        [TestCase("MirePool")]
        public void GroundResolutionKeepsTheWildFloorAndCoverIndependent(string name)
        {
            zone = Attach("Overworld.19.2.0");
            var grass = Add("Grass");
            var cover = Add(name);
            var art = new FlatPixelGreyboxCatalog.PaintArt(world, zone);
            var cell = zone.GetCell(X, Y);
            Assert.True(FlatPixelSoddenTravelCatalog.PlainGrass(grass));
            Assert.AreEqual(zone.ZoneID, art.MarshAddress);
            FlatPixelGreyboxCell Compare(string state)
            {
                bool shown = world.TryResolvePresentation(zone, X, Y, out var expected);
                Assert.AreEqual(shown, world.TryResolvePaint(zone, X, Y, art, out var painted), state);
                Assert.AreEqual(expected, painted, state);
                return painted;
            }

            var first = Compare("opened");
            Assert.AreSame(cover, first.Owner);
            Assert.True(first.NativeForeground);
            var render = grass.GetPart<RenderPart>();
            render.Visible = false;
            Assert.False(FlatPixelSoddenTravelCatalog.PlainGrass(grass));
            Compare("undisclosed floor");
            render.Visible = true;
            render.VisualVariant = "foreign";
            Assert.False(FlatPixelSoddenTravelCatalog.PlainGrass(grass));
            Compare("foreign art");
            render.VisualVariant = "";
            cover.GetPart<RenderPart>().Visible = false;
            Compare("undisclosed cover");
            cover.GetPart<RenderPart>().Visible = true;
            if (cover.GetPart<DestructiblePart>() is { } body)
            {
                int hp = body.HP;
                body.HP = 0;
                Compare("broken in place");
                body.HP = hp;
            }
            Add(name, X, Y - 1);
            Compare("joined edge");
            cell.IsVisible = false;
            Compare("remembered");
            cell.IsVisible = true;
            grass.AddPart(new WalkingFootingPart { ExtraStepEnergy = 10 });
            Assert.False(FlatPixelSoddenTravelCatalog.PlainGrass(grass));
            Compare("penalty");
            Assert.True(zone.RemoveEntity(cover));
            Compare("removed");
        }

        [TestCase("Overworld.17.8.0")]
        [TestCase("Overworld.16.5.0")]
        public void GroundResolutionPreservesEveryFloodBankWhileVisibilityAndCoverChange(string address)
        {
            zone = Attach(address);
            var grass = Add("Grass");
            zone.TileState.WriteCoating(X, Y, "water", ZoneTileState.Permanent);
            var art = new FlatPixelGreyboxCatalog.PaintArt(world, zone);
            var banks = new[] { zone.GetCell(X, Y - 1), zone.GetCell(X + 1, Y),
                zone.GetCell(X, Y + 1), zone.GetCell(X - 1, Y) };
            FlatPixelGreyboxCell Compare()
            {
                Assert.True(world.TryResolvePresentation(zone, X, Y, out var expected));
                Assert.True(world.TryResolvePaint(zone, X, Y, art, out var painted));
                Assert.AreEqual(expected, painted);
                return painted;
            }

            for (int mask = 0; mask < 16; ++mask)
            {
                for (int i = 0; i < banks.Length; ++i)
                    banks[i].IsVisible = (mask & (1 << i)) != 0;
                var water = Compare();
                Assert.AreSame(grass, water.Owner);
                Assert.AreEqual(FlatPixelGreyboxGround.Water, water.GroundKind);
                Assert.AreEqual(mask, (int)(water.GroundTile.sprite.rect.x / 16) % 16);
            }
            zone.TileState.WriteCoating(X + 1, Y, "water", ZoneTileState.Permanent);
            Assert.AreEqual(13, (int)(Compare().GroundTile.sprite.rect.x / 16) % 16);
            var player = Add("Player");
            Assert.AreSame(player, Compare().Owner);
            Assert.True(zone.RemoveEntity(player));
            Assert.AreSame(grass, Compare().Owner);
            zone.TileState.WriteCoating(X, Y, "oil", 4);
            Assert.AreNotEqual(FlatPixelGreyboxGround.Water, Compare().GroundKind);
            zone.GetCell(X, Y).IsVisible = false;
            Assert.True(Compare().Remembered);
        }

        [TestCase("Overworld.14.2.0")]
        [TestCase("Overworld.19.2.0")]
        [TestCase(Crossing)]
        [TestCase("Overworld.0.8.0")]
        public void GroundResolutionMatchesUnbatchedCatalogAsGrassChanges(string address)
        {
            zone = Attach(address);
            var grass = Add("Grass");
            var cell = zone.GetCell(X, Y);
            var art = new FlatPixelGreyboxCatalog.PaintArt(world, zone);
            Assert.True(address == "Overworld.0.8.0" ? art.GrovelandsMaterials != null : art.SoddenTravel != null);

            FlatPixelGreyboxCell Compare(string state)
            {
                bool resolved = world.TryResolvePresentation(zone, X, Y, out var expected);
                Assert.AreEqual(resolved, world.TryResolvePaint(zone, X, Y, art, out var painted), state);
                // Value equality includes owner, tile references, color, memory,
                // movement, native material and represented liquid flags.
                Assert.AreEqual(expected, painted, state);
                return painted;
            }

            var plain = Compare("bare grass");
            Assert.True(plain.LocalGround);
            Assert.AreSame(grass, plain.Owner);
            Assert.IsNull(plain.ForegroundTile);
            Assert.NotNull(plain.GroundTile);

            var appearance = grass.GetPart<RenderPart>();
            var original = appearance.ColorString;
            appearance.ColorString = "&W";
            Compare("tinted grass");
            appearance.ColorString = original;
            appearance.Visible = false;
            Compare("hidden grass");
            appearance.Visible = true;
            var body = grass.GetPart<PhysicsPart>();
            body.Solid = true;
            Assert.True(Compare("obstacle").BlocksMovement);
            body.Solid = false;
            zone.TileState.WriteCoating(X, Y, "water", 5);
            Compare("rain");
            zone.TileState.Clear(X, Y);
            Assert.AreEqual(plain, Compare("dried"));

            foreach (var name in new[] { "Player", "Starapple", "Tree", "Reeds" })
            {
                var cover = Add(name);
                if (name == "Tree")
                    cover.AddPart(new FruitingBoughPart { RootX = X, RootY = Y, Grove = address });
                Assert.AreSame(cover, Compare(name).Owner);
                cover.GetPart<RenderPart>().Visible = false;
                Assert.AreSame(grass, Compare("undisclosed " + name).Owner);
                Assert.True(zone.RemoveEntity(cover));
                Assert.AreEqual(plain, Compare("vacated " + name));
            }

            zone.TileState.AddHeat(X, Y, 25);
            Assert.False(Compare("heat").LocalGround);
            zone.TileState.Clear(X, Y);
            zone.TileState.WriteCoating(X, Y, "water", ZoneTileState.Permanent);
            Compare("permanent water");
            zone.TileState.Clear(X, Y);
            Assert.AreEqual(plain, Compare("dry again"));

            cell.IsVisible = false;
            Assert.True(Compare("memory").Remembered);
            cell.Explored = false;
            Compare("unknown");
            cell.Explored = cell.IsVisible = true;
            Assert.AreEqual(plain, Compare("revealed"));
            grass.AddPart(new WalkingFootingPart { ExtraStepEnergy = 10 });
            Compare("costly footing");
            grass.AddPart(new CultivatedSoilPart());
            Assert.AreEqual(FlatPixelGreyboxGround.DrySoil, Compare("cultivated").GroundKind);
        }
    }
}

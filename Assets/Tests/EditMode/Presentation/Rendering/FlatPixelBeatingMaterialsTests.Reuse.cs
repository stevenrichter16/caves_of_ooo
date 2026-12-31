using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using System.Linq;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void AStationaryMineRefreshesTheDistantCampfireWithoutClearingTheFloor()
        {
            var site = manager.GetZone("Overworld.18.14.0");
            manager.SetActiveZone(site);
            Reveal(site);
            foreach (var deck in site.UpperCells) deck.IsVisible = deck.Explored = true;
            var actor = content.Factory.CreateEntity("Player");
            Assert.True(site.AddEntity(actor, 68, 15, WalkLevel.Upper));
            var at = site.GetCell(67, 15, WalkLevel.Upper);
            var vein = at.Objects.Single(e => e.BlueprintName == "PaleSaltVein");
            // The authored hearth is behind the south wall with ordinary
            // sight. Add a second fire in the open for this regression.
            var fire = content.Factory.CreateEntity("Campfire");
            Assert.True(site.AddEntity(fire, 73, 15));
            var light = fire.GetPart<LightSourcePart>();
            Assert.NotNull(fire.GetPart<LightSourceFlickerPart>());
            using var paint = new Paint(world, site);
            paint.Renderer.PlayerEntity = actor;
            paint.Step();
            Assert.False(site.GetCell(69, 11).IsVisible);
            Assert.True(site.GetCell(73, 15).IsVisible);
            Assert.True(paint.Renderer.TracksSaltRemoval(vein));
            long passes = EnvironmentSpriteRenderer.Perf.FullPasses;
            Assert.True(site.RemoveEntity(vein));
            // The first paint captured the lamp's base intensity. A new
            // Render event at its own cell will restore the live flicker.
            light.Intensity = 12f;
            paint.Renderer.MarkCellDirty(at, "Harvested");
            paint.Renderer.MarkDirty("Beating.SaltRemoval");
            paint.Step();
            Assert.AreNotEqual(12f, light.Intensity);
            Assert.False(site.GetCell(69, 11).IsVisible);
            Assert.AreEqual(passes, EnvironmentSpriteRenderer.Perf.FullPasses);
            paint.Renderer.MarkDirty("Move.Player");
            paint.Step();
            Assert.Greater(EnvironmentSpriteRenderer.Perf.FullPasses, passes,
                "A later blocked move cannot reuse the harvest request.");
        }

        [TestCase("Overworld.18.14.0", 67, 15, 68, 15, 30)]
        [TestCase("Overworld.16.14.0", 28, 16, 28, 15, 0)]
        public void CommittedSaltRemovalMarksItsActualSocketAndOverflow(string address, int x, int y,
            int workX, int workY, int capacity)
        {
            var site = manager.GetZone(address);
            manager.SetActiveZone(site);
            var at = site.GetCell(x, y, WalkLevel.Upper);
            var vein = at.Objects.Single(e => e.BlueprintName == "PaleSaltVein");
            var actor = content.Factory.CreateEntity("Player");
            actor.GetPart<InventoryPart>().MaxWeight = capacity;
            Assert.True(site.AddEntity(actor, workX, workY, WalkLevel.Upper));
            using var p = new Paint(world, site);
            at.IsVisible = at.Explored = true;
            Assert.True(p.Renderer.TracksSaltRemoval(vein));
            at.IsVisible = false;
            Assert.False(p.Renderer.TracksSaltRemoval(vein));
            at.IsVisible = true;
            var harvest = vein.GetPart<HarvestablePart>();
            harvest.YieldBlueprint = "Bone";
            Assert.False(p.Renderer.TracksSaltRemoval(vein));
            harvest.YieldBlueprint = "PaleSalt";
            Assert.True(p.Renderer.TracksSaltRemoval(vein));

            var marked = false;
            var sink = ZoneRenderHooks.CellDirtyCallback;
            ZoneRenderHooks.CellDirtyCallback = (u,v,reason) =>
            {
                if (u == x && v == y && reason == "Harvested") marked = true;
                sink(u,v,reason);
            };
            var action = GameEvent.New("InventoryAction");
            try
            {
                action.SetParameter("Command", "Harvest");
                action.SetParameter("Actor", actor);
                action.SetParameter("Zone", site);
                action.SetParameter("Random", new System.Random(65));
                vein.FireEvent(action);
                Assert.True(action.Handled);
            }
            finally { action.Release(); ZoneRenderHooks.CellDirtyCallback = sink; }
            Assert.True(marked);
            Assert.True(harvest.Harvested);
            Assert.IsNull(site.GetEntityCell(vein));
            Assert.False(p.Renderer.TracksSaltRemoval(vein));
            Assert.AreEqual(capacity == 0, at.Objects.Any(e => e.BlueprintName == "PaleSalt"));
            Assert.False(site.GetCell(x, y).Objects.Any(e => e.BlueprintName == "PaleSalt"));
        }

        [TestCase("Sand")]
        [TestCase("SaltCrust")]
        [TestCase("SandstoneFloor")]
        [TestCase("RoadStone")]
        public void APlainFloorIsCheckedAgainAtTheSameAddress(string blueprint)
        {
            var floor=Add(blueprint);
            var at=zone.GetCell(X,Y);
            Assert.AreSame(floor,FlatPixelBeatingMaterialsCatalog.LoneFloor(at));
            Assert.True(FlatPixelBeatingMaterialsCatalog.OrdinaryGround(floor));
            var visitor=Add("Player");
            Assert.IsNull(FlatPixelBeatingMaterialsCatalog.LoneFloor(at));
            zone.RemoveEntity(visitor);
            var r=floor.GetPart<RenderPart>();
            r.Visible=false;
            Assert.IsNull(FlatPixelBeatingMaterialsCatalog.LoneFloor(at));
            Assert.False(FlatPixelBeatingMaterialsCatalog.OrdinaryGround(floor));
            r.Visible=true;
            floor.SetTag("Item");
            Assert.IsNull(FlatPixelBeatingMaterialsCatalog.LoneFloor(at));
            Assert.False(FlatPixelBeatingMaterialsCatalog.OrdinaryGround(floor));
            floor.Tags.Remove("Item");
            r.VisualVariant="custom";
            Assert.False(FlatPixelBeatingMaterialsCatalog.OrdinaryGround(floor));
            r.VisualVariant=null;
            Assert.AreSame(floor,FlatPixelBeatingMaterialsCatalog.LoneFloor(at));
            floor.AddPart(new LightSourcePart());
            Assert.IsNull(FlatPixelBeatingMaterialsCatalog.LoneFloor(at));
        }

        [TestCase("DuneCrest")]
        [TestCase("DryBrush")]
        [TestCase("SandstoneWall")]
        [TestCase("StoneWall")]
        public void DryPairUsesTheLiveSelectedOwnerAndItsActualFloor(string blueprint)
        {
            var bed = Add("Sand");
            var overlay = Add(blueprint);
            var art = new FlatPixelGreyboxCatalog.PaintArt(world,zone);
            void Check(bool pair)
            {
                var full = View();
                Assert.True(world.TryResolveFallback(zone,X,Y,out var fallback));
                Assert.True(world.TryResolvePaint(zone,X,Y,art,out var result,out bool dry));
                Assert.AreEqual(pair,dry);
                Assert.AreEqual(full,result);
                var selector = (FlatPixelFallbackCatalog)Read(world,"_glyphFallback");
                Assert.AreEqual(pair,art.BeatingMaterials.TryDryPair(zone,X,Y,selector,fallback,out var fast));
                if (pair) Assert.AreEqual(full,fast);
            }
            Check(true);
            var render = overlay.GetPart<RenderPart>();
            render.Visible = false;
            Check(false);
            render.Visible = true;
            render.VisualVariant = "worn";
            Check(false);
            render.VisualVariant = "";
            bed.GetPart<RenderPart>().VisualID = "different";
            Check(false);
            bed.GetPart<RenderPart>().VisualID = "";
            var guest = Add("Player");
            Check(false);
            zone.RemoveEntity(guest);
            Check(true);
            if (overlay.GetPart<DestructiblePart>() is { } structure)
            {
                structure.HP = 0;
                Check(false);
            }
        }

        [Test]
        public void PairedWalkMatchesTheUnbatchedReaderAcrossAllSixFormations()
        {
            foreach (var (x,y) in new[] { (19,12), (19,13), (19,14), (18,14), (17,14), (16,14) })
            {
                var site = manager.GetZone(WorldMap.ToZoneID(x,y,0));
                Reveal(site);
                var art = new FlatPixelGreyboxCatalog.PaintArt(world,site);
                foreach (Cell at in site.Cells)
                {
                    Assert.AreEqual(world.TryResolvePresentation(site,at.X,at.Y,out var reference),
                        world.TryResolvePaint(site,at.X,at.Y,art,out var paint));
                    if (!reference.Equals(paint))
                        Assert.AreEqual(reference,paint,$"{site.ZoneID} {at.X},{at.Y} {reference.Owner?.BlueprintName}");
                }
            }
        }

        [Test]
        public void GeneratedLensAcceptsOrdinaryBrineAndRejectsExchangedTags()
        {
            var lens=manager.GetZone("Overworld.16.14.0");
            Reveal(lens);
            var art = new FlatPixelGreyboxCatalog.PaintArt(world,lens);
            int count=0;
            int compared=0;
            foreach(Cell cell in lens.Cells)
            foreach(var owner in cell.Objects)
            {
                if(owner.BlueprintName!="BrinePool") continue;
                var state=lens.TileState.Get(cell.X,cell.Y);
                Assert.True(FlatPixelBeatingMaterialsCatalog.PlainBrine(owner,state,out var liquid));
                Assert.AreSame(owner.GetPart<LiquidPoolPart>(),liquid);
                Assert.True(world.TryResolvePresentation(lens,cell.X,cell.Y,out var reference));
                Assert.True(world.TryResolvePaint(lens,cell.X,cell.Y,art,out var painted,out bool openBed));
                Assert.False(openBed);
                Assert.AreEqual(reference,painted);
                Assert.True(world.TryResolveFallback(lens,cell.X,cell.Y,out var fallback));
                if (art.BeatingMaterials.TryOpenBrine(lens,cell.X,cell.Y,fallback,out var fast))
                {
                    ++compared;
                    Assert.AreEqual(reference,fast);
                }
                if(count++!=0) continue;
                owner.Tags.Remove("Water");
                owner.SetTag("Item");
                Assert.False(FlatPixelBeatingMaterialsCatalog.PlainBrine(owner,state,out _));
                Assert.AreEqual(-1,FlatPixelBeatingMaterialsCatalog.ForegroundFrame(owner,state,cell.X,cell.Y));
                owner.Tags.Remove("Item");
                owner.SetTag("Water");
            }
            Assert.Greater(count,0);
            Assert.Greater(compared,0);
        }

        [Test]
        public void DepletedNativeBrineKeepsItsBackdropUntilAnotherLayerAppears()
        {
            var sand = Add("Sand");
            var brine = Add("BrinePool");
            var art = new FlatPixelGreyboxCatalog.PaintArt(world,zone);
            void Check(bool ordinary)
            {
                Assert.True(world.TryResolveFallback(zone,X,Y,out var fallback));
                Assert.AreEqual(ordinary,art.BeatingMaterials.TryOpenBrine(zone,X,Y,fallback,out _));
                Assert.True(world.TryResolvePaint(zone,X,Y,art,out var result));
                Assert.AreEqual(View(),result);
            }
            Check(true);
            brine.GetPart<LiquidPoolPart>().Volume = 0;
            sand.GetPart<RenderPart>().BackgroundColor = "^r";
            Check(true);
            var walker = Add("Player");
            Check(false);
            zone.RemoveEntity(walker);
            zone.GetCell(X,Y).IsVisible = false;
            Check(false);
            zone.GetCell(X,Y).IsVisible = true;
            Check(true);
            zone.TileState.AddCharge(X,Y,1);
            Check(false);
            zone.TileState.WriteCoating(X,Y,"oil",3);
            Check(false);
        }

        [Test]
        public void RenewedBrineRequiresTheSameStockTheSameVisibleSourceAndNoOtherCue()
        {
            Add("Sand");
            var owner=Add("BrinePool");
            var at=zone.GetCell(X,Y);
            var state=zone.TileState.Get(X,Y);
            var pool=owner.GetPart<LiquidPoolPart>();
            var thermal=owner.GetPart<ThermalPart>();
            var render=owner.GetPart<RenderPart>();
            Assert.True(FlatPixelBeatingMaterialsCatalog.PlainBrine(owner,state,out var liquid));
            Assert.AreSame(pool,liquid);
            using var p=new Paint(world,zone);
            p.Step();
            var environment=(EnvironmentSpriteRenderer)Read(p.Renderer,"_envSpriteRenderer");
            bool Reuse()=>environment.RetainsPool(zone,X,Y);
            Assert.True(Reuse());
            owner.GetPart<TileStateSourcePart>().Seed(zone,X,Y);
            Assert.True(Reuse());
            at.IsVisible=false;
            Assert.False(Reuse());
            at.IsVisible=true;
            var actor=Add("Player");
            Assert.False(Reuse());
            zone.RemoveEntity(actor);
            Assert.True(Reuse());
            int volume=pool.Volume;
            pool.Volume--;
            Assert.False(Reuse());
            pool.Volume=volume;
            float degrees=thermal.Temperature;
            thermal.Temperature=thermal.FreezeTemperature;
            Assert.False(Reuse());
            thermal.Temperature=thermal.VaporTemperature;
            Assert.False(Reuse());
            thermal.Temperature=degrees;
            Assert.True(Reuse());
            render.Visible=false;Assert.False(Reuse());
            render.Visible=true;
            render.VisualID="custom";Assert.False(Reuse());
            render.VisualID=null;
            state.Heat=1;Assert.False(Reuse());
            state.Heat=0;Assert.True(Reuse());
            state.Coatings[0].Turns=0;Assert.False(Reuse());
            owner.GetPart<TileStateSourcePart>().Seed(zone,X,Y);
            Assert.True(Reuse());
            zone.TileState.WriteCoating(X,Y,"oil",2);
            Assert.False(Reuse());
        }
    }
}

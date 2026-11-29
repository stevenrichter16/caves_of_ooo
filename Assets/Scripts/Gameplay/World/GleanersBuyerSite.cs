using System;
using System.Linq;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    internal static class GleanersBuyerSite
    {
        internal const string BuyerBlueprint = "GleanersWellSteward";
        internal const string BoxBlueprint = "GleanersSaleBox";
        private const string StockBlueprint = "FireClay";
        private const string MarkerBlueprint = "GleanersLoadingMarker";
        private const string WellBlueprint = "RepairLinedWell";
        internal const int WellX = 41, WellY = 8;

        private static readonly (int x, int y) PreferredHome = (40, 8);
        private static readonly (int x, int y)[] HomeCells =
        {
            PreferredHome, (42, 8), (41, 7), (41, 9), (40, 7), (40, 9), (42, 7), (42, 9)
        };

        // Production calls this after the public fittings on fresh generation.
        // The exact local bindings also admit a controlled archived fixture.
        internal static bool TryInstall(Zone zone, EntityFactory factory)
        {
            if (!ReferenceGladePlan.IsActive(zone) || factory == null
                || !factory.Blueprints.ContainsKey(BuyerBlueprint) || !factory.Blueprints.ContainsKey(BoxBlueprint)
                || !factory.Blueprints.ContainsKey(StockBlueprint)) return false;

            var original = zone.GetReadOnlyEntities().ToHashSet();
            var wells = original.Where(e => e.GetProperty(GleanersDistrict.RoleKey) == "well").Take(2).ToArray();
            var posts = original.Where(e => e.BlueprintName == MarkerBlueprint).Take(2).ToArray();
            if (wells.Length != 1 || posts.Length != 1 || original.Any(e =>
                e.BlueprintName is BuyerBlueprint or BoxBlueprint
                || e.HasPart<GleanersClayBuyerPart>() || e.HasPart<GleanersClayBuyerRolePart>())) return false;

            var well = wells[0];
            var post = posts[0];
            if (!DamagedWell(zone, well) || !LocalGatheringClaims.Ground(post, zone, MarkerBlueprint)
                || post.GetPart<LocalPorterLedgerPart>()?.ParentEntity != post
                || post.GetPart<PhysicsPart>().Solid || post.HasTag("Solid")) return false;

            var loading = zone.GetEntityPosition(post);
            if (Math.Max(Math.Abs(loading.x - GleanersDistrict.EntranceX),
                Math.Abs(loading.y - GleanersDistrict.EntranceY)) != 1) return false;
            var home = HomeCells.FirstOrDefault(at => HomeClear(zone, at));
            if (home == default) return false;

            var unchanged = SpreadGenerationReceipt.CaptureFinalState(zone, original);
            var ids = original.Select(e => e.ID).ToHashSet(StringComparer.Ordinal);
            Entity buyer = null, box = null, stock = null;
            InventoryPart pack = null;
            GleanersClayBuyerPart account = null;
            bool committed = false;
            try
            {
                buyer = factory.CreateEntity(BuyerBlueprint);
                box = factory.CreateEntity(BoxBlueprint);
                stock = factory.CreateEntity(StockBlueprint);
                bool Fresh(Entity e, string blueprint, bool takeable) => e?.BlueprintName == blueprint
                    && e.SpatialZone == null && !string.IsNullOrEmpty(e.ID) && ids.Add(e.ID)
                    && e.Parts.All(p => p?.ParentEntity == e) && !e.HasPart<SpatialFootprintPart>()
                    && e.GetPart<RenderPart>()?.Visible == true
                    && e.GetPart<PhysicsPart>() is { InInventory: null, Equipped: null } physics
                    && physics.Takeable == takeable;

                if (!Fresh(buyer, BuyerBlueprint, false) || !LocalGatheringClaims.Alive(buyer)
                    || !buyer.HasTag("Creature") || FactionManager.GetFaction(buyer) != "Villagers"
                    || !buyer.GetPart<PhysicsPart>().Solid || buyer.HasPart<TraderPart>()
                    || buyer.GetPart<BrainPart>() is not { Passive: true, Wanders: false, WandersRandomly: false, Staying: false }
                    || buyer.GetPart<GleanersClayBuyerRolePart>() is not { Post: null } role
                    || buyer.Parts.Count(p => p is GleanersClayBuyerRolePart) != 1
                    || buyer.GetPart<InventoryPart>() is not { Objects: { Count: 0 }, EquippedItems: { Count: 0 } }
                    || !Fresh(box, BoxBlueprint, true) || !EmptyBox(box)
                    || !Fresh(stock, StockBlueprint, true) || stock.GetPart<PhysicsPart>().Solid
                    || stock.GetPart<StackerPart>() is not { StackCount: 1, MaxStack: >= 1 }
                    || stock.HasPart<ContainerPart>() || stock.HasPart<ConnectedClayOriginPart>()) return false;

                pack = buyer.GetPart<InventoryPart>();
                role.Post = post;
                if (!pack.AddRetrievedObject(stock) || !LocalGatheringClaims.Carried(stock, buyer, pack)
                    || !unchanged() || !original.SetEquals(zone.GetReadOnlyEntities()) || !HomeClear(zone, home)
                    || !zone.AddEntity(buyer, home.x, home.y)) return false;

                var buyerUnchanged = SpreadGenerationReceipt.CaptureFinalState(zone, new[] { buyer });
                if (!zone.AddEntity(box, loading.x, loading.y)
                    || !unchanged() || !buyerUnchanged() || !EmptyBox(box)
                    || !LocalGatheringClaims.Ground(buyer, zone, BuyerBlueprint)
                    || zone.GetEntityPosition(buyer) != home || zone.GetEntityPosition(box) != loading
                    || !original.Append(buyer).Append(box).ToHashSet().SetEquals(zone.GetReadOnlyEntities())) return false;

                account = new GleanersClayBuyerPart
                {
                    Buyer = buyer, Well = well, Box = box, Stock = stock,
                    Budget = GleanersClayBuyerPart.Price, HomeX = home.x, HomeY = home.y
                };
                post.AddPart(account);
                committed = true;
                return true;
            }
            catch (Exception error)
            {
                Diag.Record("worldgen", "GleanersBuyerRefused", target: post,
                    payload: new { error = error.GetType().Name, zone = zone.ZoneID });
                return false;
            }
            finally
            {
                if (!committed)
                {
                    if (account?.ParentEntity == post) post.RemovePart(account);
                    if (box?.SpatialZone == zone && !original.Contains(box)) zone.RemoveEntity(box);
                    if (buyer?.SpatialZone == zone && !original.Contains(buyer)) zone.RemoveEntity(buyer);
                    if (stock != null && pack?.Objects.Contains(stock) == true) pack.RemoveObject(stock);
                    if (stock?.SpatialZone == zone && !original.Contains(stock)) zone.RemoveEntity(stock);
                }
            }
        }

        internal static bool DamagedWell(Zone zone, Entity well)
        {
            var recipe = RepairRecipeRegistry.Get("clay-well-lining");
            return recipe is { MaterialBlueprint: StockBlueprint, Quantity: 2 }
                && LocalGatheringClaims.Ground(well, zone, WellBlueprint)
                && zone.GetEntityPosition(well) == (WellX, WellY)
                && well.GetPart<RepairablePart>() is { PortableEquipment: false, Repaired: false } repair
                && repair.ParentEntity == well && repair.RecipeId == recipe.Id
                && well.Parts.Count(p => p is RepairablePart) == 1
                && well.GetPart<CompositionPart>() is { } composition && composition.ParentEntity == well
                && composition.Contains(recipe.Composition) && well.Parts.Count(p => p is CompositionPart) == 1
                && well.GetPart<WellPart>() is { IsUsable: false } water && water.ParentEntity == well
                && well.GetPart<DestructiblePart>() is not { Gone: true }
                && well.GetPart<DestructiblePart>() is not { IsDestroyed: true };
        }

        private static bool EmptyBox(Entity box) =>
            box.GetPart<PhysicsPart>() is { Takeable: true, Solid: false, InInventory: null, Equipped: null }
            && !box.HasTag("Solid") && !box.HasPart<StackerPart>() && box.GetPart<ContainerLoadPart>()?.ParentEntity == box
            && box.GetPart<ContainerPart>() is { IsLocked: false, Contents: { Count: 0 } } container
            && box.GetPart<DeliveryStoragePart>() is { AcceptsLooseStock: false, ReceivesParcels: false, MeasureCapacity: 1 } storage
            && storage.Intact(box, container);

        private static bool HomeClear(Zone zone, (int x, int y) at) =>
            zone.GetCell(at.x, at.y) is { IsInterior: false } cell && !cell.BlocksMovement()
            // The authored home is in the central band reserved against procedural dressing.
            && (at == PreferredHome || !zone.GenReservedCells.Contains(at))
            && zone.TileState.Get(at.x, at.y)?.IsEmpty != false
            && cell.Objects.All(e => e.BlueprintName is "Grass" or "RoadStone");
    }
}

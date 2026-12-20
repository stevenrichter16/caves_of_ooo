using System.Linq;

namespace CavesOfOoo.Core
{
    public static partial class TradeFounding
    {
        static void StartSaltworks(OverworldZoneManager map, Entity world)
        {
            var market = world.Parts.OfType<MarketSupplyPart>().FirstOrDefault(m => m.Goods == "PaleSalt");
            var keeper = market?.Seller;
            var anchor = keeper ?? Counter(map, Wellmeet, "Quartermaster");
            var zone = anchor?.SpatialZone;
            foreach (var (x, y, dx, dy) in WorksitePlots.Find(world, anchor, keeper != null, "Sand", 1, 3))
            {
                var pan = map.Factory.CreateEntity("BrinePool");
                if (pan?.GetPart<LiquidPoolPart>() is not { LiquidId: "brine" } pool) break;
                var surface = pan.GetPart<TileStateSourcePart>();
                surface.Coating = pool.LiquidId;
                surface.RequiresLiquid = true;
                pool.Volume = BrineDistillation.Feed;
                pan.AddPart(new EvaporationBedPart
                {
                    Liquid = pool.LiquidId, Charge = pool.Volume, Supplied = pool.Volume, Site = zone.ZoneID,
                    X = x + dx, Y = y + dy, InwardX = dx, InwardY = dy
                });
                pan.GetPart<RenderPart>().DisplayName = "salt pan";
                pan.GetPart<ExaminablePart>().Description =
                    "A brackish seep feeds this pan at dawn. Four measures of brine dry to one crust by high sun. "
                    + (keeper == null ? "There is no keeper here." : "The salt-pan worker scrapes it in return for dried meat.");

                // A dry lip all round the pool. The keeper works from the
                // front edge, without stepping into or carrying the brine.
                if (!BusinessAction.Try(tx =>
                {
                    for (int row = 0; row < 3; row++)
                    for (int side = -1; side <= 1; side++)
                    {
                        var piece = row == 1 && side == 0 ? pan : map.Factory.CreateEntity("SaltCrust");
                        if (piece == null) return false;
                        if (piece != pan) piece.SetTag("PanRim");
                        bool added = false;
                        tx.Do(() => added = zone.AddEntity(piece, x + row*dx - side*dy, y + row*dy + side*dx),
                            () => { if (added) zone.RemoveEntity(piece); });
                        if (!added) return false;
                    }
                    return true;
                })) break;

                world.AddPart(new EvaporationCyclePart { Source = pan });
                if (keeper == null) return;
                var bench = Installation(keeper, "salt weighing table");
                if (bench == null) break;
                keeper.SetTag("SaltPanWorker");
                keeper.GetPart<ExaminablePart>().Description = "Walks to the pan at dusk when a meal has arrived at the exchange.";
                var shift = Tend(world, pan, keeper, "The salt pan", market.Goods, 1);
                shift.Workplace = bench;
                shift.Market = market.Buyer;
                shift.Product = market.Goods;
                return;
            }
            if (keeper != null) world.Properties["LocalHold:" + SaltRoad] = "No safe salt pan";
        }
    }
}

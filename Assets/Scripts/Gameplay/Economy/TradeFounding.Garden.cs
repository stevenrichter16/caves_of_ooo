using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public static partial class TradeFounding
    {
        static void InkGarden(Entity world, Entity anchor, LocalSupplyPart maker)
        {
            var zone = anchor?.SpatialZone;
            if (zone == null || WorldLocationContext.For(zone)?.Factory is not { } factory) return;
            foreach (var (x, y, dx, dy) in WorksitePlots.Find(world, anchor, maker != null, "Floor", 1, 2))
            {
                if (!factory.Blueprints.ContainsKey("Well")) break;
                var well = factory.CreateEntity("Well");
                if (well?.GetPart<WellPart>() == null) break;
                well.GetPart<RenderPart>().DisplayName = "garden well";
                well.GetPart<ExaminablePart>().Description =
                    "Short channels lead from the spring to the ink beds. "
                    + (maker == null ? "The beds have no keeper. " : "The ink maker replants each cutting. ")
                    + "If you pick a plant, sow its seed in the same bed to keep the garden growing.";
                int cx = x + dx, cy = y + dy;
                var root = zone.GetCell(cx + dy, cy - dx);
                var pod = zone.GetCell(cx - dy, cy + dx);
                if (!BusinessAction.Try(tx =>
                {
                    bool placed = false;
                    tx.Do(() => placed = zone.AddEntity(well, cx, cy), () => { if (placed) zone.RemoveEntity(well); });
                    return placed && PlantBed(root, "SootrootCrop", dx, dy, tx)
                        && PlantBed(pod, "PitchpodCrop", dx, dy, tx);
                })) break;
                world.AddPart(new GardenIrrigationPart { Source = well });
                if (maker == null) return;
                maker.Worker.SetTag("InkMaker");
                maker.Worker.GetPart<RenderPart>().ColorString = "&g";
                maker.Worker.GetPart<BrainPart>().Stay(maker.X, maker.Y);
                maker.Worker.GetPart<ExaminablePart>().Description =
                    "Tends the ink beds in two shifts. Two portions of sootroot pulp and one of pitchpod resin make a vial of ink.";
                Schedule(root, "Sootroot bed", Day / 4);
                Schedule(pod, "Pitchpod bed", Day / 2);
                return;
            }
            if (maker != null) world.Properties["LocalHold:" + FirstRoad] = "No safe ink garden";

            void Schedule(Cell cell, string label, int first)
            {
                var soil = CultivatedSoilPart.ExactBed(zone, cell).ParentEntity;
                var bed = soil.GetPart<CultivatedBedPart>();
                var shift = Tend(world, soil, maker.Worker, label, bed.Produce, bed.Portion, first);
                shift.Workplace = maker.Station;
            }
        }

        static bool PlantBed(Cell cell, string blueprint, int dx, int dy, InventoryTransaction tx)
        {
            var zone = cell.ParentZone;
            var factory = WorldLocationContext.For(zone).Factory;
            var soil = cell.Objects[0];
            if (soil.HasPart<CultivatedSoilPart>() || !factory.Blueprints.ContainsKey(blueprint)) return false;
            var plant = factory.CreateEntity(blueprint);
            if (plant?.GetPart<CropPart>() is not { HarvestAtMaturity: true, SeedYieldCount: 1, YieldCount: > 0 } crop
                || crop.YieldCount >= CropYieldService.MaximumYieldUnits || !factory.Blueprints.ContainsKey(crop.YieldBlueprint)
                || !factory.Blueprints.TryGetValue(crop.SeedYieldBlueprint, out var seed)
                || !seed.Parts.TryGetValue("Seed", out var sow) || !sow.TryGetValue("CropBlueprint", out var plantedCrop)
                || plantedCrop != blueprint) return false;
            var bed = new CultivatedBedPart
            {
                Plant = blueprint, Produce = crop.YieldBlueprint, Seed = crop.SeedYieldBlueprint,
                Portion = crop.YieldCount, InwardX = dx, InwardY = dy
            };
            if (!soil.HasTag("Plantable"))
                tx.Do(() => { soil.SetTag("Plantable"); zone.NotifyEntityTagAdded(soil, "Plantable"); },
                    () => { soil.Tags.Remove("Plantable"); zone.NotifyEntityTagRemoved(soil, "Plantable"); });
            Attach(soil, new CultivatedSoilPart(), tx);
            Attach(soil, bed, tx);
            crop.GrowthStage = 2;
            var render = plant.GetPart<RenderPart>();
            render.RenderString = crop.GlyphForStage(2).ToString();
            render.ColorString = crop.ColorForStage(2);
            bool planted = false;
            tx.Do(() => planted = zone.AddEntity(plant, cell.X, cell.Y), () => { if (planted) zone.RemoveEntity(plant); });
            tx.BeforeCommit(() => bed.Standing() == crop && crop.GrowthStage == 2);
            return planted && CropTime.Reconcile(crop, zone, WorldClock.CurrentTick);
        }
    }
}

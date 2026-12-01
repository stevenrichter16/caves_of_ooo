using System.Linq;
using CavesOfOoo.Data;
namespace CavesOfOoo.Core
{
    /// <summary>Optional fresh-world acquisition only. Processing itself has no
    /// site restriction and can use any currently ready, supported forge.</summary>
    internal static class CinderholdReclamation
    {
        internal const string Blueprint="ReleasedExtractionTool";
        internal static Entity CreateFresh(EntityFactory factory)
        {
            if(MaterialProcessRegistry.Validate(factory).Count!=0)return null;
            var source=MaterialProcessTemplate.Capture(factory,Blueprint,true);
            if(source==null)return null;
            foreach(var dependency in new[]{"RecoveredIronBlank","CinderhookAxeHeadComponent","FieldHaftComponent","SalvagedTimber","IronSpikeComponent"})
                if(MaterialProcessTemplate.Capture(factory,dependency,true)==null)return null;
            var item=CinderholdCompositionBuilder.Create(factory,Blueprint);
            return item!=null && PreparationActions.Fresh(item,Blueprint) && source.Matches(item)
                && item.GetPart<PhysicsPart>().Weight==5 && item.GetPart<CommercePart>()?.Value==46
                && item.GetPart<MaterialProcessInputPart>()?.ProcessIds=="dismantle,reclaim"?item:null;
        }

        internal static void StockWorkshopCrate(Zone zone, CinderholdCompositionPlan plan, EntityFactory factory)
        {
            var workshop = plan.Rooms.Single(room => room.Role == "ForgeWorkshop");
            var cell = zone.GetCell(workshop.X + workshop.Width - 3, workshop.Y + workshop.Height - 3);
            if (cell is not { IsInterior: true } || cell.Objects.Count != 2) return;
            var crate = cell.Objects.FirstOrDefault(item => item.BlueprintName == "Crate");
            if (crate?.GetPart<ContainerPart>() is not { IsLocked: false } container || container.Contents.Count != 0
                || crate.GetPart<RenderPart>() is not { Visible: true } render
                || crate.GetPart<ExaminablePart>() is not { } examine
                || !cell.Objects.Any(item => item.BlueprintName == "StoneFloor")) return;

            const string spikeBlueprint = "IronSpikeComponent", clayBlueprint = "DryClaySpoil";
            var spikeTemplate = MaterialProcessTemplate.Capture(factory, spikeBlueprint, true);
            var clayTemplate = MaterialProcessTemplate.CaptureFixedHarvest(factory, clayBlueprint);
            if (spikeTemplate == null || clayTemplate == null) return;
            var spike = CinderholdCompositionBuilder.Create(factory, spikeBlueprint);
            var clay = CinderholdCompositionBuilder.Create(factory, clayBlueprint);
            if (!PreparationActions.Fresh(spike, spikeBlueprint) || !spikeTemplate.Matches(spike)
                || !PreparationActions.Fresh(clay, clayBlueprint) || !clayTemplate.Matches(clay)
                || clay.GetPart<SiftableStockPart>()?.Contents != "FireClay:2:0;CoarseGrit:1:2"
                || spike.ID == clay.ID || zone.GetReadOnlyEntities().Any(item => item.ID == spike.ID || item.ID == clay.ID)
                || zone.GetEntityCell(crate) != cell || cell.Objects.Count != 2 || !cell.Objects.Contains(crate)
                || !cell.Objects.Any(item => item.BlueprintName == "StoneFloor")
                || crate.GetPart<ContainerPart>() != container || container.IsLocked || container.Contents.Count != 0
                || crate.GetPart<RenderPart>() != render || !render.Visible || crate.GetPart<ExaminablePart>() != examine
                || !container.AddExactItem(spike)) return;
            if (!container.AddExactItem(clay))
            {
                container.RemoveItem(spike);
                return;
            }

            render.DisplayName = "released salvage crate";
            examine.Text = "Set out for reuse. Take what you need. A sieve separates usable clay from the grit in dry clay spoil.";
        }
    }
}

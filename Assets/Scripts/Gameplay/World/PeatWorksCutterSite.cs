using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    internal static class PeatWorksCutterSite
    {
        internal const string CutterBlueprint = "PeatCutter";
        internal const string CutterName = "Ressa";
        internal const int HomeX = 55, HomeY = 5, RigX = 56, RigY = 5;

        internal static void TryInstall(Zone zone, OverworldZoneManager manager)
        {
            if (zone.ZoneID != SoddenDistrictPlan.WorksZoneID || manager.CachedZones.ContainsKey(zone.ZoneID)
                || !SoddenDistrict.Eligible(manager, zone.ZoneID)) return;

            var rigs = zone.GetCell(RigX, RigY).Objects.Where(owner => DamagedRig(owner, zone)).Take(2).ToArray();
            var floor = UnoccupiedHomeFloor(zone);
            if (rigs.Length != 1 || floor == null) return;
            var rig = rigs[0];

            Entity cutter = null;
            bool placing = false, admitted = false;
            try
            {
                cutter = manager.Factory.CreateEntity(CutterBlueprint);
                if (cutter?.BlueprintName != CutterBlueprint || string.IsNullOrEmpty(cutter.ID) || cutter.SpatialZone != null
                    || !LocalGatheringClaims.Alive(cutter) || !cutter.HasTag("Creature") || cutter.HasTag("Player")
                    || FactionManager.GetFaction(cutter) != "Villagers" || cutter.HasPart<SpatialFootprintPart>()
                    || cutter.HasPart<PeatWorksCutterPart>() || cutter.GetPart<InventoryPart>()?.ParentEntity != cutter
                    || cutter.GetPart<ExaminablePart>()?.ParentEntity != cutter
                    || cutter.GetPart<RenderPart>() is not { Visible: true } render || render.ParentEntity != cutter
                    || cutter.GetPart<BrainPart>() is not { } brain || brain.ParentEntity != cutter
                    || cutter.GetPart<PhysicsPart>() is not { Takeable: false, Solid: true, InInventory: null, Equipped: null } physics
                    || physics.ParentEntity != cutter || zone.GetReadOnlyEntities().Any(owner => owner.ID == cutter.ID)
                    || UnoccupiedHomeFloor(zone) != floor || !DamagedRig(rig, zone)
                    || zone.GetCell(RigX, RigY).Objects.Count(owner => DamagedRig(owner, zone)) != 1) return;

                render.DisplayName = CutterName;
                brain.Passive = true;
                brain.Wanders = brain.WandersRandomly = false;
                brain.Stay(HomeX, HomeY);
                var role = new PeatWorksCutterPart { Rig = rig };
                cutter.AddPart(role);
                placing = true;
                var home = zone.GetCell(HomeX, HomeY);
                admitted = zone.AddEntity(cutter, HomeX, HomeY) && role.IsCurrent(zone)
                    && zone.GetEntityCell(cutter) == home && home.Objects.Count == 2 && home.Objects.Contains(floor)
                    && !zone.TileState.Has(HomeX, HomeY) && zone.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Count == 1
                    && zone.GetCell(RigX, RigY).Objects.Count(owner => DamagedRig(owner, zone)) == 1;
            }
            catch (Exception error)
            {
                Diag.Record("worldgen", "PeatWorksCutterRefused", payload: new { error = error.GetType().Name });
            }
            finally
            {
                if (placing && !admitted && cutter?.SpatialZone == zone) zone.RemoveEntity(cutter);
            }
        }

        private static Entity UnoccupiedHomeFloor(Zone zone)
            => zone.GetCell(HomeX, HomeY) is { IsInterior: true } home && !home.BlocksMovement()
                && !zone.TileState.Has(HomeX, HomeY) && home.Objects.Count == 1
                && home.Objects[0].BlueprintName == "StoneFloor"
                && zone.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Count == 0 ? home.Objects[0] : null;

        internal static bool DamagedRig(Entity rig, Zone zone) => RigAtSite(rig, zone) && !rig.GetPart<RepairablePart>().Repaired;

        internal static bool RigAtSite(Entity rig, Zone zone) => zone?.ZoneID == SoddenDistrictPlan.WorksZoneID
            && rig?.GetProperty(SoddenDistrictBuilder.RoleKey) == "field-work-rig"
            && WorldResourceActions.Ground(rig, zone) && zone.GetEntityPosition(rig) == (RigX, RigY)
            && WorldResourceActions.ExactGround(zone, PreparationActions.Escaped(rig)) == rig
            && FieldWorkRigRules.Payload(rig) && rig.HasPart<RepairablePart>()
            && !rig.HasPart<DraggedPart>();
    }

    /// <summary>Binds a visiting cutter to the original rig at Peat Works.</summary>
    public sealed class PeatWorksCutterPart : Part, IDescribeQuickWorldState, IMenuStatus, IInventoryActionReceiptOwner, ITraderStockPolicy
    {
        public override string Name => "PeatWorksCutter";
        public Entity Rig;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 36;

        internal bool IsCurrent(Zone zone) => AtOriginalRig(zone) && !Rig.GetPart<RepairablePart>().Repaired;

        internal bool AtOriginalRig(Zone zone) => PeatWorksCutterSite.RigAtSite(Rig, zone)
            && ParentEntity?.GetPart<PeatWorksCutterPart>() == this
            && LocalGatheringClaims.Ground(ParentEntity, zone, PeatWorksCutterSite.CutterBlueprint)
            && LocalGatheringClaims.Alive(ParentEntity)
            && WorldResourceActions.ExactGround(zone, PreparationActions.Escaped(ParentEntity)) == ParentEntity;

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<PeatWorksCutterPart>() == this
            && (PeatWorksClayOrderPart.RoleCommand(command) || LocalCarrierOutfitting.IsCommand(command));

        public bool AllowsTrade(Entity item, bool fromTrader) => ParentEntity?.SpatialZone is not { } zone
            || zone.ZoneID != SoddenDistrictPlan.WorksZoneID
            || (fromTrader ? !PeatWorksClayOrderPart.ReservesTradeStock(ParentEntity, item, zone)
                : !PeatWorksClayOrderPart.AcceptsClay(item, zone));

        public override bool HandleEvent(GameEvent e) => PeatWorksClayOrderPart.HandleCutter(this, e);

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (PeatWorksClayOrderPart.At(context.Zone) is { } order && order.Buyer == ParentEntity)
                order.AppendMenuStatus(context, lines);
        }

        public string DescribeState(DescribeContext context)
        {
            var order = PeatWorksClayOrderPart.At(context.Zone);
            string status = order?.Buyer == ParentEntity ? order.DescribeState(context) : null;
            status ??= IsCurrent(context.Zone) && RepairRecipeRegistry.Get(FieldWorkRigRules.Recipe) is { } recipe
                ? $"{PeatWorksCutterSite.CutterName} cuts peat in Sumphold. She is looking over the old rig. Repair it with {Rig.GetPart<RepairablePart>().Bill(recipe)}."
                : null;
            if (context.Viewer?.HasTag("Player") != true || !WorldResourceActions.Nearby(context.Viewer, ParentEntity, context.Zone)
                || !RouteWorkMenu.Visible(context.Zone.GetEntityCell(ParentEntity))) return status;
            string kit = LocalCarrierOutfitting.Describe(ParentEntity);
            return status == null ? kit : status + "\n" + kit;
        }
    }
}

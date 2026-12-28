using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>One fixed stall. Structural repair restores its ordinary ShadePart.
    /// The table beneath the cloth can then be used during showers like a camp awning.</summary>
    public sealed class BinderyAwningPart : Part, IDescribeQuickWorldState, IDescribeUseRows, IInventoryActionReceiptOwner
    {
        internal const string Marker = "Quillhold.Bindery";
        internal const string Recipe = "bindery-awning";

        internal static Entity Create(CavesOfOoo.Data.EntityFactory factory)
        {
            var awning = Zone.FixedCanopy(factory, Marker, "binder’s awning",
                "Waxed cloth stretched over a book stall. A row of unbound pages lies beneath it.");
            if (awning == null) return null;
            awning.AddPart(new CompositionPart { MaterialsRaw = "Wood,Fiber" });
            awning.AddPart(new RepairablePart { RecipeId = Recipe });
            awning.AddPart(new BinderyAwningPart());
            awning.AddPart(new InstallationMarkerPart { InstallationId = Marker, RetainZone = true });
            return awning;
        }

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 42;

        public string DescribeState(DescribeContext context)
        {
            var stall = ParentEntity;
            var zone = stall?.SpatialZone;
            if (context.Owner != stall || zone == null || zone.GetEntityCell(stall) is not { } cell) return null;
            bool shower = RegionalWeather.Current(zone, WorldClock.CurrentTick, RegionalWeather.PolicyVersion).Raining;
            if (shower && !cell.IsInterior && !ShadePart.CanopyFromAbove(zone, cell))
                return "Raindrops spatter the open pages.";
            if (!Working(zone)) return null;
            return shower ? "Rain beads on the cloth above the pages. There’s room to air out gear."
                : "The books lie open under the taut cloth.";
        }

        bool Working(Zone zone) => LocalGatheringClaims.Ground(ParentEntity, zone, "CampAwning")
            && ParentEntity.GetPart<BinderyAwningPart>() == this
            && ParentEntity.GetPart<RepairablePart>() is { RecipeId: Recipe, Repaired: true }
            && ParentEntity.GetPart<ShadePart>() is { Radius: >= 1, Shading: true } shade && shade.IntactCanopy();

        internal IEnumerable<RouteWorkMenu.Entry> DryingChoices(Entity actor, Zone zone, Entity selected = null) =>
            FairWeatherDryingPart.ChoicesAt(ParentEntity, actor, zone, () => Working(zone)
                && FairWeatherDryingPart.DryFooting(zone.GetEntityCell(ParentEntity), zone),
                underCover: true, coverName: "the binder’s awning",
                coveredPrefix: FairWeatherDryingPart.AwningPrefix, selected: selected);

        public bool OwnsInventoryReceipt(string command) =>
            command?.StartsWith(FairWeatherDryingPart.AwningPrefix, StringComparison.Ordinal) == true;

        public void AddUseRows(Entity actor, Zone zone, InventoryActionList rows) =>
            RouteWorkMenu.Rows(ParentEntity, actor, zone, rows, DryingChoices(actor, zone), false);

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, e.GetParameter<InventoryActionList>("Actions"),
                    DryingChoices(actor, zone), true);
            }
            if (e.ID != "InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))
                || !RouteWorkMenu.Act(ParentEntity, e)) return true;
            e.Handled = true;
            return false;
        }
    }

    public sealed partial class RoadTravelerPart
    {
        // Older travelers have no assigned stall. They retain the original errand.
        public Entity Awning;

        internal bool AtStall() => Awning != null && ParentEntity?.SpatialZone is { } zone && zone.ZoneID == Home
            && string.IsNullOrEmpty(WorkID) && !ParentEntity.HasPart<JourneyPart>()
            && (WorldResourceActions.Nearby(ParentEntity, Awning, zone)
                || zone.GetEntityCell(ParentEntity) is { Level: WalkLevel.Ground } at && at.X == HomeX && at.Y == HomeY);

        // Nobody on the road can tell that a player has repaired the roof in their absence.
        internal bool NeedsPanel => Awning == null || MyTrip(ParentEntity.GetPart<JourneyPart>())
            || AtStall() && LocalGatheringClaims.Ground(Awning, ParentEntity.SpatialZone)
                && Awning.GetPart<RepairablePart>() is { RecipeId: BinderyAwningPart.Recipe, Repaired: false };

        internal bool CanMend(Entity target, Zone zone) => target == Awning && AtStall()
            && zone == ParentEntity.SpatialZone && target.HasPart<BinderyAwningPart>()
            && target.GetPart<ShadePart>()?.Shading == true && LocalGatheringClaims.Ground(target, zone)
            && LocalLabor.Ready(ParentEntity, target, WorldClock.CurrentTick) && LocalLabor.Sound(target)
            && WorldResourceActions.ActorCurrent(ParentEntity, zone)
            && ParentEntity.GetPart<BrainPart>() is { InConversation: false, PartyLeader: null } brain
            && brain.PeekGoal()?.IsBusy() != true && !TradeSystem.TraderUnableToTrade(ParentEntity, out _)
            && SpreadActorContext.Nearest(ParentEntity, zone, Math.Min(8, brain.SightRadius),
                other => FactionManager.IsHostile(other, ParentEntity)) == null;

        internal void MendAwning()
        {
            var actor = ParentEntity;
            if (!NeedsPanel || !HasGoods() || !CanMend(Awning, actor.SpatialZone)) return;
            BusinessAction.Try(tx => tx.TryClaimAction(actor)
                && Awning.GetPart<RepairablePart>().MendAtWork(this, actor.SpatialZone, tx));
        }

        string StallNews()
        {
            var zone = ParentEntity.SpatialZone;
            if (!LocalGatheringClaims.Ground(Awning, zone)
                || Awning.GetPart<ShadePart>() is not { } shade || !shade.IntactCanopy())
                return "My books need a roof again.";
            string work = Awning.GetPart<RepairablePart>()?.RepairedBy == ParentEntity
                ? "I braced the awning with that panel." : "Someone braced my awning while I was busy.";
            if (HasGoods()) work += " Now I’ve a spare panel.";
            return work + (RegionalWeather.Current(zone, WorldClock.CurrentTick, RegionalWeather.PolicyVersion).Raining
                ? " Hear the rain? It’s hitting the cloth instead of my books."
                : " The next shower won’t reach the books.");
        }
    }
}

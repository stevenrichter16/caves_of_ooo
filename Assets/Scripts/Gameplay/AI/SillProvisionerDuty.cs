namespace CavesOfOoo.Core
{
    /// <summary>The Larder uses the provisioner's saved post and its physical shop counter.</summary>
    internal static class SillProvisionerDuty
    {
        internal static bool IsCounter(Entity counter, Zone zone)
            => counter?.BlueprintName == "MarketStall" && FindCounter(zone, out _, out _) == counter;

        internal static bool TryAttend(BrainPart brain, Zone zone)
        {
            var actor = brain.ParentEntity;
            if (actor.BlueprintName != "Provisioner" || zone?.ZoneID != SillCourtComposition.ZoneID) return false;
            var band = WorldClock.GetBand(WorldClock.CurrentTick);
            if ((band != DayBand.Dawn && band != DayBand.Height)
                || FindCounter(zone, out var keeper, out var home) == null || keeper != actor) return false;

            if (brain.Target != null || brain.InConversation || !string.IsNullOrEmpty(actor.GetProperty("WhenBoredReturnToOnce"))
                || TradeSystem.TraderUnableToTrade(actor, out _) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || actor.HasEffect<RootedEffect>() || actor.GetEffect<GrappledEffect>()?.Broken == false
                || DragSystem.IsDragging(actor) || DragSystem.IsBeingDragged(actor)
                || actor.GetPart<CivilianCourtesyPart>()?.HoldingStationReturn(zone) == true) return true;

            brain.CurrentState = AIState.Idle;
            var at = zone.GetEntityCell(actor);
            if (at == home)
            {
                actor.RemoveEffect<SittingEffect>();
                return true;
            }
            if (!zone.CanPlaceFootprint(actor, home.X, home.Y)) return true;
            var route = FindPath.Search(zone, at.X, at.Y, home.X, home.Y, actor: actor);
            if (!route.Usable || route.Steps.Count == 0) return true;

            // Standing releases the exact furniture reservation. On subsequent
            // turns take just one ordinary step, so a new threat or duty can win.
            if (actor.HasEffect<SittingEffect>()) actor.RemoveEffect<SittingEffect>();
            else
            {
                var step = route.Steps[0];
                MovementSystem.TryMoveDetailed(actor, zone, step.dx, step.dy);
            }
            return true;
        }

        static Entity FindCounter(Zone zone, out Entity keeper, out Cell home)
        {
            keeper = null;
            home = null;
            var world = WorldLocationContext.For(zone);
            if (world == null || zone != world.ActiveZone || !StationReadiness.CurrentZone(zone)
                || !SillCourtComposition.MatchesSite(world, zone.ZoneID)) return null;

            foreach (var trader in zone.GetReadOnlyEntitiesWithPart<TraderPart>())
            {
                if (trader.BlueprintName != "Provisioner") continue;
                if (keeper != null) return null;
                keeper = trader;
            }
            var brain = keeper?.GetPart<BrainPart>();
            if (brain?.Staying != true || brain.PartyLeader != null || keeper.HasEffect<RecruitedEffect>()
                || !WorldResourceActions.Ground(keeper, zone) || !LocalGatheringClaims.Alive(keeper)
                || keeper.GetPart<InventoryPart>()?.ParentEntity != keeper
                || keeper.GetPart<ConversationPart>()?.ConversationID != "Shop_Provisioner"
                || keeper.GetPart<TraderPart>().StockTable != "ProvisionerStock" || !MerchantStockService.ManagesStaples(keeper))
                return null;
            string settlement = keeper.GetProperty("SettlementId");
            if (!string.IsNullOrEmpty(settlement) && settlement != zone.ZoneID) return null;

            // Before their first turn the brain has not recorded the spawn cell yet.
            home = brain.HasStartingCell ? zone.GetCell(brain.StartingCellX, brain.StartingCellY) : zone.GetEntityCell(keeper);
            if (home == null) return null;
            Entity counter = null;
            // Both orientations of the stamped shop put the counter two cells from K,
            // with a stone wall at the keeper's back. Older posts can have bare grass.
            for (int direction = -1; direction <= 1; direction += 2)
            {
                var cell = zone.GetCell(home.X + 2 * direction, home.Y);
                if (cell == null) continue;
                foreach (var candidate in cell.Objects)
                {
                    if (candidate.BlueprintName != "MarketStall") continue;
                    if (counter != null || !WorldResourceActions.Ground(candidate, zone)
                        || !candidate.GetPart<PhysicsPart>().Solid || candidate.HasPart<DraggedPart>()
                        || zone.GetCell(home.X - direction, home.Y)?.Objects.Exists(e => e.BlueprintName == "StoneWall") != true)
                        return null;
                    counter = candidate;
                }
            }
            return counter;
        }
    }
}

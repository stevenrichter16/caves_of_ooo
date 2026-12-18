namespace CavesOfOoo.Core
{
    // One exposed drop on a particular piece of wild food. The meal remains
    // edible. No search job, remembered destination or off-screen population.
    public sealed class WindfallJuicePart : Part, IDescribeQuickWorldState
    {
        public override string Name => "WindfallJuice";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 37;
        public string Grove;
        public int X, Y, Year;
        public bool Sipped, Taken;
        internal static event System.Action<Entity,Entity> Fed;

        public override bool HandleEvent(GameEvent e)
        {
            if(!Taken && e.ID=="Taken" && e.GetParameter<Entity>("Item")==ParentEntity)
            {
                // A vetoed pickup must leave the wild fruit exactly as found.
                if(e.GetParameter<Inventory.InventoryTransaction>("InventoryTransaction") is { } tx)
                    tx.ApplyAtCommit(()=>Taken=true,()=>Taken=false);
                else Taken=true;
            }
            return true;
        }

        internal bool OnGround(Zone zone)
        {
            var fruit=ParentEntity;
            return !Taken && zone!=null && zone.ZoneID==Grove && WorldResourceActions.Ground(fruit,zone)
                && zone.GetEntityCell(fruit)==zone.GetCell(X,Y) && fruit.HasPart<FoodPart>()
                && fruit.GetPart<RenderPart>()?.Visible==true && !fruit.HasEffect<BurningEffect>()
                && fruit.GetPart<ThermalPart>()?.IsAflame!=true && !SecondExplorationActions.Special(fruit)
                && !LocalPorterReservationPart.Blocks(fruit);
        }

        internal bool Fresh(Zone zone)
        {
            if(Sipped || !OnGround(zone) || WorldLocationContext.For(zone)?.ActiveZone!=zone) return false;
            var now=RegionalWeather.Current(zone,WorldClock.CurrentTick,RegionalWeather.PolicyVersion);
            return now.Valid && now.Season==2 && now.Window/RegionalWeather.CycleWindows+1==Year;
        }

        public string DescribeState(DescribeContext context)
        {
            if(context==null || context.Owner!=ParentEntity || !OnGround(context.Zone) ||
                !WorldResourceActions.DisclosedGroundOccupant(ParentEntity,context.Zone,context.Zone.GetCell(X,Y))) return null;
            if(Sipped) return "Pale wing dust marks the skin. The fruit is still good to eat.";
            return Fresh(context.Zone) ? "A drop of juice may draw a lantern-moth. You can still eat the fruit afterward." : null;
        }

        // Reconsider the actual food at each idle decision. No target lives
        // past this action. Its observer is the animal, independent of player FOV.
        internal static bool TryFeed(BrainPart brain,Zone zone)
        {
            var animal=brain.ParentEntity;
            if(animal.BlueprintName!="GroveLanternMoth" || !brain.Passive || !brain.Wanders || brain.Staying
                || brain.PartyLeader!=null || brain.Target!=null || animal.HasTag("Player")
                || animal.GetPart<StatusEffectsPart>()?.IsActionBlocked()==true
                || !WorldResourceActions.ActorCurrent(animal,zone)
                || TurnManager.Active?.CurrentActor!=animal || brain.PeekGoal() is not BoredGoal) return false;
            var candidates=zone.GetReadOnlyEntitiesWithPart<WindfallJuicePart>();
            if(candidates.Count==0) return false;
            return Approach(brain,zone,animal,candidates);
        }

        static bool OpenCorner(Zone zone,Cell from,Cell to) =>
            from.X==to.X || from.Y==to.Y || !zone.GetCell(from.X,to.Y).IsSolid() || !zone.GetCell(to.X,from.Y).IsSolid();

        // Keep the pathfinding callbacks off the ordinary idle path.
        static bool Approach(BrainPart brain,Zone zone,Entity animal,System.Collections.Generic.IReadOnlyList<Entity> candidates)
        {
            var from=zone.GetEntityCell(animal);
            WindfallJuicePart meal=null;
            int best=int.MaxValue;
            (int dx,int dy) step=default;
            bool Accessible(Cell c)=>!PlacementCheck.Hazard(zone,c);
            bool Reachable(WindfallJuicePart food)
            {
                if(!food.Fresh(zone)) return false;
                var to=zone.GetCell(food.X,food.Y);
                return !to.BlocksMovement() && Accessible(to) && AIHelpers.HasLineOfSight(zone,from.X,from.Y,to.X,to.Y)
                    && (!AIHelpers.IsAdjacent(from.X,from.Y,to.X,to.Y) || OpenCorner(zone,from,to));
            }
            for(int i=0;i<candidates.Count;i++)
            {
                var fruit=candidates[i];
                int d=SpatialQuery.Distance(zone,animal,fruit);
                if(d<1 || d>brain.SightRadius || d-1>best) continue;
                var food=fruit.GetPart<WindfallJuicePart>();
                if(!Reachable(food)) continue;
                int steps=0;
                (int dx,int dy) first=default;
                if(d>1)
                {
                    var to=zone.GetEntityCell(fruit);
                    var path=FindPath.ToContact(zone,animal,fruit,maxNodes:64,avoidHazards:true,
                        canContact:c=>Accessible(c) && OpenCorner(zone,c,to));
                    if(!path.Usable || path.Steps.Count==0 || path.Steps.Count>=brain.SightRadius) continue;
                    steps=path.Steps.Count;
                    first=path.Steps[0];
                }
                if(steps>best || steps==best && string.CompareOrdinal(fruit.ID,meal.ParentEntity.ID)>=0) continue;
                best=steps;
                step=first;
                meal=food;
            }
            if(meal==null) return false;
            if(best>0)
            {
                var dest=zone.GetCell(from.X+step.dx,from.Y+step.dy);
                if(!MovementSystem.TryMoveChecked(animal,zone,step.dx,step.dy,
                    ()=>zone.GetEntityCell(animal)==from && Reachable(meal) && Accessible(dest)
                    && zone.CanPlaceFootprint(animal,dest.X,dest.Y)
                    && OpenCorner(zone,from,dest)))
                    return false;
                brain.CurrentState=AIState.Wander;
                return true;
            }
            if(SpatialQuery.Distance(zone,animal,meal.ParentEntity)!=1 || !Accessible(from)) return false;
            brain.CurrentState=AIState.Idle;
            meal.Sipped=true;
            var landing=zone.GetCell(meal.X,meal.Y);
            ZoneRenderHooks.MarkCellDirty(landing,"Windfall sipped");
            if(WorldResourceActions.DisclosedGroundOccupant(animal,zone,from)
                && WorldResourceActions.DisclosedGroundOccupant(meal.ParentEntity,zone,landing))
            {
                MessageLog.Add("A lantern-moth sips the juice. The fruit is still good to eat.");
                ZoneRenderHooks.MarkCellDirty(from,"Lantern-moth feeding");
                Fed?.Invoke(animal,meal.ParentEntity);
            }
            return true;
        }
    }
}

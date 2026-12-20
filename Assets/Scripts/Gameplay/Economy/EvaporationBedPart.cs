using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A shallow pool fed by a natural seep. One deposit can dry
    /// here. Until it is scraped the bed cannot take a new charge.</summary>
    public sealed class EvaporationBedPart : GatheringSitePart
    {
        public string Liquid, Site;
        public int X, Y, Charge, Supplied, Dried;
        public bool Crusted;

        bool Intact()
        {
            var zone = ParentEntity?.SpatialZone;
            return zone != null && zone.ZoneID == Site && zone.GetEntityCell(ParentEntity) is { Level: WalkLevel.Ground } at
                && at.X == X && at.Y == Y && LocalGatheringClaims.Ground(ParentEntity, zone)
                && LocalLabor.Sound(ParentEntity) && LiquidSourcePhase.CanDrawWater(zone, ParentEntity)
                && LiquidSourceSafety.IsUnmixedSource(zone, ParentEntity, Liquid)
                && ParentEntity.GetPart<LiquidPoolPart>()?.LiquidId == Liquid;
        }

        internal override bool CanReach(Entity actor) => actor?.SpatialZone is { } zone && ParentEntity?.SpatialZone == zone
            && zone.GetEntityCell(actor) is { Level: WalkLevel.Ground } at
            && at.X == X - InwardX && at.Y == Y - InwardY;

        bool Ready() => Crusted && Intact();
        internal override int Available() => Ready() ? 1 : 0;
        internal override string Condition() => !Intact() ? " cannot be worked."
            : Crusted ? " has a crust ready to scrape."
            : ParentEntity.GetPart<LiquidPoolPart>().Volume < Charge ? " needs more liquid." : " is drying.";

        internal void Review(bool fill)
        {
            if (Charge <= 0 || Crusted || !Intact()) return;
            var pool = ParentEntity.GetPart<LiquidPoolPart>();
            if (pool.Volume < 0) return;
            if (fill)
            {
                if (pool.Volume >= Charge || Supplied > int.MaxValue - Charge) return;
                Supplied += Charge - pool.Volume;
                pool.Volume = Charge;
            }
            else
            {
                if (pool.Volume < Charge || Dried == int.MaxValue) return;
                pool.Volume -= Charge;
                Dried++;
                Crusted = true;
            }
            var zone = ParentEntity.SpatialZone;
            ParentEntity.GetPart<TileStateSourcePart>()?.RefreshCoating(zone, X, Y);
            ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(ParentEntity), "Evaporation bed");
        }

        internal override bool StageHarvest(Entity worker, Entity[] products, InventoryTransaction tx) =>
            products.Length == 1 && StageScrape(worker, products[0].BlueprintName, tx);

        internal bool StageScrape(Entity worker, string goods, InventoryTransaction tx)
        {
            var source = ParentEntity;
            var zone = source.SpatialZone;
            var cell = zone.GetEntityCell(source);
            bool Valid() => source.GetPart<EvaporationBedPart>() == this && Ready() && CanReach(worker);
            if (!Valid()) return false;
            tx.BeforeCommit(Valid);
            tx.ApplyAtCommit(() => Crusted = false, () => Crusted = true);
            tx.AfterCommit(() =>
            {
                ZoneRenderHooks.MarkCellDirty(cell, "Scraped bed");
                if (!MessageLog.CanObserve(worker) || !MessageLog.CanObserve(source)) return;
                MessageLog.Add($"The {worker.GetDisplayName()} scrapes one measure from the {source.GetDisplayName()}.");
                EntityVisualHooks.EmitTool(worker, zone, cell, ToolGesture.Scrape, goods);
            });
            return true;
        }
    }

    /// <summary>Dawn admits one charge. At high sun a full charge dries.
    /// Drawing from the pool can cost the keeper a batch.</summary>
    public sealed class EvaporationCyclePart : Part, IWorldAppointment
    {
        public Entity Source;
        public int NextTick = WorldClock.BandLengthTicks;
        public bool FillNext;
        string IWorldAppointment.AppointmentID => "evaporate." + Source?.ID;
        int IWorldAppointment.Due => NextTick;
        void IWorldAppointment.Review(int tick)
        {
            int wait = FillNext ? WorldClock.BandLengthTicks : WorldClock.DayLengthTicks - WorldClock.BandLengthTicks;
            NextTick = tick > int.MaxValue - wait ? -1 : tick + wait;
            Source?.GetPart<EvaporationBedPart>()?.Review(FillNext);
            FillNext = !FillNext;
        }
    }
}

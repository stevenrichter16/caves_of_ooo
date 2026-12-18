namespace CavesOfOoo.Core
{
    // The ice coating owns the timer. The actual river source remembers only
    // which permanent water surface it lost to cold, including over Continue.
    public sealed class RiverIcePart : Part, IDescribeQuickWorldState
    {
        public override string Name => "RiverIce";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 35;
        public int X,Y;
        public string Origin,SourceId;

        internal static bool Flowing(Entity source) => source?.BlueprintName=="WaterPuddle"
            && source.HasTag("Terrain") && source.HasTag("Water")
            && (source.HasTag("FlowsEast") || source.HasTag("FlowsSouth"))
            && source.GetPart<LiquidPoolPart>() is { LiquidId:"water", Volume:>0 }
            && source.GetPart<PhysicsPart>() is { Solid:false, Takeable:false };

        static Entity Source(Zone zone,Cell cell)
        {
            Entity source=null;
            foreach(var entity in cell.Objects)
            {
                if(!entity.HasPart<LiquidPoolPart>())continue;
                if(source!=null || !Flowing(entity) || zone.GetEntityCell(entity)!=cell
                    || !WorldResourceActions.Ground(entity,zone))return null;
                source=entity;
            }
            return source;
        }

        internal static void Remember(Zone zone,int x,int y)
        {
            var layers=zone.TileState.Get(x,y)?.Coatings;
            if(layers==null || layers.Count!=1 || layers[0].Id!="water"
                || layers[0].Turns!=ZoneTileState.Permanent || !string.IsNullOrEmpty(layers[0].ProjectionOwnerId))return;
            var source=Source(zone,zone.GetCell(x,y));
            if(source!=null && !source.HasPart<RiverIcePart>())
                source.AddPart(new RiverIcePart {Origin=zone.ZoneID,X=x,Y=y,SourceId=source.ID});
        }

        internal bool At(Zone zone,Cell cell) => zone!=null && Origin==zone.ZoneID && cell==zone.GetCell(X,Y)
            && cell!=null && ParentEntity!=null && ParentEntity.ID==SourceId && Source(zone,cell)==ParentEntity;

        public string DescribeState(DescribeContext context)
        {
            if(context?.Zone is not { } zone || context.Owner!=ParentEntity || !At(zone,zone.GetCell(X,Y)))return null;
            int turns=zone.TileState.CoatingTurns(X,Y,"ice");
            return turns<=0 ? null : $"Slippery ice. {turns} "+(turns==1 ? "turn left." : "turns left.");
        }

        // Expiry and a heat reaction can reveal the water. Clearing a tile
        // explicitly discards the marker without projecting new water.
        internal static RiverIcePart Detach(Zone zone,int x,int y)
        {
            var cell=zone.GetCell(x,y);
            foreach(var owner in cell.Objects)
            {
                if(owner.GetPart<RiverIcePart>() is not { } ice)continue;
                bool present=ice.At(zone,cell);
                owner.RemovePart(ice);
                if(present)return ice;
            }
            return null;
        }

        internal void Thaw(Zone zone,int x,int y)
        {
            if(zone.ZoneID!=Origin || X!=x || Y!=y || zone.TileState.HasCoating(x,y,"ice"))return;
            var cell=zone.GetCell(x,y);
            var source=Source(zone,cell);
            if(source==null || source.ID!=SourceId)return;
            zone.TileState.WriteCoating(x,y,"water",ZoneTileState.Permanent);
            if(source.HasPart<RiverClayShelfPart>())RiverClayShelfPart.DirtyReach(cell);
        }
    }
}

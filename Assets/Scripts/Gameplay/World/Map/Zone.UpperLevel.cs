using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        // The same entity index, tag buckets, part owners and turn list serve
        // both floors. Ordinary zones never allocate a second grid.
        public UpperLevelLayout UpperLayout { get; private set; }
        // Exposure and light query every column, including empty ones. Use
        // the same bounded, row-major keys as the ground dirty set. Keep
        // the sparse collection in the layout's installation order.
        private Dictionary<int,Cell> upper;
        internal Dictionary<int,Cell>.ValueCollection UpperCells => upper.Values;

        public WalkLevel LevelOf(Entity entity)
            => upper!=null && entity!=null && _entityCells.TryGetValue(entity,out var cell)
                ? cell.Level : WalkLevel.Ground;

        public Cell GetCell(int x,int y,WalkLevel level)
        {
            if (level==WalkLevel.Ground) return GetCell(x,y);
            return level==WalkLevel.Upper && upper!=null && (uint)x<Width && (uint)y<Height &&
                upper.TryGetValue(y*Width+x,out var cell) ? cell : null;
        }

        // Installation is atomic. An existing floor cannot be replaced from
        // under an occupant. Empty terrain remains available for rendering.
        public bool TryInstallUpperLevel(UpperLevelLayout layout) => InstallUpperLevel(layout,false);

        internal bool InstallUpperLevel(UpperLevelLayout layout,bool loading,List<Entity> lifting=null)
        {
            if (layout==null || layout.Frozen || layout.Count==0 || upper!=null) return false;
            foreach (var pair in layout.Supports)
            {
                var (x,y)=pair.Key;
                if (loading || pair.Value!=UpperSupport.Solid) continue;
                var ground=Cells[x,y];
                foreach (var item in ground.Occupants)
                    if (item==null || item.BlueprintName!="Grass" && lifting?.Contains(item)!=true) return false;
            }
            var cells=new Dictionary<int,Cell>(layout.Count);
            foreach (var pair in layout.Supports)
            {
                var (x,y)=pair.Key;
                cells.Add(y*Width+x,new Cell(x,y,this,WalkLevel.Upper));
                if (pair.Value==UpperSupport.Solid) Cells[x,y].IsFoundation=true;
            }
            layout.Freeze();
            upper=cells;
            UpperLayout=layout;
            return true;
        }

        public bool CanPlaceOnLevel(Entity actor,int x,int y,WalkLevel level)
            => CanPlaceFootprintCore(actor,x,y,false,null,false,false,level);

        internal bool CanPlanFootprint(Entity actor,int x,int y,WalkLevel level,
            bool ignoreCreatures,bool allowOperableDoors=false)
            => CanPlaceFootprintCore(actor,x,y,ignoreCreatures,null,allowOperableDoors,false,level);

        public Cell StepDestination(Cell from,int x,int y)
        {
            if (from==null || from.ParentZone!=this) return null;
            if (UpperLayout==null) return GetCell(x,y);
            return UpperLayout.TryStep((from.X,from.Y,from.Level),x-from.X,y-from.Y,out var next)
                ? GetCell(x,y,next.level) : null;
        }

        // Resolve once for BeforeMove and revalidate after callbacks. A stair
        // step changes the authoritative anchor exactly once.
        internal bool CommitStep(Entity actor,Cell from,Cell to)
        {
            if (UpperLayout==null) return MoveEntity(actor,to.X,to.Y);
            if (GetEntityCell(actor)!=from || StepDestination(from,to.X,to.Y)!=to ||
                !CanPlaceFootprintCore(actor,to.X,to.Y,false,null,false,false,to.Level)) return false;
            if (from.Level==to.Level) return MoveEntity(actor,to.X,to.Y);
            if (actor.GetPart<MultiCellPilotPropPart>()?.IsStationary==true) return false;
            return PlaceEntity(actor,to);
        }
    }
}

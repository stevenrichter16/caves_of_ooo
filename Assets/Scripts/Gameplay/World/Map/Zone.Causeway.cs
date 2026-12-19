using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string TrestleMarker = "Sodden.Trestle";
        internal SoddenCompositionPlan PendingCauseway;
        public bool HasCauseway { get; private set; }

        // Build only after native population, landmarks and encounters are final.
        // A rejected crossing leaves the actual pools and the outside dry way intact.
        internal void FinishCauseway()
        {
            var site = PendingCauseway;
            PendingCauseway = null;
            if (UpperLayout != null || site?.Crossings == null || site.ZoneID != ZoneID) return;
            var layout = new UpperLevelLayout();
            foreach (var span in site.Crossings)
            {
                int left = span.Left, right = span.Right, y = span.Row;
                foreach (int direction in new[] { -1, 1 })
                {
                    int x = direction < 0 ? left : right;
                    for (int i = 0; i <= 2; i++)
                    {
                        var dry = GetCell(x + i*direction, y);
                        if (dry.BlocksMovement() || TileState.Get(dry.X,y) is { IsEmpty:false }
                            || dry.Objects.Exists(e => e.BlueprintName != "Grass" && e.BlueprintName != "Duckboard"))
                            return;
                    }
                    if (!layout.TryAddSurface(x,y,UpperSupport.Solid)
                        || !layout.TryAddStair(x+direction,y,x,y)) return;
                }

                for (int x = left+1; x < right; x++)
                    if (!AddSpan(x,y)) return;

                bool Bay(int center, int side)
                {
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        if (!AddSpan(center+dx,y+side)) return false;
                        if (dx > -2 && dx < 2 && !AddSpan(center+dx,y+2*side)) return false;
                    }
                    return true;
                }
                if (site.Crossings.Count == 1)
                {
                    if (!Bay(left+(right-left)/3,-1) || !Bay(right-(right-left)/3,1)) return;
                }
                else if (!Bay((left+right)/2,y < 12 ? 1 : -1)) return;
            }

            bool AddSpan(int x, int y)
            {
                var below = GetCell(x,y);
                return !below.BlocksMovement() && TileState.HasCoating(x,y,"bog-mire")
                    && below.Objects.Exists(e => e.BlueprintName=="MirePool" && e.HasPart<LiquidPoolPart>())
                    && layout.TryAddSurface(x,y,UpperSupport.Span);
            }

            if (!TryInstallUpperLevel(layout)) return;
            bool accepted = false;
            try
            {
                var reached = SurfaceReach(GetCell(0,site.WestY), true);
                if (!reached.Contains(GetCell(Width-1,site.EastY)) || !reached.Contains(GetCell(site.NorthX,0))
                    || !reached.Contains(GetCell(site.SouthX,Height-1)) || !reached.Contains(GetCell(Width/2,Height/2))
                    || !reached.Contains(GetCell(site.FocalX,site.FocalY))) return;
                foreach (var e in GetReadOnlyEntities())
                    if (e.HasPart<StairsDownPart>() && !reached.Contains(GetEntityCell(e))) return;
                foreach (var cell in UpperCells)
                {
                    if (!reached.Contains(cell)) return;
                    if (layout.TryStair(cell.X,cell.Y,out var foot)
                        && !reached.Contains(GetCell(foot.x,foot.y))) return;
                }

                // Only an existing loose, walkable sack can move to the outer
                // corner of a passing bay. Keep its contents and the lane clear.
                LoadCausewaySack(site);
                foreach (var pair in layout.Supports)
                    if (pair.Value == UpperSupport.Solid)
                        GetCell(pair.Key.x,pair.Key.y).Objects[0].SetIntProperty(TrestleMarker,1);
                RegisterSurfaceAccess(layout, true);
                accepted = true;
                Diag.Record("worldgen","SoddenCausewayInstalled",payload:new
                    { zoneId=ZoneID, crossings=site.Crossings.Count, cells=layout.Count });
            }
            finally
            {
                if (!accepted) RemoveUnoccupiedSurface(layout);
            }
        }

        void LoadCausewaySack(SoddenCompositionPlan site)
        {
            Entity sack=null;
            foreach (var e in GetReadOnlyEntities())
            {
                if (e.BlueprintName!="Sack" || e.HasPart<SpatialFootprintPart>()
                    || e.HasTag("Owned") || e.HasTag("QuestItem") || e.HasTag("Unique")
                    || e.GetPart<ContainerPart>()?.Contents.Count is not > 0) continue;
                var cell=GetEntityCell(e);
                if (cell == null || cell.Level != WalkLevel.Ground || cell.BlocksMovement()
                    || cell.Occupants.Count!=2 || GenReservedCells.Contains((cell.X,cell.Y))
                    || !cell.Objects.Exists(g=>g.BlueprintName=="Grass")) continue;
                sack=e;
                break;
            }
            if (sack==null) return;
            var span=site.Crossings[site.Crossings.Count-1];
            bool longReach=site.Crossings.Count==1;
            int x=longReach ? span.Left+(span.Right-span.Left)/3 : (span.Left+span.Right)/2;
            int y=span.Row+(longReach || span.Row>=12 ? -2 : 2);
            var target=GetCell(x-1,y,WalkLevel.Upper);
            if (target!=null && target.Occupants.Count==0 && !sack.HasTag("Solid")
                && sack.GetPart<PhysicsPart>()?.Solid!=true)
                PlaceEntity(sack,target);
        }

        void RemoveUnoccupiedSurface(UpperLevelLayout layout)
        {
            foreach (var pair in layout.Supports)
                if (pair.Value == UpperSupport.Solid) GetCell(pair.Key.x,pair.Key.y).IsFoundation=false;
            upper=null;
            UpperLayout=null;
        }
    }
}

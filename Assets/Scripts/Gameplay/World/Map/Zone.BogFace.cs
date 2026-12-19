using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string RimMarker="Sodden.PeatRim";
        public const string DryingMat="Sodden.DryingMat";
        internal SoddenCompositionPlan PendingBogFace;
        public bool HasPeatRim { get; private set; }

        // Only ordinary, newly populated faces propose a rim. The ground
        // cells remain grass for rollback and for material identity on load.
        internal void FinishBogFace(EntityFactory factory)
        {
            var site=PendingBogFace;
            PendingBogFace=null;
            var plan=site?.PeatRim;
            if (plan==null || UpperLayout!=null || site.ZoneID!=ZoneID ||
                !factory.Blueprints.ContainsKey("WovenBasket") ||
                !factory.Blueprints.ContainsKey("DriedPeatBrick")) return;
            foreach (var pair in plan.Supports)
            {
                var (x,y)=pair.Key;
                if (!Bare(x,y)) return;
                if (!plan.TryStair(x,y,out var foot)) continue;
                if (!Bare(foot.x,foot.y) || !Bare(2*foot.x-x,2*foot.y-y)) return;
            }
            bool Bare(int x,int y)
            {
                var c=GetCell(x,y);
                return c!=null && c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass"
                    && TileState.Get(x,y) is not { IsEmpty:false };
            }
            var origin=GetCell(Width/2,Height/2);
            if (origin.BlocksMovement()) return;
            var before=SurfaceReach(origin,true);
            if (!TryInstallUpperLevel(plan)) return;
            bool kept=false;
            try
            {
                var dry=SurfaceReach(origin,true);
                if (!dry.Contains(GetCell(0,site.WestY)) || !dry.Contains(GetCell(Width-1,site.EastY)) ||
                    !dry.Contains(GetCell(site.NorthX,0)) || !dry.Contains(GetCell(site.SouthX,Height-1)) ||
                    !dry.Contains(GetCell(site.FocalX,site.FocalY))) return;
                foreach(var c in before)
                    if (!c.IsFoundation && !dry.Contains(c)) return;
                foreach(var e in GetReadOnlyEntities())
                    if (e.HasPart<StairsDownPart>() && !dry.Contains(GetEntityCell(e))) return;
                foreach(var c in UpperCells)
                {
                    if (!dry.Contains(c)) return;
                    if(plan.TryStair(c.X,c.Y,out var foot) && !dry.Contains(GetCell(foot.x,foot.y))) return;
                }

                // A single takeable basket. Emptying or carrying it away does
                // not restock it. Both ends remain useful for through travel.
                var basket=factory.CreateEntity("WovenBasket");
                var rack=site.DryingPlace;
                if (basket==null || basket.HasTag("Solid") || basket.GetPart<PhysicsPart>()?.Solid!=false ||
                    basket.GetPart<ContainerPart>()?.AddItem(factory.CreateEntity("DriedPeatBrick"))!=true ||
                    !AddEntity(basket,rack.x,rack.y,WalkLevel.Upper)) return;
                foreach(var pair in plan.Supports)
                    GetCell(pair.Key.x,pair.Key.y).Objects[0].SetIntProperty(RimMarker,1);
                // Woven surfacing stays put when the basket is carried off.
                for (int dx=-2;dx<=2;dx++)
                for (int dy=-1;dy<=0;dy++)
                    GetCell(rack.x+dx,rack.y+dy).Objects[0].SetIntProperty(DryingMat,3+dx+(dy+1)*5);
                RegisterSurfaceAccess(plan,peat:true);
                kept=true;
                Diag.Record("worldgen","SoddenRimInstalled",payload:new
                    { zoneId=ZoneID, cells=plan.Count, rack.x, rack.y });
            }
            finally { if (!kept) RemoveUnoccupiedSurface(plan); }
        }
    }
}

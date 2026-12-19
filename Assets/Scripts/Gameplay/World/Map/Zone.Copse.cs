using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string CopseMarker="Sodden.Copse";
        internal SoddenCompositionPlan PendingCopse;
        public bool HasCopseWalk { get; private set; }

        internal bool IsCopseKnoll(int x,int y)
        {
            if (!HasCopseWalk) return false;
            var ground=GetCell(x,y);
            return ground!=null && ground.Objects.Count>0 && ground.Objects[0].GetIntProperty(CopseMarker)==2;
        }

        internal void FinishCopse(EntityFactory factory)
        {
            var site=PendingCopse;
            PendingCopse=null;
            var plan=site?.CopseWalk;
            if (plan==null || UpperLayout!=null || site.ZoneID!=ZoneID ||
                !factory.Blueprints.ContainsKey("SalvagedTimber") ||
                site.WorkStage && !factory.Blueprints.ContainsKey("Hatchet")) return;

            bool Clear(int x,int y)
            {
                var cell=GetCell(x,y);
                return cell!=null && cell.Objects.Count==1 && cell.Objects[0].BlueprintName=="Grass" &&
                    TileState.Get(x,y) is not { IsEmpty:false };
            }
            foreach(var pair in plan.Supports)
            {
                var (x,y)=pair.Key;
                if(pair.Value==UpperSupport.Span)
                {
                    var water=TileState.Get(x,y)?.Coatings;
                    if(water==null || water.Count!=1 || water[0].Id!="water" ||
                        water[0].Turns!=ZoneTileState.Permanent || GetCell(x,y).BlocksMovement()) return;
                    continue;
                }
                if(!Clear(x,y)) return;
                if(plan.TryStair(x,y,out var foot) &&
                   (!Clear(foot.x,foot.y) || !Clear(2*foot.x-x,2*foot.y-y))) return;
            }

            var origin=GetCell(Width/2,Height/2);
            if(origin.BlocksMovement()) return;
            var before=SurfaceReach(origin,true);
            if(!TryInstallUpperLevel(plan)) return;
            bool kept=false;
            Entity load=null;
            try
            {
                // A staircase ending on an island looks like another exit
                // to a flood fill that is allowed to cross the walk itself.
                var low=SurfaceReach(origin,true,groundOnly:true);
                var dry=SurfaceReach(origin,true);
                foreach(var c in before) if(!c.IsFoundation && !dry.Contains(c)) return;
                if(!dry.Contains(GetCell(0,site.WestY)) || !dry.Contains(GetCell(Width-1,site.EastY)) ||
                   !dry.Contains(GetCell(site.NorthX,0)) || !dry.Contains(GetCell(site.SouthX,Height-1)) ||
                   !dry.Contains(GetCell(site.FocalX,site.FocalY))) return;
                foreach(var e in GetReadOnlyEntities())
                    if(e.HasPart<StairsDownPart>() && !dry.Contains(GetEntityCell(e))) return;
                foreach(var c in UpperCells)
                {
                    if(!dry.Contains(c)) return;
                    if(plan.TryStair(c.X,c.Y,out var foot) && !low.Contains(GetCell(foot.x,foot.y))) return;
                }

                // Loose stock uses normal pickup, weight, combat and saving.
                // An incompatible content pack must not block either stair.
                bool Place(Entity e,int x,int y) => e!=null && !e.HasTag("Solid") &&
                    e.GetPart<PhysicsPart>() is { Solid:false,Takeable:true } &&
                    AddEntity(e,x,y,WalkLevel.Upper);
                var at=site.TimberLoad;
                var timber=factory.CreateEntity("SalvagedTimber");
                if(!Place(timber,at.x,at.y)) return;
                load=timber;
                if(site.WorkStage && !Place(factory.CreateEntity("Hatchet"),at.x+4,at.y)) return;
                foreach(var pair in plan.Supports)
                {
                    if(pair.Value!=UpperSupport.Solid) continue;
                    var (x,y)=pair.Key;
                    bool turf=!site.WorkStage && x!=site.WalkAxis;
                    GetCell(x,y).Objects[0].SetIntProperty(CopseMarker,turf ? 2 : 1);
                }
                RegisterSurfaceAccess(plan,copse:true);
                kept=true;
                Diag.Record("worldgen","DrownedCopseWalkInstalled",payload:new
                    {zoneId=ZoneID, stage=site.WorkStage, cells=plan.Count});
            }
            finally
            {
                if(!kept)
                {
                    if(load!=null) RemoveEntity(load);
                    RemoveUnoccupiedSurface(plan);
                }
            }
        }
    }
}

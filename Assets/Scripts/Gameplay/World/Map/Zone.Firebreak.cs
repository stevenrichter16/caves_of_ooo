using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string Ironstone="Beating.Ironstone";
        internal BeatingCompositionPlan PendingBarrens;
        public bool HasFirebreak { get; private set; }

        internal static bool FirebreakFoundation(Cell ground)
        {
            if(ground.Objects.Count!=1) return false;
            var sand=ground.Objects[0];
            return sand?.BlueprintName=="Sand" && sand.GetIntProperty(Ironstone)==1 &&
                   !sand.HasTag("Creature") && !sand.HasTag("Solid") && sand.GetPart<PhysicsPart>()?.Solid!=true;
        }

        // Only commit natural dry stone after population, with an unbroken
        // return to each gate. Never erase a resource, visitor or cave mouth.
        internal void FinishFirebreak(EntityFactory factory)
        {
            var site=PendingBarrens;
            PendingBarrens=null;
            if(site==null || site.ZoneID!=ZoneID || UpperLayout!=null ||
               site.Formation!=Formation.WindBarrens || !factory.Blueprints.ContainsKey("Bones")) return;
            var origin=GetCell(Width/2,Height/2);
            if(origin.BlocksMovement()) return;
            var before=SurfaceReach(origin,groundOnly:true);
            var plan=new UpperLevelLayout();
            var support=new List<Entity>();
            var finds=new List<Cell>();

            bool Clear(int x,int y)
            {
                var c=GetCell(x,y);
                return c!=null && before.Contains(c) && !site.IsApproach(x,y) && !c.IsInterior &&
                    c.Objects.Count==1 && c.Objects[0].BlueprintName=="Sand" &&
                    TileState.Get(x,y) is not { IsEmpty:false };
            }
            foreach(var s in site.Spurs)
            {
                int last=s.Length-1,side=s.Spine(0),cut=s.Front(s.Cut);
                if(!Clear(s.X(-1),side) || !Clear(s.X(-2),side) ||
                   !Clear(s.X(s.Cut),cut+1) || !Clear(s.X(s.Cut),cut+2)) continue;
                bool good=true;
                for(int i=0;i<s.Length && good;i++)
                {
                    int x=s.X(i);
                    if(GetCell(x,s.Back(i)-1).Objects.Count!=1) good=false;
                    for(int y=s.Back(i);y<=s.Front(i);y++)
                        if(!Clear(x,y)) good=false;
                }
                if(!good) continue;
                for(int i=0;i<s.Length;i++)
                for(int y=s.Back(i);y<=s.Front(i);y++)
                {
                    if(!plan.TryAddSurface(s.X(i),y,UpperSupport.Solid)) return;
                    support.Add(GetCell(s.X(i),y).Objects[0]);
                }
                if(!plan.TryAddStair(s.X(-1),side,s.X(0),side) ||
                   !plan.TryAddStair(s.X(s.Cut),cut+1,s.X(s.Cut),cut)) return;
                int mid=last/2;
                finds.Add(GetCell(s.X(mid),s.Spine(mid)));
            }
            if(finds.Count==0 || !InstallUpperLevel(plan,false,support)) return;
            var stock=new List<Entity>();
            bool kept=false;
            try
            {
                var low=SurfaceReach(origin,groundOnly:true);
                foreach(var c in before) if(!c.IsFoundation && !low.Contains(c)) return;
                if(!low.Contains(GetCell(0,site.WestY)) || !low.Contains(GetCell(Width-1,site.EastY)) ||
                   !low.Contains(GetCell(site.NorthX,0)) || !low.Contains(GetCell(site.SouthX,Height-1)) ||
                   !low.Contains(GetCell(site.FocalX,site.FocalY))) return;
                foreach(var e in GetReadOnlyEntities())
                    if(e.HasPart<StairsDownPart>() && !low.Contains(GetEntityCell(e))) return;
                foreach(var place in finds)
                {
                    var ribs=factory.CreateEntity("Bones");
                    if(ribs?.GetPart<HarvestablePart>()?.YieldBlueprint!="Bone" ||
                       !AddEntity(ribs,place.X,place.Y,WalkLevel.Upper)) return;
                    stock.Add(ribs);
                }
                var all=SurfaceReach(origin);
                foreach(var c in UpperCells)
                {
                    if(!all.Contains(c)) return;
                    if(!plan.TryStair(c.X,c.Y,out var foot)) continue;
                    var start=GetCell(foot.x,foot.y);
                    if(!low.Contains(start) || StepDestination(start,c.X,c.Y)!=c ||
                       StepDestination(c,foot.x,foot.y)!=start) return;
                }
                foreach(var sand in support) sand.SetIntProperty(Ironstone,1);
                RegisterSurfaceAccess(plan,firebreak:true);
                kept=true;
                Diag.Record("worldgen","FirebreakOpened",payload:new {zoneId=ZoneID,cells=plan.Count,shelves=finds.Count});
            }
            finally
            {
                if(!kept)
                {
                    foreach(var ribs in stock) RemoveEntity(ribs);
                    RemoveUnoccupiedSurface(plan);
                }
            }
        }
    }
}

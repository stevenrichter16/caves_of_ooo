using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string PorticoMarker="Beating.Portico";
        internal BeatingCompositionPlan PendingPortico;
        public bool HasPortico { get; private set; }

        internal static bool PorticoFoundation(Cell ground,Entity owner)
            => ground.Objects.Count==1 && owner?.BlueprintName=="Sand" &&
               owner.GetIntProperty(PorticoMarker)==1 && !owner.HasTag("Solid") &&
               !owner.HasTag("Creature") && owner.GetPart<PhysicsPart>()?.Solid!=true;

        // The three rooms and their doors already exist. Fit one outbuilding
        // along the old street, leaving an open lane beside the original wall.
        // A broken court turns the corner. A long arcade is a through route.
        internal void FinishPortico(EntityFactory factory)
        {
            var site=PendingPortico;
            PendingPortico=null;
            if(site==null || site.ZoneID!=ZoneID || site.Formation!=Formation.RuinField ||
               UpperLayout!=null || !factory.Blueprints.ContainsKey("DriedMeat")) return;
            var origin=GetCell(Width/2,Height/2);
            if(origin.BlocksMovement()) return;
            var room=site.GetRuin(1);
            var addr=WorldMap.FromZoneID(ZoneID);
            bool arcade=((addr.x/2+addr.y+site.Seed)&1)!=0;
            int near=arcade ? 1 : -1;
            var before=SurfaceReach(origin);
            foreach(int side in new[]{near,-near})
            for(int drop=0;drop<=(arcade ? 5 : 3);drop++)
            for(int gap=2;gap<=9;gap++)
            {
                int left=side>0 ? room.X+room.Width+gap : room.X-gap-(arcade ? 8 : 6);
                if(Fit(left,room.Y+drop,side)) return;
            }

            bool Bare(int x,int y)
            {
                var c=GetCell(x,y);
                return c!=null && before.Contains(c) && c.Objects.Count==1 && !c.IsInterior &&
                       c.Objects[0].BlueprintName=="Sand" && TileState.Get(x,y) is not { IsEmpty:false };
            }

            bool Fit(int left,int back,int side)
            {
                int width=arcade ? 8 : 6;
                int right=left+width-1;
                var plan=new UpperLevelLayout();
                var sand=new List<Entity>();
                for(int j=0;j<4;j++)
                for(int i=0;i<width;i++)
                {
                    int x=left+i,y=back+j;
                    if(!arcade && (j==0 && i==5 || j==3 && i<2)) continue;
                    if(arcade && j==3 && (i==0 || i==7)) continue;
                    if(!Bare(x,y) || site.IsApproach(x,y) || site.IsRoad(x,y) ||
                       !plan.TryAddSurface(x,y,UpperSupport.Solid)) return false;
                    sand.Add(GetCell(x,y).Objects[0]);
                }
                bool Flight(int x,int y,int dx,int dy)
                    => Bare(x+dx,y+dy) && Bare(x+2*dx,y+2*dy) &&
                       plan.TryAddStair(x+dx,y+dy,x,y);
                if(!Flight(side>0 ? left : right,back+2,-side,0)) return false;
                if(arcade ? !Flight(side>0 ? right : left,back+2,side,0)
                          : !Flight(left+3,back+3,0,1)) return false;
                if(!InstallUpperLevel(plan,false,sand)) return false;
                bool keep=false;
                try
                {
                    // Test both the low street alone and the combined walk.
                    var low=SurfaceReach(origin,groundOnly:true);
                    foreach(var c in before) if(!c.IsFoundation && !low.Contains(c)) return false;
                    if(!low.Contains(GetCell(0,site.WestY)) || !low.Contains(GetCell(Width-1,site.EastY)) ||
                       !low.Contains(GetCell(site.NorthX,0)) || !low.Contains(GetCell(site.SouthX,Height-1)) ||
                       !low.Contains(GetCell(site.FocalX,site.FocalY))) return false;
                    foreach(var e in GetReadOnlyEntities())
                        if(e.HasPart<StairsDownPart>() && !low.Contains(GetEntityCell(e))) return false;
                    var all=SurfaceReach(origin);
                    foreach(var c in UpperCells)
                    {
                        if(!all.Contains(c)) return false;
                        // Only the surviving vaults block glare and attacks from above.
                        c.IsInterior=c.Y==back && c.X>left && c.X<=left+(arcade ? 6 : 3);
                    }
                    var ration=factory.CreateEntity("DriedMeat");
                    if(ration==null || ration.HasTag("Solid") || ration.GetPart<PhysicsPart>()?.Solid==true ||
                       !AddEntity(ration,left+(arcade ? 5 : 2),back,WalkLevel.Upper)) return false;
                    foreach(var owner in sand) owner.SetIntProperty(PorticoMarker,1);
                    RegisterSurfaceAccess(plan,portico:true);
                    keep=true;
                    return true;
                }
                finally { if(!keep) RemoveUnoccupiedSurface(plan); }
            }
        }
    }
}

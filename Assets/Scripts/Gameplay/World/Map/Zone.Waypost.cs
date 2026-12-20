using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string WaypostMarker="Spread.Waypost";
        internal SpreadCompositionPlan PendingWaypost;
        public bool HasWaypost { get; private set; }
        public bool HasWicketMill { get; private set; }

        void RegisterWaypost(UpperLevelLayout plan,bool timber)
        {
            HasWaypost=true;
            HasWicketMill=timber;
            RegisterSurfaceAccess(plan);
            foreach(var at in surfaceAccess) GenReservedCells.Add(at);
        }

        // The two arms of the road remain continuous at ground level.
        // Find the southern side road from the actual paving, not a world ID.
        internal void FinishWaypost(EntityFactory factory)
        {
            var p=PendingWaypost;
            PendingWaypost=null;
            if(p==null || p.ZoneID!=ZoneID || UpperLayout!=null) return;
            bool Paved(int u,int v)=>GetCell(u,v).Objects.Exists(e=>e.BlueprintName=="RoadStone" &&
                e.GetIntProperty(SpreadOldRoadBuilder.PavingKey)>0);
            for(int south=12;south<Width-18;south++)
            {
                if(!Paved(south,14) || Paved(south-1,14) || !Paved(south+2,18) || Paved(south+3,18)) continue;
                int x=south-4;
                if(!Paved(x,11) || !Paved(x,13) || !Paved(x-2,6)) continue;

                var plan=new UpperLevelLayout();
                void Row(int y,int first,int last,UpperSupport kind=UpperSupport.Solid)
                {
                    for(int i=first;i<=last;i++) plan.TryAddSurface(x+i,y,kind);
                }
                // Aid porch and well. The west cut opens onto the northbound road.
                Row(3,3,8); Row(4,2,10);
                for(int y=5;y<=7;y++) Row(y,1,y==7 ? 10 : 11);
                Row(8,0,9); Row(9,0,8); Row(10,0,4);
                for(int y=11;y<=13;y++) Row(y,0,1,UpperSupport.Span);
                // Turn down the lee of the junction, then over the side road
                // to the berry beds. Leave the fallen beam and steam vents low.
                Row(14,0,2); Row(15,-1,3);
                for(int y=16;y<=19;y++) Row(y,-2,3);
                Row(20,-1,2);
                Row(17,4,6,UpperSupport.Span); Row(18,4,6,UpperSupport.Span);
                Row(17,7,10); Row(18,7,12); Row(19,8,12);
                if(!plan.TryAddStair(x,6,x+1,6) || !plan.TryAddStair(x+8,10,x+8,9) ||
                   !plan.TryAddStair(x-3,17,x-2,17) || !plan.TryAddStair(x+11,20,x+11,19)) continue;
                if(FitWaypost(p,factory,plan,x,0,false))return;
            }
        }

        // A joiner's stock is useful only while there is a real hinge job.
        // Strongbox and barrel are landmarks, never lifted or rerolled.
        bool TryWicketMill(SpreadCompositionPlan p,EntityFactory factory)
        {
            Cell strong=null,haul=null,door=null;
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.BlueprintName=="StrongBox") strong=GetEntityCell(e);
                if(e.BlueprintName=="HaulBarrel") haul=GetEntityCell(e);
                if(e.BlueprintName=="GleanersBuckledWicket" && RepairablePart.BlocksFunction(e)) door=GetEntityCell(e);
            }
            if(door==null || strong==null || haul==null) return false;
            int x=strong.X-4,y=strong.Y+1;
            if(x<6 || x>=Width-6 || y<6 || y>=Height-9 ||
                System.Math.Abs(door.X-x)<12 || System.Math.Abs(haul.X-x)>5 || haul.Y<=y+5) return false;
            var plan=new UpperLevelLayout();
            for(int i=0;i<2;i++)
            {
                if(!GetCell(x+i,y).Objects.Exists(o=>o.BlueprintName=="Hedge") ||
                   !GetCell(x+i,y+2).Objects.Exists(o=>o.GetIntProperty(SpreadFieldLayout.WearKey)!=0)) return false;
                for(int j=0;j<=4;j++)plan.TryAddSurface(x+i,y+j,UpperSupport.Span);
            }
            for(int j=-4;j<=-2;j++)
            for(int i=-1;i<=3;i++)plan.TryAddSurface(x+i,y+j,UpperSupport.Solid);
            for(int i=-1;i<=3;i++) plan.TryAddSurface(x+i,y-1,UpperSupport.Solid);
            for(int i=-1;i<=2;i++) plan.TryAddSurface(x+i,y+5,UpperSupport.Solid);
            for(int i=0;i<=2;i++) plan.TryAddSurface(x+i,y+6,UpperSupport.Solid);
            return plan.TryAddStair(x-2,y-1,x-1,y-1) && plan.TryAddStair(x+1,y+7,x+1,y+6) &&
                FitWaypost(p,factory,plan,x,y,true);
        }

        bool FitWaypost(SpreadCompositionPlan p,EntityFactory factory,UpperLevelLayout plan,int x,int y,bool timber)
        {
            var west=GetCell(0,p.WestY);
            if(west.BlocksMovement())return false;
            foreach(var pair in plan.Supports)
            {
                var (u,v)=pair.Key;
                var c=GetCell(u,v);
                if(c.IsInterior || c.Occupants.Count!=c.Objects.Count || c.Objects.Count==0 ||
                   TileState.Get(u,v) is {IsEmpty:false} || u==40 && v==12) return false;
                if(pair.Value==UpperSupport.Span)
                {
                    if(!timber)
                    {
                        if(c.Objects.Count!=1 || c.Objects[0].BlueprintName!="RoadStone") return false;
                    }
                    else foreach(var o in c.Objects)
                        if(o.BlueprintName is not ("Grass" or "Hedge")) return false;
                }
                else if(c.Objects.Count!=1 || c.Objects[0].BlueprintName!="Grass" ||
                    c.Objects[0].GetIntProperty(SpreadFieldLayout.WearKey)!=0 ||
                    GenReservedCells.Contains((u,v)) || p.IsLawn(u,v) || p.IsApproach(u,v))return false;
            }

            var before=SurfaceReach(west,dry:true,groundOnly:true);
            var placed=new List<Entity>();
            const WalkLevel top=WalkLevel.Upper;
            bool Place(Entity o,int u,int v)
            {
                if(o==null || !AddEntity(o,u,v,top))return false;
                placed.Add(o);
                return true;
            }
            bool Add(string name,int dx,int dy)=>Place(factory.CreateEntity(name),x+dx,y+dy);

            if(!InstallUpperLevel(plan,false))return false;
            bool accepted=false;
            try
            {
                var low=SurfaceReach(west,dry:true,groundOnly:true);
                if(!low.Contains(GetCell(79,p.EastY)) || !low.Contains(GetCell(p.NorthX,0)) ||
                   !low.Contains(GetCell(p.SouthX,24)) || !low.Contains(GetCell(40,12)))return false;
                foreach(var c in before) if(!c.IsFoundation && !low.Contains(c))return false;
                foreach(var e in GetReadOnlyEntities())
                    if(e.HasPart<StairsDownPart>() && !low.Contains(GetEntityCell(e)))return false;

                if(timber)
                {
                    if(!BuildingBlocks.Room(factory,x-1,y-4,Place,
                        "#####",
                        "#ooo#",
                        "##-##") ||
                       !Add("Crate",2,-3) ||
                       !Add("SalvagedTimber",0,-3) || !Add("SalvagedTimber",1,-3))return false;
                }
                else
                {
                    var skin=factory.CreateEntity("Waterskin");
                    if(skin?.GetPart<WaterskinPart>() is not WaterskinPart bottle)return false;
                    bottle.Charges=0;
                    if(!BuildingBlocks.Room(factory,x+3,3,Place,
                        "######",
                        "#mmff#",
                        "#mfff#",
                        "|offf|",
                        "##-###") ||
                       !Add("Bed",4,4) || !Add("Chair",6,4) || !Add("Crate",7,4) ||
                       !Add("HealingTonic",5,5) || !Add("Cistern",9,5) || !Place(skin,x+10,5) ||
                       !Add("WovenBasket",-1,19) || !Add("BerryBush",8,17) || !Add("BerryBush",10,17))return false;
                }
                // Check the furnished high route without permitting a detour
                // on the ground. Every step has a clear landing on both sides.
                var first=GetCell(x,timber ? y-1 : 9,top);
                if(first.BlocksMovement())return false;
                var high=SurfaceReach(first,sameLevel:true);
                foreach(var c in UpperCells)
                {
                    if(!c.BlocksMovement() && !high.Contains(c))return false;
                    if(!plan.TryStair(c.X,c.Y,out var f))continue;
                    var foot=GetCell(f.x,f.y);
                    var approach=GetCell(2*f.x-c.X,2*f.y-c.Y);
                    if(!high.Contains(c) || !high.Contains(GetCell(2*c.X-f.x,2*c.Y-f.y,top)) ||
                       !low.Contains(foot) || !low.Contains(approach) ||
                       foot.Occupants.Count!=1 || approach.Occupants.Count!=1 ||
                       foot.Occupants[0].BlueprintName!="Grass" ||
                       approach.Occupants[0].BlueprintName is not ("Grass" or "RoadStone") ||
                       StepDestination(c,f.x,f.y)!=foot || StepDestination(foot,c.X,c.Y)!=c)return false;
                }
                foreach(var e in placed)
                {
                    if(e.BlueprintName is "Floor" or "CampAwning" or "StoneWall")continue;
                    var c=GetEntityCell(e);
                    if(!high.Contains(GetCell(c.X+1,c.Y,top)) && !high.Contains(GetCell(c.X-1,c.Y,top)) &&
                       !high.Contains(GetCell(c.X,c.Y+1,top)) && !high.Contains(GetCell(c.X,c.Y-1,top)))return false;
                }
                foreach(var c in UpperCells)
                    if(GetCell(c.X,c.Y).IsFoundation)
                        GetCell(c.X,c.Y).Objects[0].SetIntProperty(WaypostMarker,timber ? 2 : 1);
                RegisterWaypost(plan,timber);
                accepted=true;
                return true;
            }
            finally
            {
                if(!accepted)
                {
                    foreach(var e in placed) RemoveEntity(e);
                    RemoveUnoccupiedSurface(plan);
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public sealed partial class StumpCompositionPlan
    {
        internal UpperLevelLayout Sprayfall { get; private set; }
        internal HashSet<(int x,int y)> SprayApron { get; private set; }
        internal (int x,int y) SpringLip { get; private set; }

        // Follow the longer exposed north flank of an outside basin. The
        // opposite route cuts directly across water on a split fallen tree.
        // Plan before the dry approaches, without spending a population roll.
        void PlanSprayfall()
        {
            int North(int x)
            {
                for(int y=2;y<23;y++) if(objects[x,y]=="SprayPool") return y;
                return 23;
            }
            int South(int x)
            {
                for(int y=22;y>=2;y--) if(objects[x,y]=="SprayPool") return y;
                return 0;
            }
            var plan=new UpperLevelLayout();
            int basin=North(17)>=North(66)?17:66;
            int side=basin==17?1:-1;
            int lip=North(basin)-1;
            int left=basin-7-Roll(basin,lip,77)%3;
            int right=basin+7+Roll(basin,lip,80)%3;
            for(int x=left;x<=right;x++)
            {
                int tip=Math.Min(x-left,right-x);
                int front=Math.Min(lip+2,North(x)-1);
                int back=lip-2-Math.Max(0,3-Math.Abs(x-basin+side*3)/2);
                if(tip<3) back+=3-tip;
                for(int y=Math.Max(2,back);y<=front;y++)
                    if(!plan.TryAddSurface(x,y,UpperSupport.Solid)) return;
            }
            if(!plan.TryAddStair(left-1,lip+1,left,lip+1) ||
               !plan.TryAddStair(right+1,lip+1,right,lip+1)) return;

            // Flare at both abutments. Use an offset side entry at the far
            // end and a recessed south stair where the trunk meets the toe.
            int trunk=Roll(basin,lip,86)<35?83-basin:42;
            int a=trunk+Roll(trunk,lip,90)%7-3;
            int start=Math.Min(North(a),North(a+1))-1;
            int end=Math.Max(South(a),South(a+1))+1;
            // Clip the abutments against the whole bank, including
            // asymmetric shore cells beside the two strips of heartwood.
            for(int x=a-2;x<=a+3;x++)
            {
                start=Math.Min(start,North(x)-1);
                end=Math.Max(end,South(x)+1);
            }
            if(start<3 || end>21 || end-start<5) return;
            for(int x=a;x<=a+1;x++)
                for(int y=start+1;y<end;y++)
                    if(!plan.TryAddSurface(x,y,UpperSupport.Span)) return;
            int sign=Roll(a,end,92)<50?1:-1;
            int stair=sign<0?a-2:a+3;
            for(int x=a-2;x<=a+3;x++)
            {
                bool edge=x==a-2 || x==a+3;
                if(!edge && !plan.TryAddSurface(x,start,UpperSupport.Solid)) return;
                if((!edge || x==stair) && !plan.TryAddSurface(x,start-1,UpperSupport.Solid)) return;
                if(!plan.TryAddSurface(x,end,UpperSupport.Solid)) return;
                if(!edge && !plan.TryAddSurface(x,end+1,UpperSupport.Solid)) return;
            }
            if(!plan.TryAddStair(stair+sign,start-1,stair,start-1) ||
               !plan.TryAddStair(a,end+2,a,end+1)) return;
            var apron=new HashSet<(int x,int y)>();
            foreach(var part in plan.Supports)
            {
                var (x,y)=part.Key;
                if(part.Value==UpperSupport.Span)continue;
                if(objects[x,y]=="SprayPool")return;
                for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++)
                    if(objects[x+i,y+j]!="SprayPool") apron.Add((x+i,y+j));
                if(plan.TryStair(x,y,out var f))
                    apron.Add((2*f.x-x,2*f.y-y));
            }
            foreach(var c in apron) objects[c.x,c.y]=null;
            // Prefer a broad receiving edge. A single-cell tip of the
            // ellipse can otherwise hide the splash between two cliff faces.
            SpringLip=(basin,lip);
            for(int d=0;d<=5;d++)
            {
                int x=basin+side*d, row=North(x);
                if(row!=North(x-1) || row!=North(x+1) || row>lip+3)continue;
                SpringLip=(x,row-1);
                break;
            }
            SprayApron=apron;
            Sprayfall=plan;
        }
    }

    public partial class Zone
    {
        const string SprayMarker="Stump.GorgeStone";
        internal StumpCompositionPlan PendingSprayfall;
        public bool HasSprayfall { get; private set; }

        internal static bool SprayFoundation(Cell ground,Entity e)
            => ground.Objects.Count==1 && e?.BlueprintName=="TepuiStone" &&
               e.GetIntProperty(SprayMarker)==1 && !e.HasTag("Creature") && !e.HasTag("Solid") &&
               e.GetPart<PhysicsPart>() is {Solid:false};

        internal void FinishSprayfall(EntityFactory factory)
        {
            var p=PendingSprayfall;
            PendingSprayfall=null;
            if(p==null || p.ZoneID!=ZoneID || UpperLayout!=null || p.Sprayfall==null) return;
            var plan=p.Sprayfall;
            var stone=new List<Entity>();
            foreach(var part in plan.Supports)
            {
                if(part.Value!=UpperSupport.Solid) continue;
                var c=GetCell(part.Key.x,part.Key.y);
                if(c.Objects.Count!=1 || c.Objects[0].BlueprintName!="TepuiStone" || c.BlocksMovement())return;
                stone.Add(c.Objects[0]);
            }
            var west=GetCell(0,p.WestY);
            var before=SurfaceReach(west,dry:true,groundOnly:true);
            if(!InstallUpperLevel(plan,false,stone))return;
            bool accepted=false;
            try
            {
                var low=SurfaceReach(west,dry:true,groundOnly:true);
                if(!low.Contains(GetCell(79,p.EastY)) || !low.Contains(GetCell(p.NorthX,0)) ||
                   !low.Contains(GetCell(p.SouthX,24)) || !low.Contains(GetCell(p.FocalX,p.FocalY)))return;
                foreach(var e in GetReadOnlyEntities())
                    if(e.HasPart<StairsDownPart>() && !low.Contains(GetEntityCell(e)))return;
                foreach(var c in before)
                    if(!c.IsFoundation && !low.Contains(c))return;
                foreach(var part in plan.Supports)
                    if(plan.TryStair(part.Key.x,part.Key.y,out var foot) && !low.Contains(GetCell(foot.x,foot.y)))return;
                var both=SurfaceReach(west,dry:true);
                foreach(var top in UpperCells) if(!both.Contains(top))return;
                var lip=GetCell(p.SpringLip.x,p.SpringLip.y,WalkLevel.Upper);
                if(!OpenGorgeSpring(factory,lip))return;
                foreach(var e in stone)e.SetIntProperty(SprayMarker,1);
                RegisterSurfaceAccess(plan,gorge:true);
                accepted=true;
            }
            finally { if(!accepted) RemoveUnoccupiedSurface(plan); }
        }
    }
}

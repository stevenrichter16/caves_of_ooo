using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public sealed partial class StumpCompositionPlan
    {
        internal UpperLevelLayout Heartwood { get; private set; }
        internal HashSet<(int x,int y)> WoodApron { get; private set; }

        // Keep the exposure nearest the open crossing low. Re-site the
        // other two four-cell seams in the grain before spawning any ore.
        // Only a complete pair can replace the original flat plan.
        void PlanHeartwood()
        {
            const string ore="TepuiboneVein";
            var seams=new List<(int x,int y)>();
            for(int y=2;y<=22;y++)
            for(int x=2;x<=72;x++)
                if(objects[x,y]==ore && objects[x-1,y]!=ore && objects[x+3,y]==ore)
                    seams.Add((x,y));
            if(seams.Count!=3)return;
            int Distance((int x,int y) a)=>Math.Abs(a.x+2-FocalX)+2*Math.Abs(a.y-FocalY);
            var low=seams[0];
            foreach(var s in seams)if(Distance(s)<Distance(low))low=s;
            var layout=new UpperLevelLayout();
            var apron=new HashSet<(int x,int y)>();
            bool root=Formation==Formation.ButtressRidge;
            var deposits=new List<(int x,int y)>();
            for(int index=0;index<2;index++)
            {
                // West grain has a long through ridge and a bent shorter cut.
                // In the east a broad, off-centre apron breaks the long face.
                // Buttresses follow the splayed fingers down to their toes.
                bool broad=(worldX==4)==(index==0);
                int length=root ? (index==0?11:9) : worldX==2 ? (broad?15:21) : (broad?19:17);
                // A dry transverse route can split a root halfway up the slope.
                // Shorten the finger in that case. Never borrow the route.
                int minimum=root?8:12;
                int score=0;
                (int x,int y) best=default;
                var shape=new List<(int x,int y)>();
                int Side(int i)=>root ? (index==0?-1:1)*(i/5) :
                    broad && i>length*2/3 ? 1 : !broad && worldX==4 && i<length/3 ? -1 : 0;
                int axis;
                for(;;length--)
                {
                    axis=length/2;
                    shape.Clear();
                    for(int i=0;i<length;i++)
                    {
                        int tip=Math.Min(i,length-1-i+(root?1:0));
                        int wing=Math.Abs(i-(broad?axis-2:axis+2));
                        int left=tip==0?0:tip==1?1:root && i<axis?3:wing<4?2:1;
                        int right=tip==0?0:tip==1?1:wing<3 && broad?3:wing<5?2:1;
                        for(int j=-left;j<=right;j++)
                            shape.Add(root ? (Side(i)+j,i) : (i,Side(i)+j));
                    }
                    // Score overlap with existing ribs, rejecting any incursion
                    // into the shared portals, the open court or the other climb.
                    for(int y=2;y<=22;y++)
                    for(int x=3;x<77;x++)
                    {
                        if(objects[x,y]!="GrainRidge")continue;
                        int a=x-(root?Side(axis):axis),b=y-(root?axis:Side(axis));
                        int weight=0;
                        foreach(var d in shape)
                        {
                            int u=a+d.x,v=b+d.y;
                            if(u<3 || u>76 || v<2 || v>21 || approach[u,v] ||
                               u==40 && v==12 || apron.Contains((u,v)) ||
                               u>=low.x-2 && u<=low.x+5 && Math.Abs(v-low.y)<=2)
                            { weight=-1000;break; }
                            if(objects[u,v]=="GrainRidge")weight+=4;
                            if(objects[u,v]=="Tree")weight-=6;
                        }
                        if(weight<length)continue;
                        int rank=weight*4+Roll(x,y,92+index)+(index==0 ? 40-x : x-40);
                        if(index==1 && !root && worldX==4 && y>15)rank+=190;
                        if(rank<=score)continue;
                        best=(a,b);
                        score=rank;
                    }
                    if(score>0 || length==minimum)break;
                }
                if(score==0)return;
                var (sx,sy)=best;
                foreach(var d in shape)
                {
                    int x=sx+d.x,y=sy+d.y;
                    if(!layout.TryAddSurface(x,y,UpperSupport.Solid))return;
                    for(int j=-1;j<=1;j++)for(int k=-1;k<=1;k++)apron.Add((x+k,y+j));
                }
                int end=length-1;
                if(root)
                {
                    int step=index==0?1:-1;
                    if(!layout.TryAddStair(sx+step,sy,sx,sy) ||
                       !layout.TryAddStair(sx+Side(end),sy+end+1,sx+Side(end),sy+end))return;
                    apron.Add((sx+2*step,sy));
                    apron.Add((sx+Side(end),sy+end+2));
                }
                else
                {
                    int from=sy+Side(0);
                    if(!layout.TryAddStair(sx-1,from,sx,from))return;
                    apron.Add((sx-2,from));
                    if(broad)
                    {
                        int front=sx+axis+3,row=sy;
                        while(layout.TrySupport(front,row+1,out _))row++;
                        if(!layout.TryAddStair(front,row+1,front,row))return;
                        apron.Add((front,row+2));
                    }
                    else
                    {
                        if(!layout.TryAddStair(sx+length,sy,sx+end,sy))return;
                        apron.Add((sx+length+1,sy));
                    }
                }
                for(int i=axis-2;i<axis+2;i++)
                    deposits.Add(root?(sx+Side(axis),sy+i):(sx+i,sy));
            }
            foreach(var s in seams)
                if(s!=low)for(int i=0;i<4;i++)objects[s.x+i,s.y]=null;
            foreach(var c in apron)objects[c.x,c.y]=null;
            foreach(var c in deposits)objects[c.x,c.y]=ore;
            Heartwood=layout;
            WoodApron=apron;
        }
    }

    public partial class Zone
    {
        const string WoodMarker="Stump.Heartwood";
        internal StumpCompositionPlan PendingHeartwood;
        public bool HasHeartwood { get; private set; }

        internal static bool WoodFoundation(Cell ground,Entity owner)
            => ground.Objects.Count==1 && owner?.BlueprintName=="TepuiStone" &&
               owner.GetIntProperty(WoodMarker) is 1 or 2 && !owner.HasTag("Solid") &&
               !owner.HasTag("Creature") && owner.GetPart<PhysicsPart>() is {Solid:false};

        internal bool WasWoodDeposit(int x,int y)
            => HasHeartwood && GetCell(x,y).Objects[0].GetIntProperty(WoodMarker)==2;

        internal void FinishHeartwood()
        {
            var site=PendingHeartwood;
            PendingHeartwood=null;
            if(UpperLayout!=null || site?.Heartwood==null || site.ZoneID!=ZoneID)return;
            var plan=site.Heartwood;
            var stone=new List<Entity>();
            var ore=new List<(Entity owner,Cell cell)>();
            foreach(var pair in plan.Supports)
            {
                var c=GetCell(pair.Key.x,pair.Key.y);
                foreach(var e in c.Objects)
                {
                    if(e.BlueprintName=="TepuiboneVein" && e.GetPart<HarvestablePart>()?.YieldBlueprint=="Tepuibone")
                        ore.Add((e,c));
                    else if(e.BlueprintName!="TepuiStone")return;
                    stone.Add(e);
                }
            }
            if(ore.Count!=8 || stone.Count!=plan.Count+8)return;
            var origin=GetCell(0,site.WestY);
            var before=SurfaceReach(origin,true,true);
            if(!InstallUpperLevel(plan,false,stone))return;
            bool keep=false;
            try
            {
                foreach(var v in ore)
                    if(!PlaceEntity(v.owner,GetCell(v.cell.X,v.cell.Y,WalkLevel.Upper)))return;
                var low=SurfaceReach(origin,true,true);
                foreach(var c in before)if(!c.IsFoundation && !low.Contains(c))return;
                if(!low.Contains(GetCell(79,site.EastY)) || !low.Contains(GetCell(site.NorthX,0)) ||
                   !low.Contains(GetCell(site.SouthX,24)) || !low.Contains(GetCell(site.FocalX,site.FocalY)))return;
                var both=SurfaceReach(origin,true);
                foreach(var c in UpperCells)
                {
                    if(!both.Contains(c) && !c.Objects.Exists(e=>e.BlueprintName=="TepuiboneVein"))return;
                    if(plan.TryStair(c.X,c.Y,out var foot) && !low.Contains(GetCell(foot.x,foot.y)))return;
                }
                foreach(var e in GetReadOnlyEntities())
                {
                    if(e.HasPart<StairsDownPart>() && !low.Contains(GetEntityCell(e)))return;
                    if(e.BlueprintName!="TepuiboneVein")continue;
                    var c=GetEntityCell(e);
                    bool Work(int dx,int dy)=>both.Contains(GetCell(c.X+dx,c.Y+dy,c.Level));
                    if(!Work(1,0) && !Work(-1,0) && !Work(0,-1) && !Work(0,1))return;
                }
                foreach(var c in UpperCells)
                    GetCell(c.X,c.Y).Objects[0].SetIntProperty(WoodMarker,c.BlocksMovement()?2:1);
                RegisterSurfaceAccess(plan,wood:true);
                keep=true;
            }
            finally
            {
                if(!keep)
                {
                    RemoveUnoccupiedSurface(plan);
                    foreach(var v in ore)if(GetEntityCell(v.owner)!=v.cell)PlaceEntity(v.owner,v.cell);
                }
            }
        }
    }
}

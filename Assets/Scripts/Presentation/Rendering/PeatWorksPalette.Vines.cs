using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        // Top is already chosen by the renderer. The only permitted exception
        // is a live, ordinary wall screened by equally ordinary, walkable reeds.
        static DestructiblePart WovenWall(Zone zone,int x,int y,Entity top)
        {
            if (top?.BlueprintName=="VineWall")
                return FlatPixelSharedVineWallCatalog.Eligible(top) ? top.GetPart<DestructiblePart>() : null;
            if (top?.BlueprintName!="Reeds") return null;
            var cell=zone.GetCell(x,y);
            foreach(var e in cell.Occupants)
                if (e.BlueprintName=="VineWall" && FlatPixelFallbackCatalog.CurrentOwner(zone,cell,e,out _)
                    && FlatPixelSharedVineWallCatalog.Eligible(e) && Native(zone,x,y,top))
                    return e.GetPart<DestructiblePart>();
            return null;
        }

        static bool VinesAt(Zone zone,int x,int y)
            => WovenWall(zone,x,y,VisibleSource(zone,x,y))!=null;

        static int? VineFrame(Zone zone,int x,int y,Entity top)
        {
            var wall=WovenWall(zone,x,y,top);
            if (wall==null) return null;
            int mask=(VinesAt(zone,x,y-1)?1:0) | (VinesAt(zone,x+1,y)?2:0)
                | (VinesAt(zone,x,y+1)?4:0) | (VinesAt(zone,x-1,y)?8:0);
            return PeatWorksPalette.VineSlot(mask,WallArt.DamageStage(wall),(x+3*y)&3);
        }
    }

    internal sealed partial class PeatWorksPalette
    {
        internal const int Hurdle=CopseEnd;
        const int Tendrils=Hurdle+6*16, VineEnd=Tendrils+6;

        // Three extra bends per straight run. A nick, fork or cut end
        // always has its own silhouette. No new sprites during movement.
        internal static int VineSlot(int mask,int stage,int bend)
            => stage==0 && bend!=0 && (mask==5 || mask==10)
                ? Tendrils+(mask==5?0:3)+bend-1 : Hurdle+stage*16+mask;

        private sealed partial class Painter
        {
            void DrawVines()
            {
                for(int stage=0;stage<6;stage++)
                for(int mask=0;mask<16;mask++)
                {
                    int bends=stage==0 && (mask==5 || mask==10) ? 4 : 1;
                    for(int b=0;b<bends;b++)
                    {
                        Start(VineSlot(mask,stage,b),mask+29*b);
                        Wattle(mask,stage,b);
                        CutVine(stage);
                        Start(Briar+VineSlot(mask,stage,b)-Hurdle,mask+29*b);
                        LiveBraid((mask&1)!=0,(mask&2)!=0,(mask&4)!=0,(mask&8)!=0,b);
                        CutVine(stage);
                    }
                }
            }

            // Both ends of each strand arrive at the same cross section.
            // Weave the bark, lichen and lit leaves between these sections.
            void Wattle(int mask,int stage,int bend)
            {
                bool north=(mask&1)!=0,east=(mask&2)!=0,south=(mask&4)!=0,west=(mask&8)!=0;
                bool upright=north || south;
                bool cross=east || west || !upright;

                if(upright)
                {
                    int start=north?0:cross?10:4, end=south?23:cross?16:20;
                    for(int y=start;y<=end;y++)
                    {
                        int depth=System.Math.Min(y,23-y);
                        int shift=depth<2?0:(bend==1 || bend==2?-1:1)*(depth>=6?2:1);
                        int wave=depth/3;
                        int knot=y<12 ? wave : -wave;
                        if(bend==2 || bend==3) knot=-knot;
                        // Growing along the wall. No horizontal rails or
                        // underside shadows across the middle of a run.
                        for(int i=-6;i<=5;i++)
                        {
                            int color=i==-6 || i==5 ? Ink : i==-5 || i>=3 ? g[0] : g[2];
                            if(i==knot-1) color=g[5];
                            if(i==knot) color=g[3];
                            if(i==-knot+1) color=wood[4];
                            if(i==-knot+2) color=wood[1];
                            if(i==-6 || i==5) color=Ink;
                            Dot(8+shift+i,y,color);
                        }
                    }
                    if(!cross)
                    {
                        if(!north) { Span(3,4,10,Ink);Span(4,5,7,wood[4]); }
                        if(!south) { Span(3,20,10,Ink);Span(4,19,8,wood[1]); }
                    }
                }

                if(cross)
                {
                    int left=west?0:upright?7:1,right=east?15:upright?8:14;
                    for(int x=left;x<=right;x++)
                    {
                        int d=System.Math.Min(x,15-x);
                        int rise=(bend==1 || bend==3 ? 1:-1)*(d/3);
                        int sway=bend<2 ? d/3 : -(d/3);
                        int top=5+rise, foot=20+(bend==0 || bend==3 ? d/5 : -d/5);
                        if(!south) Dot(x,foot+1,Ink,122);
                        for(int y=top;y<=foot;y++)
                        {
                            int c=wood[1];
                            if(y==foot || y==top) c=Ink;
                            else if(y<=top+4) c=y==top+1 ? g[6] : y==top+2 ? g[4] : g[2];
                            else if(y==10+sway) c=g[0];
                            else if(y==11+sway) c=wood[4];
                            else if(y==12+sway) c=wood[2];
                            else if(y==15-sway) c=g[4];
                            else if(y==16-sway) c=g[1];
                            else if(y==18+sway/2) c=wood[3];
                            Dot(x,y,c);
                        }
                    }
                    // Uprights belong only to exposed ends. Inside a run,
                    // let the bark and live strands continue unbroken.
                    if(!upright)
                    {
                        if(!west) Stump(2);
                        if(!east) Stump(12);
                    }
                    if(east && west)
                    {
                        int x=3+bend*2;
                        Stroke(x+3,8,x,16,g[0],2);
                        Stroke(x+3,7,x,15,g[4]);
                        Stroke(x,15,x-1,18,g[2]);
                        Dot(x+2,10,g[6]);
                    }
                }

                // Carry the stems from a turn into the leafy ridge and
                // leave irregular tufts along both sides of long runs.
                if(upright)
                {
                    if(north && cross)
                    {
                        Stroke(7,2,east?12:3,9,g[0],3);
                        Stroke(7,2,east?12:3,9,g[5],2);
                    }
                    if(south && cross)
                    {
                        Stroke(6,21,west?1:12,13,g[0],3);
                        Stroke(7,21,west?2:13,13,wood[4]);
                        Stroke(8,21,west?3:14,13,g[3]);
                    }
                    Leaf(6+bend,6+bend*2,-1);
                    Leaf(9,17-bend,1);
                    if(bend!=1) Leaf(6,18,-1);
                }
                if(cross)
                {
                    Leaf(4+bend*2,6+(bend&1),1);
                    Leaf(10-bend,9,-1);
                    if(bend!=2) Leaf(9,13+bend,1);
                    if(bend==1) Leaf(7,16,-1);
                }

                void Stump(int x)
                {
                    int y=stage<4?5:10;
                    Rect(x-1,y,4,22-y,Ink);
                    Rect(x,y+1,2,20-y,wood[2]);
                    Stroke(x,y+1,x,18,wood[4]);
                    Span(x,y+1,2,wood[6]);
                    Stroke(x-1,16,x+2,13,g[4]);
                }
                void Leaf(int x,int y,int dir)
                {
                    Stroke(x,y+1,x+dir*3,y-2,g[0],2);
                    Stroke(x,y,x+dir*3,y-3,g[4],2);
                    Stroke(x+dir,y-2,x+dir*3,y-3,g[6]);
                    Dot(x+dir*3,y-4,g[7]);
                }
            }

            private void CutVine(int stage)
            {
                // Keep the last attached root across the gap. Cutting a
                // vertical stem exposes its sides instead of a row of boxes.
                if(stage>0)
                {
                    for(int x=2;x<=13;x++)
                    {
                        int d=System.Math.Abs(x-8);
                        int notch=stage*3-2*d+x%3;
                        if(notch<=0) continue;
                        int y=System.Math.Min(19,5+notch);
                        for(int k=1;k<y;k++) Dot(x,k,0,0);
                        Dot(x,y,Ink);Dot(x,y+1,wood[stage>=4?3:5]);
                    }
                    if(stage<4)
                    {
                        Stroke(5,6+stage*2,6,3+stage*2,wood[3]);
                        Dot(6,3+stage*2,wood[6]);
                    }
                    if(stage>=2) Stroke(10,13+stage,8,15+stage,wood[4]);
                }
            }
        }
    }
}

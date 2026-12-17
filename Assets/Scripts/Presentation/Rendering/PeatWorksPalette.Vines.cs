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
            return PeatWorksPalette.Hurdle+mask+16*WallArt.DamageStage(wall);
        }
    }

    internal sealed partial class PeatWorksPalette
    {
        internal const int Hurdle=CopseEnd;
        private const int VineEnd=Hurdle+6*16;

        private sealed partial class Painter
        {
            void DrawVines()
            {
                for(int stage=0;stage<6;stage++)
                for(int mask=0;mask<16;mask++)
                {
                    Start(Hurdle+stage*16+mask,mask);
                    Wattle(mask,stage);
                }
            }

            // A leafy ridge above a darker plaited face. Breaks open from
            // the crown down, leaving the sill visible until the last hit.
            void Wattle(int mask,int stage)
            {
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int left=w?0:1,right=e?16:15;
                if (n || s)
                {
                    int y=n?0:9;
                    Rect(2,y,12,(s?24:18)-y,Ink);
                    Rect(3,y,10,(s?24:18)-y,wood[1]);
                    for(int j=y;j<(s?24:18);j+=4)
                    {
                        Stroke(3,j+2,11,j,g[2],2);
                        Stroke(5,j,7,j+3,wood[3],2);
                        Dot(10,j+1,g[5]);
                    }
                }
                for(int x=left;x<right;x++)
                {
                    int ridge=5+((x+1)%7==0?1:0);
                    int dist=System.Math.Abs(8-x);
                    int split=stage*3-dist*2+(x%3);
                    int top=stage>0 && split>0 ? System.Math.Min(19,ridge+split) : ridge;
                    if (!s) Span(x,22,1,Ink,134);
                    // Cut through both the face and any vertical backing.
                    if (n && top>ridge)
                        for(int y=0;y<top;y++) Dot(x,y,0,0);
                    for(int y=top;y<=21;y++)
                    {
                        int c=Ink;
                        if (y>top && y<21)
                        {
                            int wave=x<3 || x>12 ? 0 : x<6 || x>9 ? 1 : 2;
                            int weave=(y+wave)%5;
                            c=weave==0?wood[1]:weave==1?wood[4]:weave==2?wood[3]:wood[2];
                            if(y<10) c=y==top+1 ? g[6] : g[2];
                            if(y>=10 && y+wave==12) c=g[4];
                            if(y+wave==13) c=g[0];
                            else if (y==top+1) c=wood[6];
                            if (y>=19) c=wood[1];
                        }
                        Dot(x,y,c);
                    }
                }
                // Uprights mark the solid sides. Twists of vine bind the rails.
                for(int p=2;p<=12;p+=10)
                {
                    if(p==12 && e && stage<3) continue;
                    int top=p==2 ? 4 : 6;
                    if(stage>=4) top+=p==2?3:5;
                    Rect(p-1,top,4,22-top,Ink);
                    Rect(p,top+1,2,20-top,wood[2]);
                    Stroke(p,top+1,p,18,wood[4]);
                    Span(p,top+1,2,wood[6]);
                    for(int y=top+4;y<20;y+=6)
                    {
                        Stroke(p-1,y+2,p+2,y,g[0]);
                        Stroke(p-1,y+1,p+2,y-1,g[5]);
                        Dot(p,y,g[7]);
                    }
                }
                if(stage<=3)
                {
                    Stroke(0,7,4,3,g[0],2);Stroke(0,6,3,3,g[5],2);Dot(2,4,g[7]);
                    Stroke(10,7,13,3,g[0],2);Stroke(11,6,14,3,g[4],2);Span(13,3,2,g[6]);
                    if(e)
                    {
                        Stroke(14,7,11,14,g[0],2);
                        Stroke(14,6,11,13,g[5]);
                        Span(13,10,3,g[4]);Dot(15,9,g[6]);
                        Stroke(11,14,9,13,g[3]);Dot(11,12,g[6]);
                    }
                    if(stage==0)
                    {
                        Stroke(5,5,4,2,g[0],2);Span(5,4,2,g[6]);Span(4,2,2,g[5]);
                        Span(6,6,4,g[4]);Span(8,7,2,g[7]);
                    }
                    else
                    {
                        Stroke(5,7,6,4,wood[2]);Dot(6,4,wood[6]);
                        Stroke(9,6+stage*2,10,5+stage*2,wood[5]);
                    }
                }
                // One loose cut end, then two. Keep the center clear of chips.
                if(stage>=2)
                {
                    Stroke(4,9+stage,6,7+stage,wood[2]);
                    Dot(6,stage+7,wood[6]);
                    Stroke(10,13+stage,8,15+stage,wood[4]);
                }
            }
        }
    }
}

using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // There is no cloth over the entrance. Each swag is gathered
            // every four cells and terminates on an intact wall plane.
            void ArchiveLinen()
            {
                for(int i=0;i<16;i++)
                {
                    Start(Archive.Canvas+i,36000+i);
                    LedgerPanel(i,false);
                    Start(Archive.Canvas+16+i,36000+i);
                    LedgerPanel(i,true);
                }
                for(int k=0;k<4;k++)
                {
                    Start(Archive.Pleat+k,36040+k);
                    LedgerPanel(10,false);
                    for(int x=0;x<16;x++)
                    {
                        int at=k*16+x;
                        int d=Math.Min(at,63-at);
                        int hang=7+(d*(63-d)+85)/133;
                        for(int y=1;y<=hang+1;y++)
                        {
                            int dist=hang-y;
                            int c=dist<0?1:dist==0?7:dist==1?5:dist==2?4:
                                dist==4?6:dist==5?5:5+(d+y*2)%13/10;
                            if(d<3)c-=1;
                            Dot(x,y,Flax(c));
                        }
                        if(d<2)
                        {
                            Rect(x,0,1,24,d==0?Flax(1):Flax(3));
                            for(int y=1;y<8;y+=2)Dot(x,y+d,Flax(7));
                            Dot(x,9+d,RedTag(2));
                        }
                        if(d==2)Rect(x,hang+2,1,21-hang,Flax(4));
                    }
                    Start(Archive.Fold+k,36050+k);
                    LedgerPanel(10,false);
                    for(int x=0;x<16;x++)
                    {
                        int d=Math.Abs(x+16*k-32);
                        int v=d*d/224;
                        for(int y=4;y<=13+v;y++)
                        {
                            int hem=13+v-y;
                            Dot(x,y,Flax(hem==0?2:hem==1?5:hem==2?4:y==4?7:6));
                        }
                    }
                    if(k==0 || k==3)
                    {
                        int u=k==0?0:15;
                        Rect(u,4,1,15,Flax(2));
                        Dot(u,5,RedTag(2));
                    }
                }
                for(int k=0;k<8;k++)
                {
                    bool east=k>=4;
                    int side=east?1:-1;
                    int inner=east?3:12;
                    Start(Archive.Rope+k,36061+k);
                    for(int v=0;v<24;v++)
                    {
                        int seam=(v+(k%4)*24)%47;
                        int pull=Math.Abs(23-seam);
                        int fold=(pull*pull)/151;
                        int l=inner-side*fold;
                        for(int i=0;i<11;i++)
                        {
                            int c=i switch
                            {
                                0=>1,1=>4,2=>6,3=>7,4=>5,5=>4,6=>5,
                                7=>east?4:6,8=>3,9=>4,_=>1
                            };
                            Dot(l+side*i,v,Flax(c));
                        }
                        if(seam<3)Span(east?2:1,v,13,Flax(seam==1?6:2));
                    }
                    Dot(east?11:4,6+k%3,Flax(7));
                    Start(Archive.End+k,36073+k);
                    int lean=(k&3)==1?1:(k&3)==3?-1:0;
                    // Only the ends of the tie move. Silhouette and handhold
                    // stay on the last real post. The central opening is dry.
                    int u=east?4:11;
                    LedgerPanel(east?2:8,false);
                    Rect(u-2,1,5,22,Ink);Rect(u-1,2,3,20,Flax(3));
                    Rect(u-1,3,1,17,Flax(5));Span(u-1,2,3,Flax(7));
                    for(int v=0;v<12;v++)
                    {
                        int x=u+side*(v/2);
                        Span(x-3,2+v,7,Flax(2));
                        Span(x-2,2+v,4,Flax(6));Dot(x-1,2+v,Flax(7));
                        Dot(x+1,2+v,Flax(4));
                    }
                    int t=u+side*3;
                    Rect(t-3,10,7,4,RedTag(0));Rect(t-2,11,5,2,RedTag(2));
                    Stroke(t-1,12,t-2+lean,21,RedTag(1),2);
                    Stroke(t+1,12,t+1+lean,19,RedTag(2),2);
                    Span(t-2,11,3,RedTag(3));
                    Dot(t-2+lean,21,RedTag(2));
                }
            }

            void LedgerPanel(int joins,bool torn)
            {
                bool west=(joins&8)!=0,east=(joins&2)!=0;
                bool up=(joins&1)!=0,down=(joins&4)!=0;
                int l=west?0:2,r=east?16:14;
                int top=up?0:2,bottom=down?24:22;
                Rect(l,top,r-l,bottom-top,Flax(1));
                for(int x=l;x<r;x++)
                {
                    int fold=(x+2)%6;
                    int tint=fold==0?2:fold<3?4:fold==4?3:5;
                    if(x==l && !west || x==r-1 && !east)tint=1;
                    if(!down && !up)
                    {
                        // The seams cast one broad shadow instead of a
                        // separate dark vertical next to every pale thread.
                        tint=((x+1)%11) switch {0=>2,1 or 2 or 3=>3,4=>5,_=>4};
                    }
                    Rect(x,top+1,1,bottom-top-4,Flax(tint));
                    Dot(x,top+1,Flax(6));
                }
                if(!up)
                {
                    Span(l,top+2,r-l,Flax(6));
                    Span(l,top+4,r-l,Flax(5));
                    Span(l,top+5,r-l,Flax(2));
                }
                if(!down)
                {
                    Span(l,bottom-3,r-l,Flax(4));
                    Span(l,bottom-2,r-l,Flax(2));
                }
                if(west!=east || up!=down)
                {
                    int x=west?12:3;
                    Rect(x-2,0,5,H,Ink);Rect(x-1,1,3,H-3,Flax(3));
                    Rect(x-1,2,1,H-5,Flax(4));Span(x-1,1,3,Flax(7));
                    for(int y=4;y<8;y+=2)Span(x-2,y,5,Flax(6));
                    Span(x-2,8,5,RedTag(1));Dot(x,8,RedTag(3));
                }
                if(torn)
                {
                    Stroke(6,3,10,14,Ink,2);
                    Stroke(10,14,6,20,Ink,3);
                    Stroke(9,13,13,16,Ink,2);
                    Span(6,9,2,Flax(6));Span(7,15,3,Flax(5));Dot(6,21,Flax(7));
                }
            }
        }
    }
}

using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingImprint
    {
        // One footprint in the western barrens. The lines obey a different
        // survey from the standing walls. Only the spacing survives intact.
        // The marks belong to the ground, with no live object dependency.
        void LostCourt()
        {
            const int pale=0x9da6a4, buried=0x465976;
            for(int w=-115;w<=115;w++)
            {
                int b=Abs(w), shift=2*(w-3)/7-22;
                for(int dx=-351;dx<=296;dx++)
                {
                    int column=(dx+353)/51;
                    int joint=Abs((dx+353)%51-23);
                    int edge=Min(Abs(103-b),Min(Abs(dx-289),Abs(dx+338)));
                    if(column is 0 or 1 or 11 or 12)
                        edge=Min(edge,Min(Abs(w-12),Abs(dx-(column<3?-262:199))));
                    if(b<40 && Abs(dx)>246 && edge>3)continue;
                    // The courses, sockets and broken central band share
                    // one sideways projection, with no repeated cell seam.
                    int a,hue;
                    int seat=Abs(66-b);
                    if(seat<12 && joint<12 && column>=2 && column<11)
                    {
                        if(seat+joint>17)continue;
                        hue=seat+joint<8 ? pale : buried;
                        if(seat==6 || joint==6)hue=0x94a3aa;
                        a=column==2 && w>0 ? 6:19;
                    }
                    else if(edge<=11)
                    {
                        hue=edge<5?buried:edge<9?0x715d68:pale;
                        a=joint<3?5:16;
                    }
                    else if(b<36 && dx>-270 && dx<209)
                    {
                        if(b>=19){hue=b<25?pale:buried;a=12;}
                        else if(Abs(joint+b-17)<3){hue=pale;a=9;}
                        else continue;
                    }
                    else continue;
                    int u=dx+shift, x=u+656, y=311+w-u/5;
                    int k=(H-1-y)*W+x;
                    if(ink[k].a>=32)continue;
                    // Erode across the construction, not around the tiles.
                    // Lose most of the eastern return, cut through the west
                    // and bury the bright socket beside the standing rocks.
                    int show=Exposure(x,y)+b/16;
                    if(dx<0 && w<0)show+=6;
                    if(dx>0 && w>0)show-=10;
                    if(dx<-218)show=Min(show,Abs(w+(dx+262)/3+2)-20);
                    if(dx<-263 && w>42)show=Min(show,Abs(w-85)-6);
                    if(w<-86)show=Min(show,Abs(dx+168+(w+103)/2)-6);
                    if(show<2)continue;
                    a=a*Min(show,21)/21;
                    if(a>0)ink[k]=Pigment(hue,a,UnderSand);
                }
            }
        }

        // A broad sweep of wind with a few feathered ripples. Compute once
        // in map coordinates. No sampling of today's actors or visibility.
        static int Exposure(int x,int y)
        {
            int wear=(int)(5*Sin(.007*x+Sin(.023*y))+5*Sin(.033*(x+y))+3*Sin(.076*y+.019*x));
            int arc=(int)(9*Sin(.022*x)+4*Sin(.056*x+.009*y));
            return 8+2*wear+arc;
        }
    }
}

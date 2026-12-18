namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Rim=DeckEnd, Shrubs=Rim+16*4, SporeTree=Shrubs+8;
        internal const int LowTree=SporeTree+8*6;
        internal const int Clearing=LowTree+8;
        private const int SpireEnd=Clearing+8;

        private sealed partial class Painter
        {
            void DrawSpire()
            {
                for (int i=0;i<4;i++)
                for (int mask=0;mask<16;mask++)
                {
                    Start(Rim+16*i+mask,103+i);
                    Escarpment(mask,i);
                }
                for (int i=0;i<8;i++)
                {
                    Start(Shrubs+i,72+i);
                    FenBush(i);
                    Start(SporeTree+6*i,31+i,3,2);
                    SpivenorTree(i);
                    Start(LowTree+i,83+i);
                    ThicketTree(i);
                    // Bare, damp soil. No grass blades, path edging or waterline.
                    Start(Clearing+i,58+i);
                    Grass(58+i,bare:true);
                }
            }

            // Exposed ledges have a broken, pale upper shelf over dark vertical
            // fissures. Matched profiles at joined ends carry the strata across.
            void Escarpment(int mask,int variant)
            {
                bool north=(mask&1)!=0,east=(mask&2)!=0,south=(mask&4)!=0,west=(mask&8)!=0;
                if (!south) Shadow();
                int cleft=3+N(7), split=cleft+3+N(3), tilt=N(3)-1;
                for (int x=0;x<W;x++)
                {
                    int edge=!west && x<3 ? 3-x : !east && x>12 ? x-12 : 0;
                    if (edge==3 && !north && !south) continue;
                    int rise=x<3 || x>=13 ? 0 : x<cleft ? tilt : x<split ? -1 : 1;
                    int lip=10+rise+(edge>1?1:0);
                    int top=north ? 0 : 3+edge+rise+N(2);
                    int foot=south ? H : 22-edge-N(2);
                    int shade=x==cleft || x==split ? 0 : x==cleft+1 || x==split+1 ? 3 : 1+N(2);
                    for(int y=top;y<foot;y++)
                    {
                        int v;
                        if (edge>=2 || (!north && y==top) || (!south && y==foot-1)) v=0;
                        else if (south || y<lip)
                        {
                            int seam=cleft+(y+split)%13/4;
                            bool crag=y>5 || north;
                            if (crag && !east && x>10) v=x==11 ? 4 : shade-((y%7==0 && shade>0)?1:0);
                            else if (crag && !west && x<5) v=x==3 ? 4 : 2;
                            else if (crag && x==seam) v=2;
                            else v=(!north && y==top+1) || N(7)==0 ? 4 : 3;
                            if (crag && south && x>=4 && x<=10 && (x+2*y+cleft)%27<2) v=2;
                        }
                        else if (y==lip) v=x==cleft ? 2 : 4+N(2);
                        else if (y==lip+1 || y>=foot-3) v=shade/2;
                        else v=y==lip+5 && x>cleft ? shade+1 : shade;
                        Dot(x,y,stone[v]);
                    }
                    if ((!north || !south) && edge<2 && N(3)!=0)
                    {
                        int moss=north?lip-4:top+1;
                        int length=1+N(5);
                        for(int j=0;j<length;j++) Dot(x,moss+j,Lichen[j==0?5:3-j/2]);
                    }
                }
                if (north || south)
                {
                    int crest=north && !south ? 3 : 12+N(5);
                    if (!east) Stroke(11,crest,11,crest+4,Lichen[2],2);
                    if (!west) Stroke(3,crest,4,crest+4,Lichen[4],2);
                    if (south)
                    {
                        Stroke(5,crest,8,crest+1,Lichen[2],2);
                        Stroke(5,crest-1,8,crest,Lichen[5]);
                    }
                }
                if (!south)
                {
                    if(variant is 0 or 3)
                    {
                        int root=cleft-1;
                        Stroke(root,8,root-1,13,Lichen[2],2);
                        Stroke(root-1,13,root,15+N(5),Lichen[0]);
                        Stroke(root-1,9,root-2,12,Lichen[5]);
                    }
                }
                // Carry the ledge over the old cell ends. Only exposed rock
                // has a dark edge or a shadow. Let the fissures fall inside it.
                if(east) Face(15);
                if(west) Face(0);
                if(north) Ridge(0);
                if(south) Ridge(23);

                void Face(int x)
                {
                    if(!north)
                    {
                        for(int y=0;y<3;y++) Dot(x,y,Ink,0);
                        Dot(x,3,stone[0]);Dot(x,4,Lichen[4]);Dot(x,5,Lichen[2]);
                    }
                    int start=north?0:6;
                    Rect(x,start,1,(south?H:10)-start,stone[3]);
                    if(south) return;
                    Dot(x,10,stone[4]);Dot(x,11,stone[1]);
                    Rect(x,12,1,6,stone[2]);Dot(x,16,stone[3]);
                    Rect(x,18,1,3,stone[1]);Dot(x,21,stone[0]);
                    Dot(x,22,Ink,120); Dot(x,23,Ink,45);
                }
                void Ridge(int y)
                {
                    Span(0,y,W,stone[3]);
                    if(!west) { Span(0,y,2,stone[0]);Dot(2,y,stone[2]);Dot(3,y,stone[4]); }
                    if(!east) { Dot(11,y,stone[4]);Dot(12,y,stone[1]);Dot(13,y,stone[2]);Span(14,y,2,stone[0]); }
                }
            }

            void FenBush(int variant)
            {
                Span(2,21,12,Ink,100);
                Span(4,22,8,Ink,145);
                int center=6+N(4);
                for(int row=0;row<2;row++)
                for(int i=0;i<5;i++)
                {
                    int x=1+i*3+N(2), y=14+row*4+N(3)-(i==2?2:0)-variant%3;
                    int tip=i<2?-1:1;
                    Stroke(center,21,x,y,Lichen[0],2);
                    Stroke(center,20,x,y,Lichen[2+row]);
                    Stroke(x-tip,y+2,x,y,Lichen[3+row],2);
                    Span(x,y-1,2,Lichen[4+row]);
                    Dot(x+tip,y-2,Lichen[5]);
                }
                if (variant==1 || variant==5)
                {
                    Span(center-2,16,2,wood[4]);
                    Dot(center+3,14,wood[5]);
                }
            }

            void ThicketTree(int variant)
            {
                Shadow();
                int lean=variant%2==0 ? -1 : 1;
                Bough(8,18,3,21,3,1);
                Bough(8,18,13,21,3,1,true);
                Bough(8,19,7+lean*2,8,4,2);
                Bough(7,19,6,22,2,1);
                Cushion(7,10,7,6,true);
                Cushion(8+2*lean,8,5,4);
                Cushion(7-3*lean,10,4,4);
                Span(7-lean*4,15,4,Bark[0]);
                Span(7-lean*4,14,4,dusk?0xc86243:0xe57839);
                Span(7-lean*4,13,2,wood[6]);
            }

            void SpivenorTree(int variant)
            {
                int lean=variant%2==0 ? 1 : -1, fork=23+lean*(1+N(3));
                int high=9+N(5), left=high+3+N(4), right=high+3+N(5);
                Span(17,45,15,Ink,136);
                Span(19,46,11,Ink,180);
                Bough(23,40,18,44,3,1);
                Bough(24,40,30,44,3,1,true);
                Bough(24,41,fork,28,5,4);
                Bough(fork,29,23,high,4,2);
                Bough(fork,30,18,left,3,1,true);
                Bough(fork,28,29,right,3,1);
                Bough(22,40,21,45,3,1);
                Beard(21,24,8+N(7));
                Brackets(24-3*lean,32,-lean);
                Cushion(15,left+2,5+N(4),5,true);
                Cushion(32,right+2,6,6,true);
                Cushion(24,high+6,9,7,true);
                Cushion(14,left-1,5,5);
                Cushion(31,right-2,5+N(3),5);
                Cushion(22+lean*2,high,7,6+N(3));
                Cushion(21-lean*3,high+7,4+N(2),4);
                Cushion(24+lean,22,6,4,true);
                Cushion(23+lean,19,5,3);
            }
        }
    }
}

using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int PackingCase=Marquetry+15, Tun=PackingCase+1, Bakehouse=Tun+1,
            Altar=Bakehouse+1, LanternDark=Altar+1, LanternWarm=LanternDark+1;
        private const int MatWidth=5, MatHeight=3, MatTiles=MatWidth*MatHeight;
        private const int RushMat=LanternWarm+1, LedgerMat=RushMat+MatTiles;
        internal const int DoorHangings=LedgerMat+MatTiles;
        private const int QuayEnd=DoorHangings+6;

        private sealed partial class Painter
        {
            private void DrawRooms()
            {
                Start(PackingCase,0); PlankedCase();
                Start(Tun,0); HoopedBarrel();
                Start(Bakehouse,0); BrickOven();
                Start(Altar,0); OfferingStone();
                Start(LanternDark,0); PierLantern(false);
                Start(LanternWarm,0); PierLantern(true);
                Start(RushMat,0,MatWidth,MatHeight); RoomFloor(false);
                Start(LedgerMat,0,MatWidth,MatHeight); RoomFloor(true);
                for(int i=0;i<6;i++)
                {
                    Start(DoorHangings+i,i);
                    SandstoneCourse(i%2==0?8:2,0);
                    DoorCloth(i/2,i%2==0);
                }
            }

            // Short lengths of the room's weave wrap the last brick. Keep
            // the entire silhouette on masonry, clear of the opening.
            private void DoorCloth(int room,bool left)
            {
                int x=left?4:1;
                int thread=room==0 ? (dusk?0x893943:0xad4c41)
                    : room==1 ? (dusk?0x195f63:0x258777) : (dusk?0x524770:0x77669d);
                int stitch=dusk?0xe6b774:0xffdb8c;
                Rect(x-1,2,13,4,Ink);
                Rect(x,5,11,14,Ink);
                Rect(x+1,5,9,13,thread);
                Span(x,3,11,wood[5]); Span(x+1,4,9,wood[2]);
                Dot(x,3,stitch); Dot(x+10,3,stitch);
                for(int i=0;i<3;i++)
                {
                    int offset=room==2?i:2-i;
                    Dot(x+5-i,9+offset,stitch);
                    Dot(x+5+i,9+offset,stitch);
                    if(room==1)
                    {
                        Dot(x+5-i,9-offset,stitch);
                        Dot(x+5+i,9-offset,stitch);
                    }
                    Rect(x+2+3*i,18,1,2,stitch);
                }
                Span(x+1,15,9,stitch);
            }

            private void PlankedCase()
            {
                Shadow();
                Rect(0,6,16,16,Ink); Rect(1,7,14,14,wood[3]);
                Span(2,5,12,Ink); Span(2,6,12,wood[6]);
                for (int x=2;x<=12;x+=3)
                {
                    Rect(x,11,2,9,wood[2]); Span(x,8,2,wood[5]);
                }
                Span(1,9,14,Ink);Span(1,10,14,wood[5]);Span(1,20,14,wood[4]);
                for (int i=0;i<10;i++)
                {
                    Dot(3+i,11+i,wood[4]); Dot(12-i,11+i,wood[4]);
                    Dot(3+i,10+i,wood[5]); Dot(12-i,10+i,wood[5]);
                }
                foreach (int x in new[]{1,13})
                {
                    Rect(x,10,2,11,wood[4]);Rect(x,10,1,11,wood[6]);
                    Dot(x,11,Ink);Dot(x,19,Ink);
                }
            }

            private void HoopedBarrel()
            {
                Shadow();
                for(int y=4;y<=21;y++)
                {
                    int lip=y<8 || y>17 ? 2:1;
                    if (y==4 || y==21) lip=4;
                    Span(lip,y,W-2*lip,Ink);
                    if (y==4 || y==21) continue;
                    for(int x=lip+1;x<W-lip-1;x++)
                    {
                        int c=x<5 ? wood[5] : x<10 ? wood[4] : wood[2];
                        if(x==6 || x==10) c=wood[1];
                        if(y<8) c=y==5||x==3 ? wood[6] : wood[3];
                        if(y==8 || y==16) c=x<=5 ? stone[5] : stone[4];
                        if(y==9 || y==17) c=Ink;
                        Dot(x,y,c);
                    }
                }
                Span(5,6,5,wood[2]);Dot(10,6,Ink);
            }

            // Leave the firebox dark. An installed oven alone proves no flame.
            private void BrickOven()
            {
                Shadow();
                Rect(10,1,5,9,Ink);Rect(11,3,3,5,wood[3]);Span(10,2,5,stone[5]);
                Rect(1,10,14,12,Ink);
                for(int y=5;y<=19;y++)
                {
                    int x0=y==5 ? 5 : y==6 ? 3 : y<9 ? 2 : 0;
                    Span(x0,y,16-x0*2,Ink);
                    for(int x=x0+1;x<15-x0;x++)
                    {
                        bool joint=(x+((y/3)%2)*2)%5==0 || y%3==0;
                        Dot(x,y,joint ? wood[1] : y%3==1 ? wood[4] : wood[3]);
                    }
                }
                for(int y=9;y<=17;y++)
                {
                    int rim=y==9?5:y==10?4:3;
                    Span(rim-1,y,18-2*rim,Sandstone[5]);
                    if (y>9) Span(rim,y,16-2*rim,Ink);
                }
                Span(1,18,14,Ink);Span(1,19,14,stone[5]);Span(2,20,12,stone[3]);
                Span(6,16,5,stone[2]);Dot(5,15,stone[4]);
            }

            private void OfferingStone()
            {
                Shadow();
                Rect(1,17,14,5,Ink);Rect(2,18,12,2,stone[4]);Span(3,17,10,stone[5]);
                Rect(4,11,8,6,Ink);Rect(5,11,6,6,stone[3]);Rect(6,12,1,5,stone[5]);
                Rect(2,9,12,4,Ink);Span(3,10,10,Gold);Span(4,11,8,Sandstone[3]);
                for(int y=1;y<=9;y++)
                {
                    int d=Math.Abs(5-y);
                    int x=4+d;
                    Span(x,y,17-2*x,Ink);
                    if(d<4) Span(x+1,y,15-2*x,0x337297);
                    if(d<3) Span(x+1,y,13-2*x,0x8be3e0);
                }
                Rect(7,3,2,3,0xe8fff0);Dot(8,13,Gold);Dot(8,15,Teal);
            }

            private void PierLantern(bool lit)
            {
                Shadow();
                Rect(5,14,6,8,Ink);Rect(6,14,4,7,wood[2]);Rect(6,14,1,7,wood[5]);
                Span(4,20,8,Ink);Span(5,19,6,wood[5]);
                Rect(2,5,12,10,Ink);Rect(3,6,10,7,lit?0xf58f34:stone[3]);
                Rect(4,6,7,6,lit?0xffdb63:stone[2]);Rect(5,7,4,4,lit?0xffffce:stone[3]);
                Rect(10,6,1,7,wood[1]);Span(3,14,10,Sandstone[4]);
                Rect(6,1,4,3,Ink);
                for(int i=0;i<3;i++)
                    Span(5-2*i,3+i,6+4*i,i==1?Patina:Ink);
            }

            // Both mats are integral floor patterns. Keep each motif on the
            // interior stone, even if a door or wall was moved in a saved town.
            private void RoomFloor(bool records)
            {
                int w=MatWidth*W, h=MatHeight*H;
                int baseTone=records ? (dusk?0x232035:0x353452) : (dusk?0x412733:0x7d402e);
                int weave=records ? (dusk?0x302a40:0x413d5c) : (dusk?0x502c32:0x8d4b32);
                int border=records ? (dusk?0x5f5976:0x757693) : Sandstone[4];
                int braid=records ? (dusk?0x93816f:0xc2ac77) : Sandstone[5];
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    int u=Math.Min(x,w-1-x),v=Math.Min(y,h-1-y);
                    int edge=Math.Min(u,v);
                    int c=((x+2*y)%5==0) ? weave : baseTone;
                    if(edge<8)
                    {
                        int run=u<v ? y : x;
                        c=edge switch
                        {
                            0 or 6 => Ink,
                            2 or 5 => border,
                            3 or 4 when (run+edge)%6<3 => braid,
                            _ => baseTone
                        };
                    }
                    else if(records)
                    {
                        // Open leaves with rows of short tally strokes.
                        int top=17+Math.Abs(21-u)/3;
                        if(u>=13 && u<=38 && (v==top || v==top+2 || (u==13 || u==38) && v>top)) c=braid;
                        if(u>=18 && u<35 && v>=top+5 && (v-top)%4==1 && u%7!=0) c=border;
                    }
                    else
                    {
                        // Two bands of chevrons around a reed-coloured lozenge.
                        int chevron=Math.Abs(x%16-8);
                        if(v==10+chevron || v==13+chevron) c=border;
                        int ring=Math.Abs(39-x)+2*Math.Abs(35-y);
                        if(ring==23 || ring==24 || ring==15 || ring==16) c=braid;
                        if(ring<=10) c=Patina;
                        if(ring<=4) c=border;
                    }
                    Dot(x,y,c);
                }
            }
        }
    }
}

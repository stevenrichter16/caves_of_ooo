using System;

namespace CavesOfOoo.Rendering
{
    // A low iron town between the warm cartway and green forest shoulders.
    internal sealed partial class PeatWorksPalette
    {
        internal const int IronLawn = StrandEnd, CoalDust = IronLawn+16,
            Ruts = CoalDust+8, CastFloor = Ruts+8, KilnStone = CastFloor+4,
            HoistBroken = KilnStone+32, HoistBound = HoistBroken+1,
            HoistWorking = HoistBound+1, HearthMoss = HoistWorking+4,
            YardPorter = HearthMoss+3, ShopForge = YardPorter+1,
            IronAnvil = ShopForge+4, CastEnd = IronAnvil+1;

        internal static int ShoulderFrame(int x,int y)
        {
            int grain = PeatWorksRelief.Pattern(x,y);
            // Low clusters in unmown patches. Leave the next few tiles quiet.
            bool tuft = (PeatWorksRelief.Pattern(x/4,y/3)&3)==0 && grain>=12;
            return IronLawn + (tuft ? 12+(grain&3) : grain%12);
        }

        internal static int HaulFrame(int x, int y)
        {
            // Only an actual road tile may carry the two parallel wheel ruts.
            bool main = y==12 && (x<32 || x>46);
            return (main ? Ruts : CoalDust) + (PeatWorksRelief.Pattern(x,y)&7);
        }

        internal static int Ashlar(int x,int y,int neighbors)
            => KilnStone+16*((x+3*y)&1)+neighbors;

        private sealed partial class Painter
        {
            private int Bronze => dusk ? 0xb67648 : 0xce8845;
            private int Brass => dusk ? 0xe0b556 : 0xffde80;

            private void DrawFoundry()
            {
                for (int i=0;i<16;i++)
                {
                    Start(IronLawn+i,513+i);
                    FurnaceLawn(i);
                }
                for(int i=0;i<8;i++)
                for(int wheel=0;wheel<2;wheel++)
                {
                    Start((wheel==1?Ruts:CoalDust)+i,552+i);
                    OreDust(i,wheel!=0);
                }

                for(int i=0;i<4;i++)
                {
                    Start(CastFloor+i,580+i);
                    Rect(0,0,16,24,ScaleIron(2));
                    for(int y=0;y<24;y+=8)
                    {
                        int joint=2+N(12);
                        for(int v=1;v<8;v++)
                            for(int x=0;x<16;x++)
                                if(x!=joint) Dot(x,y+v,ScaleIron(v==1?4:3));
                        Span(N(14),y+3+N(4),2,ScaleIron(i==1?2:4));
                    }
                }
                for(int v=0;v<2;v++) for(int mask=0;mask<16;mask++)
                {
                    Start(KilnStone+v*16+mask,621+v);
                    FurnaceWall(mask,v);
                }
                for(int i=0;i<6;i++)
                {
                    Start(HoistBroken+i,618); Pump(i);
                }
                for(int i=0;i<3;i++)
                {
                    Start(HearthMoss+i,628); EmberTuft(i);
                }
                Start(YardPorter,632); PackCarrier();
                for(int i=0;i<4;i++)
                {
                    Start(ShopForge+i,648); SmithHearth(i);
                }
                Start(IronAnvil,666);
                Rect(3,18,10,5,Ink);Rect(4,18,8,4,wood[2]);
                Rect(6,12,5,7,Ink);Rect(7,13,3,5,stone[3]);
                Rect(1,10,14,4,Ink);Span(3,14,10,Ink);
                Span(2,10,12,stone[5]);Span(2,11,12,stone[3]);Span(4,12,8,stone[2]);
                Span(5,18,6,wood[4]);Dot(5,20,Brass);
            }

            private void FurnaceWall(int mask,int variant)
            {
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int top=n?0:1, left=w?0:1, right=e?16:15;
                int lip=s?24:13;
                var c=Sandstone;
                Rect(0,0,16,24,Ink);
                for(int y=top;y<lip;y++) for(int x=left;x<right;x++)
                {
                    bool edge=x==1&&!w || x==14&&!e;
                    int tone=edge?2:y==1&&!n?5:3;
                    if (!edge && N(16)==0) tone++;
                    Dot(x,y,c[tone]);
                }
                if (e && w && !n && !s)
                {
                    int seam=variant==0 ? 4 : 10;
                    Rect(seam,2,1,9,c[2]);Rect(seam+1,2,1,8,c[4]);
                    Dot(seam+1,4,stone[1]);Dot(seam+1,5,Bronze);
                }
                if(!s)
                {
                    for(int y=14;y<23;y++)
                    {
                        if(y==18)continue;
                        int seam=(variant*3+(y>18?5:12))%16;
                        for(int x=left;x<right;x++)
                            Dot(x,y,x==seam?c[0]:y==14||y==19?c[3]:y>21?c[1]:c[2]);
                    }
                    Span(left,11,right-left,c[4]);Span(left,12,right-left,c[6]);
                }
                if(!w||!e)
                {
                    int post=w?12:2;
                    Rect(post,top,2,lip-top,stone[1]);
                    Dot(post,top+3,Bronze);Dot(post,lip-3,Brass);
                }
            }

            // The fractured lever hangs low. A temporary binding is visible
            // at the hinge. The working beam drives its piston through a stroke.
            private void Pump(int phase)
            {
                // Five-foot oak beam and black leather binding.
                // The first stroke draws black water. Never show a drop
                // before the site's own public repair has succeeded.
                Shadow();
                // Two lugs meet the sill of the disclosed yoke above.
                // They remain legible as short supports if its cell is hidden.
                for(int x=0;x<14;x+=13)
                {
                    Rect(x,0,3,8,ScaleIron(0));Rect(x+1,0,1,7,ScaleIron(4));
                }
                Rect(6,0,4,7,ScaleIron(0));Rect(6,0,1,5,wood[4]);Rect(9,0,1,5,wood[3]);
                int shift=phase switch {2=>-2,4=>2,_=>0};
                for(int h=-1;h<=1;h+=2)
                {
                    int x=h>0?12:4;
                    Stroke(x-1,20,8,7,ScaleIron(0),3);
                    Stroke(x,19,9,7,ScaleIron(4));
                }
                Rect(1,16,14,6,ScaleIron(0));Rect(3,15,10,8,ScaleIron(0));
                Rect(2,17,12,4,ScaleIron(3));Span(2,17,12,ScaleIron(5));
                Span(4,21,8,ScaleIron(2));
                for(int x=3;x<14;x+=4) {Rect(x,16,2,6,ScaleIron(1));Dot(x,17,Bronze);Dot(x,20,ScaleIron(6));}
                Rect(6,9,5,9,Ink);Rect(7,10,3,6,ScaleIron(3));Rect(7,10,1,6,ScaleIron(5));
                Rect(6,12,5,2,Bronze); Rect(6,13,5,1,Fired(3));
                Rect(12,9,2,9,Ink);Rect(12,12,1,5,ScaleIron(5));
                Rect(1,4+shift,3,9,Ink);Rect(2,5+shift,1,7,ScaleIron(5));
                for(int x=0;x<16;x++)
                {
                    if(phase==0 && x is 5 or 6)continue;
                    int y=3+x/4+(phase==0&&x<=4?6-x/2:shift*(10-x)/9);
                    Rect(x,y-1,1,5,Ink);Dot(x,y,wood[5]);Dot(x,y+1,wood[3]);Dot(x,y+2,wood[2]);
                }
                Rect(7,5,5,6,Ink);Rect(8,5,3,5,ScaleIron(3));
                Span(8,5,3,ScaleIron(5));Dot(9,7,Brass);
                if(phase==0)
                {
                    Dot(4,9,wood[6]);Dot(7,4,wood[6]);
                    Stroke(6,6,5,14,Ink);Stroke(8,8,6,12,Fired(0));
                }
                if(phase==1)
                {
                    Rect(4,3,4,6,Fired(3));Rect(5,3,2,5,Fired(5));Span(5,4,3,Fired(7));
                    Dot(6,6,Fired(2));Dot(5,7,Fired(2));
                }
                Rect(0,12,5,3,Ink);Span(0,12,5,ScaleIron(5));Dot(1,13,Bronze);
                if(phase>=2)
                {
                    Span(2,5+shift,3,Bronze);
                    Dot(0,15+phase%4,Fresh(0));Dot(1,15+phase%4,Fresh(5));
                }
            }

            private void EmberTuft(int phase)
            {
                // Three fleshy cushions of moss share the same dark root.
                // Stagger the bright tips rather than flickering flame shapes.
                Shadow();Span(1,20,14,g[0]);Span(3,21,10,g[1]);
                for(int i=0;i<3;i++)
                {
                    int u=i==0?8:i==1?4:11, v=i==0?10:i==1?14:15;
                    Rect(u-3,v-1,6,6,g[0]);Span(u-2,v-2,4,g[0]);
                    Span(u-4,v+2,8,g[0]);Span(u-2,v+5,4,g[1]);
                    Rect(u-3,v+1,6,3,0x7a262c);Span(u-2,v+4,3,0x692c29);
                    Span(u-2,v-1,4,0xd94e28);Span(u-2,v,5,0xdc4022);
                    Span(u-3,v+1,3,0xf98021);Span(u-2,v,2,0xffbf47);
                    Dot(u-1,v-1,0xf88521);Dot(u+1,v+1,0xe86d29);
                    Dot(u-2,v+3,g[4]);Dot(u+1,v+4,g[3]);
                    if(i==phase)Dot(u,v,0xffeb7a);
                }
            }

            private void PackCarrier()
            {
                Span(1,22,13,Ink);
                Rect(4,16,8,6,Ink);Rect(6,19,3,3,soil[2]);
                Rect(0,7,7,12,Ink);Rect(1,8,5,10,wood[2]);
                for(int y=9;y<=16;y+=3) Span(1,y,5,wood[4]);
                Rect(2,7,1,10,wood[5]); Rect(5,8,8,11,Ink);
                Rect(6,10,6,8,0x28655c);Rect(8,11,2,7,Patina);
                Span(6,15,6,wood[2]);Dot(9,15,Brass);
                Rect(6,3,7,8,Ink);Rect(7,6,5,4,wood[3]);Dot(10,7,Ink);
                Span(8,9,3,wood[1]);Rect(5,2,8,4,Ink);
                Rect(6,3,6,2,Bronze);Span(4,5,11,Brass);
                Rect(12,10,2,7,Ink);Rect(12,11,1,4,Patina);Dot(12,16,wood[4]);
            }

            private void SmithHearth(int pose)
            {
                Shadow();
                Rect(0,3,16,17,ScaleIron(0));Rect(3,0,10,5,ScaleIron(0));
                Rect(4,0,8,3,ScaleIron(2));Span(4,1,8,ScaleIron(4));
                Rect(1,5,14,13,Fired(3));Span(1,4,14,Bronze);
                Span(1,7,14,Fired(1));Span(1,11,14,Fired(1));Span(1,15,14,Fired(1));
                Rect(3,8,10,9,Fired(1)); Rect(5,6,6,10,Fired(1));
                Span(5,5,6,Fired(6));Span(3,6,2,Fired(5));Span(11,6,2,Fired(5));
                for(int x=3;x<=12;x++)
                {
                    int h=Math.Max(2,6-Math.Abs(8-x)+(pose*3+x*x+2*x)%4);
                    Rect(x,16-h,1,h+1,0x992921);Rect(x,18-h,1,h,0xf56b1a);
                    for(int k=0;k<Math.Max(1,h/2);k++)Dot(x,16-k,0xffc747);
                    if(h>=6)Dot(x,16,0xffef9f);
                    if(pose==2 && x==7)Dot(x,6,Fired(7));
                }
                Span(0,17,16,Fired(4));Span(2,17,12,0xff9c37);Span(3,18,10,Fired(3));
                Rect(1,19,14,3,ScaleIron(0));Span(1,19,14,ScaleIron(4));
                for(int j=0;j<3;j++)Dot(3+5*j,20,Fired(6));
            }
        }
    }
}

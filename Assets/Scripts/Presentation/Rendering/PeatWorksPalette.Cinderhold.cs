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
            bool main = y==12 && (x<35 || x>45);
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
                    Rect(0,0,16,24,dusk?0x15292c:0x3d4c2c);
                    for(int j=0;j<19;j++)
                        Span(N(16),N(24),1+N(4),dusk?0x1a3031:0x42512e);
                    int u=2+N(11),v=5+N(14);
                    if (i>=12)
                    {
                        Span(u-1,v+1,5,g[0]);
                        for(int j=0;j<4;j++)
                        {
                            int dy=1+N(3);
                            Rect(u+j,v-dy+1,1,dy,g[1]);
                            Dot(u+j-1,v-dy,g[2]);
                        }
                    }
                    else if(i==3 || i==9)
                    {
                        Span(u,v,4,dusk?0x142324:0x303c25);
                        Span(u+1,v-1,2,dusk?0x394042:0x716846);
                        Dot(u+4,v+1,dusk?0x363835:0x66593a);
                    }
                }
                for(int i=0;i<8;i++)
                {
                    for(int wheel=0;wheel<2;wheel++)
                    {
                        Start((wheel==1?Ruts:CoalDust)+i,552+i);
                        // Sparse slag chips and packed warm dust. No border
                        // around each cell, including the loading apron.
                        Rect(0,0,16,24,dusk?0x342e34:0x765138);
                        for(int n=0;n<25;n++)
                            Span(N(16),N(24),1+N(6),dusk?0x393138:0x7d583d);
                        for(int n=0;n<1+i%4;n++)
                        {
                            int x=N(14),y=N(23);
                            Span(x,y+1,2,dusk?0x26252c:0x624634);
                            Dot(x,y,dusk?0x4c3a40:0x976946);
                        }
                        if(wheel==0) continue;
                        for(int y=5;y<20;y+=13)
                        {
                            Span(0,y,16,dusk?0x27232b:0x553b2d);
                            Span(0,y+1,16,dusk?0x43343c:0x936541);
                            int gap=N(10), worn=1+N(5);
                            Span(gap,y,worn,dusk?0x302b32:0x684835);
                            Span(gap,y+1,worn,dusk?0x393038:0x7d563d);
                        }
                    }
                }

                for(int i=0;i<4;i++)
                {
                    Start(CastFloor+i,580+i);
                    Rect(0,0,16,24,stone[1]);
                    for(int y=0;y<24;y+=8)
                    {
                        int joint=2+N(12);
                        for(int v=1;v<8;v++)
                            for(int x=0;x<16;x++)
                                if(x!=joint) Dot(x,y+v,dusk?(v==1?0x3c4148:0x343a41):(v==1?0x646454:0x565849));
                        Span(N(14),y+3+N(4),2,stone[2]);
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
                int edge=stone[0], b=Bronze, light=Brass;
                Span(0,22,16,Ink); Rect(2,18,12,4,edge);Span(3,18,10,stone[4]);
                Rect(3,19,10,2,stone[2]);Dot(5,20,b);Dot(11,20,b);
                Rect(2,11,6,8,Ink);Rect(3,12,4,5,stone[3]);Span(3,13,4,b);
                Rect(9,5,5,13,Ink);Rect(10,6,3,11,wood[2]);Rect(10,7,1,10,wood[4]);
                int shift=phase==2?-2:phase==4?2:0;
                Rect(4,5+shift,2,7-shift,edge);Rect(4,7+shift,1,4-shift,stone[5]);
                for(int x=0;x<16;x++)
                {
                    if(phase==0 && (x==6||x==7))continue;
                    int y=5+(phase==0&&x<6?4-x/2:shift*(10-x)/7);
                    Rect(x,y-1,1,4,Ink);Dot(x,y,b);Dot(x,y+1,wood[2]);
                }
                Rect(9,3,5,6,Ink);Rect(10,4,3,4,b);Dot(11,5,light);Dot(11,6,stone[1]);
                if (phase==0) {Dot(6,6,0xff8047); Dot(7,4,0xffc157);}
                if (phase==1) {Rect(5,3,3,6,wood[3]);Span(5,4,3,light);Span(5,7,3,light);}
                Rect(0,15,4,3,Ink);Span(0,15,4,b);
                if(phase>=2) Dot(1,18+(phase%3),0x83d5d4);
            }

            private void EmberTuft(int phase)
            {
                Span(1,21,14,Ink);Rect(2,16,12,5,g[0]);
                for(int x=1;x<15;x+=3)
                {
                    int y=14+N(6);
                    Rect(x,y,2,4,g[1]);Dot(x,y,g[4]);
                    int h=4+N(4);
                    Rect(x,y-h+1,3,h,0x732933);Rect(x+1,y-h,2,h-1,0xce3c22);
                    Dot(x+1,y-h,0xffac32);Dot(x+2,y-h+1,0xfb6c25);
                    if(x/3%3==phase) Dot(x+1,y-h-1,0xffed83);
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
                Rect(1,6,14,17,Ink);Rect(2,7,12,14,stone[2]);
                Rect(2,1,5,7,Ink);Rect(3,2,3,5,stone[3]);Span(2,1,5,stone[4]);
                Span(1,7,14,stone[4]);Span(3,8,10,stone[3]);
                Rect(4,10,8,8,Ink);Rect(5,9,6,9,Ink);
                for(int x=5;x<=10;x++)
                {
                    int h=2+(x+pose*3)%4;
                    Rect(x,17-h,1,h+1,0xba3d20);Rect(x,19-h,1,h,0xff9c29);
                    Dot(x,17,0xffed74);
                }
                Span(2,18,12,wood[4]);Span(2,19,12,wood[1]);
            }
        }
    }
}

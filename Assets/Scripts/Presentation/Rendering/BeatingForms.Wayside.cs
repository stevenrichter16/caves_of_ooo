namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Human work has horizontal bedding and rounded fieldstones.
        // No metal handle, upright spout or the turquoise of the jar.
        void FloatStone(int x,int y,int t,bool pale)
        {
            int w=t-x;
            Plane(Basalt,x,y+2,x+2,y,t-1,y,t,y+2,t-1,y+4,x+2,y+4,x,y+3);
            Plane(pale?0xa67964:0x825159,x+1,y+2,x+2,y+1,t-2,y+1,t-1,y+2,t-2,y+3,x+2,y+3);
            Row(x+2,y,w-2,pale?0xf4c47c:0xc9805f);
            Row(x+1,y+1,w-2,pale?0xd39868:0xb26c58);
            Row(x+1,y+2,w/2,pale?0xbf8261:0x9d5851);
            P(x+2,y+1,pale?0xffdd9a:0xdd985c);
            P(t-1,y+2,0x74414c);
        }

        internal void WayCairn(int v)
        {
            Clear();
            // A broad foot, a pair of offset fieldstones and a thin cap.
            // Keep the shadow under the slab, away from the bright edge.
            bool low=v==1;
            int top=low?10:v==2?6:7;
            int left=v==2?3:v==3?5:4;
            int right=v==2?11:13;
            FloatStone(0,17,15,false);
            FloatStone(low?1:3,13,low?13:12,true);
            Row(5,15,5,0xc08266);
            P(4,16,0xb4755a);
            Line(3,19,6,18,0xaa6959);
            Row(11,20,2,0x64374b);
            if(!low)
            {
                int a=v==3?4:2;
                FloatStone(a,9,v==2?13:12,false);
                Row(a+1,11,4,0xd68960);
                Row(a+2,12,3,0xa16152);
            }
            if(v==3)
            {
                Line(6,17,8,21,Basalt);
                Line(5,18,6,19,0xc8835e);
            }

            // A short faded ribbon hangs straight from the joint.
            int tie=v==2 ? 4:10;
            int end=top+7;
            Rect(tie-1,top+2,4,5,Basalt);
            Rect(tie,top+3,2,4,0xb23f40);
            Rect(tie,top+3,1,3,0xeb5841);
            Row(tie,top+3,2,0xff8d5f);
            P(tie,end,0x922f42);
            P(tie+2,end-1,0x922f42);
            P(tie+1,end-1,Basalt);
            Plane(Basalt,left-1,top+2,left+1,top-1,right-2,top-1,right,top+1,right-1,top+2);
            Row(left+1,top-1,right-left-2,0xe9aa72);
            Row(left,top,right-left,0xc8835e);
            Row(left,top+1,right-left,0x9c6051);
            Row(left+1,top-1,3,0xffd58e);
            Row(left,top,3,0xe9aa72);
            if(v==2 || low) Row(left+3,top-2,3,0xe9aa72);
            Row(2,20,3,0x60384a);
            Row(1,21,3,Basalt); P(9,20,Basalt); P(14,20,Iron);
        }

        // A heavy cap pulled back on its leather loop. The small cut in
        // the near rim, the far hinge and the foot never move between draws.
        internal void RainJar(int units)
        {
            Clear();
            string[] shell={
                "................",
                "................",
                "......####......",
                ".....#kwwH#.....",
                ".....#H##b#.....",
                "....###kk###....",
                "..##wwwkkkHH##..",
                ".#wkkkHHHkkkHb#.",
                "#kwkkkwkkHHHbbH#",
                "#HkkHHHHbbboooH#",
                "#bH##########oH#",
                "#wo#........#ow#",
                "#wk..........kH#",
                "#Hwk........kHb#",
                "o#HkkwwwkkkHHbo#",
                ".#bHHHH#HHbbbo#.",
                ".#Hbooo#oooobb#.",
                ".#kHHH#Hbb#bbo#.",
                ".#kHkk#Hkk#Hbo#.",
                "..#HHb#Hkk#bo#..",
                "...#bb#HHbbb#...",
                "....oo####oo....",
                "................",
                "................"
            };
            for(int y=0;y<shell.Length;y++)
            for(int x=0;x<16;x++)
                P(x,y,shell[y][x] switch
                {
                    '#'=>Hair, 'w'=>0xffedbe, 'k'=>0xdcae78,
                    'H'=>0xb27353, 'b'=>0x915147, 'o'=>0x5f3440, _=>0
                });
            // The dipper hangs from one side by the lip while the well
            // is in use. On the last draw the lid settles into the ring.
            if(units==0)
            {
                Rect(0,0,16,10,0);
                Plane(Hair,0,10,4,7,11,7,15,10,15,12,12,14,3,14,0,12);
                Plane(0xc38961,1,10,4,8,11,8,14,10,13,12,3,12,1,11);
                Row(3,9,10,0xeac18a);Row(2,10,8,Knot);
                Row(4,13,8,0x88413d);
                Row(4,14,8,0xbd7850);
                // Recessed bronze ring, lying flat.
                Row(5,9,6,0x895043);Row(6,10,4,Hair);Row(6,11,4,0xf3b665);
                P(5,10,0x92513f);P(10,10,0x63383d);
                return;
            }
            Line(12,12,14,3,Hair);Line(11,12,13,3,Hair);
            Line(11,10,13,4,0xf7c972);
            Rect(13,3,2,2,Hair);P(13,3,0xfadd9d);
            const int deep=0x101831, cold=0x145570, lip=0x2e9cb1, sun=0x8be5cd;
            Row(4,11,8,units==3?cold:deep);
            Row(2,12,12,units==1?deep:units==2?cold:lip);
            Row(4,13,8,units==1?cold:lip);
            Row(5,14-units,units+1,units==1?lip:sun);
            if(units>1) P(9,13,0x66d9cf);
            else Row(5,13,3,0x51b6c0);
            if(units==3)Row(8,12,2,sun);
            Row(10,11,4,0x482539);Row(11,11,2,Knot);
            Row(10,12,4,0x733846);Row(10,12,2,0xd77949);
            Row(11,13,2,0x452334);
        }

        // Short boards overlapping the peg, a bronze nail to each, fresh
        // cuts in the sun-bleached face. Only Examine knows the destinations.
        internal void RouteBoards(int kind)
        {
            Clear();
            const int wood=0x965344, dark=0x693637, face=0xd39151, cut=0xffedaf;
            int stem=kind==0?5:kind==3?9:7;
            Rect(stem-1,1,4,21,Hair);
            Rect(stem,2,2,19,wood);
            Rect(stem,2,1,18,face);
            Row(stem-1,2,4,Knot);
            Row(stem-3,21,7,dark);
            P(stem-3,20,Hemp);P(stem+3,20,Hair);
            void Arm(int from,int to,int top,int pitch)
            {
                for(int x=from;x<=to;x++)
                {
                    int y=top+(x<stem?pitch:0);
                    int tooth=(x==to || x==from)?1:0;
                    Rect(x,y+tooth,1,6-2*tooth,Hair);
                    if(tooth>0)continue;
                    P(x,y+1,x==stem+1?Hemp:Knot);
                    P(x,y+2,face);
                    P(x,y+3,wood);
                    P(x,y+4,dark);
                    if(x==stem)
                    {
                        P(x,y+2,cut);P(x,y+3,Hair);
                    }
                    else if(x<stem-1 || x>stem+1)
                    {
                        if((x+kind)%3!=1)P(x,y+3,dark);
                        if((x+kind+top)%4<2)P(x,y+2,wood);
                        if((x+kind)%4==1)P(x,y+3,Knot);
                    }
                }
            }
            switch(kind)
            {
                case 0: Arm(2,15,3,0);Arm(0,8,10,0);break;
                case 1: Arm(0,10,3,0);Arm(5,15,11,0);break;
                case 2: Arm(0,10,3,1);Arm(4,14,11,0);break;
                default: Arm(0,12,3,0);Arm(7,15,11,-1);break;
            }
            int wrap=kind==0 ? 16 : 17;
            Row(stem-2,wrap,6,Fold);Row(stem-1,wrap,4,Slate);
            Row(stem-1,wrap+1,4,Hair);Row(stem,wrap+1,3,Warp);
            int tie=kind==0 || kind==2 ? stem+3 : stem-3;
            Row(tie,wrap,2,Fold);Rect(tie,wrap+1,2,3,Hair);
            Rect(tie,wrap+1,1,2,Selvedge);
        }
    }
}

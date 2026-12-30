using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // The sentry has an iron helmet, a bone blade and no shield.
        // Sketch the gap beside the weapon before spending pixels on ribs.
        void WatchShape(int k)
        {
            Clear();
            void Leg(int x,int bend,int ankle,int y)
            {
                for(int i=0;i<2;i++)
                {
                    Line(x+i,14,bend+i,17,S); Line(bend+i,17,ankle+i,y,S);
                }
                Row(ankle,y,4,S);
            }
            switch(k)
            {
                case 0: // Brow down. Knife high and clear of the body.
                    Plane(S,1,6,2,2,7,1,10,4,10,8,8,9,7,16,4,16,3,9);
                    Plane(S,4,9,1,10,0,14,2,14,2,12,6,13,10,14,14,13,14,11,9,10);
                    Plane(S,12,14,12,7,15,3,15,10,13,14);
                    Leg(4,3,1,21); Leg(7,10,10,21); break;
                case 1: // Frontal pot helm. Blade down across the knees.
                    Rect(3,2,10,6,S);Rect(5,7,6,9,S);Row(2,5,12,S);
                    Plane(S,1,12,1,8,6,8,14,11,14,14,5,11,3,13);
                    Plane(S,15,16,3,13,3,10,12,13);
                    Leg(5,4,4,21); Leg(9,10,9,21); break;
                case 2: // Crouched, wrapped around the low guard.
                    Plane(S,4,14,2,10,6,8,7,4,13,5,14,9,12,11,8,11,9,15);
                    Plane(S,4,11,7,12,13,12,13,14,5,14,1,15);
                    Plane(S,8,15,15,11,15,15,10,16);
                    Leg(4,2,0,20); Leg(7,11,9,21); break;
                case 3: // Split stance, enormous blade cocked behind the shoulder.
                    Plane(S,4,9,4,4,6,2,11,2,13,7,10,8,10,10,14,11,14,14,12,14,11,12,9,16,4,15);
                    Plane(S,1,0,4,3,3,14,0,12,1,10);
                    Row(2,10,6,S);Row(3,11,4,S);
                    Leg(5,4,2,21); Leg(7,10,10,21); break;
                case 4: // Stilted, watching over the hilt.
                    Plane(S,0,6,4,1,8,1,11,4,10,7,7,8,7,14,3,14,2,8);
                    Rect(1,9,11,3,S); Rect(10,10,3,10,S);
                    Plane(S,10,12,14,8,12,21);
                    Leg(3,1,2,21); Leg(5,7,6,21); break;
                default: // Two handed rising diagonal, eye socket in profile.
                    Plane(S,1,8,2,4,5,2,9,3,10,6,9,9,6,10,9,16,3,16);
                    Plane(S,0,11,3,9,4,12,8,13,13,9,15,9,12,14,6,16,1,14);
                    Plane(S,9,15,13,6,15,4,15,11,11,14);
                    Leg(3,3,2,21); Leg(7,11,9,21); break;
            }
        }

        void EarlyHelm(int x,int y)
        {
            Relic(x,y,
                "...#####...",
                "..#iiaas#..",
                ".#iaasssx#.",
                ".#asxssrx#.",
                "#snaaiiaas#",
                ".#xr#bobbo#",
                ".#xo#o#d#o#",
                ".#sb#+ow+o#",
                "..##bdw#w#.",
                "....#owdw#.",
                ".....####..");
        }

        void EarlyStance(int x,int y)
        {
            Relic(x,y+10,
                "..#######.......",
                ".#ddobwbd#......",
                ".#w#dbo#ob#.....",
                ".#d#obwwdob#....",
                ".#d#b#b#o#b#....",
                "..#odbwdb##.....",
                "...#bw#bwb#.....",
                "...#d##.#do#....",
                "..#do#..#odo#...",
                "..#b#....#db#...",
                ".#wd#....#odb#..",
                ".#bdw#...#bdwd#.",
                "..####....####..");
            EarlyHelm(x,y);
            Relic(x+10,y+3,
                ".....#",
                "....#w",
                "...#wd",
                "...#wd",
                "..#wdb",
                "..#wd#",
                "..#do#",
                "..#b#.",
                ".#db#.",
                "#bwwd#",
                "#bdwb#",
                ".#ro#.",
                ".#bo#.",
                "..##..");
        }

        void Shoulder()
        {
            Clear();
            Relic(0,0,
                ".#..............",
                "#w#.............",
                "#wd#............",
                "#wd#............",
                "#wd#............",
                "#wb#............",
                "#db#............",
                ".#d#...........#",
                ".#b#............",
                ".#o#########....",
                ".#b#dwdddoddb#..",
                "#wdbo#bwdb#bd#..",
                "#ddo#dbo#d#.obo#",
                ".#b##obwdo#.#dw#",
                ".###ob#ob#..#bo#",
                "...#dwdwb#...##.",
                "...#wo#bdb#.....",
                "..#do#..#w#.....",
                "..#d#...#b#.....",
                ".#bw#....#d#....",
                ".#do#....#db#...",
                ".#bdw#...#bwd#..",
                "..####....###...");
            EarlyHelm(4,1);
        }

        void HighGuard()
        {
            Clear();
            Relic(0,8,
                "...#######....#d",
                ".##dwbo#bd#..#wb",
                "#bo#dwdb#d#.#wd#",
                "#d#bobwdoob#wd#.",
                "#w#odb#o#dbwd#..",
                "#b##obdbobwo#...",
                ".#wd#o#bwd#b#...",
                "..#bwbdwb#r#....",
                "..##dwb#bb#.....",
                "...#wb#.#dw#....",
                "..#db#..#bd#....",
                "..#d#...#do#....",
                ".#db#..#bo#.....",
                ".#bwd#.#bdwb#...",
                "..####..####....");
            EarlyHelm(0,1);
            Relic(12,5,"...#","..#w",".#wd","#wdb","#wd#","#b#.");
        }

        static void StudyWatch(string folder)
        {
            const int w=156,h=32;
            var board=new int[w*h];
            Array.Fill(board,0xd6ae81);
            var tile=new BeatingForms();
            for(int i=0;i<6;i++)
            {
                tile.WatchShape(i);
                tile.Blit(board,w,13+i*26,4,1);
            }
            Write(Path.Combine(folder,"oath.ppm"),board,w,h);
            const int tw=108,th=82;
            board=new int[tw*th];
            Array.Fill(board,0xd6ae81);
            for(int i=0;i<3;i++)
            for(int j=0;j<4;j++)
            {
                tile.Clear();
                if(i==0)tile.EarlyStance(0,0);
                else if(i==1)tile.Shoulder();
                else tile.HighGuard();
                tile.Blit(board,tw,14+26*j,2+26*i,(j+1)%4);
            }
            Write(Path.Combine(folder,"sentries.ppm"),board,tw,th);
            for(int j=0;j<4;j++)
            {
                tile.Sentry();
                for(int v=0;v<24;v++) Array.Fill(board,0xe1bc90,(v+28)*tw+26*j,26);
                tile.Blit(board,tw,14+26*j,28,(j+1)%4);
            }
            Write(Path.Combine(folder,"brow.ppm"),board,tw,th);
            for(int i=0;i<3;i++)
            for(int j=0;j<4;j++)
            {
                tile.Sentry(j<2,(j&1)!=0);
                for(int v=0;v<24;v++) Array.Fill(board,0xe1bc90,(v+2+26*i)*tw+26*j,26);
                tile.Blit(board,tw,14+26*j,2+26*i,i==0?1:i==1?3:0);
            }
            Write(Path.Combine(folder,"watch.ppm"),board,tw,th);
        }
    }
}

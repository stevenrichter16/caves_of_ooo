using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Fixed block and repeatable stair edges. Change the large
        // dark shapes inside the face and the way they break in the sun.
        void IronBlockTrial(int k)
        {
            const int coal=0x532d40, plum=0x773644,brick=0x9e4742,
                fired=0xc36345, iron=0xdc804e, buff=0xf2a965;
            Clear();
            Rect(0,0,96,42,coal);
            Rect(1,1,94,24,0xd98157);
            Row(1,23,94,0xb95f43);
            Row(2,22,85,0xffbd79);
            Rect(1,24,94,17,plum);
            switch(k)
            {
                case 0: // mineral bands close together, a broken cap at the right
                    Plane(brick,1,24,94,24,94,33,77,34,64,32,30,34,1,34);
                    Plane(fired,1,24,94,24,94,29,73,28,38,31,1,30);
                    Plane(plum,15,32,62,30,48,32,22,33);
                    Line(1,27,35,27,iron); Line(26,27,61,26,iron);
                    Line(1,36,39,36,brick); Line(30,36,77,34,brick);
                    Plane(coal,73,40,73,37,81,34,83,30,92,31,85,39);
                    Row(69,30,15,iron); Row(75,29,7,buff); Row(82,31,8,fired);
                    break;
                case 1: // alternating narrow columns
                    for(int i=2;i<88;i+=11)
                    {
                        int n=i%7;
                        Plane(brick,i,24,i+8,24,i+6,34+n,i+1,39-n);
                        Rect(i,24,3,9+n,fired); Row(i,25,6,iron);
                        Line(i+8,30,i+9,39,coal);
                    }
                    break;
                case 2: // dark rock skin on sunlit spalls
                    Plane(fired,1,24,42,24,45,27,25,33,24,37,1,36);
                    Plane(brick,53,24,94,24,94,33,88,37,71,37,69,32,62,32);
                    Plane(iron,66,24,91,24,89,28,70,28,67,30,62,30);
                    Plane(iron,1,24,26,24,24,28,6,30,1,29);
                    Plane(plum,1,33,26,31,21,36,8,37);
                    Plane(coal,28,37,40,34,47,28,53,30,57,35,70,36,79,40,17,40);
                    Row(2,31,14,brick); Row(30,27,8,buff); Row(57,35,13,brick);
                    Row(70,29,15,plum); Row(88,30,7,iron); Row(75,38,15,coal);
                    break;
                case 3: // slanting stack
                    Plane(fired,1,24,94,24,94,30,44,37,1,33);
                    for(int i=7;i<87;i+=23)
                    {
                        Plane(coal,i,41,i+2,33,i+11,25,i+7,36,i+14,37,i+12,40);
                        Plane(brick,i+8,35,i+14,26,i+21,28,i+23,32);
                        Line(i+12,29,i+20,28,buff);
                    }
                    break;
                case 4: // pockets of pigment washed from plunging seams
                    Plane(brick,1,24,94,24,94,36,73,32,55,34,20,36,1,32);
                    Plane(fired,1,24,94,24,94,27,33,26,27,31,16,30,11,28,1,28);
                    Plane(coal,1,38,28,38,36,36,41,36,48,40,1,40);
                    Plane(plum,1,35,5,31,12,32,21,35,31,32,35,26,38,25,37,33,43,33,60,31,70,29,78,32,85,32,90,40,1,40);
                    Plane(fired,45,27,56,28,71,25,76,28,62,29,55,31);
                    Plane(coal,45,35,66,32,69,32,74,35,64,36,65,39,94,38,94,40,43,40);
                    Line(10,34,29,36,brick); Row(31,31,3,iron); Row(34,26,2,buff);
                    Row(74,34,9,brick); Row(64,37,18,plum);
                    break;
                case 5: // umber skin across pebbles
                    Rect(1,24,94,10,brick);
                    for(int x=0;x<=90;x+=4)
                    {
                        int d=(x*x/7+x)%11;
                        Rect(x+2,25,2,d,plum);
                        Row(x+1,27+d,4,coal); Row(x+2,26+d,2,fired);
                    }
                    break;
            }
        }

        static void OxideTrials(string folder)
        {
            const int w=310,h=203;
            int[] rgb=new int[w*h];
            Array.Fill(rgb,0xe0ae88);
            var f=new BeatingForms(96,42);
            for(int i=0;i<6;i++)
            {
                f.IronBlockTrial(i);
                for(int n=0;n<3;n++)
                {
                    int start=(i/3)*52+5;
                    int cx=(i%3)*103+52;
                    if(n==0)f.Blit(rgb,w,cx,start,0);
                    else if(i%2==0)f.Blit(rgb,w,52+i/2*103,57+n*48,n==1 ? 2 : 3);
                }
            }
            Write(Path.Combine(folder,"oxide.ppm"),rgb,w,h);

            const int run=384, test=68;
            var band=new BeatingForms(run,18);
            band.RockVarnish();
            var result=new int[run*test];
            Array.Fill(result,0xd08056);
            band.Blit(result,run,run/2,3,0);
            Array.Fill(result,0x939393,run*23,run*23);
            band.Blit(result,run,run/2,25,3);
            for(int x=0;x<run;x++)
            for(int y=0;y<18;y++)
            {
                int edge=Math.Min(x%96,95-x%96);
                if(x%96<7 || x%96>88)continue;
                result[(47+y)*run+x]=IronFace(56+x+x/96*53,17-y,edge-7);
            }
            Write(Path.Combine(folder,"varnish.ppm"),result,run,test);
        }
    }
}

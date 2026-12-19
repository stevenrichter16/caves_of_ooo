using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            const int Pitch=0x281b19, EndGrain=0x593227, Tie=0x875135, Hewn=0xbb7741,
                Cut=0xe9ae61, Cord=0xe9c282, Fibre=0x986439, Waterline=0x245851;

            // The four treads rise a total of 18 pixels in one ordinary step.
            internal void TimberFlight(bool fromWest)
            {
                for(int i=0;i<16;i++)
                {
                    int x=fromWest ? i : 15-i;
                    int top=1 + (i/4)*5;
                    Fill(x,0,1,top+4,0x14211c,91);
                    Fill(x,2,1,top+4,Pitch);
                    Fill(x,3,1,top+2, i%4==0 ? EndGrain : Tie);
                    Fill(x,top,1,23,Pitch);
                    int plank=(i%4) switch {0=>EndGrain, 1=>Hewn, 2=>Cut, _=>0xf2cb84};
                    Fill(x,top+2,1,20,plank);
                    if(i%4==2)
                    {
                        Dot(x,top+5,Pitch); Dot(x,top+18,Pitch);
                        Dot(x,top+11,Hewn);
                    }
                    Dot(x,top+1,Fibre);
                    if(i%4!=0) Dot(x,top+22,Cord);
                }
            }

            internal void DrawTrestle(UpperLevelLayout plan,int x,int y)
            {
                bool left = !plan.TrySupport(x-1,y,out _), right = !plan.TrySupport(x+1,y,out _);
                bool front = !plan.TrySupport(x,y+1,out _), rear = !plan.TrySupport(x,y-1,out _);
                bool landing = plan.TryStair(x,y,out _);
                bool post = landing || left || right || x%3==0;
                int bottom=Lift, top=Lift+23;
                for(int i=0;i<16;i++)
                {
                    int u=x*16+i;
                    int edge = left ? i : right ? 15-i : 16;
                    int chamfer=landing ? 0 : edge switch
                    {
                        0=>12,1=>10,2=>8,3=>7,4=>6,5=>5,6=>4,7=>3,8 or 9=>2,10 or 11=>1,_=>0
                    };
                    int a=bottom+(front ? chamfer : 0), b=top-(rear ? chamfer : 0);
                    int board=Fleck(u/4, y/3)%6;
                    int baseColor=board switch { 0=>0xa5673c,1=>0xbf844d,2=>0xaa7242,3=>0xb67f4d,_=>0xb37843 };
                    // Four planks per cell. Use world coordinates for wear and seams.
                    for (int j=a;j<=b;j++)
                    {
                        int n=Fleck(u,24*(Zone.Height-y)+j);
                        int c=i%4==0 ? 0x603824 : i%4==1 ? 0xd7a460 : baseColor;
                        if(n%13==0) c=i%4==0 ? Tie : 0x946036;
                        if(n%29==0 && i%4!=0) c=Cut;
                        if (!landing && edge<2) c=edge==0 ? Pitch : Hewn;
                        if ((j==a+4 && front || j==b-4 && rear) && i%4==2) c=EndGrain;
                        Dot(i,j,c);
                    }
                    if (rear)
                    {
                        Fill(i,b-2,1,4,Pitch);
                        Dot(i,b-1,Tie); Dot(i,b,Hewn);
                        int sag=Abs((u+44)%48-24);
                        int rail=b+3+(sag*sag/212);
                        Dot(i,rail-1,Pitch); Dot(i,rail,i%3==0 ? Fibre : Cord);
                    }
                    if (!front) continue;
                    // The beam casts a narrow shadow. Water between piles remains visible.
                    Fill(i,a-10,1,6,0x102124,84);
                    Fill(i,a-6,1,8,Pitch);
                    Fill(i,a-4,1,4,EndGrain);
                    Dot(i,a-2,i%8==0 ? Pitch : Tie);
                    Dot(i,a,Hewn); Dot(i,a+1,Cut);
                    if(landing) Fill(i,2,1,10,EndGrain);
                }
                if ((left || right) && !landing)
                {
                    int pin=left ? 1 : 13;
                    Fill(pin,bottom+4,2,16,Pitch);
                    Fill(pin,bottom+5,1,14,Cord);
                }
                if (rear && post) Capstan(left && !landing ? 9 : 3,top-2);
                if (front && post && (!left || landing))
                {
                    // Diagonal knees, a tarred shoe and broken reflected light.
                    for(int i=0;i<11;i++)
                    {
                        int at=4+i;
                        Fill(at,4+i,1,3,Pitch);
                        Dot(at,5+i,Tie);
                    }
                    Fill(0,0,11,2,0x11171c,126);
                    Fill(1,1,6,17,Pitch);
                    Fill(2,3,4,11,EndGrain);
                    Fill(2,6,1,7,Hewn); Fill(3,4,1,9,Tie);
                    if (!landing)
                    {
                        Fill(0,2,4,1,Waterline); Fill(5,1,5,1,Waterline);
                        Fill(6,3,2,1,0x497b68);
                    }
                    Capstan(2,bottom-4);
                }
            }

            void Capstan(int x,int y)
            {
                Fill(x-1,y,6,9,Pitch);
                Fill(x,y+1,4,7,EndGrain);
                Fill(x,y+1,1,7,Hewn);
                Fill(x-1,y+3,6,2,Fibre);
                Fill(x-1,y+4,5,1,Cord);
                Fill(x,y+7,4,2,Cut);
                Dot(x+2,y+7,Tie); Dot(x,y+8,Cord);
            }
        }
    }
}

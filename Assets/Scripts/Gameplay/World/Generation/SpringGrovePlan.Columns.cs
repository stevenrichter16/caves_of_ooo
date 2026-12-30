using System;

namespace CavesOfOoo.Core
{
    internal sealed partial class SpringGrovePlan
    {
        // A column is a solid, living light. Build with real columns so the
        // breaks work at night and a traveler can cut a new way through.
        void RaiseColumns()
        {
            int face = land.Facing;
            int side = land.LongSide;
            int high = land.Character=="young fringe" ? ry-1 : ry;
            switch (land.Site.Layout)
            {
                case GroveLayout.Cathedral:
                    // A long perspective of paired piers. The outer pair is
                    // farther apart, so the western bank has an open end.
                    for (int s=-1;s<=1;s+=2)
                    for (int j=-1;j<=1;j+=2)
                    {
                        Pier(s*3,j*4,j);
                        Pier(s*8,j*4,j);
                        Pier(s*12,j*5,j);
                        Pier(s*19,j*4,j);
                    }
                    break;

                case GroveLayout.Corridor:
                    // Opposing lengths of growth tighten at the water.
                    for (int j=-1;j<=1;j+=2)
                    for (int k=-2;k<=2;k++)
                    {
                        int start=k*5-1;
                        int y=j*(3+Math.Abs(k)/2);
                        Post(start,y); Post(start+1,y);
                        if (k!=0) Post(start+2,y);
                    }
                    break;

                case GroveLayout.Procession:
                    // Walk beside the procession, with one broad open side.
                    for (int k=-3;k<=3;k++)
                    {
                        int x=k*6+side;
                        int y=face*(4+Math.Abs(k)%2);
                        Pier(x,y,face); Post(x+1,y);
                        if (k%2==0) Post(x+side*2,-face*4);
                    }
                    break;

                case GroveLayout.Divide:
                case GroveLayout.Rupture:
                    // Two buttresses meet the road from opposite directions.
                    // A rupture steps back in a long diagonal.
                    bool split=land.Site.Layout==GroveLayout.Rupture;
                    for (int s=-1;s<=1;s+=2)
                    {
                        for (int i=0;i<6;i++)
                        {
                            int x=s*(4+(split ? i*2 : i/3));
                            int y=s*face*(2+i);
                            Post(x,y); Post(x+s,y);
                        }
                        Post(s*10,-s*face*3); Post(s*11,-s*face*3);
                    }
                    break;

                case GroveLayout.Overgrowth:
                    // The longer rank has started creeping toward the wood.
                    // Its opposite is collapsing in short, offset groups.
                    for (int i=3;i<=11;i++)
                        if (i!=8) Post(side*i,-high);
                    Pier(side*6,-high-1,-1);
                    Post(side*5,-high-1);
                    Post(side*11,-high-1);
                    Pier(side*12,-high-2,-1);
                    for (int i=3;i<=10;i++)
                        if (i!=6 && i!=7) Post(-side*i,-high+(i>6 ? -1 : 0));
                    Pier(-side*4,-high-1,-1);
                    Post(-side*9,-high-2);
                    for (int i=0;i<4;i++) Post(-side*(i+7),ry-i/2);
                    Pier(side*5,ry,1);
                    Pier(side*12,ry-1,1);
                    break;

                case GroveLayout.Monument:
                case GroveLayout.Threshold:
                    // Pass the pair of doorposts into an open forecourt.
                    for (int j=-1;j<=1;j+=2)
                    {
                        for (int i=0;i<4;i++)
                        {
                            Post(-side*7,j*(3+i));
                            Post(-side*8,j*(3+i));
                        }
                        Post(-side*3,j*5); Post(-side*4,j*5);
                        Pier(side*10,j*4,j);
                        Post(side*11,j*4);
                    }
                    break;

                case GroveLayout.Basin:
                case GroveLayout.Crescent:
                    for (int i=-10;i<=10;i++)
                    {
                        if (i%4==0) continue;
                        int height=6-i*i/24;
                        Post(i,face*height);
                        if (land.Site.Layout==GroveLayout.Basin && Math.Abs(i)>4)
                            Post(i,-face*height);
                    }
                    for (int j=0;j<4;j++)
                    {
                        Post(-side*10,-face*j);
                        Post(-side*(10-j),-face*4);
                    }
                    break;

                default:
                    // Outlying islands alternate with an irregular inner group.
                    for (int i=-3;i<=3;i++)
                    {
                        int x=i*6+land.Roll(i,0,215)%3-1;
                        int y=(i%2==0 ? face : -face)*(3+land.Roll(i,0,216)%3);
                        Pier(x,y,Math.Sign(y));
                        Post(x+1,y); Post(x+2,y+Math.Sign(y));
                    }
                    break;
            }

            // A crossing can interrupt several piers on the same side.
            // Continue at the back of a colony, never plug a walking gap.
            for (int k=0;Columns.Count<16 && k<14;k++)
            {
                int x=side*((k%7)*3-9), y=k<7 ? -6 : 6;
                Post(x,y);
                Post(x+1,y);
            }
        }

        void Pier(int x,int y,int direction)
        {
            Post(x,y); Post(x,y+direction);
        }

        bool WoodedShoulder(int side,int row) => land.Site.Layout switch
        {
            GroveLayout.Procession or GroveLayout.Crescent => row==land.Facing,
            GroveLayout.Monument or GroveLayout.Threshold => side!=land.LongSide,
            GroveLayout.Divide or GroveLayout.Rupture => side*land.Facing==row,
            GroveLayout.Basin => side>0 || row==land.Facing,
            _ => true
        };
    }
}

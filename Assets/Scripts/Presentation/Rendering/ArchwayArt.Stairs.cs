using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // Only the contact shadow belongs to the approach. Every tread
        // fits inside the face and the first few pixels of the upper turf.
        readonly partial struct Painter
        {
            internal void Threshold()
            {
                Fill(1,22,14,2,0x1c1210,54);
                Fill(0,23,16,1,0x1c1210,94);
            }

            internal void CopyFace(Painter original)
            {
                for(int j=0;j<height;j++)
                    System.Array.Copy(pixels,original.start+j*Stride,pixels,start+j*Stride,W);
            }

            internal void FrontSteps(bool timber,bool red,bool pale,int offset,bool left,bool right,int ore=-1)
            {
                int dark=timber ? 0x321e18 : red ? 0x58281c : pale ? 0x604425 : 0x69301f;
                int joint=timber ? 0x583421 : red ? 0x7c3c28 : pale ? 0x826337 : 0x964925;
                int face=timber ? 0x824e2d : red ? 0x9f5234 : pale ? 0xaa8451 : 0xbc602d;
                int top=timber ? 0xbb8750 : red ? 0xd88050 : pale ? 0xd6b47b : 0xe6964d;
                int light=timber ? 0xd6a663 : red ? 0xe69b63 : pale ? 0xe4ca93 : 0xf4af64;
                int edge=timber ? 0xf2c980 : red ? 0xffc98a : pale ? 0xfde3a9 : 0xffdc86;
                if(ore>=0)
                {
                    // The front flight and the side cut are the same
                    // material. Keep a bright worn nose and a deep return.
                    dark=BeatingForms.StepInk(ore,0);
                    joint=BeatingForms.StepInk(ore,1);
                    face=BeatingForms.StepInk(ore,3);
                    top=BeatingForms.StepInk(ore,5);
                    light=BeatingForms.StepInk(ore,7);
                    edge=BeatingForms.StepInk(ore,9);
                }
                // The opening narrows into the cut. Shadow on the inside
                // edges separates the treads from the shelf around them.
                if(offset==0)
                {
                    // A desert top may already include an imported flight.
                    // Clear its whole projection, including the rear tread.
                    if(ore>=0)
                        for(int j=0;j<27;j++)System.Array.Clear(pixels,start+j*Stride,W);
                    Fill(0,0,W,2,0x140f0e,73);
                    Fill(0,2,W,2,0x140f0e,142);
                }
                for(int step=0;step<4;step++)
                {
                    int half=12-step*2;
                    int west=left ? half : Min(half,8);
                    int east=right ? half : Min(half,8);
                    int bottom=4+step*6;
                    for(int j=0;j<6;j++)
                    for(int column=0;column<W;column++)
                    {
                        int i=column-W/2+offset*W;
                        int side=Min(i+west,east-1-i);
                        if(side< -1 || side<0 && offset!=0 && half<=8) continue;
                        int grain=Fleck(i+21,step*13+j);
                        int c=j switch {0=>dark,1=>face,2=>edge,3=>light,_=>top};
                        if(j>=3 && grain%11==1) c=j==3 ? top : light;
                        if(timber)
                        {
                            if(j==4 && (i+step*3+30)%11<4) c=face;
                            if(j==3 && side==1) c=joint;
                        }
                        else if(i==(step%2==0 ? -3 : 3) || step==0 && i==5)
                            c=j<=1 ? joint : j==2 ? light : face;
                        if(ore>=0 && j==3 && side>1 && Abs(i+step%3-1)<4) c=edge;
                        if(side<0)
                        {
                            if(j>=4) continue;
                            c=i<0 ? dark : joint;
                        }
                        else if(side==0) c=j<2 ? dark : i<0 ? face : light;
                        Dot(column,bottom+j,c);
                    }
                }
            }
        }
    }
}

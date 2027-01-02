using CavesOfOoo.Core;
using UnityEngine;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // Centre in native pixels. The ends flatten as the road clears the
        // two frontages. No owner, hazard or extra movement cost on moss.
        static int SweepCentre(int u) => 300 - (Clamp(u,120,1176)-648)*3/8;

        void DrawBroadstep(GrovelandsCompositionPlan p)
        {
            GreatFan = default;
            if (shelves != null) System.Array.Clear(shelves,0,shelves.Length);
            Clearing = new Vector4(648,300,3,4);
            Canopy = new byte[Zone.Width*Zone.Height];
            RayFilter = .44f;
            for (int x=0;x<Zone.Width;x++)
            for (int y=0;y<Zone.Height;y++)
            {
                int d = Abs(y*H+H/2-SweepCentre(x*W+W/2));
                double close = Clamp((d-42)*.006,0,1);
                Canopy[(Zone.Height-y-1)*Zone.Width+x] = (byte)(6+close*(125+52*p.Canopy(x,y)));
            }
            DrawRoof(p,fold:true);
            for (int u=0;u<Width;u++)
            {
                int v = SweepCentre(u);
                double edge=121+8*Sin(u*.029)+5*Sin(u*.017);
                for (int j=-148;j<=148;j++)
                {
                    int x=u+(j+160)/4;
                    int n=(x/7*331+(v+j)/4*117) & 31;
                    double amount=Clamp((edge-Abs(j)+N(7))*0.013,0,1);
                    if(amount==0)continue;
                    int tone=n%7==0 ? 0xc5bc60 : n%9==2 ? 0xc8c865 : 0xbfc15b;
                    Mark(u,v+j,tone,(int)((198+n)*amount));
                }
                if (u % 5 == 0)
                {
                    int side=N(2)==0 ? -1 : 1;
                    int v0=v+side*((int)edge-10+N(29));
                    if (N(5)==1) Litter(u,v0,3,0xd4b369);
                    if (N(7)==0) Patch(u,v0,6,2,0xe5d88e,153);
                }
            }
            // A dark, trampled pocket round the free spring. Kept dry
            // at the approach. These marks survive even an empty basin.
            for(int i=0;i<36;i++)
            {
                double a=i*.69;
                int u=104+(int)(Cos(a)*(14+N(25)));
                int v=214+(int)(Sin(a)*(9+N(18)));
                Patch(u,v,6+N(10),3+N(6),i%3!=1?0x426839:0x796f3c,159);
                if(i%5==1)Litter(u,v,3,0xabaf56);
            }
            for(int i=0;i<91;i++)
            {
                int x=98+N(24);
                int v=218+i;
                if (N(7)<4)Patch(x,v,3+N(7),1+N(3),0xb29152,107);
            }
            // The blunt marks are made on the diagonal in discrete pulls.
            // The teeth splay slightly. Broken fibres soften the three tips.
            Scar(57,8,78,21,0);
            Scar(258,-10,105,28,1);
            Scar(480,7,112,25,2);
            Scar(759,0,119,34,3);
            Scar(988,-9,93,27,4);
            Scar(1174,3,105,23,5);

            void Scar(int u,int shift,int length,int spread,int variant)
            {
                int v=SweepCentre(u)+shift;
                double tilt=.34+.04*(variant%3);
                for(int j=-84;j<=84;j++)
                for(int i=-84;i<=84;i++)
                {
                    double along=.923*i-tilt*j, cross=.923*j+tilt*i;
                    double t=(along+length*.51)/length;
                    double heel=Pow((t-.16)*5.6,2)+Pow((cross+1)/13,2);
                    double mask=Clamp((1-heel)*6,0,1);
                    for(int n=-1;n<=1;n++)
                    {
                        double r=CrossWeight(t,cross,n);
                        mask=Max(mask,r);
                    }
                    if(mask<=0 || N(23)==0 && mask<.65)continue;
                    // Some pulls have a broken rake tooth. Light fibres
                    // drift in a different cluster along each groove.
                    if(t>.49 && (variant==2 || variant==5) && cross>12 && N(4)==0)continue;
                    int rib=(int)(cross*1.6+13+6*t);
                    bool glint=mask<.15 && N(3)==0 || rib%8==1 && N(5)<2 && t>.27;
                    int ink=glint ? 0xd1ca67 : mask<.5 ? 0x989d44 : 0x797e37;
                    Mark(u+i,v+j,ink,125+N(63)+(variant==3?28:0));
                }

                double CrossWeight(double t,double across,int tooth)
                {
                    double span=tooth==0 ? 1.04 : tooth<0 ? .93-.03*(variant%3) : .85+.03*(variant%3);
                    double p=(t-.10)/(span-.10);
                    if(p<=0 || p>=1)return 0;
                    double w=(tooth==0?9.4:8.2)*Sqrt(4*p*(1-p));
                    double d=Abs(across-(tooth*spread*(.08+.92*t)+2*Sin(t*4+variant)));
                    return Clamp((w-d+.8)*.36,0,1);
                }
            }
        }
    }
}

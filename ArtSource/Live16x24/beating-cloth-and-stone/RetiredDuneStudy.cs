using System;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // One column through a whole run. This is the fold in the sand
        // on top of the block. The fixed-height scarp has its own drawing.
        internal readonly struct SandFold
        {
            readonly float head,tail;
            readonly int x, summit, strength, low, high, returnLine, light, roll, wind, family, tip;

            internal SandFold(int u,int left,int right,double north,double south,int family,int wind)
            {
                this.wind=wind;
                this.family=family;
                x=u;
                int span=right-left+1;
                double t=(double)(wind==1 ? u-left : right-u)/span;
                double rise=Max(10,south-north);
                double spanFactor=Max(.21,Min(Min(1,span/175d),span/(rise*3.3)));
                double envelope=Min(Min(1,t*7.4),(1-t)*6);
                double pitch=family switch
                {
                    // Full sweep, opposing shoulders and the wind folding back
                    // over itself. The periods of the small flutes stay fixed.
                    0=>-.17+.30*Sin((.06+.91*t)*PI)-.10*t,
                    1=>-.035-.115*Sin(t*PI*2+.43)+.072*Sin(t*PI*4+.8),
                    _=>.01-.181*Cos(t*PI*2+.35)
                };
                double arc=.040*u+.009*north;
                double front=.414+spanFactor*pitch;
                double point=family==2 ? Abs(.5-t)*2 : Abs(.29-t)*1.4;
                light=(int)(1+2.1*Min(1,point)+.8*Cos(arc));
                // Short spurs need a sloping shoulder of their own, especially
                // when there is just one column between two open approaches.
                double spurt=Clamp((90d-span)/70d,0,1);
                double peak=front*rise+spurt*Min(5.5,.22*rise)*Cos((.12+.79*t)*PI);
                double ends=Min(1,(1-Sqrt(Abs(t-.5)*2))*8);
                head=(float)(1/(Max(12,peak+7)*(.37+.62*ends)));
                tail=(float)(1/(Max(16,rise-peak+9)*(.22+.73*ends)));
                double y=north+peak;
                summit=(int)Floor(y);
                tip=(int)Round((y-summit)*4)*8;
                low=Max(10,(int)(peak+9));
                high=Max(12,(int)(rise-peak+6));
                // Wind breaks the crest in one place, feathering back into
                // the sheet. Abrupt strength changes looked like square piers.
                double notch=Clamp(Abs(.375-t)*12,0,1);
                double edge=family==2 ? .82+.18*notch*notch*(3-2*notch) : 1;
                strength=Clamp((int)(31*envelope*Min(1,.83+span/130d)*Min(1,.55+rise/42)*edge),0,31);
                returnLine=family==0 ? (int)(7+Sin(t*2*PI)*4) :
                    family==1 ? (int)Round((t<.38?.38-t:t-.38)*rise*.99) :
                    (int)Round((.1+.06*Sin(.018*u))*rise);
                roll=(int)Round(Sin(arc)*4+Sin(.078*u));
            }

            // The descent runs along the curve, tapering into the sand
            // before the outline of an irregular run reaches a grid step.
            internal float Slope(int y)
            {
                int d=y-summit;
                float walk=d<0 ? -d*head : d*tail;
                float r=Clamp((1-walk)*1.24f,0,1);
                return r*r*(3-2*r);
            }

            internal static int Blend(int a,int b,int amount)
            {
                int t=Clamp(amount,0,32);
                int rb=(((a&0xff00ff)*(32-t)+(b&0xff00ff)*t)>>5)&0xff00ff;
                return rb|((((a&0xff00)*(32-t)+(b&0xff00)*t)>>5)&0xff00);
            }

            // Handfuls of bright, combed grains follow the wind over the
            // windward side. Broad warm shadow below, eroded at the toe.
            internal int InkAt(int v,out int weight)
            {
                int d=v-summit;
                int n=unchecked((x*3329+v*1777+x*v*83)^(v<<3))&1023;
                int across=(x*wind+v*2+roll+32768)%137;
                int beyond=(x+831+13*roll)%103;
                int value;
                if(d<0)
                {
                    int gap=-d;
                    int a=Clamp((low-gap)*32/low,0,32);
                    int ramp=Max(0,(a-8)*4/3);
                    value=Blend(0xe28859,0xffd58d,(ramp/4)*4);
                    int r=(gap+roll+93)%19;
                    if((r==4 || r==10) && across<75)value=Blend(value,0xffefc2,r==4 ? 10 : 7);
                    if((r==5 || r==12) && across<46)value=Blend(value,0xe49460,7);
                    if(gap<=light+1 && n%9!=0) value=0xffdf9a;
                    if(gap<=light && beyond<85)value=0xffebb2;
                    if(gap==2 && n%13<2)value=0xfff5c7;
                    if(gap<9 && gap>light && n%17==1)value=Blend(value,0xffefc1,18);
                    int rake=gap-returnLine;
                    if(family!=0 && rake is >=1 and <=4 && beyond>15)
                    {
                        if(rake==1)value=Blend(value,0xde8b61,12);
                        if(rake>=3)value=Blend(value,0xffedac,19);
                    }
                    if(gap==1)value=0xffefbc;
                }
                else
                {
                    int a=Min(32,d*32/high);
                    int reach=32-(32-a)*(32-a)/32;
                    value=Blend(0xad4b4d,0xe0895e,reach/2*2);
                    if(d==0)value=Blend(0xb75a4f,0xffebb2,tip);
                    int t=(d+roll+64)%23;
                    int windward=(x+wind*3*d+615+roll)%85;
                    if(windward<=5 && d>=2 && d<high*.69 && n%13>1)
                        value=Blend(value,0xffbb77,windward==0 ? 12 : 6);
                    if(t==6 && d>7 && across<81)value=Blend(value,0xe59062,13);
                    if(t==9 && d>8 && across<60)value=Blend(value,0xfaab6b,8);
                    int pocket=d*2+(x*wind+roll+2048)%53;
                    if(d>1 && d<high*.72 && pocket>=39 && pocket<=42 && across>52)
                        value=Blend(value,pocket<40 ? 0xffb976:0xaa4c43,pocket<40?10:5);
                    if(family==0 && d-returnLine is 0 or 1 && beyond>34)
                        value=Blend(value,d==returnLine?0xe09466:0x983e41,10);
                    if(n%113==0 && d>3)value=Blend(value,0xffce89,16);
                }
                weight=strength;
                return value;
            }
        }
    }
}

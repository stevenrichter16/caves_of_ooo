using System;
using System.IO;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Half-scale plans for a flat stain, viewed from the foot of the pan.
        // No relief, cast shadow, world object or loot.
        static void StudyImpression(string folder)
        {
            const int w=364,h=166;
            var sheet=new int[6*w*h];
            for(int pass=0;pass<2;pass++)
            {
                Array.Fill(sheet,0xe3d4bf);
                for(int i=0;i<6;i++)
                {
                    if(pass>0 && i%2>0)continue;
                    var p=new BeatingForms(w,h);
                    p.SaltPlans(i,pass!=0);
                    for(int v=0;v<h;v++)
                    for(int u=0;u<w;u++)
                        if(p.Pixels[v*w+u]!=0)
                        {
                            int y=v+i/2*h;
                            int x=u+i%2*w;
                            sheet[y*(pass>0?w:2*w)+x]=p.Pixels[v*w+u];
                        }
                }
                Write(Path.Combine(folder,pass==0?"buried.ppm":"lost-light.ppm"),
                    pass==0?sheet:sheet[..(w*h*3)],pass==0?2*w:w,3*h);
            }
        }

        void SaltPlans(int choice,bool values)
        {
            int lo=values?0xb3a4a4:S, mid=values?0xcab8b2:S,hi=values?0xf2e7d7:S;
            void Mark(int x,int y,int c) => P(182+x,82+y-(int)Round(.269*x),c);
            for(int i=-172;i<=172;i++)
            {
                double t=(i+172)/344.0;
                double h=Sin(t*PI);
                int rise=(int)(h*(48+13*Sin(t*6))), fall=(int)(h*(36-11*Cos(t*5)));
                for(int j=-70;j<69;j++)
                {
                    int d=Abs(j),e=(j<0?rise:fall)-d;
                    int r=550+i+(j<0?j:-j)+j*j/200;
                    int m=r%18, c=mid;
                    bool wear=Abs(i+54-j/2+4*(int)Sin(.16*j))<14-j/4 ||
                        Abs(i-73+j/3)<j/3-1;
                    switch(choice)
                    {
                        case 0: // Missing web and tapering pen
                            if(e<=0||wear||m<2&&e<19)continue;
                            if((d<2&&r%61<41)||m==4||m==5&&r%77<35) c=hi;
                            else if(j<0 && m>6 && m<10||m==11)c=lo;
                            break;
                        case 1: // Hinge and two unconnected fans
                            int xm=i+143;
                            if(xm<1 || j==0 || d>xm*.31 || i+d>139 || d<xm*.04 ||
                                Sin(38*Atan(1.2*j/xm))>.39 || Abs(i+3*j-31)<9)continue;
                            break;
                        case 2: // The wind has combed both halves away from one another
                            if(e<=0 || (i<113&&d<5) || wear || (m>12&&e<29))continue;
                            if((r/18)%3==1&&j<0&&e<14)continue;
                            if(m<3)c=hi;
                            if(m>7&&m<11)c=lo;
                            if((m==8||m==9)&&d<12)c=hi;
                            break;
                        case 3: // Early water table interrupts a double arcade
                            int k=(i+183-d/4)%27;
                            if(e<1 || wear || i+j>150 || d<7 || (k>6 && d>12&&e>4))continue;
                            break;
                        case 4: // A great torn pennon. Gathered at one end.
                            int b=j-(int)(h*19*Sin((t*9)))+5;
                            int sp=Abs(b);
                            int cord=i+400+sp*(b<0?1:2)-sp*sp/85;
                            if(sp>h*(b<0?38:25) || wear || (cord%23>17&&sp>9))continue;
                            if(cord%23<9)c=lo;
                            if(cord%23<2||sp==4)c=hi;
                            break;
                        default: // An eye with two frayed tips
                            if(wear||e<1||d<22*h || (m<8&&e<11))continue;
                            break;
                    }
                    Mark(i,j,c);
                }
            }
        }
    }
}

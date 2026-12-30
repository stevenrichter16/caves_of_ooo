using System;
using System.IO;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // The tracks are drawn in units of a wheel span. Try six different
        // ways a party might leave, stop on or turn across the passing bay.
        static void WayStudy(string folder)
        {
            int w=624,h=324;
            var outline=new int[w*h];
            var clay=new int[w*h];
            var quiet=new int[w*h];
            Array.Fill(outline,0xf5dab3);
            Array.Fill(clay,0xd69368);
            Array.Fill(quiet,0xd69667);
            for(int n=0;n<6;n++)
            {
                int sx=156+n%2*312,sy=54+n/2*108;
                for(int x=-149;x<149;x++)
                {
                    double bow=(x-7)*.043+3*Sin((x-n*37)*.019);
                    double u=x/93.0;
                    double q=Min(1,Abs(u));
                    double extra=(1-q)*(1-q)*(1+2*q);
                    double left=4*Sin(x*.018);
                    double other=6*Sin(x*.013-.37);
                    double main=0,visit=0;
                    double delay=0;
                    double fill=0;
                    switch(n)
                    {
                        case 0: // the continuous switch
                            main=extra*2;visit=-extra*28;
                            delay=extra;
                            break;
                        case 1: // brushed out arrival, still cart
                            main=-4*extra;
                            visit=25-4*u;
                            delay=Pow(extra,.58);
                            break;
                        case 2: // turn back under the wind
                            main=5*extra;
                            visit=-(28*extra+Min(0,18*u));
                            delay=extra*Min(1,Max(0,2-5*u));
                            break;
                        case 3: // working apron
                            main=extra*6;
                            fill=1;
                            break;
                        case 4: // interrupted fork from the far side
                            main=0;
                            visit=22-19*u;
                            delay=extra*Min(1,Max(0,2+4*u));
                            fill=.4;
                            break;
                        default: // almost swallowed by drift
                            main=-extra*3;
                            visit=-29+3*Cos(x*.048);
                            delay=.42*extra;
                            break;
                    }
                    int along=sx+x;
                    for(int y=-49;y<=49;y++)
                    {
                        int k=(sy+y)*w+along;
                        double d=y-bow;
                        var touch=(int)(d>0?d:-d);
                        double edge=15+(d<0?18+left:17+other)*extra;
                        double a=Abs(Abs(d-main)-6);
                        double b=Abs(Abs(d-visit)-6);
                        bool yard=fill>0 && d<-11 && d>-26 && Abs(u+.07)<.48;
                        bool loose=n==5 && Abs(u+d*.014+.17)<.36;
                        int block=(a<2 && !loose || delay>.3 && b<2 || yard) ? 0x241a2c :
                            touch<edge?0xccaa87:0xf5dab3;
                        outline[k]=block;
                        int c=touch>edge+1?0xd69368:touch>edge-3?0xc6885c:0xb77c59;
                        if(yard) c=touch%7==0 || ((x+200+9*(touch/7))%21==0)?0x9e6550:0xc68b69;
                        if(!loose && a<3)c=a<1?0x855348:0xa4644a;
                        if(delay>.2 && b<2 && !loose)c=delay>.6?0x985944:0xb67054;
                        if(loose && touch<edge)c=0xc98963;
                        clay[k]=c;
                        int grey=(c>>16)*3/10+((c>>8)&255)*6/10+(c&255)/10;
                        quiet[k]=(grey<113?79:grey<135?121:161)*0x010101;
                    }
                }
            }
            Write(Path.Combine(folder,"cart-outline.ppm"),outline,w,h);
            Write(Path.Combine(folder,"cart-tones.ppm"),quiet,w,h);
            Write(Path.Combine(folder,"cart-clay.ppm"),clay,w,h);
        }
    }
}

using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // A bleached shelf over thin beds of iron-stained stone. Carry
            // the seams through neighboring faces and taper them at the ends.
            internal void DrawSuncut(UpperLevelLayout plan,int x,int y)
            {
                bool west=!plan.TrySupport(x-1,y,out _),east=!plan.TrySupport(x+1,y,out _);
                bool face=!plan.TrySupport(x,y+1,out _),rear=!plan.TrySupport(x,y-1,out _);
                bool flight=plan.TryStair(x,y,out var foot),side=flight && foot.y==y;
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i;
                    int edge=Math.Min(west ? i : W,east ? W-1-i : W);
                    int turn=side ? 0 : edge switch {0=>9,1=>7,2=>5,3=>4,4 or 5=>3,6 or 7=>2,8 or 9=>1,_=>0};
                    int roll=(u/58+y*3)&1;
                    int bend=face && !flight ? turn+roll : 0;
                    int end=Lift+24-(rear && !side ? turn+roll : 0);
                    int drift=(int)Math.Round(2.1*Math.Sin(u*0.043)+1.7*Math.Sin(u*0.097));
                    int wind=Fleck(u/5,y)%5;
                    for(int j=Lift+bend;j<end;j++)
                    {
                        int v=(Zone.Height-y)*24+j;
                        int n=Fleck(u,v);
                        int streak=(v+drift+u/29)%17;
                        int c=Fleck(u/31,v/17)%3==0 ? 0xd69e69 : 0xdaa36c;
                        if(streak<3 && Fleck(u/21,v/23)%4==0 && n%7!=0)
                            c=streak==0 ? 0xc28c58 : streak==1 ? 0xf0be7a : 0xe3ad6c;
                        if(n%59==0)c=0xf1c98a;
                        else if(n%79==0)c=0xb88255;
                        // Gravel collects in small streaks just inside the lip.
                        int inset=face ? j-Lift-bend : end-j;
                        if((face || rear) && inset>=3 && inset<8+wind && n%11==0)
                            c=n%2==0 ? 0xaf7349 : 0xf2c983;
                        if(rear && end-j<=3)c=(end-j) switch {1=>0x996944,2=>0xbf8656,_=>0xeab97d};
                        if(!side && edge<3)c=edge switch {0=>0x956344,1=>0xc99058,_=>0xeaba7e};
                        if(face && j-Lift-bend<3)c=(j-Lift-bend) switch {0=>0xb4774a,1=>0xf5ce91,_=>0xe8b475};
                        Dot(i,j,c);
                    }
                    if(!face)continue;
                    int seam=7+drift/2;
                    for(int j=0;j<Lift;j++)
                    {
                        int n=Fleck(u,j+y*24);
                        int c=j<2 ? 0x653e31 : j<seam ? 0x925037 : j<14 ? 0xad6741 : 0xcc8651;
                        if(j==seam)c=0x7e452e;
                        if(j==seam+1)c=0xc98653;
                        int chalk=13+roll+(wind==0 ? -1 : 0);
                        if(j==chalk)c=0xda9556;
                        if(j==chalk+1)c=n%5==0 ? 0xe6a462 : 0xf6c987;
                        int split=(u+(j<seam ? 9 : 0)+j/5)%23;
                        if(j>2 && j<13 && split==0)c=j>seam ? 0x955034 : 0x77412f;
                        if(j>3 && j<12 && n%17==1)c=0xc07646;
                        if(edge==0 && j>1)c=0x875033;
                        Dot(i,j+bend,c);
                    }
                }
                // Small, low flakes of spalled stone. Leave the stairs clear.
                int fleck=Fleck(x,y);
                if(flight || fleck%5!=0)return;
                int px=4+fleck/11%6,py=Lift+9+fleck/37%5;
                Fill(px,py,4,1,0xb07b4c);
                Fill(px+1,py+1,3,1,0xeaba7e);
                Fill(px+1,py+2,2,1,0xf7d698);
                Dot(px+5,py-2,0xb47847);
                Dot(px+5,py-1,0xf7ce8d);
                Dot(px-2,py+1,0xedbd75);
            }
        }
    }
}

using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        internal static bool HasTrestlePile(UpperLevelLayout plan,int x,int y)
            => !plan.TrySupport(x,y+1,out _) && (plan.TryStair(x,y,out _) ||
                !plan.TrySupport(x-1,y,out _) || !plan.TrySupport(x+1,y,out _) ||
                x%3==0 && plan.TrySupport(x-2,y,out _) && plan.TrySupport(x+2,y,out _) &&
                !plan.TryStair(x-1,y,out _) && !plan.TryStair(x+1,y,out _));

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

            // Use a variable width flitch, not the tile, as the design unit.
            // A single pale run develops down the worn middle of the span.
            const int TarWood=0x201b23, Adze=0x402929, BarkLip=0x694232,
                Raffia=0xe5bd79, Flax=0xb37844, Sap=0xe0b074, OldOak=0x845641;
            static int Slat(int u,int v,int y,bool front,bool rear)
            {
                int group=u/34;
                int p=u%34;
                int at=p<5 ? 0 : p<12 ? 5 : p<18 ? 12 : p<23 ? 18 : p<30 ? 23 : 30;
                int off=p-at;
                int id=group*34+at;
                int n=Fleck(id,y);
                int heart=(front||rear) ? 10+(Fleck(id/11,y)%4) : 12;
                int lane=Abs(v-heart);
                int rub=Fleck(id+off,y+v/5)%6;
                int grain=Fleck(u+2*(v/7),y);
                bool light=lane+rub<11;
                // A few silvery replacements still have the saw marks.
                if(n%13==4)
                {
                    if(off==0) return Adze;
                    if(off==1) return rub<3 ? 0xdec092 : 0xd7a976;
                    if(off==3 && grain%3==0) return 0x8c6251;
                    return light ? 0xba9471 : 0xa47e62;
                }
                if(off==0)
                {
                    if(v<3 || v>20) return Adze;
                    if(Abs(v-12)<4 && (n&1)==1) return light ? OldOak : BarkLip;
                    return grain%4==0 ? 0x915e40 : BarkLip;
                }
                if((v==4 || v==19) && off==2 && (front&&v==4 || rear&&v==19))return Adze;
                if(off==1)
                {
                    // Raised fibres take the sky at the end of a step.
                    // Stop and restart at a joint, with a shorter fleck
                    // beside it. Keep the dark gaps above the supports.
                    int shine = v - heart + (n % 5) - 1;
                    if (n%7 >= 4 && shine >= 0 && shine < 3+n%4)
                        return shine == 0 ? 0xceac80 : 0xf6dba9;
                    if (lane>=8 && n%5<3) return Flax;
                    return light ? (n%3==0 ? 0xd19b65 : Sap) : 0xae7349;
                }
                if(grain%9==0 && lane>5) return OldOak;
                if(rub==1 && lane<6 && n%4>1) return 0xd39f66;
                return (n%5) switch
                {
                    0=>light ? 0xb47851 : 0x935a3f,
                    1=>light ? 0xc9925a : 0x996546,
                    2=>light ? 0xb8895f : 0x936246,
                    3=>light ? 0xd09556 : 0xa16b3a,
                    _=>light ? 0xb9804f : 0x9f6744
                };
            }

            internal void DrawTrestle(UpperLevelLayout plan,int x,int y)
            {
                bool left=!plan.TrySupport(x-1,y,out _), right=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _), rear=!plan.TrySupport(x,y-1,out _);
                bool landing=plan.TryStair(x,y,out _);
                // The projecting bay changes grain. Abraded tenths of boards
                // end at the real return, never part way across an open lane.
                bool bay=!rear && front && !landing;
                int top=Lift+23;
                for(int i=0;i<16;i++)
                {
                    int u=x*16+i;
                    int end=left ? i : right ? 15-i : 16;
                    int clip=landing ? 0 : end switch {0=>4,1=>2,2=>1,_=>0};
                    int a=Lift+(front ? clip : 0), b=top-(rear ? clip : 0);
                    for(int j=a;j<=b;j++)
                    {
                        int v=j-Lift;
                        int c=bay ? Slat(v+(Zone.Height-y)*24,6+u%12,31+x/6,false,false)
                            : Slat(u,v,y,front,rear);
                        if (bay && v>19 && u%7<2) c=Sap;
                        if (!bay && !front && u%33<2 && v<7) c=0xce985a;
                        // The high end of the real flight takes the hardest
                        // wear. Two glints turn in opposite directions.
                        if (landing && (left || right) && end==2 && (v>=5 && v<=9 || v>=12 && v<18))
                            c=v==9 || v==16 ? 0xdcac75 : 0xf4ddb1;
                        if(!landing && end<2) c=end==0 ? TarWood : Flax;
                        Dot(i,j,c);
                    }
                    if (rear)
                    {
                        Fill(i,b-2,1,4,TarWood);
                        Dot(i,b-1,Adze);
                        Dot(i,b,(u/5)%4==2 ? OldOak : 0xb78753);
                        // A slipped rope runs through the upper eyes. It
                        // stops at every side opening onto a working bay.
                        int span=Abs((u+43)%48-24);
                        int rope=b+2+span*span/144;
                        Dot(i,rope-1,Adze);
                        Dot(i,rope,u%4==1 ? 0xad7849 : Raffia);
                    }
                    if (!front) continue;
                    if (landing)
                    {
                        Fill(i,1,1,16,TarWood);
                        Fill(i,3,1,11,i%6==0 ? Adze : BarkLip);
                        Dot(i,4,Adze); Dot(i,11,OldOak);
                    }
                    else Fill(i,a-10,1,6,0x131925,92);
                    Fill(i,a-6,1,8,TarWood);
                    Fill(i,a-4,1,4,Adze);
                    if (u%39!=0)
                    {
                        Dot(i,a-3,(u/7)%3==0 ? Adze : BarkLip);
                        Dot(i,a-2,u%39==2 ? TarWood : OldOak);
                    }
                    Dot(i,a, u%19<2 ? Adze : BarkLip);
                    int flake=Fleck(u/47,y)%25;
                    int nick=u%47-flake;
                    Dot(i,a+1,nick>=0 && nick<9 && nick!=5 ? 0xf2d7ab :
                        (u/5)%4==3 ? 0xc1834d : 0xdaa663);
                    if (u%22==0) Dot(i,a+2,BarkLip);
                }
                if (rear && (landing || left || right || x%3==0))
                    BoundHead(left && !landing ? 9 : 4,top-2,Fleck(x,y),true);
                if (!HasTrestlePile(plan,x,y)) return;
                for(int i=0;i<11;i++)
                {
                    Fill(4+i,3+i,1,4,TarWood);
                    Dot(4+i,4+i,Adze); Dot(4+i,5+i,i<3 ? Adze : OldOak);
                }
                Fill(0,0,11,2,0x0a1016,171);
                Fill(1,1,7,17,TarWood);
                Fill(2,3,4,11,Adze);
                Fill(2,5,2,8,BarkLip);
                Fill(2,8,1,6,Flax);
                Fill(5,5,1,7,BarkLip);
                if (!landing)
                {
                    Fill(1,2,6,2,0x173333); Dot(3,4,0x40716a);
                    Fill(0,2,4,1,0x719588); Fill(5,1,7,1,0x335451);
                    Fill(7,3,3,1,0x629c8d);
                }
                BoundHead(4,Lift-5,Fleck(y,x),false);
            }

            void BoundHead(int x,int y,int age,bool far)
            {
                int rise=far ? 8 : 10+age%2;
                Fill(x-3,y,7,rise,TarWood);
                Fill(x-2,y+1,5,rise-2,BarkLip);
                Fill(x-2,y+2,1,rise-4,Flax);
                Fill(x+1,y+1,1,rise-3,Adze);
                Fill(x-2,y+rise-2,5,2,Sap);
                Fill(x-2,y+rise-2,3,1,0x9b6a4e);
                Dot(x+1,y+rise-1,BarkLip);
                for (int i=-3;i<=3;i++)
                {
                    int k=y+2+(i+3)/4;
                    Fill(x+i,k-1,1,3,TarWood);
                    Dot(x+i,k, i%2==0 ? Flax : Raffia);
                    if(!far) Dot(x+i,k+2,i<1 ? 0xc69055 : OldOak);
                }
                if (!far && age%3==0)
                {
                    Fill(x+3,y-3,2,6,Adze);
                    Fill(x+3,y-2,1,5,Flax); Dot(x+2,y-3,Raffia);
                }
            }

            internal void FenFlight(bool fromWest)
            {
                for(int i=0;i<16;i++)
                {
                    int x=fromWest ? i : 15-i;
                    int step=i/4, lip=step*5+1,run=i%4;
                    Fill(x,0,1,lip+4,0x131416,130);
                    Fill(x,2,1,lip+4,TarWood);
                    if(run!=0) Fill(x,4,1,lip-3,run==1 ? OldOak : BarkLip);
                    Fill(x,lip,1,24,TarWood);
                    int shade=run switch {0=>Adze,1=>0xb5784b,2=>0xd7a568,_=>0xebc788};
                    Fill(x,lip+2,1,20,shade);
                    if(run>0) Dot(x,lip+22,Flax);
                    if(run==2)
                    {
                        Dot(x,lip+4,Adze); Dot(x,lip+19,Adze);
                        Fill(x,lip+7+step,1,6,0xe3b577);
                    }
                    if(run==3)
                    {
                        Dot(x,lip+1,Sap);
                        Fill(x,lip+5+step,1,5,0xffe5b8);
                        Fill(x,lip+13-step,1,4,0xf8dfae);
                    }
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

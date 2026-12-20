using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // The receiving floor is braced across the slope. Stagger the
            // board ends in world pixels so the cuts don't outline each cell.
            internal void DrawSupplyDeck(UpperLevelLayout plan,int x,int y)
            {
                bool west=!plan.TrySupport(x-1,y,out _),east=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _),back=!plan.TrySupport(x,y-1,out _);
                bool step=plan.TryStair(x,y,out var foot);
                bool inn=y>12;
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i;
                    int side=Min(west?i:W,east?W-1-i:W);
                    int bevel=Max(0,3-side);
                    int toe=front && !step ? bevel : 0;
                    int lip=Lift+toe, far=Lift+24-(back ? bevel : 0);
                    for(int j=lip;j<far;j++)
                    {
                        int v=(Zone.Height-y)*24+j-Lift;
                        int seam=(u+(v/6)*11)%43;
                        int grain=Fleck(u/4,v);
                        int c=inn ? 0xa97146 : 0x935436;
                        if(grain%7==0)c=inn?0x97613b:0x844933;
                        if(grain%11==0)c=inn?0xbd814d:0xab6940;
                        if(v%6==0 || seam==0)c=inn?0x7a4b32:0x673b2d;
                        else if(v%6==5)c=inn?0xc08954:0xaf7045;
                        else if(seam==2 && v%6==2)c=0x48352b;
                        bool entry=step && (foot.y==y ? (foot.x<x?i:15-i)<3 : j<lip+4);
                        if(!entry && (side<2 || back && j>=far-2 || front && j<lip+2))
                            c=side==0 || back && j==far-1 ? 0x664231 : 0xd09559;
                        Dot(i,j,c);
                    }
                    if(!front) continue;
                    Fill(i,toe,1,4,0x181320,137);
                    for(int j=4;j<Lift;j++)
                    {
                        int joint=(u+(j<10?0:7))%13;
                        int c=joint==0 || j==9 ? 0x35272a : j<9 ? 0x513536 : 0x71463b;
                        if(j>12)c=j==13 ? 0x40282a : j==17 ? 0xbb7a48 : 0x865031;
                        if(i<3 || i>12)
                        {
                            c=i==2 || i==15 ? 0x432927 : 0x9b5a31;
                            if(j==7 || j==8 || j==15 || j==16)c=j%2==0 ? 0x827c67 : 0x3c3834;
                        }
                        Dot(i,j+toe,c);
                    }
                }
            }

            internal void ReceivingStock(int kind,bool full)
            {
                const int dark=0x2b1b1b, oak=0x874421, light=0xe9a956, iron=0x465457, edge=0xb7c6b2;
                Fill(1,2,14,2,0x170f10,128);
                if(kind==1)
                {
                    Fill(2,5,12,11,dark);
                    Fill(3,4,10,13,dark);
                    Fill(3,6,10,9,oak);
                    for(int x=4;x<12;x+=3) Fill(x,6,1,9,light);
                    foreach(int j in new[]{6,12})
                    {
                        Fill(2,j,12,2,iron);Fill(3,j+1,7,1,edge);
                    }
                    Fill(4,15,8,2,light);Fill(5,15,6,1,full?oak:dark);
                    if(!full) Fill(5,14,6,2,dark);
                    return;
                }
                foreach(int x in new[]{1,12})
                {
                    Fill(x,3,3,13,dark);Fill(x+1,4,1,11,light);
                    Fill(x,5,3,1,iron);
                }
                if(kind==2)Fill(4,5,8,10,0x422725);
                if(full)
                {
                    if(kind==0)
                    {
                        Fill(4,6,3,16,dark);Fill(5,7,1,14,0xd29351);
                        Fill(3,16,8,5,dark);Fill(4,17,6,3,iron);
                        Fill(6,17,4,2,0x91a9ac);Fill(9,16,2,5,edge);
                        Fill(11,6,3,13,dark);Fill(12,7,1,11,0xccc399);
                        Fill(10,14,5,1,light);Fill(12,15,1,4,oak);
                        Dot(12,19,light);
                    }
                    else
                    {
                        Fill(4,6,3,3,0x52a698);Fill(5,9,1,1,light);
                        Fill(8,6,3,2,0xbf4b37);Fill(9,8,1,1,light);
                        Fill(6,13,4,2,0x78ad54);Fill(7,15,2,1,light);
                    }
                }
                for(int j=4;j<13;j+=7)
                {
                    Fill(1,j,14,2,dark);Fill(2,j+1,12,1,oak);
                    Fill(3,j+1,5,1,light);Dot(12,j+1,edge);
                }
            }

            // Moss grows over the shoulders in clumps. A few long root
            // strands pick up the violet of the living columns below.
            internal void DrawSpringwell(UpperLevelLayout plan,int x,int y)
            {
                bool west=!plan.TrySupport(x-1,y,out _),east=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _),back=!plan.TrySupport(x,y-1,out _);
                bool stairs=plan.TryStair(x,y,out var foot);
                for(int i=0;i<W;i++)
                {
                    int u=W*x+i;
                    int side=Min(west?i:W,east?W-1-i:W);
                    int taper=side switch {0=>9,1=>7,2=>5,3=>4,4=>3,5=>2,6 or 7=>1,_=>0};
                    int curve=front && !stairs ? taper+(int)(1.6+1.5*Sin(u*.128)) : 0;
                    int lip=Lift+curve;
                    int far=Lift+24-(back ? taper+Fleck(u/7,y)%2 : 0);
                    for(int j=lip;j<far;j++)
                    {
                        int v=(Zone.Height-y)*24+j;
                        int n=Fleck(u,v);
                        int mat=Fleck((u+v/3)/6,v/5);
                        int color=(mat%5) switch {0=>0x435c25,1=>0x4c6226,2=>0x4e672b,_=>0x465f2a};
                        if(n%9==1) color=0x344f24;
                        if(n%13==0) color=0x687b30;
                        if(n%71==0) color=0xad994c;
                        if(side<2 || back && j>=far-2) color=n%3==0 ? 0x7f903a : 0x30431f;
                        if(front && j<lip+2) color=n%3==0 ? 0xafad4c : 0x788932;
                        if(stairs && (foot.y!=y ? j<lip+8 : (foot.x<x ? i : 15-i)<5))
                            color=n%4==0 ? 0xa38c46 : 0x877240;
                        Dot(i,j,color);
                    }
                    if(!front) continue;
                    Fill(i,curve,1,4,0x101414,140);
                    int moss=Fleck(u/2,y)%5;
                    for(int j=3;j<Lift;j++)
                    {
                        int k=(u+Fleck(u/9,y)%3+(j+u/9)/5)%9;
                        int color=j<6 ? 0x211d20 : j<11 ? 0x34262d : 0x51383a;
                        if(k==0) color=0x211b24;
                        if(k==1 && j>=6) color=j>10 ? 0x8a665c : 0x594247;
                        if(k==2 && j>=10) color=0x695058;
                        if((u+j*3)%23==0 && j>6) color=0x846477;
                        if(j>=Lift-3-moss) color=(u+j)%4==0 ? 0x53652a : 0x303e22;
                        if(j>=Lift-1-moss/2) color=0x677e34;
                        Dot(i,j+curve,color);
                    }
                    if(stairs || side<3) continue;
                    int drop=Fleck(u/3,y)%8;
                    if(u%11==3 || u%11==4)
                    {
                        for(int j=1;j<=5+drop;j++)
                        {
                            int c=j>4+drop ? 0x36532a : j<4 ? 0x849b41 : 0x5c772f;
                            Dot(i,lip-j,u%11==3 ? 0x273523 : c);
                        }
                    }
                    if(u%17==3 && i>0 && i<W-2)
                    {
                        Dot(i,lip+1,0xf7d888);
                        Dot(i,lip,0xd5805c);
                        Dot(i-1,lip,0xe9ad6e);
                    }
                }
            }
        }
    }
}

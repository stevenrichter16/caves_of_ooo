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
                        // Coal, abraded wood and inset iron carry the weight of
                        // a loaded cart without painting another stair or rail.
                        int seam=(u+(v/8)*17)%52;
                        int grain=Fleck(u/4,v);
                        int tread=Min(side,Min(front?j-lip:24,back?far-1-j:24));
                        int c=inn?0x935c3c:0x784631;
                        if(grain%9==0)c=inn?0x7b4934:0x6f3f32;
                        if(grain%11==0)c=inn?0xaa7046:0x905638;
                        if(v%8==0 || seam==0)c=inn?0x583932:0x51322b;
                        else if(v%8==7)c=inn?0xb88354:0x965938;
                        else if(seam==2 && v%8==2)c=0x382829;
                        int polish=Fleck(u/9,v/5);
                        if(tread<4+polish%5 && !step && grain%3!=1)
                        {
                            c=grain%11==0?0x34292a:grain%5==0?0x704333:0x543630;
                            if(polish%3==0 && (u+v)%7==0)c=0xb96b41;
                        }
                        if(tread>6 && polish%4==0 && (u+v/6)%33<9)
                        {
                            if(v%8==4 && grain%5<3)c=inn?0xbe8753:0xa86c43;
                            if(v%8==3 && grain%3<2)c=0x673d31;
                        }
                        int staple=u%37;
                        if(tread>=2 && tread<6 && staple<5 && !step)
                        {
                            c=tread==2 || staple==0?0x292527:0x4c4940;
                            if(staple==2 && tread==4)c=0xb68e59;
                        }
                        bool entry=step && (foot.y==y ? (foot.x<x?i:15-i)<3 : j<lip+4);
                        if(!entry && (side<2 || back && j>=far-2 || front && j<lip+2))
                            c=side==0 || back && j==far-1 ? 0x664231 : 0xd09559;
                        Dot(i,j,c);
                    }
                    if(!front) continue;
                    Fill(i,toe,1,4,0x181320,137);
                    for(int j=4;j<Lift;j++)
                    {
                        int joint=(u+(j<10?0:7))%21;
                        int c=joint==0 || j==9 ? 0x252121 : j<9 ? 0x3b2b28 : 0x55332c;
                        if(j>12)c=j==13 ? 0x292527 : j==17 ? 0x9a643e : 0x754329;
                        int rib=u%32;
                        int dist=Min(rib,32-rib);
                        int strut=Abs((dist-3)-(j-4));
                        if(strut<4 && j<14)c=strut==3?0x282327:strut==2?0x544d42:0x74503b;
                        if(dist<3 || side<2)
                        {
                            c=dist==2 || side==0 ? 0x201c23 : 0x64584c;
                            if(j is 6 or 7 or 13 or 14)c=j%2==0?0x93826a:0x292b2d;
                            if(dist==0 && j is 8 or 12)c=0xc59350;
                        }
                        // The office balance is a copper stamp on the fascia.
                        // The top and the stair keep their true usable outlines.
                        if(!inn && x>=35 && x<=37 && y==6 &&
                           plan.TrySupport(35,6,out _) && plan.TrySupport(37,6,out _))
                        {
                            int dx=Abs(u-36*W-8);
                            int chain=Abs(dx-10);
                            if(dx<=16 && j>=5 && j<=15)
                            {
                                if(j==5 || j==15 || dx==16)c=0x8b6341;
                                else c=0x28222a;
                                if(dx==0 && j>5 && j<14 || dx<=11 && j==8 ||
                                    chain<=4 && j==13 || dx<3 && j==14)c=0xc38c52;
                                if(j==7 && dx<=1 || j==14 && chain<3)c=0xeeb460;
                                if(j>8 && j<=12 && chain==(j-8)*3/4)c=0xa36640;
                            }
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
                        // Three sockets, long blades, contrasting wrapped grips.
                        // Keep their heads apart so a loaded rack reads in silhouette.
                        Fill(3,6,3,14,dark);Fill(4,8,1,10,0xc69f65);
                        Fill(2,16,4,4,dark);Fill(3,17,2,3,iron);Dot(4,20,edge);
                        Fill(7,7,3,16,dark);Fill(8,9,1,12,0xab8d6b);
                        Fill(6,18,5,3,dark);Fill(7,19,3,2,iron);
                        Fill(8,20,1,3,edge);Dot(8,23,0xeee4b6);
                        Fill(11,6,3,14,dark);Fill(12,7,1,12,edge);
                        Fill(10,14,5,2,dark);Fill(11,15,4,1,light);
                        Fill(12,16,1,3,0xac4f35);Dot(12,19,light);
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

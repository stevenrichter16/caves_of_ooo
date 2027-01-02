using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // Black peat under the drying surface. The pale gold is kept
            // for wet sedge tips, worn wood and fresh-cut shavings.
            int YardLoam(int i)
            {
                if(dusk)return i switch
                {
                    0=>0x0c111b,1=>0x101821,2=>0x17202a,3=>0x1d2630,4=>0x222e35,
                    5=>0x29343a,6=>0x364047,7=>0x474d50,8=>0x50606a,_=>0x889296
                };
                return i switch
                {
                    0=>0x160f17,1=>0x25191b,2=>0x40291f,3=>0x513725,4=>0x60432b,
                    5=>0x704f33,6=>0x896442,7=>0xa77d4b,8=>0xc39d67,_=>0xe8c987
                };
            }

            int Wattle(int i)
            {
                if(dusk)return i switch
                { 0=>0x121925,1=>0x17272b,2=>0x223533,3=>0x33483c,4=>0x50604a,5=>0x727e62,_=>0x9eaa83 };
                return i switch
                { 0=>0x221c15,1=>0x333214,2=>0x494815,3=>0x6a691a,4=>0x9c982d,5=>0xc3b944,_=>0xecd977 };
            }

            void DrawShipyard()
            {
                // A connected drawing per patch. The chamber floors, walk
                // directions, wet faces and all props are independent pieces.
                Start(Shipyard.Earth,16346,Shipyard.Span,Shipyard.Rise);
                LowEarth(Shipyard.Span*W,Shipyard.Rise*H,0);
                for(int i=0;i<3;i++)
                {
                    Start(Shipyard.Work+Shipyard.Bend*i,22144+161*i,11,11);
                    LowEarth(11*W,11*H,i+1);
                    HaulTurn(i);
                }
                Start(Shipyard.Ring,19802,9,7);
                WellCourt(0);
                Start(Shipyard.Ring+Shipyard.Court,19802,9,1);
                WellCourt(3*H);
                for(int n=0;n<32;n++)
                {
                    Start(Shipyard.Haul+n,12982+n);
                    LowEarth(W,H,-1);
                    Causeway(n&15);
                    Start(Shipyard.Plank+n,12347+n);
                    HewnWalk(n&15,n>>4);
                    Start(Shipyard.Bank+n,10177+n);
                    RedPeat(n&15,n>>4);
                }
                for(int n=0;n<64;n++)
                {
                    Start(Shipyard.Cut+n,11079+n);
                    BrownWater(n&15,n>>4);
                }
                for(int n=0;n<32;n++)
                {
                    Start(Shipyard.Rush+n,8056+n/4);
                    CutRushes(n/4,n%4);
                }
                for(int j=0;j<16;j++)
                {
                    Start(Shipyard.EndPlank+j,32486+j);
                    HewnWalk(5,j);
                }
                for(int i=0;i<2;i++)
                {
                    Start(i==0?Shipyard.Combed:Shipyard.Broken,16947+i,16);
                    SawnBank(i);
                }
                YardHouses();
                YardGoods();
            }

            void LowEarth(int wide,int high,int site)
            {
                int lo=YardLoam(3), mid=YardLoam(4),hi=YardLoam(5),light=YardLoam(6);
                for(int y=0;y<high;y++)
                {
                    int off=(y*3/7+23)%197;
                    for(int x=0;x<wide;x++)
                    {
                        int d=Math.Min(Math.Min(x,wide-1-x),Math.Min(y,high-1-y));
                        int wet=Math.Min(17,d);
                        int a=(x+off)%113-56,b=(x+2*y+25)%177-88;
                        int q=Math.Abs(a)/6+Math.Abs(b)/10-9;
                        if(site>0)q+=Math.Min(3,Math.Abs(x-wide/2)/15)-2;
                        int v=q*wet/13+N(7)-3;
                        int c=v>0?Stipple(mid,hi,Math.Min(24,v*3)):Stipple(mid,lo,Math.Min(24,-v*3));
                        Dot(x,y,c);
                        if(v>2 && N(103)<3)Span(x-1,y,2,light);
                    }
                }
                for(int i=0;i<wide*high/102;i++)
                {
                    int x=N(wide),y=N(high);
                    int z=1+N(4);
                    Span(x,y,z,N(2)==0?hi:lo);
                    if(z==2 && N(3)==0)Dot(x,y-1,N(4)==0?YardLoam(7):light);
                    if(z==3 && N(3)==1)Span(x+1,y+2,2,lo);
                }
                if(site<0)return;
                // Worn peat blocks and grass grow in irregular groups. The
                // dark drag marks have no outline that could suggest a pit.
                for(int i=0;i<wide*high/9800;i++)
                {
                    int x=24+N(wide-52),y=13+N(high-32);
                    if(site>0 && Math.Abs(x-wide/2)<36)continue;
                    int h=1+N(4);
                    for(int j=0;j<h;j++)
                    {
                        int u=x+N(8)-6-j*3,v=y+j*4,len=9+N(18);
                        Span(u,v,len,YardLoam(2));
                        Span(u+1,v+1,len-3,YardLoam(3));
                        Span(u+7,v-1,len-6,YardLoam(5));
                        Dot(u+4,v+1,YardLoam(2));
                    }
                }
                for(int i=0;i<wide*high/1160;i++)
                {
                    int x=12+N(wide-26),y=11+N(high-20);
                    if(site>0 && Math.Abs(x-wide/2)<29 && y>30)continue;
                    int clump=2+N(5);
                    for(int j=0;j<clump;j++)
                    {
                        int u=x+N(22)-11,v=y+N(9)-4;
                        SumpTuft(u,v,2+N(4),N(6)==1);
                    }
                }
            }

            void SumpTuft(int x,int y,int len,bool bloom)
            {
                Span(x-3,y,6,YardLoam(3));Span(x-2,y+1,6,YardLoam(5));
                bladeRoot=y;
                for(int i=-2;i<3;i++)
                {
                    int h=1+N(len);
                    int u=x+i+(i<0?-1:i>1?1:0);
                    Stroke(x+i,y,u,y-h,Wattle(1+N(2)));
                    Dot(u,y-h,Wattle(3+N(2)));
                    if(bloom && h>=len-1)
                    {
                        Dot(u,y-h-1,Wattle(5));
                        Dot(u,y-h-2,Wattle(6));
                    }
                }
                bladeRoot=-1;
            }

            // The outer slipways have different traces. The west follows
            // the sweep of an unloaded hull while the east has been paid
            // in parallel strokes. Leave the black roll stand in quiet earth.
            void HaulTurn(int side)
            {
                if(side==1)
                {
                    for(int j=0;j<43;j++)
                    {
                        int y=26+N(188),x=84+N(27);
                        Span(x,y,2+N(6),YardLoam(N(3)==0?3:5));
                    }
                    for(int i=0;i<7;i++)
                    {
                        int x=i<4?57+3*i:112+i,y=34+i*31;
                        SumpTuft(x,y,4,i%3==1);
                    }
                    return;
                }
                for(int n=0;n<3;n++)
                for(int t=0;t<123;t++)
                {
                    if(t>75 && N(59)<t-74 || t<24 && N(22)>t)continue;
                    int x=37+n*6+(96-t)*(96-t)/147,y=t+3;
                    if(side==2){x=146-n*5-t/6;y+=49;}
                    Span(x,y,2,YardLoam(3));
                    if(t%7<3 && N(4)>0)Dot(x,y,YardLoam(2));
                    if(t%11<8)Dot(x+2,y,YardLoam(6));
                }
                int keel=side==0?72:104;
                for(int i=0;i<140;i++)
                {
                    int x=keel+N(50)-25,y=145+N(51)-20;
                    if((x-keel)*(x-keel)+(y-152)*(y-152)>560 && N(4)!=0)continue;
                    if(side==2 && i<45)
                    {
                        Span(x,y,2+N(6),YardLoam(2));
                        Span(x-1,y+1,4,YardLoam(3));
                        continue;
                    }
                    if(i%4==0)Span(x,y,2,YardLoam(7));
                    else Dot(x,y,N(7)>1?YardLoam(6):YardLoam(8));
                }
                for(int n=0;n<11;n++)
                {
                    int x=side==0?120+N(18):27+N(17),y=46+n*19;
                    SumpTuft(x,y,3+N(6),n%4==1);
                }
            }

            void WellCourt(int cut)
            {
                // The hauling course runs through the ring. Its middle row
                // can also be submitted on its own as a remembered road.
                int wide=9*W;
                for(int y=cut;y<cut+down*H;y++)
                for(int x=0;x<wide;x++)
                {
                    int u=x-72,v=y-84;
                    int r=(int)Math.Sqrt(u*u+v*v*2);
                    int t=4+(r<45?1:0);
                    if(r>42 && r<54 && N(7)<2)t=3;
                    if(N(60)==0)t+=N(2)+1;
                    int color=Stipple(YardLoam(t),YardLoam(t-1),N(10));
                    if(r<34)
                    {
                        int split=Math.Min(Math.Abs(Math.Abs(u)-Math.Abs(v)),Math.Min(Math.Abs(u),Math.Abs(v)));
                        int sun=v<-4?1:0;
                        int k=r<14?2:r<24?4:5;
                        if(r==26 || r==15 || r==18)k=7;
                        if(r==19 || r==25 || r==33 || split==0 && r>27)k=3;
                        if(r>26 && r<32 && u>0 && v>0)k--;
                        color=Stipple(YardLoam(k+sun),YardLoam(4),N(8));
                    }
                    if(r>34 && r<38 && N(4)!=0)color=YardLoam(r==37?6:3);
                    if(Math.Abs(v)>23 && Math.Abs(u)<6 && v<0)
                    {
                        int j=(y+(u<0?0:5))%13;
                        color=Stipple(YardLoam(j==0?3:u is -5 or 0?7:u==4?4:6),YardLoam(4),N(17));
                    }
                    if(r>10 && r<28)
                    {
                        int seg=(int)(Math.Atan2(v*1.41,u)*124)+(r<18?0:15)+400;
                        int join=seg%49;
                        int k=r==11 || r==18 || r==27 || join<4?1
                            :r==12 || r==19 || join<8?5:r>24?2:3;
                        if(v<-3 && k==3)k++;
                        color=Stipple(DockStone(k),YardLoam(4),N(10));
                    }
                    if(cut!=0 && Math.Abs(u)>34 && Math.Abs(v)<6)
                    {
                        int j=(x+(v<0?0:6))%13;
                        color=Stipple(YardLoam(j==0?3:v is -5 or 0?7:v==4?4:6),YardLoam(4),N(13));
                    }
                    Dot(x,y-cut,color);
                }
                for(int j=0;j<76;j++)
                {
                    int u=N(125)-62,v=N(138)-69;
                    if(u*u+v*v*2<1250 || Math.Abs(v)<10 || Math.Abs(u)<13)continue;
                    SumpTuft(u+72,v+84-cut,2+N(6),j%5==0);
                }
            }

            void Causeway(int joins)
            {
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    bool along=(joins&10)!=0 && x>=((joins&8)!=0?0:5) && x<=((joins&2)!=0?15:10);
                    bool up=(joins&5)!=0 && y>=((joins&1)!=0?0:10) && y<=((joins&4)!=0?23:16);
                    if(along && y is >=7 and <=16)
                    {
                        int k=y==7 || y==12?7:y==11 || y==16?3:6;
                        if(x==(y<12?4:11))k=4;
                        if(N(19)==1)k--;
                        Dot(x,y,Stipple(YardLoam(k),YardLoam(4),N(12)));
                    }
                    else if(up && x is >=3 and <=12)
                    {
                        int k=x is 3 or 12?4:y%8==0?3:y%8==1?7:6;
                        if(N(21)==0)k=4;
                        Dot(x,y,Stipple(YardLoam(k),YardLoam(4),N(15)));
                    }
                }
            }
        }
    }
}

using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int QuillholdVials=254;
        internal const int QMoss=0, QRoom=32, QChalk=48, QBlocks=64, QBound=128,
            QStack=192, QLunch=200, QLoan=204, QDesk=210, QDoor=214, QLamp=226,
            QMark=230, QWell=232, QBox=234, QSurvey=TDraw,
            QFrond=336, QDot=413, QStep=453, QLeaf=469, QSpill=485, QScroll=501, QNib=504;

        internal static int QuillholdSoil(int x,int y)
        {
            // One cut of blue grass under the lane, then a few escaped
            // seeds to the south. The native flagstones always win.
            if(x is >=31 and <=37 && y<=10) return QFrond+x-31+7*y;
            if(x is >=44 and <=48 && y is >=16 and <=23) return QDot+x-44+5*(y-16);
            return QMoss+TownGrain(x,y);
        }

        internal sealed partial class TownPage
        {
            private QuillholdCompositionPlan archive;
            private int archiveSeed;

            internal void SetArchive(int seed)
            {
                if(archive!=null && archiveSeed==seed)return;
                archive=QuillholdCompositionPlan.Create(QuillholdCompositionPlan.ZoneID,seed);
                archiveSeed=seed;
            }

            internal int ArchiveFloor(SeenTerrain terrain,int x,int y,int joins)
            {
                int n=TownGrain(x,y);
                switch(terrain)
                {
                    case SeenTerrain.Yard:return QuillholdSoil(x,y);
                    case SeenTerrain.QuayRoad:
                        return (y==12?QStep:QChalk)+joins;
                    case SeenTerrain.ArchiveWall:
                        int family=joins is not (5 or 10)?3:joins==5?2:(n&1);
                        if(archive!=null)
                        {
                            var room=archive.Rooms[0];
                            if(joins==8 && x==room.DoorX-2 && y==room.DoorY)return QNib;
                            if(joins!=10)return QBlocks+family*16+joins;
                            int u=x-room.X-4;
                            if(y==(room.Facing=='S'?room.Y:room.Y+room.Height-1) && u is >=-1 and <=1)return QScroll+u+1;
                        }
                        return QBlocks+family*16+joins;
                    case SeenTerrain.ArchiveFloor:
                        if(archive==null)return QRoom+(n&15);
                        // Floor cloth is fixed even if the furniture moves.
                        // Reflection and the east-facing stacks have their
                        // own local origins. Don't infer contents from them.
                        for(int i=0;i<archive.Rooms.Count;i++)
                        {
                            var room=archive.Rooms[i];
                            int u=x-room.X,v=y-room.Y;
                            if(u<1 || u>=room.Width-1 || v<1 || v>=room.Height-1)continue;
                            if(i==0)
                            {
                                // Mirror the start of the mat with the hall,
                                // never the row order of the 16x24 slices.
                                v-=room.Facing=='S'?1:room.Height-5;
                                bool east=u>room.Width/2;
                                u-=east?room.Width-7:3;
                                if(u is >=0 and <4 && v is >=0 and <4)return QBound+(east?16:0)+u+4*v;
                            }
                            if(i==1)
                            {
                                int band=u-room.Width/2;
                                int along=v-room.Height/2;
                                if(Math.Abs(band)<=4 && Math.Abs(along)<=2)
                                    return QSurvey+band+4+9*(along+2);
                                if(room.Facing=='E' && band is >=-2 and <=1)
                                {
                                    if(v<=2)return QLeaf+band+2+4*(v-1);
                                    if(v>=room.Height-3)return QLeaf+8+band+2+4*(v-room.Height+3);
                                }
                            }
                            if(i==2)
                            {
                                v-=room.Facing=='N'?2:room.Height-6;
                                if(u is >=4 and <=7 && v is >=0 and <4)return QBound+32+u-4+4*v;
                            }
                            if(i==3)return QSpill+(n&15);
                            break;
                        }
                        return QRoom+(n&15);
                    default:return -1;
                }
            }
        }

        private sealed partial class Painter
        {
            // Three materials with their own value ladders. Repeated marks
            // stay below the cream of a page and the hood's saturated gold.
            int Gall(int k) => dusk?k switch
            {
                0=>0x0b1019,1=>0x111724,2=>0x172027,3=>0x1e2b36,
                4=>0x2a3c48,5=>0x385561,6=>0x4b706f,7=>0x749079,_=>0xb4c598
            }:k switch
            {
                0=>0x121719,1=>0x1c261c,2=>0x293621,3=>0x354324,
                4=>0x43532c,5=>0x587038,6=>0x818f44,7=>0xc8ab57,_=>0xf2cb74
            };
            int Docket(int k) => dusk?k switch
            {
                0=>0x0f1020,1=>0x15192a,2=>0x2a2235,3=>0x403043,
                4=>0x563d4d,5=>0x755351,6=>0x93655b,7=>0xb18d68,8=>0xf7c979,_=>0xffe5a9
            }:k switch
            {
                0=>0x181418,1=>0x251923,2=>0x402225,3=>0x5d3327,
                4=>0x844a2d,5=>0xa66637,6=>0xc28545,7=>0xe0aa57,8=>0xf2cf7d,_=>0xffebad
            };
            int LeafBlue(int k) => dusk?k switch
            {
                0=>0x090c18,1=>0x111326,2=>0x131f31,3=>0x1b2a43,4=>0x2b445d,
                5=>0x496989,6=>0x78a2a8,7=>0x9ac5b4,8=>0xc8dae0,_=>0xece7c8
            }:k switch
            {
                0=>0x11151c,1=>0x141f28,2=>0x1b3035,3=>0x23444c,4=>0x3c5d66,
                5=>0x58777a,6=>0x71928b,7=>0x9fb691,8=>0xdfd8b4,_=>0xffefd2
            };
            int MarbleInk(int k) => dusk?k switch
            {
                0=>0x0b1021,1=>0x14182a,2=>0x1e263c,3=>0x2c3549,
                4=>0x3d4558,5=>0x596479,6=>0x728597,7=>0x8eabad,8=>0xb4cecc,_=>0xffedd7
            }:k switch
            {
                0=>0x16181f,1=>0x23282a,2=>0x373b36,3=>0x4a4d41,
                4=>0x5c6052,5=>0x73796a,6=>0x8d9181,7=>0xb0b29a,8=>0xd1ccb5,_=>0xfbeed6
            };

            // A surveyor's field of reference. Inlaid lines pass beneath
            // the stacks and break at the aisle. Neither end bars passage.
            void ArchiveChart()
            {
                Start(QSurvey,19251,9,5);
                MarbleBed(false,144,120);
                int pale=dusk?0x696579:0x938260;
                int mid=dusk?0x454a61:0x716a4d;
                int patina=dusk?0x233748:0x2d4442;
                for(int y=0;y<120;y++)
                for(int x=0;x<144;x++)
                {
                    int u=x-72,v=y-60;
                    int vertical=Math.Abs(v);
                    int vx=Math.Abs(u);
                    int d=(int)Math.Sqrt(4*u*u+6*v*v);
                    if(d>141 || d<28)continue;
                    int part=N(19);
                    if(part==0 || part<6 && vertical<6)continue;
                    bool ring=d is 128 or 129 or 131 or 132 or 135 or 136;
                    if(ring)Dot(x,y,d==132||d==131?mid:patina);
                    if(vx<55 && d<116 && (vertical==vx/2 || vertical==vx*2 || vertical==vx))
                        Dot(x,y,part<8?MarbleInk(4):mid);
                    if(d is 94 or 95)Dot(x,y,mid);
                    if(d is 112 or 113 or 114)Dot(x,y,patina);
                    if(d is 117 or 118 && part>5)Dot(x,y,pale);
                    if(vertical<=1 && vx>=27 && vx<=56 && (vx%6)<3)Dot(x,y,patina);
                    if(vertical==2 && vx>=27 && vx<=56 && (vx%6)<3)Dot(x,y,mid);
                }
                for(int i=0;i<36;i++)
                {
                    double a=i*Math.PI/18;
                    int x=72+(int)Math.Round(Math.Cos(a)*64),y=60+(int)Math.Round(Math.Sin(a)*52);
                    int weight=i%3==0?6:3;
                    if(i%9!=0)
                    {
                        Stroke(x,y,x-(int)(Math.Cos(a)*weight),y-(int)(Math.Sin(a)*weight),mid);
                        Dot(x,y,pale);
                    }
                }
                for(int side=-1;side<=1;side+=2)
                {
                    int x=72+side*60;
                    for(int u=-7;u<=7;u++)
                    {
                        int half=7-Math.Abs(u);
                        Rect(x+u,60-half,1,1+2*half,patina);
                        if(half>=2)Rect(x+u,62-half,1,2*half-3,mid);
                        if(half>=5)Rect(x+u,65-half,1,2*half-9,pale);
                    }
                    Dot(x,60,MarbleInk(2));
                }

                // Short brass registration marks at the two distant ends
                // of the long archive. A traveller can cross both freely.
                for(int i=0;i<2;i++)
                {
                    Start(QLeaf+8*i,19305+i,4,2);
                    MarbleBed(false,64,48);
                    int v=i==0?9:38,dir=i==0?1:-1;
                    for(int n=4;n<60;n++)
                    {
                        int t=Math.Abs(n-32);
                        Dot(n,v,patina);
                        if(n%3!=0)Dot(n,v+dir*2,mid);
                        if(t<17)Dot(n,v+dir*(19-t),mid);
                        if(t<9)Dot(n,v+dir*(21-t),patina);
                        if(t%6==0)Rect(n,v-2,1,4,pale);
                        if(t<5)Rect(n,v+dir*7-t,1,t*2+1,mid);
                    }
                }
            }

            void DrawQuillhold()
            {
                GlassRack(QuillholdVials,31842,Glaze(0,5));
                for(int i=0;i<32;i++)
                {
                    Start(QMoss+i,18000+i);
                    InkGrass(16,24,i<9);
                    if(i>15)continue;
                    Start(QRoom+i,18100+i);MarbleBed(false);
                    Start(QSpill+i,18123+i);MarbleBed(true);
                    Start(QChalk+i,18210+i);LeadWalk(i,false);
                    Start(QStep+i,18241+i);LeadWalk(i,true);
                }
                ArchiveChart();
                PlumeBed();
                CopyFloor();
                ArchiveFaces();
                ArchiveProps();
            }

            void InkGrass(int w,int h,bool tips)
            {
                Rect(0,0,w,h,Gall(2));
                for(int i=0;i<w*h/18;i++)
                {
                    int x=N(w+8)-6,y=N(h),l=N(6)+2;
                    int c=i%3==0?1:3;
                    Span(x,y,l,Gall(c));Span(x+2,y-1,l/2,Gall(c));
                    if(i%5==0)Dot(x+1,y-1,Gall(4));
                }
                if(!tips)return;
                for(int i=0;i<Math.Max(1,w*h/640);i++)
                {
                    int x=4+N(w-8),y=8+N(h-10);
                    int n=N(6);
                    Span(x-4,y,8,Gall(1));
                    bladeRoot=y;
                    for(int j=-2;j<=2;j++)
                    {
                        int t=y-1-N(4);
                        Stroke(x+j/2,y,x+2*j,t,Gall(4),2);
                        Stroke(x+j/2,y,x+2*j,t,Gall(j==0?6:5));
                        if(n==2 || i%13==4)Dot(x+2*j,t-1,Gall(7));
                    }
                    bladeRoot=-1;
                }
            }

            void LeadWalk(int joins,bool centre)
            {
                int Soil(int k)=>dusk?k switch
                {
                    0=>0x192335,1=>0x262d3d,2=>0x313b4c,3=>0x39465b,
                    4=>0x455267,_=>0x584f58
                }:k switch
                {
                    0=>0x463928,1=>0x5a472e,2=>0x6e5837,3=>0x796440,
                    4=>0x8e774f,_=>0xb29567
                };
                Rect(0,0,16,24,Soil(centre?3:2));
                for(int y=0;y<24;y++)
                for(int x=0;x<16;x++)
                {
                    int edge=12;
                    if((joins&1)==0)edge=y;
                    if((joins&2)==0)edge=Math.Min(edge,15-x);
                    if((joins&4)==0)edge=Math.Min(edge,23-y);
                    if((joins&8)==0)edge=Math.Min(edge,x);
                    if(edge<2 && N(4)>0)Dot(x,y,Gall(2+N(2)));
                    else if(edge<4 && N(3)!=1)Dot(x,y,Soil(edge-1));
                    else if(N(11)==0)Span(x,y,1+N(3),Soil(centre?2+N(3):1+N(3)));
                }
                if(centre)
                {
                    // A pair of ruled, broken lines even when the paving
                    // changes width. Both are flush with the dusty road.
                    for(int x=0;x<16;x++)
                    {
                        if(N(6)!=0)Dot(x,4,Soil(2));
                        if(N(8)!=0)Dot(x,18,Soil(4));
                        if(N(8)!=0)Dot(x,19,Soil(2));
                    }
                }
            }
        }
    }
}

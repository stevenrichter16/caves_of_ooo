using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int QMoss=0, QRoom=32, QChalk=48, QBlocks=64, QBound=128,
            QStack=192, QLunch=200, QLoan=204, QDesk=210, QDoor=214, QLamp=226,
            QMark=230, QWell=232, QBox=234,
            QFrond=336, QDot=413, QStep=453, QLeaf=469, QSpill=485, QScroll=501;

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
                        if(archive!=null && joins==10)
                        {
                            var room=archive.Rooms[0];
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
                                if(archive.FormationName=="PairedReadingCourts")v=room.Height-1-v;
                                bool east=u>room.Width/2;
                                u-=east?room.Width-7:3;
                                if(u>=0 && u<4 && v<=4)return QBound+(east?16:0)+u+4*(v-1);
                            }
                            if(i==1)
                            {
                                int band=u-room.Width/2;
                                int along=v-room.Height/2;
                                if(Math.Abs(band)<=2 && Math.Abs(along)<=2)
                                    return QLeaf+(Math.Abs(band)==2?8:0)+(along+2);
                            }
                            if(i==2)
                            {
                                if(archive.FormationName=="PairedReadingCourts")v=room.Height-1-v;
                                if(u is >=4 and <=7 && v is >=2 and <=5)return QBound+32+u-4+4*(v-2);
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

            void DrawQuillhold()
            {
                for(int i=0;i<32;i++)
                {
                    Start(QMoss+i,18000+i);
                    InkGrass(16,24,i<9);
                    if(i>15)continue;
                    Start(QRoom+i,18100+i);MarbleBed(false);
                    Start(QSpill+i,18123+i);MarbleBed(true);
                    Start(QChalk+i,18210+i);LeadWalk(i,false);
                    Start(QStep+i,18241+i);LeadWalk(i,true);
                    Start(QLeaf+i,18291+i);
                    MarbleBed(false);
                    if(i>=8)
                    {
                        Rect(6,0,5,24,LeafBlue(1));
                        Rect(7,0,2,24,Docket(5));Rect(8,0,1,24,MarbleInk(6));
                        if((i&7)==2)
                        {
                            Rect(5,8,7,8,LeafBlue(2));
                            for(int n=0;n<7;n++)
                            {
                                int t=Math.Abs(n-3);
                                Span(5+t,9+n,7-2*t,Docket(n<3?7:5));
                            }
                            Rect(7,11,3,3,LeafBlue(1));
                        }
                    }
                    else
                    {
                        for(int j=0;j<10;j++)
                        {
                            int x=N(15),y=N(23);
                            Span(x,y,2+N(3),MarbleInk(j%2==0?4:5));
                        }
                    }
                }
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

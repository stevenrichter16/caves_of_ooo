using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // Dry yard, floor and façade. The four room footprints can move
        // within the zone. Their decoration follows the generation seed.
        internal const int MDust=0, MFlag=32, MQuarters=48, MFault=64,
            MStone=80, MRun=96, MLine=112, MTurn=128, MWorks=144, MFrieze=148, MCut=160,
            MTray=224, MBody=226, MCoffer=228, MRegister=229, MBoard=230, MSlab=231,
            MCage=232, MGate=233, MRack=239, MCabinet=240, MTable=244, MCrate=245,
            MBones=246, MBrash=247, MWell=248, MFlame=250, MShrine=254, MDown=255,
            // Beds through hearths are shared. Use Sill's unused pump
            // slices here for the rabbit pen and its opening gate.
            MPen=TDraw, MFieldGate=TBeam,
            MEye=336, MBreak=426, MBloom=451, MCertified=481, MInk=482, MShelf=483,
            MApron=484, MInlay=505;

        internal static int MarrowYard(int x,int y)=>MDust+TownGrain(x,y);

        internal sealed partial class TownPage
        {
            private int intakeSeed;
            private MarrowstyeCompositionPlan intake;

            internal void SetIntake(int seed)
            {
                if(intake!=null && seed==intakeSeed)return;
                intake=MarrowstyeCompositionPlan.Create(MarrowstyeCompositionPlan.ZoneID,seed);
                intakeSeed=seed;
            }

            internal int IntakeMaterial(SeenTerrain kind,int x,int y,int joins)
            {
                int n=TownGrain(x,y);
                if(kind is SeenTerrain.StoneFloor or SeenTerrain.QuayRoad &&
                    x>=37 && x<=43 && y>=11 && y<=13)return MApron+x-37+7*(y-11);
                switch(kind)
                {
                    case SeenTerrain.Yard:return MDust+n;
                    case SeenTerrain.QuayRoad:return Ruts(x,y,15^joins);
                    case SeenTerrain.StoneFloor:return IntakeFlags(x,y,n);
                    case SeenTerrain.Sandstone:
                        // An iron strap at a free jamb and at intervals in
                        // long stretches. Never assign an arch across a gap.
                        if(joins==10 && intake!=null && y==intake.Rooms[0].DoorY)
                        {
                            int side=x-intake.Rooms[0].DoorX;
                            if(side is >=-8 and <=-3)return MFrieze+side+8;
                            if(side is >=3 and <=8)return MFrieze+side+3;
                        }
                        int style=joins switch
                        {
                            5=>y%5==1?3:1+(n&1),
                            10=>x%6==0?3:n%3,
                            _=>3
                        };
                        return MCut+16*style+joins;
                    default:return -1;
                }
            }

            int Ruts(int x,int y,int n)
            {
                if(intake!=null)
                {
                    int a=intake.Rooms[0].DoorX;
                    int u=x-a,v=y-11;
                    if(u>=0 && u<2 && v>=0 && v<2)return MTurn+u+2*v;
                    if(x==a && y==10)return MLine+(n&15);
                    if(y==12 || y==14 && x<intake.Rooms[3].X+17)return MRun+(n&15);
                    if(x==40 && y>12 || x==44 && y<11)return MLine+(n&15);
                    if(y==10 && x>a-2 && x<a+2)return MWorks+(x-a+1);
                }
                return MStone+(n&15);
            }

            int IntakeFlags(int x,int y,int n)
            {
                if(intake==null)return MFlag+(n&15);
                var hall=intake.Rooms[0];
                int v=y-hall.Y-1;
                if(v>=0 && v<5)
                    for(int bay=0;bay<2;bay++)
                    {
                        int u=x-hall.X-3-10*bay;
                        if(u>=0 && u<9)return MEye+45*bay+v*9+u;
                    }
                if(y==hall.DoorY-1 && Math.Abs(x-hall.DoorX)>1 && x>hall.X && x<hall.X+hall.Width-1)
                    return MInlay+n%3;
                if(x>=hall.X && x<hall.X+hall.Width && v>=5 && v<=7)
                {
                    int entry=hall.DoorX,west=hall.X+7,east=hall.X+17;
                    if(y==8)
                    {
                        if(x==west)return MTurn+4;
                        if(x==east)return entry==east?MTurn+15:MTurn+5;
                        if(x==entry && x!=east)return MTurn+6;
                        if(x>west && x<east)return MTurn+7+(n&3);
                    }
                    if(y==7 && (x==west||x==east) || y==9 && x==entry)
                        return MTurn+11+(n&3);
                }
                var wing=intake.Rooms[3];
                int dx=x-wing.X,dy=y-wing.Y;
                if(dx>0 && dx<wing.Width-1 && dy>0 && dy<wing.Height-1)
                {
                    if(y==wing.Y+wing.Height-2 && dx<=8)return MInlay+3+(n&3);
                    if(dx<=5 && dy<=5)return MBreak+dx-1+5*(dy-1);
                    if(dx>=20 && dy<=5)return MBloom+dx-20+6*(dy-1);
                    return MFault+(n&15);
                }
                if(x>49)return MQuarters+(n&15);
                return MFlag+(n&15);
            }
        }

        private sealed partial class Painter
        {
            int Chert(int k)=>dusk ? k switch
            {
                0=>0x0e1020,1=>0x171728,2=>0x241f30,3=>0x382e3a,4=>0x4b3941,
                5=>0x62474a,6=>0x876256,7=>0xa17859,8=>0xffcd83,_=>0xffedbf
            }: k switch
            {
                0=>0x17151e,1=>0x2b1e24,2=>0x43282a,3=>0x5c372c,4=>0x754d3b,
                5=>0x95633f,6=>0xb28351,7=>0xd6995b,8=>0xf1be77,_=>0xffdfa0
            };
            int CopperOxide(int k)=>dusk ? k switch
            {
                0=>0x0c1120,1=>0x111c29,2=>0x152d35,3=>0x1b3944,4=>0x225459,
                5=>0x337275,6=>0x56a09b,7=>0x9ac7bb,_=>0xcae7d0
            }: k switch
            {
                0=>0x10161d,1=>0x162728,2=>0x173838,3=>0x1f5050,4=>0x306864,
                5=>0x518577,6=>0x80ab91,7=>0xb2cbaa,_=>0xffeca9
            };
            int Brack(int k)=>dusk ? k switch
            {
                0=>0x0e131f,1=>0x182031,2=>0x20293c,3=>0x293548,4=>0x364258,
                5=>0x4d6076,6=>0x748c9c,7=>0x9fb8c1,8=>0xbad2d7,_=>0xe7ebdd
            }:k switch
            {
                0=>0x181919,1=>0x232a2d,2=>0x343c3d,3=>0x444c48,4=>0x51564e,
                5=>0x656b60,6=>0x8d8879,7=>0xb8aa92,8=>0xdecaa8,_=>0xffebc7
            };

            void DrawMarrowstye()
            {
                for(int i=0;i<32;i++)
                {
                    Start(MDust+i,15100+i);
                    IntakeSilt(i,false);
                    if(i>=16)continue;
                    Start(MStone+i,15210+i);IntakeSilt(i,true);SiltFray(i);
                    Start(MRun+i,15310+i);IntakeSilt(i,true);SiltFray(i);Sleigh(false,true);
                    Start(MLine+i,15410+i);IntakeSilt(i,true);SiltFray(i);Sleigh(true,true);
                    Start(MFlag+i,15510+i);IntakeFlagsBed(0);
                    Start(MQuarters+i,15610+i);IntakeFlagsBed(1);
                    Start(MFault+i,15710+i);IntakeFlagsBed(2);
                }
                Start(MTurn,15810,2,2);
                IntakeSilt(4,true,32,48);
                // One loaded sled turns east from the real intake. A pair
                // of separate thin cuts meets the long street below.
                for(int i=0;i<2;i++)
                {
                    int radius=15+i*6;
                    for(int t=0;t<=125;t++)
                    {
                        double a=t*Math.PI/250;
                        int x=26-(int)Math.Round(radius*Math.Cos(a)),y=18+(int)Math.Round(radius*Math.Sin(a));
                        Rut(x,y,true);
                    }
                    for(int y=0;y<19;y++)Rut(26-radius,y,true);
                    for(int x=26;x<32;x++)Rut(x,18+radius,true);
                }
                for(int j=0;j<12;j++)
                {
                    Start(MTurn+4+j,15910+j);
                    IntakeFlagsBed(0);
                    if(j==11){Sleigh(true,false);for(int a=0;a<=8;a++){Rut(a,9,false);Rut(a,15,false);}}
                    else if(j>=3)Sleigh(j>=7,false);
                    else
                    {
                        for(int n=-1;n<=1;n+=2)
                        {
                            int dx=n*3;
                            bool right=j==0,down=j==2;
                            int middle=right || down?12-dx:12+dx;
                            for(int x=right?8+dx:0;x<(right?16:9+dx);x++)Rut(x,middle,false);
                            for(int y=down?middle:0;y<(down?24:middle+1);y++)Rut(8+dx,y,false);
                        }
                    }
                }
                for(int i=0;i<3;i++)
                {
                    Start(MWorks+i,15941+i);
                    IntakeSilt(i,true);
                    for(int k=5;k<=19;k+=11)
                    {
                        Span(0,k,16,Chert(2));Span(0,k+1,16,Chert(5));
                    }
                }
                for(int i=0;i<16;i++)
                {
                    Start(MPen+i,17562+i);PenEdge(i);
                    if(i<4){Start(MFieldGate+i,17581+i);SheepGate(i);}
                }
                IntakeWellCourt();SaltFrieze(0);SaltFrieze(1);SaltFooting();
                CarvedLid(0);CarvedLid(1);
                MortarBreak(0);MortarBreak(1);
                DrawSaltHall();
                DrawIntakeProps();
            }
            void IntakeSilt(int h,bool road,int w=16,int high=24)
            {
                int c=road?4:2;
                int Soil(int k)=>dusk ? k switch
                {
                    0=>0x101521,1=>0x141a2b,2=>0x181e2e,3=>0x1c2232,
                    4=>0x282a37,5=>0x313240,6=>0x433a40,_=>0x5a4f55
                } : k switch
                {
                    0=>0x241f24,1=>0x31282a,2=>0x362d2d,3=>0x413331,
                    4=>0x644a37,5=>0x73563e,6=>0x886742,_=>0xad8453
                };
                Rect(0,0,w,high,Soil(c));
                for(int n=0;n<10*w*high/384;n++)
                {
                    int x=N(w+5)-4,y=N(high),l=2+N(6);
                    int d=Soil(c+(n%4==2?-1:1));
                    Span(x,y,l,d);Span(x+1,y-1,l/2,d);
                    if(n%4==2)Dot(x+1,y-1,Soil(c+2));
                }
                if(h<6)for(int i=0;i<1+h%4;i++)
                {
                    int x=1+N(13),y=6+N(17);
                    Span(x-1,y,3,Soil(c-1));Span(x,y-1,2,Soil(c+1));
                    Dot(x,y-1,(i==2 || i==4)&&h<3?Brack(7):Soil(c+3));
                }
            }

            void SiltFray(int edges)
            {
                // The verge sheds into the packed surface only. A hand-
                // width of dirt softens the step without moving the route.
                for(int d=0;d<4;d++)
                {
                    if((edges&(1<<d))==0)continue;
                    int wide=(d&1)==0?16:24;
                    int lip=2;
                    for(int u=0;u<wide;u++)
                    {
                        if(N(3)==0)lip=Math.Max(1,Math.Min(4,lip-1+N(3)));
                        for(int j=0;j<lip+2;j++)
                        {
                            int x=d switch{1=>15-j,3=>j,_=>u};
                            int y=d switch{0=>j,2=>23-j,_=>u};
                            if(j==lip+1 && N(3)!=0)continue;
                            int c=j<lip?dusk?0x181e2e:0x362d2d:
                                j==lip?dusk?0x1d2232:0x483634:dusk?0x252736:0x553b2d;
                            Dot(x,y,c);
                        }
                    }
                }
            }

            void Rut(int x,int y,bool road)
            {
                Dot(x,y+1,road?Chert(3):Brack(2));
                Dot(x,y,road?Chert(N(8)<2?5:6):Brack(N(6)<2?4:5));
                if(N(8)==0)Dot(x+1,y,road?Chert(7):Brack(6));
            }

            void Sleigh(bool vertical,bool road)
            {
                for(int side=-1;side<=1;side+=2)
                for(int j=0;j<(vertical?24:16);j++)
                {
                    int x=vertical?8+side*3:j,y=vertical?j:12+side*3;
                    if(N(13)==0)continue;
                    if(vertical)Dot(x+1,y,road?Chert(4):Brack(2));
                    Rut(x,y,road);
                }
            }

            void IntakeFlagsBed(int room,int width=16,int high=24)
            {
                int Tile(int i)=>room==1?i switch
                {
                    0=>Brack(1),1=>Chert(2),2=>dusk?0x252132:0x493933,
                    3=>dusk?0x2a2637:0x57443b,4=>dusk?0x342d3c:0x604b3f,
                    _=>dusk?0x47353f:0x765740
                }:Brack(i);
                Rect(0,0,width,high,Tile(2));
                for(int y=0;y<high;y+=12)
                for(int x=(y%24==0?0:-8);x<width;x+=16)
                {
                    int body=Tile(room==2 && N(3)==1?2:3);
                    Rect(x+1,y+1,15,11,body);
                    if(room==2 && N(2)==0)continue;
                    int rise=1+N(3);
                    Span(x+rise,y+1,8+N(7),Tile(4));
                    Rect(x+1,y+2,1,4+N(4),Tile(4));
                    Span(x+2,y+2,4,Tile(4));
                    for(int n=0;n<6;n++)
                    {
                        int u=x+N(14),v=y+N(10)+1;
                        Span(u,v,1+N(4),Tile(n%2==0?4:3));
                        if(n==1)Dot(u,v,Tile(4));
                    }
                    if(N(6)==1)Span(x+12,y+1,3,Tile(5));
                }
            }
        }
    }
}

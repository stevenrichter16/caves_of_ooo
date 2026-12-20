using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using static CavesOfOoo.Core.BuildingBlocks;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        const int Conditions=3, RoomFrames=4*Conditions+Conditions+6;
        Tile[] floors,cover,fractures;
        Tile debris;

        void MakeBuildingTiles(Color32[] pixels)
        {
            floors=new Tile[4*Conditions];
            cover=new Tile[Conditions];
            fractures=new Tile[5];
            Painter Next()=>new Painter(pixels,tiles.Count,frameHeight);
            for(int i=0;i<floors.Length;i++)
            {
                Next().RoomFloor(i/Conditions,i%Conditions);
                floors[i]=Frame();
            }
            for(int i=0;i<cover.Length;i++)
            {
                Next().CoverShade(i);
                cover[i]=Frame();
            }
            for(int i=0;i<fractures.Length;i++)
            {
                Next().WallCrack(i+1);
                fractures[i]=Frame();
            }
            Next().BrokenStone();
            debris=Frame();
        }

        // Back and side joins use the same NESW mask as town streets, at
        // this height only. A shadow or a join must never outline a hidden room.
        internal static int RoomMask(Cell c)
        {
            var z=c.ParentZone;
            bool Wall(int x,int y) => z.GetCell(x,y) is {IsVisible:true,Explored:true} &&
                z.GetCell(x,y,WalkLevel.Upper) is {IsVisible:true,Explored:true} neighbor &&
                neighbor.Objects.Exists(o=>o.BlueprintName=="StoneWall" &&
                    o.GetPart<RenderPart>() is {Visible:true} && o.GetPart<DestructiblePart>() is not {Gone:true});
            return (Wall(c.X,c.Y-1)?1:0) | (Wall(c.X+1,c.Y)?2:0) |
                   (Wall(c.X,c.Y+1)?4:0) | (Wall(c.X-1,c.Y)?8:0);
        }

        internal readonly struct Layers
        {
            internal readonly Tile Floor,Overhead,Damage;
            internal readonly bool Wall;
            internal Layers(Tile floor,Tile roof,Tile damage,bool wall)
            { Floor=floor;Overhead=roof;Damage=damage;Wall=wall; }
        }

        internal Layers BuildingAt(Cell c)
        {
            if(c is not {IsVisible:true,Explored:true} || floors==null ||
                c.ParentZone.GetCell(c.X,c.Y) is not {IsVisible:true,Explored:true})return default;
            Tile floor=null,roof=null,damage=null;
            bool wall=false;
            foreach(var e in c.Objects)
            {
                if(e.GetPart<RenderPart>() is not {Visible:true})continue;
                var hp=e.GetPart<DestructiblePart>();
                int wear=hp==null ? 0 : hp.Gone ? -1 : BuildingBlocks.Wear(hp.HP,hp.MaxHP);
                if(wear<0)continue;
                if(e.BlueprintName=="StoneWall")
                {
                    wall=true;
                    int band=PeatWorksRelief.WindbreakDamage(e);
                    if(band>0)damage=fractures[band-1];
                }
                else if(e.BlueprintName=="Rubble")damage=debris;
                else if(Flooring(e) is Deck material && material!=Deck.None)
                {
                    int index=material switch { Deck.Flags=>1,Deck.Brick=>2,Deck.Rush=>3,_=>0 };
                    floor=floors[index*Conditions+wear];
                }
                else if(Roofing(e)!=Roof.None)roof=cover[wear];
            }
            // Old summit saves with one shade provider still shelter the
            // original nine cells. Never synthesize new walls or inventory.
            if(condition>0 && UnderAwning(c.X,c.Y))
            {
                floor=floors[0];
                roof=cover[Math.Min(condition-1,Conditions-1)];
            }
            return new Layers(floor,roof,damage,wall);
        }

        readonly partial struct Painter
        {
            void BlockPixel(int u,int v,int rgb,byte alpha=255)=>Dot(u,23-v,rgb,alpha);
            // Reuse the town's cool stone and warm flagstones. The masonry
            // courses wrap in world coordinates across all the support cells.
            internal void ProduceCourt(UpperLevelLayout plan,int x,int y)
            {
                bool rear=!plan.TrySupport(x,y-1,out _),front=!plan.TrySupport(x,y+1,out _);
                bool left=!plan.TrySupport(x-1,y,out _),right=!plan.TrySupport(x+1,y,out _);
                bool step=plan.TryStair(x,y,out var foot);
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i;
                    int side=Math.Min(left?i:W,right?W-1-i:W);
                    int cut=step ? 0 : side switch { 0=>5,1=>3,2=>2,3 or 4=>1,_=>0 };
                    int bottom=front?cut:0, lip=Lift+bottom, far=Lift+24-(rear?cut:0);
                    if(front)
                    {
                        Fill(i,bottom,1,4,0x15191a,126);
                        for(int j=4;j<Lift;j++)
                        {
                            int row=(j-4)/5, seam=(u+row*9)%17;
                            int band=(j-4)%5;
                            int c=band==0 || seam==0 ? 0x343633 : band==4 ? 0x93916a
                                : Fleck((u+row*9)/17,row)%3==0 ? 0x716f52 : 0x66694e;
                            if(j<8 && Fleck(u/4,y)%4==0)c=j<6?0x35422b:0x586233;
                            if(j>=14)c=j==14 ? 0x454135 : j==17 ? 0xd3b57a : 0x877450;
                            Dot(i,j+bottom,c);
                        }
                    }
                    for(int j=lip;j<far;j++)
                    {
                        int v=(Zone.Height-y)*24+j-Lift;
                        int row=v/8, offset=row%2==0?0:6;
                        int joint=(u+offset)%13;
                        int c=(Fleck((u+offset)/13,row)%4) switch {
                            0=>0x97895e,1=>0xa39367,2=>0x9c9169,_=>0x978661 };
                        if(joint==0 || v%8==0)c=0x766d4b;
                        else if(v%8==7 || joint==1)c=0xb1a275;
                        else if(Fleck(u,v)%37==0)c=0x837a55;
                        int rim=Math.Min(side,Math.Min(rear?far-1-j:24,front?j-lip:24));
                        bool opening=step && (foot.y==y ? side<3 : j-lip<4);
                        if(!opening && rim<3)
                            c=rim==0 ? 0x716447 : rim==1 ? 0xc7ac76 : 0x938457;
                        if(y==11 && x>=12 && x<=16 && j>far-4)c=0x736345;
                        Dot(i,j,c);
                    }
                }
            }


            internal void RoomFloor(int material,int wear)
            {
                for(int y=0;y<24;y++)
                for(int x=0;x<16;x++)
                {
                    int c;
                    if(material==3)
                    {
                        bool edge=x<2 || x>=14 || y<2 || y>=22;
                        c=edge ? ((x+y)%3==0 ? 0xc39051 : 0x793e2a) :
                            ((x/2+y)%2==0 ? 0xbc8d51 : 0xcfaa6a);
                        if((y==5 || y==18) && x>=2 && x<14)c=0x526250;
                    }
                    else
                    {
                        int h=material==1?8:6;
                        int u=(x+8*(y/h%2))%(material==2?8:16),v=y%h;
                        if(material==2)u=(x+4*(y/h%2))%8;
                        bool joint=v==0 || u==0;
                        bool light=v==1 || u==1;
                        bool spot=Fleck(x,y)%21==0;
                        c=material switch
                        {
                            1=>joint?0x777057:light?0xc7bb94:spot?0x91866d:0xb1a582,
                            2=>joint?0x714333:light?0xca8852:spot?0xa46542:0xb27247,
                            _=>joint?0x653d2d:light?0xbc8753:spot?0x865535:0x9f6a3e
                        };
                        if(material==0 && u==2 && v==3)c=0x563924;
                    }
                    if(wear>0 && y>=6 && y<=13 && Math.Abs(x-5-y%3)<wear)c=0x382621;
                    if(wear==2 && y>=13 && y<18 && x>6+y%3)c=0x573225;
                    BlockPixel(x,y,c);
                }
            }

            // A cutaway roof casts a small shadow within its own cell. Holes
            // admit light on that cell without hiding actors or work surfaces.
            internal void CoverShade(int wear)
            {
                for(int y=0;y<24;y++)
                for(int x=0;x<16;x++)
                {
                    if(wear>0 && (x+2*y+9)%23<wear*2 && (wear==2 || y<9))
                        BlockPixel(x,y,0xffdf96,94);
                    else BlockPixel(x,y,0x291d20,(byte)(wear==2?14:38));
                }
            }

            internal void WallCrack(int band)
            {
                for(int j=0;j<band*4;j++)
                {
                    int x=7+(j/3%2==0?1:-1)+j%3;
                    BlockPixel(x,2+j,0x292424);
                    BlockPixel(x+1,2+j,0xae9e79);
                    if(band>=3 && j>=5 && j<=10)BlockPixel(14-j,2+j,0x282125);
                    if(band>=4 && j>10)BlockPixel(8+j%5,2+j,0x342728);
                }
            }

            internal void BrokenStone()
            {
                for(int i=0;i<7;i++)
                {
                    int x=1+(i*7)%12,y=4+(i*11)%16;
                    for(int u=0;u<3;u++)
                    {
                        BlockPixel(x+u,y,0xb0a387);
                        BlockPixel(x+u,y+1,0x726b5c);
                        BlockPixel(x+u,y+2,0x453830);
                    }
                }
            }
        }
    }
}

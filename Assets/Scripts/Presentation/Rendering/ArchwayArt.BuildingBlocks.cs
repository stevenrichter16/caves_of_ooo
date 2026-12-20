using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using static CavesOfOoo.Core.BuildingBlocks;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // Material sprites live on the existing zone sheet. No sprite depends
        // on an address, a building's dimensions, or its neighboring owners.
        const int Conditions=3, BoardCount=2*Conditions, PostCount=4,
            PanelCount=6*Conditions, SignCount=2, SummitFrames=BoardCount+PostCount+PanelCount+2*SignCount;
        Tile[] boards,posts,panels,signs,stock,porchWall;
        // The produce kit trades the two summit signs and stock displays
        // for a single emblem, three wall conditions and fallen masonry.
        const int PorchFrames=BoardCount+PostCount+PanelCount+1+Conditions+1;

        internal Tile PorchWall(Entity owner)
        {
            if(porchWall==null || owner==null)return null;
            if(owner.BlueprintName=="Rubble")return porchWall[Conditions];
            if(owner.BlueprintName!="StoneWall")return null;
            int wear=Wear(owner);
            return wear<0 ? null : porchWall[wear];
        }
        bool timberStyle;

        void MakeBuildingTiles(Color32[] pixels,bool forest,bool produce)
        {
            timberStyle=forest;
            boards=new Tile[BoardCount];
            posts=new Tile[PostCount];
            panels=new Tile[PanelCount];
            signs=new Tile[produce ? (int)Sign.Produce : SignCount];
            stock=new Tile[SignCount];
            Painter Next()=>new Painter(pixels,tiles.Count,frameHeight);
            for(int i=0;i<BoardCount;i++)
            {
                Next().Planks((Deck)(1+i/Conditions),i%Conditions);
                boards[i]=Frame();
            }
            for(int i=0;i<PostCount;i++)
            {
                Next().Upright((BuildingBlocks.Frame)(i+1));
                posts[i]=Frame();
            }
            for(int i=0;i<PanelCount;i++)
            {
                Next().RoofPanel((Roof)(1+i/Conditions),forest,i%Conditions,produce);
                panels[i]=Frame();
            }
            // This porch has a painted bulb sign. No painted inventory.
            if (produce)
            {
                Next().Emblem(Sign.Produce);
                signs[(int)Sign.Produce-1]=Frame();
                porchWall=new Tile[Conditions+1];
                for(int i=0;i<porchWall.Length;i++)
                {
                    Next().PorchMasonry(i);
                    porchWall[i]=Frame();
                }
                return;
            }
            for(int i=0;i<SignCount;i++)
            {
                Next().Emblem((Sign)(i+1));
                signs[i]=Frame();
                Next().Merchandise((Sign)(i+1));
                stock[i]=Frame();
            }
        }

        static int Wear(Entity e)
        {
            var part=e.GetPart<DestructiblePart>();
            if(part==null)return 0;
            return part.Gone ? -1 : BuildingBlocks.Wear(part.HP,part.MaxHP);
        }

        static Tile Piece(Tile[] set,int role,int wear=0,int stride=1)
        {
            if(set==null || role<=0 || role>set.Length/stride || wear<0)return null;
            return set[(role-1)*stride+wear];
        }

        internal readonly struct Layers
        {
            internal readonly Tile Floor,Post,Overhead,Detail;
            internal Layers(Tile floor,Tile post,Tile roof,Tile detail)
            { Floor=floor;Post=post;Overhead=roof;Detail=detail; }
        }

        // Resolve only disclosed objects. Occupants and dropped items sit
        // above the building layers and do not replace any of these owners.
        internal Layers BuildingAt(Cell c,bool backVisible)
        {
            if(c is not {IsVisible:true,Explored:true} || boards==null ||
                c.ParentZone.GetCell(c.X,c.Y) is not {IsVisible:true,Explored:true})return default;
            Tile floor=null,post=null,roof=null,detail=null;
            foreach(var e in c.Objects)
            {
                if(e.GetPart<RenderPart>() is not {Visible:true})continue;
                var deck=Flooring(e);
                var panel=Roofing(e);
                if(deck==Deck.None && panel==Roof.None)continue;
                int damage=Wear(e);
                if(damage<0)continue;
                if(deck!=Deck.None)
                {
                    floor=Piece(boards,(int)deck,damage,Conditions);
                    post=Piece(posts,e.GetIntProperty(Framing));
                    detail=Piece(stock,e.GetIntProperty(Trade)) ?? detail;
                }
                else
                {
                    if(!backVisible && panel is Roof.Gable or Roof.LeftPitch or Roof.RightPitch or Roof.Run)
                        panel=Roof.OpenBay;
                    roof=Piece(panels,(int)panel,damage,Conditions);
                    if(panel==Roof.Gable)detail=Piece(signs,e.GetIntProperty(Trade));
                }
            }

            // Original Skycup saves have a single fixed shade provider.
            // Keep that saved gameplay intact. Project the same reusable
            // components without creating, replacing or moving any entity.
            if(condition>0 && UnderAwning(c.X,c.Y))
            {
                bool left=c.X<peg.X,right=c.X>peg.X,front=c.Y>peg.Y,back=c.Y<peg.Y;
                var panel=Panel(left,right,!left&&!right,back,front);
                if(!backVisible && back)panel=Roof.OpenBay;
                int trade=(int)(timberStyle?Sign.Timber:Sign.Aid);
                floor=Piece(boards,(int)(front?Deck.Sill:Deck.Boards),0,Conditions);
                post=Piece(posts,(int)Post(left,right,front));
                roof=Piece(panels,(int)panel,condition-1,Conditions);
                detail=panel==Roof.Gable?Piece(signs,trade):right&&front?Piece(stock,trade):null;
            }
            return new Layers(floor,post,roof,detail);
        }

        readonly partial struct Painter
        {
            // A local 16-pixel tile. Positive v follows the screen downward.
            // Tall roof pitches extend one cell above their own base.
            void BlockPixel(int u,int v,int rgb,byte alpha=255)=>Dot(u,23-v,rgb,alpha);
            const int BeamInk=0x311b23, BeamShade=0x562929, OakFace=0x985133,
                BeamLight=0xe0964d, Pin=0xffcd76;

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

            internal void PorchMasonry(int damage)
            {
                if(damage==Conditions)
                {
                    for(int i=1;i<=14;i++)
                    {
                        int h=2+(i*3+i/4)%4;
                        Fill(i,1,1,h,0x454035);
                        Dot(i,h+1,0x93876a);
                        if(i%4!=0)Dot(i,h+2,0xbaac80);
                    }
                    return;
                }
                for(int u=0;u<W;u++)
                for(int v=0;v<24;v++)
                {
                    int k=v%6;
                    int seam=(u+v/6*8)%16;
                    int c=k==0 || seam==0 ? 0x434335 : k==1 ? 0xaaa17c :
                        k==5 ? 0x605c48 : 0x78755b;
                    if(v<4)c=v==0?0x484537:v==1?0xe1c483:v==2?0xaa905f:0x494635;
                    if(damage>0 && v<damage*8 && u==5+v/4+v%3)c=0x392b29;
                    if(damage>1 && v<4 && u>=5+v && u<12-v)continue;
                    BlockPixel(u,v,c);
                }
            }

            internal void Planks(Deck piece,int damage)
            {
                for(int v=0;v<24;v++)
                for(int u=0;u<W;u++)
                {
                    int k=v%6;
                    int c=k==0?BeamShade:k==1?0xeaa465:k==5?0x995335:0xb96e45;
                    if((u+7*(v/6))%16==0 && k>0)c=0x69312d;
                    if((u+7*(v/6))%16==2 && k==3)c=0x5a332e;
                    if(piece==Deck.Sill && v>=16)
                        c=v==16?Pin:v==17?BeamLight:v<20?OakFace:v==20?BeamInk:0x462329;
                    if(damage>0 && v>=6 && v<=12 && Math.Abs(u-5-v%3)<damage)c=BeamInk;
                    if(damage==2 && v>=13 && v<18 && u>6+v%3)c=BeamShade;
                    BlockPixel(u,v,c,piece==Deck.Sill && v>20?(byte)100:(byte)255);
                }
            }

            internal void Upright(BuildingBlocks.Frame kind)
            {
                bool right=kind is BuildingBlocks.Frame.RightBase or BuildingBlocks.Frame.RightPost;
                bool foot=kind is BuildingBlocks.Frame.RightBase or BuildingBlocks.Frame.LeftBase;
                for(int i=0;i<W;i++)
                for(int v=0;v<24;v++)
                {
                    int u=right?15-i:i;
                    int c=0;
                    if(i>=2 && i<=8 && (!foot || v<=12))
                    {
                        c=i==2 || i==8?BeamInk:i==3?BeamLight:i>=6?BeamShade:OakFace;
                        if(v==1 || v==20)c=BeamInk;
                        if(v==2 || v==19)c=Pin;
                    }
                    if(foot && i>=1 && i<=9 && v>=9 && v<=20)
                        c=v==9 || v==20 || i==1 || i==9?BeamInk:v==10?Pin:v==14?BeamShade:i<5?0xab724a:0x744036;
                    if(!foot && i>8 && v+i<=19)
                        c=v+i==19?BeamInk:v+i==18?BeamLight:OakFace;
                    if(!foot && !right && i>=9 && i<=15 && v>=2 && v<=14)
                    {
                        if(i==12)c=BeamLight;
                        if(v>=5)c=i==9 || i==15 || v==5 || v==14?BeamInk:
                            v==6 || v==13?OakFace:i==10 || i==14?0xf38b26:0xffed90;
                    }
                    if(c!=0)BlockPixel(u,v,c);
                }
            }

            internal void RoofPanel(Roof kind,bool wood,int damage,bool produce)
            {
                // The open front is shown in cutaway. Each bay has a local
                // beam and casts shade on the actual floor beneath that bay.
                if(kind is Roof.OpenBay or Roof.Eave)
                {
                    for(int u=0;u<W;u++)
                    for(int v=0;v<24;v++)
                    {
                        bool open=kind==Roof.Eave;
                        int depth=open?20:24;
                        if(v>=depth)continue;
                        if(damage>0 && Math.Abs(u-7)+v/3<damage*3)continue;
                        if(!open && v<3)BlockPixel(u,v,v==1?OakFace:BeamInk);
                        else BlockPixel(u,v,0x200f21,(byte)((open?82:182)-v*3));
                    }
                    return;
                }
                for(int u=0;u<W;u++)
                {
                    bool cap=kind==Roof.Gable, run=kind==Roof.Run;
                    bool left=kind==Roof.LeftPitch || cap && u<8;
                    int inset=left?u:15-u;
                    int peak=cap?4+(7-inset)*2/3:run?9:19-inset*2/3;
                    int eave=cap?23-inset:run?24:39-inset;
                    for(int v=0;v<48;v++)
                    {
                        if(v<peak)continue;
                        int h=v-peak,k=eave-v;
                        int seam=(u+3*(h/5))%7;
                        int baseColor=wood?(left?0xbe592e:0x973f2a):(left?0x217973:0x175257);
                        int light=wood?(left?0xf89642:0xd97136):(left?0x70baa0:0x429284);
                        int edge=wood?0x62272b:0x16353c;
                        int c=seam==0 || h%5==4?edge:h%5==0?light:baseColor;
                        if(produce)
                        {
                            // Folded awning cloth with bound seams and a gold
                            // stripe following each panel down to its hem.
                            int fold=u%8;
                            c=fold==0?0x193638:fold==1?0x48847b:fold<5?0x2a645c:0x23524f;
                            if(k>=3 && k<=5)c=k==4?0xf2c263:0xa16d34;
                            if(k==2)c=0x132e35;
                        }
                        if(h==0 || !cap && !run && inset==0)c=BeamInk;
                        else if(h<=2)c=h==1?Pin:BeamLight;
                        else if(h==3)c=BeamShade;
                        if(k<=1)c=k==1 || k==-5?BeamInk:k==0?Pin:k==-1?BeamLight:k< -2?BeamShade:OakFace;
                        if(k< -5)c=v%4==0?BeamShade:u%6==0?0x915034:0xaa633b;
                        if(v>=41)c=v==41 || v>=46?BeamInk:v==42?BeamLight:v>=45?BeamShade:OakFace;
                        if(damage>0 && h>=4 && Math.Abs(u-7)+Math.Abs(h-9)<damage*3)c=BeamInk;
                        if(damage>=2 && v>=40 && u>6 && u<12)c=BeamShade;
                        Dot(u,47-v,c);
                    }
                }
            }

            internal void Emblem(Sign sign)
            {
                for(int i=0;i<W;i++)
                for(int j=0;j<17;j++)
                {
                    int u=i-7,v=j-8,a=Math.Min(i,15-i),b=Math.Abs(v);
                    if(b-a>5)continue;
                    int edge=Math.Min(Math.Min(a,8-b),5+a-b);
                    int c=edge==0?BeamInk:edge==1?Pin:sign==Sign.Aid?0x942e30:0x5a3225;
                    if(sign==Sign.Produce && edge>1)
                    {
                        c=0x143c3b;
                        if(v<=-2 && (u==0 || u==1 || Math.Abs(u+v+2)<=1 && v>=-5 ||
                            Math.Abs(u-v-1)<=1 && v>=-5))c=u<0?0x89b641:0xc7dc61;
                        int stem=Math.Abs(u),half=v switch { -2=>1,-1=>3,0 or 1 or 2=>4,3=>3,4=>2,5=>0,_=>-1 };
                        if(stem<=half)c=v==5?0xf6d07e:stem==half?0xab4827:
                            u<0 && v<2?0xffd884:v>2?0xd85d2f:0xf9993e;
                    }
                    if(sign==Sign.Aid && (Math.Abs(u)<=2 && b<=5 || Math.Abs(u)<=5 && b<=2))
                        c=v==5 || v==2 && Math.Abs(u)>2?0xe6ae73:0xfff5dc;
                    if(sign==Sign.Timber)
                        for(int n=0;n<3;n++)
                        {
                            int x=u-(n==0?0:n==1?-3:3),y=v-(n==0?-3:2),r=x*x+y*y;
                            if(r<=9)c=r>6?BeamInk:r<2?OakFace:Pin;
                        }
                    BlockPixel(i,j+2,c);
                }
            }

            internal void Merchandise(Sign sign)
            {
                for(int i=0;i<W;i++)
                for(int j=0;j<18;j++)
                {
                    int c=0;
                    if(sign==Sign.Timber)
                    {
                        for(int n=0;n<3;n++)
                        {
                            int x=i-(n==0?7:n==1?4:11),y=j-(n==0?5:12),r=x*x+y*y;
                            if(r<=16)c=r>11?BeamInk:r<2?OakFace:r>=8?0xbb6d37:Pin;
                        }
                    }
                    else if(i>=1 && i<=11 && j<=15)
                    {
                        if(j>=4)c=i==1 || i==11 || j==4 || j==15?BeamInk:
                            j==5 || j==8?0xef8850:i==5 || i==6?0xffde98:0xa22e2c;
                        else if(i==3 || i==9 || j==0 && i>=3 && i<=9)c=BeamInk;
                    }
                    if(c!=0)BlockPixel(i,j,c);
                }
            }
        }
    }
}

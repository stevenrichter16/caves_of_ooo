using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        Entity awning;
        Cell peg;
        Tile[] clothTiles;
        Tile ribs;
        int condition;
        int DuneFrames=>peg==null ? 1 : 28;
        internal bool IsAwning(Entity e)=>e==awning;

        void LocateAwning(Zone zone)
        {
            foreach(var e in zone.GetReadOnlyEntitiesWithPart<ShadePart>())
                if(zone.LevelOf(e)==WalkLevel.Upper && e.GetIntProperty(zone.HasSkycup ? Zone.SummitCloth : zone.HasWaystation ? Zone.StationCloth : Zone.RidgeCloth)==1)
                {
                    awning=e;peg=zone.GetEntityCell(e);
                    break;
                }
        }

        // Each cloth state shares the zone sheet. Only its nine tiles need
        // reconsideration when the owner is damaged, concealed or destroyed.
        internal bool RefreshAwning(Zone zone)
        {
            if(peg==null) return false;
            int old=condition;
            condition=0;
            if(peg.IsVisible && peg.Explored && zone.GetCell(peg.X,peg.Y) is { IsVisible:true,Explored:true } &&
               zone.GetEntityCell(awning)==peg && awning.GetPart<RenderPart>()?.Visible==true &&
               awning.GetPart<DestructiblePart>() is { Gone:false,HP:>0 } cloth)
                condition=cloth.HP*2<=cloth.MaxHP ? 3 : cloth.HP<cloth.MaxHP ? 2 : 1;
            return old!=condition;
        }

        internal bool UnderAwning(int x,int y)
            => peg!=null && Math.Abs(peg.X-x)<=1 && Math.Abs(peg.Y-y)<=1;

        internal Tile AwningTile(int x,int y)
            => condition>0 && UnderAwning(x,y)
               ? clothTiles[9*(condition-1)+3*(peg.Y-y+1)+(x-peg.X+1)] : null;

        void MakeDuneTiles(Color32[] data,UpperLevelLayout layout)
        {
            new Painter(data,tiles.Count,frameHeight).Ribs();
            ribs=Frame();
            MakeCanopy(data,layout,null);
        }

        void MakeCanopy(Color32[] data,UpperLevelLayout layout,Zone station)
        {
            if(peg==null) return;
            clothTiles=new Tile[27];
            bool forest=station?.HasSkycup==true && FormationSelector.ForStump(StumpBand.Summit,station.ZoneID)==Formation.RimForest;
            for(int k=0;k<clothTiles.Length;k++)
            {
                int dx=k%3,dy=k/3%3;
                var brush=new Painter(data,tiles.Count,frameHeight);
                int x=peg.X+dx-1,y=peg.Y+1-dy;
                if(station?.HasSkycup==true)
                {
                    brush.DrawSkycup(layout,x,y,forest);
                    brush.SummitRoof(dx,dy,k/9,forest);
                }
                else if(station!=null)
                {
                    brush.DrawWaystation(layout,x,y,station.IsWaterCourt);
                    brush.CaravanSail(dx,dy,k/9,station.IsWaterCourt);
                }
                else
                {
                    brush.DrawDune(layout,x,y);
                    brush.Waxcloth(dx,dy,k/9);
                }
                clothTiles[k]=Frame();
            }
        }

        readonly partial struct Painter
        {
            // Follow the original straight ledges. Drift by at most one
            // pixel over multiple cells and soften the two exposed tips.
            internal void DrawDune(UpperLevelLayout plan,int x,int y)
            {
                bool west=!plan.TrySupport(x-1,y,out _),east=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _),rear=!plan.TrySupport(x,y-1,out _);
                bool steps=plan.TryStair(x,y,out var foot),side=steps && foot.y==y;
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i;
                    int edge=Math.Min(west ? i : W,east ? 15-i : W);
                    int tip=edge switch {0=>5,1=>3,2=>2,3 or 4=>1,_=>0};
                    int drift=(u/64+y)&1;
                    int bend=front && !steps ? tip+drift : 0;
                    int wind=(int)(Math.Sin(u*.075)*1.6+Math.Sin(u*.025)*2);
                    int ripple=(int)(Math.Sin(u*.05+y*.43)*2.2);
                    int back=42-(rear && !side ? tip+drift : 0);
                    for(int j=Lift+bend;j<back;j++)
                    {
                        int v=(Zone.Height-y)*24+j,n=Fleck(u,v);
                        int wave=(v+wind+(j-Lift)/8*ripple/2)%13;
                        int c=(Fleck(u/26,v/13)%3) switch {0=>0xf4b766,1=>0xf7bc6c,_=>0xf6ba67};
                        if(wave==0 && n%10<9) c=0xe9a154;
                        if(wave==1 && n%10<9) c=0xffce77;
                        if(wave==2 && n%5<3) c=0xfac673;
                        if(n%49==0) c=0xffdb87;
                        if(n%83==0) c=0xe7a157;
                        if(rear && j>=back-4) c=(back-j) switch {1=>0xbd693e,2=>0xd9904c,3=>0xeaa25b,_=>0xf0b364};
                        if(edge<3 && !side) c=edge==0 ? 0xbd6c3e : edge==1 ? 0xe99852 : 0xf1aa5b;
                        if(front && !steps && j-Lift-bend<3) c=j==Lift+bend ? 0xe89446 : j==Lift+bend+1 ? 0xffe795 : 0xffd67a;
                        Dot(i,j,c);
                    }
                    if(!front) continue;
                    if(steps && !side) { DuneTreads(i,0);continue; }
                    // A darker contact band under wind-eroded sandstone.
                    for(int j=0;j<Lift;j++)
                    {
                        int n=Fleck(u,j+y*24);
                        int line=(u+j/8+Fleck(u/31,y)%3)%13;
                        int c=j switch
                        {
                            0=>0x75402c,1=>0x894027,2=>0x994423,<6=>0xb1532b,<11=>0xc46830,<15=>0xd97e37,_=>0xeb994c
                        };
                        if(j>2 && (edge==0 || line==0 && j<13)) c=0x984427;
                        else if(j>4 && line==1 && n%3!=0) c=0xdb783b;
                        if(j>=5 && n%17==1) c=j<10 ? 0xc8672c : 0xe6883b;
                        if(j>=13 && n%11==0) c=0xf7ad59;
                        Dot(i,j+bend,c);
                    }
                }
                if(steps) return;
                // Small pockets of ironstone on the windward edges. These
                // are pebbles in the sand, below any real occupant.
                int driftSeed=Fleck(x,y);
                if(rear && (driftSeed%5==0 || west || east))
                {
                    Stone(5,Lift+13,4,4);
                    Stone(11,Lift+13,3,2);
                    Stone(12,Lift+9,1,1);
                }
                else if(driftSeed%13==0)
                {
                    Stone(9,Lift+11,2,1);
                    Stone(4,Lift+9,1,1);
                }
                else if(front && driftSeed%4==2) Stone(6,Lift+4,2,2);
            }

            void Stone(int x,int y,int r,int h)
            {
                for(int i=-r;i<=r;i++)
                {
                    int high=h-Math.Abs(i)*h/(r+1);
                    Fill(x+i,y-1,1,2,0xb8733c);
                    Fill(x+i,y,1,high,i<0 ? 0xe7934c : i==0 ? 0xcb6b38 : 0x9e4828);
                    Dot(x+i,y+high,i<r/2 ? 0xffda89 : 0xe29748);
                }
            }

            void DuneTreads(int x,int startY)
            {
                for(int j=0;j<18;j++)
                {
                    int c=(j%9) switch {0=>0x773925,1 or 2=>0xa75027,3=>0xdb7937,
                                       4=>0xffd07a,5=>0xffe999,6=>0xffd981,_=>0xf5b967};
                    if(x==0 || x==15) c=0x833e26;
                    if(x==1 || x==14) c=j%9==0 ? 0x934024 : 0xc46833;
                    Dot(x,j+startY,c);
                }
            }

            internal void DuneSteps(bool across,bool fromWest)
            {
                if(!across)
                {
                    Fill(0,2,16,5,0x552717,139);
                    for(int i=0;i<W;i++) DuneTreads(i,6);
                    return;
                }
                for(int i=0;i<W;i++)
                {
                    int x=fromWest ? i : 15-i,y=2+i/4*5;
                    Fill(x,0,1,4,0x48231c,146);
                    Fill(x,3,1,y+21,0x783822);
                    Fill(x,4,1,y,i%4==0 ? 0x773823 : 0xb85329);
                    Fill(x,y+2,1,20,(i%4) switch {0=>0x98421e,1=>0xcc6a30,2=>0xffe793,_=>0xffbd61});
                    Dot(x,y+22,0xf9aa4e);
                }
            }

            internal void Waxcloth(int col,int row,int damage)
            {
                for(int i=0;i<W;i++)
                {
                    int x=col*W+i,d=Math.Min(x,47-x);
                    int sag=5-(int)((x-23.5)*(x-23.5)/82);
                    for(int j=0;j<24;j++)
                    {
                        int y=row*24+j,px=x-24,py=y-28;
                        int s=px*px+py*py*2;
                        int c=0;
                        if(s<674) c=s>592 ? 0xd8934e : s>484 ? 0xaa643a : 0x965134;
                        if(s<415 && (y+x/6)%11==0) c=0x8b4c30;
                        if(y>=20 && y<=24 && d>=7 && d<=12)
                            c=y==24 ? 0xffce78 : d==12 || y==20 ? 0x754026 : 0xc97534;
                        if(y>=17 && y<=22 && (d==3 || d==4 || d==5 || d==6))
                            c=y==22 || d==4 && y>18 ? 0xd48b49 : 0x70402b;
                        if(d>=4 && d<=8 && y>=20 && y<=49 && (y-20)/6==d-4) c=0x76381e;
                        if(d>=7 && d<=9 && y>=18 && y<55)
                            c=y>=52 || y<=19 || d==7 ? 0x5a301d : d==8 ? 0xf2b661 : 0x944a25;
                        if(d>=6 && d<=10 && y>=50 && y<=53)
                            c=y==52 && d>6 && d<10 ? 0xffe5a0 : 0x5a301d;
                        int bottom=38-sag,top=51-sag;
                        if(d>=9 && y>=bottom && y<=top)
                        {
                            int v=y-bottom,n=Fleck(x,y);
                            c=v switch {0 or 13=>0x713422,1=>0xb9502e,2=>0xf58239,3=>0xa74625,
                                4=>0xffdf8f,12=>0xffe99e,_=>n%6==0 ? 0xf7b45a : 0xffc979};
                            if(x%6==1 && v>=5 && v<=11) c=0xe79d50;
                            if(v==4 || v==11) c=0xffe88c;
                            if(v==6 && (x==16 || x==30)) c=0xc4662c;
                            if(x%6==3 && v==2) c=0x72a29a;
                            if(damage>0 && (x==26 && v<=7 || x==25 && v<=3 || x==27 && v==8)) c=0x763b22;
                            if(damage>1 && x>=14 && x<=21 && v<11-Math.Abs(x-17)*2)
                                c=v==10-Math.Abs(x-17)*2 ? 0x743621 : y>38 ? 0xf1ae62 : 0x945534;
                        }
                        if(x%6==3 && d>10 && y<bottom && y>=bottom-3)
                            c=y==bottom-3 ? 0x812f1f : 0xc44725;
                        if(c!=0) Dot(i,j+Lift,c);
                    }
                }
            }

            internal void Ribs()
            {
                Fill(1,4,14,6,0x743623,140);
                for(int i=1;i<14;i++)
                {
                    int y=7+i/3;
                    Fill(i,y-1,1,3,0x613623);
                    Dot(i,y,0xffeab4);
                    if(i>5 && i%3==0)
                    {
                        Fill(i,y+1,1,5,0x673921);
                        Fill(i+1,y+1,1,4,0xfff3c8);
                        Fill(i,y-4,1,4,0x6f3d26);
                        Fill(i+1,y-3,1,3,0xf2d69c);
                    }
                }
                Fill(1,6,6,7,0x6f422a);
                Fill(2,7,4,5,0xffefba);
                Fill(3,6,2,2,0xd9b581);
                Dot(2,9,0x55301f);Dot(5,9,0x55301f);
                Dot(2,13,0xffefba);Dot(6,13,0xffefba);
            }
        }
    }
}

using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        const int GableFrames=18;
        Tile[] gables;
        int SummitFrames=>peg==null?0:27+GableFrames;

        void MakeShelter(Color32[] data,Zone zone)
        {
            if(peg==null)return;
            MakeCanopy(data,zone.UpperLayout,zone);
            bool forest=FormationSelector.ForStump(StumpBand.Summit,zone.ZoneID)==Formation.RimForest;
            gables=new Tile[GableFrames];
            for(int i=0;i<gables.Length;i++)
            {
                new Painter(data,tiles.Count,frameHeight).SummitRoof(i%3,3,0,forest,i/3);
                gables[i]=Frame();
            }
        }

        internal bool BehindShelter(int x,int y)
            => gables!=null && y==peg.Y-2 && Math.Abs(x-peg.X)<=1;

        internal Tile ShelterWall(Entity owner,int x,int y)
            => condition>0 && BehindShelter(x,y)
                ? gables[3*PeatWorksRelief.WindbreakDamage(owner)+x-peg.X+1] : null;

        readonly partial struct Painter
        {
            internal void DrawSkycup(UpperLevelLayout plan,int x,int y,bool forest)
            {
                bool left=!plan.TrySupport(x-1,y,out _),right=!plan.TrySupport(x+1,y,out _);
                bool front=!plan.TrySupport(x,y+1,out _),back=!plan.TrySupport(x,y-1,out _);
                bool stair=plan.TryStair(x,y,out var foot);
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i,edge=Math.Min(left?i:W,right?15-i:W);
                    int round=stair?0:edge switch{0=>7,1=>5,2=>3,3 or 4=>2,5 or 6=>1,_=>0};
                    int lip=Lift+(front && !stair?round+u/37%2:0);
                    int line=Lift+24-(back && !stair?round+u/43%2:0);
                    for(int j=lip;j<line;j++)
                    {
                        int v=(Zone.Height-y)*24+j,n=Fleck(u,v);
                        int d=Math.Min(edge,back?line-1-j:24);
                        int c=forest?0xb38568:0xcd9984;
                        if(n%29==0)c=forest?0x9a725d:0xb78373;
                        if(n%57==0)c=forest?0xcb987a:0xe3ae8a;
                        if((v+u/5+u/27)%53==0 && n%3>0)c=forest?0xc4906c:0xdca88d;
                        if(d==0)c=forest?0x785552:0x976759;
                        else if(d==1)c=forest?0xd7a475:0xf4c39b;
                        if(d<4 && n%4!=0 && Fleck(u/7,v/8)%(forest?3:11)==0)
                            c=d==0?0x626132:d==1?0xc5ba59:0x8c8639;
                        Dot(i,j,c);
                    }
                    if(!front)continue;
                    if(stair && foot.y>y){CutStone(i,0);continue;}
                    int b=lip-Lift;
                    Fill(i,b,1,4,0x291626,103);
                    for(int k=0;k<Lift-3;k++)
                    {
                        int split=(u+k/4+u/27)%23;
                        int seam=(k+u/19%2)%8;
                        int c=k==0?0xf6c595:k==1?0xd89973:edge==0 || k>=13?0x502e36:
                            seam==0 || split==0?0x683842:seam==1 || split==1?0xb67258:
                            k>=9?0x794248:0x99504b;
                        if(k<7 && Fleck(u/5,y)%(forest?3:10)==1)
                            c=k==0?0xe0d36b:k<=2?0x9b9c49:k<=4?0x777235:0x5a462f;
                        Dot(i,lip-k,c);
                    }
                }
            }

            internal void SummitRoof(int col,int row,int wear,bool forest,int damage=0)
            {
                // The rear wall is an upper object with an elevated pivot.
                // The floor already includes the lift. Use a shared origin
                // for the roof so that no ground shows through the join.
                for(int i=0;i<W;i++)
                for(int j=0;j<24;j++)
                {
                    int x=col*W+i,y=(3-row)*24+j;
                    int c=ShelterPixel(x,y,forest,wear,damage);
                    if(c!=0)Dot(i,(row==3?0:Lift)+23-j,c);
                    else if(y>86 && y<91 && x>=4 && x<44)Dot(i,Lift+23-j,0x311b23,85);
                }
            }

            // World art uses a single drawing across the three rear masonry
            // blocks and the nine covered squares. Pixel y grows down here.
            static int ShelterPixel(int x,int y,bool forest,int wear,int damage)
            {
                const int ink=0x311b23, dark=0x562929, oak=0x985133, honey=0xe0964d, gold=0xffcd76;
                int d=Math.Min(x,47-x), a=23-d;
                int c=0;
                // Behind the rafters the stone courses stop at the roof.
                if(y>=13 && y<24 && d>=1)
                {
                    int k=y-13;
                    c=k==0 || d==1 || k==10?ink:k==1?0xffce91:k==2?0xb87b56:
                        k==3 || k==7 || (x+4*(k/4))%9==0?dark:k==4 || k==8?0xcb9364:0x975951;
                }
                // Recessed bay, rear lining, floorboards and the low sill.
                if(y>=25 && y<=86 && d>=4)
                {
                    c=y<51?ink:y<59?0x492429:0x65342f;
                    if(y>=60)
                    {
                        int t=(y-60)%5;
                        c=t==0?dark:t==1?0xcb8650:(x+8*(y/5))%19==0?0x7d4336:0x9e593d;
                        if(y<69)c=t==0?0x472328:t==1?0x965332:0x773a2d;
                        if(y>=81)c=y==81?gold:y==82?honey:y<=84?oak:ink;
                    }
                    if(y<60 && d<14)c=(y%5==0 || d==13)?ink:0x62332d;
                }
                if(d>=3 && d<=9 && y>=29 && y<=83)
                {
                    c=d==3 || d==9?ink:d==4?honey:d>=7?dark:oak;
                    if(y<47)c=d==4?oak:dark;
                    if(y==46 || y==47 || y%23==3)c=ink;
                    if(y==48 || y==70)c=gold;
                }
                if(d>=2 && d<=10 && y>=74 && y<=84)
                    c=y==74 || y==84 || d==2 || d==10?ink:y==75?gold:y==79?dark:d<5?0xb17752:0x825040;
                if(d>=9 && d<=18 && y>=40 && y<=55)
                {
                    int joint=y+d-59;
                    if(joint>=0 && joint<=5)c=joint==0 || joint==5?ink:joint==1?honey:oak;
                }
                // Two slopes, staggered shingle tabs, a pale ridge cap and
                // continuous deep eaves frame an open timber gable.
                int edge=4+a*2/3, eave=16+a;
                if(y>=edge && y<=eave+5)
                {
                    int h=y-edge,v=eave-y;
                    int tab=(x+3*(h/5))%7;
                    bool lit=x<24;
                    int baseColor=forest?(lit?0xbe592e:0x973f2a):(lit?0x217973:0x175257);
                    int light=forest?(lit?0xf89642:0xd97136):(lit?0x70baa0:0x429284);
                    int shadow=forest?0x62272b:0x16353c;
                    c=tab==0 || h%5==4?shadow:h%5==0?light:baseColor;
                    if(h==0 || d==0)c=ink;
                    else if(h<=2)c=h==1?gold:honey;
                    else if(h==3)c=dark;
                    if(v<=1)c=v==1 || v==-5?ink:v==0?gold:v==-1?honey:v< -2?dark:oak;
                    if(wear>0 && h>=4 && v>2 && Math.Abs(x-9)+Math.Abs(y-27)<wear*3)c=ink;
                    if(wear>1 && h>=4 && v>2 && Math.Abs(x-37)+Math.Abs(y-26)<5)c=dark;
                }
                if(y>eave+5 && y<=42)
                    c=y%4==0?dark:x%6==0?0x915034:0xaa633b;
                if(y>=41 && y<=46 && d>=2)
                    c=y==41 || y==46?ink:y==42?honey:y>=45?dark:oak;
                // A sign on the gable is visible even with a traveler under it.
                int u=x-23,b=y-34;
                if(Math.Abs(u)<=9 && Math.Abs(b)<=8 && Math.Abs(u)+Math.Abs(b)<=14)
                {
                    int border=Math.Max(Math.Max(Math.Abs(u)-9,Math.Abs(b)-8),Math.Abs(u)+Math.Abs(b)-14);
                    c=border==0?ink:border==-1?gold:forest?0x5a3225:0x942e30;
                    if(!forest)
                    {
                        // White first-aid sign above the bandage supply.
                        if(Math.Abs(u)<=2 && Math.Abs(b)<=5 || Math.Abs(b)<=2 && Math.Abs(u)<=5)
                            c=b==5 || b==2 && Math.Abs(u)>2?0xe6ae73:0xfff5dc;
                    }
                    else
                    {
                        for(int k=0;k<3;k++)
                        {
                            int j=u-(k==0?0:k==1?-3:3),l=b-(k==0?-3:2);
                            int r=j*j+l*l;
                            if(r<=9)c=r>6?ink:r<2?oak:gold;
                        }
                    }
                }
                // Lantern to the left of the opening.
                if(x>=9 && x<=15 && y>=46 && y<61)
                {
                    if(x==12)c=honey;
                    if(y>=50 && y<=59)c=x==9 || x==15 || y==50 || y==59?ink:
                        y==51 || y==58?oak:x==10 || x==14?0xf38b26:0xffed90;
                }
                if(forest)
                {
                    for(int k=0;k<3;k++)
                    {
                        int v=y-(k==0?68:75),w=x-(k==0?37:k==1?33:41);
                        int r=v*v+w*w;
                        if(r<=18)c=r>12?ink:r<2?oak:r>=8?0xbb6d37:gold;
                    }
                }
                else if(x>=32 && x<=41 && y>=58 && y<=71)
                {
                    if(y>=61)c=x==32 || x==41 || y==61 || y==71?ink:
                        y==62 || y==65?0xef8850:x==36 || x==37?0xffde98:0xa22e2c;
                    else if(x==34 || x==39 || y==58 && x>34 && x<39)c=ink;
                }
                if(d>=3 && d<10 && y==45)c=honey;
                if(y==43 && (d==5 || d==7))c=gold;
                if(damage>0 && c!=0 && y<24)
                {
                    int crack=(x%16)-6-y/5%2+y%3;
                    if(y>=23-damage*4 && Math.Abs(crack)<=damage/3)c=ink;
                    if(damage>=2 && x%16<9 && y==19-x%16/2)c=dark;
                    if(damage>=4 && Math.Abs(x%16-8)+Math.Abs(y-14)<damage*2-3)c=ink;
                }
                return c;
            }
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        const int Ink=0x392936, Umber=0x624042, Red=0x97503a, Terra=0xbb6c48,
            Honey=0xe09c5a, Straw=0xf3c180, Chalk=0xffecc7, Aqua=0x7ed8bf, Deep=0x286569;
        int ox,oy;
        Color32[] drawing;
        uint seed;
        void Start(int slot)
        {
            ox=slot%Columns*W;
            if(slot<Scoured)drawing=slot<Frontier?pixels:frontierPixels;
            oy=(slot/Columns-(slot>=Scoured?Scoured/Columns:slot<Frontier?0:Frontier/Columns))*H+H-1;
            seed=unchecked((uint)(slot+1)*277803737u);
        }
        int N(int range)
        {
            seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;
            return (int)(seed%(uint)range);
        }
        void Dot(int x,int y,int rgb,int a=255)
        {
            if ((uint)x>=W || (uint)y>=H) return;
            drawing[(oy-y)*Width+ox+x]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)a);
        }
        void Bar(int x,int y,int w,int c,int a=255)
        { for(int i=x;i<x+w;i++) Dot(i,y,c,a); }
        void Box(int x,int y,int w,int h,int c)
        { for(int i=y;i<y+h;i++) Bar(x,i,w,c); }
        static Color32 FootInk(int x,int y)
        {
            int alpha=y switch
            {
                21 when x>=1 && x<15 => 94,
                22 when x>=4 && x<14 => 55,
                20 when x>=5 && x<14 => 136,
                _ => 0
            };
            return alpha==0 ? default : new Color32(Ink>>16,(Ink>>8)&255,Ink&255,(byte)alpha);
        }
        void Foot()
        {
            for(int y=20;y<=22;y++)
            for(int x=1;x<=14;x++)
            {
                var mark=FootInk(x,y);
                if(mark.a>0)drawing[(oy-y)*Width+ox+x]=mark;
            }
        }

        void Draw()
        {
            for(int k=0;k<Run*Rows;k++) { Start(k);Wind(k); }
            for(int v=0;v<4;v++)
            for(int mask=0;mask<16;mask++)
            {
                int k=v*16+mask;
                Start(Plate+k);Salt(mask,v);
                if(mask!=15){Start(Pool+k);Water(mask,v,false);}
                Start(Film+k);Water(mask,v,true);
                Start(Wall+k);Brick(mask,v);
                Start(Stone+k);StoneCourse(mask,v);
                Start(Seep+k);OilEdge(mask,v,Seep);
                Start(Slick+k);OilEdge(mask,v,Slick);
                Start(Trace+k);OilEdge(mask,v,Trace);
            }
            for(int i=0;i<32;i++) {Start(Ripples+i);Water(15,i,false);}
            for(int i=0;i<8;i++) {Start(Boulder+i);Rock(i);}
            for(int i=0;i<12;i++) {Start(Grass+i);Shrub(i,false);}
            for(int i=0;i<6;i++) {Start(Briar+i);Shrub(i,true);}
            for(int i=0;i<4;i++) {Start(Seam+i);Crystals(i);}
            DrawFire();
            if(openFlats)
                for(int i=0;i<2;i++)
                {
                    Start(Track+Cookfire-BrushFire+i);CoalBed(i==1);
                    Start(Track+Fracture-BrushFire+i);Foot();Forms.Fracture(i==1);Stamp();
                }
            // Keep a clear strip above the climbing traveler's head.
            // This last frame fills the ordinary sheet exactly.
            if(openFlats)
            {
                Start(Track+LowTuft-BrushFire);
                Forms.Tuft(3);
                Bar(1,17,14,Ink,90);
                for(int y=4;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int ink=forms.Pixels[W*y+x];
                    if(ink!=0)Dot(x,y-4,ink);
                }
            }
            if (openFlats)
                for(int i=0;i<4;i++)
                {
                    Start(Track+Sentry-BrushFire+i);
                    Forms.Sentry(i<2,(i&1)!=0);
                    Stamp();
                    Start(Track+LooseStone-BrushFire+i);
                    Forms.Spalls(i);Stamp();
                    Start(Track+Fallen-BrushFire+i);
                    Foot();Forms.Fragment(4+i);Stamp();
                }
            Landmarks();
            MineralRim();
            PeatWorksFigures.Draw(pixels,Width,Hood,0,0);
        }

        // The next strip starts three cells further down the same wave.
        // Low, long brush strokes cross the grid. Only the grain is local.
        void Wind(int k)
        {
            if (openFlats) { SlipSand(); return; }
            const float tau=2*Mathf.PI;
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int u=k%Run*W+x, v=k/Run*H+y;
                float a=u*tau/(Run*W), b=(v+u*(3f*H/(W*Run)))*tau/(Rows*H);
                float m=Mathf.Sin(3*b-a)+.65f*Mathf.Cos(5*a+2*b);
                float drift=b*7+Mathf.Sin(2*a+b)*1.7f+.5f*Mathf.Cos(a*7-b);
                float band=Mathf.Cos(drift);
                int p=(int)(m*4+band*2.6f)+N(6)-3;
                if (band>.93f && m>-.4f) p+=4;
                if (band<-.9f && m<.4f) p-=3;
                Dot(x,y,((180+p)<<16)|((123+p)<<8)|(77+p));
            }
            for(int i=0;i<3;i++)
            {
                int x=1+N(10),y=2+N(20);
                Bar(x,y,1+N(4),0xbe8758);Dot(x-1,y+1,0xad7047);
            }
            if(N(5)!=0) return;
            int a0=3+N(6),b0=5+N(13);
            for(int i=0;i<3+N(5);i++)
            {
                int x=a0+N(8)-3,y=b0+N(6)-3;
                Bar(x,y,1+N(3),0x975e42);Dot(x,y-1,0xd69e69);
            }
        }

        // A shallow, wind-bitten edge. Erode the corners only on the two
        // exposed sides. Keep a broad neck where real plates join.
        static int Margin(int mask,int x,int y)
        {
            int dx=Math.Min((mask&8)==0?x:32,(mask&2)==0?15-x:32);
            int dy=Math.Min((mask&1)==0?y:32,(mask&4)==0?23-y:32);
            return Math.Min(dx,dy)-Math.Max(0,5-dx-dy);
        }

        SeasonalStandTile saltBloom;
        Sprite[] saltFrames;
        Texture2D saltSheet;

        // A separated, curling outer plate above the small hard flake. Only
        // the sun reflection moves. The wet, peeled and spent tiles stay still.
        Tile LiftedSalt()
        {
            if (saltBloom) return saltBloom;
            const int poses=6, width=W*poses;
            const int shadow=0x503945, facet=0x528994, blue=0x95d2ce, ice=0xe2fbf0, white=0xfffef3;
            var strip=new Color32[width*H];
            for (int pose=0;pose<poses;pose++)
            {
                void Pixel(int x,int y,int rgb) => strip[(H-1-y)*width+pose*W+x]=
                    new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                void Line(int x,int y,int length,int rgb)
                {
                    for (int i=0;i<length;i++) Pixel(x+i,y,rgb);
                }
                Line(3,17,9,0xae6841);Line(5,18,6,0xd09862);
                Line(2,16,11,Umber);Line(3,15,10,shadow);
                Line(4,14,8,facet);Line(5,13,7,ice);Line(4,15,4,blue);
                Line(8,14,3,white);Pixel(12,14,Chalk);Pixel(2,15,white);
                // Stepped leading edge and blue underside cast a gap on the lower layer.
                for (int x=1;x<=14;x++)
                {
                    // A triangular gap shows through to the bank even between
                    // glints. Keep the left edge attached to the hard plate.
                    int y=x<4 ? 11 : x<6 ? 10 : x<8 ? 9 : x<10 ? 8 : x<12 ? 6 : 5;
                    int depth=x<3 ? 2 : x<6 ? 4 : x<12 ? 3 : 4;
                    Pixel(x,y-1,shadow);
                    for(int j=0;j<depth;j++)Pixel(x,y+j,j==0?white:j==1?ice:j==2?blue:facet);
                    Pixel(x,y+depth,shadow);
                }
                Line(3,9,3,white);Line(7,8,3,ice);Line(10,6,2,white);
                Line(9,7,2,white);Line(6,12,2,shadow);Line(8,11,2,shadow);
                Pixel(1,12,shadow);Pixel(14,8,shadow);Pixel(14,9,shadow);
                Line(11,10,2,blue);Pixel(6,12,white);Pixel(3,12,facet);
                Pixel(12,5,Chalk);Pixel(12,6,0xffe48c);
                if(pose!=0)
                {
                    int x=pose+7, y=pose<3 ? 7 : 4;
                    int span=pose==4 ? 3 : pose==3 ? 2 : 1;
                    for (int j=-span;j<=span;j++)
                    {
                        Pixel(x,y+j,white);
                        if(Math.Abs(j)<span && x+j<W)Pixel(x+j,y,white);
                    }
                    Pixel(x,y,0xfff9be);
                }
            }
            saltSheet=new Texture2D(width,H,TextureFormat.RGBA32,false)
            {
                name="The Beating", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            saltSheet.SetPixels32(strip);
            saltSheet.Apply(false,true);
            saltFrames=new Sprite[poses];
            for(int i=0;i<poses;i++)
            {
                var frame=Sprite.Create(saltSheet,new Rect(i*W,0,W,H),new Vector2(.5f,.5f),W,0,SpriteMeshType.FullRect);
                frame.name="High Sun brine "+i;
                frame.hideFlags=HideFlags.HideAndDontSave;
                saltFrames[i]=frame;
            }
            saltBloom=ScriptableObject.CreateInstance<SeasonalStandTile>();
            saltBloom.name="Lifted brine crust";
            saltBloom.flags=UnityEngine.Tilemaps.TileFlags.None;
            saltBloom.colliderType=Tile.ColliderType.None;
            saltBloom.hideFlags=HideFlags.HideAndDontSave;
            saltBloom.sprite=saltFrames[0];
            saltBloom.speed=7f;
            saltBloom.breeze=Array.ConvertAll(new[]{0,0,0,0,0,0,0,0,1,2,3,4,5,0},i=>saltFrames[i]);
            return saltBloom;
        }

        void MineralRim()
        {
            // The same short crescent at the foot of the mineral. A shallow
            // blue film, a casting shadow, or the grooves left by the scraper.
            for(int i=0;i<3;i++)
            {
                Start(RimFrame(i));
                Bar(3,16,9,0xab704e);Bar(5,17,6,0xd09862);
                if(i==0)
                {
                    Bar(4,12,8,0x93664b);Bar(2,13,11,0x8b6854);
                    Bar(3,14,11,0x337e81);Bar(4,15,8,0x55998d);
                    Bar(3,13,7,0x82c2ae);Bar(5,13,3,Chalk);Dot(10,14,Aqua);
                    Bar(7,10,3,0x7ca293);Bar(8,10,2,0xdfefcf);
                    continue;
                }
                if(i==1)
                {
                    // The single hard plate left after peeling. A shallow
                    // cleavage plane, a deep lower edge and no moving glint.
                    Bar(4,15,9,0x67404a); Bar(3,14,10,0x443449);
                    Bar(2,13,12,0x493953); Bar(4,13,7,0x76839a);
                    Bar(2,12,11,0x413449); Bar(3,12,8,0xc0dfdc);
                    Bar(3,11,11,0x57445a); Bar(4,11,7,0xffffef);
                    Bar(5,10,9,0x4d4056); Bar(6,10,7,0xe6f3e6);
                    Bar(7,9,7,0x58495a); Bar(8,9,5,0xfffff5);
                    Bar(8,8,5,0x493953); Bar(10,8,2,0xfbffee);
                    Bar(11,11,2,0x92b7be); Dot(11,12,0x649299);
                    Dot(3,13,0x93b8b6); Dot(7,12,0xffffff);
                    Bar(7,14,3,0x6d5362); Dot(12,14,0x89718a);
                    continue;
                }
                for(int j=0;j<3;j++)
                for(int k=0;k<6;k++)
                {
                    int x=3+3*j+k/2,y=15-k;
                    Dot(x,y,0x966044);Dot(x+1,y,0xffdfab);
                }
            }
        }

        void Salt(int mask,int v)
        {
            if (openFlats) { SaltShelf(mask,v,null); return; }
            // A thin scatter of grains gathers into pale fractured plates.
            // Keep most of the brightness for the exposed crystal faces.
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int edge=Margin(mask,x,y),ripple=(3*x+2*y+v*9)%31;
                int blend=Math.Clamp(edge*15+N(32)-3+(ripple<9?7:0),0,100);
                int c=Mix(0xb47b4d,0xe2c58d,blend);
                int fault=y-(6+v*3)+(x<6?x/2:3-(x-6)/3);
                int cut=fault==0 && x>1 && x<14 ? -21 : fault==-1 && x>2 && x<12 ? 10 : 0;
                Dot(x,y,Tone(c,N(9)-4+(cut+(ripple<7?5:0))*blend/100));
            }
            for(int i=0;i<5;i++)
            {
                int x=3+N(9),y=4+N(16);
                if(Margin(mask,x,y)<3)continue;
                Bar(x,y+1,2,0xc59e74);
                Bar(x,y,2+N(2),0xffedbc);
                Dot(x+1,y-1,Chalk);
            }
        }

        // Wind-scoured seeps occupy part of a single square. Larger basins
        // still share their full edge and keep the stepped waterline.
        void SeepWater(int v,bool film)
        {
            for(int y=0;y<H;y++)
            {
                int shift=(v==1?2:v==2?-2:0);
                int depth=Math.Abs(2*y-23+shift);
                int bend=((y/4+v)%4)-2;
                int left=1+Math.Max(0,depth-10)/3+(bend==1?1:0);
                int right=14-Math.Max(0,depth-11)/3-(bend<0?1:0);
                for(int x=0;x<W;x++)
                {
                    int margin=Math.Min(Math.Min(x-left,right-x),(18-depth)>>1);
                    int color=margin switch
                    {
                        <-2=>Tone(0xb47b4d,N(9)-4),
                        -2=>N(3)==0?0xc39161:0xb98051,
                        -1=>N(4)==0?0xeaca92:0xc7a06e,
                        0=>film?0x9a916e:0x59998c,
                        1=>film?0x78877a:0x38817e,
                        _=>film?0x6d7773:margin<4?0x256970:0x215e68
                    };
                    Dot(x,y,color);
                }
            }
            int high=8+(v*5)%6;
            Bar(4+v,high,5,film?0x9f9883:0x478c8c);
            Bar(6,high+2,4,film?0x475c63:0x1b5662);
            if(film)
            {
                Bar(4,16,4,0xada489);Bar(7,6,3,0xada489);
                Bar(8,15,3,0x5a635c);
            }
            else Bar(5+v,high,2,0x8ac9ad);
        }

        void Water(int mask,int v,bool film)
        {
            if(openFlats){BrineEdge(mask,v,film);return;}
            if(mask==0){SeepWater(v,film);return;}
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int d=Margin(mask,x,y);
                int c=d<0 ? 0xc09265 : d==0 ? 0xedcca0 : d==1 ? 0x579f94
                    : d==2 ? 0x408786 : d<5 ? 0x287076 : 0x215e68;
                if(film && d>=2) c=d<4 ? 0x578382 : 0x6d7773;
                if(d<2 && N(5)==0) c=d<=0?0xd2ab79:0x94c6a5;
                Dot(x,y,c);
            }
            // Leave open stretches between isolated groups of reflections.
            // Vary the filled interior independently of the shoreline mask.
            int count=film?9:1+N(4);
            for(int i=0;i<count;i++)
            {
                int x=N(12),y=1+N(22);
                int n=2+N(4);
                if (Margin(mask,x,y)<3 || Margin(mask,x+n-1,y)<3) continue;
                Bar(x,y,n,film?0x9f9883:i%2==0?0x296970:0x1c5963);
                if (film) Bar(x+1,y+1,n-1,0x475c63);
                else if(i==0 && v%3==1)
                {
                    Bar(x,y,n,0x428a8a);
                    Bar(x+1,y+2,2,0x34777a);
                    if (n>3) Bar(x+1,y,2,0x6aafa0);
                }
            }
        }

        // Dark, viscous folds over a fuel vent. A spreading liquid slick
        // has a thinner, violet sheen. Never outline the joined sides.
        void OilEdge(int mask,int v,int kind)
        {
            bool dark=kind==Seep;
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int u=(mask&8)==0?x:30, r=(mask&2)==0?15-x:30;
                int top=(mask&1)==0?y:30, bottom=(mask&4)==0?23-y:30;
                int side=Math.Min(u,r);
                int across=Math.Min(top,bottom);
                int inX=side-(dark?1:0)-((y+v)%13<4?1:0);
                int inY=across-(dark?6:3)-(x>3 && x<13 && (x+3*v)%13<5?1:0);
                int d=Math.Min(inX,inY)-Math.Max(0,3-inX-inY);
                if (d<0) continue;
                if (kind==Trace && d>=2 && N(8)!=0) continue;
                int c=d==0 ? 0x71414a : d==1 ? 0x4e3447 : dark?0x261f30:0x37334a;
                if (d==2 && across<side)
                    c=top<bottom?0x86506a:0x356069;
                if(kind==Trace) Dot(x,y,c,150);
                else Dot(x,y,c);
            }
            if (kind==Trace) return;
            int line=10+v%3;
            Bar(4,line,4+v,0x48546a);Bar(5,line,2,0x93abba);
            Bar(6+v,line-1,3,0x674361);
            if(dark)
            {
                Bar(4+v,14,6,0x150f1b);
                Bar(5+v,15,3,0x51394a);
            }
            else
            {
                Bar(3,15,7,0x73516c);Bar(4,15,3,0xb37577);
                Bar(9,14,2,0x9d6f82);Bar(7,16,5,0x375961);
            }
        }

        // Rubble walls share the footprint of the fired brickwork. Cool
        // lintels and irregular joints set them apart in the same ruin.
        void StoneCourse(int mask,int v)
        {
            if(openFlats) { Forms.Ashlar(mask,v,true);Stamp();return; }
            Brick(mask,v);
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                Color32 p=drawing[(oy-y)*Width+ox+x];
                if (p.a==0) continue;
                int c=p.r switch
                {
                    0x39=>0x2d2731, 0x62=>0x453c43, 0x97=>0x615357, 0x99=>0x6e6461,
                    0xbb=>0x827972, 0xd6=>0x989487, 0xe0=>0xaea993, 0xf3=>0xc0baa4,
                    _=>0xe4d6af
                };
                Dot(x,y,c);
            }
            int chip=4+v*2;
            Dot(chip,5,0x6e6461);Dot(chip+1,4,0x6e6461);Dot(chip,6,0xc0baa4);
        }

        void Brick(int mask,int v)
        {
            if(openFlats) { Forms.Ashlar(mask,v,false);Stamp();return; }
            bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
            int l=w?0:1,r=e?W:15,top=n?0:2,lip=s?H:9;
            for(int y=0;y<H;y++)
            {
                if(y<top) continue;
                int row=y-lip;
                int c=y<lip ? 0xd69259 : row<2?Umber:row>11?Ink:row%5==1?Umber:row%5==2?Terra:0x99543c;
                if(!n && y==top) c=Ink;
                if(!n && y==top+1) c=Chalk;
                if(!s && y==lip-2) c=Straw;
                if(!s && y==lip-1) c=Red;
                Bar(0,y,W,c);
                if(!w) { Dot(0,y,Ink);Dot(1,y,y>=lip?Umber:Honey); }
                if(!e) { Dot(14,y,Umber);Dot(15,y,Ink); }
                if(y>=lip+2 && row<11)
                {
                    int seam=row<6?4+v:10-v;
                    Dot(seam,y,Umber);
                    if(row%5==2) Bar(seam+1,y,2,Honey);
                }
            }
            for(int i=0;i<12;i++)
                Dot(l+1+N(r-l-3),4+N(lip-6),N(3)==0?Terra:Honey);
            if(!s && v!=1) {Bar(6,6,4,Terra);Bar(6,5,3,Straw);}
        }

        BeatingForms forms;
        BeatingForms Forms => forms??=new BeatingForms();

        void Stamp()
        {
            for(int k=0;k<W*H;k++)
            {
                int ink=forms.Pixels[k];
                if(ink!=0) Dot(k%W,k/W,ink);
            }
        }

        void Rock(int v)
        {
            Foot();
            if(openFlats) { Forms.Ventifact(v); Stamp(); return; }
            // Wind-cut slabs and flaking blocks interrupt the rounder
            // boulders. One contiguous, full-size obstacle in every pose.
            if(v is 1 or 4 or 6)
            {
                int top=v==1?3:v==4?8:6;
                bool left=v==6;
                for(int y=top;y<=20;y++)
                {
                    int i=y-top;
                    int a=1+Math.Max(0,6-i)+Math.Max(0,y-19);
                    int b=(v==1?12:14)-Math.Max(0,2-i)-Math.Max(0,y-18);
                    if(left){int edge=15-b;b=15-a;a=edge;}
                    Bar(a,y,b-a+1,Ink);
                    if(i==0 || y==20)continue;
                    int split=Math.Min(b-1,a+2+i/3);
                    bool cleft=i==4 || (i==9 && v!=4);
                    Bar(a+1,y,b-a-1,cleft?0x4e3440:i<4?0xbb7952:0x744340);
                    Bar(a+1,y,split-a,cleft?0x824942:i<4?0xffc070:0xbe7150);
                    if(i==1 || i==5)Bar(a+1,y,b-a-2,i==1?Straw:0xe19b62);
                    if(i>5 && v==1)Dot(split+1,y,0x493143);
                }
                Bar(9,20,6,Umber);Bar(10,19,4,0xcd8552);Dot(11,18,Straw);
                return;
            }
            if(v is 3 or 7)
            {
                int t0=v==7?12:9;
                for(int y=t0;y<21;y++)
                {
                    int i=y-t0;
                    int a=1+Math.Max(0,4-i)+Math.Max(0,y-18);
                    int b=15-Math.Max(0,6-i*2)-Math.Max(0,y-18);
                    Bar(a,y,b-a+1,Ink);
                    if(i==0 || y==20)continue;
                    Bar(a+1,y,b-a-1,i<3?0xc78159:0x764447);
                    if(i==1)Bar(a+1,y,5,0xf7b972);
                    if(i>=3){Bar(a+1,y,4,0xab6450);Dot(a+5,y,0x482e34);}
                }
                Bar(0,20,6,Umber);Bar(1,19,4,0xae674a);Bar(1,18,3,Straw);
                return;
            }
            int t=5+v%4+(v>=4?3:0),h=21-t;
            for(int i=0;i<h;i++)
            {
                int l=1+Math.Max(0,(v%2==0?5:2)-i)+Math.Max(0,i-h+3);
                int r=14-Math.Max(0,(v%2==0?3:6)-i/(v<4?2:1))-Math.Max(0,i-h+4);
                Bar(l,t+i,r-l+1,Ink);
                if(i==0 || i==h-1) continue;
                int cut=Math.Min(r-1,6+v%4-i/5);
                Bar(l+1,t+i,r-l-1,0x694342);
                Bar(l+1,t+i,Math.Max(0,cut-l),i<4?0xf0af72:0xb47355);
                if(i<5) Bar(cut+1,t+i,Math.Max(0,r-cut-1),0x93605a);
                if(i==2) Bar(l+1,t+i,3,Straw);
            }
            Bar(8,16,3,0x92574c);Bar(9,17,2,0x51373e);
        }

        // Same 16×24 standing footprint as the open hearth. Keep the
        // crossed black fuel in both conditions, even below the bright core.
        void CoalBed(bool lit)
        {
            Foot();
            const int coal=0x422636, ash=0x81606a, wood=0x783836;
            Bar(1,18,14,coal);
            Bar(2,19,12,wood);
            Bar(4,20,8,coal);
            for(int j=0;j<5;j++)
            {
                int x=2+j*2;
                Bar(x,j+15,4,coal);Bar(x,19-j,4,coal);
                Bar(x,j+15,2,ash);Bar(x,19-j,2,wood);
            }
            Box(1,18,3,3,coal);Bar(2,18,2,ash);
            Box(11,19,3,2,coal);Bar(11,19,2,wood);
            Bar(5,16,5,0x604053);
            if(!lit) return;
            const int shell=0xb63124, blaze=0xf2631a, flame=0xffa918, hot=0xfff5a1;
            for(int h=0;h<14;h++)
            {
                int tip=h>10 ? 8-(h-10)/2 : h>7 ? 9 : 7;
                int breadth=h<4 ? 4 : h<8 ? 3 : h<11 ? 1 : 0;
                int y=17-h;
                Bar(tip-breadth,y,breadth*2+1,shell);
                if(breadth>0) Bar(tip-breadth+1,y,breadth*2-1,blaze);
            }
            Dot(5,4,blaze);
            Box(3,10,2,5,shell);Dot(3,9,shell);
            Bar(3,12,4,blaze);Box(11,12,2,4,shell);Dot(12,11,shell);
            Box(5,13,6,4,flame);Box(7,9,2,5,flame);
            Bar(8,8,2,blaze);Bar(7,11,3,flame);
            Dot(4,13,flame);Dot(11,14,flame);
            Box(6,14,3,3,hot);Bar(7,13,2,hot);Bar(7,15,3,hot);
            Dot(7,12,hot);Dot(5,16,hot);
            Bar(5,17,5,blaze);Dot(3,17,flame);Bar(9,19,2,blaze);
            Dot(6,20,shell);
        }

        void BurningTwigs(int fuel)
        {
            Foot();
            for(int i=0;i<7;i++)
            {
                int tip=1+2*i,h=4+N(5)+fuel;
                for(int j=0;j<h;j++)
                {
                    int x=7+(tip-7)*j/h;
                    Dot(x+1,20-j,Ink);
                    Dot(x,20-j,j%3==1 ? 0xae4825 : 0x5a2a24);
                }
                if(i%2!=0) Dot(tip,20-h,0xff9232);
            }
            for(int i=0;i<3;i++)
            {
                int h=5+fuel*2+(i==1?3:0)+N(2);
                for(int j=0;j<h;j++)
                {
                    int x=4+4*i+(j*3/h==1 ? -1 : j*3/h==2 ? 1 : 0);
                    int w=j<h/2 ? 2 : j<h-2 ? 1 : 0;
                    Bar(x-w,18-j,2*w+1,0xd33717);
                    if(w>0) Bar(x-w+1,18-j,2*w-1,0xff9319);
                    if(j<h/2) Dot(x,18-j,0xfff486);
                }
            }
            Dot(3,6-fuel,0xffcf3e);Dot(12,9-fuel,0xff6f17);
        }

        void Shrub(int v,bool live)
        {
            Bar(2,20,12,Ink,94);Bar(6,21,9,Ink,46);
            if(openFlats && !live) { Forms.Tuft(v); Stamp(); return; }
            int baseX=6+v%4;
            bool tall=live||v%3==1;
            int count=live?10:tall?11:7;
            for(int i=0;i<count;i++)
            {
                int end=1+N(14),len=3+N(live?13:tall?10:7)+(i==2?3:0);
                if(!live && i<3){end=i==0?1:14;len=5+N(4);}
                for(int j=0;j<len;j++)
                {
                    int x=baseX+(end-baseX)*j/len+(j>=len-2?v%3-1:0);
                    int y=19-j;
                    Dot(x+1,y,Ink);Dot(x,y,live?0x315257:0x77442e);
                    if(j>2 && j<len-3 && N(3)==0)
                        Bar(x-1,y,2,live?0x547e60:0x9d5839);
                    if(j==len-1 || j==len-3)
                    {
                        if(tall)
                        {
                            Bar(x-2,y+1,4,live?0x285654:0x6c4235);
                            Bar(x-1,y+2,3,live?0x436a5b:0x8c4e33);
                        }
                        Bar(x-1,y,tall?3:2,live?0x72a281:v%2==0?0xeab261:0xcf813b);
                        Dot(x-1,y-1,live?0xdfe2b2:0xf5d086);
                    }
                }
            }
            if(live) { Bar(4,13,3,0xa63342); Dot(5,12,0xff9073);Dot(9,9,0xef7868); }
            Bar(baseX-2,19,5,Umber);
        }

        void Crystals(int v)
        {
            Foot();
            if(openFlats) { Forms.Vein(v); Stamp(); return; }
            for(int i=0;i<3;i++)
            {
                int a=3+4*i,h=(i==1?15:7)+N(4);
                for(int y=1;y<=h;y++)
                {
                    int dx=i==0?-y/6:i==2?y/6:0;
                    int x=a+dx;
                    Bar(x-2,21-y,5,0x635565);
                    if(y<h)
                    {
                        Bar(x-1,21-y,2,y<3?0xc48665:0xb8bbc3);
                        Dot(x+1,21-y,0x8899ad);Dot(x-1,21-y,Chalk);
                    }
                    if(y==h-1) Bar(x-1,21-y,3,0xfffbe1);
                }
            }
            Bar(2,20,12,0x7b4d4a);Bar(5,19,4,Straw);Dot(11,17,Chalk);
        }

        void Landmarks()
        {
            Start(Tank);Foot();
            Box(1,11,14,10,Ink);
            Box(2,12,12,7,Umber);Box(3,14,9,4,Red);
            Bar(3,15,5,Honey);Bar(9,15,3,Terra);Bar(7,17,5,Terra);
            Box(0,9,16,5,Ink);Box(1,10,14,2,Straw);
            Box(3,11,10,1,Deep);Bar(5,11,5,Aqua);
            Box(2,4,2,8,Ink);Box(12,4,2,8,Ink);
            Box(1,3,14,4,Ink);Box(2,4,12,2,Deep);
            Bar(3,4,7,Aqua);Bar(3,2,10,Umber);Bar(4,1,8,Honey);
            Bar(7,5,2,Chalk);Box(9,7,1,6,Straw);
            Box(9,13,5,5,Ink);Box(10,14,3,3,Deep);Bar(10,14,3,Aqua);

            Start(Pillar);Foot();
            if(openFlats) { Forms.Capital();Stamp(); }
            else
            {
                Box(4,4,8,17,Ink);Box(5,6,6,13,Terra);
                Box(5,6,2,12,Straw);Box(10,5,1,12,Umber);
                Box(2,2,12,5,Ink);Box(3,3,10,2,Terra);Bar(3,3,9,Chalk);
                Box(3,17,10,5,Ink);Bar(4,18,8,Honey);Bar(4,19,8,Red);
                Bar(5,8,6,Deep);Bar(5,9,6,Aqua);Dot(8,3,Umber);Dot(9,4,Red);
            }

            Start(Jar);Foot();
            for(int y=7;y<=20;y++)
            {
                int inset=Math.Max(0,Math.Abs(13-y)-3)/2;
                Bar(2+inset,y,12-2*inset,Ink);
                if(y==20) break;
                Bar(3+inset,y,10-2*inset,Red);
                Bar(4+inset,y,5-inset,Terra); Dot(4+inset,y,Honey);
            }
            Box(4,4,8,5,Ink);Box(5,6,6,3,Terra);
            Bar(4,4,8,Straw);Bar(3,12,10,Deep);Bar(3,13,10,Aqua);
            Bar(3,14,10,Umber);Bar(4,10,3,Straw);

            Start(Stair);
            Box(1,5,14,16,Umber);Box(2,6,12,14,Ink);
            Bar(1,5,14,Straw);Box(1,6,1,13,Terra);
            for(int y=11;y<=20;y+=3)
            {
                Bar(3,y,10,y==11?Red:Honey);
                Bar(3,y+1,10,y==11?Umber:Terra);
            }
            Bar(1,20,14,Chalk);
        }
    }
}

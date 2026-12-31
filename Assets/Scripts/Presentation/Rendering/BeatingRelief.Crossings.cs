using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        const int SheetCols=6, SheetRows=3, SheetFrames=SheetRows*SheetCols*16, DuneSpan=12;
        const int Track=Trace+64, Clay=Track+64, Gravel=Clay+SheetFrames, ChalkBed=Gravel+64,
            Road=ChalkBed+SheetFrames, Court=Road+64, Crest=Court+64, Cairn=Crest+DuneSpan*16,
            FireRing=Cairn+4, Peg=FireRing+4, Sorting=Peg+4, Shards=Sorting+4, Footing=Shards+4,
            Waypost=Footing+16, Column=Waypost+4, Screen=Column+4, Indigo=Screen+16;

        // Neighbors share a single disclosed floor lookup per paint pass.
        // A receipt lives only until the next pass or a visibility change.
        readonly int[] floors=new int[Zone.Width*Zone.Height];

        int Floor(Zone z,int x,int y)
        {
            if ((uint)x>=Zone.Width || (uint)y>=Zone.Height) return -1;
            ref int value=ref floors[y*Zone.Width+x];
            if (value!=0) return value;
            var c=z.GetCell(x,y);
            value=-1;
            if (c==null || !c.Explored || !c.IsVisible || c.ParentZone!=z) return value;
            if (counter || vault) return value=FrontierFloor(z,c,x,y);
            if (camp) return value=GuestFloor(z,c);
            foreach(var e in c.Occupants)
            {
                if (e.BlueprintName is not ("Sand" or "RoadStone" or "SandstoneFloor" or "SaltCrust")
                    || !FlatPixelFallbackCatalog.CurrentOwner(z,c,e,out _)) continue;
                if (value>0 || !FlatPixelBeatingMaterialsCatalog.OrdinaryGround(e) &&
                    !(openFlats && !Polished && !outlying && FlatPixelBeatingMaterialsCatalog.PreparedSand(z,c,e)))
                    return value=-1;
                if (e.BlueprintName=="SaltCrust")return value=-1;
                value=e.BlueprintName switch
                {
                    "RoadStone"=>Road,
                    "SandstoneFloor"=>Court,
                    _=>(BeatingSurface)e.GetIntProperty(BeatingPassageBuilder.Surface) switch
                    {
                        BeatingSurface.Track=>Track,BeatingSurface.Clay=>Clay,
                        BeatingSurface.Shingle=>Gravel,BeatingSurface.Chalk=>ChalkBed,_=>1
                    }
                };
            }
            return value;
        }

        // A harvestable plate can sit on the same chalk sheet as bare salt.
        // Only the edge is shared. The plate retains its crystals and identity.
        bool GroundMeets(Zone z,int x,int y,int kind)
        {
            int floor=Floor(z,x,y);
            if(kind is Plate or ChalkBed)
                return floor==ChalkBed || (floor<0 && Meets(z,x,y,Plate));
            return floor==kind;
        }

        int GroundShape(Zone z,int x,int y,int kind) => Join(kind,x,y,
            (GroundMeets(z,x,y-1,kind)?1:0)|(GroundMeets(z,x+1,y,kind)?2:0)
            |(GroundMeets(z,x,y+1,kind)?4:0)|(GroundMeets(z,x-1,y,kind)?8:0));

        void DrawCrossings()
        {
            for(int v=0;v<4;v++)
            {
                for(int mask=0;mask<16;mask++)
                {
                    int k=v*16+mask;
                    Start(Track+k);Surface(Track,mask,v);
                    Start(Gravel+k);Surface(Gravel,mask,v);
                    Start(Road+k);Paving(mask,v,false);
                    Start(Court+k);Paving(mask,v,true);
                }
                Signs(v);
            }
            var cracks=Fractures();
            for(int k=0;k<SheetFrames;k++)
            {
                Start(Clay+k);Surface(Clay,k%16,k/16,cracks);
                Start(ChalkBed+k);Surface(ChalkBed,k%16,k/16,cracks);
            }
            for(int k=0;k<DuneSpan*16;k++){Start(Crest+k);Dune(k%16,k/16);}
            for(int m=0;m<16;m++)
            {
                Start(Footing+m);Foundation(m);
                Start(Screen+m);
                if(openFlats && m>=4) BrokenCord(m/4,m%4);
                else Cloth(m/4,m%4);
            }
            if(openFlats)
            {
                for(int k=0;k<4;k++)
                {
                    Start(WildSlot(WildDoor+k));
                    Forms.Shutter(k>=2,(k&1)==0);Stamp();
                }
                for(int k=0;k<32;k++)
                {
                    Start(WildSlot(GuestScreen+k));
                    Forms.GuestPanel(k%16,k>=16);Stamp();
                }
                for(int k=0;k<24;k++)
                {
                    Start(WildSlot(OtherPanels+k));
                    Forms.GuestPanel((k&1)+2*(k&2),(k&4)!=0,1+k/8);Stamp();
                }
                for(int k=0;k<10;k++)
                {
                    Start(WildSlot(CoolFloor+k));
                    Forms.ShelterFloor(k/2,(k&1)!=0);Stamp();
                }
                for(int k=0;k<3;k++)
                {
                    Start(WildSlot(GuestPole+k));
                    Forms.GuestSign(k);Stamp();
                }
                for(int k=0;k<4;k++)
                {
                    Start(WildSlot(Draws+k));Foot();
                    Forms.RainJar(k);Stamp();
                    Start(WildSlot(Arms+k));Foot();
                    Forms.RouteBoards(k);Stamp();
                }
                Start(WildSlot(SpreadRoll));
                Forms.SpreadBedding();Stamp();
                for(int k=0;k<5;k++)
                {
                    Start(WildSlot(WallLee+k));
                    Forms.WaysideLee(k);Stamp();
                }
                for(int k=0;k<2;k++)
                {
                    Start(WildSlot(SeedBed+k));
                    SeedPocket(k!=0);
                }
                for(int k=0;k<7;k++)
                {
                    Start(WildSlot(WildCrop+k));
                    Forms.FieldCrop(k);Stamp();
                }
                for(int k=0;k<4;k++)
                {
                    Start(WildSlot(Corbel+k));
                    Forms.WaysideCap((k&1)*2+(k&2)*4);Stamp();
                }
                for(int k=0;k<Skirt-Weathered;k++)
                {
                    Start(WildSlot(Weathered+k));
                    if(k<64)Forms.ExposedWall(k%16,k/16,BeatingForms.WallWear.Salt);
                    else Forms.ExposedWall(k%16,(k-64)/16,BeatingForms.WallWear.Scoured);
                    Stamp();
                }
                for(int k=0;k<EarthenRoad-Skirt;k++)
                {
                    Start(WildSlot(Skirt+k));
                    SandFoot(k%8,(k/8&1)*2+(k/8&2)*4);
                }
                for(int k=EarthenRoad;k<WildEnd;k++)
                {
                    Start(WildSlot(k));
                    SlipSand();
                }
            }
        }

        static int Tone(int rgb,int offset)=>rgb+offset*0x010101;
        static int Mix(int a,int b,int pct)
        {
            int c=0;
            for(int shift=0;shift<24;shift+=8)
                c|=((((a>>shift)&255)*(100-pct)+((b>>shift)&255)*pct)/100)<<shift;
            return c;
        }

        // A patch of cracked earth spans several cells. Build a periodic
        // scatter of points once and shade the edges between their basins.
        // Both clay and salt use the same cuts, with different coloration.
        static sbyte[] Fractures()
        {
            const int w=W*SheetCols,h=H*SheetRows;
            var map=new sbyte[w*h];
            var rng=new System.Random(34173);
            var points=new (int x,int y)[w/12*h/12];
            for(int i=0;i<points.Length;i++)
                points[i]=(i%(w/12)*12+rng.Next(2,11),i/(w/12)*12+rng.Next(2,11));
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int closest=9999,next=9999,which=0;
                for(int i=0;i<points.Length;i++)
                {
                    int dx=Math.Abs(x-points[i].x),dy=Math.Abs(y-points[i].y);
                    dx=Math.Min(w-dx,dx);dy=Math.Min(h-dy,dy);
                    int d=dx*dx+dy*dy;
                    if(d<closest){next=closest;closest=d;which=i;}
                    else if(d<next)next=d;
                }
                int diff=next-closest;
                int depth=diff<9?-23:diff<21?13:diff<30?5:0;
                if((x+2*y)%24<4 || rng.Next(8)==0)depth/=3;
                map[y*w+x]=(sbyte)(depth+which*17%13-6);
            }
            return map;
        }

        void Surface(int kind,int mask,int v,sbyte[] fractures=null)
        {
            if (openFlats) { Deposit(kind,mask,v,fractures); return; }
            int baseColor=kind switch {Track=>0xca905a,Gravel=>0x96644e,Clay=>0xb66d48,_=>0xdbb77d};
            int drift=N(7)-3;
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int d=Margin(mask,x,y);
                int shoulder=d<8?Math.Abs(y-10)/4+drift-x/5:0;
                int strength=Math.Clamp(15+11*d+N(45)-20+shoulder*5,0,100);
                int p=N(kind==Gravel?15:10)-5;
                if(fractures!=null)
                {
                    int k=fractures[(v/SheetCols*H+y)*W*SheetCols+v%SheetCols*W+x];
                    p+=k*strength/100;
                }
                else if(kind==Track && d<5 && N(5)==0)p-=9;
                Dot(x,y,Tone(Mix(0xb47b4d,baseColor,strength),p));
            }
            if(kind==Track)
            {
                bool along=(mask&10)==10 || (mask&5)!=5;
                for(int i=0;i<5;i++)
                {
                    int x=1+N(13),y=1+N(21);
                    if(Margin(mask,x,y)<3)continue;
                    int n=1+N(3);
                    if(along){Bar(x,y,n,0xb27a50);Bar(x,y+1,n,0xd59e64);}
                    else {Box(x,y,1,n,0xb77a50);Dot(x+1,y+1,0xdb9f66);}
                }
                if(v==0)
                {
                    int x=3+N(9),y=4+N(14);
                    Bar(x,y,2,0xa76c43);Bar(x,y+1,2,0xe0a66d);
                    Bar(x+3,y-3,2,0xac7349);Dot(x+3,y-2,0xe7ac70);
                }
            }
            else if(kind==Gravel)
            {
                int pebbles=7+N(10);
                for(int i=0;i<pebbles;i++)
                {
                    int x=N(14),y=1+N(21);
                    if(Margin(mask,x,y)<1 && N(3)!=0)continue;
                    int w=N(5)==0?3:1+N(2);
                    Bar(x,y,w,0x765043);Bar(x,y-1,w-1,0xc48961);
                    if(w==3){Bar(x,y-1,2,0xb07452);Dot(x,y-2,0xe3ad78);}
                }
            }
        }

        void Paving(int mask,int v,bool court)
        {
            if (openFlats) { WornStone(mask,v,court); return; }
            // Most of the road is packed dust. The surviving curb is
            // intermittent. Only the sheltered courts still have dressed flags.
            int shift=N(5);
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int d=Margin(mask,x,y);
                int c=0xac8460;
                if(court)
                {
                    int row=y/8;
                    int joint=(x+row%2*8)%16;
                    c=0xb8825b;
                    if(y%8==0 || joint==0)c=0x915e45;
                    else if(y%8==1 || joint==1)c=0xcd9263;
                    if(row==v && joint<6)c=Mix(c,0xb47b4d,72);
                }
                else
                {
                    int slope=((mask&5)==5 && (mask&10)!=10)?x:y;
                    if((slope+shift)%9<2 && N(4)!=0)c=0xa27b58;
                    if((slope+shift)%9==2 && N(3)!=0)c=0xb98f64;
                }
                if(d<=3)
                {
                    if(d<0 || N(6)==0)c=0xb47b4d;
                    else if(d==0)c=0x8f6046;
                    else if(d==1)c=0xca9666;
                    else if(d==2)c=0x96664a;
                    if(!court && v==1)c=Mix(c,0xb6814e,63);
                }
                Dot(x,y,Tone(c,N(13)-6));
            }
            for(int i=0;i<(court?2:9);i++)
            {
                int x=1+N(14),y=2+N(19);
                if(Margin(mask,x,y)<3)continue;
                int n=1+N(3);
                Bar(x,y,n,0x906346);Bar(x,y-1,n,0xd29c6a);
            }
        }

        // One shared phase across the run. Blend only the three color
        // boundaries of the rim up by at most one pixel. The lee slope
        // and the wind marks keep their grain when the height changes.
        void Dune(int mask,int v)
        {
            if (openFlats) { Scarp(mask,v); return; }
            for(int x=0;x<W;x++)
            {
                double wave=(v*W+x)*Math.PI*2/(W*DuneSpan);
                double drift=Math.Sin(2*wave);
                int lift=Math.Clamp((int)(50+135*drift+50*Math.Cos(3*wave)),0,100);
                int wind=(int)(6*drift+2*Math.Sin(5*wave));
                int drag=(int)(2*Math.Sin(wave*3)+Math.Sin(wave*8));
                int side=Math.Min((mask&8)==0?x:32,(mask&2)==0?15-x:32);
                for(int y=0;y<H;y++)
                {
                    int south=(mask&4)!=0?32:23-y;
                    int north=(mask&1)!=0?32:y;
                    int foot=Margin(mask,x,y);
                    const int span=11;
                    int up=south-span;
                    int ripple=(y+24+wind)%24;
                    int sunset=up<0 ? Mix(0xb87446,0x994839,100*(up+span)/span) : 0;
                    int c=up<0?sunset:up<2?0xfbd786:up<4?0xf7c474:0xe9ab62;
                    if(up>=4)
                    {
                        c=Tone(c,(ripple-10)/3);
                        if(ripple<=1 && drag>=0 && N(4)>0)c=ripple==0?0xde9a53:0xf0b665;
                        if(ripple==13+drag && wind<2 && N(3)>0)c=0xd99c5c;
                        if(ripple==9 && wind>0 && N(3)>0)c=0xf2b86a;
                    }
                    if(lift>0)
                    {
                        if(up==0)c=Mix(c,0x994839,lift);
                        else if(up==2)c=Mix(c,0xfbd786,lift);
                        else if(up==4)c=Mix(c,0xf7c474,lift);
                    }
                    if(north<8)c=Mix(c,0xbc7746,(8-north)*10);
                    if(side<6)c=Mix(c,(mask&8)==0 && x<6?0xd4874a:0xa95639,(6-side)*12);
                    int sand=Math.Clamp(57-foot*17+N(32)-16,0,100);
                    if(sand>0)c=Mix(c,0xb47b4d,sand);
                    Dot(x,y,Tone(c,N(9)-4));
                }
            }
        }

        void Foundation(int m)
        {
            Foot();
            int l=(m&8)!=0?0:2,r=(m&2)!=0?16:14;
            Box(l,9,r-l,10,Umber);Box(l,10,r-l,5,0x997465);
            Bar(l,9,r-l,0xd3aa7a);Bar(l,15,r-l,0x674644);
            if((m&1)!=0){Box(4,0,8,11,0x8d695a);Box(4,0,1,11,0xe3b281);}
            if((m&4)!=0){Box(4,13,8,11,0x8d695a);Box(4,13,1,11,0xe3b281);}
            Bar(6,11,4,0x74554e);Dot(5,12,Straw);Dot(8,9,Umber);
            Bar(9,17,4,0xbd8056);
        }

        // Remnants of a low wind screen. The surviving cords sag between
        // actual posts. A missing section leaves a torn, free end.
        void Cloth(int v,int joins)
        {
            bool left=(joins&1)!=0,right=(joins&2)!=0;
            Bar(0,20,16,Umber,85);Bar(3,21,12,Umber,42);
            for(int x=left?0:2;x<(right?16:14);x++)
            {
                int y=left&&right?8:left?8-x*5/14:right?3+x*5/14:7;
                int len=4+N(4)+(x+v)%7/2;
                int hue=(x+v)%5==0?0x954639:0xc45536;
                if((x+3*v)%10==0 || (x+v*5)%9==1)len=1;
                Box(x,y,1,len,Ink);
                if(len>2)
                {
                    Box(x,y+1,1,len-2,hue);
                    Dot(x,y+2,0xe48647);
                    if(len>6) Dot(x,y+4,Straw);
                }
                Dot(x,y-1,0xe6ad63);
            }
            for(int i=0;i<2;i++)
            {
                if(i==0?left:right)continue;
                int x=i==0?2:11;
                Box(x,1,3,20,Ink);Box(x+1,2,1,16,0xbb7048);
                Bar(x-1,4,5,Aqua);Bar(x-1,5,5,Deep);
                Bar(x-1,19,5,Umber);Bar(x,18,3,Straw);
            }
        }

        // These are exposed scraps on a cord. Leave air between rags
        // and no pool of blue under the line. Only intact supports can
        // carry the much larger red and indigo shelters.
        void BrokenCord(int wear,int joins)
        {
            bool left=(joins&1)!=0,right=(joins&2)!=0;
            int line=wear==1 ? 13 : wear==2 ? 15 : 9;
            // Salt-stiffened cloth has split at one fastening. On the
            // lower line the lee spar has snapped almost at the ground.
            int head=wear==2?7:3,tail=wear==2?15:wear==1?9:5;
            int lo=left?0:2,hi=right?15:13;
            for(int x=lo;x<=hi;x++)
            {
                int y=line;
                if(!left)y-=Math.Max(0,13-x)*(line-head)/11;
                if(!right)y-=Math.Max(0,x-2)*(line-tail)/11;
                // The exposed spans have only a thread and a few leavings.
                int length=0;
                if(!left && x<12) length=wear==2 ? (x<8?9:5)-(x+1)%3 :
                    wear==1 ? (x<7?9:4)-(x+2)%3 : 8-x/3;
                if(!right && x>7) length=wear==2 ? (x==9?4:2) : wear==1 ? x-6 : 6-(x*3)%4;
                if(left&&right)
                {
                    if(x>=3 && x<=11) y+=wear==3 ? 2:1;
                    length=wear switch
                    {
                        1 => x>=9 && x<=13 ? (x==10?6:3) : x==2?3:0,
                        2 => x>=4 && x<=7 ? (x==6?4:2) : 0,
                        _ => x>=2 && x<=10 ? (x<7?7:5)-(x*3)%4 : 0
                    };
                }
                length=Math.Min(length,20-y);
                if(length>1)
                {
                    Box(x,y,1,length,Ink);
                    Box(x,y+1,1,length-2,wear==1 ? 0xa45941 : wear==2 ? 0xa66148 : 0xb5553a);
                    if(length>=5) Dot(x,y+2,wear==1 ? 0xe6ad74 : 0xff9650);
                    if(length>=7 && x%3==1) Dot(x,y+length-2,Straw);
                }
                Dot(x,y,Ink);Dot(x,y-1,wear==2 ? 0xc98e5e : 0xeeb877);
            }
            for(int k=0;k<2;k++)
            {
                if(k==0 ? left : right)continue;
                int x=k==0 ? lo : hi;
                int y=k==0 ? head : tail;
                int height=Math.Max(1,y-2);
                Box(x-1,height,3,21-height,Ink);
                Box(x,height+1,1,19-height,0xab6244);
                Bar(x-1,height,2,0xc88754);Dot(x-1,height,Straw);
                Bar(x-2,y,5,k==0?Aqua:Straw);
                Bar(x-2,y+1,5,k==0?Deep:Umber);
                Bar(x-2,20,6,Umber,171);Bar(x-1,21,5,Umber,74);
                if(wear==2 || k==1)Bar(x-2,19,4,0xd99758);
                if(wear==2 && k==1) { Dot(x-1,height-1,Ink); Dot(x+1,height-2,Umber); }
            }
        }

        void Signs(int v)
        {
            Start(Cairn+v);Foot();
            if (openFlats) { Forms.WayCairn(v); Stamp(); }
            else OldMarker(v);

            OtherSigns(v);
        }

        void OldMarker(int v)
        {
            for(int i=0;i<3;i++)
            {
                int l=1+i*2,h=17-i*4+(i==1?v%2:0);
                Box(l,h,16-2*l,5,Ink);Box(l+1,h,14-2*l,3,0x80574d);
                Bar(l+1,h,13-2*l,0xf0be7d);Dot(l+2,h+1,Straw);
            }
            Box(7,2,2,8,Ink);Bar(6,2,5,Umber);
            Box(9,3,5,4,0x324251);Bar(9,3,5,v==2?Straw:Aqua);Bar(10,4,4,v==2?Terra:0x318081);
            Dot(13,6,Chalk);Bar(12,7,3,Deep);
        }

        void OtherSigns(int v)
        {
            Start(FireRing+v);Foot();
            for(int i=-4;i<=4;i++)Bar(2+Math.Abs(i)/2,14+i,12-Math.Abs(i),0x583d3b);
            for(int i=0;i<10;i++)
            {
                int x=6+(int)Math.Round(6*Math.Cos(i*.628)),y=13+(int)Math.Round(4*Math.Sin(i*.628));
                Box(x,y,3,3,Umber);Bar(x,y,2,0xc49969);Dot(x+1,y+1,0x846450);
            }
            Bar(6,15,4,0x251f28);Bar(8,13,2,0xac8f78);Dot(7,14,0xd6bf94);

            Start(Peg+v);Foot();
            Box(4,16,9,5,Umber);Bar(4,16,8,Honey);Bar(5,17,5,Terra);
            Box(6,4+v,3,15-v,Ink);Box(7,5+v,1,12-v,0xb56c43);
            Bar(5,7,7,Chalk);Bar(6,8,6,0xd59a61);Bar(8,9,5,0x854345);
            Box(10,9,3,6-v,0x9d4238);Box(11,10,1,5-v,0xe35c41);Dot(13,15-v,Straw);

            Start(Sorting+v);Foot();
            Box(1,9,14,11,Umber);Box(2,10,12,7,0xd08f63);
            Box(3,11,10,4,0x945c47);Bar(2,9,12,Chalk);Bar(2,17,12,Straw);
            for(int i=0;i<6;i++)Dot(3+N(10),11+N(4),0xcbad87);

            Start(Shards+v);Foot();
            for(int i=0;i<4;i++)
            {
                int x=2+N(10),y=10+N(9);
                Bar(x,y+1,4,Umber);Bar(x,y,3,Deep);Bar(x,y-1,2,Aqua);Dot(x+2,y-1,Chalk);
            }

            Start(Waypost+v);Foot();Box(6,3,4,18,Ink);Box(7,4,1,16,Honey);
            Box(1,5,14,7,Ink);Box(2,6,12,4,0xa15e3c);
            Bar(2,6,12,Straw);Bar(4,8,7,Umber);Bar(4,9,4,Umber);
            Bar(6,12,6,Aqua);Bar(7,13,6,Deep);Box(10,14,2,4,0x216368);
            Bar(3,20,10,0x614039);

            Start(Column+v);Foot();
            if(openFlats) { Forms.Fragment(v); Stamp(); return; }
            Box(1,16,14,6,Ink);Box(2,16,12,4,0x94644f);
            Box(3,9,10,8,Umber);Box(4,9,5,8,Terra);Box(4,11,2,6,Honey);
            Bar(3,9,10,Straw);Bar(3,10,6,0xd4955a);Bar(2,17,12,Straw);
            Box(4,6,4,4,Honey);Bar(4,6,4,Chalk);Dot(10,12,Ink);
        }
    }
}

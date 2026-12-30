using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // The same day/night atlas, palette blending, lifetime and collision rules
    // as the canopy. Only visible moving subjects request animation frames.
    internal sealed partial class PeatWorksPalette
    {
        internal const int ColumnForms=4, PulseFrames=8, SpringFrames=6;
        internal const int Pillar=FloorEnd, ColdPillar=Pillar+ColumnForms*PulseFrames,
            SplitPillar=ColdPillar+ColumnForms, Seep=SplitPillar+ColumnForms,
            QuietSeep=Seep+SpringFrames, LivingSign=QuietSeep+1, RedFruit=LivingSign+1,
            Sundew=RedFruit+4, RaisedBed=Sundew+3*4, Pocket=RaisedBed+4*8,
            WetRim=Pocket+4, Plot=WetRim+1, Wick=Plot+2,
            Fold=Wick+3, FormationEnd=Fold+3;

        internal const int BloomCup=VergeEnd, KindlingTuft=BloomCup+9, WallPlantEnd=KindlingTuft+8;

        internal const int AllotWell=WallPlantEnd, AllotNotice=AllotWell+6, AllotGate=AllotNotice+1,
            AllotClay=AllotGate+3, AllotWood=AllotClay+6, AllotCord=AllotWood+5,
            AllotCloth=AllotCord+1, AllotEnd=AllotCloth+4;

        internal const int CairnFloor=AllotEnd, CairnLip=CairnFloor+36, CairnEnd=CairnLip+96;
        internal const int WovenFigure=CairnEnd, DollEnd=WovenFigure+2;

        private Tile GroveMotion(int slot,int poses,float frequency)
        {
            var subject=ScriptableObject.CreateInstance<SeasonalStandTile>();
            var frames=new Sprite[poses];
            for(int i=0;i<poses;i++) frames[i]=Frame(slot+i);
            subject.breeze=frames;
            subject.speed=frequency;
            return subject;
        }

        private sealed partial class Painter
        {
            // A fleshy cup with a warm pore under a split crown. Work
            // back to front so the smaller buds can overlap the stem.
            void DrawWallPlants()
            {
                int rind=dusk?0x1b1229:0x3b182d, stem=dusk?0x66415e:0xad6c64;
                int flesh=dusk?0x874269:0xc45168, lit=dusk?0xc57075:0xf88469;
                int pore=dusk?0xf8af72:0xffda87, lip=dusk?0x47203f:0x822e4d;
                for(int v=0;v<3;v++)
                for(int damage=0;damage<3;damage++)
                {
                    Start(BloomCup+3*damage+v,v);
                    Span(2,21,13,Ink,112);
                    Span(4,22,9,Ink,68);
                    void Cup(int x,int y,int r,bool split)
                    {
                        for(int k=y;k<=20;k++)
                        {
                            int j=x+(20-k)/5;
                            Span(j-1,k,3,rind); Dot(j,k,stem);
                        }
                        Span(x-r+1,y+2,2*r-1,rind);
                        Span(x-r,y+1,2*r+1,rind);
                        Span(x-r,y,2*r+1,rind);
                        Span(x-r+1,y-1,2*r-1,rind);
                        Span(x-r+1,y,2*r-1,flesh);
                        Span(x-r+1,y+1,2*r-1,lip);
                        Dot(x-r+1,y,lit);
                        Dot(x+1,y+1,pore);
                        if(split) { Dot(x,y,rind);Dot(x-1,y-1,stem);return; }
                        Span(x-r+2,y-2,2*r-3,rind);
                        Span(x-r+2,y-1,2*r-3,lit);
                        Dot(x-1,y-1,pore);
                        if(r>3) { Span(x-1,y,3,lip);Dot(x+2,y,pore); }
                    }
                    int lean=v-1;
                    if(damage<2) Cup(7+lean,8+v+damage*3,5-damage,damage==1);
                    else { Span(6,14,4,rind);Span(7,15,2,stem);Span(7,16,2,rind); }
                    Cup(4,15+lean,3,damage==2);
                    Cup(11,14-lean+damage,4,damage!=0);
                    if(damage<2) Cup(8-lean,18,3,false);
                    else { Dot(7,21,flesh);Span(10,20,2,lit); }
                }

                // Broken straw, curling seed heads and a dark tangled foot.
                int bark=dusk?0x211e28:0x4b3023, straw=dusk?0x80604e:0xbf8141;
                int oat=dusk?0xb89b6a:0xf1c976, dry=dusk?0x493941:0x84502e;
                for(int v=0;v<4;v++)
                for(int cut=0;cut<2;cut++)
                {
                    Start(KindlingTuft+4*cut+v,v);
                    Span(2,20,12,Ink,112);Span(4,21,7,Ink,82);
                    for(int i=0;i<7;i++)
                    {
                        int root=5+i, bend=i-3, height=5+(v*3+i*5)%8;
                        if(cut!=0)height=3+(v+i*2)%4;
                        int tip=root;
                        for(int h=0;h<height;h++)
                        {
                            tip=root+bend*h/height;
                            Span(tip-1,19-h,3,bark);
                            Dot(tip,19-h,h%4==0?dry:straw);
                            if(h==height/2)Dot(tip+(i<3?-1:1),18-h,straw);
                        }
                        if((i+v)%2==0)Span(tip-1,19-height,2,oat);
                    }
                    Span(4,19,6,dry);Span(8,18,5,straw);
                    Dot(6,18,oat);Dot(10,20,bark);
                }
            }

            // Hand-sized rushes. The arm runs west into the live column only
            // when both objects are disclosed. No marker or extra ground tint.
            void DrawFigure()
            {
                int straw=dusk?0xb7946a:0xe9bd6e, end=dusk?0xdab790:0xffe39a;
                int reed=dusk?0x60404a:0x975334, thread=dusk?0x963c46:0xcc4934;
                for(int held=0;held<2;held++)
                {
                    Start(WovenFigure+held,124);
                    Span(2,20,9,Ink,105);
                    for(int side=0;side<2;side++)
                    {
                        int x=4+3*side;
                        Rect(x-1,16,4,4,Ink);
                        Rect(x,17,2,2,reed);Dot(x,18,straw);
                    }
                    Rect(3,12,7,6,Ink);Rect(4,13,5,4,reed);
                    Rect(5,13,2,4,straw);Span(4,15,5,thread);Dot(7,16,end);
                    Rect(9,13,3,4,Ink);Span(9,14,2,straw);Dot(10,15,reed);
                    if(held==1)
                    {
                        Rect(0,12,5,3,Ink);Span(0,13,5,straw);
                        Dot(0,12,0x8db95d);Dot(1,13,0x86a657);Dot(2,14,reed);
                    }
                    else { Rect(1,13,3,4,Ink);Span(2,14,2,straw);Dot(2,15,reed); }
                    Rect(3,9,7,3,Ink);Rect(4,8,5,5,Ink);
                    Rect(4,10,5,1,straw);Span(5,9,3,end);Span(5,11,3,reed);
                    Dot(6,11,straw);Span(5,12,3,thread);
                }
            }

            // Three natural stone surfaces. Keep these flat. Only the solid
            // lip casts a shadow or has a visible face. The regular courses
            // in the Cathedral share their joints with the next stone.
            void DrawCairn()
            {
                for(int site=0;site<3;site++)
                {
                    bool nave=site==0,root=site==1;
                    int baseRock=nave ? (dusk?0x625244:0xa78961) :
                        root ? (dusk?0x474151:0x727064) : (dusk?0x40454c:0x858572);
                    int seam=Stipple(baseRock,Ink,8), worn=Stipple(baseRock,0xf1eab9,dusk?2:4);
                    int gold=nave ? 0xf1bc69 : root ? 0xcb844a : 0xe1c28e;
                    int thread=Stipple(baseRock,gold,10);
                    for(int v=0;v<12;v++)
                    {
                        Start(CairnFloor+site*12+v,721+v*31+site);
                        Rect(0,0,W,H,baseRock);
                        for(int j=0;j<34;j++)
                            Span(N(W),N(H),1+N(3),Stipple(baseRock,j%2==0?worn:seam,4+N(10)));
                        if(nave)
                        {
                            for(int y=0;y<H;y+=12)
                            {
                                int joint=y==0 ? 4:12;
                                for(int x=0;x<W;x++)
                                {
                                    if(N(10)!=0)Dot(x,y,seam);
                                    if(N(4)!=0)Dot(x,y+1,worn);
                                }
                                for(int k=y+1;k<y+12;k++)
                                {
                                    if(N(8)!=0)Dot(joint,k,seam);
                                    if(N(3)!=0)Dot(joint+1,k,worn);
                                }
                                if(v%4==1)Span(joint+2,y+2,2,thread);
                            }
                        }
                        else if(root && v%3!=0)
                        {
                            int x=2+N(6),y=6+N(7);
                            for(int j=0;j<8;j++)
                            {
                                if(N(3)==0)y+=v%2==0 ? 1:-1;
                                Dot(x+j,y,seam);
                                if(j>1 && j<6)Dot(x+j,y-1,thread);
                                if(j==4)Stroke(x+j,y,x+j-2,y+3,seam);
                            }
                        }
                        else if(!root)
                        {
                            // Shale fans and gravel at Ginmere. Dry silt
                            // leaves short banks of horizontal flakes.
                            int x=2+N(5),y=4+N(12);
                            for(int j=0;j<3;j++)
                            {
                                int px=x+N(4);
                                Span(px,y,2+N(4),j==0 ? thread:worn);
                                Span(px+1,y+1,2+N(3),seam);
                                y+=2;
                            }
                        }
                    }
                    for(int form=0;form<2;form++)
                    for(int mask=0;mask<16;mask++)
                    {
                        Start(CairnLip+site*32+16*form+mask,234+site*80+form*7+mask);
                        Escarpment(mask,form+site);
                        // The cut face catches the same pigment as the floor.
                        // Keep the lower contour and all four joins intact.
                        if ((mask&4)==0)
                        {
                            int a=form==0 ? 4 : 9;
                            if(nave)
                            {
                                Stroke(a+1,12,a+1,18,Ink);
                                Stroke(a,11,a,17,Stipple(seam,thread,6));
                                Span(a-2,12,4,thread);
                                Dot(a-1,13,worn);
                            }
                            else if(root)
                            {
                                Stroke(a-1,10,a+2,13,wood[1],2);
                                Stroke(a+2,13,a,18,wood[1]);
                                Stroke(a+2,13,a+4,16,wood[2]);
                                Stroke(a,10,a+2,12,thread);
                            }
                            else
                            {
                                Span(a-3,12,7,seam);
                                Span(a-2,12,4,thread);
                                Span(a-3,13,3,worn);
                                Span(a+1,16,4,seam);
                                Span(a,15,4,thread);
                            }
                        }
                        // The same fault line emerges through ochre scale,
                        // woody fingers or tufts of faded sedge.
                        if((mask&1)==0)
                        {
                            int x=form==0?4:9;
                            if(nave)
                            {
                                Span(x,6,5,thread);Span(x+1,5,3,worn);
                                Dot(x,5,gold);Span(x-2,8,2,thread);
                            }
                            else if(root)
                            {
                                Stroke(x,4,x+3,9,wood[1]);Stroke(x+3,9,x-1,15,wood[1]);
                                Stroke(x+2,7,x+2,10,thread);Stroke(x+2,10,x+5,14,wood[2]);
                                Dot(x+1,12,thread);
                            }
                            else
                            {
                                Stroke(x,7,x-3,4,0x2e644a);Stroke(x,7,x+2,1,0x275343);
                                Stroke(x,7,x-1,2,thread);Stroke(x+1,7,x+4,4,thread);
                                Dot(x+2,4,worn);
                            }
                        }
                    }
                }
            }

            void DrawAllotment()
            {
                int shade=dusk?0x261923:0x442922,wood=dusk?0x5b3b32:0x97542f;
                int end=dusk?0x966445:0xd7964c,rope=dusk?0xc99264:0xffd47c;
                int edge=dusk?0x454257:0x73604e,rock=dusk?0x716881:0xbda17b;
                int cap=dusk?0xafa7ab:0xf3d6a2,black=dusk?0x0d1120:0x241a1d;
                int wash=dusk?0x196073:0x197987,foam=dusk?0x7acae0:0x94edd9;
                int soil=dusk?0x693330:0xae5032,red=dusk?0xa15544:0xe08452;
                void Foot(int index)
                {
                    Start(index,0);
                    Span(1,21,14,Ink,86);Span(4,22,9,Ink,64);
                }
                void Stake(int x,int y)
                {
                    Rect(x,y,3,22-y,black);Rect(x+1,y+1,1,20-y,wood);
                    Dot(x+1,y+1,rope);Dot(x+1,y+2,end);
                }
                for(int well=0;well<2;well++)
                for(int state=0;state<3;state++)
                {
                    Foot(AllotWell+well*3+state);
                    Rect(1,12,14,8,black);Rect(3,10,10,12,black);
                    Rect(2,12,12,7,edge);Rect(4,11,8,10,rock);
                    Span(3,18,10,shade);Span(3,19,2,edge);Span(9,19,4,edge);
                    Span(4,11,8,cap);Rect(3,12,10,4,black);
                    if(state==1) { Span(4,14,8,wash);Span(5,14,3,foam); }
                    Span(3,16,10,rock);Span(4,16,7,cap);
                    for(int i=0;i<3;i++) {Dot(4+4*i,17,edge);Dot(5+3*i,20,edge);}
                    if(well==0)
                    {
                        // Wide clay collar. The split runs through both courses.
                        Span(2,15,2,cap);Span(12,15,2,cap);
                        for(int i=0;i<5;i++)
                        {
                            int x=6+(i+1)/2;
                            Dot(x,16+i,state==0?black:soil);
                            Dot(x+1,16+i,state==0?edge:red);
                        }
                        if(state==0) {Span(5,16,3,black);Span(4,21,2,red);}
                    }
                    else
                    {
                        Stake(1,5);Stake(12,5);Rect(0,4,16,4,black);
                        Span(1,5,14,end);Span(1,6,14,wood);Rect(6,4,4,4,rope);
                        Dot(7,5,wood);Dot(8,6,wood);
                        Rect(7,8,1,state==0?2:6,rope);
                        if(state==0){Dot(6,9,end);Dot(8,10,rope);Span(10,19,4,end);}
                        else {Rect(6,11,4,4,shade);Span(6,12,4,end);Span(6,14,4,rock);}
                    }
                }
                Foot(AllotNotice);
                Stake(7,9);
                Rect(1,6,14,12,black);Rect(2,7,12,10,wood);
                Span(2,7,12,end);Span(2,12,12,shade);
                Rect(4,8,8,8,cap);Span(6,10,4,shade);Span(5,12,5,edge);
                Span(5,14,3,edge);Dot(7,8,black);Rect(10,14,2,2,soil);
                for(int state=0;state<3;state++)
                {
                    Foot(AllotGate+state);
                    Stake(0,7);Stake(13,7);
                    int length=state==2?3:10;
                    for(int x=3;x<3+length;x++)
                    {
                        int dip=state==0?(x-3)/2:0;
                        for(int y=9;y<=16;y+=6)
                        {
                            Rect(x,y+dip,1,4,black);Dot(x,y+dip+1,end);Dot(x,y+dip+2,wood);
                        }
                        if(x%3==0) {Rect(x,9+dip,1,9,shade);Dot(x,10+dip,cap);}
                        if(state==1) Dot(x,17-(x-3)*6/9,end);
                    }
                }
                // Loose spoil sits higher than the exposed seam. A spent
                // bank has only the shovel mark. Wet clay catches the sky.
                for(int state=0;state<6;state++)
                {
                    Foot(AllotClay+state);
                    bool wet=state==3;
                    Span(1,19,14,shade);Span(3,20,9,shade);
                    if(state==5) {Span(4,18,8,edge);Span(5,19,6,soil);continue;}
                    int h=state==1?6:state==2?2:4;
                    for(int i=0;i<h;i++)
                    {
                        int x=1+i+(i&1);
                        Span(x,18-i,15-x-i,soil);
                        Span(x,18-i,3,red);
                        if(i%2==0) Span(x+4,18-i,2,shade);
                    }
                    if(state==0){Span(1,16,13,end);Span(3,15,8,red);Span(6,18,6,red);}
                    if(state==1){Span(6,12,4,red);Dot(5,15,cap);Dot(10,17,rock);Dot(12,14,end);}
                    if(wet){Span(4,19,9,wash);Span(6,19,3,foam);Dot(10,15,foam);}
                    if(state==4){Span(8,19,3,wash);Dot(6,17,cap);}
                }
                for(int state=0;state<5;state++)
                {
                    Foot(AllotWood+state);
                    if(state==4){Span(4,18,3,shade);Span(9,19,3,wood);continue;}
                    for(int k=0;k<(state==0?3:2);k++)
                    for(int i=0;i<(state==0?12:9);i++)
                    {
                        int x=2+i+k%2,y=17-k*3+(k==1?i/6:-i/6);
                        Rect(x,y,1,4,black);Dot(x,y+1,i<2?cap:end);Dot(x,y+2,wood);
                    }
                    if(state==2 || state==3) {Span(3,20,state==2?9:5,wash);Dot(6,20,foam);}
                }
                Foot(AllotCord);
                Rect(3,13,10,7,shade);Rect(4,12,8,9,shade);
                for(int i=4;i<=11;i+=2){Rect(i,13,1,7,end);Dot(i,14,rope);Dot(i,18,wood);}
                Span(3,16,10,black);Span(4,17,8,rope);Span(12,19,3,end);
                for(int state=0;state<4;state++)
                {
                    Foot(AllotCloth+state);
                    Stake(1,7);Stake(12,7);
                    for(int x=0;x<16;x++)
                    {
                        int y=6+(7-System.Math.Min(x,15-x))/3;
                        Rect(x,y,1,7,black);
                        Rect(x,y+1,1,4,x%4==0?cap:state==1?wash:rock);
                        Dot(x,y+5,x%4==0?rock:edge);
                    }
                    if(state==1){Rect(7,13,1,5,foam);Span(5,19,6,wash);Span(6,19,2,foam);}
                    if(state==2){Dot(4,16,wash);Dot(11,18,wash);}
                    if(state==3){Span(4,17,8,shade);Span(5,16,5,end);Dot(9,15,rope);}
                }
            }

            private void DrawFormation()
            {
                DrawWallPlants();
                DrawAllotment();
                DrawCairn();
                DrawFigure();
                for(int v=0;v<ColumnForms;v++)
                {
                    for(int i=0;i<PulseFrames;i++)
                    {
                        Start(Pillar+v*PulseFrames+i,v);
                        LivingColumn(v,(i+2*v)%PulseFrames);
                    }
                    Start(ColdPillar+v,v);
                    LivingColumn(v,-1);
                    Start(SplitPillar+v,v);
                    LivingColumn(v,-1,true);
                }
                for(int i=0;i<=SpringFrames;i++)
                {
                    Start(Seep+i,0);
                    FilamentPool(i);
                }
                Start(LivingSign,0);
                GrownBoard();
                for(int v=0;v<4;v++)
                {
                    Start(RedFruit+v,v);
                    RedLobes(v);
                    for(int i=0;i<3;i++)
                    {
                        Start(Sundew+3*v+i,v);
                        WineSpoons(v,i);
                    }
                }
                for(int mask=0;mask<4;mask++)
                {
                    for(int v=0;v<8;v++)
                    {
                        Start(RaisedBed+mask*8+v,11+v);
                        ReturnedSoil(mask,v);
                    }
                    Start(Pocket+mask,13);
                    ReturnedSoil(mask,2);
                    LeatherPouch();
                }
                Start(WetRim,23);
                SeepBank();
                for(int stage=0;stage<3;stage++)
                {
                    Start(Wick+stage,stage);
                    GroveCrop(stage,true);
                    Start(Fold+stage,stage);
                    GroveCrop(stage,false);
                }
                for(int i=0;i<=1;i++)
                {
                    Start(Plot+i,17);
                    PlantingPocket(i==1);
                }
            }

            // A hollow fluted trunk. A bead of light climbs one forked vein.
            // The roots, profile and dark gaps stay still as the pulse passes.
            private void LivingColumn(int v,int pulse,bool torn=false)
            {
                int bark=dusk?0x625573:0x776579, rim=dusk?0x9e94a4:0xc3b798;
                int face=dusk?0x938095:0xba9b93, lip=dusk?0xcac6bc:0xeee1b7;
                int soft=dusk?0x9eaab2:0xd3cfaa, low=dusk?0x36324d:0x504255;
                int vein=dusk?0xa46fcc:0x955c9e;
                int axis=v==1 ? 6 : v==2 ? 9 : 7;
                int tip=torn?8+v%3:v==0?1:v==1?3:v==2?2:5;
                int split=v==1 || v==3 ? 1 : -1;
                Shadow();
                for(int y=tip;y<=21;y++)
                {
                    int h=y-tip;
                    int cx=axis+(y>15?7-axis:y>9?split:0);
                    int half=h==0?1:h==1?2:y>=19?6:y>15?4:3;
                    if(!torn && v==1 && h>=6 && h<=10) half--;
                    if(!torn && v==3 && h>=3 && h<=10) half++;
                    if(!torn && v==2 && y<9)cx++;
                    int l=cx-half,r=cx+half;
                    Span(l-1,y,2*half+3,Ink);
                    if(h==0)continue;
                    Span(l,y,2*half+1,low);
                    Span(l,y,2*half,bark);
                    Span(l,y,half+1,face);
                    Dot(l,y,rim);
                    if(y<=15) Dot(l+1,y,soft);
                    if(h<=3) Span(l+1,y,half+1,lip);
                    if(y>13)
                    {
                        int root=(y-12)/2;
                        Span(cx-root,y,2,low);
                        Dot(cx-root,y,rim);
                        Dot(cx+root,y,face);
                    }
                }
                for(int branch=-1;branch<=1;branch+=2)
                {
                    Stroke(7+branch*2,14,7+branch*6,21,low,2);
                    Stroke(7+branch*2,15,7+branch*6,21,rim);
                    Stroke(7+branch*6,21,7+branch*7,22,bark);
                    Dot(6+branch*6,22,low);
                }
                Stroke(axis+split,12,axis+split*4,8,low,2);
                Stroke(axis+split,12,axis+split*4,8,vein);
                Stroke(7,17,11,13,vein);
                int glint=19-2*pulse;
                for(int y=tip+2;y<=19;y++)
                {
                    int x=axis+(y>16?7-axis:y>10?split:0)+(y%8<4?0:1);
                    int d=pulse<0?20:Mathf.Abs(y-glint);
                    Dot(x+1,y,d<3?0x85dac3:low);
                    Dot(x,y,d==0?0xf5ffcb:d==1?0x95ffcb:d==2?0x5cbdaf:vein);
                    if(d==0) Dot(x-1,y,0x9eedc8);
                }
                if(torn)
                {
                    Stroke(axis-3,tip-3,axis-2,tip+2,Ink,2);
                    Stroke(axis+3,tip-1,axis+2,tip+2,Ink,2);
                    Stroke(axis-2,tip,axis,tip+3,0x9b4055,2);
                    Stroke(axis,tip+3,axis+2,tip+1,0xe49578);
                }
                else
                {
                    // Folds, forks and spurs interrupt the vertical silhouette.
                    Stroke(axis-2,tip+6,axis-1,tip+1,soft);
                    Stroke(axis-1,tip+3,axis+1,tip,lip);
                    if(v==1 || v==3)
                    {
                        int x=v==1?12:3, y=v==1?4:1;
                        Stroke(axis-1,13,x-2,y,Ink,5);
                        Stroke(axis,13,x-1,y+1,bark,3);
                        Stroke(axis,12,x-1,y+1,soft);
                        Stroke(axis+1,12,x,y+1,vein);
                        Dot(x,y+1,lip);
                    }
                    if(v==2 || v==3)
                    {
                        int x=v==2?3:12;
                        Stroke(7,18,x-2,10,Ink,5);
                        Stroke(7,17,x-1,11,bark,3);
                        Stroke(7,16,x-1,11,soft);
                        Stroke(8,16,x,11,vein);
                        Dot(x,11,lip);
                    }
                }
            }

            // The water authority supplies the bank mask. Only a one-cell
            // spring with all four disclosed banks gets this damp margin.
            private void SeepBank()
            {
                MossCarpet(40);
                for(int y=3;y<=22;y++)
                {
                    int k=Mathf.Abs(y-13);
                    int inset=k>=9?5:k>=7?3:k>=5?2:1;
                    Span(inset-1,y,18-inset*2,dusk?0x2e3c36:0x3b5134);
                    Span(inset,y,16-inset*2,0x1d5357);
                    if(k<=8) Span(inset+1,y,14-inset*2,0x1e6c74);
                }
                Span(4,6,3,0x678671);
                Span(9,4,2,0x6ca4a1);
                Dot(2,16,0x6b875f);
            }

            // Only the usable source bubbles. The exhausted well still stands
            // over permanent, shallow water and keeps its bleached strands.
            private void FilamentPool(int phase)
            {
                bool fresh=phase<SpringFrames;
                int fringe=dusk?0x89999a:0xb5c4af, root=dusk?0x475975:0x60776f;
                int edge=dusk?0xb3ddd0:0xe2e5b7;
                int deep=fresh?0x155376:0x173e4c;
                for(int y=6;y<=21;y++)
                {
                    int k=Mathf.Abs(14-y);
                    int inset=k>=7?5:k>=5?3:k>=3?2:1;
                    Span(inset,y,16-inset*2,0x132a36);
                    if(k<8) Span(inset+1,y,14-inset*2,k>=6?root:deep);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    int x=side<0?2:13;
                    Stroke(x,16,x+side,11,root,2);
                    Stroke(x+side,12,x-side,8,fringe);
                    Stroke(x-side,8,x,5,root);
                    Dot(x-side,7,edge);
                    Stroke(x-side,8,side<0?6:9,7,fringe);
                    Stroke(x,15,x-side*2,18,fringe,2);
                    Stroke(x,15,x-side*2,18,edge);
                    Stroke(x-side*2,18,x-side,22,root);
                    Stroke(x-side*2,19,x-side*4,21,fringe);
                    Dot(x-side*2,20,edge);
                    Stroke(x-side,18,x+side,19,root);
                    Dot(x,18,edge);
                }
                Span(5,18,6,root);
                Span(6,18,3,fringe);
                Span(4,10,8,fresh ? 0x167185:0x285464);
                Span(5,15,6,fresh ? 0x1f95a1:0x336679);
                if(!fresh)
                {
                    Span(5,13,3,0x5c8592);
                    Span(8,16,3,0x5c8592);
                    return;
                }
                int r=phase<4 ? phase+1:4;
                Span(8-r,13-r/2,r+1,0x58ccc4);
                Span(7,14+r/2,r+1,phase==5?0x3e9aaf:0x85f4d4);
                Dot(7-r,14,0x50bcc9);Dot(8+r,14,0x50bcc9);
                if(phase<5)
                {
                    int y=12-2*phase;
                    Dot(7,y+1,0x349cb4);Dot(7,y,0xdcfff0);
                    Dot(8,y,0x70cae0);
                }
                Dot(10,8+phase,0xb8fff0);
                Span(5,15,2,0xc3ffe7);
            }

            private void GrownBoard()
            {
                int wood=dusk?0x6c4432:0x875036, amber=dusk?0xab7447:0xc88d4f;
                int grain=dusk?0xceaf71:0xf5d98d;
                Shadow();
                Stroke(7,11,6,20,Ink,4);
                Stroke(8,12,7,20,amber,2);
                Stroke(8,13,9,19,wood);
                Stroke(7,18,3,21,wood,2);Stroke(7,18,4,20,amber);
                Stroke(8,17,11,21,wood,2);Stroke(8,19,11,21,amber);
                Rect(0,5,16,9,Ink);
                Rect(1,4,13,11,Ink);
                Rect(1,6,14,7,wood);
                Span(2,5,11,amber);Span(2,12,12,0x523341);
                Stroke(2,12,2,5,amber);
                Stroke(3,8,6,7,grain);
                Span(8,7,4,grain);
                Stroke(4,10,11,9,amber);
                Span(7,10,5,grain);
                Stroke(1,10,3,4,0x567233);
                Stroke(3,5,7,3,0x799039);
                Stroke(5,3,3,1,0x9fbb54);
                Span(12,12,2,0xabbd56);Dot(14,11,0x97af49);
            }

            // Broad clustered red lobes for the harvestable. The snare has
            // narrow curling traps and pale drops, never round red fruit.
            private void RedLobes(int v)
            {
                Shadow();
                int leaf=dusk?0x476c53:0x557644;
                for(int i=0;i<5;i++)
                {
                    int tip=1+i*3, high=12+N(6);
                    Stroke(7,21,tip,high,Ink,2);
                    Stroke(7,20,tip,high+1,leaf,2);
                    Stroke(6,20,tip,high+3,0x324335);
                    Dot(tip,high,0xa1ad5c);
                }
                Lobe(5,12+v%2*2);
                Lobe(10,11+(v==1?3:0));
                Lobe(7+v%3,16);
                if(v==3) Lobe(6,8);
                void Lobe(int x,int y)
                {
                    Rect(x-2,y-2,5,6,Ink);
                    Rect(x-3,y-1,7,4,Ink);
                    Span(x-1,y-3,3,Ink);
                    Rect(x-2,y-1,5,3,0x8e2635);
                    Rect(x-1,y-2,3,5,0xbc2637);
                    Span(x-1,y-1,3,0xff603c);
                    Dot(x-2,y,0xde3d2b);Dot(x-1,y-1,0xffb258);
                    Span(x-1,y+2,3,0x671c39);
                }
            }

            private void WineSpoons(int v,int pose)
            {
                Shadow();
                Arm(2,12+(v&1)*2,-1,0);
                Arm(13,13-v%3,1,1);
                Arm(7+v%3,6+v%3,v%2==0?-1:1,2);
                Arm(4+v%2,16,-1,2);
                Arm(11,17,1,0);
                Span(6,20,4,0x912f55);
                Dot(7,19,0xe18772);
                void Arm(int x,int y,int dir,int order)
                {
                    int wine=dusk?0x833255:0x932947;
                    Stroke(6,21,x-1,y+2,Ink,4);
                    Stroke(7,20,x,y+1,wine,2);
                    Stroke(7,20,x,y+2,0xea586a);
                    Rect(x-2,y,5,4,Ink);
                    Rect(x-1,y-1,3,6,Ink);
                    Rect(x-1,y,3,4,wine);
                    Stroke(x,y+1,x+dir,y+3,0x4d1e40);
                    Dot(x-dir,y+2,0xe76775);
                    Dot(x+dir*2,y+1,0xfa9a85);
                    Dot(x,y-1,pose==order?0xd6fff4:0xffbb80);
                    Dot(x+dir,y,pose==order?0xffe6ba:0x9c4952);
                    if(pose==order)Dot(x-dir,y-2,0x9ff3dd);
                }
            }

            // Straight courses grew here on their own. Keep the bed low and
            // soft at the ends, with stretches of bare earth between finds.
            // A hard continuous rim reads as a wall, especially after dusk.
            private void ReturnedSoil(int mask,int v)
            {
                int left=(mask&1)!=0?0:1, right=(mask&2)!=0?15:14;
                int mud=dusk?0x4c3433:0x56392f, ash=dusk?0x795349:0x885741;
                int thread=dusk?0xaca382:0xb8b782, fern=dusk?0x586a39:0x717c3f;
                bool old=v==5 || v==7;
                int loam=old ? (dusk?0x262127:0x362727) : v is 2 or 3 or 6 ? 0x473439 : mud;
                for(int x=left;x<=right;x++)
                {
                    int k=Mathf.Min(x,15-x);
                    int drop=k<2?0:N(3)-1;
                    int taper=left>0 && x<6 ? 6-x : right<15 && x>9 ? x-9 : 0;
                    int crest=k<2 ? 0 : (x+v*3)%12<6 ? (old?1:2) : -1;
                    int top=11+drop+taper-crest;
                    int bottom=22+drop-taper;
                    for(int y=top;y<=bottom;y++)
                    {
                        // Every course joins the next through the same
                        // opaque strip of earth, even across decay stages.
                        bool rim=y==top || y==bottom;
                        int earth=rim ? 0x51432d : k==0 || y==top+1 || y==bottom-1 ? mud :
                            y<=top+4 && crest>0 ? ash : loam;
                        Dot(x,y,earth,(byte)(rim ? 126 : k==0 ? 255 : 235));
                    }
                    if(k>=2 && (x+3*v)%4==0)
                    {
                        Dot(x,top-1,0x655733);
                        Span(x,bottom-2,2,old ? 0x484124 : 0x795036);
                    }
                }
                for(int j=0;j<6;j++)
                {
                    int x=left+1+N(right-left-2), y=15+N(5);
                    Span(x,y,N(2)+1,N(2)==0?ash:0x3f2e2a);
                }
                switch(v)
                {
                    case 0: // Collapsed folds of russet sacking.
                        Span(3,13,6,0x713d33); Span(4,14,3,0x834831);
                        Span(4,12,4,0xaa6243); Span(5,11,3,0xc38151);
                        Span(8,17,4,0x4b302a); Dot(11,16,ash);
                        return;
                    case 2: // Disturbed soil and one or two new pale threads.
                        Span(8,13,5,0x775540);
                        Span(9,12,3,0xa57b52);
                        Stroke(8,17,10,15,0x95805e);
                        Dot(6,17,0xaf975c);
                        return;
                    case 5:
                    case 7:
                        Stroke(3,16,8,14,0x261e22,2);
                        Stroke(7,17,12,15,0x291f20,2);
                        Span(3,15,3,fern);
                        Stroke(5,15,6,17,0x405127);
                        if(v==5)
                        {
                            Stroke(9,15,10,11,fern,2);
                            Span(11,11,3,0x8a9848);
                            Dot(10,14,0xa6a667);
                        }
                        return;
                    case 1: // Buckled heel caught in the threads.
                        Rect(3,7,7,10,Ink);
                        Rect(4,13,10,5,Ink);
                        Rect(4,8,5,8,0x854d33);
                        Rect(5,13,7,3,0x9b5a35);
                        Span(5,8,4,0xe0a261);
                        Span(4,10,5,0x502f28);Dot(7,10,0xe1bb77);
                        Span(9,13,3,0xcc8451); Dot(12,14,0xb96e43);
                        Span(6,16,6,0x502f28);
                        break;
                    case 3: // The broken carapace lies on its side. Only
                            // the upper ribs remain above the soil.
                    case 6:
                        for (int rib=0;rib<(v==3?3:2);rib++)
                        {
                            int x=3+rib*3, y=(v==3?10:12)+Mathf.Abs(1-rib);
                            Span(x,y-1,3,0x302832);
                            Span(x,y,4,0x798067);
                            Span(x,y,2,0xbeae7d);
                            Stroke(x,y+1,x+1,15,0x302832);
                            Stroke(x+1,y+1,x+2,15,0x79795e);
                            Stroke(x+2,y+1,x+3,15,0x405a57);
                            Dot(x+1,16,0x423635);
                        }
                        Dot(13,14,ash); Dot(11,17,0xa38869);
                        break;
                    case 4: // Pale, frayed woven cloth.
                        for(int i=0;i<10;i++)
                        {
                            int tip=9+i/4;
                            Stroke(i+3,tip,i+2,tip+4,0x816953);
                            Dot(i+3,tip,thread); Dot(i+3,tip+1,0xa58d63);
                            if (i%3==1) Dot(i+3,tip+2,0x544139);
                            if(i%2==0)Stroke(i+2,tip+3,i+1,tip+6,thread);
                        }
                        break;
                    default:
                        Stroke(5,15,7,13,fern);
                        Span(7,13,3,0x495832);
                        break;
                }
                Stroke(3,18,7,15,0x9a9463);
                Stroke(6,18,8,17,thread);
                Dot(9,17,fern);
            }

            private void PlantingPocket(bool wet)
            {
                MossCarpet(40);
                int edge=wet?0x322932:0x523427;
                for(int y=7;y<23;y++)
                {
                    int inset=y==7 || y==22 ? 4 : y<10 || y>20 ? 2:1;
                    Span(inset,y,16-inset*2,edge);
                    if(y>7 && y<21)Span(inset+1,y,14-inset*2,wet?0x463438:0x795232);
                }
                for(int i=0;i<12;i++)
                    Span(3+N(8),10+N(11),1+N(2),N(2)==0?edge:wet?0x60504a:0x90613d);
                Span(3,17,3,wet?0x71969a:0xb5844c);
                Span(9,20,4,wet?0x567780:0xa27144);
                if(wet)Dot(5,17,0xb6dacf);
            }

            private void GroveCrop(int stage,bool wick)
            {
                Span(4,18,8,Ink,170);
                Span(5,19,5,Ink,118);
                if(stage==0)
                {
                    Rect(5,14,6,4,Ink);
                    Span(6,13,3,Ink);
                    Span(6,15,4,wick?0x9671ad:0xba8e3e);
                    Span(6,16,3,wick?0x734377:0x89612d);
                    Span(7,14,2,wick?0xe2bdff:0xffd681);
                    Dot(9,13,0x9abe61);
                }
                else if(wick)
                {
                    int y=stage==1?10:4;
                    Stem(7,y);
                    Stem(stage==1 ? 4:2,y+4);
                    Stem(stage==1 ? 10:13,y+2);
                    if(stage==2)
                    {
                        Stem(3,3);
                        Stem(12,12);
                        Stroke(8,16,9,7,0xc092dc);
                    }
                    void Stem(int x,int top)
                    {
                        Stroke(6,17,x-1,top+1,Ink,4);
                        Stroke(7,17,x,top+1,0x674575,2);
                        Stroke(7,15,x,top,stage==1?0x94ba79:0xcf7bd5);
                        Rect(x-2,top,5,3,Ink);
                        Span(x-1,top,3,stage==1?0xb2d573:0xeab2f5);
                        Span(x-1,top+1,3,stage==1?0x568554:0xaf56c6);
                        Dot(x,top-1,stage==1?0xdee8a7:0xffdfec);
                    }
                }
                else
                {
                    int y=stage==1?12:6;
                    Stroke(6,18,7,y+2,Ink,4);
                    Stroke(7,17,8,y+2,0xa4a954);
                    Frill(7,y,4);
                    if(stage==2) { Frill(4,10,3); Frill(11,11,3); }
                    Frill(8,14,3);
                    void Frill(int x,int top,int w)
                    {
                        for(int i=-w;i<=w;i++)
                        {
                            int b=top+Mathf.Abs(i)/2+(i&1);
                            Stroke(x+i,b-1,x+i,b+4,Ink);
                            Span(x+i,b,1,stage==1?0xb1c26a:0xe4d06d);
                            Dot(x+i,b+1,0x879937);
                            Dot(x+i,b+2,0x50672b);
                        }
                        if(stage==2)Dot(x+w-1,top+5,0xc2e875);
                    }
                }
            }

            private void LeatherPouch()
            {
                // A worn pocket with a stitched flap. No hint of the roll inside.
                Rect(3,8,10,11,Ink);
                Rect(2,11,12,7,Ink);
                Rect(5,6,6,4,Ink);
                Span(6,7,4,0xc7924a);
                Dot(5,8,0xeeac57);Dot(10,8,0xaf7034);
                Rect(4,9,8,8,0x8f4933);
                Rect(4,9,8,3,0xdf9446);
                Span(4,9,8,0xffc774);
                Span(5,12,6,0xbd6732);
                Span(6,13,4,0x512934);
                Span(7,13,2,0xffdc80);Span(7,14,2,0xbc8136);
                Stroke(4,13,4,16,0xdb8c4c);
                Span(5,17,5,0xab6332);
                Stroke(2,15,6,18,0x838347);
                Stroke(11,17,13,15,0xb1aa71);
                Dot(3,15,0xc8c48b);
            }
        }
    }
}

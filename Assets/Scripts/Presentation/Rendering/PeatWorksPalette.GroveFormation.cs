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

            private void DrawFormation()
            {
                DrawWallPlants();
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

            // Rows have a continuous dark underside with common pixels at
            // shared edges. Fragments vanish back into the ridges of soil.
            private void ReturnedSoil(int mask,int v)
            {
                int left=(mask&1)!=0?0:2, right=(mask&2)!=0?15:13;
                int mud=dusk?0x4c3433:0x56392f, ash=dusk?0x795349:0x885741;
                int thread=dusk?0xaca382:0xb8b782, fern=dusk?0x586a39:0x717c3f;
                for(int x=left;x<=right;x++)
                {
                    int k=Mathf.Min(x,15-x);
                    int drop=k<2?0:N(3)-1;
                    int bevel=(left>0 && x<=3 || right<15 && x>=12)?2:0;
                    // A spread of damp, disturbed soil rather than a thin,
                    // wall-like black edge. Joined tiles share both shoulders.
                    int top=11+drop+bevel;
                    int bottom=22+drop-bevel;
                    for(int y=top;y<=bottom;y++)
                    {
                        int earth = y==top || y==bottom ? 0x403729
                            : y==top+1 ? 0x443128 : y==bottom-1 ? 0x382a27
                            : y==top+2 && x%5!=0 ? ash : mud;
                        Dot(x,y,earth);
                    }
                    if(k<2) Dot(x,17,fern);
                    if(k>=2 && (x+3*v)%4==0)
                    {
                        Dot(x,top-1,0x453c2d);
                        Span(x,bottom-3,2,0x6e4631);
                    }
                }
                for(int j=0;j<13;j++)
                {
                    int x=left+1+N(right-left-2), y=15+N(5);
                    Span(x,y,N(2)+1,N(2)==0?ash:0x3f2e2a);
                }
                Stroke(2,17,6,16+v%2,fern);
                Stroke(10,18-v%2,13,17,fern);
                switch(v)
                {
                    case 1: // Buckled heel caught in the threads.
                        Rect(4,10,5,6,Ink);
                        Rect(4,14,9,4,Ink);
                        Rect(5,11,3,5,0x965936);
                        Span(5,15,6,0x945839);
                        Span(8,15,3,0xcb8656);Span(5,11,3,0xd59452);
                        Dot(7,13,0xcab272);
                        break;
                    case 3: // Half a curling shell.
                    case 6:
                        int x=v==3?6:9;
                        Span(x-3,15,7,0x302832);Span(x-2,14,5,0x426664);
                        Span(x-1,13,3,0x77937b);Dot(x,14,0x96b487);
                        Dot(x-2,15,0x6a846c);Dot(x+1,15,0x77937b);
                        break;
                    case 4: // Pale, frayed woven cloth.
                        for(int i=0;i<7;i++)
                        {
                            int tip=11+i/3;
                            Dot(i+4,tip,thread); Dot(i+4,tip+1,0x8a7557);
                            if(i%2==0)Stroke(i+4,tip+1,i+3,tip+4,thread);
                        }
                        break;
                    default:
                        Stroke(5,15,7,13,fern);
                        Span(7,13,3,0x495832);
                        break;
                }
                int root=4+v%7;
                Stroke(root-1,16,root+2,18,thread);
                Stroke(root+2,18,root+4,17,0x898355);
                Dot(root+1,19,fern);
                Dot(root+2,16,fern);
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

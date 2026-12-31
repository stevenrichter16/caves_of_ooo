using System;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        internal readonly bool Desert;
        int firstCloth=-32;
        bool stationSail;

        internal Vector4 Breeze(float time,Vector4 wind,bool wet)
        {
            int pose=0;
            if(firstCloth>=0 && condition>0)
            {
                // The same propagating front as the leaves and grains.
                // Sample once at the knot so all nine pieces stay registered.
                float x=peg.X*16+21, y=(Zone.Height-1-peg.Y)*24+42;
                float along=.025f*(x*wind.x+y*wind.y)+wind.w;
                float across=-x*wind.y+y*wind.x;
                float eddy=Mathf.Sin(.71f*time-.39f*along+.017f*across);
                float front=1.93f*time-along+.58f*eddy;
                float swell=.70f+.30f*Mathf.Sin(1.17f*time-.79f*along-.009f*across);
                int phase=Mathf.FloorToInt(front*(16/Mathf.PI))+7;
                pose=stationSail ? TradeWind.Pose(phase,swell*wind.z,wind.x) :
                    BeatingForms.FoldAt(phase,swell*wind.z);
            }
            int poses=stationSail ? TradeWind.Count : BeatingForms.Folds.Length;
            return new Vector4(firstCloth,pose*27,wet || stationSail ? 0 : 1,firstCloth+27*poses);
        }

        // Sprites belonging to the nine actual upper cells. The visible
        // surface under the cloth is copied from the local run, including its
        // joins. Losing the awning never changes the outline of the land.
        void IndigoTiles(Color32[] data)
        {
            var cloth=new BeatingForms(48,72);
            firstCloth=tiles.Count;
            for(int pose=0;pose<BeatingForms.Folds.Length;pose++)
            for(int k=0;k<27;k++)
            {
                int col=k%3, row=k/3%3;
                if(k%9==0)
                {
                    var fold=BeatingForms.Folds[pose];
                    cloth.Indigo(k/9,fold.tip,fold.belly);
                }
                var brush=new Painter(data,firstCloth+pose*27+k,frameHeight);
                if(Floor.TryGetValue((peg.X+col-1,peg.Y+1-row),out var deck))
                {
                    var rect=deck.sprite.rect;
                    int slot=(int)rect.x/W+Columns*((int)rect.y/frameHeight);
                    var bank=new Painter(data,slot,frameHeight);
                    brush.CopyFace(bank);
                    brush.Awning(cloth,col,row);
                    // Keep the actual shaded deck behind the pole and cloth.
                    // Unused outside the short clearance around moving feet.
                    if(pose==0 && k<9)
                    {
                        var below=new Painter(data,firstCloth+27*BeatingForms.Folds.Length+k,frameHeight);
                        below.CopyFace(bank);
                        below.Awning(null,col,row);
                    }
                }
                // Only the resting set needs Tile and Sprite instances.
                if(pose==0) clothTiles[k]=Frame();
            }
        }

        readonly partial struct Painter
        {
            // Three broad, pale tread tops. A dark return below each top
            // gives the flight its sideways direction even on the near face.
            // Split at the grid line so an undisclosed row stays untouched.
            internal void CutFlight(bool fromWest,bool upper,int stone)
            {
                for(int i=0;i<16;i++)
                for(int y=upper ? 24 : 0;y<(upper ? 32 : 24);y++)
                {
                    int pigment=BeatingForms.CutStone(i,y,stone);
                    int x=fromWest ? i : 15-i;
                    if(pigment!=0) Dot(x,y,pigment);
                    else if(y<3) Dot(x,y,0x44253c,(byte)(50+y*18));
                }
            }

            internal void FacetedVein()
            {
                var gem=new BeatingForms();
                gem.Vein(2);
                Fill(1,2,14,3,0x392944,106);
                for(int k=0;k<16*24;k++)
                    if(gem.Pixels[k]!=0) Dot(k%16,23-k/16,gem.Pixels[k]);
            }

            internal void Awning(BeatingForms cloth,int col,int row)
            {
                for(int i=0;i<16;i++)
                for(int j=0;j<24;j++)
                {
                    int u=col*16+i, v=71-(row*24+j), ink=cloth==null ? 0 : cloth.Pixels[v*48+u];
                    if(ink!=0) { Dot(i,Lift+j,ink);continue; }
                    // Cool bounce on all nine cells. The darkest portion
                    // belongs between the pegs. ShadePart owns protection.
                    ref var p=ref pixels[start+(Lift+j)*Stride+i];
                    if(p.a==0) continue;
                    int d=Math.Min(Math.Min(u,47-u)*2,Math.Min(v,71-v));
                    int t=Math.Min(21,Math.Max(0,d));
                    int sail=v-20-(44-u)/5;
                    int depth=Math.Min(Math.Min(sail,30-sail),Math.Min(u-4,43-u));
                    int shade=t*3+Math.Clamp(15+depth*19,0,123);
                    if(v>=51-u/12 && v<54-u/12 && u>=6 && u<=43) shade=155;
                    p.r=(byte)(p.r+(54-p.r)*shade/256);
                    p.g=(byte)(p.g+(51-p.g)*shade/256);
                    p.b=(byte)(p.b+(112-p.b)*shade/256);
                }
            }

            // All coordinates come from the fixed world pixel lattice, even
            // at inner corners. Top and face are separate materials. The old
            // mouth and both landings still use the authored stair silhouettes.
            internal void DesertFloor(Zone zone,int x,int y)
            {
                var plan=zone.UpperLayout;
                bool dune=zone.HasDunePass, salt=zone.HasSaltShelf, shore=zone.HasStrandline;
                if(!dune && !salt && !zone.HasFirebreak)
                {
                    DressCourt(zone,x,y);
                    return;
                }

                uint key=WorldRemarks.Hash(zone.ZoneID)^unchecked((uint)(WorldLocationContext.For(zone)?.WorldSeed??0));
                int oxide=(int)((key^(key>>15))&0xffff);
                bool west=!plan.TrySupport(x-1,y,out var left);
                bool east=!plan.TrySupport(x+1,y,out var right);
                bool front=!plan.TrySupport(x,y+1,out _), back=!plan.TrySupport(x,y-1,out _);
                bool stair=plan.TryStair(x,y,out var foot), down=stair && foot.y>y;
                bool toWest=stair && foot.y==y && foot.x<x || !west && left==UpperSupport.Span;
                bool toEast=stair && foot.y==y && foot.x>x || !east && right==UpperSupport.Span;
                var wear=new TreadWear(plan,x,y,oxide,dune,salt,shore);
                for(int i=0;i<16;i++)
                {
                    int u=x*16+i;
                    int edge=Math.Min(west?i:100,east?15-i:100);
                    int tooth=(u+y*31)%73;
                    for(int j=0;j<42;j++)
                    {
                        if(down && j<27) continue;
                        if(!front && j<Lift) continue;
                        bool side=toWest && i<7 || toEast && i>=9;
                        if(side && j>=Lift && j<Lift+15)
                        {
                            int a=toWest ? i : 15-i;
                            int k=j-Lift;
                            if(k<=13-a/3)
                            {
                                int c=k==0?0xb56646:k==1 || k==12-a/3?0xffe7aa:
                                    a==0 ? 0xffdf94 : a==1 ? 0xffce7a : a<=3 ? 0xf2ae6c : 0xeaa468;
                                if(a>=4 && k>=2 && k<11 && (a+k)%11==0) c=0xda9157;
                                Dot(i,j,c);
                                continue;
                            }
                        }
                        if(j<Lift)
                        {
                            int face=dune ? SlipFace(u,j,y,edge) :
                                salt ? PlatedFace(u,j,y,edge,shore) :
                                BeatingForms.IronFace(u+Fleck(y,oxide),j,edge);
                            Dot(i,j,face);
                            continue;
                        }
                        int v=y*24+41-j;
                        int lip=front && !down?j-Lift:64;
                        int far=back?41-j:64;
                        int top;
                        if(dune)
                        {
                            top=LevelSand(u,v);
                            if(far<3) top=far==0 ? 0xad5944 : far==1 ? 0xd58055 : 0xed9e63;
                            if(edge<3) top=edge==0 ? 0xab5c48 : edge==1 ? 0xec9b5c : 0xffd893;
                            if(lip<4)
                            {
                                if(lip==0) top=0xde8555;
                                if(lip==1) top=tooth<6 ? 0xf9b973 : 0xffe7a9;
                                if(lip==2 || lip==3 && tooth>45) top=0xffcf85;
                            }
                        }
                        else if(salt)
                        {
                            top=Terrace(u,v,shore);
                            if(far<2 || edge<2) top=Math.Min(far,edge)==0 ? 0x956775 : 0xf4e2c5;
                            if(lip<3) top=lip==0 ? 0xc08b87 : lip==1 && tooth>9 ? 0xfff2d8 : 0xe8cbb0;
                        }
                        else
                        {
                            top=Ironstone(u+oxide,v);
                            if(far<2 || edge<2) top=Math.Min(far,edge)==0 ? 0x713f4b : 0xdb7b52;
                            if(lip<3) top=lip==0 ? 0x914342 : lip==1 && tooth>14 ? 0xffc88c : 0xe68b52;
                        }
                        // Preserve the cut, the true lip and both outside outlines.
                        if(dune ? edge>=3 && far>=3 && lip>=4 : edge>=2 && far>=2 && lip>=3)
                            top=wear.ColorAt(i,j-Lift,top);
                        Dot(i,j,top);
                    }
                }
                if(salt && zone.WasSaltDeposit(x,y)) Socket();
            }

            // Dry, nearly horizontal bedding at the toe, finer sheets slip
            // over it with a low angle of repose. No masonry joints in sand.
            static int SlipFace(int u,int h,int y,int edge)
            {
                int phase=(u+19*y)%93;
                int rift=h+(phase<45 ? phase : 93-phase)/7;
                int c=h switch {0=>0x673745,1=>0x934941,<5=>0xb35542,
                    <8=>0xc96c4a,<12=>0xd87c50,<16=>0xe99459,_=>0xf6a960};
                int slope=(u+(18-h)*3+y*79)%61;
                if(rift==9 && h>2 || rift==16 && phase>32) c=h<9 ? 0xa94d42 : 0xc46249;
                if(rift==10 || rift==17 && phase>32) c=h<10 ? 0xdc7548 : 0xf9ad67;
                if(h>5 && slope<5 && h*3+slope>39) c=slope==0 ? 0xfcba70 : 0xed9557;
                if(h<6 && phase>66 && h<(phase-64)/6) c=h<2 ? 0x944641 : 0xcd6a49;
                if(edge==0) c=h<7 ? 0x784140 : 0xbe674c;
                return c;
            }
            // The flat tread has a few grains, with no raised marks running
            // across a landing. Only a real drop receives a lit edge.
            static int LevelSand(int u,int v)
            {
                int n=Fleck(u,v);
                if(n%419==0) return 0xffd695;
                if(n%683==0) return 0xd38e5c;
                return 0xf1af6e;
            }

            // A chipped, shallow concavity remains when its live vertical
            // occupant is removed. No facets, glints or loose item icon.
            void Socket()
            {
                Fill(2,Lift+3,11,4,0xb38080);
                Fill(4,Lift+2,7,2,0x9c747c);
                Fill(4,Lift+6,7,2,0xb38080);
                Fill(3,Lift+4,8,2,0x7d5367);
                Fill(5,Lift+5,5,2,0x765062);
                Fill(4,Lift+4,6,1,0x9c6b73);
                Fill(6,Lift+3,6,1,0xdba18a);
                Fill(1,Lift+5,2,1,0xe8be9e);
                Dot(12,Lift+8,0x9c747c);Dot(13,Lift+8,0xab7d82);
            }

            static int PlatedFace(int u,int j,int y,int edge,bool shore)
            {
                int layer=(u+23*y)%85;
                int rise=Math.Abs(layer-43)/14;
                int band=j+rise;
                int chip=(u+13*y+j/5*2)%29;
                int c=band switch {<4=>0x764d62,<9=>0x9e6371,<11=>0xbc7a78,
                    <13=>0xaf7079,<17=>0xd29183,_=>0xe7ad91};
                if(shore && j>1 && band<=9)
                    c=band<7 ? 0x735c72 : band==8 ? 0xdddaca : 0xae939a;
                if(band==13 && layer>19 || band==6 && layer>48 && !shore) c=0xf5cda9;
                if(chip==0 && j>5 && j<16) c=0xa26a73;
                if(chip==1 && j>9 || chip>25 && j==15) c=0xf0b9a3;
                if(j==0 || edge==0) c=0x66465b;
                if(j==17 && edge>0) c=0xe6ac98;
                return c;
            }
            static int Terrace(int u,int v,bool shore)
            {
                int a=(v+u/4+Math.Abs(u%62-31)/3)%35;
                int b=(u+v/2)%53;
                int seam=b<15 ? a : Math.Max(a,b-14);
                int c=shore ? 0xd2aba1 : 0xe8c3ae;
                if(seam<=18) c=shore?0xdab6a4:0xefd2bb;
                if(seam==18 && b<32) c=shore?0xeacdb7:0xfae6ce;
                if(seam==19 && a>6) c=shore?0xbd9191:0xd4a49b;
                if(b==34 && a<9) c=0xe6c4ad;
                return c;
            }

            // Quiet tread. Color sits in patches in the clay. Neither
            // the mineral stain nor the pits draw a lip across the top.
            static int Ironstone(int u,int v)
            {
                int n=Fleck(u,v);
                // Two fields of scattered mineral color. Blend at
                // constant native distances independent of the footprint.
                int broad=Stain(u+v/3,v,54,34);
                int flakes=Stain(u,v+u/6,19,13);
                int pigment=3*broad+flakes+Fleck(u/3,v/2)%29;
                int clay=pigment<265 ? 0xd17853 : pigment<449 ? 0xd67d55 :
                    pigment<693 ? 0xd98158 : 0xdf8759;
                if(n%643==0)clay=0xbc684c;
                if(n%997==0)clay=0xe59a61;
                return clay;
            }

            static int Stain(int u,int v,int sx,int sy)
            {
                int x=u/sx,y=v/sy,a=u%sx,b=v%sy;
                int low=(Fleck(x,y)&255)*(sx-a)+(Fleck(x+1,y)&255)*a;
                int high=(Fleck(x,y+1)&255)*(sx-a)+(Fleck(x+1,y+1)&255)*a;
                return (low*(sy-b)+high*b)/(sx*sy);
            }

            // Respect the existing mosaic, parapets, freight mats and vault
            // silhouette. A cool inner recess belongs to covered bays only.
            void DressCourt(Zone zone,int x,int y)
            {
                if(!zone.HasPortico) return;
                bool shade=zone.GetCell(x,y,WalkLevel.Upper)?.IsInterior==true;
                for(int j=0;j<height;j++)
                for(int i=0;i<16;i++)
                {
                    ref var p=ref pixels[start+j*Stride+i];
                    if(p.a==0) continue;
                    if(shade && j>=Lift && j<Lift+23 && p.r<166)
                    {
                        p.r=(byte)(p.r*71/100);
                        p.g=(byte)(p.g*83/100);
                        p.b=(byte)(p.b+19);
                    }
                    else
                    {
                        p.g=(byte)(p.g*98/100);
                        p.b=(byte)Math.Min(255,p.b+12);
                    }
                }
            }
        }
    }
}

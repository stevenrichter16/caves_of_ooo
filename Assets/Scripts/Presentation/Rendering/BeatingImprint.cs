using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    // Encoded only for the dry floor pass. Use the accepted tile itself as
    // authority, rather than inferring the material from an actor standing on it.
    internal sealed class BeatingFloorTile : Tile
    {
        internal const byte Sand=32, Track=33, Road=34, Court=35, Salt=36, Shingle=37, Clay=38;
        internal byte Profile;
    }

    // A single world-registered pigment plate, in 16 by 24 art pixels. Marks
    // know the address and immutable composition, never current sight, water,
    // actors, finds or walls. The disclosed tile decides whether to admit them.
    internal sealed partial class BeatingImprint : IDisposable
    {
        const int W=Zone.Width*16, H=Zone.Height*24;
        const int Any=0, Track=1, Paving=2, Flags=3, Salt=4, Oxide=5, UnderSand=7;
        // 0x808080 is neutral in FoliageWind. Keep headroom for real cues.
        const int Honey=0x89948f, Glaze=0x919ca4, Red=0x797078, Wine=0x66596a,
            Cool=0x71798b, Shadow=0x61617d, Bone=0x8995a1;
        Color32[] ink;
        Texture2D plate;
        internal Texture2D Texture { get; private set; }
        internal byte Palette { get; private set; }
        internal BeatingForms.WallWear Masonry { get; private set; }
        uint seed;
        int firstMember;

        // At stride three across and one down, only opposite corners of
        // a 3×3 can match. In every rotation a corner of the colonnade
        // is either empty or occupied by the intact pillar.
        internal int MemberAt(int x,int y)=>(firstMember+3*x+y)&7;

        // The four poles stand at offsets 0,2,5,7. All four columns
        // have a different remainder modulo four. Hold each length of
        // cloth continuous without reading the next wall through fog.
        internal int PanelAt(int x)
        {
            int k=(x+firstMember)&3;
            return k/2+2*(k&1);
        }
        int wind;
        bool splitStrata;

        static uint Address(int mapX,int mapY,int worldSeed)
            => unchecked((uint)(worldSeed*421+mapX*7919+mapY*9403)^0x97a57307u);

        // One family of wind-cut rock per group of neighboring Barrens.
        // Rank addresses only, never open a neighbor to inspect its contents.
        static bool BrokenStrata(int x,int y,int worldSeed)
        {
            uint own=WeatherPixels.Mix(Address(x,y,worldSeed));
            for(int j=y-1;j<=y+1;j++)
            for(int i=x-1;i<=x+1;i++)
            {
                if((i==x && j==y) || !WorldMapAuthoring.InBounds(i,j)) continue;
                string id=WorldMap.ToZoneID(i,j);
                if(BeatingCompositionPlan.IsWildernessZone(id) &&
                    FormationSelector.For(BiomeType.Beating,id)==Formation.WindBarrens &&
                    WeatherPixels.Mix(Address(i,j,worldSeed))>own) return false;
            }
            return true;
        }

        // One byte per possible position, regardless of what lives there.
        // Choose stable variants for adjacent cells before anyone visits
        // a patch. Occupants, light and exploration cannot reroll neighbors.
        readonly byte[] variants=new byte[Zone.Width*Zone.Height];
        internal int RockAt(int x,int y) => variants[y*Zone.Width+x]&15;
        internal int BrushAt(int x,int y) => variants[y*Zone.Width+x]>>4;

        // All fragments hanging from the same row agree about the way
        // the cord fell, even if its middle has disappeared into fog.
        int screen;
        internal int ScreenAt(int y) => (screen+y/7)&3;

        // Use a matched pair of grain directions in the immutable style
        // field. A missing companion or unseen neighbor never changes the
        // drawing. A single rock can carry either face of the broken seam.
        internal int FractureAt(int x,int y)
        {
            if (!splitStrata) return -1;
            bool Bed(int start) => start>=0 && start+1<Zone.Width &&
                RockAt(start,y)==6 && RockAt(start+1,y)>=4;
            return Bed(x) ? 0 : Bed(x-1) ? 1 : -1;
        }

        void Distribute(uint address)
        {
            const int stride=Zone.Width;
            int Pick(int i,int offset,int count)
            {
                int Used(int k)=>1<<((variants[k]>>offset)&15);
                int x=i%stride;
                int forbidden=0;
                if(x>0) forbidden=Used(i-1);
                if(x>1) forbidden|=Used(i-2);
                if(i>=stride)
                {
                    forbidden|=Used(i-stride);
                    if(x>0) forbidden|=Used(i-stride-1);
                    if(x+1<stride) forbidden|=Used(i-stride+1);
                    if(i>=2*stride) forbidden|=Used(i-2*stride);
                }
                address=unchecked(address*1664525u+1013904223u);
                int pick=(int)(address>>16)%count;
                // At most six occupied positions, for eight or twelve
                // choices. An odd stride of five visits every drawing.
                while((forbidden&(1<<pick))!=0) pick=(pick+5)%count;
                return pick;
            }
            for (int i=0;i<variants.Length;i++)
                variants[i]=(byte)(Pick(i,0,8) | (Pick(i,4,12)<<4));
        }

        internal void Prepare(Zone zone)
        {
            Texture=null;
            Palette=0;
            Masonry=BeatingForms.WallWear.Plain;
            Reflection=default;
            splitStrata=false;
            if (!FlatPixelBeatingMaterialsCatalog.IsSupportedZone(zone)) return;
            var plan=BeatingCompositionPlan.Create(zone.ZoneID,WorldLocationContext.For(zone).WorldSeed);
            if (!plate)
            {
                plate=new Texture2D(W,H,TextureFormat.RGBA32,false,true)
                {
                    name="The Beating · ground", filterMode=FilterMode.Point,
                    wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave
                };
                ink=new Color32[W*H];
            }
            else Array.Clear(ink,0,ink.Length);
            Palette=plan.Formation switch
            {
                Formation.SaltPan => 8, Formation.WindBarrens => 16, Formation.BrineLens => 24,
                Formation.RuinField => 32, Formation.CaravanRoad => 40, _ => 0
            };
            var p=WorldMap.FromZoneID(plan.ZoneID);
            // No stamp identity or inferred room contents. An exposed wall
            // records the same local process as the ground around it.
            Masonry=plan.Formation switch
            {
                Formation.SaltPan or Formation.BrineLens => BeatingForms.WallWear.Salt,
                Formation.WindBarrens or Formation.DuneBelt => BeatingForms.WallWear.Scoured,
                _ => BeatingForms.WallWear.Plain
            };
            seed=Address(p.x,p.y,plan.Seed);
            screen=(Palette>>3)+(int)((seed>>5)&3);
            firstMember=(int)((seed>>7)&7);
            splitStrata=plan.Formation==Formation.WindBarrens && BrokenStrata(p.x,p.y,plan.Seed);
            Distribute(seed);
            wind=plan.WindSide;
            Scour(plan);
            Traces(plan);
            switch (plan.Formation)
            {
                case Formation.SaltPan:
                    Pan(plan, p.x==18 && p.y==14);
                    break;
                case Formation.BrineLens: Strand(); break;
                case Formation.CaravanRoad: Cartway(plan); break;
                case Formation.RuinField: Street(plan); break;
                case Formation.WindBarrens: Lee(); break;
            }
            RegionalPrint(plan,p.x,p.y);
            plate.SetPixelData(ink,0);
            plate.Apply(false,false);
            Texture=plate;
        }

        public void Dispose()
        {
            PeatWorksPalette.Release(plate);
            Texture=plate=null;
            ink=null;
        }

        int N(int bound)
        {
            seed=unchecked(seed*1664525u+1013904223u);
            return (int)((seed>>9)%(uint)bound);
        }

        // Alpha 0..31 is ordinary dust. Higher groups admit only the substrate
        // they depict. The shader can drop a rut without repainting this image.
        static Color32 Pigment(int hue,int density,int surface)
            =>new((byte)(hue>>16),(byte)(hue>>8),(byte)hue,(byte)(surface*32+Clamp(density,0,31)));

        void Dot(int x,int y,int hue,int density,int surface=Any)
        {
            if ((uint)x<W && (uint)y<H && density>0)
                ink[(H-1-y)*W+x]=Pigment(hue,density,surface);
        }

        void Stroke(int x,int y,int length,int hue,int density,int surface=Any)
        {
            if ((uint)y>=H || density<=0) return;
            int from=Max(0,x), end=Min(W,x+length);
            if (from<end) Array.Fill(ink,Pigment(hue,density,surface),(H-1-y)*W+from,end-from);
        }

        void Line(int x,int y,int u,int v,int hue,int density,int surface=Any)
        {
            int count=Max(Abs(u-x),Abs(v-y));
            if (count==0) { Dot(x,y,hue,density,surface);return; }
            for (int i=0;i<=count;i++)
                Dot(x+(u-x)*i/count,y+(v-y)*i/count,hue,density,surface);
        }

        // Wind sorts sand by color. Feather both sides of a patch into the
        // ground. A line of light against a line of shadow reads as height.
        void Drift(int cx,int cy,int radius,int depth,double slope,int bow,int dark,int light,int strength)
        {
            int rough=0;
            double phase=N(50)*.16;
            for (int i=-radius;i<=radius;i++)
            {
                double u=(double)i/radius;
                double weight=1-u*u;
                int x=cx+i;
                if ((uint)x>=W) continue;
                if ((i&3)==0) rough=Clamp(rough+N(3)-1,-2,2);
                int top=cy+(int)Round(i*slope+bow*weight+1.9*Sin(u*11+phase)+.8*Sin(u*29+phase));
                int h=1+(int)(weight*depth), rim=1+(int)(3*weight);
                int density=(int)(strength*Min(1,weight*2.4));
                for (int j=-h/2;j<h;j++)
                {
                    int a=j<0 ? (h+j*2)*density/h : (h-j)*density/h;
                    if (a>1) Dot(x,top+j,dark,a*2/3);
                }
                if (rough>=0 && N(7)!=0) Dot(x,top-1,light,2);
                if (rough>0 && h>13 && N(4)>0) Dot(x,top-rim,light,2);
                if (N(11)==0 && h>16)
                    Stroke(x-3,top+N(h),2+N(6),dark,3+N(Max(1,density)));
            }
        }

        void Scour(BeatingCompositionPlan p)
        {
            bool plain=p.Formation is Formation.BrineLens or Formation.SaltPan;
            bool crossing=p.Formation==Formation.WindBarrens;
            int lift=crossing?15:plain?9:12;
            int slope=wind*(3+N(8));
            // Let two gusts reach almost all the way across a quiet scene.
            int high=40+N(105);
            for (int i=0;i<3;i++)
            {
                int y=i==0?high:i==1?H-60-N(80):180+N(220);
                int x=330+N(W-660), span=380+N(390);
                Drift(x,y,span,25+N(45),slope*.01,N(69)-34,Red,Honey,i==2?lift/2:lift);
            }
            for (int i=0;i<(plain?10:20);i++)
            {
                int x=N(W), y=N(H);
                if (Abs(y-300)<115 && N(3)!=0) continue;
                int span=95+N(195);
                double pitch=(slope+N(6)-3)*.01;
                Drift(x,y,span,8+N(19),pitch,N(13)-6,i%4==0?Cool:Red,Honey,4+N(lift));
                for (int k=0;k<9;k++)
                {
                    int d=N(2*span)-span;
                    int u=x+d, v=y-9+N(25)+(int)(d*pitch);
                    Stroke(u,v,3+N(19),Honey,4+N(14));
                    Stroke(u+N(5),v+1,2+N(9),Red,5+N(10));
                }
            }
        }

        void Lee()
        {
            int bank=wind>0?105:470;
            for (int group=0;group<5;group++)
            {
                int x=80+N(W-160), y=group==0?bank:N(H);
                int r=80+N(210);
                for (int j=0;j<8;j++)
                {
                    int u=x+N(110)-55,v=y+N(54)-27;
                    Drift(u,v,r/2+N(r),4+N(13),.07*wind,3,Shadow,Honey,5+N(11));
                }
            }
        }
    }
}

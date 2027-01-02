using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int PosyVials=341;
        internal const int PLawn=0, PSlate=32, PTwist=48, PFlow=112, PShore=176,
            PSort=192, PInserts=219, PGlaze=246, PDry=247, PLower=248, PWick=249, PExit=252,
            PComb=336, PStep=337, PWell=338, PKiln=339, PWhole=340, PInlay=352;

        internal static int PosySoil(int x,int y)
        {
            int panel=Garden.Plan[x+y*Zone.Width];
            return panel==0 ? PLawn+TownGrain(x,y) : panel;
        }

        // A single sparse map is shared by the day, night and remembered
        // views. It records drawing addresses only, never the owners beneath.
        static class Garden
        {
            internal static readonly ushort[] Plan=Index();
            static ushort[] Index()
            {
                var cells=new ushort[Zone.Width*Zone.Height];
                int slot=PInlay;
                for(int y=0;y<PosyBedLayout.Rows.Length;y++)
                {
                    var row=PosyBedLayout.Rows[y];
                    for(int x=0;x<Zone.Width;x++)
                        if(row[x]=='#')cells[x+y*Zone.Width]=(ushort)slot++;
                }
                return cells;
            }
        }

        internal static int PosyWeave(int x,int y,int mask)
        {
            // Individual rooms keep a family colour even when their
            // outlines are broken. Never infer a neighbour from the address.
            int shade=x<20?1:x<39?0:y<14?2:3;
            return PTwist+shade*16+mask;
        }
        internal static int PosyWater(int x,int y,int edge) =>
            (edge==0?PShore+4*(TownGrain(x,y)&3):PFlow+4*edge);
        internal static int PosyFlag(int x,int y)=>PSlate+(TownGrain(x,y)&15);
        internal static int PosyMemory(SeenTerrain surface,int x,int y,int mask)=>surface switch
        {
            SeenTerrain.Yard=>PosySoil(x,y),
            SeenTerrain.StoneFloor=>PosyFlag(x,y),
            SeenTerrain.GuestWall=>PosyWeave(x,y,mask),
            SeenTerrain.Canal=>PosyWater(x,y,15^mask),
            _=>-1
        };

        private sealed partial class Painter
        {
            int Thyme(int i) => dusk ? i switch
            {
                0=>0x101720,1=>0x101e24,2=>0x122528,3=>0x182b31,4=>0x233d3b,
                5=>0x334e4c,6=>0x4e6b54,_=>0x92ae73
            }:i switch
            {
                0=>0x142022,1=>0x152b24,2=>0x193328,3=>0x1f392b,4=>0x2a4a32,
                5=>0x405b35,6=>0x72853c,_=>0xb7b65d
            };

            int Amber(int i) => dusk? i switch
            {
                0=>0x121525,1=>0x2c2233,2=>0x462937,3=>0x60403a,4=>0x915544,
                5=>0xb67f50,6=>0xd1a25f,_=>0xf3dfa0
            } : i switch
            {
                0=>0x16171d,1=>0x372424,2=>0x573421,3=>0x70502e,4=>0xa97536,
                5=>0xcc9743,6=>0xe9c370,_=>0xffe7a5
            };

            // Placed in actual grass only. There is no replacement floor,
            // shrine, path flag, raised surface, collider or concealed actor.
            private void DrawPosy()
            {
                GlassRack(PosyVials,31842,Glaze(3,5));
                for(int i=0;i<32;i++)
                {
                    Start(PLawn+i,9191+i);
                    ThymeBed(i);
                }
                var print=UnityEngine.Resources.Load<UnityEngine.Texture2D>("Sprites/Live16x24/posy-beds");
                bool ready=print && print.isReadable && print.width==Width &&
                    print.height==PosyBedLayout.PageHeight && print.format==UnityEngine.TextureFormat.RGBA32;
                var brush=ready?print.GetPixelData<UnityEngine.Color32>(0):default;
                for(int y=0;y<PosyBedLayout.Rows.Length;y++)
                for(int x=0;x<Zone.Width;x++)
                {
                    int slot=PosySoil(x,y);
                    if(slot<PInlay)continue;
                    int n=TownGrain(x,y);
                    Start(slot,9191+n);
                    ThymeBed(n);
                    if(!ready)continue;
                    int k=slot-PInlay;
                    for(int v=0;v<H;v++)
                    {
                        int r=(PosyBedLayout.PageHeight-1-k/Columns*H-v)*Width+k%Columns*W;
                        for(int u=0;u<W;u++)
                        {
                            var p=brush[r+u];
                            if(p.a==0)continue;
                            // The resin holds a little light. At sunset the
                            // amber cools to copper and the blues outlast it.
                            int red=dusk?p.r*55/100:p.r, green=dusk?p.g*55/100:p.g;
                            int blue=dusk?p.b*78/100+11:p.b;
                            Dot(u,v,(red<<16)|(green<<8)|blue);
                        }
                    }
                }
                DrawEnclosures();
                DrawStudios();
                DrawRainbowReach();
            }

            void ThymeBed(int n)
            {
                Rect(0,0,16,24,Thyme(2));
                for(int i=0;i<19;i++)
                {
                    int x=N(18)-3,y=N(24),len=2+N(4);
                    int color=Thyme(N(4)==0?1:3);
                    Span(x,y,len,color);Span(x+1,y-1,len-1,color);
                    if(i%4==0)Dot(x,y-1,Thyme(4));
                }
                if(n>6)return;
                int u=4+N(7),v=7+N(14);
                Span(u-3,v,8,Thyme(1));Span(u-1,v+1,4,Thyme(0));
                bladeRoot=v+1;
                for(int j=-2;j<=2;j++)
                {
                    int h=2+N(4);
                    Stroke(u+j/2,v,u+2*j,v-h,Thyme(1),2);
                    Stroke(u+j,v,u+2*j,v-h,Thyme(5));
                    Dot(u+j*2,v-h,Thyme(n==2?7:6));
                }
                bladeRoot=-1;
            }
        }
    }
}

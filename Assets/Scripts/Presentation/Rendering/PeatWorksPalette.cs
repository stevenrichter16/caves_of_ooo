using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // Draw dawn and night once in logical pixels. The clock blends their
    // palettes on one reusable page. No game RNG or per-cell textures.
    internal sealed partial class PeatWorksPalette : IDisposable
    {
        internal const int MeadowCount = 211, FloorCount = 103, WallPatterns = 8, RushCount = 16;
        internal const int Meadow = 0, Paving = Meadow + MeadowCount, Wall = Paving + FloorCount,
            Shade = Wall + WallPatterns * 16, Bank = Shade + 16, Rush = Bank + 8,
            TreeCount = 6, TreeSlices = 9, Root = 7, Snag = Rush + RushCount,
            TreeShade = Snag + TreeCount * TreeSlices, Planks = TreeShade + 6,
            Mire = Planks + 16, WaterPatterns = 12, Spent = Mire + WaterPatterns * 16;
        private const int Ripple = Spent + 16, W = 16, H = 24, Columns = 32;
        internal const int Footing = Ripple + WaterPatterns * 3, Glimmer = Footing + 1,
            ReedSkirts = 6, Lamp = Glimmer + 9 * ReedSkirts;
        internal const int LitFooting = Lamp + 9;
        internal const int Traveler = LitFooting + 1, Toad = Traveler + 1, Snake = Toad + 1;
        internal const int Rig = Snake + 1, FieldCase = Rig + 2, Locker = FieldCase + 2, Strainer = Locker + 1;
        private const int Count = ((DistrictEnd + Columns - 1) / Columns) * Columns;
        private const int Width = W * Columns, Height = H * (2 * Count / Columns);
        // Both endpoint palettes share a sheet. Reuse one small working page at
        // intermediate light levels rather than creating sprites for each tick.
        private readonly Texture2D sheet, twilight;
        private readonly Tile[] tiles = new Tile[Count * 3];
        private readonly Sprite[] sprites = new Sprite[Count * 3];
        private readonly Color32[] endpoints = new Color32[Width * Height];
        private readonly Color32[] mixed = new Color32[Width * Height / 2];
        private int page;

        internal PeatWorksPalette()
        {
            new Painter(endpoints, false).Draw();
            new Painter(endpoints, true).Draw();
            sheet = Sheet(Height);
            sheet.SetPixels32(endpoints);
            sheet.Apply(false, true);
            twilight = Sheet(Height / 2);
        }

        private static Texture2D Sheet(int height)
            => new Texture2D(Width, height, TextureFormat.RGBA32, false)
            {
                name = "Peat Works relief", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

        internal void SetLight(int step)
        {
            const int end = PeatWorksRelief.DuskSteps;
            if (step == 0 || step == end)
            {
                page = step == 0 ? 0 : Count;
                return;
            }
            page = 2 * Count;
            int day = end-step;
            for (int i=0;i<mixed.Length;i++)
            {
                var a = endpoints[i];
                var b = endpoints[i+mixed.Length];
                if (a.a == 0) { b.a = (byte)(b.a*step/end); mixed[i] = b; }
                else if (b.a == 0) { a.a = (byte)(a.a*day/end); mixed[i] = a; }
                else mixed[i] = new Color32((byte)((a.r*day+b.r*step)/end),
                    (byte)((a.g*day+b.g*step)/end), (byte)((a.b*day+b.b*step)/end),
                    (byte)((a.a*day+b.a*step)/end));
            }
            twilight.SetPixels32(mixed);
            twilight.Apply(false,false);
        }

        private Sprite Frame(int slot)
        {
            if (sprites[slot]) return sprites[slot];
            bool blending = slot >= Count * 2;
            int cell = blending ? slot - Count * 2 : slot;
            var rect = new Rect(cell % Columns * W, cell / Columns * H, W, H);
            var sprite = Sprite.Create(blending ? twilight : sheet, rect, new Vector2(.5f,.5f), W, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            sprite.name = "Peat Works " + slot;
            return sprites[slot] = sprite;
        }

        // Only static material indices are recorded. Use the immutable daylight
        // plate, even at night. There are no ripples or active lights in memory.
        internal Color32 MemoryPixel(int frame, int x, int y)
        {
            var color = endpoints[(frame / Columns * H + y) * Width + frame % Columns * W + x];
            return color.a == 255 ? color : endpoints[y * Width + x];
        }

        internal Tile Get(int index)
        {
            int slot = page + index;
            if (tiles[slot]) return tiles[slot];
            Tile tile;
            if (index >= Mire && index < Spent && (index - Mire) % 16 == 15)
            {
                var ripple = ScriptableObject.CreateInstance<PeatWorksRippleTile>();
                int start = page + Ripple + (index - Mire) / 16 * 3;
                var rest = Frame(slot);
                ripple.Frames = new[] { rest, rest, Frame(start), Frame(start+1), Frame(start+2), rest, rest, rest };
                tile = ripple;
            }
            else tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = Frame(slot);
            tile.name = tile.sprite.name;
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.colliderType = Tile.ColliderType.None;
            tile.flags = TileFlags.None;
            return tiles[slot] = tile;
        }

        public void Dispose()
        {
            foreach (var tile in tiles) Release(tile);
            foreach (var sprite in sprites) Release(sprite);
            Release(twilight);
            Release(sheet);
        }

        private static void Release(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        private sealed partial class Painter
        {
            private readonly Color32[] pixels;
            private readonly bool dusk;
            private readonly int[] g, water, soil, wood, stone;
            private readonly int page;
            private const int Ink = 0x141826;
            private int frame, across, down;
            private uint seed;

            internal Painter(Color32[] buffer, bool evening)
            {
                pixels = buffer; dusk = evening; page = evening ? Count : 0;
                g = dusk ? new[]{0x09292d,0x103938,0x154943,0x1c564a,0x24604d,0x33735a,0x5e975d,0xbbbe67}
                         : new[]{0x17382e,0x31502e,0x526e36,0x72863f,0x809246,0x92a04c,0xb3bc55,0xded875};
                water = dusk ? new[]{0x051422,0x052637,0x083c4d,0x094a5c,0x115c6b,0x22808a,0x62bac1}
                             : new[]{0x081e27,0x072d33,0x0b4142,0x0c4f4d,0x155c56,0x2d8174,0x84c6aa};
                soil = dusk ? new[]{0x100f20,0x24192b,0x35243a,0x57334b,0x7a4446,0xbf6741,0xffab4d}
                            : new[]{0x1a1820,0x302124,0x492d29,0x633e30,0x8a5633,0xbc8141,0xe4af61};
                wood = dusk ? new[]{0x241c2b,0x453042,0x663f43,0x975e4e,0xb87b5d,0xe8a56d,0xffd07b}
                            : new[]{0x2a2226,0x4b3230,0x714336,0x996138,0xc38a49,0xe5ad63,0xf7d384};
                stone = dusk ? new[]{0x101b2b,0x232d3b,0x303d48,0x43515b,0x5e6b71,0x909082}
                             : new[]{0x1b282b,0x34413e,0x4a544b,0x616958,0x838675,0xb2ac8e};
            }

            internal void Draw()
            {
                District();
                for (int i=0;i<MeadowCount;i++) { Start(Meadow+i,i); Grass(i); }
                for (int i=0;i<FloorCount;i++) { Start(Paving+i,i); Flagstones(i); }
                for (int mask=0;mask<16;mask++)
                {
                    Start(Shade+mask,mask);
                    CastShade(mask);
                    for (int v=0;v<WallPatterns;v++)
                    {
                        Start(Wall + v*16 + mask,v);
                        Masonry(mask,v);
                    }
                }
                for (int i=0;i<RushCount;i++) { Start(Rush+i,i); Reeds(i); }
                for (int i=0;i<8;i++) { Start(Bank+i,i); Peat(i); }
                PeatWorksFigures.Draw(pixels,Width,page + Traveler,0,0);
                PeatWorksFigures.Draw(pixels,Width,page + Toad,1,0);
                PeatWorksFigures.Draw(pixels,Width,page + Snake,2,0);
                Start(Rig,0); Workshop(false);
                Start(Rig+1,0); Workshop(true);
                Start(FieldCase,0); Cabinet(true,false);
                Start(FieldCase+1,0); Cabinet(true,true);
                Start(Locker,0); Cabinet(false,true);
                Start(Strainer,0); StrainingBench();
                for (int i=0;i<TreeCount;i++)
                {
                    Start(Snag+i*TreeSlices,i,3,3);
                    Tree(i);
                }
                Start(TreeShade,0,3,2);
                CanopyShadow();
                Start(LitFooting,0); Shadow();
                Start(Footing,0);
                Shadow();
                for (int v=0;v<ReedSkirts;v++)
                {
                    int first=Glimmer+9*v;
                    if (dusk)
                        for (int i=0;i<9;i++) { Start(first+i,i); Spill(i,false); }
                    Start(first,v,3,3);
                    Sedges(v);
                }
                if (dusk)
                {
                    Start(LitFooting,0); Spill(4,true); Shadow();
                    for (int i = 0; i < 9; i++)
                    {
                        Start(Lamp+i,i); Spill(i,true);
                    }
                }
                for (int connections=0;connections<16;connections++)
                {
                    Start(Planks+connections,connections); Walk(connections);
                    Start(Spent+connections,connections); Pool(connections,true,connections);
                    for (int v=0;v<WaterPatterns;v++)
                    {
                        Start(Mire+v*16+connections,v); Pool(connections,false,v);
                        if (connections!=15) continue;
                        for (int t=0;t<3;t++)
                        {
                            Start(Ripple+v*3+t,v); Pool(15,false,v);
                            int y = 5+(v*5)%14;
                            Span(7-t,y-t,2+t*2,water[5]);
                            Span(6-t*2,y+1,2,water[6-t/2]);
                            Span(9+t*2,y+1,2,water[5]);
                            Span(7-t,y+2+t,2+t*2,water[5]);
                        }
                    }
                }
            }

            private void Start(int index, int variant, int columns=1, int rows=1)
            {
                frame = page + index; across = columns; down = rows;
                seed = unchecked(0x67A5F12Bu + (uint)variant * 0x9E3779B9u);
            }

            private int N(int limit)
            {
                seed = unchecked(1664525u * seed + 1013904223u);
                return (int)((seed >> 16) % limit);
            }

            private void Spill(int slice, bool warm)
            {
                for (int y=0;y<H;y++)
                for (int x=0;x<W;x++)
                {
                    int dx = x + (slice%3-1)*W - 8;
                    int dy = y + (slice/3-1)*H - (warm ? 14 : 7);
                    int radius = warm ? 17 : 14;
                    float t = 1 - Mathf.Sqrt(dx*dx + dy*dy*.74f) / radius;
                    if (t <= 0) continue;
                    float weight = t*t*(warm ? 190 : 105);
                    Dot(x,y,warm ? 0xffad4a : 0x4bf0cf,(byte)weight);
                }
            }

            private void Shadow()
            {
                Span(3,20,10,Ink,82);Span(1,21,14,Ink,148);
                Span(2,22,12,Ink,194);Span(4,23,10,Ink,125);
            }

            private void Dot(int x,int y,int rgb,byte alpha=255)
            {
                if ((uint)x >= W*across || (uint)y >= H*down) return;
                // Draw each tree once across its atlas slots, including trees
                // whose nine slices straddle the end of a texture row.
                int slot = frame;
                if (across>1)
                {
                    slot += y/H*across + x/W;
                    x %= W; y %= H;
                }
                pixels[(slot / Columns * H + H-1-y) * Width + slot % Columns * W+x] =
                    new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,alpha);
            }
            private void Span(int x,int y,int width,int rgb,byte alpha=255)
            {
                for(int j=0;j<width;j++) Dot(x+j,y,rgb,alpha);
            }
            private void Rect(int x,int y,int width,int height,int rgb)
            {
                for(int j=0;j<height;j++) Span(x,y+j,width,rgb);
            }
            private void Stroke(int x,int y,int u,int v,int rgb,int width=1)
            {
                int steps = Math.Max(1,Math.Max(Math.Abs(u-x),Math.Abs(v-y)));
                for (int j=0;j<=steps;j++)
                    Span(x+(u-x)*j/steps,y+(v-y)*j/steps,width,rgb);
            }

            private void Peat(int v)
            {
                Rect(0,0,W,H,soil[1]);
                for(int x=0;x<W;x++)
                {
                    int seam= (x+v*2)%13<3 ? 1 : 0;
                    for(int y=6;y<H;y++)
                    {
                        int d=y+seam;
                        int tone=d<10?0:d<12?2:d<15?3:d<17?1:d<20?2:d<22?1:0;
                        if(N(7)==0)tone++;
                        Dot(x,y,soil[tone]);
                    }
                    float angle = (v + x / (float)W) * Mathf.PI / 4;
                    int lip = 6 + Mathf.RoundToInt(2f * Mathf.Sin(2 * angle)
                        + 1.4f * Mathf.Cos(3 * angle)) + N(2);
                    Rect(x,0,1,lip,g[3]);
                    Rect(x,lip-2,1,3,g[1]);
                    Rect(x,lip-3,1,2,g[5]);
                    if(N(3)!=0)Dot(x,lip-3,g[6]);
                    if(N(3)==0)Rect(x,lip-2,1,3+N(4),g[2]);
                    if(N(6)==0)
                    {
                        int end=Math.Min(21,lip+4+N(10));
                        Stroke(x,lip-1,x-2,end,soil[4]);
                        Stroke(x,lip-1,x,lip+3,soil[5]);
                        if(end>13)Stroke(x,lip+3,x-4,end-2,soil[4]);
                    }
                }
                if (v==2 || v==4 || v==7)
                {
                    Moss(5+N(7),6+N(3),4);
                    Span(3,19,5,soil[3]);Span(4,18,3,soil[4]);
                }
                Span(3+N(7),14,3,soil[4]);
                Span(N(9),20,3,soil[3]);
            }

            // One continuous curve spans twelve bank cells. The coordinates
            // carry across straight sections, with corners rounded separately.
            private static int Shelf(int phase, int sample, int pitch)
            {
                float a = (phase + sample / (float)pitch) * (2 * Mathf.PI / WaterPatterns);
                return Mathf.Clamp(Mathf.RoundToInt(3.2f + 2.2f * Mathf.Sin(3*a + .35f)
                    + 1.3f * Mathf.Cos(5*a) + .6f * Mathf.Sin(7*a)), 1, 6);
            }

            private void Pool(int connected,bool spent,int variant)
            {
                Rect(0,0,W,H,spent?soil[2]:water[3]);
                for(int i=0;i<(spent?8:5);i++)
                {
                    int x=N(16),y=N(24);
                    Span(x,y,N(7)+1,spent?soil[1+N(3)]:water[2+N(3)]);
                    if(spent)Stroke(x,y,x-2,y+2,soil[1]);
                    else if(i==0 && N(3)==0)Span(x-3,y+1,1+N(6),water[5]);
                }
                if(!spent && N(3)!=0) {
                    int y=4+N(16);
                    int x=N(11);
                    Span(x,y,4+N(7),water[4]);Span(x-2,y+1,2+N(5),water[5]);
                    if(N(3)==0)Span(3,y-1,2,water[6]);
                }
                // A narrow tongue of turf can cover an edge, never the wet center.
                // Corners recede into the cell by a quarter arc instead of meeting
                // at right angles. Preserve an open ribbon across every joined side.
                bool n=(connected&1)==0, e=(connected&2)==0, s=(connected&4)==0, w=(connected&8)==0;
                if (!n && !e && !s && !w) return;
                for (int y=0;y<H;y++)
                for (int x=0;x<W;x++)
                {
                    int u=w && e ? Math.Min(x,15-x) : w ? x : e ? 15-x : 30;
                    int v=n && s ? Math.Min(y,23-y) : n ? y : s ? 23-y : 30;
                    int side = Shelf(variant,y,H);
                    if (w && e) side = Math.Min(side,3);
                    int edge = Shelf(variant,x,W);
                    bool north = n && (!s || y<12) && v <= u+2;
                    if (north) edge++;
                    int distance=Math.Min(u-side,v-edge);
                    if (u<8 && v<10)
                    {
                        int dx=8-u, dy=10-v;
                        distance=Math.Min(distance,6-(int)Math.Sqrt(dx*dx+dy*dy));
                    }
                    if (distance>3) continue;
                    int depth=distance+(N(7)==0?1:0);
                    if (depth<0)
                    {
                        int land=north ? soil[1+N(2)] : g[N(5)==0?4:3];
                        Dot(x,y,land);
                    }
                    else if(depth==0) Dot(x,y,north?soil[1]:g[N(3)==0?6:2]);
                    else if(depth==1) Dot(x,y,soil[0]);
                    else if(depth==2) Dot(x,y,spent?soil[3]:water[1]);
                    else if(N(4)==0) Dot(x,y,spent?soil[4]:water[5]);
                }
                if (spent) return;
                if (n)
                {
                    Span(N(9),8+N(2),2+N(4),water[4]);
                    if(variant%3==0)Span(2+N(10),11,3,water[5]);
                }
                // Small rafts of duckweed and isolated reflective stones break up
                // the remaining long straight cuts. They carry no item silhouette.
                if (variant%4==0 || (w || e) && variant%3==1)
                {
                    int x=w?6:e?9:4+N(8), y=s?15:n?10:12;
                    for(int i=0;i<4;i++)
                    {
                        int a=x+N(10)-5,b=y+N(7)-3,size=2+N(4);
                        Span(a,b+1,size,water[1]);Span(a-1,b,size+1,g[2]);
                        Span(a,b-1,size-1,g[5]);Dot(a,b-1,g[6]);
                    }
                }
                if (s && variant%3==2)
                {
                    int x=4+N(8),y=18+N(3);
                    Span(x-4,y,9,water[1]);Span(x-3,y-1,7,stone[1]);
                    Span(x-2,y-2,5,stone[3]);Span(x-1,y-3,3,stone[4]);
                    Span(x-6,y+1,4,water[5]);
                }
            }

            private void Walk(int mask)
            {
                // Direction bits match the catalog's observed N/E/S/W connections.
                bool ns=(mask&5)!=0, ew=(mask&10)!=0 || !ns;
                if(ns)
                {
                    int a=(mask&1)!=0?0:6, b=(mask&4)!=0?24:18;
                    Rect(2,a,13,b-a,wood[0]);Rect(3,a,10,b-a,wood[1]);
                    for(int y=a;y<b;y+=4)
                    {
                        Rect(2,y,12,3,wood[3+N(2)]);Span(2,y,11,wood[5]);
                        Span(5+N(5),y+1,2+N(2),wood[2]);Dot(3,y+1,Ink);Dot(12,y+1,Ink);
                    }
                }
                if(ew)
                {
                    int a=(mask&8)!=0?0:ns?2:1, b=(mask&2)!=0?16:ns?14:15;
                    Rect(a,5,b-a,15,wood[0]);Rect(a,6,b-a,11,wood[2]);
                    Span(a,18,b-a,wood[2]);
                    for(int x=a;x<b;x+=4)
                    {
                        int width=Math.Min(b-x,3);
                        Rect(x,6,width,11,wood[3+N(2)]);Rect(x,6,1,10,wood[5]);
                        Rect(x+1,9+N(3),1,3,wood[3]);
                        Dot(x+1,7,Ink);Dot(x+1,15,Ink);Span(x,17,width,wood[1]);
                    }
                }
                if(mask==10 || mask==5)return;
                int post=(mask&8)==0?1:11;
                Rect(post,3,4,7,Ink);
                Rect(post+1,3,2,6,wood[3]); Span(post,3,4,wood[6]);
                Span(post,6,4,0x59b597);Span(post+1,7,3,0x236359);
            }

            private void Moss(int x,int y,int size)
            {
                for(int i=-size;i<=size;i++)
                {
                    int h=N(3)+1+(size-Math.Abs(i))/2,fringe=N(3)==0?N(9):1;
                    Rect(x+i,y-h,1,h+fringe+1,g[0]);
                    Rect(x+i,y-h,1,h,g[2]);
                    Rect(x+i,y-h,1,1+N(2),g[5]);
                    if(N(3)!=0)Dot(x+i,y-h,dusk?wood[5]:g[7]);
                    if(fringe>1)Rect(x+i,y,1,fringe-1,g[4]);
                    if(fringe>4)Dot(x+i,y+fringe-2,g[6]);
                }
            }

        }
    }
}

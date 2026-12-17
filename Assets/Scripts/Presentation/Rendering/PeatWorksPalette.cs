using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // One point-sampled sheet for both lighting states. All drawing happens once
    // per renderer, entirely in logical pixels. No game RNG, no per-cell textures.
    internal sealed class PeatWorksPalette : IDisposable
    {
        internal const int Meadow = 0, Paving = 32, Wall = 36, Bank = 40, Rush = 48,
            Snag = 52, Planks = 64, Mire = 80, WaterPatterns = 8, Spent = Mire + WaterPatterns * 16;
        private const int Ripple = Spent + 16, W = 16, H = 24, Columns = 32;
        internal const int Footing = Ripple + WaterPatterns * 3, Glimmer = Footing + 1, Lamp = Glimmer + 9;
        internal const int LitFooting = Lamp + 9;
        private const int Count = ((LitFooting + 1 + Columns - 1) / Columns) * Columns;
        private const int Width = W * Columns, Height = H * (2 * Count / Columns);
        private readonly Texture2D sheet;
        private readonly Tile[] tiles = new Tile[Count * 2];
        private readonly Sprite[] sprites = new Sprite[Count * 2];

        internal PeatWorksPalette()
        {
            var pixels = new Color32[Width * Height];
            new Painter(pixels, false).Draw();
            new Painter(pixels, true).Draw();
            sheet = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "Peat Works relief", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            sheet.SetPixels32(pixels);
            sheet.Apply(false, true);
        }

        private Sprite Frame(int slot)
        {
            if (sprites[slot]) return sprites[slot];
            var rect = new Rect(slot % Columns * W, slot / Columns * H, W, H);
            var sprite = Sprite.Create(sheet, rect, new Vector2(.5f,.5f), W, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            sprite.name = "Peat Works " + slot;
            return sprites[slot] = sprite;
        }

        internal Tile Get(int index, bool evening)
        {
            int page = evening ? Count : 0, slot = page + index;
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
            Release(sheet);
        }

        private static void Release(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        private sealed class Painter
        {
            private readonly Color32[] pixels;
            private readonly bool dusk;
            private readonly int[] g, water, soil, wood, stone;
            private readonly int page;
            private const int Ink = 0x141826;
            private int frame, ox, oy;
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
                for (int i=0;i<32;i++) { Start(Meadow+i,i); Grass(i); }
                for (int i=0;i<4;i++)
                {
                    Start(Paving+i,i); Masonry(false);
                    Start(Wall+i,i); Masonry(true);
                    Start(Rush+i,i); Reeds(i);
                }
                for (int i=0;i<8;i++) { Start(Bank+i,i); Peat(i); }
                for (int i=0;i<12;i++)
                {
                    Start(Snag+i,i/6);
                    ox = (i%3)*W; oy = (i%6/3)*H;
                    Tree(i>=6);
                }
                Start(Footing,0);
                Shadow();
                if (dusk)
                {
                    Start(LitFooting,0); Spill(4,true); Shadow();
                    for (int i = 0; i < 9; i++)
                    {
                        Start(Glimmer+i,i); Spill(i,false);
                        Start(Lamp+i,i); Spill(i,true);
                    }
                }
                for (int connections=0;connections<16;connections++)
                {
                    Start(Planks+connections,connections); Walk(connections);
                    Start(Spent+connections,connections); Pool(connections,true);
                    for (int v=0;v<WaterPatterns;v++)
                    {
                        Start(Mire+v*16+connections,v); Pool(connections,false);
                        if (connections!=15) continue;
                        for (int t=0;t<3;t++)
                        {
                            Start(Ripple+v*3+t,v); Pool(15,false);
                            int y = 5+(v*5)%14;
                            Span(7-t,y-t,2+t*2,water[5]);
                            Span(6-t*2,y+1,2,water[6-t/2]);
                            Span(9+t*2,y+1,2,water[5]);
                            Span(7-t,y+2+t,2+t*2,water[5]);
                        }
                    }
                }
            }

            private void Start(int index, int variant)
            {
                frame = page + index; ox = oy = 0;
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
                x -= ox; y -= oy;
                if ((uint)x >= W || (uint)y >= H) return;
                pixels[(frame / Columns * H + H-1-y) * Width + frame % Columns * W+x] =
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

            private void Grass(int variant)
            {
                Rect(0,0,16,24,g[3]);
                // Low-contrast islands break the stamp without outlining each cell.
                for(int n=0;n<4;n++)
                {
                    int x=N(19)-4, y=N(24), w=2+N(8);
                    Span(x,y,w,g[4]);Span(x+2,y-1,w-2,g[4]);
                    Span(x-2,y+1,w,g[4]);Span(x+1,y+2,w/2,g[4]);
                }
                for(int i=0;i<6;i++)
                {
                    int x=N(16),y=N(24);
                    Span(x,y,1+N(3),g[N(3)==0?2:4]);Dot(x+1,y-1,g[5]);
                }
                if(variant%3!=0)return;
                int cx=4+N(8),cy=6+N(16);
                if (variant==6 || variant==15 || variant==30)
                {
                    // A low fan where the turf is torn. No tall stem or loot glint.
                    for(int j=0;j<6;j++)
                    {
                        int u=cx-6+N(13),v=cy-1-N(6);
                        Stroke(cx,cy,u,v,g[2],2);Stroke(cx,cy-1,u,v-1,g[5]);
                        Dot(u,v-1,g[6]);
                    }
                    return;
                }
                Span(cx-3,cy,7,g[2]);
                for(int k=-2;k<=2;k++)
                {
                    int height=1+N(4),end=cx+k*2;
                    Stroke(cx+k,cy,end,cy-height,g[2]);
                    Dot(end,cy-height-1,g[6]);
                }
                if(variant==9 || variant==24)
                {
                    for(int j=0;j<3;j++) {
                        int x=cx-3+j*3,y=cy-3-N(4);
                        Stroke(x,cy-1,x,y,g[5]);
                        Span(x-1,y,2,dusk?0xa1b78b:0xffe59c);
                        Dot(x,y-1,dusk?0xe0c594:0xfff0c9);
                    }
                }
            }

            private void Masonry(bool wall)
            {
                Rect(0,0,W,H,stone[wall?0:1]);
                for(int y=0;y<24;y+=6)
                for(int x=y%12==0?0:-4;x<16;x+=8)
                {
                    int tone=wall ? (y<7?3:1+N(2)) : 2;
                    Rect(x,y,7,5,stone[tone]);
                    Span(x,y,7,stone[tone+1]);
                    Span(x+1,y+1,2+N(4),stone[tone+1]);
                    Dot(x+N(7),y+4,stone[1]);
                    if(wall)Span(x,y+5,8,stone[0]);
                }
                if(!wall)return;
                Span(0,6,16,Ink);
                for(int j=0;j<8;j++)
                {
                    int u=N(16),v=N(4);
                    Span(u,v,N(5)+1,g[1]);Span(u,v-1,3,g[4]);
                    if(j%2==0)Span(u,v-2,2,g[6]);
                }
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
                    int lip=4+N(4);
                    Rect(x,0,1,lip,g[4]);
                    Dot(x,lip-1,g[2]);Dot(x,lip,g[1]);
                    if(x%3==0)Dot(x,lip+1,g[2]);
                    Span(x,N(4),1+N(2),g[5+N(2)]);
                    if(N(4)==0)
                    {
                        int end=10+N(9);
                        Stroke(x,lip-1,x-1,end,soil[4]);
                        Stroke(x,lip-1,x,lip+3,soil[5]);
                        if(end>13)Stroke(x,lip+3,x-3,end-2,soil[4]);
                    }
                }
                Span(3+N(7),14,3,soil[4]);
                Span(N(9),20,3,soil[3]);
            }

            private void Pool(int connected,bool spent)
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
                // The north bank faces the camera. Side edges stay narrow and the
                // south lip is short, leaving the middle of a single pool readable.
                if((connected&1)==0) {
                    Rect(0,0,W,4,soil[0]);Span(0,1,16,soil[2]);
                    for(int x=0;x<W;x++){
                        int y=3+N(3);
                        Rect(x,3,1,y-2,spent?soil[1]:water[1]);
                        if(N(4)==0)Dot(x,y+1,spent?soil[4]:water[5]);
                    }
                    if(!spent) {
                        Span(N(8),5+N(2),3+N(6),water[4]);
                        Span(N(11),7+N(3),2+N(3),water[5]);
                    }
                }
                if((connected&4)==0){
                    Span(0,23,W,g[2]);Span(0,22,W,soil[1]);
                    for(int x=0;x<W;x++)if(N(3)==0) Dot(x,21,spent?soil[4]:water[5]);
                }
                for(int side=0;side<2;side++)
                {
                    if((connected&(side==0?8:2))!=0)continue;
                    int start=side==0?0:15,sign=side==0?1:-1;
                    for(int y=0;y<H;y++)
                    {
                        int outcrop = 1 + (y%11<5 ? 1 : 0) + N(2);
                        for (int i=0;i<outcrop;i++) Dot(start+i*sign,y,i==0?g[3]:g[2]);
                        Dot(start+outcrop*sign,y,soil[2]);
                        Dot(start+(outcrop+1)*sign,y,spent?soil[3]:water[1]);
                        if(N(5)==0)Span(start+5*sign,y,2,spent?soil[4]:water[5]);
                        if(N(4)==0)Dot(start+sign,y,g[5]);
                    }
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

            private void Reeds(int variant)
            {
                Span(1,22,14,Ink,115); Span(4,23,10,Ink,85);
                for(int j=0;j<8;j++)
                {
                    int x=3+N(10),tip=x+(x<8?-1:1)*(1+N(3)),y=6+N(13);
                    Stroke(x,21,tip,y,g[1],2);
                    Stroke(x,20,tip,y,g[5]);
                    Stroke(tip,y,tip,y+2,g[7]);
                }
                for(int k=0;k<3;k++)
                {
                    int x=3+4*k+N(2),y=4+N(7);
                    Stroke(x+1,21,x,y,g[1],2);Stroke(x,20,x,y,g[6]);
                    Rect(x-1,y-3,3,5,soil[1]);Rect(x-1,y-3,2,4,soil[5]);
                    Rect(x-1,y-3,1,3,wood[6]);
                    if(!dusk || k!=variant%3)continue;
                    for(int t=-4;t<=4;t++)for(int u=-4;u<=4;u++)
                    {
                        int d=t*t+u*u;
                        if(d<=16) Dot(x+t,y-2+u,0x48d8b6,(byte)(8+(16-d)*6));
                    }
                    Rect(x-1,y-3,2,3,0x79f1cc);Dot(x,y-3,0xe8ffdd);
                }
            }

            private void Limb(int x,int y,int tx,int ty,int width)
            {
                Stroke(x,y,tx,ty,Ink,width);
                Stroke(x+1,y,tx+1,ty,wood[2],Math.Max(1,width-2));
                if(width>2)Stroke(x+1,y-1,tx+1,ty-1,wood[4],Math.Max(1,width/3));
                if(width>4)Stroke(x+2,y-2,tx+2,ty-1,wood[5]);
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

            private void Tree(bool bent)
            {
                // Draw a whole 48 by 48 snag at once in logical space. Each
                // clipped slice repeats exactly the same strokes and seed.
                Span(12,44,31,Ink,80);Span(14,45,29,Ink,118);Span(17,46,23,Ink,83);
                int bend=bent?26:16;
                Limb(20,43,bend,29,8);
                Limb(bend,30,20,18,6);
                Limb(20,19,bent?15:24,6,4);
                Limb(22,19,32,bent?12:15,4);
                Limb(32,bent?12:15,39,10,3);
                Limb(38,10,40,3,2);
                Limb(38,10,45,7,2);
                Limb(32,14,31,7,2);
                Limb(31,8,28,5,1);
                Limb(21,23,9,bent?16:21,4);
                Limb(9,bent?16:21,4,11,3);
                Limb(6,15,1,14,2);
                Limb(10,bent?16:21,12,9,2);
                Limb(12,9,9,6,1);
                Limb(20,19,bent?24:17,12,2);
                Limb(bend,30,35,25,4);
                Limb(35,25,38,21,2);
                Limb(36,24,43,23,2);
                Limb(21,39,16,44,4);
                Limb(25,37,29,43,4);
                Limb(27,43,34,45,2);
                Rect(bent?16:25,5,3,2,wood[6]);
                Rect(bend+2,30,2,4,wood[1]);
                Dot(bend+2,29,wood[6]);
                for(int i=0;i<5;i++)Span(21+N(3),34+N(6),2,wood[2]);
                Moss(10,bent?16:20,bent?7:5);Moss(35,bent?12:14,bent?5:8);Moss(bend+2,29,3);
                if(!bent)Moss(40,8,4);
                else Moss(18,14,4);
                Moss(22,40,3);Moss(37,25,3);
                // Shelf fungi on the sheltered side, never a leafy crown on dead timber.
                for(int i=0;i<3;i++)
                {
                    int p=bend+4-i,q=32+3*i;
                    Span(p,q,5-i,soil[1]);Span(p,q-1,5-i,soil[5]);Span(p+1,q-2,3-i,wood[6]);
                }
                for(int j=0;j<8;j++) {
                    int x=15+N(18),v=40+N(4);
                    Stroke(x,45,x-1,v,g[2]);Dot(x-1,v,g[6]);
                }
            }
        }
    }
}

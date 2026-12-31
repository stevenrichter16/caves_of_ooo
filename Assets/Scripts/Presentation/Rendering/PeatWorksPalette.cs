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
            Shade = Wall + WallPatterns * 16, Bank = Shade + 16, BankPatterns = 19, Rush = Bank + BankPatterns,
            TreeCount = 6, TreeSlices = 9, Root = 7, Snag = Rush + RushCount,
            TreeShade = Snag + TreeCount * TreeSlices, Planks = TreeShade + 6,
            WalkPatterns = 5, Mire = Planks + WalkPatterns*16, WaterPatterns = 12, Spent = Mire + WaterPatterns * 16;
        private const int Ripple = Spent + 16, W = 16, H = 24, Columns = 32;
        internal const int Footing = Ripple + WaterPatterns * 3, Glimmer = Footing + 1,
            ReedSkirts = 6, Lamp = Glimmer + 9 * ReedSkirts;
        internal const int LitFooting = Lamp + 9;
        internal const int Traveler = LitFooting + 1, Toad = Traveler + 1, Snake = Toad + 1;
        internal const int Rig = Snake + 1, FieldCase = Rig + 2, Locker = FieldCase + 2, Strainer = Locker + 1;
        internal const int RearWood = CutEnd;
        private const int Apron = RearWood + TreeCount*3;
        internal const int ChoirLog = Apron + 24;
        // Retain the four supply states on opaque turf when a visitor
        // needs the foreground. Leave the original frame numbers intact.
        internal const int MineralBed = MossEnd, LastBrine = MineralBed+64;
        internal const int DrySalt = LastBrine+16, DampSalt = DrySalt+16;
        private const int Count = ((DampSalt + 16 + Columns - 1) / Columns) * Columns;
        private const int Width = W * Columns, Height = H * (2 * Count / Columns);
        // Slot bounds for liquid in the unlocked front layer. The same
        // palette contains animals, with identical quad size and pivot.
        internal static Vector4 WetPage => new(Columns,Count/Columns,Mire,Footing);
        // The copse keeps the shared brine sheet. Its four wet variants
        // start at frame 20 in FlatPixelBeatingMaterialsCatalog.
        internal static Vector4 SaltFrames => new(Salt,Bog,FlatPixelBeatingMaterialsCatalog.FrameCount,20);

        // Both endpoint palettes share a sheet. Reuse one small working page at
        // intermediate light levels rather than creating sprites for each tick.
        private readonly Texture2D sheet, twilight;
        internal readonly Texture2D BladeHeights;
        private readonly Tile[] tiles = new Tile[Count * 3];
        private readonly Sprite[] sprites = new Sprite[Count * 3];
        private readonly Color32[] endpoints = new Color32[Width * Height];
        private readonly Color32[] mixed = new Color32[Width * Height / 2];
        // The endpoints are already retained for twilight. A fall can borrow
        // the native frame from those same bytes instead of stalling Metal
        // to read it back. The changeable twilight page stays on its own path.
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Texture2D,PeatWorksPalette> sheets=new();
        readonly uint sheetRevision;

        internal static bool CopyBody(Texture2D atlas, Rect rect, int width, int height, Color32[] into)
        {
            if (width!=W || height!=H || rect.width!=W || rect.height!=H ||
                !sheets.TryGetValue(atlas,out var palette) || atlas.updateCount!=palette.sheetRevision)
                return false;
            int x=(int)rect.x,y=(int)rect.y;
            if (x!=rect.x || y!=rect.y || x<0 || y<0 || x%W!=0 || y%H!=0 ||
                x>Width-W || y>Height-H) return false;
            for (int row=0;row<H;row++)
                Array.Copy(palette.endpoints,x+(y+row)*Width,into,row*W,W);
            return true;
        }

        private int page;
        // The blended page contains thousands of frames for other places.
        // Keep a bounded index of the frames actually materialized on this
        // page. Include all frames of animated tiles, not just the rest pose.
        readonly int[] blendedFrames=new int[Count];
        int blendCount,fenStep;
        bool uploadBlend;
        internal bool Selective => fenStep>0;

        internal PeatWorksPalette()
        {
            // Day, dusk and the blended page all use the same brush strokes.
            // Record blade height while drawing, before a tip and a soil fleck
            // of the same colour become indistinguishable.
            BladeHeights = new Texture2D(Width, Height/2, TextureFormat.R8, false, true)
            {
                name = "Grass blade heights", hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat
            };
            new Painter(endpoints, false, BladeHeights.GetRawTextureData<byte>()).Draw();
            BladeHeights.Apply(false, true);
            new Painter(endpoints, true).Draw();
            sheet = Sheet(Height);
            sheet.SetPixels32(endpoints);
            sheet.Apply(false, true);
            sheetRevision=sheet.updateCount;
            sheets.Add(sheet,this);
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
            fenStep=0;
            uploadBlend=false;
            const int end = PeatWorksRelief.DuskSteps;
            if (step == 0 || step == end)
            {
                page = step == 0 ? 0 : Count;
                return;
            }
            page = 2 * Count;
            Mix(0,mixed.Length,step);
            twilight.SetPixels32(mixed);
            twilight.Apply(false,false);
        }

        void Mix(int start,int limit,int step)
        {
            const int end = PeatWorksRelief.DuskSteps;
            int day = end-step;
            for (int i=start;i<limit;i++)
            {
                var a = endpoints[i];
                var b = endpoints[i+mixed.Length];
                if (a.a == 0) { b.a = (byte)(b.a*step/end); mixed[i] = b; }
                else if (b.a == 0) { a.a = (byte)(a.a*day/end); mixed[i] = a; }
                else mixed[i] = new Color32((byte)((a.r*day+b.r*step)/end),
                    (byte)((a.g*day+b.g*step)/end), (byte)((a.b*day+b.b*step)/end),
                    (byte)((a.a*day+b.a*step)/end));
            }
        }

        void MixFrame(int index)
        {
            int start=index/Columns*H*Width+index%Columns*W;
            for (int y=0;y<H;y++,start+=Width) Mix(start,start+W,fenStep);
            uploadBlend=true;
        }

        internal void ShiftFenLight(int step)
        {
            fenStep=step;
            for(int i=0;i<blendCount;i++) MixFrame(blendedFrames[i]);
        }

        internal void FlushLight()
        {
            if (!uploadBlend) return;
            twilight.SetPixelData(mixed,0);
            twilight.Apply(false,false);
            uploadBlend=false;
        }

        internal static int LocalFrame(Rect rect)
            => ((int)rect.y/H*Columns+(int)rect.x/W)%Count;

        private Sprite Frame(int slot)
        {
            if (sprites[slot]) return sprites[slot];
            bool blending = slot >= Count * 2;
            int cell = blending ? slot - Count * 2 : slot;
            if (blending && ReferenceEquals(sprites[slot],null))
            {
                blendedFrames[blendCount++]=cell;
                if (Selective) MixFrame(cell);
            }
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

        // Some paths are worn straight into a grass tile. Remember the
        // actual material when creating each day, twilight or night frame.
        readonly System.Collections.Generic.Dictionary<Tile,DustSurface> footing = new();
        internal bool TryFooting(Tile tile, out DustSurface surface) => footing.TryGetValue(tile, out surface);

        // Identity check only. Looking at the ground beside a moving light
        // must never create a tile that was not submitted by the painter.
        internal bool IsLampSlice(Tile tile, int slice) => tile && tiles[page + Lamp + slice] == tile;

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
            else if((index>=Woodland && index<WoodlandEnd && (index<Broadleaf || (index-Broadleaf)%6<3))
                || (index>=WindEnd && index<WindEnd+TrimStride))
                tile=WindTile(index);
            else if (index >= GathererEnd && index < LandmarkEnd &&
                (index - GathererEnd) % LandmarkStride < LandmarkPose)
                tile = LandmarkWind(index);
            else if(index>=Spray && index<QuietSpray && (index-Spray)%4==0)
                tile=GroveMotion(slot,4,2.75f);
            else if (index==CourtWake || index==CourtWake+4)
                tile=GroveMotion(slot,4,1.7f);
            else if (index==HoistWorking || index==ShopForge)
                tile=GroveMotion(slot,4,index==ShopForge?5f:3f);
            else if (index==HearthMoss)
                tile=GroveMotion(slot,3,1.5f);
            else if (index==Voice || index==Voice+VoiceFrames)
                tile=GroveMotion(slot,VoiceFrames,3f);
            else if (index>=Pillar && index<ColdPillar)
                tile=GroveMotion(slot,PulseFrames,3f);
            else if (index==Seep)
                tile=GroveMotion(slot,SpringFrames,4f);
            else if (index>=Sundew && index<RaisedBed)
                tile=GroveMotion(slot,3,1.5f);
            else if (index>=Fern && index<Sway)
            {
                var plant=ScriptableObject.CreateInstance<SeasonalStandTile>();
                int off=page+Sway+index-Fern;
                var rest=Frame(slot);
                plant.breeze=new[]{rest,Frame(off),rest,Frame(off+16)};
                plant.speed=index<HealingLeaf ? 2.1f+(index-Fern)*.09f : 1.7f;
                tile=plant;
            }
            else if((index>=Reach && index<Reach+CurrentStride) || (index>=RushBed && index<RushBed+RushStride))
            {
                bool water=index<RushBed;
                int stride=water?CurrentStride:RushStride;
                var current=ScriptableObject.CreateInstance<SeasonalStandTile>();
                var middle=Frame(slot+stride);
                current.breeze=new[]{Frame(slot),middle,Frame(slot+2*stride),middle};
                current.speed=water?2.6f:1.8f+(index%4)*.22f;
                tile=current;
            }
            else if(index>=Bells && index<Bells+BellStride && (index-Bells)%3==0)
            {
                // Only taller clusters catch the breeze. No tilemap dirties or game ticks.
                var stand=ScriptableObject.CreateInstance<SeasonalStandTile>();
                var rest=Frame(slot);
                int pair=page+Bells+BellStride+2*((index-Bells)/3);
                var bend=Frame(pair);
                var lift=Frame(pair+1);
                stand.breeze=new[]{rest,rest,rest,bend,bend,rest,lift,rest};
                stand.speed=2.3f+(index-Bells)%5*.22f;
                tile=stand;
            }
            else if(index>=Heads && index<Heads+FieldStride)
            {
                var crop=ScriptableObject.CreateInstance<SeasonalStandTile>();
                var rest=Frame(slot);
                var lean=Frame(slot+FieldStride);
                var lift=Frame(slot+2*FieldStride);
                crop.breeze=index==Grazer
                    ? FlatBlinkAtlas.WithShortBlink(new[]{rest,rest,rest,lift,rest,lean,lean,rest},3)
                    : new[]{rest,rest,lean,lift,lean,rest};
                crop.speed=index==Grazer ? 3f*FlatBlinkAtlas.BlinkRate : 3f;
                tile=crop;
            }
            else if(index>=Dapple && index<Dapple+LeafStride)
            {
                var leaves=ScriptableObject.CreateInstance<SeasonalStandTile>();
                var middle=Frame(slot+LeafStride);
                leaves.breeze=new[]{middle,middle,Frame(slot),middle,Frame(slot+2*LeafStride),middle};
                leaves.speed=3f;
                tile=leaves;
            }
            else if(index>=Roots && index<Roots+RootForms)
            {
                var mat=ScriptableObject.CreateInstance<SeasonalStandTile>();
                var middle=Frame(slot+RootForms);
                mat.breeze=new[]{Frame(slot),middle,Frame(slot+2*RootForms),middle};
                mat.speed=index<Roots+4?3f:5f;
                tile=mat;
            }
            else if(index>=Shelf && index<Shelf+Forms)
            {
                var film=ScriptableObject.CreateInstance<SeasonalStandTile>();
                var one=Frame(slot+Forms);
                film.breeze=new[]{Frame(slot),one,Frame(slot+Forms*2),one};
                film.speed=4f;
                tile=film;
            }
            else if(index==WetMagpie)
            {
                var bird=ScriptableObject.CreateInstance<SeasonalStandTile>();
                var rest=Frame(slot);
                bird.breeze=FlatBlinkAtlas.WithShortBlink(new[]{rest,rest,rest,Frame(slot+1),Frame(slot+2),rest},4);
                bird.speed=4f*FlatBlinkAtlas.BlinkRate;
                tile=bird;
            }
            else if(index==Splash)
            {
                var splash = ScriptableObject.CreateInstance<SeasonalStandTile>();
                splash.breeze = new[]{Frame(slot),Frame(slot+1),Frame(slot+2),Frame(slot+3),Frame(slot+4),Frame(page+Cases)};
                splash.speed = 12f;
                splash.once = true;
                tile=splash;
            }
            else if(index==Eggs || index==Tails || index==Froglet)
            {
                var spawn = ScriptableObject.CreateInstance<SeasonalStandTile>();
                spawn.breeze = new[]{Frame(slot),Frame(slot+1),Frame(slot+2),Frame(slot+3)};
                spawn.speed = index==Tails ? 6f : 3f;
                tile=spawn;
            }
            else if (index==CapSingle || index==CapPair)
            {
                var cap = ScriptableObject.CreateInstance<SeasonalStandTile>();
                var still = Frame(slot);
                cap.breeze = new[]{still,still,Frame(slot+1),Frame(slot+2),Frame(slot+3),still,still,still};
                cap.speed = 4f;
                tile = cap;
            }
            else if(index is >= Duff and < Fern or >= CairnFloor and < CairnLip)
            {
                var floor=ScriptableObject.CreateInstance<ForestFloorTile>();
                floor.Stone=index>=CairnFloor;
                tile=floor;
            }
            else tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = Frame(slot);
            tile.name = tile.sprite.name;
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.colliderType = Tile.ColliderType.None;
            tile.flags = TileFlags.None;
            if (index is >= Footpath and < FieldSteps or >= FarmLane and < FootpathEnd
                or >= FieldLane and < FieldFence or >= BellTrail and < BellTree
                or >= CroftTread and < CroftSoil or >= Shingle and < DrawStone
                or >= Tracks and < Ribbon or >= CourtFoot and < CourtStone or >= CourtTrack and < CourtWall
                or >= Rutted and < LedgerEnd or >= Packing and < Setts or >= CoalDust and < CastFloor)
                footing[tile] = DustSurface.Path;
            else if (index is >= CroftSoil and < CroftTree or >= Furrow and < Stubble)
                footing[tile] = DustSurface.Soil;
            else if (index is >= OldStone and < RoadEnd or >= Setts and < CutStone)
                footing[tile] = DustSurface.None;
            return tiles[slot] = tile;
        }

        public void Dispose()
        {
            groveArt?.Dispose();
            foreach (var tile in tiles) Release(tile);
            foreach (var sprite in sprites) Release(sprite);
            Release(twilight);
            Release(BladeHeights);
            sheets.Remove(sheet);
            Release(sheet);
        }

        internal static void Release(Object obj)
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

            Unity.Collections.NativeArray<byte> heights;
            private int bladeRoot = -1;
            // Zero is soil. One reserves a fixed mineral pixel below the
            // first real blade height (85) on an occupied fen bed.
            private byte groundMask;

            internal Painter(Color32[] buffer, bool evening, Unity.Collections.NativeArray<byte> heights = default)
            {
                this.heights = heights;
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
                DrawCaps();
                DrawNursery();
                DrawShelf();
                DrawWoodland();
                DrawUnderstory();
                DrawFormation();
                DrawStrand();
                DrawFoundry();
                DrawStillcord();
                DrawMireRoots();
                DrawBower();
                DrawFields();
                DrawHaywater();
                DrawLamplight();
                DrawGatherer();
                DrawLandmarks();
                DrawOldRoad();
                DrawBells();
                DrawCrofts();
                DrawRiverMeadow();
                DrawGorge();
                DrawWood();
                DrawSummit();
                DrawVerge();
                DrawFootpaths();
                DrawReedMaze();
                DrawPeatCuts();
                DrawCuttings();
                DrawAprons();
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
                for (int i=0;i<BankPatterns;i++) { Start(Bank+i,i); Peat(i); }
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
                    WetTrunk(i,Snag,RearWood,WetWood);
                    Start(MossSnag+i*TreeSlices,i,3,3);
                    FenTree(i);
                    WetTrunk(i,MossSnag,MossBack,MossWet);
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
                    for(int strip=0;strip<WalkPatterns;strip++)
                    {
                        Start(Planks+16*strip+connections,strip*47+connections);
                        Walk(connections,strip);
                        if(connections is 2 or 8 or 10)
                        {
                            Start(EdgeStrip(strip,connections),strip*47+connections);
                            Walk(connections,strip,true);
                        }
                    }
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
                int index = (slot / Columns * H + H-1-y) * Width + slot % Columns * W+x;
                pixels[index] = new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,alpha);
                // A later stroke (a worn path, for example) erases the tag.
                if (!dusk) heights[index] = bladeRoot > y ? (byte)Math.Min(255,(bladeRoot-y)*85) : groundMask;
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
                // Broad beds of peat sag independently of the grassy lip. Sample
                // the same point at the right of one slice and left of the next.
                for(int x=0;x<W;x++)
                {
                    int i=v*(W-1)+x;
                    float t=i*(Mathf.PI*2/(BankPatterns*(W-1)));
                    int lip=6+Mathf.RoundToInt(1.6f*Mathf.Sin(3*t)+1.3f*Mathf.Cos(5*t)
                        +.9f*Mathf.Sin(11*t)+.65f*Mathf.Cos(23*t));
                    int sag=Mathf.RoundToInt(Mathf.Sin(5*t)+.65f*Mathf.Cos(13*t));
                    for(int y=0;y<H;y++)
                    {
                        int h=y-sag;
                        int earth=h<11?0:h<13?2:h<16?3:h<18?1:h<20?2:1;
                        int pigment=y<lip-3?g[3]:y==lip-3?g[5]:y<lip?g[1]
                            :y>=22?soil[0]:soil[earth];
                        Dot(x,y,pigment);
                    }
                    if(x==0 || x==W-1) continue;
                    if (N(3)!=0) Dot(x,lip-3,g[6]);
                    if (N(3)==0) Rect(x,lip-2,1,2+N(4),g[2]);
                    if (N(7)==0)
                    {
                        int end=Math.Min(21,lip+4+N(10));
                        Stroke(x,lip-1,Math.Max(1,x-2),end,soil[4]);
                        Stroke(x,lip-1,x,lip+3,soil[5]);
                        if(end>13) Stroke(x,lip+3,Math.Max(1,x-4),end-2,soil[4]);
                    }
                    if(N(3)==0) Dot(x,13+N(7),soil[2+N(2)]);
                }
                if (v is 1 or 2 or 6 or 11 or 15 or 18)
                    Moss(6+N(4),6+N(3),3);
                Span(2+N(9),13+N(3),2+N(3),soil[4]);
                Span(1+N(10),20,3,soil[3]);
            }

            // A low, continuous margin. Sample each axis once per column
            // or row of the atlas, never per pixel or at display time.
            private static int Shore(int phase, int sample, int pitch)
            {
                float a=(phase+sample/(float)pitch)*(2*Mathf.PI/WaterPatterns);
                return Mathf.RoundToInt(1f+.7f*Mathf.Sin(3*a+.35f)+.3f*Mathf.Cos(5*a));
            }

            readonly int[] shore=new int[W];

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
                // Every exposed edge meets the water at the same level.
                // Real raised peat is a separate object, never inferred from
                // the compass direction of a missing water neighbor.
                bool n=(connected&1)==0, e=(connected&2)==0, s=(connected&4)==0, w=(connected&8)==0;
                if (!n && !e && !s && !w) return;
                var turf=dusk?turfNight:turfDay;
                for (int x=0;x<W;x++) shore[x]=Shore(variant,x,W);
                for (int y=0;y<H;y++)
                {
                    int v=Math.Min(n?y:H,s?H-1-y:H);
                    int side=Shore(variant,y,H);
                    for (int x=0;x<W;x++)
                    {
                        int u=Math.Min(w?x:W,e?W-1-x:W);
                        if (u>4 && v>4) continue;
                        int d=Math.Min(u-side,v-shore[x]);
                        if (u+v<5) d=Math.Min(d,u+v-3);
                        if (d<0) Dot(x,y,turf[1+N(3)]);
                        else if (d==0) Dot(x,y,N(5)==0?turf[4]:g[1]);
                        else if (d==1) Dot(x,y,spent?soil[3]:water[N(4)==0?4:2]);
                        else if (d==2 && N(5)==0) Dot(x,y,spent?soil[4]:water[5]);
                    }
                }
                if (spent) return;
                if (n)
                {
                    Span(N(9),8+N(2),2+N(4),water[4]);
                    if(variant%3==0)Span(2+N(10),11,3,water[5]);
                }
                // Small rafts of duckweed and isolated reflective stones break up
                // the remaining long straight cuts. They carry no item silhouette.
                if (variant is 1 or 2 or 7 || (w || e) && variant is 5 or 10)
                {
                    int x=w?6:e?9:4+N(8), y=s?12+N(4):n?8+N(5):12;
                    for(int i=0;i<(w && e ? 2 : 4);i++)
                    {
                        int size=2+N(3);
                        int a=Math.Clamp(x+N(8)-4,5,12-size), b=y+N(7)-3;
                        Span(a,b+1,size,water[1]);Span(a-1,b,size+1,g[2]);
                        Span(a,b-1,size-1,g[5]);Dot(a,b-1,g[6]);
                    }
                }
                if (s && variant is 4 or 10)
                {
                    int x=4+N(8),y=17+N(3);
                    Span(x-4,y,9,water[1]);Span(x-3,y-1,7,stone[1]);
                    Span(x-2,y-2,5,stone[3]);Span(x-1,y-3,3,stone[4]);
                    Span(x-6,y+1,4,water[5]);
                }
            }

            // Saw a continuous run from one strip of timber. All cells in the
            // same row share the board heights and edge colours. Only actual
            // outer edges have rails. The different lengths break up the grid.
            private void Walk(int mask,int strip=0,bool keepGrain=false)
            {
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int top=n?0:3, bottom=s?H:20;
                int core=dusk?0x684644:0x936440, light=dusk?0x936359:0xbe8d5d;
                int dark=dusk?0x382a35:0x523929, wear=dusk?0x75504c:0xa3754f;
                int shade=dusk?0x563740:0x805638;
                // A narrow east-west run is laid crosswise. Wider decks
                // share unbroken courses across all their internal seams.
                if(!keepGrain && !n && !s && (e || w))
                {
                    Rect(0,top,W,17,core);
                    for(int x=0;x<W;x++)
                    {
                        int p=(strip*W+x)%17;
                        int tone=p is 3 or 9 or 15 ? dark : p is 4 or 10 ? light : p<8 ? core : wear;
                        if(x==0 || x==15) tone=core;
                        Rect(x,5,1,13,tone);
                        if(x==0 || x==15 || tone==dark) continue;
                        int y=6+N(8);
                        Rect(x,y,1,2+N(3),tone==light?wear:shade);
                        if(p is 1 or 6 or 12) {Dot(x,6,dark); Dot(x,16,dark);}
                    }
                    Span(0,top,W,Ink);Span(0,4,W,light);Span(0,18,W,light);
                    Span(0,19,W,dark);Span(0,20,W,shade);Span(0,21,W,Ink);Span(0,22,W,Ink,96);
                    if(!w) Rail(0,1);
                    if(!e) Rail(15,-1);
                    return;
                }
                // Keep the end pixels on either axis free of knots and fasteners.
                for(int y=top;y<bottom;y++)
                {
                    int course=(strip*H+y)%29;
                    bool joint=course is 3 or 9 or 16 or 21 or 27;
                    bool lip=course is 4 or 10 or 17 or 22 or 28;
                    int tone=joint?dark:lip?light:course<3 || course>16 && course<21?wear:core;
                    if(y==0 || y==H-1) tone=core;
                    Span(0,y,W,tone);
                    if(y==0 || y==H-1 || joint) continue;
                    int grain=2+N(8);
                    Span(grain,y,2+N(4),lip?wear:N(3)==0?shade:wear);
                    if(N(7)==0) Dot(1+N(14),y,light);
                }
                if(!n) { Span(0,top,W,Ink);Span(0,top+1,W,light); }
                if(!s)
                {
                    Span(0,bottom-1,W,dark);Span(0,bottom,W,shade);
                    Span(0,bottom+1,W,Ink);Span(0,bottom+2,W,Ink,96);
                }
                if(!w) Rail(0,1);
                if(!e) Rail(15,-1);
                void Rail(int x,int dx)
                {
                    int end=s?H:bottom+2;
                    Rect(x,top,1,end-top,Ink);
                    Rect(x+dx,top,1,end-top,light);
                    Rect(x+2*dx,top,1,end-top,dark);
                    int pin=x+3*dx;
                    for(int y=top+3;y<bottom-1;y++)
                        if ((strip*H+y)%7==2) Dot(pin,y,dark);
                    if(!n || !s || strip==(x==0?1:3))
                    {
                        int at=!n?top+2:!s?bottom-5:9;
                        int l=x==0?0:12;
                        Rect(l,at,4,4,Ink);
                        Span(l,at+1,4,Patina);Span(l,at+2,4,0x175351);
                        Dot(l+1,at+1,0x80baa0);
                    }
                }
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

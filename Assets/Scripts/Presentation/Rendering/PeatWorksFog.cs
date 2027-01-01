using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using Object = UnityEngine.Object;
using Perf = CavesOfOoo.Rendering.EnvironmentSpriteRenderer.Perf;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace CavesOfOoo.Rendering
{
    // One pixel-aligned sheet in world space. A remembered cell is opaque:
    // changes below it cannot show through. The nearby fringe only shades
    // disclosed pixels. Never sample the framebuffer, light map or occupants.
    internal sealed class PeatWorksFog : IDisposable
    {
        private const int W = 16, H = 24, Width = Zone.Width * W, Height = Zone.Height * H;
        private const int Unknown = 0, Memory = 1, Sight = 2;
        private const int Neighbours = (1 << 18) - 1, FullSight = 0x2aaaa;
        private readonly SpriteRenderer layer;
        private readonly Sprite sprite;
        private readonly Texture2D sheet;
        internal Texture2D Veil => sheet;
        private Color32[] pixels;
        private readonly byte[] billows = new byte[Width * Height];
        private SeenTerrain[] surfaces;
        private string district;
        private bool causeway, gorge;
        private Formation slope,summit;
        private OverwritVerge verge;
        private readonly int[] drawn = new int[Zone.Width * Zone.Height];
        private readonly byte[] visibility = new byte[Zone.Width * Zone.Height];
        private readonly PeatWorksPalette atlas;
        private readonly BeatingRelief flats;
        private MemoryGrades saltMemory;
        private GrovePixels groveMemory;
        private bool woodland;
        private bool Cave => atlas==null && flats==null;
        private bool changed, firstPass, legacy;

        internal PeatWorksFog(Transform grid, PeatWorksPalette palette, BeatingRelief salt=null)
        {
            atlas = palette;
            flats = salt;
            sheet = new Texture2D(Width,Height,TextureFormat.RGBA32,false)
            {
                name = Cave ? "Mist below ground" : flats!=null ? "Salt haze" : "Mist over peat", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            sprite = Sprite.Create(sheet,new Rect(0,0,Width,Height),Vector2.zero,W,0,SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            var go = new GameObject(Cave ? "Cave fog" : flats!=null ? "Beating fog" : "Peat Works fog") { layer = GameplayRenderLayers.WorldLayer };
            go.transform.SetParent(grid,false);
            layer = go.AddComponent<SpriteRenderer>();
            layer.enabled = false;
            layer.sortingOrder = 4; // Above terrain, below actors and targeting.
            layer.sprite = sprite;
            MakeBillows();
        }

        internal bool Tracks(Zone zone)
            => surfaces!=null && ReferenceEquals(surfaces,zone?.LastSeenTerrain);

        internal void Begin(Zone zone, bool markedGrove=false)
        {
            if (Tracks(zone)) return;
            district = zone.ZoneID;
            causeway = zone.HasCauseway;
            gorge = PeatWorksRelief.IsGorge(zone);
            slope = PeatWorksRelief.SlopeOf(zone);
            summit = PeatWorksRelief.SummitOf(zone);
            verge = OverwritVerge.For(zone);
            legacy = zone.LastSeenTerrain == null;
            if (flats?.OpenFlats==true) saltMemory ??= new MemoryGrades();
            woodland = markedGrove && atlas!=null && flats==null;
            if (woodland) groveMemory ??= new GrovePixels(billows);
            else pixels ??= new Color32[Width * Height];
            firstPass = true;
            surfaces = zone.LastSeenTerrain ??= new SeenTerrain[Zone.Width * Zone.Height];
            Array.Fill(drawn,-1);
        }

        internal void Hide() { if (layer) layer.enabled = false; }

        // Only for a neighbor added by the join radius. A hidden cell has
        // no live material joins. Its remembered edges are still painted
        // in Present using the adjacent last-seen surfaces.
        internal bool StayedHidden(int index, Cell cell) =>
            !firstPass && !legacy && cell is { IsVisible:false } &&
            visibility[index]==State(cell);

        // Wait until every visible cell has published its surface. A join
        // between observations must not depend on the order they were drawn.
        internal void Present(Zone zone, HashSet<int> dirty = null)
        {
            long started=Stopwatch.GetTimestamp();
            if (woodland) groveMemory.Count = 0;
            if (firstPass || dirty == null)
            {
                // Read each sight flag once, even though nine cells share it.
                for (int y=0; y<Zone.Height; y++)
                    for (int x=0; x<Zone.Width; x++)
                        visibility[y*Zone.Width+x] = (byte)State(zone.GetCell(x,y));
                for (int y=0; y<Zone.Height; y++)
                    for (int x=0; x<Zone.Width; x++) Paint(x,y);
            }
            else
            {
                foreach (int key in dirty)
                    visibility[key]=(byte)State(zone.GetCell(key % Zone.Width,key / Zone.Width));
                foreach (int key in dirty) Paint(key % Zone.Width,key / Zone.Width);
            }
            if (changed)
            {
                if (woodland) groveMemory.Draw(sheet,atlas);
                long beforeUpload=Stopwatch.GetTimestamp();
                if (!woodland) sheet.SetPixelData(pixels,0);
                sheet.Apply(false,false);
                Perf.FogUploads++;
                Perf.FogUploadTicks+=Stopwatch.GetTimestamp()-beforeUpload;
                changed = false;
            }
            firstPass = legacy = false;
            layer.enabled = true;
            Perf.FogTicks+=Stopwatch.GetTimestamp()-started;
        }

        internal bool ImportingLegacy => legacy;
        internal void Observe(int x, int y, SeenTerrain surface) => surfaces[y * Zone.Width + x] = surface;

        internal static bool SupportsCave(Zone zone)
            => zone?.ZoneID!=null && !zone.ZoneID.EndsWith(".0",StringComparison.Ordinal)
                && (FlatPixelShallowCavesCatalog.IsSupportedZone(zone) || FlatPixelLimestoneCavesCatalog.IsSupportedZone(zone)
                    || FlatPixelShaleCavesCatalog.IsSupportedZone(zone) || FlatPixelSlateCavesCatalog.IsSupportedZone(zone)
                    || FlatPixelQuartziteCavesCatalog.IsSupportedZone(zone) || FlatPixelObsidianCavesCatalog.IsSupportedZone(zone));

        internal void ObserveCave(int x,int y,in FlatPixelGreyboxCell flat)
        {
            // Older saves only disclosed static terrain in fog. Never infer
            // liquid, wall health or a hidden object from the current zone.
            if (flat.Remembered && !legacy) return;
            bool wall=flat.Owner?.HasTag("Wall")==true && flat.Owner.HasTag("Solid")
                && !flat.Owner.HasTag("Creature") && !flat.Owner.HasTag("Item");
            bool basin=!flat.Remembered && (flat.RepresentedBrine || flat.RepresentedMire || flat.RepresentedAcid
                || flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.Water);
            Observe(x,y,wall ? SeenTerrain.StoneWall : basin ? SeenTerrain.CaveBasin : SeenTerrain.StoneFloor);
        }

        // Older saves already disclose these two static materials. Never
        // reconstruct grass, water or paths from an unseen cell's contents.
        internal void ImportLegacy(int x, int y, in FlatPixelGreyboxCell flat)
        {
            if (!legacy || !flat.Remembered) return;
            if (district == SumpholdCompositionPlan.ZoneID)
            {
                if (flat.NativeForeground && flat.Owner?.BlueprintName=="SandstoneWall")
                    Observe(x,y,SeenTerrain.Sandstone);
                else if (flat.LocalGround && flat.Owner?.BlueprintName=="Floor") Observe(x,y,SeenTerrain.Yard);
            }
            if (flat.NativeForeground && flat.Kind == FlatPixelGreyboxKind.Wall && flat.Owner?.BlueprintName == "StoneWall")
                Observe(x,y,SeenTerrain.StoneWall);
            else if (flat.LocalGround && flat.GroundKind == FlatPixelGreyboxGround.StoneFloor && flat.Owner?.BlueprintName == "StoneFloor")
                Observe(x,y,SeenTerrain.StoneFloor);
        }

        private int Connections(int x, int y, SeenTerrain surface)
        {
            // Shared mineral edges use only the last disclosed material.
            bool mineral=flats!=null && surface is SeenTerrain.SaltPlate or SeenTerrain.SaltFlat;
            bool Joined(SeenTerrain other)=>other==surface ||
                (mineral && other is SeenTerrain.SaltPlate or SeenTerrain.SaltFlat);
            int i = y * Zone.Width + x, mask = 0;
            if (y > 0 && Joined(surfaces[i-Zone.Width])) mask |= 1;
            if (x+1 < Zone.Width && Joined(surfaces[i+1])) mask |= 2;
            if (y+1 < Zone.Height && Joined(surfaces[i+Zone.Width])) mask |= 4;
            if (x > 0 && Joined(surfaces[i-1])) mask |= 8;
            return mask;
        }

        private int Frame(SeenTerrain surface,int x,int y)
        {
            if(verge.Active) return surface==SeenTerrain.StoneFloor ? verge.Floor(x,y) : -1;
            if(summit!=Formation.None) return surface switch
            {
                SeenTerrain.StoneFloor=>PeatWorksPalette.SummitFloor(x,y,summit==Formation.RimForest),
                SeenTerrain.StoneWall=>PeatWorksPalette.SummitRock(x,y,15^Connections(x,y,surface)),
                _=>-1
            };
            if(slope!=Formation.None) return surface switch
            {
                SeenTerrain.StoneFloor=>PeatWorksPalette.WoodFloor(x,y,slope==Formation.ButtressRidge),
                SeenTerrain.StoneWall=>PeatWorksPalette.WoodRib(x,y,15^Connections(x,y,surface),slope==Formation.ButtressRidge),
                _=>-1
            };
            if(gorge) return surface switch
            {
                SeenTerrain.StoneFloor=>PeatWorksPalette.GorgeBed(x,y),
                SeenTerrain.StoneWall=>PeatWorksPalette.GorgeFace(x,y,15^Connections(x,y,surface)),
                SeenTerrain.CaveBasin=>PeatWorksPalette.QuietSpray+(15^Connections(x,y,surface)),
                _=>-1
            };
            if (flats!=null) return flats.MemoryFrame(surface,x,y,Connections(x,y,surface));
            if (atlas==null)
            {
                if (surface==SeenTerrain.StoneWall) return 16+Connections(x,y,surface);
                if (surface==SeenTerrain.CaveBasin) return 32+Connections(x,y,surface);
                return 0;
            }
            if (district==MorrowfastSceneRuntime.ZoneID)
            {
                switch (surface)
                {
                    case SeenTerrain.Grass: return PeatWorksPalette.CourtGrass(x,y);
                    case SeenTerrain.StoneFloor: return PeatWorksPalette.CastFloor+(PeatWorksRelief.Pattern(x,y)&3);
                    case SeenTerrain.StoneWall: return PeatWorksPalette.MarketMasonry(x,y,Connections(x,y,surface));
                }
            }
            if (district==CinderholdCompositionPlan.ZoneID)
            {
                switch (surface)
                {
                    case SeenTerrain.Grass: return PeatWorksPalette.ShoulderFrame(x,y);
                    case SeenTerrain.StoneFloor: return PeatWorksPalette.CastFloor+(PeatWorksRelief.Pattern(x,y)&3);
                    case SeenTerrain.QuayRoad: return PeatWorksPalette.HaulFrame(x,y);
                    case SeenTerrain.Sandstone: return PeatWorksPalette.Ashlar(x,y,Connections(x,y,surface));
                }
            }
            switch (surface)
            {
                case SeenTerrain.Yard: return PeatWorksPalette.YardFrame(x,y);
                case SeenTerrain.QuayRoad: return PeatWorksPalette.RoadFrame(x,y,Connections(x,y,surface));
                case SeenTerrain.Sandstone: return PeatWorksPalette.SandFrame(x,y,Connections(x,y,surface));
                case SeenTerrain.Canal: return PeatWorksPalette.CanalFrame(x,y,15^Connections(x,y,surface));
                case SeenTerrain.Duckboard:
                    int joins=Connections(x,y,surface);
                    return causeway ? PeatWorksPalette.ApronFrame(joins) : PeatWorksPalette.BoardFrame(district,x,y,joins);
                case SeenTerrain.PeatShelf:
                    return PeatWorksPalette.ShelfFrame(Connections(x,y,surface),PeatShelfPart.Face.Mud);
                case SeenTerrain.Mire: return PeatWorksRelief.PoolFrame(Connections(x,y,surface),x,y);
                case SeenTerrain.Grass: return PeatWorksPalette.Turf(district,x,y);
                case SeenTerrain.Track: return PeatWorksPalette.TrackFrame(district,x,y,Connections(x,y,surface));
                case SeenTerrain.PeatBank: return PeatWorksPalette.BankFrame(district,x,y);
                case SeenTerrain.StoneFloor: return PeatWorksPalette.PavingFrame(district,x,y);
                case SeenTerrain.StoneWall: return PeatWorksPalette.WallFace(district,x,y,Connections(x,y,surface));
                default: return -1;
            }
        }

        // Low-contrast relief for remembered caves. Only the last observed
        // outlines join. A breached wall or an emptied pool cannot signal
        // its change until someone sees that cell again.
        private static Color32 CavePixel(int frame,int x,int y)
        {
            int mask=frame&15;
            bool side=x<1 && (mask&8)==0 || x>=W-1 && (mask&2)==0;
            bool lip=(mask&1)==0 && y>=H-2;
            bool foot=(mask&4)==0 && y<3;
            if (frame>=32)
                return side || lip || foot ? new Color32(114,125,122,255) : new Color32(36,75,84,255);
            if (frame>=16)
            {
                if (foot || side) return new Color32(39,31,35,255);
                if ((mask&4)==0 && y<11)
                    return y==10 ? new Color32(171,122,93,255) : new Color32(80,55,49,255);
                return lip ? new Color32(155,111,84,255) : new Color32(125,90,71,255);
            }
            return new Color32(66,53,49,255);
        }

        private static int State(Cell cell)
            => cell == null || !cell.Explored ? Unknown : cell.IsVisible ? Sight : Memory;

        // Only four cells contribute to any pixel. The sixteen possible
        // coverage patterns are the same at every location and zoom level.
        private static readonly float[] coverage = BuildCoverage();
        private static float[] BuildCoverage()
        {
            var table=new float[16*W*H];
            for(int pattern=0; pattern<16; pattern++)
            for(int row=0; row<H; row++)
            for(int col=0; col<W; col++)
            {
                float u=Edge(col,W),v=Edge(row,H);
                table[(pattern*H+row)*W+col]=
                    (((pattern&1)!=0 ? 1-u : 0)+((pattern&2)!=0 ? u : 0))*(1-v)
                    + (((pattern&4)!=0 ? 1-u : 0)+((pattern&8)!=0 ? u : 0))*v;
            }
            return table;
        }

        private static int Pattern(int mask,int vertical,int horizontal,int target)
            => W*H*((((mask>>8)&3)==target?1:0)
                | (((mask>>(8+horizontal))&3)==target?2:0)
                | (((mask>>(8+vertical))&3)==target?4:0)
                | (((mask>>(8+vertical+horizontal))&3)==target?8:0));

        // The three rows pack NW in the high bits and SE in the low bits.
        // Outside the map the nearest edge cell repeats.
        private int SightRow(int start, int west, int x, int east)
            => (visibility[start + west] << 4) | (visibility[start + x] << 2) | visibility[start + east];

        // Called for the same one-cell neighborhood as the shore and wall masks.
        // The state key contains only exploration flags and the last disclosed
        // static frame. Time, offscreen actors and real liquid amounts are absent.
        private void Paint(int x, int y)
        {
            int index = y * Zone.Width + x;
            int state = visibility[index];
            int frame = state == Memory ? Frame(surfaces[index],x,y) : -1;
            int west = x > 0 ? x - 1 : x, east = x + 1 < Zone.Width ? x + 1 : x;
            int line = y * Zone.Width;
            int mask = (SightRow(y > 0 ? line - Zone.Width : line, west, x, east) << 12)
                     | (SightRow(line, west, x, east) << 6)
                     | SightRow(y + 1 < Zone.Height ? line + Zone.Width : line, west, x, east);
            int key = mask | ((frame+1) << 18);
            int previous = drawn[index];
            if (previous == key) return;
            Perf.FogCells++;
            drawn[index] = key;
            changed = true;
            int start = (Zone.Height-1-y)*H*Width + x*W;
            if (woodland)
            {
                groveMemory.Add(start, state, mask, frame, previous == -1 || previous == FullSight ? -1 : previous ^ key);
                return;
            }
            if (mask == FullSight) // All nine cells in sight.
            {
                for (int row=0; row<H; row++) Array.Clear(pixels,start+row*Width,W);
                return;
            }

            // The underground camera warms every layer. Balance the mist
            // independently so the stone keeps the local light and palette.
            int red = Cave ? 2 : flats!=null ? 27 : 10, blue = Cave ? 55 : flats!=null ? 39 : 35;
            // Each quadrant depends only on the center, its three adjoining
            // cells and the remembered frame. A cleared cell must restore
            // even the RGB of transparent pixels when the fringe returns.
            int delta = previous == -1 || previous == FullSight ? -1 : previous ^ key;
            for (int quadrant=0; quadrant<4; quadrant++)
            {
                int firstX=(quadrant&1)*(W/2),firstY=(quadrant>>1)*(H/2);
                int vertical=firstY==0?-6:6,horizontal=firstX==0?2:-2;
                int inputs = ~Neighbours | (3<<8) | (3<<(8+horizontal)) | (3<<(8+vertical))
                            | (3<<(8+vertical+horizontal));
                if ((delta & inputs) == 0) continue;
                int lit=Pattern(mask,vertical,horizontal,Sight);
                int dark=Pattern(mask,vertical,horizontal,Unknown);
                if (state==Memory && dark==0 && saltMemory!=null && flats.OpenFlats)
                {
                    saltMemory.Paint(this,frame,lit,start,firstX,firstY);
                    continue;
                }
                for(int row=firstY; row<firstY+H/2; row++)
                for(int col=firstX; col<firstX+W/2; col++)
                {
                    int at=start+row*Width+col;
                    float light=coverage[lit+row*W+col];
                    float deep=coverage[dark+row*W+col];
                    var p = frame < 0 ? new Color32(47,58,67,255)
                        : flats!=null ? flats.MemoryPixel(frame,col,row)
                        : atlas==null ? CavePixel(frame,col,row) : atlas.MemoryPixel(frame,col,row);
                    pixels[at] = Shade(state,light,deep,billows[at],p,red,blue);
                }
            }
        }

        private static Color32 Shade(int state,float light,float deep,int cloud,Color32 p,int red,int blue)
        {
            if (state == Sight)
            {
                int shade = (int)((1-light)*(292+cloud*13) + 80*deep);
                return new Color32((byte)(red+cloud),(byte)(23+cloud*2),
                    (byte)(blue+1+cloud*2),(byte)Math.Min(198,shade));
            }
            int rim = (int)(light*(28+cloud*3));
            if (state == Unknown)
            {
                int veil = rim + (int)((1-deep)*16);
                return new Color32((byte)(red+2+cloud*2+veil/2),(byte)(19+cloud*3+veil),
                    (byte)(blue-1+cloud*3+veil),255);
            }
            // Compress warm material colors into a cool low-contrast range.
            int grey = (p.r+2*p.g+p.b)/4;
            int haze = 2*cloud+rim/3;
            float detail = 1-deep;
            return new Color32((byte)(red+(2*p.r+grey)*detail/12+haze),
                (byte)(19+(2*p.g+grey)*detail/10+haze),(byte)(blue+(2*p.b+grey)*detail/10+haze),255);
        }

        // The visibility and remembered surface decisions stay on the main
        // thread. Workers see just these values, no live cells or actors.
        // Each changed cell appears once (full scan or unique dirty keys),
        // so their 16x24 rectangles never overlap.
        private sealed class GrovePixels : IDisposable
        {
            struct Patch
            {
                public int Start, State, Mask, Frame, Delta;
            }

            readonly NativeArray<float> weights = new(coverage,Allocator.Persistent);
            readonly NativeArray<byte> cloud;
            NativeArray<Patch> patches = new(Zone.Width*Zone.Height,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            internal int Count;
            internal GrovePixels(byte[] billows) => cloud = new NativeArray<byte>(billows,Allocator.Persistent);
            internal void Add(int start,int state,int mask,int frame,int delta)
            {
                patches[Count++] = new Patch { Start=start, State=state, Mask=mask, Frame=frame, Delta=delta };
            }

            internal void Draw(Texture2D sheet, PeatWorksPalette atlas)
            {
                new PaintMist
                {
                    Patches=patches, Weights=weights, Cloud=cloud, Day=atlas.Daylight,
                    Target=sheet.GetPixelData<Color32>(0)
                }.Schedule(Count,16).Complete();
            }

            public void Dispose()
            {
                patches.Dispose();
                weights.Dispose();
                cloud.Dispose();
            }

            [BurstCompile(FloatMode = FloatMode.Strict)]
            struct PaintMist : IJobParallelFor
            {
                [ReadOnly] public NativeArray<Patch> Patches;
                [ReadOnly] public NativeArray<float> Weights;
                [ReadOnly] public NativeArray<byte> Cloud;
                [ReadOnly] public NativeArray<Color32> Day;
                [WriteOnly, NativeDisableParallelForRestriction]
                public NativeArray<Color32> Target;

                public void Execute(int index)
                {
                    var c = Patches[index];
                    if (c.Mask == FullSight)
                    {
                        for (int row=0; row<H; row++)
                        for (int col=0; col<W; col++) Target[c.Start+row*Width+col] = default;
                        return;
                    }
                    for (int quadrant=0; quadrant<4; quadrant++)
                    {
                        int firstX=(quadrant&1)*(W/2), firstY=(quadrant>>1)*(H/2);
                        int vertical=firstY==0?-6:6, horizontal=firstX==0?2:-2;
                        int inputs = ~Neighbours | (3<<8) | (3<<(8+horizontal)) | (3<<(8+vertical))
                                    | (3<<(8+vertical+horizontal));
                        if ((c.Delta & inputs) == 0) continue;
                        int lit=Pattern(c.Mask,vertical,horizontal,Sight);
                        int dark=Pattern(c.Mask,vertical,horizontal,Unknown);
                        for (int row=firstY; row<firstY+H/2; ++row)
                        for (int col=firstX; col<firstX+W/2; ++col)
                        {
                            int at=c.Start+row*Width+col, uv=row*W+col;
                            var material = new Color32(47,58,67,255);
                            if (c.Frame>=0)
                            {
                                material=Day[PeatWorksPalette.MemoryIndex(c.Frame,col,row)];
                                if (material.a!=255) material=Day[PeatWorksPalette.MemoryIndex(0,col,row)];
                            }
                            Target[at]=Shade(c.State,Weights[lit+uv],Weights[dark+uv],Cloud[at],material,10,35);
                        }
                    }
                }
            }
        }

        // Away from unexplored ground, detail is exactly 1. Only the
        // remembered frame and a small integer veil contribute to the final
        // opaque pixel. Retain the compact cached grades for salt flats.
        private sealed class MemoryGrades
        {
            const int Slots=512, Area=W*H, Clouds=12;
            readonly int[] keys=new int[Slots];
            readonly Color32[] grades=new Color32[Slots*Area];
            readonly byte[] haze=new byte[16*Area*Clouds];

            internal MemoryGrades()
            {
                for (int i=0;i<coverage.Length;i++)
                for (int cloud=0;cloud<Clouds;cloud++)
                    haze[i*Clouds+cloud]=(byte)(2*cloud+(int)(coverage[i]*(28+cloud*3))/3);
            }

            int Grade(PeatWorksFog fog,int frame)
            {
                int slot=frame&(Slots-1);
                int offset=slot*Area;
                if (keys[slot]==frame+2) return offset;
                const int red=27, blue=39;
                for (int y=0;y<H;y++)
                for (int x=0;x<W;x++)
                {
                    Color32 p=frame<0 ? new Color32(47,58,67,255)
                        : fog.flats.MemoryPixel(frame,x,y);
                    int grey=(p.r+2*p.g+p.b)/4;
                    grades[offset+y*W+x]=new Color32((byte)(red+(2*p.r+grey)/12),
                        (byte)(19+(2*p.g+grey)/10),(byte)(blue+(2*p.b+grey)/10),255);
                }
                keys[slot]=frame+2;
                return offset;
            }

            internal void Paint(PeatWorksFog fog,int frame,int lit,int start,int firstX,int firstY)
            {
                int offset=Grade(fog,frame);
                for (int y=firstY;y<firstY+H/2;y++)
                {
                    int at=start+y*Width+firstX;
                    int i=y*W+firstX;
                    for (int x=0;x<W/2;x++,i++,at++)
                    {
                        var p=grades[offset+i];
                        int lift=haze[(lit+i)*Clouds+fog.billows[at]];
                        fog.pixels[at]=new Color32((byte)(p.r+lift),(byte)(p.g+lift),(byte)(p.b+lift),255);
                    }
                }
            }
        }

        private static float Edge(int pixel,int size)
        {
            float d = Math.Abs((pixel+.5f)/size-.5f);
            return d*(.65f+d*.7f);
        }

        // Horizontal banks of colder mist, locked to the ground so walking
        // and zooming never reroll grain or consume the simulation's RNG.
        private void MakeBillows()
        {
            for (int y=0; y<Height; y+=2)
            for (int x=0; x<Width; x+=4)
            {
                float drift = Mathf.PerlinNoise(35+x*.007f,12+y*.016f);
                float fold = Mathf.PerlinNoise(11+x*.015f,y*.047f+drift*2);
                float curl = Mathf.PerlinNoise(x*.042f,22+y*.08f+fold);
                int value = Mathf.Clamp((int)(drift*7+fold*5+curl*3)-2,0,11);
                for (int j=0; j<2; j++)
                for (int i=0; i<4; i++)
                    billows[(y+j)*Width+x+i] = (byte)value;
            }
        }

        public void Dispose()
        {
            groveMemory?.Dispose();
            groveMemory = null;
            if (layer) Release(layer.gameObject);
            Release(sprite);
            Release(sheet);
        }

        private static void Release(Object obj)
        {
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}

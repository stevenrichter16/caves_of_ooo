using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // A session-local art comparison. Never write a world marker or a preference.
        internal static bool PreviewEnabled { get; set; }
        internal readonly bool Preview = PreviewEnabled;
        Texture2D previewSheet;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPreview() => PreviewEnabled = false;

        // Row order in Tools/Live16x24/RaisedPlatforms/pack.cjs.
        enum Surface
        {
            Meadow, Moss, Marsh, Harvest,
            Limestone, Boards, Brick, Sandstone,
            Salt, Basalt, Heartwood, Loam
        }

        static Surface MaterialAt(Zone z, int x, int y, bool span)
        {
            if (z.HasPortico || z.HasWaystation) return Surface.Brick;
            if (z.HasStoneYard || z.HasWaypost || z.HasProducePorch || z.HasWayside) return Surface.Limestone;
            if (span || z.HasCauseway || z.HasSupplyYard || z.IsPackingYard(x,y)) return Surface.Boards;
            if (z.HasCopseWalk) return z.IsCopseKnoll(x,y) ? Surface.Marsh : Surface.Boards;
            if (z.HasPeatRim || z.HasWillowbank || z.HasRushPier) return Surface.Marsh;
            if (z.HasMossreach || z.HasSporewalk || z.HasSpringwell) return Surface.Moss;
            if (z.HasSaltShelf) return Surface.Salt;
            if (z.HasFirebreak || z.HasDunePass || z.HasSuncut) return Surface.Sandstone;
            if (z.HasSprayfall) return Surface.Basalt;
            if (z.HasSkycup || z.HasHeartwood) return Surface.Heartwood;
            if (z.HasLoamyard) return Surface.Loam;
            if (z.HasFallowBank || z.HasGrainBank || z.HasGleanbank) return Surface.Harvest;
            if (z.HasMeadowBank || z.HasHeadgate || z.HasGreenfold || z.HasFarmstead ||
                z.HasWicketMill || z.HasKitchenWalk) return Surface.Meadow;
            return Surface.Limestone;
        }

        static int Flight(Surface s) => s switch
        {
            Surface.Limestone or Surface.Basalt or Surface.Salt => 1,
            Surface.Brick => 2,
            Surface.Sandstone => 3,
            _ => 0
        };

        // Each stump gets one set of rings. A walkway between two stumps
        // must not turn them into one giant cross-section.
        static Dictionary<(int,int), RectInt> Stumps(UpperLevelLayout plan)
        {
            var bounds = new Dictionary<(int,int), RectInt>();
            var tree = new List<(int x,int y)>();
            void Visit(int x,int y)
            {
                if (plan.TrySupport(x,y,out var kind) && kind==UpperSupport.Solid && bounds.TryAdd((x,y),default))
                    tree.Add((x,y));
            }
            foreach (var cell in plan.Supports)
            {
                tree.Clear();
                Visit(cell.Key.x,cell.Key.y);
                if (tree.Count==0) continue;
                var box = new RectInt(cell.Key.x,cell.Key.y,1,1);
                for (int n=0; n<tree.Count; n++)
                {
                    var (x,y) = tree[n];
                    box.xMin = Math.Min(x,box.xMin);
                    box.yMin = Math.Min(y,box.yMin);
                    box.xMax = Math.Max(x+1,box.xMax);
                    box.yMax = Math.Max(y+1,box.yMax);
                    Visit(x-1,y); Visit(x+1,y); Visit(x,y-1); Visit(x,y+1);
                }
                foreach (var p in tree) bounds[p]=box;
            }
            return bounds;
        }

        // Reflect the quiet part of the material to avoid hard cuts in
        // grain and grass, keeping the decorative margins out of the path.
        static int Mirror(int pixel,int size)
        {
            int phase = pixel%(size*2);
            return phase<size ? phase : size*2-1-phase;
        }

        // Use a second, point-sampled sheet. Each original 16x48 ownership
        // rectangle is now 32x96 at the same world pivot. The ordinary painter
        // still owns vaults, bridge openings, thresholds and special landmarks.
        void BuildPlatformPreview(Zone zone, Color32[] original)
        {
            var kit = Resources.Load<Texture2D>("Sprites/Live16x24/raised-platforms");
            const int atlasWidth = 1024, atlasHeight = 672;
            if (!kit || !kit.isReadable || kit.width!=atlasWidth || kit.height!=atlasHeight ||
                kit.format!=TextureFormat.RGBA32 || Floor.Count==0) return;
            var source = kit.GetPixelData<Color32>(0);
            Color32 Read(int u, int v) => source[(atlasHeight-1-v)*atlasWidth+u];

            var plan = zone.UpperLayout;
            var stumps = zone.HasHeartwood || zone.HasSkycup ? Stumps(plan) : null;
            int height = frameHeight*2;
            const int width = W*2, stride = Columns*width;
            int rows = (Floor.Count+Cuts.Count+Columns-1)/Columns;
            previewSheet = new Texture2D(stride,rows*height,TextureFormat.RGBA32,false)
            {
                name = "Polished " + sheet.name, filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            var data = new Color32[stride*rows*height];
            int next = 0;

            // A broad stair can extend into each cheek only where a cut
            // already exists. PaintUpperFloor still selects those by exploration.
            bool Cheek(int x,int y,int stairX) =>
                Cuts.TryGetValue((x,y),out var cut) && cut.stairX==stairX;

            Tile Paint(Tile basis,int x,int y,Surface surface,bool span,int cheek=0,int side=0)
            {
                int slot = next++;
                int left = slot%Columns*width, bottom = slot/Columns*height;
                var rect = basis.sprite.rect;
                int old = (int)rect.y*Stride+(int)rect.x;
                bool north = !plan.TrySupport(x,y-1,out _), south = !plan.TrySupport(x,y+1,out _);
                bool stairs = plan.TryStair(x,y,out var foot);
                bool west = !plan.TrySupport(x-1,y,out _) && !(stairs && foot.x<x);
                bool east = !plan.TrySupport(x+1,y,out _) && !(stairs && foot.x>x);
                bool front = stairs && foot.y>y || cheek!=0;
                int stairX = x-cheek;
                int lo = Cheek(stairX-1,y,stairX) ? 0 : 8;
                int hi = Cheek(stairX+1,y,stairX) ? 48 : 40;
                int flight = Flight(surface)*64;
                int u0 = (int)surface%4*256, v0 = (int)surface/4*160;
                var tree = surface==Surface.Heartwood && side==0 ? stumps[(x,y)] : default;
                bool deposit = zone.HasHeartwood && zone.WasWoodDeposit(x,y) ||
                               zone.HasSaltShelf && zone.WasSaltDeposit(x,y);
                var ground = zone.GetCell(x,y).Objects;
                int mat = zone.HasPeatRim && ground.Count>0 ? ground[0].GetIntProperty(Zone.DryingMat) : 0;
                bool vault = zone.HasPortico && zone.GetCell(x,y,WalkLevel.Upper)?.IsInterior==true;

                // j=0..47 is the playable top, j=48..83 the exposed face.
                // The northern fringe can project into the spare 12 pixels.
                for (int j=84-height; j<84; j++)
                for (int i=0; i<width; i++)
                {
                    int dst = (bottom+83-j)*stride+left+i;
                    var prior = original[old+((83-j)/2)*Stride+i/2];
                    if (side!=0)
                    {
                        if (j>=4 && j<80) data[dst]=Read(256+flight+(side<0 ? i : 31-i),480+j-4);
                        else if (j>=80) data[dst]=new Color32(32,18,10,(byte)((84-j)*30));
                        continue;
                    }
                    if (j< -12 || vault || span && j>=48 ||
                        zone.HasPortico && (j<16 || !north && j<44 && !west && !east) ||
                        deposit && (i-16)*(i-16)+3*(j-34)*(j-34)<250 ||
                        mat>0 && (mat-1)%5*16+i/2 is >=11 and <=68 &&
                            (1-(mat-1)/5)*24+(47-j)/2+5 is >=9 and <=36)
                    {
                        data[dst]=prior;
                        continue;
                    }
                    if (j<0 && !north || j>=48 && !south) continue;

                    // Pin the cap and retaining wall to the actual edge.
                    // Long runs use the interior in world space so joined
                    // cells never acquire a second rim or a line of flowers.
                    int across = x*32+i, down = y*48+j;
                    int u = west && (!east || i<16) ? i : east ? 224+i : 32+across%192;
                    int v = north && j<24 ? 12+j : south && j>=24 ? 72+j : 40+Mirror(down,40);
                    var pixel = Read(u0+u,v0+v);
                    if (j>=0 && j<48)
                    {
                        int end = Math.Min(north ? j : 48,south ? 47-j : 48);
                        int edge = Math.Min(west ? i : 32,east ? 31-i : 32);
                        int fade = Math.Min(end-11,edge-12);
                        if (fade>0)
                        {
                            Color32 center;
                            if (tree.width>0)
                            {
                                int a = (across-tree.x*32)*512/(tree.width*32);
                                int b = (down-tree.y*48)*192/(tree.height*48);
                                center = Read(512+a,480+b);
                            }
                            else if (surface==Surface.Marsh)
                                center = Read(Mirror(across,448),560+Mirror(down,112));
                            else if (surface is Surface.Limestone or Surface.Brick or Surface.Boards)
                            {
                                // Keep courses and plank joints straight across tiles.
                                int b = surface==Surface.Limestone ? 33+down%46 : 42+down%40;
                                center = Read(u0+u,v0+b);
                            }
                            else center = Read(u0+34+Mirror(across,188),v0+40+Mirror(down,40));
                            pixel=Color32.Lerp(pixel,center,fade/10f);
                        }
                    }
                    if (front && j>=28 && j<76)
                    {
                        int column = i+8+32*cheek;
                        if (column>=lo && column<hi)
                        {
                            var step = Read(flight+(column-lo)*48/(hi-lo),480+j-28);
                            if (step.a>0) pixel=step;
                        }
                    }
                    data[dst]=pixel;
                }
                var sprite = Sprite.Create(previewSheet,new Rect(left,bottom,width,height),
                    new Vector2(.5f,24f/height),32,0,SpriteMeshType.FullRect);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                var result = Make(sprite);
                tiles.Add(result);
                return result;
            }

            foreach (var entry in plan.Supports)
            {
                var (x,y) = entry.Key;
                bool span = entry.Value==UpperSupport.Span;
                var surface = MaterialAt(zone,x,y,span);
                Floor[entry.Key] = Paint(Floor[entry.Key],x,y,surface,span);
                if (Cuts.TryGetValue(entry.Key,out var cut))
                    Cuts[entry.Key] = (cut.stairX,Paint(cut.tile,x,y,surface,false,x-cut.stairX));
                if (plan.TryStair(x,y,out var foot) && foot.y==y)
                    Floor[foot] = Paint(Floor[foot],foot.x,y,surface,false,side:foot.x-x);
            }
            previewSheet.SetPixels32(data);
            previewSheet.Apply(false,true);
        }
    }
}

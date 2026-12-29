using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal enum PlatformArtMode { Original, Polished, Native, Pastoral, PastoralForms }

    internal sealed partial class ArchwayArt
    {
        // A session-local art comparison. Never write a world marker or a preference.
        internal static PlatformArtMode PlatformSetting { get; set; }
        internal static void CyclePlatforms(int direction)
        {
            const int count = (int)PlatformArtMode.PastoralForms + 1;
            PlatformSetting = (PlatformArtMode)(((int)PlatformSetting + direction + count) % count);
        }
        internal readonly PlatformArtMode Style = PlatformSetting;
        Texture2D previewSheet;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPreview()
        {
            PlatformSetting = PlatformArtMode.Original;
            HoneySetting = 0;
        }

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
        static Dictionary<(int,int), RectInt> ComponentBounds(UpperLevelLayout plan,
            bool includeSpans=false, bool joinSpans=false)
        {
            var bounds = new Dictionary<(int,int), RectInt>();
            var tree = new List<(int x,int y)>();
            UpperSupport material=UpperSupport.Solid;
            void Visit(int x,int y)
            {
                if (plan.TrySupport(x,y,out var kind) && (joinSpans || kind==material) && bounds.TryAdd((x,y),default))
                    tree.Add((x,y));
            }
            foreach (var cell in plan.Supports)
            {
                material=cell.Value;
                if (!includeSpans && material==UpperSupport.Span) continue;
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

        // Use site markers, not coordinates or surviving loot, so a harvested
        // site and a different seed get the same treatment. Other sites retain
        // their original art in this study.
        static bool HasPastoralArt(Zone z) =>
            z.HasMeadowBank || z.HasFallowBank || z.HasCauseway || z.HasWayside ||
            z.HasSporewalk || z.HasLoamyard || z.HasSprayfall || z.HasSkycup ||
            z.HasSaltShelf || z.HasFirebreak;

        // Keep the corners at their authored size. Fit a continuous ornament
        // between them, reflecting long runs instead of cutting flowers,
        // roots or fossils off at each new tile.
        static int BorderPixel(int position, int length, int sourceLength, int cap, bool start, bool end)
        {
            // A narrow spur only has room for one ornament. Fold a crop
            // around its tip, or let the grain run straight into a stair.
            if (sourceLength==256 && length<=160)
            {
                if (start && end) return Math.Min(position,length-1-position)*3/2;
                return position + (start ? 0 : end ? sourceLength-length : (sourceLength-length)/2);
            }
            int first = start ? 0 : cap, last = end ? sourceLength : sourceLength-cap;
            int margin = Math.Min(cap,length/6);
            if (position<margin) return first+position;
            if (position>=length-margin) return last-length+position;
            int middle = length-2*margin, strip = last-first-2*margin;
            int repeats = 1+2*(middle/(2*strip));
            return first+margin+Mirror((position-margin)*strip*repeats/middle,strip);
        }

        // All kits share registration points in the 32 PPU coordinate system.
        // Native advances two units per pixel and writes directly into the
        // normal 16 PPU frames. The 32 PPU previews build a second zone sheet.
        void BuildPlatformPreview(Zone zone, Color32[] original)
        {
            bool native = Style==PlatformArtMode.Native;
            bool pastoral = Style is PlatformArtMode.Pastoral or PlatformArtMode.PastoralForms;
            if (pastoral && !HasPastoralArt(zone)) return;
            int stepSize = native ? 2 : 1;
            const string root = "Sprites/Live16x24/raised-platforms";
            var kit = Resources.Load<Texture2D>(pastoral ? root+"-pastoral" : native ? root+"-native" : root);
            int atlasWidth = 1024/stepSize, atlasHeight = 672/stepSize;
            if (!kit || !kit.isReadable || kit.width!=atlasWidth || kit.height!=atlasHeight ||
                kit.format!=TextureFormat.RGBA32 || Floor.Count==0) return;
            var source = kit.GetPixelData<Color32>(0);
            Color32 Read(int u, int v) => source[(atlasHeight-1-v/stepSize)*atlasWidth+u/stepSize];

            var plan = zone.UpperLayout;
            var forms = Style==PlatformArtMode.PastoralForms ? PastoralForms.Load(zone,root+"-forms") : null;
            var stumps = forms==null && (zone.HasHeartwood || zone.HasSkycup) ? ComponentBounds(plan) : null;
            int height = frameHeight*2;
            const int width = W*2, stride = Columns*width;
            int rows = (Floor.Count+Cuts.Count+(forms?.CrownCount ?? 0)+Columns-1)/Columns;
            if (!native) previewSheet = new Texture2D(stride,rows*height,TextureFormat.RGBA32,false)
            {
                name = (forms!=null ? "Pastoral II " : pastoral ? "Pastoral " : "Polished ") + sheet.name, filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            var data = native ? original : new Color32[stride*rows*height];
            int next = 0;

            // A broad stair can extend into each cheek only where a cut
            // already exists. PaintUpperFloor still selects those by exploration.
            bool Cheek(int x,int y,int stairX) =>
                Cuts.TryGetValue((x,y),out var cut) && cut.stairX==stairX;

            Tile FrameAt(int left,int bottom)
            {
                var sprite = Sprite.Create(previewSheet,new Rect(left,bottom,width,height),
                    new Vector2(.5f,24f/height),32,0,SpriteMeshType.FullRect);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                var result = Make(sprite);
                tiles.Add(result);
                return result;
            }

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
                int flight = (pastoral && zone.HasCauseway ? 2 : Flight(surface))*64;
                int u0 = (int)surface%4*256, v0 = (int)surface/4*160;
                // The Sodden uses wet boards on the trestle and peat at its
                // two solid stair landings, with the bog still visible below.
                if (pastoral && zone.HasCauseway)
                {
                    u0 = 512;
                    v0 = span ? 0 : 160;
                }
                int x0=x, x1=x, y0=y, y1=y;
                bool leftEdge=false, rightEdge=false, backEdge=false, frontEdge=false;
                if (pastoral && forms==null && side==0)
                {
                    bool Connects(int a,int b) => plan.TrySupport(a,b,out var other) &&
                        (other==UpperSupport.Span)==span;
                    while (Connects(x0-1,y)) x0--;
                    while (Connects(x1+1,y)) x1++;
                    while (Connects(x,y0-1)) y0--;
                    while (Connects(x,y1+1)) y1++;
                    leftEdge = !plan.TrySupport(x0-1,y,out _) &&
                        !(plan.TryStair(x0,y,out var a) && a.x<x0);
                    rightEdge = !plan.TrySupport(x1+1,y,out _) &&
                        !(plan.TryStair(x1,y,out var b) && b.x>x1);
                    backEdge = !plan.TrySupport(x,y0-1,out _);
                    frontEdge = !plan.TrySupport(x,y1+1,out _);
                }
                var tree = stumps!=null && surface==Surface.Heartwood && side==0 ? stumps[(x,y)] : default;
                bool deposit = zone.HasHeartwood && zone.WasWoodDeposit(x,y) ||
                               zone.HasSaltShelf && zone.WasSaltDeposit(x,y);
                var ground = zone.GetCell(x,y).Objects;
                int mat = zone.HasPeatRim && ground.Count>0 ? ground[0].GetIntProperty(Zone.DryingMat) : 0;
                bool vault = zone.HasPortico && zone.GetCell(x,y,WalkLevel.Upper)?.IsInterior==true;
                var strip = side==0 ? forms?.Strips[(x,y)] : null;
                if (strip!=null && north && cheek==0)
                {
                    int dx=next%Columns*width, dy=next/Columns*height;
                    bool ink=false;
                    for (int j=-108;j< -12;j++)
                    for (int i=0;i<width;i++)
                    {
                        var c=forms.Pixel(strip[i],y*48+j);
                        if (c.a==0) continue;
                        data[(dy-13-j)*stride+dx+i]=c;
                        ink=true;
                    }
                    if (ink)
                    {
                        Crowns[(x,y)]=FrameAt(dx,dy);
                        next++;
                    }
                }

                // j=0..47 is the playable top, j=48..83 the exposed face.
                // The northern fringe can project into the spare 12 pixels.
                for (int j=84-height; j<84; j+=stepSize)
                for (int i=0; i<width; i+=stepSize)
                {
                    int src = old+((83-j)/2)*Stride+i/2;
                    int dst = native ? src : (bottom+83-j)*stride+left+i;
                    var prior = original[src];
                    if (native) data[dst]=default;
                    if (side!=0)
                    {
                        if (j>=4 && j<80) data[dst]=Read(256+flight+(side<0 ? i : 31-i),480+j-4);
                        else if (j>=80) data[dst]=new Color32(32,18,10,(byte)((84-j)*30));
                        continue;
                    }
                    if (j< -12 || vault || span && j>=48 && forms==null ||
                        zone.HasPortico && (j<16 || !north && j<44 && !west && !east) ||
                        deposit && (i-16)*(i-16)+3*(j-34)*(j-34)<250 ||
                        mat>0 && (mat-1)%5*16+i/2 is >=11 and <=68 &&
                            (1-(mat-1)/5)*24+(47-j)/2+5 is >=9 and <=36)
                    {
                        data[dst]=prior;
                        continue;
                    }
                    if (j<0 && !north || j>=48 && !south) continue;

                    Color32 pixel;
                    if (strip!=null)
                    {
                        pixel=forms.Pixel(strip[i],y*48+j);
                        // Bridge a scallop at the landing with the matching
                        // tread material. Without a landing a stair can look
                        // detached when it meets the tip of a leaf or claw.
                        if (pixel.a==0 && j>=0)
                        {
                            int dx=Math.Min(west ? i : 32,east ? 31-i : 32);
                            int dy=Math.Min(north ? j : 48,south ? 47-j : 48);
                            if (stairs && j>=10 && j<55)
                                pixel=Read(flight+8+i,480+Math.Min(47,j-10));
                            else if (dx>=6 && dy>=6)
                            {
                                // Round off the small areas of footing visible
                                // between two petals or projecting roots.
                                int rx=Math.Max(0,16-dx), ry=Math.Max(0,20-dy);
                                if (2*rx*rx+ry*ry<196)
                                {
                                    int a=32+Mirror(x*32+i,188), b=45+Mirror(y*48+j,35);
                                    pixel=Read(u0+a,v0+b);
                                    pixel=Color32.Lerp(pixel,new Color32(39,15,28,255),.36f);
                                }
                            }
                        }
                    }
                    else
                    {
                        // Pin the cap and retaining wall to the actual edge.
                        // Long runs use the interior in world space so joined
                        // cells never acquire a second rim or a line of flowers.
                        int across = x*32+i, down = y*48+j;
                        int u = west && (!east || i<16) ? i : east ? 224+i : 32+across%192;
                        int v = north && j<24 ? 12+j : south && j>=24 ? 72+j : 40+Mirror(down,40);
                        if (pastoral)
                        {
                            u = BorderPixel((x-x0)*32+i,(x1-x0+1)*32,256,26,leftEdge,rightEdge);
                            v = 12+BorderPixel((y-y0)*48+j,(y1-y0+1)*48,108,22,backEdge,frontEdge);
                        }
                        pixel = Read(u0+u,v0+v);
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
                                    int b = surface==Surface.Limestone ? (native ? 34+down%48 : 33+down%46) : 42+down%40;
                                    center = Read(u0+u,v0+b);
                                }
                                else center = Read(u0+34+Mirror(across,188),v0+40+Mirror(down,40));
                                pixel=Color32.Lerp(pixel,center,fade/10f);
                            }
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
                if (native) return basis;
                return FrameAt(left,bottom);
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
            if (native) return;
            previewSheet.SetPixels32(data);
            previewSheet.Apply(false,true);
        }
    }
}

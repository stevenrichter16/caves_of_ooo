using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // One pixel-aligned sheet in world space. A remembered cell is opaque:
    // changes below it cannot show through. The nearby fringe only shades
    // disclosed pixels. Never sample the framebuffer, light map or occupants.
    internal sealed class PeatWorksFog : IDisposable
    {
        private const int W = 16, H = 24, Width = Zone.Width * W, Height = Zone.Height * H;
        private const int Unknown = 0, Memory = 1, Sight = 2;
        private readonly SpriteRenderer layer;
        private readonly Sprite sprite;
        private readonly Texture2D sheet;
        private readonly Color32[] pixels = new Color32[Width * Height];
        private readonly byte[] billows = new byte[Width * Height];
        private SeenTerrain[] surfaces;
        private string district;
        private readonly int[] drawn = new int[Zone.Width * Zone.Height];
        private readonly PeatWorksPalette atlas;
        private bool changed, firstPass, legacy;

        internal PeatWorksFog(Transform grid, PeatWorksPalette palette)
        {
            atlas = palette;
            sheet = new Texture2D(Width,Height,TextureFormat.RGBA32,false)
            {
                name = "Mist over peat", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            sprite = Sprite.Create(sheet,new Rect(0,0,Width,Height),Vector2.zero,W,0,SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            var go = new GameObject("Peat Works fog") { layer = GameplayRenderLayers.WorldLayer };
            go.transform.SetParent(grid,false);
            layer = go.AddComponent<SpriteRenderer>();
            layer.enabled = false;
            layer.sortingOrder = 4; // Above terrain, below actors and targeting.
            layer.sprite = sprite;
            MakeBillows();
        }

        internal void Begin(Zone zone)
        {
            if (surfaces != null && ReferenceEquals(surfaces,zone.LastSeenTerrain)) return;
            district = zone.ZoneID;
            legacy = zone.LastSeenTerrain == null;
            firstPass = true;
            surfaces = zone.LastSeenTerrain ??= new SeenTerrain[Zone.Width * Zone.Height];
            Array.Fill(drawn,-1);
        }

        internal void Hide() { if (layer) layer.enabled = false; }

        // Wait until every visible cell has published its surface. A join
        // between observations must not depend on the order they were drawn.
        internal void Present(Zone zone, HashSet<int> dirty = null)
        {
            if (firstPass || dirty == null)
            {
                for (int y=0; y<Zone.Height; y++)
                    for (int x=0; x<Zone.Width; x++) Paint(zone,x,y);
            }
            else
            {
                foreach (int key in dirty) Paint(zone,key % Zone.Width,key / Zone.Width);
            }
            if (changed)
            {
                sheet.SetPixels32(pixels);
                sheet.Apply(false,false);
                changed = false;
            }
            firstPass = legacy = false;
            layer.enabled = true;
        }

        internal void Observe(int x, int y, SeenTerrain surface) => surfaces[y * Zone.Width + x] = surface;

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
            int i = y * Zone.Width + x, mask = 0;
            if (y > 0 && surfaces[i-Zone.Width] == surface) mask |= 1;
            if (x+1 < Zone.Width && surfaces[i+1] == surface) mask |= 2;
            if (y+1 < Zone.Height && surfaces[i+Zone.Width] == surface) mask |= 4;
            if (x > 0 && surfaces[i-1] == surface) mask |= 8;
            return mask;
        }

        private int Frame(SeenTerrain surface,int x,int y)
        {
            switch (surface)
            {
                case SeenTerrain.Yard: return PeatWorksPalette.YardFrame(x,y);
                case SeenTerrain.QuayRoad: return PeatWorksPalette.RoadFrame(x,y,Connections(x,y,surface));
                case SeenTerrain.Sandstone: return PeatWorksPalette.SandFrame(x,y,Connections(x,y,surface));
                case SeenTerrain.Canal: return PeatWorksPalette.CanalFrame(x,y,15^Connections(x,y,surface));
                case SeenTerrain.Duckboard: return PeatWorksPalette.BoardFrame(district,x,y,Connections(x,y,surface));
                case SeenTerrain.Mire: return PeatWorksRelief.PoolFrame(Connections(x,y,surface),x,y);
                case SeenTerrain.Grass: return PeatWorksPalette.Turf(district,x,y);
                case SeenTerrain.Track: return PeatWorksPalette.TrackFrame(district,x,y,Connections(x,y,surface));
                case SeenTerrain.PeatBank: return PeatWorksPalette.BankFrame(district,x,y);
                case SeenTerrain.StoneFloor: return PeatWorksPalette.PavingFrame(district,x,y);
                case SeenTerrain.StoneWall: return PeatWorksPalette.WallFace(district,x,y,Connections(x,y,surface));
                default: return -1;
            }
        }

        private static int State(Cell cell)
            => cell == null || !cell.Explored ? Unknown : cell.IsVisible ? Sight : Memory;

        // Called for the same one-cell neighborhood as the shore and wall masks.
        // The state key contains only exploration flags and the last disclosed
        // static frame. Time, offscreen actors and real liquid amounts are absent.
        private void Paint(Zone zone, int x, int y)
        {
            int index = y * Zone.Width + x;
            int state = State(zone.GetCell(x,y));
            int frame = state == Memory ? Frame(surfaces[index],x,y) : -1;
            int mask = 0;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = Mathf.Clamp(x+dx,0,Zone.Width-1), cy = Mathf.Clamp(y+dy,0,Zone.Height-1);
                mask = (mask << 2) | State(zone.GetCell(cx,cy));
            }
            int key = mask | ((frame+1) << 18);
            if (drawn[index] == key) return;
            drawn[index] = key;
            changed = true;
            int start = (Zone.Height-1-y)*H*Width + x*W;
            if (mask == 0x2aaaa) // All nine cells in sight.
            {
                for (int row=0; row<H; row++) Array.Clear(pixels,start+row*Width,W);
                return;
            }

            for (int row=0; row<H; row++)
            {
                int at = start+row*Width;
                int vertical = row < H/2 ? -6 : 6;
                float v = Edge(row,H);
                for (int col=0; col<W; col++,at++)
                {
                    int horizontal = col < W/2 ? 2 : -2;
                    float u = Edge(col,W);
                    int side = (mask >> (8+horizontal)) & 3;
                    int end = (mask >> (8+vertical)) & 3;
                    int corner = (mask >> (8+vertical+horizontal)) & 3;
                    float light = ((state == Sight ? 1-u : 0) + (side == Sight ? u : 0))*(1-v)
                                + ((end == Sight ? 1-u : 0) + (corner == Sight ? u : 0))*v;
                    float deep = ((state == Unknown ? 1-u : 0) + (side == Unknown ? u : 0))*(1-v)
                               + ((end == Unknown ? 1-u : 0) + (corner == Unknown ? u : 0))*v;
                    int cloud = billows[at];
                    int rim = (int)(light*(28+cloud*3));
                    if (state == Sight)
                    {
                        int shade = (int)((1-light)*(292+cloud*13) + 80*deep);
                        pixels[at] = new Color32((byte)(10+cloud),(byte)(23+cloud*2),
                            (byte)(36+cloud*2),(byte)Math.Min(198,shade));
                        continue;
                    }
                    if (state == Unknown)
                    {
                        int veil = rim + (int)((1-deep)*16);
                        pixels[at] = new Color32((byte)(12+cloud*2+veil/2),(byte)(19+cloud*3+veil),
                            (byte)(34+cloud*3+veil),255);
                        continue;
                    }
                    var p = frame < 0 ? new Color32(47,58,67,255) : atlas.MemoryPixel(frame,col,row);
                    // Compress warm material colors into a cool low-contrast range.
                    int grey = (p.r+2*p.g+p.b)/4;
                    int haze = 2*cloud+rim/3;
                    float detail = 1-deep;
                    pixels[at] = new Color32((byte)(10+(2*p.r+grey)*detail/12+haze),
                        (byte)(19+(2*p.g+grey)*detail/10+haze),(byte)(35+(2*p.b+grey)*detail/10+haze),255);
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

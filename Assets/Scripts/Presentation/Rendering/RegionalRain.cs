using System;
using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.WeatherPixels;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// The saved clock decides whether it rains. Presentation time only
    /// animates a shower already in progress. No turn or random stream is
    /// consumed, and no animated frame goes through the terrain painter.
    /// </summary>
    internal sealed class RegionalRain : IDisposable
    {
        const int W = 16, H = 24, Count = Zone.Width * Zone.Height;
        enum Surface : byte { Unknown, Hidden, Ground, Water, Sand, Hard, Inlet }
        readonly Transform grid;
        readonly Surface[] surfaces = new Surface[Count];
        readonly byte[] leaves = new byte[Count];
        readonly Color32[] maskPixels = new Color32[Count];
        SpriteRenderer sheet;
        Material wetMaterial;
        Sprite wetSprite;
        Texture2D grain, mask;
        Zone current;
        int window = -1;
        long lastFrame = -1;
        bool wet;
        WeatherPixels drops;

        internal RegionalRain(Transform grid) { this.grid = grid; }

        internal void Hide()
        {
            drops?.Hide();
            if (sheet && sheet.enabled) sheet.enabled = false;
            current = null;
            wet = false;
            lastFrame = -1;
        }

        internal void Present(Zone zone, int tick, double seconds, bool worldPainted)
        {
            if (zone == null) { Hide(); return; }
            int next = tick / RegionalWeather.WindowTicks;
            if (zone != current || window != next)
            {
                wet = RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion).Raining;
                current = zone;
                window = next;
                worldPainted = true;
                if (!wet)
                {
                    drops?.Hide();
                    if (sheet) sheet.enabled = false;
                }
            }
            if (!wet) return;
            long frame = (long)(seconds * 30);
            if (!worldPainted && frame == lastFrame) return;
            if (worldPainted)
            {
                RefreshSurfaces();
                var p = WorldMap.FromZoneID(current.ZoneID);
                var offset = new Vector4(p.x * Zone.Width * W, -p.y * Zone.Height * H, 0, 0);
                wetMaterial.SetVector("_Origin",offset);
            }
            lastFrame = frame;
            drops ??= new WeatherPixels(grid, "Regional rain");
            drops.Begin();
            // Staggered, incommensurate periods keep waves of drops from
            // falling in lockstep. Each new impact moves within its cell.
            for (int i = 0; i < Count; i++) Drop(i, frame);
            drops.Submit();
        }

        // The mask has a single texel per tile. Only changes to disclosure,
        // shelter or material can upload it. Rain animation never touches it.
        void RefreshSurfaces()
        {
            if (!sheet) CreateSheet();
            bool changed = false;
            bool canopies = current.GetReadOnlyEntitiesWithPart<ShadePart>().Count != 0;
            LeafCover.Project(current, leaves);
            for (int i = 0; i < Count; i++)
            {
                int x = i % Zone.Width, y = i / Zone.Width;
                var kind = leaves[i] != 0 ? Surface.Hidden : Classify(current, current.GetCell(x,y), canopies);
                if (surfaces[i] == kind) continue;
                surfaces[i] = kind;
                changed = true;
                maskPixels[(Zone.Height - 1 - y) * Zone.Width + x] = kind switch
                {
                    Surface.Water => new Color32(255,0,0,255),
                    Surface.Hard => new Color32(0,255,0,255),
                    Surface.Sand => new Color32(0,0,255,255),
                    // The painted inlet includes banks and planks within water
                    // cells. Wash it continuously and keep the ripple impacts.
                    Surface.Ground or Surface.Inlet => new Color32(0,0,0,255),
                    _ => default
                };
            }
            if (changed)
            {
                mask.SetPixels32(maskPixels);
                mask.Apply(false, false);
            }
            sheet.enabled = true;
        }

        void CreateSheet()
        {
            grain = WeatherPixels.MakeGrain("Rain wash");
            mask = new Texture2D(Zone.Width, Zone.Height, TextureFormat.RGBA32, false, true)
            {
                name = "Rain exposure", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            wetMaterial = new Material(Resources.Load<Shader>("WetGround")) { hideFlags = HideFlags.HideAndDontSave };
            wetMaterial.SetTexture("_Grain", grain);
            var go = new GameObject("Wet ground") { layer = GameplayRenderLayers.WorldLayer };
            go.transform.SetParent(grid,false);
            go.transform.localScale = new Vector3(1, H/(float)W, 1);
            sheet = go.AddComponent<SpriteRenderer>();
            wetSprite = Sprite.Create(mask, new Rect(0,0,Zone.Width,Zone.Height),Vector2.zero,1,0,SpriteMeshType.FullRect);
            sheet.sprite = wetSprite;
            sheet.sharedMaterial = wetMaterial;
            sheet.sortingOrder = 2;
        }

        static Surface SurfaceAt(Zone zone, Cell cell)
            => LeafCover.At(zone,cell,true) ? Surface.Hidden : Classify(zone,cell,true);

        // A hidden canopy must not give itself away through a hole in the rain.
        static Surface Classify(Zone zone, Cell cell, bool canopies)
        {
            if (!Exposed(zone, cell, canopies))
                return Surface.Hidden;
            Surface kind = Surface.Ground;
            for (int i = 0; i < cell.Objects.Count; i++)
            {
                var owner = cell.Objects[i];
                if (owner.GetPart<RenderPart>() is not { Visible: true } render || render.ParentEntity != owner)
                    continue;
                if (owner.BlueprintName == "WaterPuddle" && zone.ZoneID == MarketLandingSite.ZoneID
                    && owner.GetIntProperty(MarketLandingSite.GroundKey) > 0
                    && zone.TileState.HasCoating(cell.X, cell.Y, "water"))
                    return Surface.Inlet;
                if (owner.GetPart<LiquidPoolPart>() is { Volume: > 0 } pool && pool.ParentEntity == owner
                    && WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell))
                    kind = Surface.Water;
                else if (owner.BlueprintName == "Duckboard" || owner.HasTag("Terrain")
                    && owner.GetPart<MaterialPart>()?.MaterialID is "Wood" or "Stone" or "Metal")
                    return Surface.Hard;
                else if (kind == Surface.Ground && owner.BlueprintName == "Sand") kind = Surface.Sand;
            }
            return zone.TileState.HasCoating(cell.X, cell.Y, "water") ? Surface.Water : kind;
        }

        Surface At(int x, int y)
        {
            if ((uint)x >= W * Zone.Width || (uint)y >= H * Zone.Height) return Surface.Hidden;
            return surfaces[y / H * Zone.Width + x / W];
        }

        void Drop(int cell, long frame)
        {
            uint seed = Mix((uint)cell + 121);
            int period = 43 + (int)(seed % 54);
            long local = frame + (seed >> 8) % period;
            int age = (int)(local % period) - 10;
            if (age >= 10) return;
            uint r = Mix(seed ^ (uint)(local / period));
            int x = cell % Zone.Width * W + (int)(r & 15);
            int y = cell / Zone.Width * H + (int)((r >> 4) % H);
            int strength = 96 + (int)((r >> 9) & 63);
            if (age < 0)
            {
                // Two depths, with a brighter head and a tapered, windblown tail.
                bool near = (r & 0x10000) != 0;
                int speed = near ? 8 : 5;
                int length = near ? 4 : 3;
                int fall = -age * speed;
                int head = x + fall / 5;
                int alpha = near ? strength : strength * 2 / 3;
                Mark(head, y - fall, 1, length, alpha);
                Mark(head + 1, y - fall - length, 1, length, alpha * 2 / 3);
                if (near) Mark(head + 2, y - fall - length * 2, 1, length, alpha / 3);
                return;
            }

            Surface hit = At(x, y);
            if (hit == Surface.Hidden) return;
            if (age == 0) { Mark(x - 1, y, 3, 1, strength); return; }
            if (hit is Surface.Water or Surface.Inlet)
            {
                int radius = 1 + age / 2, rise = 1 + age / 5;
                int alpha = strength * (11 - age) / 12;
                Mark(x - radius, y, 1, 1, alpha);
                Mark(x + radius, y, 1, 1, alpha);
                Mark(x - radius + 1, y - rise, radius * 2 - 1, 1, alpha);
                Mark(x - radius + 1, y + rise, radius * 2 - 1, 1, alpha / 2);
            }
            else if (age <= 3 && (r & 0x10000) != 0)
            {
                int lift = age == 2 ? 2 : 1;
                Mark(x - age, y - lift, 1, 1, strength / age);
                Mark(x + age, y - 1, 1, 1, strength / age);
            }
        }

        void Mark(int x, int y, int w, int h, int alpha)
        {
            // A short horizontal or vertical run touches at most two cells.
            if (At(x,y) == Surface.Hidden || At(x+w-1,y+h-1) == Surface.Hidden) return;
            drops.Rect(x, y, w, h, new Color32(167, 218, 243, (byte)alpha));
        }

        public void Dispose()
        {
            if (sheet) Release(sheet.gameObject);
            if (wetSprite) Release(wetSprite);
            if (wetMaterial) Release(wetMaterial);
            if (mask) Release(mask);
            if (grain) Release(grain);
            drops?.Dispose();
        }
    }
}

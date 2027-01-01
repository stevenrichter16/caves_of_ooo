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
    internal sealed partial class RegionalRain : IDisposable
    {
        const int W = 16, H = 24, Count = Zone.Width * Zone.Height;
        enum Surface : byte { Unknown, Hidden, Ground, Water, Sand, Hard, Inlet }
        readonly Transform grid;
        readonly Surface[] surfaces = new Surface[Count];
        readonly byte[] shelter = new byte[Count];
        readonly int[] firstDrop = new int[Zone.Height], endDrop = new int[Zone.Height];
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
            ResetContacts();
            if (sheet && sheet.enabled) sheet.enabled = false;
            current = null;
            wet = false;
            lastFrame = -1;
        }

        internal void Present(Zone zone, int tick, double seconds, bool worldPainted)
        {
            if (zone == null) { Hide(); return; }
            int next = tick / RegionalWeather.WindowTicks;
            bool entering = zone != current || window != next;
            if (entering)
            {
                ResetContacts();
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
            // Round sub-microsecond clock error away at exact sixtieths.
            long frame = (long)(seconds * 60 + .000001);
            if (worldPainted) RefreshSurfaces();
            if (entering)
            {
                var p = WorldMap.FromZoneID(current.ZoneID);
                showerSeed = Mix((uint)(p.x + p.y * WorldMap.Width) ^ (uint)WorldLocationContext.For(zone).WorldSeed);
                // The salt and oasis margins already paint their own wet contact
                // within each cell. A second square band would outline the grid.
                bool banks = FlatPixelBeatingMaterialsCatalog.IsSupportedZone(current);
                var offset = new Vector4(p.x * Zone.Width * W, -p.y * Zone.Height * H, banks ? 1 : 0, 0);
                wetMaterial.SetVector("_Origin",offset);
            }
            if (frame < lastFrame) ResetContacts();
            if (!PrepareContacts(worldPainted) && frame==lastFrame) return;
            lastFrame = frame;
            drops ??= new WeatherPixels(grid, "Regional rain", 2);
            splashes?.Begin();
            drops.Begin();
            // Staggered, incommensurate periods keep waves of drops from
            // falling in lockstep. Each new impact moves within its cell.
            for (int row = 0; row < Zone.Height; row++)
                for (int i = firstDrop[row]; i < endDrop[row]; i++)
                    Drop(i, frame);
            FineRain(frame);
            drops.Submit();
            splashes?.Submit();
        }

        // The mask has a single texel per tile. Only changes to disclosure,
        // shelter or material can upload it. Rain animation never touches it.
        void RefreshSurfaces()
        {
            if (!sheet) CreateSheet();
            bool changed = false;
            ProjectShelter(current, shelter, false);
            for (int i = 0; i < Count; i++)
            {
                int x = i % Zone.Width, y = i / Zone.Width;
                var kind = shelter[i] != 0 ? Surface.Hidden : Classify(current, current.GetCell(x,y), false);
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
                FindDropRows();
            }
            if (!sheet.enabled) sheet.enabled = true;
        }

        // An impact needs a visible origin. A falling tail can enter sight
        // from up to 18 pixels to the left and 88 pixels below. Keep those
        // origins too, in the original draw order, including gaps in a row.
        void FindDropRows()
        {
            Array.Fill(firstDrop, Count);
            Array.Clear(endDrop, 0, endDrop.Length);
            for (int y = 0; y < Zone.Height; y++)
            {
                int first = 0, last = Zone.Width - 1, start = y * Zone.Width;
                while (first <= last && surfaces[start + first] == Surface.Hidden) first++;
                if (first > last) continue;
                while (surfaces[start + last] == Surface.Hidden) last--;
                for (int row = y; row < Zone.Height && row <= y + 4; row++)
                {
                    int offset = row * Zone.Width;
                    firstDrop[row] = Math.Min(firstDrop[row], offset + Math.Max(0, first - 2));
                    endDrop[row] = Math.Max(endDrop[row], offset + last + 1);
                }
            }
        }

        // ShadePart.VisibleFixtureFromAbove searches up to 25 neighbouring
        // object lists per cell. Project each disclosed, intact fixture from
        // its canonical anchor once instead. Rain only tests the ground.
        internal static void ProjectShelter(Zone zone, byte[] shelter, bool includeDecks)
        {
            LeafCover.Project(zone, shelter);
            var providers = zone.GetReadOnlyEntitiesWithPart<ShadePart>();
            for (int i = 0; i < providers.Count; i++)
            {
                var owner = providers[i];
                var at = zone.GetEntityCell(owner);
                if (at == null || (!includeDecks && at.Level == WalkLevel.Upper)
                    || owner.GetPart<ShadePart>() is not { Shading: true } shade
                    || shade.ParentEntity != owner || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, at)
                    || !shade.IntactCanopy()) continue;

                int radius = Math.Min(shade.Radius, ShadePart.MaxRadius);
                if (radius < 0) continue;
                for (int y = Math.Max(0, at.Y - radius); y <= Math.Min(Zone.Height - 1, at.Y + radius); y++)
                for (int x = Math.Max(0, at.X - radius); x <= Math.Min(Zone.Width - 1, at.X + radius); x++)
                {
                    if (at.Level == WalkLevel.Upper && zone.GetCell(x, y, WalkLevel.Upper) == null) continue;
                    shelter[y * Zone.Width + x] = 1;
                }
            }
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
                var parts = owner.Parts;
                // The ordinary grass recipe has neither a material nor a
                // pool. Water or ice on the bed is still tested below.
                if (owner.BlueprintName == "Grass" && parts.Count == 3 &&
                    parts[0] is RenderPart && parts[1] is PhysicsPart && parts[2] is ExaminablePart)
                    continue;
                // Read the live list once. Most of the thousands of ordinary
                // ground owners have neither a pool nor a hard material.
                RenderPart render = null;
                LiquidPoolPart pool = null;
                MaterialPart material = null;
                for (int j = 0; j < parts.Count; j++)
                {
                    var part = parts[j];
                    if (part is RenderPart image) render ??= image;
                    else if (part is LiquidPoolPart liquid) pool ??= liquid;
                    else if (part is MaterialPart substance) material ??= substance;
                }
                if (render is not { Visible: true } || render.ParentEntity != owner)
                    continue;
                if (owner.BlueprintName == "WaterPuddle" && zone.ZoneID == MarketLandingSite.ZoneID
                    && owner.GetIntProperty(MarketLandingSite.GroundKey) > 0
                    && zone.TileState.HasCoating(cell.X, cell.Y, "water"))
                    return Surface.Inlet;
                if (pool is { Volume: > 0 } && pool.ParentEntity == owner
                    && WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell))
                    kind = Surface.Water;
                else if (owner.BlueprintName == "Duckboard" ||
                    material?.MaterialID is ("Wood" or "Stone" or "Metal") && owner.HasTag("Terrain"))
                    return Surface.Hard;
                else if (kind == Surface.Ground && owner.BlueprintName == "Sand") kind = Surface.Sand;
            }
            if (kind == Surface.Water || zone.TileState.HasCoating(cell.X, cell.Y, "water"))
                return zone.TileState.Get(cell.X,cell.Y) is { Cold: > 0 } ? Surface.Hard : Surface.Water;
            return kind;
        }

        Surface At(int x, int y)
        {
            if ((uint)x >= W * Zone.Width || (uint)y >= H * Zone.Height) return Surface.Hidden;
            return surfaces[y / H * Zone.Width + x / W];
        }

        public void Dispose()
        {
            if (sheet) Release(sheet.gameObject);
            if (wetSprite) Release(wetSprite);
            if (wetMaterial) Release(wetMaterial);
            if (mask) Release(mask);
            if (grain) Release(grain);
            drops?.Dispose();
            splashes?.Dispose();
        }
    }
}

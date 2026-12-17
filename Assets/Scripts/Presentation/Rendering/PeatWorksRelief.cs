using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Paint only after the flat catalog has selected the real, visible material.
    // Only the disclosed ground material can be recalled on the map.
    internal sealed class PeatWorksRelief : IDisposable
    {
        private readonly Texture2D fen = Resources.Load<Texture2D>(FlatPixelSoddenTravelCatalog.GroundResourcePath);
        private readonly Texture2D travel = Resources.Load<Texture2D>(FlatPixelSoddenTravelCatalog.ResourcePath);
        private readonly Texture2D floor = Resources.Load<Texture2D>(FlatPixelCellarFloorCatalog.ResourcePath);
        private readonly PeatWorksPalette atlas = new PeatWorksPalette();

        // A cell can contribute slices to nine neighbors. Cache only the visual
        // response for this pass, never an entity or a remembered light.
        private enum Source : byte { Unknown, None, Tree, Reeds, Lamp, Wall }
        private readonly (Source kind, float strength)[] sources = new (Source, float)[Zone.Width * Zone.Height];

        internal const int DuskSteps = 20;
        // Center each 200-tick transition on the clock boundary. Stepping the
        // world clock drives both directions, including the midnight wrap.
        internal static int LightStep(int tick)
        {
            int t = Math.Max(0, tick) % WorldClock.DayLengthTicks;
            int fromNight = Math.Abs(t - 3 * WorldClock.BandLengthTicks);
            int distance = Math.Min(fromNight, WorldClock.DayLengthTicks - fromNight);
            int intoTransition = WorldClock.BandLengthTicks + 100 - distance;
            return Mathf.Clamp((intoTransition + 5) / 10, 0, DuskSteps);
        }

        internal int Step { get; private set; } = -1;
        private bool Evening => Step > 0;

        internal PeatWorksRelief() => BeginPass(true);

        internal void BeginPass(bool full)
        {
            Array.Clear(sources, 0, sources.Length);
            if (!full) return;
            int step = LightStep(WorldClock.CurrentTick);
            if (step == Step) return;
            Step = step;
            atlas.SetLight(step);
        }
        internal PeatWorksFog Fog { get; private set; }
        internal void BeginFog(Zone zone, Transform grid)
        {
            Fog ??= new PeatWorksFog(grid,atlas);
            Fog.Begin(zone);
        }
        public void Dispose() { Fog?.Dispose(); atlas.Dispose(); }

        // Keep the disclosed board and pool connection masks, including board
        // overlays below an occupant and the distinction between drained and full.
        private static bool Frame(Tile tile, Texture2D texture, out int index)
        {
            index = -1;
            if (!texture || !tile || !tile.sprite || tile.sprite.texture != texture) return false;
            index = (int)tile.sprite.rect.x / 16;
            return true;
        }

        private Tile At(int index) => atlas.Get(index);
        private Tile Water(int index, int x, int y)
        {
            if (index >= 20) return At(PeatWorksPalette.Spent + index - 20);
            return At(PoolFrame(index - 4, x, y));
        }

        internal static int PoolFrame(int mask, int x, int y)
        {
            // Follow the long axis across tile boundaries. Interior water keeps
            // its scattered ripples, independent of the contour of the bank.
            int phase = (mask & 5) != 5 ? x : (mask & 10) != 10 ? y : Pattern(x, y);
            return PeatWorksPalette.Mire + (phase % PeatWorksPalette.WaterPatterns) * 16 + mask;
        }

        private static int Snag(int x, int y)
            => PeatWorksPalette.Snag + (Pattern(x,y) % PeatWorksPalette.TreeCount) * PeatWorksPalette.TreeSlices;

        internal static int Pattern(int x, int y)
        {
            uint v = unchecked((uint)(x * 982451653 ^ y * 961748927));
            v = unchecked((v ^ (v >> 16)) * 0x7feb352du);
            return (int)((v ^ (v >> 15)) & 31);
        }

        // Use the same NESW order as the last-seen terrain. Live joins and
        // cast shadows can only come from visible, disclosed masonry.
        private int Walls(Zone zone, int x, int y)
            => (SourceAt(zone,x,y-1).kind == Source.Wall ? 1 : 0)
             | (SourceAt(zone,x+1,y).kind == Source.Wall ? 2 : 0)
             | (SourceAt(zone,x,y+1).kind == Source.Wall ? 4 : 0)
             | (SourceAt(zone,x-1,y).kind == Source.Wall ? 8 : 0);

        internal Tile CastShade(Zone zone, int x, int y, in FlatPixelGreyboxCell flat, bool walls, bool trees)
        {
            if (!flat.LocalGround || flat.RepresentedMire || flat.Kind == FlatPixelGreyboxKind.Wall) return null;
            bool grass = Frame(flat.GroundTile,fen,out int i) && i < 4;
            if (!grass && !Frame(flat.GroundTile,floor,out _)) return null;
            int mask = walls ? Walls(zone,x,y) : 0;
            if (mask != 0) return At(PeatWorksPalette.Shade + mask);
            if (grass && trees)
                for (int row=0;row<=1;row++)
                for (int dx=-1;dx<=1;dx++)
                    if (SourceAt(zone,x+dx,y-row).kind == Source.Tree)
                        return At(PeatWorksPalette.TreeShade + row*3 + 1-dx);
            return null;
        }

        internal void Paint(Zone zone, int x, int y, in FlatPixelGreyboxCell flat, ref Tile ground,
            ref Tile front, ref Tile detail, out Color detailColor)
        {
            detailColor = Color.white;
            var variant = Pattern(x, y);
            var surface = SeenTerrain.Unknown;
            bool grass = false;
            if (flat.LocalGround && Frame(ground, fen, out int substrate))
            {
                if (substrate < 4)
                {
                    grass = true;
                    surface = SeenTerrain.Grass;
                    ground = At(PeatWorksPalette.GrassFrame(x,y));
                }
                else if (flat.RepresentedMire)
                {
                    surface = SeenTerrain.Mire;
                    ground = Water(substrate, x, y);
                }
            }
            else if (flat.LocalGround && Frame(ground, floor, out _))
            {
                surface = SeenTerrain.StoneFloor;
                ground = At(PeatWorksPalette.FloorFrame(x,y));
            }

            // The two bolted fixtures can still arrive as glyphs. Respect the
            // renderer's selected body and any explicit change of appearance.
            if (front && flat.Owner is { } item && (item.BlueprintName == "AbandonedFieldWorkRig"
                || item.BlueprintName == "PeatWorksStillCase"))
            {
                var render = item.GetPart<RenderPart>();
                var repair = item.GetPart<RepairablePart>();
                if (render != null && repair != null && item.GetPart<PhysicsPart>() is { Solid:true, Takeable:false }
                    && string.IsNullOrEmpty(render.GlyphVariants))
                {
                    int offset = repair.Repaired ? 1 : 0;
                    if (item.BlueprintName == "AbandonedFieldWorkRig" && render.RenderString == "n"
                        && render.ColorString == "&y" && item.GetPart<HarvestablePart>() is { Harvested:false })
                        front = At(PeatWorksPalette.Rig+offset);
                    if (item.BlueprintName == "PeatWorksStillCase" && render.RenderString == "="
                        && render.ColorString == "&c" && item.HasPart<ContainerPart>())
                        front = At(PeatWorksPalette.FieldCase+offset);
                }
            }
            else if (flat.NativeForeground && front)
            {
                switch (flat.Owner?.BlueprintName)
                {
                    case "MirePool":
                        if (flat.RepresentedMire && Frame(front, fen, out int water) && water >= 4)
                        {
                            surface = SeenTerrain.Mire;
                            front = Water(water, x, y);
                        }
                        break;
                    case "Duckboard":
                        if (Frame(front, travel, out int board) && board < 16)
                        {
                            surface = SeenTerrain.Duckboard;
                            front = At(PeatWorksPalette.Planks + board);
                        }
                        break;
                    case "PeatBank":
                        surface = SeenTerrain.PeatBank;
                        front = At(PeatWorksPalette.Bank + (x & 7));
                        break;
                    case "DeadTree": front = At(Snag(x,y) + PeatWorksPalette.Root); break;
                    case "Player": front = At(PeatWorksPalette.Traveler); break;
                    case "MawToad": front = At(PeatWorksPalette.Toad); break;
                    case "SariSnake": front = At(PeatWorksPalette.Snake); break;
                    case "SoddenWorksLocker": front = At(PeatWorksPalette.Locker); break;
                    case OilStrainingPart.Blueprint: front = At(PeatWorksPalette.Strainer); break;
                    case "Reeds": front = At(PeatWorksPalette.Rush + variant % PeatWorksPalette.RushCount); break;
                    case "StoneWall":
                        surface = SeenTerrain.StoneWall;
                        front = At(PeatWorksPalette.WallFrame(x,y,Walls(zone,x,y)));
                        break;
                }
            }
            if (Frame(detail, travel, out int covered) && covered < 16)
            {
                surface = SeenTerrain.Duckboard;
                detail = At(PeatWorksPalette.Planks + covered);
            }
            Fog?.Observe(x,y,surface);
            if (!detail && surface == SeenTerrain.StoneFloor && IsActor(flat))
                detail = At(PeatWorksPalette.Footing);
            if (detail || !grass || flat.Owner?.BlueprintName == "DeadTree") return;

            // Only the middle of the bottom row is a solid trunk. The other
            // eight slices stay on the decoration layer behind occupants.
            bool actor = IsActor(flat);
            float opacity = 1;
            int nearest = int.MaxValue, glow = -1;
            for (int row = -1; row <= 2; row++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int tx = x + dx, ty = y + row;
                var source = SourceAt(zone, tx, ty);
                if (source.kind == Source.None) continue;
                if (row >= 0 && source.kind == Source.Tree)
                {
                    detail = At(Snag(tx,ty) + (2-row)*3 + (1-dx));
                    if (front != null || actor) detailColor.a = .28f;
                    return;
                }
                if (row>1) continue;
                int slice = (1 - row) * 3 + (1 - dx);
                int distance = dx * dx + row * row;
                if (distance >= nearest) continue;
                if (source.kind == Source.Lamp) glow = PeatWorksPalette.Lamp + slice;
                else if (source.kind == Source.Reeds && surface == SeenTerrain.Grass
                    && (!front || flat.Owner?.BlueprintName == "Reeds"))
                    glow = PeatWorksPalette.Glimmer + (Pattern(tx,ty)%PeatWorksPalette.ReedSkirts)*9 + slice;
                else continue;
                nearest = distance;
                opacity = source.strength;
            }
            if (actor && nearest != 0) detail = At(PeatWorksPalette.Footing);
            else if (glow >= 0)
            {
                detail = At(actor ? PeatWorksPalette.LitFooting : glow);
                detailColor.a = opacity;
            }
        }

        // The regional fallback classifies native actors as Unknown in some zones.
        private static bool IsActor(in FlatPixelGreyboxCell flat)
            => flat.Kind == FlatPixelGreyboxKind.Player || flat.Kind == FlatPixelGreyboxKind.Actor
                || flat.Owner != null && (flat.Owner.HasTag("Player") || flat.Owner.HasPart<BrainPart>());

        private (Source kind, float strength) SourceAt(Zone zone, int x, int y)
        {
            if ((uint)x >= Zone.Width || (uint)y >= Zone.Height) return (Source.None, 0f);
            ref var entry = ref sources[y * Zone.Width + x];
            if (entry.kind != Source.Unknown) return entry;
            var owner = VisibleSource(zone,x,y);
            if (owner != null)
            {
                if (owner.BlueprintName == "StoneWall" && Native(zone,x,y,owner))
                    return entry = (Source.Wall, 1f);
                if (owner.BlueprintName == "DeadTree" && Native(zone,x,y,owner))
                    return entry = (Source.Tree, 1f);
                if (owner.BlueprintName == "Reeds" && Native(zone,x,y,owner))
                    return entry = (Source.Reeds, 1f);
                if (Evening && WarmLamp(zone,owner,out float strength))
                    return entry = (Source.Lamp, strength);
            }
            return entry = (Source.None, 0f);
        }

        private static bool Native(Zone zone, int x, int y, Entity owner)
            => FlatPixelSoddenTravelCatalog.ForegroundFrame(owner, zone.TileState.Get(x, y), x, y) >= 0;

        // Only decorate the immediate ground. No simulated light, revealed cells
        // or extra sight range. The last equal layer wins just as in the catalog.
        private static Entity VisibleSource(Zone zone, int x, int y)
        {
            var cell = zone.GetCell(x, y);
            if (cell == null || !cell.IsVisible || !cell.Explored || cell.ParentZone != zone
                || cell.X != x || cell.Y != y) return null;
            Entity top = null;
            int layer = int.MinValue;
            foreach (var candidate in cell.Occupants)
            {
                if (!FlatPixelFallbackCatalog.CurrentOwner(zone, cell, candidate, out var render)
                    || render.RenderLayer < layer) continue;
                top = candidate;
                layer = render.RenderLayer;
            }
            return top;
        }

        private static bool WarmLamp(Zone zone, Entity owner, out float strength)
        {
            strength = 0f;
            var light = owner.GetPart<LightSourcePart>();
            if (light == null || light.ParentEntity != owner || !light.Enabled || light.Radius < 1
                || !(light.Intensity > 0) || !float.IsFinite(light.Intensity)) return false;
            if (owner.GetPart<PlaceConditionLightPart>() is { } lamp &&
                (!lamp.TryReadState(zone, out bool lit) || !lit)) return false;
            strength = Mathf.Clamp01(light.Intensity);
            return light.LightColor == "&Y" || light.LightColor == "&y"
                || light.LightColor == "&R" || light.LightColor == "&r"
                || owner.HasPart<TorchLightPart>() || owner.HasPart<CampfirePart>();
        }
    }
}

using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;
using Role = CavesOfOoo.Core.MarketLandingSite.Role;

namespace CavesOfOoo.Rendering
{
    internal sealed class MarketLandingTile : Tile
    {
        internal Sprite[] Frames;
        internal float Speed;
        internal bool Once, Verge;

        public override bool GetTileAnimationData(Vector3Int position, ITilemap map, ref TileAnimationData data)
        {
            if (Frames.Length < 2) return false;
            data.animatedSprites = Frames;
            data.animationSpeed = Speed;
            data.animationStartTime = 0;
            if (Once) data.flags = TileAnimationFlags.LoopOnce;
            return true;
        }
    }

    /// <summary>Only the original site floors and their disclosed fixtures opt in.
    /// Never replaces a visitor, pickup, changed floor, or hidden occupant.</summary>
    internal sealed class FlatPixelMarketLanding : IDisposable
    {
        const int Width = 32, Height = 48;
        readonly Texture2D terrain = Resources.Load<Texture2D>("Sprites/Live16x24/market-terrain");
        readonly Texture2D goods = Resources.Load<Texture2D>("Sprites/Live16x24/market-goods");
        readonly Tile[] ground = new Tile[MarketLandingSite.Width * MarketLandingSite.Height];
        readonly Dictionary<Role, Tile> fixtures = new();
        readonly List<Object> owned = new();
        Tile lowered, raised, lifting, lowering;
        Entity observed;
        float settles;
        bool lastRaised;

        Sprite Slice(Texture2D source, int x, int y, int w, int h, int u, int v)
        {
            var body = Sprite.Create(source, new Rect(x, source.height-y-h, w, h),
                new Vector2((float)u/w, 1f-(float)v/h), Width, 0, SpriteMeshType.FullRect);
            body.hideFlags = HideFlags.HideAndDontSave;
            owned.Add(body);
            return body;
        }

        MarketLandingTile Make(string name, Sprite[] frames, float speed = 0, bool once = false)
        {
            var tile = ScriptableObject.CreateInstance<MarketLandingTile>();
            tile.name = "Market Landing " + name;
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.sprite = frames[0];
            tile.Frames = frames;
            tile.Speed = speed;
            tile.Once = once;
            tile.flags = TileFlags.None;
            tile.colliderType = Tile.ColliderType.None;
            owned.Add(tile);
            return tile;
        }

        Tile Floor(int index, bool water)
        {
            if (ground[index]) return ground[index];
            var frames = new Sprite[water ? 3 : 1];
            for (int i = 0; i < frames.Length; ++i)
            {
                int k = 3 * index + i;
                frames[i] = Slice(terrain, k % MarketLandingSite.Width * Width,
                    k / MarketLandingSite.Width * Height, Width, Height, 16, 24);
            }
            var tile = Make("bed " + index, frames, 2.5f);
            int x = index % MarketLandingSite.Width, y = index / MarketLandingSite.Width;
            tile.Verge = x == 0 || x == MarketLandingSite.Width-1 || y == 0 || y == MarketLandingSite.Height-1;
            return ground[index] = tile;
        }

        Tile Hoist(Entity owner, MarketWinchPart winch, bool portrait)
        {
            if (!lowered)
            {
                Sprite Frame(int i) => Slice(goods, i%10*128, 128+i/10*176, 128,176,10,80);
                var up = new Sprite[40];
                var down = new Sprite[40];
                for (int i = 0; i < up.Length; ++i)
                {
                    up[i] = Frame(i);
                    down[i] = Frame(i+40);
                }
                lowered = Make("loaded", new[] {up[0]});
                raised = Make("suspended", new[] {up[39]});
                lifting = Make("lifting", up, 20, true);
                lowering = Make("lowering", down, 20, true);
            }
            if (portrait) return winch.Raised ? raised : lowered;
            // Multiple paint passes can observe a single committed turn.
            // Reopening a save should show the settled load immediately.
            if (observed != owner) settles = 0;
            else if (lastRaised != winch.Raised) settles = Time.time + 2f;
            observed = owner;
            lastRaised = winch.Raised;
            if (Time.time < settles) return lastRaised ? lifting : lowering;
            return lastRaised ? raised : lowered;
        }

        internal Tile Fixture(Entity owner, bool portrait = false)
        {
            if (!goods) return null;
            var role = (Role)owner.GetIntProperty(MarketLandingSite.RoleKey);
            if (role == Role.Windlass && owner.GetPart<MarketWinchPart>() is { } winch)
                return Hoist(owner, winch, portrait);
            if (fixtures.TryGetValue(role, out var tile)) return tile;
            // Trim packing margins for dialogue and examine portraits. The
            // pivot in the untrimmed 128-pixel slot still sets the world pose.
            Sprite still = role switch
            {
                Role.Porter => Slice(goods, 48, 13, 32, 48, 16, 33),
                Role.Grain => Slice(goods, 128+49, 8, 31, 35, 15, 23),
                Role.Stack => Slice(goods, 256+49, 0, 43, 59, 15, 32),
                Role.Crate => Slice(goods, 384+46, 16, 32, 43, 18, 16),
                Role.Bundle => Slice(goods, 512+47, 5, 35, 49, 17, 27),
                Role.Rack => Slice(goods, 640, 0, 128, 128, 64, 6),
                _ => null
            };
            if (!still) return null;
            return fixtures[role] = Make(role.ToString(), new[] { still });
        }

        public FlatPixelGreyboxCell Paint(Cell cell, FlatPixelGreyboxCell original)
        {
            if (!terrain || !goods || original.Remembered || !cell.IsVisible) return original;
            int index = MarketLandingSite.TileIndex(cell.X,cell.Y);
            Entity bed = null;
            foreach (var e in cell.Objects)
                if (e.GetIntProperty(MarketLandingSite.GroundKey) == index + 1
                    && e.GetPart<RenderPart>() is {Visible:true}
                    && e.BlueprintName == MarketLandingSite.Ground(cell.X, cell.Y))
                { bed = e; break; }
            if (bed == null) return original;
            bool water = bed.BlueprintName == "WaterPuddle";
            var kind = water ? FlatPixelGreyboxGround.Water :
                bed.BlueprintName == "RoadStone" ? FlatPixelGreyboxGround.Road : FlatPixelGreyboxGround.Ground;
            var owner = original.Owner;
            bool bare = owner == bed;
            Tile prop = bare || owner == null ? null : Fixture(owner);
            return new FlatPixelGreyboxCell(Floor(index,water),
                bare ? null : prop ? prop : original.ForegroundTile, Color.white,
                prop ? Color.white : original.ForegroundColor, owner, original.Kind, kind, false,
                original.BlocksMovement, original.GroundDecorationTile,
                !bare && (prop || original.NativeForeground), true, original.RepresentedBrine, original.RepresentedMire,
                prop || original.PreserveRenderColorCue, original.AmbientBackdrop, original.RepresentedMucilage,
                original.RepresentedAcid, original.PreserveAuthoredNativeColor);
        }

        public void Dispose()
        {
            foreach (var obj in owned)
                if (Application.isPlaying) Object.Destroy(obj); else Object.DestroyImmediate(obj);
            owned.Clear();
        }
    }
}

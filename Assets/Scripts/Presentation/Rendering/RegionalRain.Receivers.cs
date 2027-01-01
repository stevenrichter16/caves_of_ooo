using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // One byte per native column. Zero is clear, otherwise store the
    // height above the bottom of the cell. Ignore shadows and haze.
    internal readonly struct RainRim
    {
        readonly ulong left, right;
        RainRim(ulong left, ulong right) { this.left = left; this.right = right; }
        internal int Height(int x) => (byte)((x < 8 ? left : right) >> (8 * (x & 7)));
        internal bool Empty => (left | right) == 0;
        internal bool SameAs(RainRim other) => left==other.left && right==other.right;

        internal static RainRim Read(Color32[] pixels, int stride, int u, int v,
            Texture2D readable = null, int height = 24)
        {
            ulong a = 0, b = 0;
            int offset = (24-height)/2;
            // Read the current bytes of a mutable page once per sprite.
            // Other import formats still use Unity's format conversion.
            var rgba = pixels == null && readable.format == TextureFormat.RGBA32
                ? readable.GetPixelData<Color32>(0) : default;
            if (rgba.IsCreated) stride = readable.width;
            for (int x = 0; x < 16; ++x)
            for (int y = height - 1; y >= 0 && y+offset >= 0; --y)
            {
                bool ink = pixels != null ? pixels[(v+y)*stride+u+x].a >= 166
                    : rgba.IsCreated ? rgba[(v+y)*stride+u+x].a >= 166
                    : readable.GetPixel(u+x,v+y).a >= .65f;
                if (!ink) continue;
                ulong h = (ulong)(y + 1 + offset) << (8 * (x & 7));
                if (x < 8) a |= h;
                else b |= h;
                break;
            }
            return new RainRim(a,b);
        }
    }

    internal sealed partial class PeatWorksRelief
    {
        internal RainRim RainEdge(Texture2D texture, Rect rect) => atlas.RainEdge(texture,rect);
        internal bool MutablePage(Texture2D texture) => atlas.MutablePage(texture);
    }

    public sealed partial class AnimatedEntityRenderer
    {
        internal void CatchRain(Zone zone, RegionalRain shower)
        {
            if (_zone != zone || !FlatViewsCurrent) return;
            foreach (var view in _views.Values)
            {
                if (!view.Flat || view.Dying || !view.Body || !view.Body.enabled || !view.Body.sprite
                    || !view.Body.gameObject.activeInHierarchy || view.Body.color.a <= 0) continue;
                var cell = zone.GetEntityCell(view.Entity);
                if (!shower.ExposedBody(cell, view.Entity)) continue;
                shower.Pose(view.Body, _peatFigures, FlatPixelSharedStorageCatalog.HasKnownRole(view.Entity)
                    ? RegionalRain.Catch.Lid : RegionalRain.Catch.Body);
            }
        }
    }

    public partial class EnvironmentSpriteRenderer
    {
        // Read only the occupied layers of the submitted flat drawing. A
        // plant behind an actor, a remembered owner and an empty upper tile
        // cannot manufacture a contact. Static poses need no second renderer.
        internal void CatchRain(Zone zone, RegionalRain rain)
        {
            if (zone != foliageZone || !RenderingEnabled || !FlatPixelGreyboxEnabled || !_overlayTilemap) return;
            // Establish the overhead plane before considering anyone below it.
            bool raised = zone == upperZone && upperObjects && zone.UpperLayout != null;
            if (raised)
                foreach (var top in zone.UpperCells)
                    if (top is { IsVisible:true, Explored:true, IsInterior:false }
                        && rain.Open(top.Y*Zone.Width+top.X)
                        && zone.UpperLayout.TrySupport(top.X,top.Y,out var support))
                        rain.Deck(top.Y*Zone.Width+top.X,support);
            for (int i = 0; i < _flatPaintReceipts.Length; ++i)
            {
                ref readonly var receipt = ref _flatPaintReceipts[i];
                if (receipt.Zone != zone || receipt.Cell is not { IsVisible:true, Explored:true, IsInterior:false } cell
                    || !rain.Open(i)) continue;
                int x = cell.X, y = cell.Y;
                var pos = new Vector3Int(x, Zone.Height-1-y, 0);
                if (leaves != null && leaves[i].Branch is { } branch && leaves[i].Alpha >= .7f)
                    rain.Plant(branch.sprite, x, y, 0, _peatWorks);
                // The ground already has its wash and impacts. A vacant
                // foreground cannot add a second silhouette on that bed.
                if (receipt.AuthoredBed && !_overlayTilemap.HasTile(pos)) continue;
                var art = windArt[pos.y*Zone.Width+x];
                RainOnForeground(rain,zone,cell,receipt.Owner,_overlayTilemap,pos,art.g,0);
            }
            if (!raised) return;
            foreach (var cell in zone.UpperCells)
            {
                int key = cell.Y*Zone.Width+cell.X;
                if (cell is not { IsVisible:true, Explored:true, IsInterior:false } || !rain.Open(key)) continue;
                var pos = new Vector3Int(cell.X,Zone.Height-1-cell.Y,0);
                RainOnForeground(rain,zone,cell,UpperOwner(cell),upperObjects,pos,
                    windArt[pos.y*Zone.Width+pos.x].a,ArchwayArt.Lift);
            }
        }

        void RainOnForeground(RegionalRain rain, Zone zone, Cell cell, Entity owner,
            Tilemap map, Vector3Int pos, byte plant, int lift)
        {
            if (owner == null) return;
            // Reject an empty floor before testing the more expensive tag,
            // body and storage rules. Use live parts so an opened or moved
            // object has no stale profile, even on the same simulation tick.
            bool foliage = plant is Herb or Rush or Shrub or Tree or Crown or Stiff;
            ContainerPart container = null;
            PhysicsPart physics = null;
            bool brain = false;
            var parts = owner.Parts;
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (part is ContainerPart lid) container ??= lid;
                else if (part is PhysicsPart body) physics ??= body;
                else if (part is BrainPart) brain = true;
            }
            if (!foliage && container == null && physics is not { Solid:true } &&
                !brain && !owner.HasTag("Creature") && !owner.HasTag("Player")) return;
            // The lid that was drawn owns the contact, even on a walkable
            // basket. Contents, locks and the chest mimic's allegiance are
            // deliberately irrelevant to the appearance of the rain.
            if (container?.ParentEntity==owner
                && (FlatPixelSharedStorageCatalog.HasKnownRole(owner) || !Walker(owner)))
            {
                if (cell.GetTopVisibleObject()==owner
                    && WorldResourceActions.DisclosedGroundOccupant(owner,zone,cell)
                    && rain.Uncovered(cell)
                    && (!Walker(owner) || !rain.Actors || !rain.Actors.NearbyBody(zone,owner)))
                    rain.Standing(map,pos,lift,_peatWorks,RegionalRain.Catch.Lid);
                return;
            }
            if (foliage)
            {
                rain.Standing(map,pos,lift,_peatWorks,RegionalRain.Catch.Leaf);
                return;
            }
            if (Walker(owner))
            {
                if (rain.ExposedBody(cell,owner) && (!rain.Actors || !rain.Actors.NearbyBody(zone,owner)))
                    rain.Standing(map,pos,lift,_peatWorks,RegionalRain.Catch.Body);
                return;
            }
            if (physics is not { Solid:true }
                || owner.HasPart<LiquidPoolPart>() || cell.GetTopVisibleObject()!=owner
                || !WorldResourceActions.DisclosedGroundOccupant(owner,zone,cell)) return;
            // Fungal caps shed a bead like leaves. Rigid containers and
            // stone only kick up the short, low splash of the bridge boards.
            bool soft = owner.HasTag("Vegetation") || owner.BlueprintName is "FruitingBody"
                or "BloomingFruitingBody" or "MycelialColumn" or "VineWall";
            rain.Standing(map,pos,lift,_peatWorks,soft ? RegionalRain.Catch.Leaf : RegionalRain.Catch.Board);
        }
    }

    internal sealed partial class RegionalRain
    {
        internal EnvironmentSpriteRenderer Scenery;
        internal AnimatedEntityRenderer Actors;

        // Native sprites retain their contours across palette changes. Wildlife
        // reactions can rewrite the very same padded slice between gestures.
        readonly Dictionary<Sprite,(RainRim Rim,Texture2D Mutable,uint Version)> rims = new(96);
        readonly Catch[] decks = new Catch[Count];
        internal bool Open(int key) => surfaces[key] != Surface.Hidden && surfaces[key] != Surface.Unknown;
        internal void Deck(int key, UpperSupport support)
            => decks[key] = support==UpperSupport.Span ? Catch.Board : Catch.Bank;
        internal bool Uncovered(Cell at)
            => at.Level == WalkLevel.Upper || decks[at.Y*Zone.Width+at.X]==Catch.None;

        internal bool ExposedBody(Cell at, Entity owner)
        {
            if (at is not { IsVisible:true, Explored:true, IsInterior:false }
                || !Open(at.Y*Zone.Width+at.X) || at.GetTopVisibleObject() != owner
                || !WorldResourceActions.DisclosedGroundOccupant(owner,current,at)
                || owner.HasTag("Corpse") || CombatSystem.IsDeathHandled(owner)
                || owner.GetStat("Hitpoints")?.Value <= 0) return false;
            // A person under the span stays dry even when we peel it back.
            return Uncovered(at);
        }

        RainRim Edge(Sprite sprite, PeatWorksRelief land, PeatWorksFigures figures, bool tileBody = false)
        {
            if (rims.TryGetValue(sprite,out var old)
                && (old.Mutable is null || old.Mutable.updateCount==old.Version)) return old.Rim;
            var rect = sprite.rect;
            var texture = sprite.texture;
            RainRim rim = default;
            bool native = texture && sprite.pixelsPerUnit == W && !sprite.packed;
            if (native && rect.width == W && (rect.height == H || rect.height == W))
            {
                rim = figures?.RainEdge(texture,rect) ?? land?.RainEdge(texture,rect) ?? default;
                if (rim.Empty && texture.isReadable)
                    rim = RainRim.Read(null,0,(int)rect.x,(int)rect.y,texture,(int)rect.height);
            }
            else if (tileBody && native && texture.isReadable && rect.width is 24 or 32 && rect.height is 24 or 32
                && sprite.pivot == rect.size * .5f)
            {
                // Centered wildlife pages include travel, ground shadows and
                // loose leaves outside the actor's cell. Keep its central 16
                // columns and the rise above its head. Never squash the pose.
                int u = (int)rect.x + ((int)rect.width-W)/2;
                rim = RainRim.Read(null,0,u,(int)rect.y,texture,(int)rect.height);
                rims[sprite] = (rim,texture,texture.updateCount);
                return rim;
            }
            // The shared sky page can change its alpha without changing
            // sprite identity. Re-read its contour after each such upload.
            rims[sprite] = land?.MutablePage(texture) == true
                ? (rim,texture,texture.updateCount) : (rim,null,0);
            return rim;
        }

        internal void Plant(Sprite sprite, int x, int y, int lift, PeatWorksRelief land)
        {
            if (sprite) Register(Edge(sprite,land,null), x*W, (y+1)*H-lift, false, Catch.Leaf);
        }

        struct TileEdge
        {
            internal Tilemap Map;
            internal Vector3Int Position;
            internal int Lift;
            internal PeatWorksRelief Land;
            internal Catch Kind;
        }
        readonly List<TileEdge> movingEdges = new(128);

        internal void Standing(Tilemap map, Vector3Int pos, int lift, PeatWorksRelief land, Catch kind)
        {
            var edge = new TileEdge { Map=map, Position=pos, Lift=lift, Land=land, Kind=kind };
            if (kind==Catch.Body || map.GetAnimationFrameCount(pos)>1)
                movingEdges.Add(edge);
            else DrawnEdge(edge);
        }

        void DrawnEdge(in TileEdge edge)
        {
            var pos=edge.Position;
            var sprite = edge.Map.GetSprite(pos);
            if (!sprite) return;
            if (edge.Kind==Catch.Leaf)
            {
                Plant(sprite,pos.x,Zone.Height-1-pos.y,edge.Lift,edge.Land);
                return;
            }
            Matrix4x4 transform = edge.Map.GetTransformMatrix(pos);
            Register(Edge(sprite,edge.Land,null,edge.Kind==Catch.Body), pos.x*W+Mathf.RoundToInt(transform.m03*W),
                (Zone.Height-pos.y)*H-edge.Lift-Mathf.RoundToInt(transform.m13*W),transform.m00<0, edge.Kind);
        }

        internal void Pose(SpriteRenderer body, PeatWorksFigures figures, Catch kind)
        {
            // Native motion sprites are bottom centered. Include the actual
            // walk bounce and stair rise, rather than snapping to the next cell.
            Vector3 p = grid.InverseTransformPoint(body.transform.position);
            Register(Edge(body.sprite,null,figures),Mathf.RoundToInt(p.x*W)-W/2,
                Zone.Height*H-Mathf.RoundToInt(p.y*W),body.flipX,kind);
        }
    }
}

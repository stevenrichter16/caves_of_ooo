using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    /// <summary>One borrowed sheet, lazily sliced at native resolution. A
    /// slice represents its own live owner only. The cast travels with the
    /// person. A floor survives a visitor, never its own removal.</summary>
    internal sealed class FlatPixelGroveVillageCatalog : IDisposable
    {
        readonly GroveVillage plan;
        const int Columns = 32;
        readonly Texture2D atlas;
        readonly Tile[] tiles;
        readonly int springStart, shadeStart, canopyStart;
        internal Texture2D Sheet => atlas;
        const int ShadeCount = 255;
        readonly int[,] floor = new int[Zone.Width, Zone.Height];
        readonly int[,] set = new int[Zone.Width, Zone.Height];

        internal FlatPixelGroveVillageCatalog(GroveVillage plan)
        {
            this.plan = plan;
            // Keep packing in sync with Tools/Earfold and Tools/Towns. Only occupied parts
            // are packed. The drum and Dema both stand on independent boards.
            int next = plan.Cast.Length, raised = 0;
            for (int y = 0; y < Zone.Height; ++y)
            for (int x = 0; x < Zone.Width; ++x)
            {
                char mark = plan.Mark(x,y);
                if (plan.Floor(mark) != null || plan.Overhang(x,y)) floor[x,y] = next++;
                if (mark == '#' || plan.Fixture(x,y) != null)
                    set[x,y] = plan.RaisedCanopy(mark) ? -++raised : next++;
            }
            springStart = next;
            next += 2;
            shadeStart = next;
            next += ShadeCount;
            // A sail and the cart under it are one physical object per
            // column. Reserve three rows per strip after the normal page.
            canopyStart = (next+Columns-1)/Columns*Columns;
            if (raised != 0) next = canopyStart + (raised+Columns-1)/Columns*Columns*3;
            tiles = new Tile[next];
            var texture = Resources.Load<Texture2D>(plan.Atlas);
            if (texture && texture.width == Columns * 16 && texture.height == ((next + Columns - 1) / Columns) * 24)
                atlas = texture;
        }

        internal static bool Applies(Zone zone) => GroveVillage.Current(zone) != null;

        // The long open turns in this village contain over a thousand such
        // cells. Identify only the current owner for the walk comparison.
        // A real paint still resolves sight, appearance, state and crowns.
        internal static bool SoleGrass(Cell cell, out Entity owner)
        {
            owner = null;
            if (cell.Objects.Count != 1 || cell.SpatialOwners != null || cell.SpatialAnchors != null)
                return false;
            var grass = cell.Objects[0];
            if (grass?.BlueprintName != "Grass" || grass.Parts.Count != 3 ||
                grass.Parts[0]?.GetType() != typeof(RenderPart) ||
                grass.Parts[1]?.GetType() != typeof(PhysicsPart) ||
                grass.Parts[2]?.GetType() != typeof(ExaminablePart) ||
                ((PhysicsPart)grass.Parts[1]).Takeable || grass.HasTag("Item") || grass.HasTag("Corpse"))
                return false;
            if (((RenderPart)grass.Parts[0]).Visible) owner = grass;
            return true;
        }

        static int Likeness(Entity owner, GroveVillage plan)
        {
            if (GroveVillage.Home(owner) != plan ||
                owner.GetPart<RenderPart>() is not { Visible:true, RenderString:"@" } r ||
                r.ParentEntity != owner || r.VisualID != owner.BlueprintName ||
                !string.IsNullOrEmpty(r.VisualVariant)) return -1;
            return plan.CastIndex(owner.BlueprintName);
        }

        internal Tile Actor(Entity owner)
        {
            int i = Likeness(owner,plan);
            return i < 0 || CombatSystem.IsDeathHandled(owner) || owner.GetStatValue("Hitpoints",0) <= 0
                ? null : Frame(i);
        }

        // Active bodies use the forest's lit actor pass. The same drawing
        // remains available to the static renderer, Look and Examine. The
        // pass owns only the bottom-pivoted slices, never the shared sheet.
        internal sealed class Bodies : IDisposable
        {
            readonly GroveVillage plan;
            readonly Texture2D sheet;
            readonly EntityVisualAsset[] assets;
            readonly Sprite[] poses;

            internal Bodies(GroveVillage plan)
            {
                this.plan = plan;
                sheet = Resources.Load<Texture2D>(plan.Atlas);
                assets = new EntityVisualAsset[plan.Cast.Length];
                poses = new Sprite[plan.Cast.Length];
            }

            internal EntityVisualAsset For(Entity owner)
            {
                int i = Likeness(owner,plan);
                if (i < 0 || !sheet || sheet.width != Columns*16 || sheet.height < 24) return null;
                if (assets[i] != null) return assets[i];
                var frame = poses[i] = Sprite.Create(sheet,new Rect(16*i,sheet.height-24,16,24),
                    new Vector2(.5f,0),16,0,SpriteMeshType.FullRect);
                frame.name = owner.BlueprintName;
                frame.hideFlags = HideFlags.HideAndDontSave;
                var definition = new EntityVisualDefinition
                {
                    ID = "live16x24.motion." + frame.name, Blueprints = new[] { frame.name },
                    FrameWidth = 16, FrameHeight = 24, PixelsPerUnit = 16, PivotX = .5f,
                    IdleFrames = 1, WalkFrames = 2, AttackFrames = 2, HurtFrames = 2, CastFrames = 0,
                    MoveDuration = .10f, AttackDuration = .16f, HurtDuration = .14f
                };
                // The seated, writing and carrying poses hold still. Existing
                // movement and reactions may displace the entire drawing.
                return assets[i] = new EntityVisualAsset(definition,frame,frame,frame,frame,frame);
            }

            public void Dispose()
            {
                foreach (var pose in poses) if (pose) PeatWorksPalette.Release(pose);
            }
        }

        internal static bool ReceivesContact(Zone zone, int x, int y, Entity actor)
        {
            var cell = zone.GetCell(x,y);
            if (cell is not { IsVisible:true, Explored:true, Level:WalkLevel.Ground } ||
                zone.TileState.Get(x,y) is { IsEmpty:false }) return false;
            var top = cell.GetTopVisibleObject();
            return top == actor || top?.BlueprintName == "Grass" ||
                top != null && top.BlueprintName == GroveVillage.For(zone.ZoneID)?.FloorID;
        }

        // Use the regional safety checks even if another actor stands on
        // the bowl. A mixed coating must show the ordinary hazard instead.
        internal static int SpringState(Cell cell, Entity source)
        {
            if (source?.BlueprintName != "GroveSeep" || !cell.IsVisible || !cell.Explored ||
                cell.Level != WalkLevel.Ground || GroveVillage.For(cell.ParentZone?.ZoneID)?.Mark(cell.X,cell.Y) != '~' ||
                !FlatPixelFallbackCatalog.CurrentOwner(cell.ParentZone,cell,source,out _)) return -1;
            int state = FlatPixelGrovelandsMaterialsCatalog.ForegroundFrame(
                source,cell.ParentZone,cell,cell.X,cell.Y);
            return state switch { 2 => 0, 3 => 1, _ => -1 };
        }

        internal Tile Floor(Cell cell)
        {
            if (plan.Mark(cell.X,cell.Y) == '~')
            {
                foreach (var item in cell.Objects)
                {
                    int state = SpringState(cell,item);
                    if (state >= 0) return Frame(springStart+state);
                }
                return null;
            }
            int index = floor[cell.X,cell.Y];
            if (index == 0 || !cell.IsVisible) return null;
            // A cap can rise behind a passing boot. Its highlighted rim
            // always stays on the solid cell and follows that cell's owner.
            bool cap = plan.Overhang(cell.X,cell.Y);
            Cell source = cap ? cell.ParentZone.GetCell(cell.X,cell.Y+1) : cell;
            if (!source.IsVisible || !source.Explored) return null;
            foreach (var e in source.Objects)
                if (e.BlueprintName == (cap
                    ? plan.Mark(source.X,source.Y) == '#' ? "EarfoldShelf" : plan.FixtureID : plan.FloorID) &&
                    e.GetPart<RenderPart>()?.Visible == true && cell.ParentZone.GetEntityCell(e) == source)
                    return Frame(index);
            return null;
        }

        internal Tile OnBank(Cell cell, Entity owner)
        {
            if (cell is not { Level:WalkLevel.Upper, IsVisible:true, Explored:true } ||
                cell.ParentZone.GetCell(cell.X,cell.Y) is not { IsVisible:true, Explored:true } ||
                owner?.GetPart<RenderPart>()?.Visible != true ||
                cell.ParentZone.GetEntityCell(owner) != cell) return null;
            if (owner.BlueprintName == plan.FloorID) return Floor(cell);
            if (owner.BlueprintName != plan.FixtureID) return null;
            int x = cell.X, y = cell.Y;
            int id = set[x,y];
            if (id >= 0) return id == 0 ? null : Frame(id);
            int column = -id-1;
            int start = canopyStart + column/Columns*3*Columns + column%Columns;
            // Top rows cannot float over undisclosed ground. Each height
            // has a separate cache address, derived from this same sprite.
            int height = 1;
            while (height < 3 && cell.ParentZone.GetCell(x,y-height) is { IsVisible:true, Explored:true })
                height++;
            return Frame(start+(3-height)*Columns,height);
        }

        internal bool Foreground(Cell cell, Entity owner, out Tile body, out bool resident)
        {
            body = null;
            resident = false;
            if (owner == null || !cell.IsVisible || cell.ParentZone.GetEntityCell(owner) != cell ||
                owner.GetPart<RenderPart>()?.Visible != true) return false;
            if (owner.BlueprintName == plan.FixtureID || owner.BlueprintName == "EarfoldShelf")
            {
                int index = set[cell.X,cell.Y];
                if (index > 0 && (plan.Mark(cell.X,cell.Y)=='#') == (owner.BlueprintName=="EarfoldShelf"))
                    body = Frame(index);
            }
            else if (GroveVillage.Home(owner) == plan)
            {
                resident = true;
                body = Actor(owner);
            }
            return body != null;
        }

        // A tile belongs to its receiver. Four pairs of bits encode
        // own, west, north and northwest contributions. Dirty expansion
        // already includes all four receivers of a modified footprint.
        internal Tile Shade(Zone zone,int x,int y)
        {
            int mask = Weight(x,y) | Weight(x-1,y)<<2 | Weight(x,y-1)<<4 | Weight(x-1,y-1)<<6;
            return mask == 0 ? null : Frame(shadeStart+mask-1);

            int Weight(int u,int v)
            {
                char mark = plan.Mark(u,v);
                if (mark is '.' or ' ') return 0;
                if (set[u,v] != 0)
                {
                    var expected = mark == '#' ? "EarfoldShelf" : plan.FixtureID;
                    var caster = PeatWorksRelief.VisibleSource(zone,u,v,expected);
                    if (caster?.BlueprintName != expected) return 0;
                    if (mark == '#' && plan.Mark(u+1,v) != '#' && plan.Mark(u+1,v-1) == '#')
                        return 3;
                    return plan.Tall(mark) ? 2 : 1;
                }
                // A seated or walking person does not take the furniture's
                // shadow away. Woven rugs and mats stay flush with the moss.
                if (plan != GroveVillage.Theatre || mark is not ('O' or 'X' or 'n' or '=') || mark == '=' && v != 11) return 0;
                var cell = zone.GetCell(u,v);
                if (!cell.IsVisible || !cell.Explored) return 0;
                foreach (var e in cell.Objects)
                    if (e.BlueprintName == plan.FloorID &&
                        FlatPixelFallbackCatalog.CurrentOwner(zone,cell,e,out _)) return 1;
                return 0;
            }
        }

        Tile Frame(int index, int rows = 1)
        {
            if (!atlas) return null;
            if (tiles[index]) return tiles[index];
            var rect = new Rect(16*(index%Columns),atlas.height-24*(rows+index/Columns),16,24*rows);
            var art = Sprite.Create(atlas, rect, new Vector2(.5f,.5f/rows), 16, 0, SpriteMeshType.FullRect);
            art.hideFlags = HideFlags.HideAndDontSave;
            var tile = tiles[index] = ScriptableObject.CreateInstance<Tile>();
            tile.name = art.name = plan.Profile + " " + index;
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.sprite = art;
            tile.flags = TileFlags.None;
            tile.colliderType = Tile.ColliderType.None;
            return tile;
        }

        public void Dispose()
        {
            foreach (var tile in tiles)
                if (tile)
                {
                    PeatWorksPalette.Release(tile.sprite);
                    PeatWorksPalette.Release(tile);
                }
        }
    }
}

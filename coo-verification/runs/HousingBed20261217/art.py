from content import *
before(b,'            if (wildNative) art = wildArt;', '''            if (!fallback.Remembered && cell.IsVisible && owner?.BlueprintName == "CampBedroll"
                && WildFaunaArt() is { } rolls)
                wildNative = rolls.TryBedroll(zone, owner, out wildArt);
''')
s=w.read_text()
old=s[s.index('            int h = index.FrameHeight;'):s.index('            cache[frame] = tile;',s.index('            int h = index.FrameHeight;'))]
swap(w,old,'''            if (IconSprite(index, atlas, row, label, frame) is Sprite sprite)
            {
                tile = ScriptableObject.CreateInstance<Tile>(); tile.name = sprite.name; tile.hideFlags = HideFlags.HideAndDontSave;
                tile.sprite = sprite; tile.flags = TileFlags.None; tile.colliderType = Tile.ColliderType.None;
            }
''')
before(w,'        Tile IconTile(IconIndex', '''        static Sprite IconSprite(IconIndex index, Texture2D atlas, IconRow row, string label, int frame)
        {
            if (atlas == null) return null;
            int h = index.FrameHeight;
            int cx = frame % index.Columns, cy = frame / index.Columns, rows = atlas.height / h;
            if (cy >= rows || (cx + 1) * 16 > atlas.width) return null;
            var sprite = Sprite.Create(atlas, new Rect(cx * 16, (rows - 1 - cy) * h, 16, h), new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
            sprite.name = "Live16x24 " + label + " " + row.Blueprint + (string.IsNullOrEmpty(row.State) ? "" : " " + row.State);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        internal static Sprite PropIcon(string blueprint)
            => Props.TryGet(blueprint, "", out var row)
                ? IconSprite(Props, Resources.Load<Texture2D>(PropAtlasResourcePath), row, "prop", row.Frame) : null;

        internal bool TryBedroll(Zone zone, Entity owner, out Tile tile)
        {
            tile = null;
            if (disposed || owner?.SpatialZone != zone || owner.BlueprintName != "CampBedroll"
                || Owned<RenderPart>(owner) is not { Visible: true } r || !string.IsNullOrEmpty(r.VisualID)
                || !string.IsNullOrEmpty(r.VisualVariant) || !string.IsNullOrEmpty(r.BackgroundColor)
                || Owned<StatusEffectsPart>(owner)?.GetRenderColorOverride() != null
                || !Props.TryGet("Bedroll", "", out var row) || r.RenderString != row.Glyph || r.ColorString != row.Color) return false;
            tile = PropTile(row, 0);
            return tile != null;
        }

''')
before(i,'        public static Sprite For(Entity item)','        static Sprite bedroll;\n\n')
before(i,'            Load();','''            if (item.BlueprintName == "CampBedroll")
            {
                if (bedroll == null) bedroll = FlatPixelWildFaunaCatalog.PropIcon("Bedroll");
                if (bedroll != null) return bedroll;
            }
''')
